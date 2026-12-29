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
using AngelEmu.Network;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>What the players exchange with each other.</summary>
public sealed partial class LoginTests
{
    private const string FirstId = "00000001", SecondId = "00000002", NoNumber = "00000000";
    private const string TradeIds = "00000001" + NoNumber + NoNumber;

    // The second one cannot be traded, and only the first can share a slot.
    private static readonly GameCatalog TradeCatalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>
    {
        [1] = new(1, ItemKind.Other, 10, 5, 10),
        [2] = new(2, ItemKind.Other, 1, 5, 10) { Flags = ItemFlags.CannotTrade },
        [3] = new(3, ItemKind.Weapon, 1, 5, 10)
    }, new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>
    {
        [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) { HasMailbox = true }
    }, []);

    [Fact]
    public async Task PlayersTrade()
    {
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], TradeCatalog, NullLoggerFactory.Instance));
        (TestClient first, TestClient second) = await StartTradeAsync(server.Port);
        using TestClient _ = first, __ = second;

        await SendPacketAsync(first, "8FA4", TradeIds + Traded(1, 0, 3) + "00000064");
        Assert.EndsWith(NoNumber + "00000001" + FirstId + NoNumber + NoNumber + Traded(1, 0, 3) + "00000064", await FindAsync(first, "=8FA5"));
        Assert.EndsWith(Traded(1, 0, 3) + "00000064", await FindAsync(second, "=8FA5"));
        await SendPacketAsync(first, "8FA6", TradeIds + Traded(1, 0, 1) + NoNumber);
        Assert.EndsWith(NoNumber + "00000001" + FirstId + NoNumber + NoNumber + Traded(1, 0, 1) + NoNumber, await FindAsync(second, "=8FA7"));

        // More than there are, more money than there is, and one that cannot be traded.
        foreach (string refused in new[] { Traded(1, 0, 4) + NoNumber, Traded(0, 0, 0) + "000003E8", Traded(2, 1, 1) + NoNumber })
        {
            await SendPacketAsync(first, "8FA4", TradeIds + refused);
            Assert.Contains("0000004A" + "00000001" + FirstId, await FindAsync(first, "=8FA5"));
        }

        // The other one gives a weapon, which keeps its attributes and its end.
        await SendPacketAsync(second, "8FA4", TradeIds + Traded(3, 4, 1) + NoNumber);
        Assert.EndsWith("020102" + NoNumber + End.ToString("X8") + new string('0', 24) + NoNumber, await FindAsync(first, "=8FA5"));
        await SendPacketAsync(first, "8FAA", TradeIds);
        Assert.EndsWith("0000004C" + "00000001" + FirstId + NoNumber + NoNumber, await FindAsync(second, "=8FAB"));
        await SendPacketAsync(second, "8FAA", TradeIds);
        Assert.EndsWith("0000004D" + "00000001" + SecondId + NoNumber + NoNumber, await FindAsync(first, "=8FAB140000004D"));
        await SendPacketAsync(second, "8FAC", TradeIds);
        Assert.EndsWith("00000051" + "00000001" + SecondId + NoNumber + NoNumber, await FindAsync(first, "=8FAD"));
        await SendPacketAsync(first, "8FAC", TradeIds);
        Assert.EndsWith("00000050" + "00000001" + FirstId + NoNumber + NoNumber, await FindAsync(first, "=8FAD"));
        Assert.Equal("=8FB00D" + "00000001" + "01" + FirstId + NoNumber, await FindAsync(first, "=8FB0"));
        // Not message 0x51, which makes the client crash.
        Assert.Equal("1F00" + "03000000" + EndNumber + NoNumber + "01000000" + "01000000" + "00" + "02", await FindAsync(first, "1F00"));
        Assert.Equal("5000" + "64000000", await FindAsync(second, "5000"));

        await FindAsync(second, "=8FB0");
        Assert.Equal(400, _characters.Find(1)!.Money);
        Assert.Equal(600, _characters.Find(2)!.Money);
        Assert.Contains($"\"Slot\":2,\"Template\":3,\"Count\":1,\"Data\":\"AQI=\",\"Expires\":{End}", _characters.Find(1)!.Items);
        Assert.Contains("\"Slot\":0,\"Template\":1,\"Count\":3", _characters.Find(1)!.Items);
        Assert.Contains("\"Slot\":0,\"Template\":1,\"Count\":2", _characters.Find(2)!.Items);
        Assert.DoesNotContain("\"Template\":3", _characters.Find(2)!.Items);
    }

    [Fact]
    public async Task TradesDoNotAlwaysComplete()
    {
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], TradeCatalog, NullLoggerFactory.Instance));
        (TestClient first, TestClient second) = await StartTradeAsync(server.Port, character =>
        {
            // A full bag.
            if (character.Id == 2)
                character.Items = "[" + string.Join(',', Enumerable.Range(0, 32).Select(i => $$"""{"Bag":0,"Slot":{{i}},"Template":3,"Count":1}""")) + "]";
        });
        using TestClient _ = first, __ = second;

        await SendPacketAsync(first, "8FA4", TradeIds + Traded(1, 0, 3) + NoNumber);
        await SendPacketAsync(first, "8FAA", TradeIds);
        await FindAsync(second, "=8FAB140000004C");
        await SendPacketAsync(second, "8FAA", TradeIds);
        await FindAsync(first, "=8FAB1400000054");

        // It can go on when the other one gives something too.
        await SendPacketAsync(second, "8FA4", TradeIds + Traded(3, 4, 1) + NoNumber);
        await FindAsync(first, "=8FA53D" + NoNumber + "00000001" + SecondId);
        await SendPacketAsync(first, "8FAA", TradeIds);
        await SendPacketAsync(second, "8FAA", TradeIds);
        await FindAsync(first, "=8FAB140000004D");
        await SendPacketAsync(first, "8FA8", TradeIds + Traded(2, 1, 1) + "05");
        Assert.EndsWith(NoNumber + "00000001" + FirstId + NoNumber + "01" + "00000001" + "05", await FindAsync(first, "=8FA9"));
        await SendPacketAsync(first, "8FAE", TradeIds);
        Assert.EndsWith(NoNumber + "00000001" + FirstId + NoNumber + NoNumber, await FindAsync(second, "=8FAF"));
        Assert.Equal("=8FB00D" + "00000001" + "01" + FirstId + NoNumber, await FindAsync(second, "=8FB0"));
        Assert.Contains("\"Slot\":0,\"Template\":1,\"Count\":5", _characters.Find(1)!.Items);
        Assert.Equal(500, _characters.Find(1)!.Money);

        // The other one refuses, and then leaves in the middle.
        await SendPacketAsync(first, "8FA1", FirstId + NoNumber + SecondId);
        await FindAsync(second, "=8FA3");
        await SendPacketAsync(second, "8FA3", FirstId + "00000045");
        Assert.EndsWith("0000004A" + NoNumber + SecondId + NoNumber + NoNumber, await FindAsync(first, "=8FA2"));
        await SendPacketAsync(first, "8FA1", FirstId + NoNumber + SecondId);
        await FindAsync(second, "=8FA3");
        await SendPacketAsync(second, "8FA3", FirstId + NoNumber);
        await FindAsync(first, "=8FA21400000000");
        second.Dispose();
        Assert.Equal("=8FB00D" + "00000002" + "00" + SecondId + NoNumber, await FindAsync(first, "=8FB00D00000002"));
    }

    // The items without their data: template, slot, count, limit, attributes and 5 more numbers.
    private static string Traded(int template, int slot, int count)
    {
        return $"{template:X8}{slot:X8}{count:X8}{count:X8}" + "00" + new string('0', 40);
    }

    private static Task SendPacketAsync(TestClient client, string id, string body)
    {
        return client.SendAsync(client.Encrypt(Convert.FromHexString(id + (body.Length / 2).ToString("X2") + body)));
    }

    private async Task<(TestClient First, TestClient Second)> StartTradeAsync(int port, Action<AngelEmu.Persistence.Character>? prepare = null)
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: port, prepare: character =>
        {
            character.Money = 500;
            character.Items = character.Id == 1
                ? """[{"Bag":0,"Slot":0,"Template":1,"Count":5},{"Bag":0,"Slot":1,"Template":2,"Count":1}]"""
                : $$"""[{"Bag":0,"Slot":4,"Template":3,"Count":1,"Data":"AQI=","Expires":{{End}}}]""";
            prepare?.Invoke(character);
        });
        await SendPacketAsync(first, "8FA1", FirstId + NoNumber + SecondId);
        Assert.Equal("=8FA310" + "80000001" + SecondId + NoNumber + FirstId, await FindAsync(second, "=8FA3"));
        await SendPacketAsync(second, "8FA3", FirstId + NoNumber);
        Assert.Equal("=8FA214" + NoNumber + "00000001" + SecondId + NoNumber + NoNumber, await FindAsync(first, "=8FA2"));
        Assert.Equal("=8FA214" + NoNumber + "00000001" + FirstId + NoNumber + NoNumber, await FindAsync(second, "=8FA2"));
        return (first, second);
    }
}
