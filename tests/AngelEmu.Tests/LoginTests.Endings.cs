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
using System.Text.Json.Nodes;
using AngelEmu.Network;
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>What ends by itself: items that only last for some time, and charms.</summary>
public sealed partial class LoginTests
{
    private const int End = 2_000_000_000;
    private const string EndNumber = "00943577"; // As in the messages of the game

    [Fact]
    public async Task ItemsDisappearWhenTheirTimeEnds()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character => character.Items = $$"""
            [{"Slot":0,"Template":1,"Count":2,"Expires":1000},{"Slot":1,"Template":1,"Count":3,"Expires":{{End}}},{"Slot":2,"Template":1,"Count":4},
            {"Bag":3,"Slot":0,"Template":1,"Count":5,"Expires":1000}]
            """);

        // The server looks every 5 seconds.
        for (int i = 0; i < 10 && !client.Pending.Any(m => m.StartsWith("2E00", StringComparison.Ordinal)); i++)
        {
            await Task.Delay(1000);
            await WaitUntilStoredAsync(client);
        }
        Assert.Equal("2E00" + "00" + "00" + "02000000" + "01000000" + "0D", await FindAsync(client, "2E00"));
        await WaitUntilStoredAsync(client);
        // Also the one of the storage, but the client did not open it.
        Assert.DoesNotContain(client.Pending, m => m.StartsWith("2E00", StringComparison.Ordinal));
        Inventory stored = new(_characters.Find(1)!, ServiceCatalog);
        Assert.Equal([(1, 3, End), (2, 4, 0)], stored[Bag.Inventory].Select(i => (i.Slot, i.Count, i.Expires)));
        Assert.Empty(stored[(Bag)3]);
    }

    [Fact]
    public async Task ItemsKeepTheirEndOnTheGround()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
            character.Items = $$"""[{"Slot":0,"Template":1,"Count":2,"Expires":{{End}}},{"Slot":1,"Template":1,"Count":3}]""");

        await AskAsync(client, GameDataRequest.DropItem, "00" + "02000000");
        string item = (await FindAsync(client, "1200"))[4..12];
        await AskAsync(client, GameDataRequest.PickUpAll, "01000000" + item + "01000000");
        // Not with the ones that never end.
        Assert.Equal("1F00" + "01000000" + EndNumber + "00000000" + "02000000" + "02000000" + "00" + "00", await FindAsync(client, "1F00"));
    }

    [Fact]
    public async Task CharmsRecoverUntilTheyAreEmpty()
    {
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>
        {
            [30] = new(30, ItemKind.HealthCharm, 1, 5, 10, 1L << 20) { Charm = new Charm(1000, 0.5f, TimeSpan.FromSeconds(10)) },
            [31] = new(31, ItemKind.ManaCharm, 1, 5, 10, 1L << 21) { Charm = new Charm(1, 0.5f, TimeSpan.FromSeconds(10)) }
        }, new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), []);
        Assert.Equal("E8030000" + "0000003F", Convert.ToHexString(catalog.FindItem(30)!.CreateData()));
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            (character.Health, character.Mana) = (40, 40);
            character.Items = $$"""
                [{"Bag":1,"Slot":20,"Template":30,"Count":1,"Data":"{{Convert.ToBase64String(catalog.FindItem(30)!.CreateData())}}"},
                {"Bag":1,"Slot":21,"Template":31,"Count":1,"Data":"{{Convert.ToBase64String(catalog.FindItem(31)!.CreateData())}}"}]
                """;
        });

        // All that was missing from the 100, and only what the other one had.
        Assert.Equal("C600" + "18000000" + "10270000", await FindAsync(client, "C600"));
        Assert.EndsWith("0800" + "AC030000" + "0000003F", await FindAsync(client, "2800" + "01" + "14"));
        Assert.Equal("C600" + "19000000" + "10270000", await FindAsync(client, "C600"));
        Assert.Equal("2E00" + "01" + "15" + "01000000" + "1F000000" + "0C", await FindAsync(client, "2E00"));
        await WaitUntilStoredAsync(client);
        Assert.Equal([(20, "AC0300000000003F")], new Inventory(_characters.Find(1)!, catalog)[Bag.Equipment].Select(i => (i.Slot, Convert.ToHexString(i.Data))));
        await LeaveWorldAsync(client);
        Assert.Equal(100, _characters.Find(1)!.Health);
    }

    [Fact]
    public async Task QuestsCanBeLimitedInEachPeriod()
    {
        QuestInfo[] quests =
        [
            new(700, "Twice a day", QuestGoal.Wait) { Period = QuestPeriod.Day, MaxTimes = 2, IsAutomatic = true, IsRecorded = false, CanRepeat = true, EndsAtNpc = false, Reward = new QuestReward { Money = 10 } },
            new(701, "Only once", QuestGoal.Wait) { Price = 1, MaxTimes = 1, IsAutomatic = true, IsRecorded = false, CanRepeat = true, EndsAtNpc = false, Reward = new QuestReward { Money = 10 } }
        ];
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), [],
            quests: id => Array.Find(quests, q => q.Id == id));
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], catalog, NullLoggerFactory.Instance));
        using (TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character => character.Money = 100))
        {
            for (int i = 0; i < 3; i++)
                await DoQuestsAsync(client);
            await LeaveWorldAsync(client);
        }
        Assert.Equal(100 + 10 + 10 - 1 + 10, _characters.Find(1)!.Money);

        // The client only knows it from the list of the finished ones, even if it does not keep them there.
        using (TestClient client = await ConnectAsync(port: server.Port))
        {
            Assert.Contains("0C000000" + "0200" + "0100" + "BC02" + "00" + "02" + "BD02" + "00" + "01", await EnterAloneAsync(client));
            await LeaveWorldAsync(client);
        }

        Character character = _characters.Find(1)!;
        JsonNode stored = JsonNode.Parse(character.Quests!)!;
        foreach (string id in new[] { "700", "701" })
            stored["Times"]![id] = DateTimeOffset.Now.AddDays(-1);
        character.Quests = stored.ToJsonString();
        _characters.Update(character);
        using (TestClient client = await ConnectAsync(port: server.Port))
        {
            await EnterAloneAsync(client);
            await DoQuestsAsync(client);
            await LeaveWorldAsync(client);
        }
        Assert.Equal(129 + 10, _characters.Find(1)!.Money);
        Assert.Equal((1, 1), ((int)JsonNode.Parse(_characters.Find(1)!.Quests!)!["Counts"]!["700"]!, (int)JsonNode.Parse(_characters.Find(1)!.Quests!)!["Counts"]!["701"]!));

        async Task<string> EnterAloneAsync(TestClient client)
        {
            await client.SendAsync(await client.LoginAsync("test", "secret"));
            await client.ReceiveAsync();
            await client.SendAsync(client.Encrypt(Convert.FromHexString("46050000000100")));
            await client.ReceiveAsync();
            await client.SendAsync(client.Encrypt(EnterWorld(1)));
            await client.SendAsync(client.Encrypt(GameMessage("7C02")));
            return await FindAsync(client, "6900");
        }

        static async Task DoQuestsAsync(TestClient client)
        {
            foreach (string id in new[] { "BC02", "BD02" })
            {
                await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "04" + "00" + id)));
                await client.SendAsync(client.Encrypt(GameMessage("6A02" + "04000000" + "01" + "00" + id)));
            }
        }
    }
}
