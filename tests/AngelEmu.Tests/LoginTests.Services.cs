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

/// <summary>What the NPCs do for the characters, besides the shops.</summary>
public sealed partial class LoginTests
{
    private const string ServiceNpc = "01001084";

    private static readonly GameCatalog ServiceCatalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>
    {
        [1] = new(1, ItemKind.Material, 10, 5, 10),
        [2] = new(2, ItemKind.Fashion, 1, 5, 10, 1 << 13) { Level = 1, Gender = 0, Flags = ItemFlags.CannotDrop | ItemFlags.CannotSell },
        [3] = new(3, ItemKind.Fashion, 1, 5, 10, 1 << 13) { Level = 1, Gender = 1 },
        [4] = new(4, ItemKind.Weapon, 1, 5, 10, 1) { Durability = 1, Damage = 1, MaxDamage = 1, AttackInterval = 1, AttackRange = 3 }
    }, new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>
    {
        [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) { HasStorage = true }
    }, []);

    private ClientListener ListenWithServices()
    {
        return new ClientListener(0, Server, _accounts, _characters, [new(20, 1285, 219.6f, 1130)], ServiceCatalog, NullLoggerFactory.Instance);
    }

    /// <summary>The server stores the character right after its answer, and only then reads the next request.</summary>
    private static async Task WaitUntilStoredAsync(TestClient client)
    {
        await AskAsync(client, GameDataRequest.Cash, "");
        await FindAsync(client, "FD00");
    }

    [Fact]
    public async Task NpcsKeepItemsAndMoney()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            character.Money = 1000;
            character.Items = """[{"Bag":0,"Slot":0,"Template":1,"Count":5},{"Bag":0,"Slot":1,"Template":2,"Count":1},{"Bag":0,"Slot":2,"Template":4,"Count":1}]""";
        });

        // Only next to the NPC.
        await AskAsync(client, GameDataRequest.StorageContent, "00" + "01");
        Assert.Equal("1900" + "0E000000", await FindAsync(client, "1900"));
        await AskAsync(client, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(client, GameDataRequest.NpcService, "0F000000" + "04000000" + "00000000");
        Assert.Equal("8200" + "00" + "2000" + "2000" + "2000", await FindAsync(client, "8200"));
        await AskAsync(client, GameDataRequest.StorageContent, "00" + "01");
        foreach (string bag in new[] { "03", "04", "05" })
            Assert.StartsWith("2B00" + bag + "20", await FindAsync(client, "2B00" + bag));
        Assert.Equal("8400" + "00" + "00000000", await FindAsync(client, "8400"));

        // Some to the main one and some to the one for materials, where the clothes don't fit.
        await AskAsync(client, GameDataRequest.PutInStorage, "03" + "00" + "07" + "02000000");
        Assert.Equal("8800" + "03" + "00" + "07" + "02000000", await FindAsync(client, "8800"));
        await AskAsync(client, GameDataRequest.PutInStorage, "04" + "01" + "00" + "01000000");
        await AskAsync(client, GameDataRequest.PutInStorage, "04" + "00" + "00" + "03000000");
        Assert.Equal("8800" + "04" + "00" + "00" + "03000000", await FindAsync(client, "8800"));
        await AskAsync(client, GameDataRequest.ExchangeStorageAndInventory, "05" + "03" + "01");
        Assert.Equal("8700" + "05" + "03" + "01", await FindAsync(client, "8700"));
        await AskAsync(client, GameDataRequest.ExchangeStorageItems, "03" + "07" + "08");
        Assert.Equal("8500" + "03" + "07" + "08", await FindAsync(client, "8500"));
        await AskAsync(client, GameDataRequest.MoveStorageItem, "03" + "08" + "09" + "01000000");
        Assert.Equal("8600" + "03" + "08" + "09" + "01000000", await FindAsync(client, "8600"));
        await AskAsync(client, GameDataRequest.TakeFromStorage, "03" + "09" + "05" + "01000000");
        Assert.Equal("8900" + "03" + "09" + "05" + "01000000", await FindAsync(client, "8900"));

        // More than there is, and then the right amounts.
        await AskAsync(client, GameDataRequest.MoveStorageMoney, "00" + "E9030000" + "00000000");
        await AskAsync(client, GameDataRequest.MoveStorageMoney, "00" + "84030000" + "00000000");
        Assert.Equal("8A00" + "00" + "7CFCFFFF" + "84030000", await FindAsync(client, "8A00"));
        await AskAsync(client, GameDataRequest.MoveStorageMoney, "00" + "00000000" + "64000000");
        Assert.Equal("8A00" + "00" + "64000000" + "9CFFFFFF", await FindAsync(client, "8A00"));

        // Only closes once.
        await AskAsync(client, GameDataRequest.CancelAction, "");
        await AskAsync(client, GameDataRequest.CancelAction, "");
        Assert.Equal("8300" + "00", await FindAsync(client, "8300"));
        await WaitUntilStoredAsync(client);
        Assert.DoesNotContain(client.Pending, m => m.StartsWith("8300"));

        AngelEmu.Persistence.Character stored = _characters.Find(1)!;
        Assert.Equal((200, 800), (stored.Money, stored.StoredMoney));
        Inventory inventory = new(stored, ServiceCatalog);
        Assert.Equal((1, 1, 3, 1), (inventory.Find(Bag.Inventory, 5)!.Count, inventory.Find(Bag.Storage, 8)!.Count,
            inventory.Find(Bag.MaterialStorage, 0)!.Count, inventory.Find(Bag.FashionStorage, 3)!.Count));
    }

    [Fact]
    public async Task PlayersWearFashionClothes()
    {
        await using RunningListener server = new(ListenWithServices());
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: server.Port, prepare: character =>
            character.Items = """[{"Bag":0,"Slot":0,"Template":2,"Count":1,"Data":"AQAAAB98AAA="},{"Bag":0,"Slot":1,"Template":3,"Count":1}]""");
        using TestClient _ = first, __ = second;
        const string clothes = "02000000" + "1F7C"; // With their color

        await AskAsync(first, GameDataRequest.DropItem, "00" + "01000000");
        Assert.Equal("1900" + "60000000", await FindAsync(first, "1900"));
        await AskAsync(first, GameDataRequest.Equip, "01" + "0D"); // For the other gender
        Assert.Equal("1900" + "08000000", await FindAsync(first, "1900"));
        await AskAsync(first, GameDataRequest.Equip, "00" + "0D");
        Assert.StartsWith("3000" + "00" + "0D", await FindAsync(first, "3000"));
        Assert.EndsWith("01000000" + "0020000000000000" + "0000000000000000" + clothes, await FindAsync(second, "4300"));
        await AskAsync(second, GameDataRequest.Equipment, "0100" + "01000000");
        Assert.EndsWith("01000000" + "0020000000000000" + new string('0', 80) + clothes, await FindAsync(second, "4200"));
        await AskAsync(first, GameDataRequest.SwitchFashionMode, "");
        Assert.Equal("C000" + "01000000" + "0100", await FindAsync(second, "C000"));
        Assert.Equal("C000" + "01000000" + "0100", await FindAsync(first, "C000"));

        // Who comes later also sees it.
        first.Dispose();
        using TestClient again = await EnterAgainAsync("test", 1, server.Port);
        Assert.Equal("C000" + "01000000" + "0100", await FindAsync(again, "C000"));
        await FindAsync(second, "0D00");
        const string wearsFashion = "00200000" + "00000000" + "00000000" + "00";
        Assert.EndsWith(wearsFashion, await FindAsync(second, "1100"));
        second.Dispose();
        await FindAsync(again, "0D00");
        using TestClient last = await EnterAgainAsync("other", 2, server.Port);
        Assert.EndsWith(wearsFashion, await FindAsync(last, "0400" + "0100" + "01000000"));
        await AskAsync(again, GameDataRequest.SwitchFashionMode, "");
        Assert.Equal("C000" + "01000000" + "0000", await FindAsync(last, "C000"));
    }
}
