// AngelEmu - Perfect World Server Emulator
// Copyright (C) 2018  Marcelo Alencar
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, version 3 of the License.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using AngelEmu.Network;
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>Drives a real listener over TCP, as the game client would.</summary>
public sealed partial class LoginTests : IAsyncLifetime
{
    private static readonly ServerInfo Server = new([1, 2, 3], false, true, true, true, 1.5);

    // The start position is 1284, 219.6, 1130. The last one is far from it.
    private static readonly NpcSpawn[] Npcs =
    [
        new(13641, 1287, 219.6f, 1130, 64, Health: 15, Experience: 10, Spirit: 2, RespawnSeconds: 1),
        new(35659, 1290, 219.6f, 1130),
        new(100, 1384, 219.6f, 1130, Health: 50),
        new(200, 1600, 219.6f, 1130)
    ];

    // It swims fast enough to be anywhere at once, so that the tests don't have to wait.
    private static readonly Dictionary<byte, CharacterClass> FastClass = new()
    {
        [8] = new(1, 1, 2, 5, 1000, 5, 20, 20, 1, 1, 0, 0, 0, 0.8f, 2.5f)
    };

    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly AccountStore _accounts;
    private readonly CharacterStore _characters;
    private readonly ClientListener _listener;
    private readonly ClientListener _listenerWithNpcs;
    private Task _running = Task.CompletedTask;

    public LoginTests()
    {
        _accounts = new AccountStore(_folder.File("test.db"));
        _characters = new CharacterStore(_folder.File("test.db"));
        _listener = new ClientListener(0, Server, _accounts, _characters, [], GameCatalog.Create(new CharacterRules(FastClass, [])), NullLoggerFactory.Instance);
        _listenerWithNpcs = new ClientListener(0, Server, _accounts, _characters, Npcs,
            GameCatalog.Create(new CharacterRules(FastClass, [8, 1000])), NullLoggerFactory.Instance);
    }

    public Task InitializeAsync()
    {
        Assert.True(_accounts.TryCreate("test", Hash("secret")));
        _listener.Start();
        _listenerWithNpcs.Start();
        _running = Task.WhenAll(_listener.RunAsync(_stop.Token), _listenerWithNpcs.RunAsync(_stop.Token));
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _stop.Cancel();
        await _running;
        _characters.Dispose();
        _accounts.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task ReachesAnEmptyCharacterList()
    {
        using TestClient client = await ConnectAsync();
        byte[] keyExchange = await client.LoginAsync("test", "secret");

        await client.SendAsync(keyExchange);
        Assert.Equal(new OnlineAnnounce(1).ToBytes(), await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt(RoleListRequest));
        Assert.Equal(RoleListReply.End(1).ToBytes(), await client.ReceiveAsync());
    }

    [Fact]
    public async Task TheLastLoginWaitsForTheCharacterList()
    {
        // The real client disconnects if it comes right after the login.
        using TestClient client = await ConnectAsync(showLastLogin: true);
        await client.SendAsync(await client.LoginAsync("test", "secret"));
        AssertStartsWith("04", await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt([0x5A, 0x01, 0x5A]));
        AssertStartsWith("5A", await client.ReceiveAsync());

        await client.SendAsync(client.Encrypt(RoleListRequest));
        AssertStartsWith("808F14", await client.ReceiveAsync());
        AssertStartsWith("53", await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt(RoleListRequest));
        AssertStartsWith("53", await client.ReceiveAsync());
    }

    [Fact]
    public async Task AnswersPacketsThatArriveTogether()
    {
        using TestClient client = await ConnectAsync();
        byte[] keyExchange = await client.LoginAsync("test", "secret");

        await client.SendAsync([.. keyExchange, .. client.Encrypt(RoleListRequest)]);
        int expected = new OnlineAnnounce(1).ToBytes().Length + RoleListReply.End(1).ToBytes().Length;
        List<byte> received = [];
        while (received.Count < expected)
            received.AddRange(await client.ReceiveAsync());
        Assert.Equal([.. new OnlineAnnounce(1).ToBytes(), .. RoleListReply.End(1).ToBytes()], received);
    }

    [Theory]
    [InlineData("test", "wrong")]
    [InlineData("nobody", "secret")]
    public async Task WrongCredentialsAreRejectedAndMayBeRetried(string user, string password)
    {
        using TestClient client = await ConnectAsync();
        await client.SendLoginAsync(user, password);
        Assert.Equal(new ErrorInfo(ErrorInfo.LoginFailed, "Login error").ToBytes(), await client.ReceiveAsync());

        await client.LoginAsync("test", "secret");
    }

    [Fact]
    public async Task AnIdleClientDoesNotBlockOthers()
    {
        using TestClient idle = await ConnectAsync();
        using TestClient client = await ConnectAsync();
        await client.LoginAsync("test", "secret");
    }

    [Fact]
    public async Task UnexpectedPacketsCloseTheConnection()
    {
        using TestClient client = await ConnectAsync();
        await client.SendAsync([0x54, 0x00]);
        Assert.Empty(await client.ReceiveAsync());
    }

    [Fact]
    public void AccountNamesAreUnique()
    {
        Assert.False(_accounts.TryCreate("test", Hash("other")));
        Assert.NotNull(_accounts.Authenticate("test", Hash("secret")));
    }

    [Fact]
    public async Task CreatedCharactersAreListedAndSelected()
    {
        using TestClient client = await ConnectAsync();
        await client.SendAsync(await client.LoginAsync("test", "secret"));
        await client.ReceiveAsync();

        await client.SendAsync(client.Encrypt(CreateRole("First")));
        AssertStartsWith("55" + "78" + "00000000" + "00000001" + "00000000" + "00000001", await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt(CreateRole("first")));
        AssertStartsWith("55" + "10" + "FFFFFFFF" + "FFFFFFFF", await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt(CreateRole("Second")));
        AssertStartsWith("55" + "7A" + "00000000" + "00000002", await client.ReceiveAsync());

        Assert.Equal((0, "First"), await ListNextAsync(-1));
        Assert.Equal((1, "Second"), await ListNextAsync(0));
        Assert.Equal((-1, ""), await ListNextAsync(1));

        await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000200")));
        Assert.Equal("47050000000000", Convert.ToHexString(await client.ReceiveAsync()));
        await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000300")));
        Assert.Equal("4705FFFFFFFF00", Convert.ToHexString(await client.ReceiveAsync()));

        // The rejected selection left no character to enter the world with.
        await client.SendAsync(client.Encrypt(EnterWorld(2)));
        await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000200")));
        Assert.Equal("47050000000000", Convert.ToHexString(await client.ReceiveAsync()));
        await client.SendAsync(client.Encrypt(EnterWorld(2)));
        Assert.Equal(new PlayerFactionInfo(2, "Second").ToBytes(), await client.ReceiveAsync());
        Assert.StartsWith(
            "0080AB" +
            "22" + "17" + "16" + "0E00" + "0080A044" + "9A995B43" + "00408D44" + "01000000" + "00000000" +
            "22" + "2F" + "2E" + "2600" + "0100" + "0000" + "6400000000000000" + "6400000000000000" + "64000000" + "64000000" +
                "00000000" + "00000000" + "00000000" + "00000000" +
            "22" + "2D" + "2C" + "0800" + "00000000" + "00000000" + "02000000" + "0080A044" + "9A995B43" + "00408D44" +
                "0000" + "0000" + "00" + "00" + "00000000" + "00000000" + "00000000" +
            // Not fighting other players and no other map to go back to.
            "22" + "08" + "07" + "B800" + "02000000" + "01" +
            "22" + "0B" + "0A" + "B900" + "00000000" + "A08C0000" +
            "22" + "0B" + "0A" + "2001" + "FFFFFFFF" + "00000000" +
            // No NPC to use from afar. The client would not open the window of the ones here.
            "22" + "07" + "06" + "8601" + "00000000",
            Convert.ToHexString(await client.ReceiveAsync()));

        // The sizes are the ones that the client accepts.
        await client.SendAsync(client.Encrypt(Convert.FromHexString("2206057C02010100")));
        (int Id, int Size)[] expected =
            [
                (0x32, 460), (0x24B, 4), (0x2B, 10), (0x2B, 10), (0x2A, 262), (0x52, 16), (0xA1, 4), (0xF0, 4), (0xEF, 2), (0x5A, 12),
                (0xB4, 4), (0x72, 12), (0x173, 20), (0x69, 36),
                // What a new character received in a recorded session, about features that don't exist yet.
                (0x1FB, 100), (0x81, 1), (0x100, 1), (0xBA, 2), (0x1F9, 4), (0xB9, 8), (0xFD, 4), (0x118, 4), (0x120, 8),
                (0xD5, 4), (0xD4, 8), (0x11E, 8), (0x11F, 17), (0x12C, 8), (0x141, 8), (0x149, 56), (0x14B, 10), (0x14D, 4),
                (0x165, 36), (0x16E, 18), (0x17D, 56), (0x163, 5), (0x171, 9), (0x175, 12), (0x17A, 8), (0x184, 10), (0x17B, 4),
                (0x18D, 5), (0x18F, 32), (0x1A3, 5), (0x1A4, 4), (0x1A8, 5), (0x257, 4), (0x1F8, 20), (0x1AB, 76), (0x1E7, 4),
                (0x1B0, 12), (0x1B1, 4), (0x1B2, 17), (0x1B7, 4), (0x1B8, 9), (0x1B8, 9), (0x1BC, 12), (0x1BD, 196), (0x1C7, 1),
                (0x1E0, 8), (0x1F7, 32), (0x1FC, 8), (0x1F4, 6), (0x202, 16), (0x20B, 12), (0x20A, 4), (0x20E, 8), (0x212, 45),
                (0x213, 148), (0x215, 28), (0x21E, 4), (0x217, 78), (0x22E, 181), (0x240, 128), (0x243, 8), (0x244, 8), (0x246, 8),
                (0x24E, 8), (0x24F, 5), (0x256, 12), (0x25E, 8), (0x266, 4), (0x263, 13), (0x26A, 8), (0x26B, 288), (0x279, 8),
                (0x27A, 8), (0xD0, 6), (0xD0, 6), (0xD0, 6), (0x280, 16), (0x1A7, 8), (0x107, 8),
                (0x27B, 0), (0x115, 0)
            ];
        byte[] everything = await client.ReceiveAsync();
        Assert.Equal(expected, ParseGameData(everything));
        // With 1, the client hides the option to fight other players.
        Assert.Contains("22" + "04" + "03" + "0001" + "00", Convert.ToHexString(everything));

        async Task<(int Slot, string Name)> ListNextAsync(int slot)
        {
            byte[] request = Convert.FromHexString("520C0000000100000000" + slot.ToString("X8"));
            await client.SendAsync(client.Encrypt(request));
            PacketFramer framer = new();
            framer.Append(await client.ReceiveAsync());
            Assert.True(framer.TryRead(out RawPacket packet));
            return ParseRoleList(packet.Body);
        }
    }

    [Fact]
    public async Task UnsupportedPacketsAreIgnoredOnceOnline()
    {
        using TestClient client = await ConnectAsync();
        await client.SendAsync(await client.LoginAsync("test", "secret"));
        await client.ReceiveAsync();

        await client.SendAsync(client.Encrypt([0x7E, 0x00]));
        await client.SendAsync(client.Encrypt(RoleListRequest));
        Assert.Equal(RoleListReply.End(1).ToBytes(), await client.ReceiveAsync());
    }

    [Fact]
    public async Task MovesTalksAndLeavesTheWorld()
    {
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient first = await EnterWorldAsync("test", "First", 1);
        using TestClient second = await EnterWorldAsync("other", "Second", 2);

        Assert.Equal([(0x11, 34)], ParseGameData(await first.ReceiveAsync()));
        Assert.Equal([(0x04, 36)], ParseGameData(await second.ReceiveAsync()));

        // Both see the world chat and what is said nearby.
        foreach ((byte channel, string reply) in new[] { ((byte)1, "808516"), ((byte)0, "500E") })
        {
            await first.SendAsync(first.Encrypt([0x4F, 0x0F, channel, 0, 0, 0, 0, 9, 0, 0, 0, 0, 2, (byte)'A', 0, 0, 0]));
            AssertStartsWith(reply, await first.ReceiveAsync());
            byte[] heard = await second.ReceiveAsync();
            AssertStartsWith(reply + channel.ToString("X2") + "00" + "00000001", heard);
        }

        // The sender is always who really wrote it, and also receives it.
        byte[] text = Encoding.Unicode.GetBytes("Hi");
        foreach ((byte sent, byte received) in new (byte, byte)[] { (7, 0), (8, 2), (1, 1) })
        {
            PrivateChat whisper = new(sent, 0, "Fake", 99, "second", 0, text, [], 1, 0);
            await first.SendAsync(first.Encrypt(whisper.ToBytes()));
            byte[] expected = (whisper with { Channel = received, From = "First", FromId = 1, To = "Second", ToId = 2 }).ToBytes();
            Assert.Equal(expected, await second.ReceiveAsync());
            Assert.Equal(expected, await first.ReceiveAsync());
        }

        // Recorded from the 1.8.7 client, except for the length.
        await first.SendAsync(first.Encrypt(GameMessage("5B02" + "7580AB44FB4E9843FB4F5444" + "7580AB44FB4E9843FB4F5444" + "00026807280200")));
        await first.SendAsync(first.Encrypt(GameMessage("5C02" + "ED76AB4418B296435CEB5344" + "6408B92805009001")));
        Assert.Equal([(0x0D, 4)], ParseGameData(await first.ReceiveAsync())); // Too far from the second one
        await first.SendAsync(first.Encrypt(GameMessage("5A02" + "01000000")));
        Assert.Equal(new PlayerLogout(1, 1).ToBytes(), await first.ReceiveAsync());

        Character character = _characters.Find("FIRST")!;
        Assert.Equal(1371.7164f, character.X!.Value, 0.001f);
        Assert.Equal(301.3914f, character.Height!.Value, 0.001f);
        Assert.Equal(847.6775f, character.Z!.Value, 0.001f);
        Assert.Equal((byte)0xB9, character.Direction);

        // The client may still walk after that. It may enter again without another login.
        await first.SendAsync(first.Encrypt(GameMessage("5C02" + "ED76AB4418B296435CEB5344" + "6408B92805009001")));
        await first.SendAsync(first.Encrypt(Convert.FromHexString("46050000000100")));
        AssertStartsWith("47", await first.ReceiveAsync());
    }

    [Fact]
    public async Task CharactersSeeEachOther()
    {
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient first = await EnterWorldAsync("test", "First", 1);
        TestClient second = await EnterWorldAsync("other", "Second", 2);
        const string start = "0080A044" + "9A995B43" + "00408D44"; // 1284, 219.6, 1130
        const string noState = "00000000" + "00" + "00" + "00000000" + "00000000" + "00000000";

        Assert.Equal("1100" + "02000000" + start + noState, await ReceiveGameMessageAsync(first));
        Assert.Equal("0400" + "0100" + "01000000" + start + noState, await ReceiveGameMessageAsync(second));

        // Who sees a character asks for its name, appearance and equipment.
        await second.SendAsync(second.Encrypt(Convert.FromHexString("5B0E" + "00000002" + "00000000" + "01" + "00000001" + "00")));
        string info = Convert.ToHexString(await second.ReceiveAsync());
        Assert.StartsWith("5C", info);
        Assert.Contains("00000000" + "00000002" + "00000000" + "01" + "00000001" + "0A46006900720073007400", info);
        await second.SendAsync(second.Encrypt(GameMessage("7A02" + "0100" + "01000000")));
        Assert.Equal("4200" + "0000" + "01000000" + new string('0', 96), await ReceiveGameMessageAsync(second));

        // Messages recorded from the 1.8.7 client. It does not hear its own movement.
        const string near = "0080A0449C9B5B4300408D44";
        await first.SendAsync(first.Encrypt(GameMessage("5B02" + near + near + "0002" + "FF04" + "21" + "0000")));
        Assert.Equal("0F00" + "01000000" + near + "0002" + "FF04" + "21", await ReceiveGameMessageAsync(second));
        await first.SendAsync(first.Encrypt(GameMessage("5C02" + near + "4408" + "77" + "28" + "0400" + "2001")));
        Assert.Equal("2300" + "01000000" + near + "4408" + "77" + "28", await ReceiveGameMessageAsync(second));
        foreach ((string request, string reply) in new[] { ("7502", "6F0001000000"), ("7402", "700001000000"), ("6B021B00", "7100010000001B00") })
        {
            await first.SendAsync(first.Encrypt(GameMessage(request)));
            Assert.Equal(reply, await ReceiveGameMessageAsync(first));
            Assert.Equal(reply, await ReceiveGameMessageAsync(second));
        }

        // 110 away: still seen. 130 away: not anymore. Back to 110: not yet. 90: again.
        foreach ((float x, string seen) in new[] { (1394f, "0F00"), (1414f, "0D00"), (1394f, ""), (1374f, "0C00") })
        {
            string position = Convert.ToHexString(BitConverter.GetBytes(x)) + "9C9B5B43" + "00408D44";
            await first.SendAsync(first.Encrypt(GameMessage("5B02" + position + position + "0002" + "FF04" + "21" + "0000")));
            if (seen != "")
                Assert.StartsWith(seen + "01000000", await ReceiveGameMessageAsync(second));
            if (seen is "0D00" or "0C00")
                Assert.StartsWith(seen + "02000000", await ReceiveGameMessageAsync(first));
        }

        second.Dispose();
        Assert.Equal("0D00" + "02000000", await ReceiveGameMessageAsync(first));
    }

    [Fact]
    public async Task ThePositionIsStoredWhenTheConnectionIsLost()
    {
        using (TestClient client = await EnterWorldAsync("test", "First", 1))
        {
            await client.SendAsync(client.Encrypt(GameMessage("5C02" + "ED76AB4418B296435CEB5344" + "6408B92805009001")));
            await client.SendAsync(client.Encrypt([0x5A, 0x01, 0x5A]));
            Assert.Equal([0x5A, 0x01, 0x5A], await client.ReceiveAsync());
        }

        for (int i = 0; i < 100 && _characters.Find(1)!.X == null; i++)
            await Task.Delay(50);
        Assert.NotNull(_characters.Find(1)!.X);
    }

    [Fact]
    public async Task AnswersWhatTheClientAsksForInTheWorld()
    {
        using TestClient client = await EnterWorldAsync("test", "First", 1);
        const string id = "0000000100000000"; // Character and session

        // The replies have the layout of the recorded ones, without the contents.
        (string Request, string Reply)[] packets =
        [
            ("66" + "0B" + id + "02" + "ABCD", "67" + "0C" + "00000000" + id),
            ("68" + "08" + id, "69" + "0F" + "00000000" + id + "02" + "ABCD"),
            ("8080" + "0A" + id + "01" + "EF", "8081" + "0C" + "00000000" + id),
            ("8082" + "08" + id, "8083" + "0E" + "00000000" + id + "01" + "EF"),
            ("64" + "0A" + id + "01" + "77", "65" + "10" + "00000000" + "00000001" + "00000000" + "00000000"),
            ("74" + "0D" + id + "01" + "00000001", "75" + "12" + "00000000" + id + "00000001" + "01" + "77"),
            ("6B" + "12" + id + "01" + "00000001" + "03" + "00000007",
                "6C" + "23" + "00000000" + id + "01" + "00000001" + "08" + "0A46006900720073007400" + "00" + "03" + "00000007"),
            ("76" + "10" + "0A66006900720073007400" + "00000000" + "02",
                "77" + "18" + "00000000" + "00000000" + "0A66006900720073007400" + "00000001" + "02"),
            ("80D9" + "08" + id, "80DA" + "0A" + "0000" + id),
            ("906A" + "08" + id, "906B" + "0D" + "00000000" + id + "00"),
            ("83B7" + "08" + id, "83B8" + "12" + new string('0', 36)),
            ("8352" + "08" + id, "8353" + "1D" + new string('0', 58)),
            ("9152" + "08" + id, "9153" + "09" + "FFFFFFFF" + "00" + "00000000"),
            ("95F5" + "04" + "00000001", "95F6" + "0A" + "00000000" + "00000001" + "0000"),
            ("9845" + "04" + "00000001", "9846" + "12" + id + "0000" + "0000000000000000"),
        ];
        // Until the client stores something else, the appearance that came with the character.
        await client.SendAsync(client.Encrypt(Convert.FromHexString("74" + "0D" + id + "01" + "00000001")));
        Assert.Equal("75" + "14" + "00000000" + id + "00000001" + "03" + "010203", Convert.ToHexString(await client.ReceiveAsync()));

        foreach ((string request, string reply) in packets)
        {
            await client.SendAsync(client.Encrypt(Convert.FromHexString(request)));
            Assert.Equal(reply, Convert.ToHexString(await client.ReceiveAsync()));
        }

        await client.SendAsync(client.Encrypt(Convert.FromHexString("80CE" + "08" + id)));
        Assert.Equal("80CF" + "0B" + "00000001" + "000000" + "00000000", Convert.ToHexString(await client.ReceiveAsync()));
        Assert.Equal("80E6" + "0A" + "00000001" + "0000" + "00000000", Convert.ToHexString(await client.ReceiveAsync()));

        await client.SendAsync(client.Encrypt(GameMessage("DB02" + "5710382C")));
        Assert.Equal("00" + "09" + "22" + "07" + "06" + "2301" + "5710382C", Convert.ToHexString(await client.ReceiveAsync()));
        await client.SendAsync(client.Encrypt(GameMessage("1903")));
        Assert.Equal([(0x282, 0)], ParseGameData(await client.ReceiveAsync()));
        await client.SendAsync(client.Encrypt(GameMessage("D102")));
        Assert.Equal([(0x72, 12)], ParseGameData(await client.ReceiveAsync()));
    }

    [Fact]
    public async Task AnswersAboutTheFeaturesThatDoNotExistYet()
    {
        using TestClient client = await EnterWorldAsync("test", "First", 1);

        // The client sent all of these in recorded sessions.
        (string Request, string Reply)[] messages =
        [
            ("2302" + "00000000", "1501"),
            ("9102" + "03000000" + "00000000", "BC01" + new string('0', 24)),
            ("AB02" + "03000000" + "00000000", "1702" + new string('0', 48) + "64000000" + new string('0', 100)),
            ("C102" + "01000000", "6B01" + "01000000" + "00000000" + "00000000"),
            ("FA02", "6F01" + "01000000" + "01000000" + "01000000" + "00000000"),
            ("F902", "7101" + "00000000" + "00" + "00000000"),
            ("7303", "6902" + "00000000"),
            ("FE02" + "02000000" + "31230000" + "00000000",
                "7301" + "02000000" + "31230000" + "01000000" + "04000000" + "00000000" + "00000000" + "01000000" + "04000000" + "20000000"),
            ("A902" + "01000000" + "79CC0000" + "07000000" + "01000000" + "01000000", "1A02" + "01000000" + "79CC0000" + "00"),
            ("3502", "FD00" + "00000000"),
            ("D702", "5A01" + "00000000" + "00"),
            ("2D02" + "00000000", "0E01" + "0000" + "0000" + "0000"),
            ("E002" + "00000000", "A501" + "0000" + "0000" + "0000"),
            ("2002" + "00000000", "1901" + "0000" + "0000" + "0000"),
        ];
        foreach ((string request, string reply) in messages)
        {
            await client.SendAsync(client.Encrypt(GameMessage(request)));
            Assert.Equal(reply, (await ReceiveGameMessagesAsync(client))[0]);
        }

        // These get no answer. The reply to the last one would come after theirs.
        string[] silent = ["1002" + "01000000", "1502" + "0100" + "02000000", "F402" + "9E060000" + "00000000" + "00000000", "2202" + "0000", "D302",
            "E902" + "01" + "57230000", "BD02" + new string('0', 16), "A102" + new string('0', 24), "2F02" + "F703" + "00" + "01" + "01001084"];
        foreach (string request in silent)
            await client.SendAsync(client.Encrypt(GameMessage(request)));

        (string Request, string[] Replies)[] packets =
        [
            (GameMessageHex("2402" + "03110000" + "01000000" + "00000000"), ["9104" + "0D" + new string('0', 26)]),
            (GameMessageHex("2402" + "FF100000" + "01000000" + "00000000"), ["9100" + "05" + "0000000000"]),
            (GameMessageHex("FD02" + "01" + "01" + "37D10000"), ["83C3" + "12" + "00000001" + "01" + "01" + "0000D137" + new string('0', 16)]),
            (GameMessageHex("FD02" + "01" + "00" + "37D10000"),
                ["83C8" + "09" + "00000001" + "02" + "00000000", "83C3" + "12" + "00000001" + "01" + "00" + "0000D137" + new string('0', 16)]),
            // About factions and from the anti-cheat. No answer, as before.
            ("92C4" + "0D" + "00000015" + "00000001" + "04" + "00000000", []),
            ("92CE" + "11" + "00000001" + new string('0', 16) + "01" + "0000ADC5", []),
            ("9389" + "09" + "000000010402020100", []),
            ("9517" + "08" + "00000001" + "00000001",
                ["9901" + "48" + "00000001" + new string('0', 42) + "10" + new string('0', 40) + "0C" + new string('0', 32) + "08" + new string('0', 16)]),
        ];
        foreach ((string request, string[] replies) in packets)
        {
            await client.SendAsync(client.Encrypt(Convert.FromHexString(request)));
            foreach (string reply in replies)
                Assert.Equal(reply, Convert.ToHexString(await client.ReceiveAsync()));
        }

        static string GameMessageHex(string message) => Convert.ToHexString(GameMessage(message));
    }

    [Fact]
    public async Task ShowsTheNpcsNearby()
    {
        using TestClient client = await EnterWorldAsync("test", "First", 1, withNpcs: true);
        const string rest = "00000000" + "00000000";
        const string y = "9A995B43";
        Assert.Equal("0900" + "0300" +
            "01001084" + "49350000" + "49350000" + "00E0A044" + y + "00408D44" + "0000" + "40" + rest +
            "02001084" + "4B8B0000" + "4B8B0000" + "0040A144" + y + "00408D44" + "0000" + "00" + rest +
            "03001084" + "64000000" + "64000000" + "0000AD44" + y + "00408D44" + "0000" + "00" + rest,
            await ReceiveGameMessageAsync(client));

        // Away from the first two, and near the last one. The third is kept until 120 away.
        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1504))));
        Assert.Equal("2200" + "02000000" + "01001084" + "02001084", await ReceiveGameMessageAsync(client));
        Assert.StartsWith("0B00" + "04001084" + "C8000000", await ReceiveGameMessageAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1505))));
        Assert.Equal("0D00" + "03001084", await ReceiveGameMessageAsync(client));
    }

    [Fact]
    public async Task MonstersAreSelectedKilledAndComeBack()
    {
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient client = await EnterWorldAsync("test", "First", 1, withNpcs: true);
        await ReceiveGameMessageAsync(client); // NPCs
        const string monster = "01001084", talker = "02001084", character = "01000000";

        // One that only talks. Its health is the one of the recorded sessions.
        await client.SendAsync(client.Encrypt(GameMessage("5902" + talker)));
        Assert.Equal(["3400" + talker, "2100" + talker + "00E1F50500000000" + "00E1F50500000000" + "FFFFFFFF"], await ReceiveGameMessagesAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage("7802" + talker)));
        Assert.Equal("4600" + talker, await ReceiveGameMessageAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        Assert.Equal(["1700" + "00000000", Status(0, 0, false)], await ReceiveGameMessagesAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage("5302")));
        Assert.Equal("2700", await ReceiveGameMessageAsync(client));

        // Its own character.
        await client.SendAsync(client.Encrypt(GameMessage("5902" + character)));
        Assert.Equal(["3400" + character, "2000" + character + "0100" + "0000" + "6400000000000000" + "6400000000000000" +
            "64000000" + "64000000" + character + "00000000"], await ReceiveGameMessagesAsync(client));

        // Health 15 and two hits of 10.
        await client.SendAsync(client.Encrypt(GameMessage("5902" + monster)));
        Assert.Equal(["3400" + monster, Health(15)], await ReceiveGameMessagesAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        Assert.Equal(["5400" + monster + "0000" + "10", Status(0, 0, true)], await ReceiveGameMessagesAsync(client));
        foreach (int health in new[] { 5, 0 })
        {
            Assert.Equal(["5300" + "00", "1800" + monster + "0A00000000000000" + "01000000" + "10"], await ReceiveGameMessagesAsync(client));
            Assert.Equal([Health(health)], await ReceiveGameMessagesAsync(client));
        }
        Assert.Equal("1400" + monster + character, await ReceiveGameMessageAsync(client));
        Assert.Equal("2400" + "0A000000" + "02000000", await ReceiveGameMessageAsync(client));
        // The first level needs 8.
        Assert.Equal("2500" + character, await ReceiveGameMessageAsync(client));
        string[] properties = await ReceiveGameMessagesAsync(client);
        Assert.StartsWith("3200" + "05000000", properties[0]);
        Assert.Equal("4B02" + "00000000", properties[1]);
        Assert.Equal(["1700" + "02000000", Status(2, 2, false, level: 2)], await ReceiveGameMessagesAsync(client));

        // It gives 5 points. Asking for more does nothing.
        await client.SendAsync(client.Encrypt(GameMessage("4D02" + Hex(6) + Hex(0) + Hex(0) + Hex(0))));
        await client.SendAsync(client.Encrypt(GameMessage("4D02" + Hex(1) + Hex(2) + Hex(0) + Hex(0))));
        string[] added = await ReceiveGameMessagesAsync(client);
        Assert.Equal("3300" + Hex(1) + Hex(2) + Hex(0) + Hex(0) + Hex(2), added[0]);
        Assert.StartsWith("3200" + Hex(2), added[1]);
        Assert.Equal(Status(2, 2, false, level: 2, health: 120, mana: 140), added[3]);

        // A second later, complete again.
        Assert.StartsWith("1000" + monster, await ReceiveGameMessageAsync(client));
        await client.SendAsync(client.Encrypt(GameMessage("5902" + monster)));
        Assert.Equal(["3400" + monster, Health(15)], await ReceiveGameMessagesAsync(client));

        // Walking stops the attack.
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        for (int i = 0; i < 3; i++)
            await ReceiveGameMessagesAsync(client);
        const string near = "0080A0449C9B5B4300408D44";
        await client.SendAsync(client.Encrypt(GameMessage("5B02" + near + near + "0002" + "FF04" + "21" + "0000")));
        Assert.Equal(["1700" + "00000000", Status(2, 2, false, level: 2, health: 120, mana: 140)], await ReceiveGameMessagesAsync(client));

        // Everything is kept.
        await LeaveWorldAsync(client);
        Character stored = _characters.Find(1)!;
        Assert.Equal((2, 2, 2, 1, 2), (stored.Level, stored.Experience, stored.Spirit, stored.AddedVitality, stored.AddedMagic));

        static string Hex(int value) => Convert.ToHexString(BitConverter.GetBytes(value));
        static string Health(int value) => "2100" + monster + Hex(value) + "00000000" + "0F00000000000000" + "FFFFFFFF";
        static string Status(int experience, int spirit, bool fighting, byte level = 1, int health = 100, int mana = 100) =>
            "2600" + level.ToString("X2") + "00" + (fighting ? "01" : "00") + "00" +
            Hex(health) + "00000000" + Hex(health) + "00000000" + Hex(mana) + Hex(mana) +
            Hex(experience) + Hex(spirit) + "00000000" + "00000000";
    }

    [Fact]
    public async Task MonstersFightBackDropItemsAndNpcsServe()
    {
        NpcSpawn[] npcs = [new(10, 1285, 219.6f, 1130, Health: 25, RespawnSeconds: 60),
            new(20, 1301, 219.6f, 1130), new(11, 1299, 219.6f, 1130, Health: 25, Experience: 1, Spirit: 1, RespawnSeconds: 2)];
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo>
            {
                [1] = new(1, ItemKind.Potion, 10, 4, 30) { Health = 500, Cooldown = TimeSpan.FromSeconds(10), CooldownId = 11 },
                [2] = new(2, ItemKind.Weapon, 1, 10, 50, 1) { Damage = 100, MaxDamage = 100, AttackInterval = 1, AttackRange = 3 }
            },
            new Dictionary<int, MonsterInfo>
            {
                [10] = new(10, 25, 1, 1) { Damage = 60, MaxDamage = 60, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 4 },
                [11] = new(10, 25, 1, 1) { Money = 100, DropRolls = 1, DropCounts = [0, 1], Drops = [new Drop(1, 1)] }
            },
            new Dictionary<int, NpcServices> { [20] = new(new Dictionary<int, int> { [33] = 2 }, [new Destination(7, new Position(2000, 220, 1130), 5, 1)], new HashSet<int> { 5, 6 }, true) },
            [new Position(1300, 219.6f, 1130)],
            id => id is >= 5 and <= 7 ? new SkillInfo(id, id == 5 ? SkillInfo.AnyClass : id == 6 ? 100 : 8, SkillType.Attack, [new SkillLevel(1, id == 7 ? 0 : 1, id == 7 ? 0 : 5, 30, TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(50))]) : null);
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port);
        const string monster = "01001084", talker = "02001084", weak = "03001084", character = "01000000";

        // It hits back until the character dies: 60 of damage each time, of 100.
        await client.SendAsync(client.Encrypt(GameMessage("5902" + monster)));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        Assert.StartsWith("1A00" + monster + "3B00000000000000", await WaitForAsync(client, "1A00")); // The defense takes a little
        string death = await WaitForAsync(client, "1C00");
        Assert.Equal("1C00" + monster + "0080A044" + "9A995B43" + "00408D44", death);

        // Back in the nearest town.
        await client.SendAsync(client.Encrypt(GameMessage("5F02" + "00000000")));
        Assert.Equal("1C00" + "00000000" + "0080A044" + "9A995B43" + "00408D44", await WaitForAsync(client, "1C00", "1D00"));
        Assert.Equal("1D00" + character + "0000" + "0080A244" + "9A995B43" + "00408D44", await WaitForAsync(client, "1D00"));
        Assert.StartsWith("0E00" + "0080A244", await WaitForAsync(client, "0E00"));

        // The nurse helps, and then the weak one falls and leaves a potion and money.
        await client.SendAsync(client.Encrypt(GameMessage("7802" + talker)));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "04000000" + "00000000")));
        Assert.Contains("6400000000000000" + "6400000000000000", await WaitForAsync(client, "2600" + "0100" + "0100" + "64"));
        await client.SendAsync(client.Encrypt(GameMessage("5902" + weak)));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        string item = await WaitForAsync(client, "1200");
        client.Skipped.Clear();
        Assert.Equal("01000000", item[12..20]);
        Assert.StartsWith("5200" + "64000000", await WaitForAsync(client, "5200"));
        await client.SendAsync(client.Encrypt(GameMessage("5D02" + item[4..12] + "01000000")));
        Assert.Equal("9800" + item[4..12] + character, await WaitForAsync(client, "9800"));
        Assert.Equal("1F00" + "01000000" + "0000000000000000" + "01000000" + "01000000" + "00" + "00", await WaitForAsync(client, "1F00"));

        // Uses the potion, buys a weapon and wears it.
        await client.SendAsync(client.Encrypt(GameMessage("7302" + "00" + "0000" + "01000000" + "01000000")));
        Assert.Equal("2E00" + "00" + "00" + "01000000" + "01000000" + "0C", await WaitForAsync(client, "2E00"));
        Assert.Equal("C600" + "0B000000" + "10270000", await WaitForAsync(client, "C600"));
        string purchase = "01000000" + "30000000" + new string('0', 64) + "01000000" + "02000000" + "21000000" + "01000000";
        await client.SendAsync(client.Encrypt(GameMessage("7802" + talker)));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + purchase)));
        Assert.Equal("4800" + "32000000" + "00000000" + "00" + "0100" + "02000000" + "00000000" + "01000000" + "0000" + "00", await WaitForAsync(client, "4800"));

        // The client can't use it before knowing its attributes.
        string details = "02000000" + "0000000000000000" + "01000000" + "0000000000000000" + "0000" + "4C00";
        await client.SendAsync(client.Encrypt(GameMessage("6E02" + "00" + "01" + "00")));
        string attributes = await WaitForAsync(client, "2800");
        Assert.StartsWith("2800" + "00" + "00" + details, attributes);
        Assert.Equal(2 * (2 + 30 + 76), attributes.Length);
        await client.SendAsync(client.Encrypt(GameMessage("4A02" + "00" + "00")));
        Assert.Equal("3000" + "00" + "00" + "00000000" + "01000000", await WaitForAsync(client, "3000"));
        Assert.Equal("B500" + "00" + "0000", await WaitForAsync(client, "B500"));
        Assert.Equal("B500" + "01" + "0000", await WaitForAsync(client, "B500" + "01"));

        await client.SendAsync(client.Encrypt(GameMessage("5202" + "01" + "00")));
        Assert.StartsWith("2800" + "01" + "00" + details, await WaitForAsync(client, "2800"));
        await client.SendAsync(client.Encrypt(GameMessage("5002" + "0C"))); // Does not exist here
        await client.SendAsync(client.Encrypt(GameMessage("5002" + "01")));
        Assert.StartsWith("2B00" + "01", await WaitForAsync(client, "2B00"));

        // The client locks the slots until the answer, even when there is nothing to do.
        await client.SendAsync(client.Encrypt(GameMessage("5702" + "03" + "03")));
        Assert.Equal("B500" + "00" + "0300", await WaitForAsync(client, "B500"));

        // Learns a skill, the only one of its class, for 1 of spirit and 5 of money. Uses it when the monster is back.
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "09000000" + "04000000" + "06000000")));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "09000000" + "04000000" + "05000000")));
        Assert.Equal("5F00" + "05000000" + "01000000", await WaitForAsync(client, "5F00"));

        // The skills window only teaches the ones of the character's class.
        await client.SendAsync(client.Encrypt(GameMessage("1A03" + "06000000")));
        Assert.Equal("1900" + "16000000", await WaitForAsync(client, "1900", "5F00"));
        await client.SendAsync(client.Encrypt(GameMessage("1A03" + "07000000")));
        Assert.Equal("5F00" + "07000000" + "01000000", await WaitForAsync(client, "5F00"));
        if (!client.Skipped.Exists(m => m.StartsWith("1000" + weak, StringComparison.Ordinal)))
            await WaitForAsync(client, "1000" + weak);
        await client.SendAsync(client.Encrypt(GameMessage("7202" + "05000000" + "00" + "01" + weak)));
        Assert.Equal("5500" + character + weak + "05000000" + "3200" + "01", await WaitForAsync(client, "5500"));
        Assert.Equal("5800", await WaitForAsync(client, "5800"));
        Assert.Equal("C600" + "05040000" + "88130000", await WaitForAsync(client, "C600"));
        Assert.StartsWith("8E00" + weak + "05000000", await WaitForAsync(client, "8E00"));
        await WaitForAsync(client, "1400" + weak);

        // Buys another weapon with the money of the second kill, and sells it for less.
        await WaitForAsync(client, "5200" + "91000000");
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + purchase)));
        string bought = await WaitForAsync(client, "4800");
        string boughtSlot = bought[^6..^2];
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "02000000" + "14000000" + "01000000" + "02000000" + boughtSlot + "0000" + "01000000" + "0A000000")));
        Assert.Equal("4900" + boughtSlot + "02000000" + "01000000" + "0A000000" + "0000000000000000", await WaitForAsync(client, "4900"));
        Assert.StartsWith("5200" + "69000000", await WaitForAsync(client, "5200"));

        // Travels for 5 of the 105 that remain.
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "05000000" + "04000000" + "00000000")));
        Assert.StartsWith("0E00" + "0000FA44", await WaitForAsync(client, "0E00"));
        await LeaveWorldAsync(client);
        Character stored = _characters.Find(1)!;
        Assert.Equal((100, 2000f, "{\"5\":1,\"7\":1}"), (stored.Money, stored.X, stored.Skills));
        Assert.Equal(2, Assert.Single(new Inventory(stored, catalog)[Bag.Equipment]).Template);
    }

    [Fact]
    public async Task TellsWhenTheMapFilesWereMade()
    {
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), [])
        {
            MapFiles = new MapFilesData(1, 2, 3, 4, 5, 6)
        };
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], catalog, NullLoggerFactory.Instance));
        using TestClient client = await ConnectAsync(port: server.Port);
        await client.SendAsync(await client.LoginAsync("test", "secret"));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(CreateRole("Buyer")));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000100")));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(EnterWorld(1)));
        await client.ReceiveAsync(); // Faction
        (int Id, int Size)[] arrival = [.. ParseGameData(await client.ReceiveAsync())];
        Assert.Equal([(0xB9, 8), (0xCE, 24), (0x120, 8)], arrival.SkipWhile(m => m.Id != 0xB9).Take(3));
    }

    [Fact]
    public async Task MonstersIgnoreWhoRevivedUntilItAttacks()
    {
        NpcSpawn[] npcs = [new(10, 1285, 219.6f, 1130, Health: 25, RespawnSeconds: 60)];
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(),
            new Dictionary<int, MonsterInfo>
            {
                [10] = new(10, 100_000, 1, 1) { Damage = 200, MaxDamage = 200, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 10, IsAggressive = true, SightRange = 30 }
            },
            new Dictionary<int, NpcServices>(), [new Position(1286, 219.6f, 1130)]);
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port);
        const string monster = "01001084";
        await WaitForAsync(client, "1C00" + monster);

        // It revives next to the monster, which can see it.
        await client.SendAsync(client.Encrypt(GameMessage("5F02" + "00000000")));
        await WaitForAsync(client, "0E00");
        await Task.Delay(2000);
        await client.SendAsync(client.Encrypt(GameMessage("DB02" + "01020304")));
        Assert.Equal("2301" + "01020304", await WaitForAsync(client, "2301", "1A00"));

        await client.SendAsync(client.Encrypt(GameMessage("5902" + monster)));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        await WaitForAsync(client, "1A00" + monster);
    }

    [Fact]
    public async Task MonstersDoNotReachWhoFliesHigh()
    {
        NpcSpawn[] npcs = [new(10, 1290, 219.6f, 1130, Health: 100_000, RespawnSeconds: 60)];
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [1] = new(1, ItemKind.Wings, 1, 1, 1, 1 << 12) { FlySpeed = 1, FlyTime = 900, Level = 1 } },
            new Dictionary<int, MonsterInfo>
            {
                [10] = new(10, 1, 1, 1) { Damage = 1, MaxDamage = 1, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 10, IsAggressive = true, SightRange = 60 }
            }, new Dictionary<int, NpcServices>(), []);
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Pilot", 1, port: server.Port, prepare: character =>
            character.Items = """[{"Bag":1,"Slot":12,"Template":1,"Count":1}]""");
        const string monster = "01001084", hit = "1A00" + monster, ping = "DB02", pong = "2301";
        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1286))));
        await WaitForAsync(client, hit);

        await client.SendAsync(client.Encrypt(GameMessage("7302" + "01" + "0C00" + "01000000" + "01000000")));
        await WaitForAsync(client, "6000");
        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1286, 250))));
        await client.SendAsync(client.Encrypt(GameMessage(ping + "01000000")));
        await WaitForAsync(client, pong + "01000000");

        // It does not reach the character, which does not reach it either.
        await client.SendAsync(client.Encrypt(GameMessage("5902" + monster)));
        await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
        await Task.Delay(1500);
        await client.SendAsync(client.Encrypt(GameMessage(ping + "02000000")));
        Assert.Equal(pong + "02000000", await WaitForAsync(client, pong, hit, "1800"));

        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1286, 220))));
        await WaitForAsync(client, hit);
    }

    [Fact]
    public async Task MonstersFollowTheGroundUnderWhoFlies()
    {
        // From a hill to a lower place, under a bridge.
        NpcSpawn[] npcs = [new(10, 1300, 229.6f, 1130, Health: 100_000, RespawnSeconds: 60)];
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [1] = new(1, ItemKind.Wings, 1, 1, 1, 1 << 12) { FlySpeed = 1, FlyTime = 900, Level = 1 } },
            new Dictionary<int, MonsterInfo>
            {
                [10] = new(10, 1, 1, 1) { Damage = 1, MaxDamage = 1, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 8, IsAggressive = true, SightRange = 20 }
            }, new Dictionary<int, NpcServices>(), []) { Terrain = new Slope() };
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Pilot", 1, port: server.Port, prepare: character =>
        {
            character.Items = """[{"Bag":1,"Slot":12,"Template":1,"Count":1}]""";
            (character.X, character.Height, character.Z) = (1270, 219.6f, 1130);
        });
        await client.SendAsync(client.Encrypt(GameMessage("7302" + "01" + "0C00" + "01000000" + "01000000")));
        await WaitForAsync(client, "6000");
        await client.SendAsync(client.Encrypt(GameMessage(StopAt(1282, 232))));

        List<(float X, float Height)> places = [];
        while (places.Count == 0 || places[^1].X > 1284)
        {
            byte[] move = Convert.FromHexString(await WaitForAsync(client, "0F00" + "01001084"));
            places.Add((BitConverter.ToSingle(move, 6), BitConverter.ToSingle(move, 10)));
        }
        Assert.True(places.Count > 2);
        Assert.All(places, p => Assert.Equal(Slope.GetHeight(p.X), p.Height, 0.01f));
        Assert.Contains(places, p => Slope.IsUnderBridge(p.X));
    }

    /// <summary>1 m down for each 2 m to the west, with a bridge over a part of it.</summary>
    private sealed class Slope : ITerrain
    {
        public static float GetHeight(float x) => 219.6f + Math.Clamp((x - 1280) / 2, 0, 10);

        public static bool IsUnderBridge(float x) => x is > 1287 and < 1293;

        public float? FindHeight(float x, float z, float highest)
        {
            return IsUnderBridge(x) && highest >= 231 ? 231 : GetHeight(x);
        }

        public bool IsFree(int x, int z) => true;
    }

    [Fact]
    public async Task MonstersGoAroundObstacles()
    {
        Walls walls = new();
        NpcSpawn[] npcs = [new(10, 1290.5f, 219.6f, 1130.5f, Health: 100_000, RespawnSeconds: 60)];
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>
        {
            [10] = new(10, 1, 1, 1) { Damage = 1, MaxDamage = 1, AttackRange = 2, AttackInterval = 0.5f, RunSpeed = 8, IsAggressive = true, SightRange = 20 }
        }, new Dictionary<int, NpcServices>(), []) { Terrain = walls };
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Hidden", 1, port: server.Port,
            prepare: character => (character.X, character.Height, character.Z) = (1280.5f, 219.6f, 1130.5f));
        const string move = "0F00" + "01001084", hit = "1A00" + "01001084", pong = "2301";

        // There is no way, so it stays in its place.
        await Task.Delay(1500);
        await client.SendAsync(client.Encrypt(GameMessage("DB02" + "01000000")));
        Assert.Equal(pong + "01000000", await WaitForAsync(client, pong, move, hit));

        walls.IsOpen = true;
        Position place = new(1290.5f, 219.6f, 1130.5f);
        List<Position> places = [];
        PathFinder finder = new(walls);
        while (await WaitForAsync(client, move, hit) is string message && message.StartsWith(move, StringComparison.Ordinal))
        {
            byte[] data = Convert.FromHexString(message);
            Position next = new(BitConverter.ToSingle(data, 6), BitConverter.ToSingle(data, 10), BitConverter.ToSingle(data, 14));
            Assert.True(finder.IsFree(place, next), $"From {place} to {next}");
            Assert.True(place.DistanceTo(next) <= 4.01f);
            places.Add(place = next);
        }
        Assert.Contains(places, p => p.Z > 1136);
        Assert.True(place.DistanceTo(new Position(1280.5f, 219.6f, 1130.5f)) <= 2);
    }

    /// <summary>Four walls around the character, 5 m from it. The north one can have a door.</summary>
    private sealed class Walls : ITerrain
    {
        private volatile bool _isOpen;

        public bool IsOpen { set => _isOpen = value; }

        public float? FindHeight(float x, float z, float highest) => 219.6f;

        public bool IsFree(int x, int z)
        {
            return Math.Max(Math.Abs(x - 1280), Math.Abs(z - 1130)) != 5 || (_isOpen && x == 1281 && z == 1135);
        }
    }

    [Fact]
    public async Task SkillsHealAndStrengthen()
    {
        SkillInfo Skill(int id, SupportEffect support, int castTime = 0) => new(id, 8, SkillType.Blessing,
            [new SkillLevel(1, 0, 0, 10, TimeSpan.Zero, TimeSpan.FromMilliseconds(castTime)) { Support = support }]);
        SkillInfo[] skills =
        [
            Skill(1, new SupportEffect(SupportScope.Target, new BuffInfo(28, TimeSpan.FromMinutes(1)) { Changes = new Dictionary<BuffStat, int> { [BuffStat.Health] = 50 } })
                { Healing = new Healing(20) }, 50),
            Skill(2, new SupportEffect(SupportScope.Self, new BuffInfo(44, TimeSpan.FromSeconds(2)) { VisibleEffect = 1, Changes = new Dictionary<BuffStat, int> { [BuffStat.Speed] = 90 } }))
        ];
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>(),
            new Dictionary<int, NpcServices>(), [], id => Array.Find(skills, s => s.Id == id));
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], catalog, NullLoggerFactory.Instance));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient healer = await EnterWorldAsync("test", "Healer", 1, port: server.Port);
        using TestClient patient = await EnterWorldAsync("other", "Patient", 2, port: server.Port);
        const string one = "01000000", two = "02000000", once = "01000000";
        string nothing = new('0', 72), strong = "02" + new string('0', 70);
        foreach (string skill in new[] { one, two })
        {
            await healer.SendAsync(healer.Encrypt(GameMessage("1A03" + skill)));
            Assert.Equal("5F00" + skill + "01000000", await WaitForAsync(healer, "5F00"));
        }

        // The one who selected the character also knows its effects.
        await healer.SendAsync(healer.Encrypt(GameMessage("5902" + two)));
        Assert.Equal("7D00" + two + "0000" + "0000" + "0000", await WaitForAsync(healer, "7D00"));

        // Heals another character, whose maximum health also grows from 100 to 150.
        await healer.SendAsync(healer.Encrypt(GameMessage("7202" + one + "00" + "01" + two)));
        Assert.Equal("5500" + one + two + one + "3200" + "01", await WaitForAsync(healer, "5500"));
        Assert.Equal("5800", await WaitForAsync(healer, "5800"));
        Assert.Equal("8B00" + one + two + one + "01" + "000000000000", await WaitForAsync(healer, "8B00"));
        Assert.Equal("7C00" + two + nothing, await WaitForAsync(healer, "7C00"));
        string buff = await WaitForAsync(healer, "7D00");
        Assert.StartsWith("7D00" + two + "0100" + "1C00" + "0000" + "0100", buff);
        Assert.EndsWith(once, buff);
        int end = BitConverter.ToInt32(Convert.FromHexString(buff[^16..^8]));
        Assert.InRange(end - DateTimeOffset.UtcNow.ToUnixTimeSeconds(), 50, 60);
        Assert.StartsWith("2000" + two + "0100" + "0000" + "7800000000000000" + "9600000000000000", await WaitForAsync(healer, "2000"));
        Assert.StartsWith("2600" + "0100" + "0000" + "7800000000000000" + "9600000000000000", await WaitForAsync(patient, "2600"));

        // Sitting recovers faster: 1 as always, and 1 + 150 / 50.
        await patient.SendAsync(patient.Encrypt(GameMessage("7502")));
        Assert.Equal("6F00" + two, await WaitForAsync(patient, "6F00"));
        int before = await ReadHealthAsync();
        Assert.Equal(5, await ReadHealthAsync() - before);
        await patient.SendAsync(patient.Encrypt(GameMessage("7402")));
        Assert.Equal("7000" + two, await WaitForAsync(patient, "7000"));
        before = await ReadHealthAsync();
        Assert.Equal(1, await ReadHealthAsync() - before);

        // Without cast time. It runs faster for 2 seconds, and then as before.
        await healer.SendAsync(healer.Encrypt(GameMessage("0B02" + two + "00" + "01" + one)));
        Assert.Equal("5800", await WaitForAsync(healer, "5800", "5500"));
        Assert.Equal("B200" + one + one + two + "01", await WaitForAsync(healer, "B200"));
        Assert.Equal("3600" + one + Speeds(3.8f, 9.5f, 9.5f), await WaitForAsync(healer, "3600"));
        Assert.Equal("7C00" + one + strong, await WaitForAsync(healer, "7C00"));
        Assert.StartsWith("7D00" + one + "0100" + "2C00" + "0000" + "0100", await WaitForAsync(healer, "7D00"));
        Assert.Equal("7C00" + one + strong, await WaitForAsync(patient, "7C00" + one));
        Assert.Equal("3600" + one + Speeds(2, 5), await WaitForAsync(healer, "3600"));
        Assert.Equal("7D00" + one + "0000" + "0000" + "0000", await WaitForAsync(healer, "7D00"));
        Assert.Equal("7C00" + one + nothing, await WaitForAsync(patient, "7C00" + one));

        // The other effect is still there when the patient comes back.
        await LeaveWorldAsync(patient);
        await patient.SendAsync(patient.Encrypt(Convert.FromHexString("46050000000200")));
        await patient.ReceiveAsync();
        await patient.SendAsync(patient.Encrypt(EnterWorld(2)));
        await patient.ReceiveAsync();
        Assert.Contains("9600000000000000", await WaitForAsync(patient, "2600"));
        await patient.SendAsync(patient.Encrypt(GameMessage("7C02")));
        buff = await WaitForAsync(patient, "7D00");
        Assert.StartsWith("7D00" + two + "0100" + "1C00" + "0000" + "0100", buff);
        Assert.InRange(BitConverter.ToInt32(Convert.FromHexString(buff[^16..^8])) - end, 0, 5);

        async Task<int> ReadHealthAsync() =>
            BitConverter.ToInt32(Convert.FromHexString((await WaitForAsync(patient, "2600"))[12..20]));

        static string Speeds(float walk, float run, float fly = 5) =>
            string.Concat(new[] { walk, run, 3, fly }.Select(s => Convert.ToHexString(BitConverter.GetBytes(s))));
    }

    /// <summary>Goes back to the character list, which also stores the character.</summary>
    private static async Task LeaveWorldAsync(TestClient client)
    {
        await client.SendAsync(client.Encrypt(GameMessage("5A02" + "01000000")));
        while ((await client.ReceiveAsync())[0] != (byte)PacketId.PlayerLogout) { }
        client.Pending.Clear();
    }

    /// <summary>Skips the messages until one that starts with any of these.</summary>
    private static async Task<string> WaitForAsync(TestClient client, params string[] starts)
    {
        while (true)
        {
            while (client.Pending.TryDequeue(out string? message))
            {
                if (starts.Any(s => message.StartsWith(s, StringComparison.Ordinal)))
                    return message;
                client.Skipped.Add(message);
            }
            foreach (string message in await ReceiveGameMessagesAsync(client))
                client.Pending.Enqueue(message);
        }
    }

    private sealed class RunningListener : IAsyncDisposable
    {
        private readonly CancellationTokenSource _stop = new();
        private readonly ClientListener _listener;
        private readonly Task _running;

        public RunningListener(ClientListener listener)
        {
            _listener = listener;
            listener.Start();
            _running = listener.RunAsync(_stop.Token);
        }

        public int Port => _listener.Port;

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _running;
            _stop.Dispose();
        }
    }

    [Fact]
    public void OwnPropertiesHaveTheCurrentHealth()
    {
        CharacterStats stats = new(5, 5, 5, 5, 0, 100, 50, 1, 1, 2, 5, 3, 5, 1, 1, 1, 16, 2.5f);
        byte[] packet = new GameDataPacket(new OwnPropertiesData(stats)).ToBytes();
        ReadOnlySpan<byte> data = packet.AsSpan(packet.Length - 460);
        Assert.Equal(100, BitConverter.ToInt64(data[400..])); // Where the client reads it from
        Assert.Equal(100, BitConverter.ToInt64(data[408..]));
        Assert.Equal(50, BitConverter.ToInt32(data[416..]));
    }

    [Fact]
    public void StoredTimesAreUtc()
    {
        _accounts.RecordLogin(_accounts.Authenticate("test", Hash("secret"))!);
        DateTimeOffset stored = _accounts.Authenticate("test", Hash("secret"))!.LastLoginAt!.Value;
        Assert.Equal(DateTimeOffset.UtcNow, stored, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void CharactersFromOlderDatabasesStartAtTheFirstLevel()
    {
        int id = _characters.TryCreate(1, "Old", [1])!.Id;
        using SQLite.SQLiteConnection connection = new(_folder.File("test.db"));
        connection.Execute("update Character set Experience = null, Spirit = null, Level = null, AddedMagic = null");

        Character character = _characters.Find(id)!;
        Assert.Equal((1, 0, 0, 0), (character.Level, character.Experience, character.Spirit, character.AddedMagic));
    }

    [Fact]
    public async Task DeletedCharactersCannotEnterUntilRestored()
    {
        using TestClient client = await ConnectAsync();
        await client.SendAsync(await client.LoginAsync("test", "secret"));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(CreateRole("First")));
        await client.ReceiveAsync();

        foreach ((string request, string reply, string selected) in new[] { ("56", "57", "FFFFFFFF"), ("58", "59", "00000000") })
        {
            await client.SendAsync(client.Encrypt(Convert.FromHexString(request + "080000000100000000")));
            Assert.Equal(reply + "0C" + "00000000" + "00000001" + "00000000", Convert.ToHexString(await client.ReceiveAsync()));
            await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000100")));
            Assert.Equal("4705" + selected + "00", Convert.ToHexString(await client.ReceiveAsync()));
        }

        // Someone else's.
        await client.SendAsync(client.Encrypt(Convert.FromHexString("56080000000900000000")));
        AssertStartsWith("570CFFFFFFFF", await client.ReceiveAsync());
    }

    [Fact]
    public async Task QuestsAreDoneInPartsAndRewarded()
    {
        QuestInfo first = new(300, "First", QuestGoal.None)
        {
            PartsInOrder = true,
            GivenItems = [new QuestItem(2, 1, false)],
            Parts =
            [
                new QuestInfo(301, "Kill", QuestGoal.Kill) { EndsAtNpc = false, Kills = [new QuestKill(10, 1, new QuestItem(3, 1, false))] },
                new QuestInfo(302, "Go", QuestGoal.Reach) { EndsAtNpc = false, Areas = [new QuestArea(1, new Position(1290, 0, 1100), new Position(1295, 500, 1150))] },
                new QuestInfo(303, "Talk", QuestGoal.Talk) { Reward = new QuestReward { Experience = 5 } }
            ],
            Reward = new QuestReward { Money = 50, Experience = 7, Spirit = 3, Cultivation = 1, NextQuest = 400, Choices = [new(false, [new(1, 1)]), new(true, [new(1, 2)])] }
        };
        QuestInfo[] quests = [first, new(400, "Next", QuestGoal.Collect) { Items = [new QuestItem(1, 5)], RequiredQuests = [300], Cultivation = 1 },
            new(500, "Too soon", QuestGoal.Talk) { MinLevel = 2 },
            new(600, "Prize", QuestGoal.Wait) { IsAutomatic = true, EndsAtNpc = false, Reward = new QuestReward { Money = 1000 } },
            new(603, "Endless prize", QuestGoal.Wait) { IsAutomatic = true, CanRepeat = true, EndsAtNpc = false, Reward = new QuestReward { Money = 1000 } },
            new(604, "Prize for something", QuestGoal.Wait) { IsAutomatic = true, HasUnknownConditions = true, EndsAtNpc = false, Reward = new QuestReward { Money = 1000 } },
            new(605, "Prize of level 2", QuestGoal.Wait) { IsAutomatic = true, MinLevel = 2, EndsAtNpc = false, Reward = new QuestReward { Money = 1000 } },
            new(601, "Given by nobody", QuestGoal.Talk),
            new(602, "Asked by the client", QuestGoal.Talk) { IsAutomatic = true, IsHidden = true },
            new(QuestNumber.Create(1, 600), "Of the second list", QuestGoal.FirstUse) { IsAutomatic = true, IsHidden = true, EndsAtNpc = false, Reward = new QuestReward { Reputation = 200 } }];
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [1] = new(1, ItemKind.Other, 10, 1, 1), [2] = new(2, ItemKind.Other, 1, 0, 0), [3] = new(3, ItemKind.Other, 1, 0, 0) },
            new Dictionary<int, MonsterInfo>(),
            new Dictionary<int, NpcServices>
            {
                [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) { QuestsGiven = new HashSet<int> { 300, 500 }, QuestsTaken = new HashSet<int> { 303, 300, 400 } }
            }, [], quests: id => Array.Find(quests, q => q.Id == id));
        NpcSpawn[] npcs = [new(10, 1285, 219.6f, 1130, Health: 5), new(20, 1286, 219.6f, 1130)];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        string started;
        using (TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port))
        {
            // Not before level 2, and not from nobody.
            await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "2C010000" + new string('0', 24))));
            await client.SendAsync(client.Encrypt(GameMessage("7802" + "02001084")));
            await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "F4010000" + new string('0', 24))));
            await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "2C010000" + new string('0', 24))));
            started = await WaitForAsync(client, "6A00");
            Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "2C01", started);
            Assert.EndsWith("00000000" + "000000", started);
            Assert.StartsWith("9C00" + "02000000", await WaitForAsync(client, "9C00"));

            // The second part only comes after the monster dies and leaves its item.
            await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "03" + "00" + "2E01")));
            await client.SendAsync(client.Encrypt(GameMessage("5902" + "01001084")));
            await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
            Assert.Equal("6A00" + "12000000" + "04" + "00" + "2D01" + "0A000000" + "0100" + "0000000000000000", await WaitForAsync(client, "6A00"));
            Assert.Equal("9C00" + "03000000" + "00000000" + "01000000" + "01000000" + "02" + "01", await WaitForAsync(client, "9C00"));
            string done = await WaitForAsync(client, "6A00");
            Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2D01", done);
            Assert.EndsWith("030000", done);
            Assert.StartsWith("2E00" + "02" + "01" + "01000000" + "03000000", await WaitForAsync(client, "2E00"));

            // It is not there yet.
            await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "03" + "00" + "2E01")));
            await LeaveWorldAsync(client);
        }

        // Continues later from the same point.
        using TestClient again = await ConnectAsync(port: server.Port);
        await again.SendAsync(await again.LoginAsync("test", "secret"));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(Convert.FromHexString("46050000000100")));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(EnterWorld(1)));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(GameMessage("7C02")));
        string list = await WaitForAsync(again, "6900");
        Assert.StartsWith("6900" + "48000000" + "02" + "02" + "0100" + "01" + "000000" + "2C01" + "FFFFFF01" + "02" + started[20..28], list);
        Assert.Contains("2E01" + "00FFFFFF" + "02", list);

        await again.SendAsync(again.Encrypt(GameMessage(StopAt(1292))));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "03" + "00" + "2E01")));
        Assert.Equal("6A00" + "04000000" + "05" + "00" + "2E01", await WaitForAsync(again, "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2E01", await WaitForAsync(again, "6A00"));

        // The whole quest only ends after its last part, and only with one of the rewards.
        await again.SendAsync(again.Encrypt(GameMessage("7802" + "02001084")));
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "2C010000" + "01000000")));
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "2F010000" + "00000000")));
        Assert.Equal("6A00" + "10000000" + "14" + "00" + "2F01" + "00000000" + "05000000" + "01000000", await WaitForAsync(again, "6A00"));
        Assert.Equal("9E00" + "05000000" + "00000000", await WaitForAsync(again, "9E00", "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2F01", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "2C010000" + "02000000")));
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "2C010000" + "01000000")));
        Assert.StartsWith("5200" + "32000000", await WaitForAsync(again, "5200"));
        Assert.Equal("9F00" + "32000000" + "3200000000000000", await WaitForAsync(again, "9F00", "6A00"));
        Assert.StartsWith("2600" + "0100" + "00" + "01", await WaitForAsync(again, "2600"));
        Assert.EndsWith("14" + "00" + "2C01" + "00000000" + "07000000" + "01000000", await WaitForAsync(again, "6A00"));
        Assert.EndsWith("14" + "00" + "2C01" + "00000000" + "03000000" + "02000000", await WaitForAsync(again, "6A00"));
        Assert.Equal("9E00" + "00000000" + "03000000", await WaitForAsync(again, "9E00", "6A00"));
        Assert.StartsWith("9C00" + "01000000" + "00000000" + "02000000" + "02000000" + "00", await WaitForAsync(again, "9C00", "6A00"));
        Assert.EndsWith("14" + "00" + "2C01" + "01000000" + "02000000" + "00000000", await WaitForAsync(again, "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2C01", await WaitForAsync(again, "6A00"));

        // The next one starts by itself, and the player gives it up.
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "9001", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "02" + "00" + "9001")));
        Assert.Equal("6A00" + "04000000" + "03" + "00" + "9001", await WaitForAsync(again, "6A00"));

        // Of the ones that the client asks for, not what an NPC should give, or a prize that it can't have.
        foreach (string id in new[] { "5902", "5B02", "5C02", "5D02", "5A02" })
            await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "04" + "00" + id)));
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "5A02", await WaitForAsync(again, "6A00"));

        // A prize, and then the same one again.
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "04" + "00" + "5802")));
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "5802", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "01" + "00" + "5802")));
        Assert.Equal("9F00" + "E8030000" + "1A04000000000000", await WaitForAsync(again, "9F00", "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "5802", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "04" + "00" + "5802")));

        // The second list has another one with the same number, and only the client knows when it is done.
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "04" + "01" + "5802")));
        Assert.StartsWith("6A00" + "0F000000" + "01" + "01" + "5802", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "01" + "01" + "5802")));
        Assert.Equal("9D00" + "C8000000" + "C8000000", await WaitForAsync(again, "9D00", "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "01" + "5802", await WaitForAsync(again, "6A00"));

        // Done once, so not again.
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "2C010000" + new string('0', 24))));
        await again.SendAsync(again.Encrypt(GameMessage("DB02" + "01020304")));
        Assert.Equal("2301" + "01020304", await WaitForAsync(again, "2301", "6A00"));
        Character stored = _characters.Find(1)!;
        Assert.Equal((1050, 12, 3), (stored.Money, stored.Experience, stored.Spirit));
        Assert.Equal(2, Assert.Single(new Inventory(stored, catalog)[Bag.Inventory]).Count);
    }

    [Fact]
    public async Task KillQuestsThatAskForItemsAreReadyToHandIn()
    {
        QuestInfo quest = new(300, "Kill", QuestGoal.Kill)
        {
            Kills = [new QuestKill(10, 0, new QuestItem(3, 1, false))],
            Reward = new QuestReward { Money = 50, NextQuest = 301 }
        };
        QuestInfo box = new(301, "Box", QuestGoal.Wait)
        {
            EndsAtNpc = false,
            EndsWithChoice = true,
            Reward = new QuestReward { Choices = [new(false, [new(1, 1)]), new(false, [new(2, 1)])] }
        };
        GameCatalog catalog = new(CharacterRules.Default,
            Enumerable.Range(1, 3).ToDictionary(id => id, id => new ItemInfo(id, ItemKind.Other, 1, 0, 0)), new Dictionary<int, MonsterInfo>(),
            new Dictionary<int, NpcServices>
            {
                [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) { QuestsGiven = new HashSet<int> { 300 }, QuestsTaken = new HashSet<int> { 300 } }
            }, [], quests: id => id == 300 ? quest : id == 301 ? box : null);
        NpcSpawn[] npcs = [new(10, 1285, 219.6f, 1130, Health: 5), new(20, 1286, 219.6f, 1130)];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using (TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port))
        {
            await client.SendAsync(client.Encrypt(GameMessage("7802" + "02001084")));
            await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "2C010000" + new string('0', 24))));
            Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "2C01", await WaitForAsync(client, "6A00"));

            // The client does not count the items of these, so it has to be told.
            await client.SendAsync(client.Encrypt(GameMessage("5902" + "01001084")));
            await client.SendAsync(client.Encrypt(GameMessage("5802" + "00")));
            Assert.StartsWith("9C00" + "03000000", await WaitForAsync(client, "9C00", "6A00"));
            Assert.Equal("6A00" + "04000000" + "05" + "00" + "2C01", await WaitForAsync(client, "6A00"));
            await LeaveWorldAsync(client);
        }

        // As it was stored before that.
        Character stored = _characters.Find(1)!;
        Assert.Contains("\"IsReady\":true", stored.Quests);
        stored.Quests = stored.Quests!.Replace("\"IsReady\":true", "\"IsReady\":false");
        _characters.Update(stored);

        using TestClient again = await ConnectAsync(port: server.Port);
        await again.SendAsync(await again.LoginAsync("test", "secret"));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(Convert.FromHexString("46050000000100")));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(EnterWorld(1)));
        await again.ReceiveAsync();
        await again.SendAsync(again.Encrypt(GameMessage("7C02")));
        Assert.Contains("2C01" + "FFFFFFFF" + "03", await WaitForAsync(again, "6900"));
        await again.SendAsync(again.Encrypt(GameMessage("7802" + "02001084")));
        await again.SendAsync(again.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "2C010000" + "00000000")));
        Assert.StartsWith("5200" + "32000000", await WaitForAsync(again, "5200"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2C01", await WaitForAsync(again, "6A00"));
        Assert.StartsWith("2E00" + "02" + "00" + "01000000" + "03000000", await WaitForAsync(again, "2E00"));

        // No NPC receives the next one, and it only ends with a reward that exists.
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "2D01", await WaitForAsync(again, "6A00"));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "04000000" + "01" + "00" + "2D01")));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "05000000" + "12" + "00" + "2D01" + "02")));
        await again.SendAsync(again.Encrypt(GameMessage("6A02" + "05000000" + "12" + "00" + "2D01" + "01")));
        Assert.StartsWith("9C00" + "02000000", await WaitForAsync(again, "9C00", "6A00"));
        Assert.EndsWith("14" + "00" + "2D01" + "02000000" + "01000000" + "00000000", await WaitForAsync(again, "6A00"));
        Assert.StartsWith("6A00" + "0B000000" + "02" + "00" + "2D01", await WaitForAsync(again, "6A00"));
    }

    [Fact]
    public async Task QuestsAreDrawnForEachCharacter()
    {
        // The last one is for a higher level, so it is never drawn.
        Dictionary<int, QuestInfo> quests = Enumerable.Range(300, 4).ToDictionary(id => id, id => new QuestInfo(id, "Drawn", QuestGoal.Talk) { MinLevel = id == 303 ? 50 : 1 });
        NpcServices emissary = new(new Dictionary<int, int>(), [], new HashSet<int>(), false)
        {
            Pool = new QuestPool(2, quests.Keys, 2) { Item = 1, RedrawItem = 3, MaxRedraws = 1, MaxAccepted = 1 }
        };
        GameCatalog catalog = new(CharacterRules.Default,
            Enumerable.Range(1, 3).ToDictionary(id => id, id => new ItemInfo(id, ItemKind.Other, 10, 0, 0)), new Dictionary<int, MonsterInfo>(),
            new Dictionary<int, NpcServices> { [20] = emissary }, [], quests: quests.GetValueOrDefault);
        NpcSpawn[] npcs = [new(20, 1286, 219.6f, 1130)];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        using (TestClient first = await EnterWorldAsync("test", "Fighter", 1, port: server.Port))
        {
            await LeaveWorldAsync(first);
        }
        Character character = _characters.Find(1)!;
        character.Items = """[{"Bag":0,"Slot":0,"Template":1,"Count":2},{"Bag":0,"Slot":1,"Template":3,"Count":2}]""";
        _characters.Update(character);

        using TestClient client = await EnterAgainAsync();
        (ushort[] drawn, int draws, int accepted) = ReadPool(await WaitForAsync(client, "6A00"));
        await client.SendAsync(client.Encrypt(GameMessage("7C02")));
        await WaitForAsync(client, "2B00"); // The items were stored without their data
        Assert.Equal((2, 1, 0), (drawn.Distinct().Count(), draws, accepted));
        Assert.All(drawn, id => Assert.InRange(id, 300, 302));

        // The same ones in the conversation, and then others for an item, only once.
        await client.SendAsync(client.Encrypt(GameMessage("7802" + "01001084")));
        Assert.Equal(drawn, ReadPool(await WaitForAsync(client, "6A00")).Quests);
        await client.SendAsync(client.Encrypt(GameMessage(Accept(0))));
        Assert.StartsWith("2E00" + "00" + "01" + "01000000" + "03000000", await WaitForAsync(client, "2E00"));
        (drawn, draws, accepted) = ReadPool(await WaitForAsync(client, "6A00"));
        Assert.Equal((2, 2, 0), (drawn.Distinct().Count(), draws, accepted));
        await client.SendAsync(client.Encrypt(GameMessage(Accept(0))));

        // Only what was drawn, and not more than one in a day.
        await client.SendAsync(client.Encrypt(GameMessage(Accept(Enumerable.Range(300, 3).First(id => !drawn.Contains((ushort)id))))));
        await client.SendAsync(client.Encrypt(GameMessage(Accept(drawn[1]))));
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + Convert.ToHexString(BitConverter.GetBytes(drawn[1])), await WaitForAsync(client, "6A00"));
        Assert.StartsWith("2E00" + "00" + "00" + "01000000" + "01000000", await WaitForAsync(client, "2E00"));
        (ushort[] rest, draws, accepted) = ReadPool(await WaitForAsync(client, "6A00"));
        Assert.Equal([drawn[0], 0], rest);
        Assert.Equal((2, 1), (draws, accepted));
        await client.SendAsync(client.Encrypt(GameMessage(Accept(drawn[0]))));
        await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "0C" + "00" + "0000")));
        Assert.Equal(rest, ReadPool(await WaitForAsync(client, "6A00")).Quests);

        // The next day.
        await LeaveWorldAsync(client);
        character = _characters.Find(1)!;
        string today = DateTime.Now.ToString("yyyy-MM-dd"), pools = character.Quests![character.Quests!.IndexOf("Pools")..];
        Assert.Contains(today, pools);
        character.Quests = character.Quests!.Replace(pools, pools.Replace(today, "2020-01-01"));
        _characters.Update(character);
        using TestClient again = await EnterAgainAsync();
        (ushort[] next, draws, accepted) = ReadPool(await WaitForAsync(again, "6A00"));
        Assert.Equal((2, 1, 0), (next.Distinct().Count(), draws, accepted));
        Assert.DoesNotContain(drawn[1], next); // Still doing it

        async Task<TestClient> EnterAgainAsync()
        {
            TestClient client = await ConnectAsync(port: server.Port);
            await client.SendAsync(await client.LoginAsync("test", "secret"));
            await client.ReceiveAsync();
            await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000100")));
            await client.ReceiveAsync();
            await client.SendAsync(client.Encrypt(EnterWorld(1)));
            await client.ReceiveAsync();
            await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "0C" + "00" + "0000")));
            return client;
        }

        static string Accept(int quest) => "7E02" + "07000000" + "10000000" + Convert.ToHexString(BitConverter.GetBytes(quest)) + "02000000" + new string('0', 16);

        // The second pool, in the format of a recorded message.
        static (ushort[] Quests, int Draws, int Accepted) ReadPool(string message)
        {
            byte[] data = Convert.FromHexString(message);
            Assert.StartsWith("6A00" + "64030000" + "0B", message);
            Assert.Equal(6 + 868, data.Length);
            byte[] pools = data[10..];
            Assert.Equal(0, BitConverter.ToUInt16(pools, 0));
            return ([BitConverter.ToUInt16(pools, 20), BitConverter.ToUInt16(pools, 22)], BitConverter.ToUInt16(pools, 0x282), pools[0x341]);
        }
    }

    [Fact]
    public async Task CharactersAreInspectedAndPutBackWhenTooFast()
    {
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [2] = new(2, ItemKind.Weapon, 1, 10, 50, 1) }, new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), []);
        NpcSpawn[] npcs = [new(30, 1286, 219.6f, 1130, IdleAnimation: "休闲动作1")];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient first = await EnterWorldAsync("test", "First", 1, port: server.Port);
        using TestClient second = await EnterWorldAsync("other", "Second", 2, port: server.Port);
        Character wearer = _characters.Find(2)!;
        wearer.Items = """[{"Bag":1,"Slot":0,"Template":2,"Count":1,"Data":"AQI="}]""";
        _characters.Update(wearer);

        await WaitForAsync(first, "1100");
        await first.SendAsync(first.Encrypt(GameMessage("3802" + "09000000"))); // Nobody
        await first.SendAsync(first.Encrypt(GameMessage("3802" + "02000000")));
        Assert.Equal("C600" + "11000000" + "88130000", await WaitForAsync(first, "C600"));
        Assert.Equal("E400" + "02000000" + "00000000" + "1E000000" +
            "01000000" + "00000000" + "02000000" + "0000000000000000" + "01000000" + "0000" + "0200" + "0102", await WaitForAsync(first, "E400"));

        // As recorded, except for the number of the NPC.
        Assert.Equal("2F01" + "01001084" + "01000000" + "B80B0000" + "00" + "00000000" + "09000000" + "D0DDCFD0B6AFD7F731", await WaitForAsync(second, "2F01"));
        Assert.Equal("3001" + "01001084", await WaitForAsync(second, "3001"));

        // 300 m in no time. The others don't see it, and then it continues from the last good place.
        await first.SendAsync(first.Encrypt(GameMessage(StopAt(1584))));
        Assert.Equal("B100" + "0080A044" + "9A995B43" + "00408D44" + "0400", await WaitForAsync(first, "B100"));
        await first.SendAsync(first.Encrypt(GameMessage(StopAt(1300))));
        Assert.StartsWith("2300" + "01000000" + "0080A244", await WaitForAsync(second, "2300", "0D00"));
    }

    [Fact]
    public async Task ItemsStartQuestsAndQuestsGiveReputation()
    {
        QuestInfo[] quests = [new(700, "From an item", QuestGoal.Talk) { Reward = new QuestReward { Reputation = 200, Experience = 100 } },
            new(701, "For the known", QuestGoal.Talk) { Reputation = 200, GivenItems = [new QuestItem(5, 1, Lasts: 3600)] }];
        GameCatalog catalog = new(new CharacterRules(new Dictionary<byte, CharacterClass>(), [1000, 1000]),
            new Dictionary<int, ItemInfo>
            {
                [3] = new(3, ItemKind.Genie, 1, 0, 0, 1 << 23) { GrowthFactor = 0.004f, Skills = [1015], GenieVitality = 8, GenieEnergy = 43 },
                [4] = new(4, ItemKind.QuestStarter, 1, 0, 0) { Quests = [new Drop(700, 1)] },
                [5] = new(5, ItemKind.Other, 1, 0, 0)
            },
            new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>
            {
                [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) { QuestsGiven = new HashSet<int> { 701 }, QuestsTaken = new HashSet<int> { 700 } }
            }, [], quests: id => Array.Find(quests, q => q.Id == id));
        NpcSpawn[] npcs = [new(20, 1286, 219.6f, 1130)];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        const string one = "01000000";
        using TestClient client = await EnterWorldAsync("test", "Reader", 1, port: server.Port, prepare: character =>
        {
            character.Items = """[{"Bag":0,"Slot":6,"Template":4,"Count":1},{"Bag":1,"Slot":23,"Template":3,"Count":1}]""";
        });
        await client.SendAsync(client.Encrypt(GameMessage("7C02")));
        Assert.Equal("A100" + "00000000", await WaitForAsync(client, "A100"));

        // Its energy comes back every second: 1.86 each time. Some time may have passed since the character arrived.
        const string complete = "6C000000" + "BA000000", equip = "4A02" + "0517";
        int[] energies = [.. Enumerable.Range(1, 20).Select(second => second * 186 / 100)];
        string first = await WaitForAsync(client, "0601"), next = await WaitForAsync(client, "0601");
        Assert.EndsWith(complete, first);
        int passed = Array.IndexOf(energies, BitConverter.ToInt32(Convert.FromHexString(first[4..12])));
        Assert.InRange(passed, 0, 10);
        Assert.Equal("0601" + Convert.ToHexString(BitConverter.GetBytes(energies[passed + 1])) + complete, next);

        // It has none when the character starts to use it.
        await client.SendAsync(client.Encrypt(GameMessage(equip)));
        await WaitForAsync(client, "3000" + "0517");
        await client.SendAsync(client.Encrypt(GameMessage(equip)));
        await WaitForAsync(client, "3000" + "0517");
        Assert.Equal("0601" + "01000000" + complete, await WaitForAsync(client, "0601"));

        await client.SendAsync(client.Encrypt(GameMessage("7802" + "01001084")));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "BD020000" + new string('0', 24)))); // Without reputation
        await client.SendAsync(client.Encrypt(GameMessage("7302" + "00" + "0600" + "01000000" + "04000000")));
        Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "BC02", await WaitForAsync(client, "6A00"));
        Assert.Equal("5B00" + "00" + "06" + "04000000" + "0100", await WaitForAsync(client, "5B00" + "00"));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "06000000" + "08000000" + "BC020000" + "00000000")));

        // The genie gains 4 of the 100 of experience, which is what it needs for the next level.
        Assert.Equal("0901" + "00000000" + "03000000" + "02000000" + "0100" + "0000", await WaitForAsync(client, "0901", "1B01"));
        Assert.Equal("1001" + one, await WaitForAsync(client, "1001"));
        Assert.EndsWith("3200" + "00000000" + "0200" + "0100" + new string('0', 16) + "0100" + new string('0', 24) + "204E0000" + "0000000000000000" + "01000000" + "F7030100",
            await WaitForAsync(client, "2800" + "01" + "17"));

        Assert.Equal("9D00" + "C8000000" + "C8000000", await WaitForAsync(client, "9D00"));
        long before = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        // The client may ask twice before the answer. The second time does nothing.
        for (int i = 0; i < 2; i++)
            await client.SendAsync(client.Encrypt(GameMessage("7E02" + "07000000" + "10000000" + "BD020000" + new string('0', 24))));
        string given = await WaitForAsync(client, "9C00", "6A00" + "0F");
        if (given.StartsWith("9C00", StringComparison.Ordinal))
            Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "BD02", await WaitForAsync(client, "6A00" + "0F"));
        else
        {
            Assert.StartsWith("6A00" + "0F000000" + "01" + "00" + "BD02", given);
            given = await WaitForAsync(client, "9C00");
        }
        int end = BitConverter.ToInt32(Convert.FromHexString(given[12..20]));
        Assert.InRange(end, before + 3600, before + 3700);
        await LeaveWorldAsync(client);
        Character stored = _characters.Find(1)!;
        Assert.Equal(200, stored.Reputation);
        Assert.Equal((5, 1, end), Assert.Single(new Inventory(stored, catalog)[Bag.Inventory].Select(i => (i.Template, i.Count, i.Expires))));
    }

    [Fact]
    public async Task CharactersFlyAndRide()
    {
        MountInfo horse = new(50, 2, 1, -1, 10);
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo>
            {
                [1] = new(1, ItemKind.Wings, 1, 1, 1, 1 << 12) { FlySpeed = 1, FastFlySpeed = 2, FlyTime = 900, TimePerElement = 15, Level = 1 },
                [2] = new(2, ItemKind.Egg, 1, 0, 0) { Mount = horse, HatchPrice = 100, RestorePrice = 5 }
            },
            new Dictionary<int, MonsterInfo>(),
            new Dictionary<int, NpcServices> { [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) }, []);
        NpcSpawn[] npcs = [new(20, 1286, 219.6f, 1130)];
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        const string one = "01000000", talker = "01001084";
        using TestClient client = await EnterWorldAsync("test", "Pilot", 1, port: server.Port, prepare: character =>
        {
            character.Money = 250;
            character.Items = """[{"Bag":1,"Slot":12,"Template":1,"Count":1},{"Bag":0,"Slot":5,"Template":2,"Count":1}]""";
        });
        await client.SendAsync(client.Encrypt(GameMessage("7C02")));
        Assert.Equal("F000" + "0A000000", await WaitForAsync(client, "F000"));
        Assert.Equal("EF00" + "0000", await WaitForAsync(client, "EF00"));

        // Takes off. Who comes later also sees it.
        const string wings = "7302" + "01" + "0C00" + "01000000" + one;
        await client.SendAsync(client.Encrypt(GameMessage(wings)));
        Assert.Equal("6000" + one, await WaitForAsync(client, "6000"));
        Assert.Equal("5B00" + "01" + "0C" + one + "0000", await WaitForAsync(client, "5B00"));
        using TestClient other = await EnterWorldAsync("other", "Watcher", 2, port: server.Port);
        string nearby = await WaitForAsync(other, "0400");
        Assert.EndsWith("10000000" + "00000000" + "00000000", nearby);
        await client.SendAsync(client.Encrypt(GameMessage(wings)));
        Assert.Equal("6100" + one, await WaitForAsync(client, "6100"));
        Assert.Equal("6100" + one, await WaitForAsync(other, "6100"));

        // Only an NPC hatches the egg, once.
        string hatch = "7E02" + "1C000000" + "08000000" + "05000000" + "02000000";
        await client.SendAsync(client.Encrypt(GameMessage(hatch)));
        await client.SendAsync(client.Encrypt(GameMessage("7802" + talker)));
        await client.SendAsync(client.Encrypt(GameMessage(hatch)));
        await client.SendAsync(client.Encrypt(GameMessage(hatch)));
        Assert.StartsWith("5200" + "96000000", await WaitForAsync(client, "5200"));
        string pet = await WaitForAsync(client, "E700");
        Assert.StartsWith("E700" + "00000000" + "00000000" + "01000000" + "00000000" + "32000000" + "00000000" + "02000000" + "00000000" + "0000803F" + "0100", pet);
        Assert.Equal(2 * (2 + 4 + 192), pet.Length);
        Assert.Equal("5B00" + "00" + "05" + "02000000" + "0100", await WaitForAsync(client, "5B00"));

        // Rides it and leaves it.
        await client.SendAsync(client.Encrypt(GameMessage("3F02" + "01000000"))); // Does not exist
        await client.SendAsync(client.Encrypt(GameMessage("3F02" + "00000000")));
        Assert.Equal("EB00" + "00000000" + "32000000" + "14000000" + "00000000", await WaitForAsync(client, "EB00"));
        Assert.Equal("E300" + one + "32000000" + "0000", await WaitForAsync(client, "E300"));
        Assert.Equal("3600" + one + "00002040" + "00002041" + "00004040" + "0000C040", await WaitForAsync(client, "3600"));
        Assert.Equal("E900" + "00000000" + "32000000" + "0000000000000000", await WaitForAsync(client, "E900"));
        Assert.Equal("EC00", await WaitForAsync(client, "EC00"));
        Assert.Equal("E300" + one + "32000000" + "0000", await WaitForAsync(other, "E300"));
        await client.SendAsync(client.Encrypt(GameMessage("3E02")));
        Assert.Equal("EA00" + "00000000" + "32000000" + "00", await WaitForAsync(client, "EA00"));
        Assert.Equal("E300" + one + "00000000" + "0000", await WaitForAsync(other, "E300"));
        Assert.Equal("3600" + one + "00000040" + "0000A040" + "00004040" + "0000C040", await WaitForAsync(client, "3600"));

        // Opening the wings stops a mount that is still coming.
        await client.SendAsync(client.Encrypt(GameMessage("3F02" + "00000000")));
        await client.SendAsync(client.Encrypt(GameMessage(wings)));
        Assert.Equal("EC00", await WaitForAsync(client, "EC00", "E300"));

        // Turns the pet into the egg again while riding it, once, and hatches it.
        await client.SendAsync(client.Encrypt(GameMessage(wings)));
        await client.SendAsync(client.Encrypt(GameMessage("3F02" + "00000000")));
        Assert.Equal("E300" + one + "32000000" + "0000", await WaitForAsync(client, "E300"));
        const string restore = "7E02" + "1D000000" + "04000000" + "00000000";
        await client.SendAsync(client.Encrypt(GameMessage(restore)));
        await client.SendAsync(client.Encrypt(GameMessage(restore)));
        Assert.StartsWith("5200" + "91000000", await WaitForAsync(client, "5200"));
        Assert.Equal("E300" + one + "00000000" + "0000", await WaitForAsync(client, "E300"));
        Assert.Equal("E800" + "00000000" + "32000000", await WaitForAsync(client, "E800"));
        Assert.Equal("1F00" + "02000000" + "0000000000000000" + "01000000" + "01000000" + "00" + "00", await WaitForAsync(client, "1F00"));
        await client.SendAsync(client.Encrypt(GameMessage("7E02" + "1C000000" + "08000000" + "00000000" + "02000000")));
        Assert.StartsWith("E700" + "00000000", await WaitForAsync(client, "E700"));

        // Lets the pet go. Everything is kept.
        await client.SendAsync(client.Encrypt(GameMessage("3D02" + "00000000")));
        Assert.Equal("E800" + "00000000" + "32000000", await WaitForAsync(client, "E800"));
        await LeaveWorldAsync(client);
        Character stored = _characters.Find(1)!;
        Assert.Equal(("{}", 45), (stored.Pets, stored.Money));
        Assert.Empty(new Inventory(stored, catalog)[Bag.Inventory]);
    }

    [Fact]
    public async Task SkillsDoTheirDamageAndMonstersUseThem()
    {
        SkillInfo[] skills =
        [
            new(5, 8, SkillType.Attack, [new SkillLevel(1, 3, 0, 10, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(50))
                { Attack = new AttackEffect(false) { Base = 200, Equipment = 50, Extra = 5, Later = 1000, Seconds = 3, Icon = 17 } }]),
            new(9, 127, SkillType.Attack, [new SkillLevel(0, 0, 0, 0, TimeSpan.FromMilliseconds(500), TimeSpan.FromMilliseconds(600))])
        ];
        NpcSpawn[] npcs = [new(10, 1285, 219.6f, 1130, Health: 200, Experience: 7, RespawnSeconds: 60)];
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [2] = new(2, ItemKind.Weapon, 1, 10, 50, 1) { Damage = 30, MaxDamage = 30, AttackInterval = 1, AttackRange = 3 } },
            new Dictionary<int, MonsterInfo>
            {
                [10] = new(10, 25, 1, 1) { Damage = 4, MaxDamage = 4, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 4, Skills = [9, 77] }
            }, new Dictionary<int, NpcServices>(), [], id => Array.Find(skills, s => s.Id == id));
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, npcs, catalog, NullLoggerFactory.Instance));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port, prepare: character =>
        {
            character.Spirit = 3;
            character.Items = """[{"Bag":1,"Slot":0,"Template":2,"Count":1}]""";
        });
        using TestClient other = await EnterWorldAsync("other", "Watcher", 2, port: server.Port);
        const string monster = "01001084", one = "01000000", skill = "05000000";
        await client.SendAsync(client.Encrypt(GameMessage("1A03" + skill)));
        Assert.Equal("5E00" + "03000000", await WaitForAsync(client, "5E00"));

        // The weapon gives 30 * (1 + 5 / 150) = 31, so 2 * 31 + 30 / 2 + 5 = 82.
        await client.SendAsync(client.Encrypt(GameMessage("7202" + skill + "00" + "01" + monster)));
        Assert.StartsWith("8E00" + monster + skill + "5200000000000000", await WaitForAsync(client, "8E00"));
        Assert.StartsWith("8F00" + one + monster + skill + "5200000000000000", await WaitForAsync(other, "8F00"));
        Assert.Equal("7C00" + monster + "0040" + new string('0', 68), await WaitForAsync(client, "7C00"));
        Assert.StartsWith("7D00" + monster + "0100" + "1100" + "0000" + "0100", await WaitForAsync(other, "7D00"));
        Assert.Equal("7B00", await WaitForAsync(client, "7B00"));

        // It answers with its own skill: 4 * 2.5, and the defense takes a little.
        Assert.Equal("5500" + monster + one + "09000000" + "5802" + "01", await WaitForAsync(client, "5500" + monster));
        string hit = await WaitForAsync(client, "9000");
        Assert.StartsWith("9000" + monster + "09000000" + "0900000000000000" + "7F", hit);
        Assert.Equal(2 * (2 + 23), hit.Length);
        Assert.StartsWith("8F00" + monster + one + "09000000" + "0900000000000000", await WaitForAsync(other, "8F00"));

        // Bleeding ends it.
        Assert.Equal("7A00" + monster + "E803000000000000", await WaitForAsync(client, "7A00"));
        Assert.Equal("5B02" + one + monster + "E803000000000000" + skill, await WaitForAsync(client, "5B02"));
        Assert.Equal("1400" + monster + one, await WaitForAsync(client, "1400"));
        Assert.Equal("2400" + "07000000" + "00000000", await WaitForAsync(client, "2400"));
    }

    /// <summary>Logs in, creates the character and enters the world.</summary>
    /// <param name="prepare">Changes the character before it enters.</param>
    private async Task<TestClient> EnterWorldAsync(string user, string character, int id, bool withNpcs = false, int? port = null, Action<Character>? prepare = null)
    {
        TestClient client = await ConnectAsync(withNpcs: withNpcs, port: port);
        await client.SendAsync(await client.LoginAsync(user, "secret"));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(CreateRole(character)));
        await client.ReceiveAsync();
        if (prepare != null)
        {
            Character created = _characters.Find(id)!;
            prepare(created);
            _characters.Update(created);
        }
        await client.SendAsync(client.Encrypt(Convert.FromHexString("4605" + id.ToString("X8") + "00")));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(EnterWorld(id)));
        await client.ReceiveAsync(); // Faction
        await client.ReceiveAsync(); // Position and status
        return client;
    }

    /// <returns>The only message of the next packet, in hex.</returns>
    private static async Task<string> ReceiveGameMessageAsync(TestClient client)
    {
        PacketReader packet = new(await client.ReceiveAsync());
        Assert.Equal(0u, packet.ReadCompactUInt());
        PacketReader container = new(packet.ReadOctets());
        Assert.Equal(0x22, container.ReadByte());
        PacketReader message = new(container.ReadOctets());
        Assert.Equal(0, container.Remaining);
        return Convert.ToHexString(message.ReadOctets());
    }

    /// <returns>All the messages of the next packet, in hex.</returns>
    private static async Task<string[]> ReceiveGameMessagesAsync(TestClient client)
    {
        PacketReader packet = new(await client.ReceiveAsync());
        Assert.Equal(0u, packet.ReadCompactUInt());
        PacketReader container = new(packet.ReadOctets());
        List<string> messages = [];
        while (container.Remaining > 0)
        {
            Assert.Equal(0x22, container.ReadByte());
            messages.Add(Convert.ToHexString(new PacketReader(container.ReadOctets()).ReadOctets()));
        }
        return [.. messages];
    }

    private static string StopAt(float x, float height = 219.60785f)
    {
        return "5C02" + Convert.ToHexString(BitConverter.GetBytes(x)) + Convert.ToHexString(BitConverter.GetBytes(height)) + "00408D44" + "4408" + "77" + "28" + "0400" + "2001";
    }

    private static byte[] GameMessage(string content)
    {
        PacketWriter body = new();
        body.WriteOctets(Convert.FromHexString(content));
        PacketWriter packet = new();
        packet.WriteCompactUInt((uint)PacketId.GameDataRequest);
        packet.WriteOctets(body.Written);
        return packet.Written.ToArray();
    }

    private static (int Slot, string Name) ParseRoleList(byte[] body)
    {
        PacketReader reader = new(body);
        reader.ReadInt32();
        int slot = reader.ReadInt32();
        reader.ReadBytes(8);
        if (reader.ReadCompactUInt() == 0)
            return (slot, "");
        return (slot, new CharacterInfo(reader.ReadBytes((uint)reader.Remaining)).Name);
    }

    private static List<(int Id, int Size)> ParseGameData(byte[] data)
    {
        PacketFramer framer = new();
        framer.Append(data);
        Assert.True(framer.TryRead(out RawPacket packet));
        Assert.Equal(PacketId.GameData, packet.Id);
        List<(int, int)> items = [];
        PacketReader reader = new(packet.Body);
        while (reader.Remaining > 0)
        {
            Assert.Equal(0x22, reader.ReadByte());
            PacketReader item = new(new PacketReader(reader.ReadOctets()).ReadOctets());
            items.Add((item.ReadUInt16LittleEndian(), item.Remaining));
        }
        return items;
    }

    private static byte[] EnterWorld(int characterId)
    {
        return Convert.FromHexString("4818" + characterId.ToString("X8") + new string('0', 40));
    }

    // The layout sent by the 1.8.7 client, with less data.
    private static byte[] CreateRole(string name)
    {
        PacketWriter body = new();
        body.WriteUInt32(1);
        body.WriteUInt32(0);
        body.WriteInt32(-1);                    // Id
        body.WriteBytes([0, 0, 8]);             // Gender, race and class
        body.WriteInt32(1);                     // Level
        body.WriteInt32(0);
        body.WriteOctets(Encoding.Unicode.GetBytes(name));
        body.WriteOctets([1, 2, 3]);            // Appearance
        body.WriteCompactUInt(1);               // Equipment
        body.WriteBytes(new byte[37]);
        body.WriteBytes(new byte[29]);          // Status, times, position and map
        body.WriteBytes(new byte[7]);           // Unknown

        PacketWriter packet = new();
        packet.WriteCompactUInt((uint)PacketId.CreateRole);
        packet.WriteOctets(body.Written);
        return packet.Written.ToArray();
    }

    private static void AssertStartsWith(string expected, byte[] actual)
    {
        Assert.StartsWith(expected, Convert.ToHexString(actual));
    }

    private static byte[] RoleListRequest => Convert.FromHexString("520C0000000100000000FFFFFFFF");

    private static byte[] Hash(string password) => SHA256.HashData(Encoding.ASCII.GetBytes(password));

    private async Task<TestClient> ConnectAsync(bool showLastLogin = false, bool withNpcs = false, int? port = null)
    {
        TestClient client = new() { ShowLastLogin = showLastLogin };
        await client.ConnectAsync(port ?? (withNpcs ? _listenerWithNpcs : _listener).Port);
        byte[] challenge = await client.ReceiveAsync();
        Assert.Equal((byte)PacketId.Challenge, challenge[0]);
        return client;
    }

    private sealed class TestClient : IDisposable
    {
        private static readonly byte[] Key = [.. Enumerable.Range(0, 16).Select(i => (byte)i)];

        private readonly TcpClient _tcp = new() { NoDelay = true };
        private readonly MppcDecompressor _decompressor = new();

        /// <summary>Messages that were received and not looked at yet.</summary>
        public Queue<string> Pending { get; } = [];

        /// <summary>What <see cref="WaitForAsync"/> skipped.</summary>
        public List<string> Skipped { get; } = [];

        private readonly PacketFramer _framer = new();
        private Rc4? _output;
        private Rc4? _input;
        private uint _accountId = 1;

        public bool ShowLastLogin { get; init; }

        public Task ConnectAsync(int port) => _tcp.ConnectAsync(IPAddress.Loopback, port);

        public Task SendLoginAsync(string user, string password)
        {
            PacketWriter body = new();
            body.WriteOctets(Encoding.ASCII.GetBytes(user));
            body.WriteOctets(Hash(password));
            return SendAsync([(byte)PacketId.Login, (byte)body.Written.Length, .. body.Written]);
        }

        /// <returns>The encrypted packet that completes the login, not sent yet.</returns>
        public async Task<byte[]> LoginAsync(string user, string password)
        {
            await SendLoginAsync(user, password);
            byte[] reply = await ReceiveAsync();
            Assert.Equal("021210", Convert.ToHexString(reply[..3]));
            _output = new Rc4(SessionKeys.Derive(user, Hash(password), reply.AsSpan(3, 16)));
            _input = new Rc4(SessionKeys.Derive(user, Hash(password), Key));
            return Encrypt([0x02, 0x12, 0x10, .. Key, 0x00]);
        }

        public byte[] Encrypt(byte[] packet)
        {
            // The client hides the numbers of these with the one of the account. The tests write them as the first account does.
            if (packet[0] == (byte)PacketId.GameDataRequest)
            {
                PacketReader reader = new(packet);
                for (int i = 0; i < 3; i++)
                    reader.ReadCompactUInt();
                packet[^reader.Remaining] ^= (byte)(_accountId ^ 1);
            }
            _output!.Transform(packet);
            return packet;
        }

        public Task SendAsync(byte[] data) => _tcp.GetStream().WriteAsync(data).AsTask();

        /// <returns>The next packet, decoded. Empty when the server disconnected.</returns>
        public async Task<byte[]> ReceiveAsync()
        {
            while (true)
            {
                while (_framer.TryRead(out RawPacket packet))
                {
                    if (packet.Id == PacketId.OnlineAnnounce)
                        _accountId = new PacketReader(packet.Body).ReadUInt32();
                    // It comes with the first character list, so many tests would have to expect it.
                    if (packet.Id == PacketId.LastLoginInfo && !ShowLastLogin)
                        continue;
                    PacketWriter whole = new();
                    whole.WriteCompactUInt((uint)packet.Id);
                    whole.WriteOctets(packet.Body);
                    return whole.Written.ToArray();
                }

                byte[] buffer = new byte[1024];
                int count = await _tcp.GetStream().ReadAsync(buffer).AsTask().WaitAsync(TimeSpan.FromSeconds(10));
                if (count == 0)
                    return [];
                byte[] data = buffer[..count];
                _input?.Transform(data);
                _framer.Append(_input == null ? data : _decompressor.DecompressPart(data));
            }
        }

        public void Dispose() => _tcp.Dispose();
    }
}
