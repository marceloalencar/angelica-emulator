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
public sealed class LoginTests : IAsyncLifetime
{
    private static readonly ServerInfo Server = new([1, 2, 3], false, true, true, true, 1.5);

    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly AccountStore _accounts;
    private readonly CharacterStore _characters;
    private readonly ClientListener _listener;
    private Task _running = Task.CompletedTask;

    public LoginTests()
    {
        _accounts = new AccountStore(_folder.File("test.db"));
        _characters = new CharacterStore(_folder.File("test.db"));
        _listener = new ClientListener(0, Server, _accounts, _characters, NullLoggerFactory.Instance);
    }

    public Task InitializeAsync()
    {
        Assert.True(_accounts.TryCreate("test", Hash("secret")));
        _listener.Start();
        _running = _listener.RunAsync(_stop.Token);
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
    public void StoredTimesAreUtc()
    {
        _accounts.RecordLogin(_accounts.Authenticate("test", Hash("secret"))!);
        DateTimeOffset stored = _accounts.Authenticate("test", Hash("secret"))!.LastLoginAt!.Value;
        Assert.Equal(DateTimeOffset.UtcNow, stored, TimeSpan.FromMinutes(1));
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

    private async Task<TestClient> ConnectAsync(bool showLastLogin = false)
    {
        TestClient client = new() { ShowLastLogin = showLastLogin };
        await client.ConnectAsync(_listener.Port);
        byte[] challenge = await client.ReceiveAsync();
        Assert.Equal((byte)PacketId.Challenge, challenge[0]);
        return client;
    }

    private sealed class TestClient : IDisposable
    {
        private static readonly byte[] Key = [.. Enumerable.Range(0, 16).Select(i => (byte)i)];

        private readonly TcpClient _tcp = new() { NoDelay = true };
        private readonly MppcDecompressor _decompressor = new();
        private readonly PacketFramer _framer = new();
        private Rc4? _output;
        private Rc4? _input;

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
                _framer.Append(_input == null ? data : _decompressor.Decompress(data));
            }
        }

        public void Dispose() => _tcp.Dispose();
    }
}
