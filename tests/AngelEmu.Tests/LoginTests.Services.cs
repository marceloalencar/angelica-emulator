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
using AngelEmu.Server;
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
        [4] = new(4, ItemKind.Weapon, 1, 5, 10, 1) { Durability = 1, RepairPrice = 50, Ammunition = 7, Damage = 1, MaxDamage = 1, AttackInterval = 1, AttackRange = 3 },
        [5] = new(5, ItemKind.Armor, 1, 5, 10, 1 << 4) { Durability = 1, RepairPrice = 100, Defense = 5 },
        [6] = new(6, ItemKind.Ammunition, 100, 5, 10, 1 << 11) { Ammunition = 7, MaxWeaponLevel = 2, Durability = 1 },
        [9] = new(9, ItemKind.TownScroll, 10, 5, 10) { UseTime = TimeSpan.FromMilliseconds(200) },
        [10] = new(10, ItemKind.EnergyStone, 100, 5, 10) { Energy = 1 },
        [11] = new(11, ItemKind.Wings, 1, 5, 10, 1 << 12) { FlySpeed = 1, FastFlySpeed = 2, FlyTime = 100, TimePerElement = 30 },
        [13] = new(13, ItemKind.SkyStone, 10, 5, 10) { Energy = 5 },
        [48311] = new(48311, ItemKind.Other, 10, 5, 10),
        [3043] = new(3043, ItemKind.Other, 100, 5, 10) { Cooldown = TimeSpan.FromMinutes(30) },
        [12] = new(12, ItemKind.Genie, 1, 5, 10, 1 << 23) { GrowthFactor = 1, GenieVitality = 5, GenieEnergy = 5 },
        [7] = new(7, ItemKind.Armor, 1, 5, 10, 1 << 4) { Durability = 1, Defense = 5, Sockets = [0, 0, 1], Remains = new(1, 3, 20, default) },
        [8] = new(8, ItemKind.Other, 100, 5, 10) { Stone = new(30, 40, null, new ItemBonus { Health = 25 }) }
    }, new Dictionary<int, MonsterInfo> { [10] = new(1, 1000, 1, 1) { Damage = 1, MaxDamage = 1, AttackRange = 3, AttackInterval = 60, RunSpeed = 4 } },
    new Dictionary<int, NpcServices>
    {
        [20] = new(new Dictionary<int, int>(), [], new HashSet<int>(), false) 
        {
            HasStorage = true, HasFactions = true, Repairs = true, PlacesStones = true, RemovesStones = true, DecomposingSkill = 0, Recipes = new HashSet<int> { 90, 91 }
        }
    }, [])
    {
        Recipes = new Dictionary<int, Recipe>
        {
            [90] = new(90, [new(7, 1)], 1, [new(1, 2), new(6, 1)], 10, TimeSpan.FromMilliseconds(100), 0, 0, 0, 7, 3),
            [91] = new(91, [new(7, 1)], 1, [new(1, 1)], 0, default, 0, 158, 1, 0, 0)
        },
        Plants = new Dictionary<int, PlantInfo>
        {
            [500] = new(1, [new Drop(1, 1)], [(2, 1)]) { Tool = 6, SpendsTool = true, Experience = 3, Spirit = 4 },
            [501] = new(2, [new Drop(1, 1)], [(1, 1)])
        },
        Vip = new VipRules { Needed = [10, 20, 30, 40, 50, 60], LostEachDay = [1, 2, 3, 4, 5, 6], RevivalPrice = 200 },
        CashShop = [new(77, 1, 5, [new(0, default), new(300, default)]), new(78, 6, 1, [new(100, TimeSpan.FromDays(1))])],
        EventShop = [new(37, 6, 2, [new(250, default)])]
    };

    private ClientListener ListenWithServices(params NpcSpawn[] others)
    {
        return new ClientListener(0, Server, _accounts, _characters, [new(20, 1285, 219.6f, 1130), .. others], ServiceCatalog, NullLoggerFactory.Instance);
    }

    /// <summary>The server stores the character right after its answer, and only then reads the next request.</summary>
    private static async Task WaitUntilStoredAsync(TestClient client)
    {
        await AskAsync(client, GameDataRequest.Cash, "");
        await FindAsync(client, "FD00");
    }

    [Fact]
    public async Task EquipmentWearsOutAndIsRepaired()
    {
        await using RunningListener server = new(ListenWithServices(new NpcSpawn(10, 1285, 219.6f, 1130, Health: 1000)));
        string weapon = Convert.ToBase64String(ServiceCatalog.FindItem(4)!.CreateData()), armor = Convert.ToBase64String(WithDurability(5, 20));
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            character.Money = 1000;
            character.Items = $$"""[{"Bag":1,"Slot":0,"Template":4,"Count":1,"Data":"{{weapon}}"},{"Bag":1,"Slot":4,"Template":5,"Count":1,"Data":"{{armor}}"},{"Bag":1,"Slot":11,"Template":6,"Count":3}]""";
        });

        // Each attack spends an arrow and wears the weapon a little. The monster hits back, which breaks the armor.
        await AskAsync(client, GameDataRequest.SelectTarget, "02001084");
        await AskAsync(client, GameDataRequest.Attack, "00");
        Assert.Equal("5300" + "01", await FindAsync(client, "5300"));
        Assert.Equal("84", (await FindAsync(client, "1A00"))[28..30]);
        Assert.Equal("4400" + "04" + "00", await FindAsync(client, "4400"));
        await AskAsync(client, GameDataRequest.CancelAction, "");
        await FindAsync(client, "1700");

        await AskAsync(client, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(client, GameDataRequest.NpcService, "03000000" + "06000000" + "05000000" + "01" + "04");
        Assert.Equal("4B00" + "01" + "04" + "64000000", await FindAsync(client, "4B00"));
        // With the money of the faction, which does not exist yet.
        await AskAsync(client, GameDataRequest.NpcService, "03000000" + "06000000" + "FEFFFFFF" + "00" + "00");
        Assert.Equal("1900" + "0E000000", await FindAsync(client, "1900"));
        await AskAsync(client, GameDataRequest.NpcService, "03000000" + "06000000" + "FFFFFFFF" + "00" + "00");
        Assert.StartsWith("4A00", await FindAsync(client, "4A00"));
        await WaitUntilStoredAsync(client);
        AngelEmu.Persistence.Character stored = _characters.Find(1)!;
        Assert.InRange(stored.Money, 700, 899);
        Inventory inventory = new(stored, ServiceCatalog);
        Assert.All(inventory[Bag.Equipment], i => Assert.Equal(0, inventory.GetRepairPrice(i)));
        Assert.InRange(inventory.Find(Bag.Equipment, Inventory.AmmunitionSlot)?.Count ?? 0, 0, 2);

        static byte[] WithDurability(int template, int value)
        {
            byte[] data = ServiceCatalog.FindItem(template)!.CreateData();
            data[12] = (byte)value;
            return data;
        }
    }

    [Fact]
    public async Task PlayersMakeItemsAndUseStones()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            character.Money = 1000;
            character.Items = """[{"Slot":0,"Template":1,"Count":5},{"Slot":1,"Template":6,"Count":5},{"Slot":2,"Template":8,"Count":2}]""";
        });
        await AskAsync(client, GameDataRequest.Greet, ServiceNpc);

        // A recipe of a skill that the character does not have.
        await AskAsync(client, GameDataRequest.NpcService, "0C000000" + "0C000000" + "9E000000" + "5B000000" + "01000000");
        await FindAsync(client, "1900");

        // It asks for three, but there are only materials for two.
        await AskAsync(client, GameDataRequest.NpcService, "0C000000" + "0C000000" + "00000000" + "5A000000" + "03000000");
        Assert.Equal("6400" + "0200" + "0300" + "5A000000", await FindAsync(client, "6400"));
        Assert.Equal("2E00" + "00" + "00" + "02000000" + "01000000" + "0C", (await FindAsync(client, "2E00"))[..26]);
        Assert.Equal("6500" + "07000000" + "01000000" + "01000000" + "00" + "03", await FindAsync(client, "6500"));
        Assert.Equal("6500" + "07000000" + "01000000" + "01000000" + "00" + "04", await FindAsync(client, "6500"));
        Assert.Equal("6600", await FindAsync(client, "6600"));
        AngelEmu.Persistence.Character made = _characters.Find(1)!;
        Assert.Equal((980, 14, 6), (made.Money, made.Experience, made.Spirit));

        // The stone goes to the first of the two sockets, and the item gives its attributes.
        await AskAsync(client, GameDataRequest.NpcService, "0A000000" + "0C000000" + "0200" + "0300" + "08000000" + "07000000");
        Assert.Equal("5C00" + "02" + "03", await FindAsync(client, "5C00"));
        Assert.Contains("0200" + "0000" + "08000000" + "00000000", await FindAsync(client, "2800"));
        await WaitUntilStoredAsync(client);
        made = _characters.Find(1)!;
        Inventory inventory = new(made, ServiceCatalog);
        Assert.Equal(950, made.Money);
        Assert.Equal([8, 0], inventory.GetStones(inventory.Find(Bag.Inventory, 3)!));
        Assert.True(inventory.TryExchange(Bag.Inventory, 3, Bag.Equipment, 4));
        Assert.Equal(25, Assert.Single(inventory.Equipment).Health);

        await AskAsync(client, GameDataRequest.NpcService, "0B000000" + "08000000" + "03000000" + "07000000");
        Assert.Equal("5D00" + "0300" + "28000000", await FindAsync(client, "5D00"));

        await AskAsync(client, GameDataRequest.NpcService, "0D000000" + "0C000000" + "00000000" + "04000000" + "07000000");
        Assert.Equal("6700" + "0000" + "07000000", await FindAsync(client, "6700"));
        Assert.StartsWith("1F00" + "01000000", await FindAsync(client, "1F00"));
        Assert.Equal("6800", await FindAsync(client, "6800"));
        made = _characters.Find(1)!;
        inventory = new Inventory(made, ServiceCatalog);
        Assert.Equal((890, 4), (made.Money, inventory.Count(Bag.Inventory, 1)));
        Assert.Null(inventory.Find(Bag.Inventory, 4));
    }

    [Fact]
    public void ReadsTheAttributesAndTheShopOfTheClient()
    {
        Dictionary<int, int> types = ClientAttributes.Parse("/* type: 9 { 1 } */ // 35: health\r\ntype: 35\r\n{\r\n\t498, 499, // old 7\r\n}\ntype: 0 { 4 }");
        Assert.Equal([(4, 0), (498, 35), (499, 35)], types.OrderBy(t => t.Key).Select(t => (t.Key, t.Value)));
        Assert.Equal(20, ClientAttributes.Describe(35, 20)!.Health);
        Assert.Null(ClientAttributes.Describe(48, 20));

        byte[] shop = new byte[8 + 1477];
        shop[4] = 1;
        shop[8] = 9;            // Its number
        shop[8 + 140] = 5;
        shop[8 + 144] = 2;
        shop[8 + 148 + 36] = 100;
        CashShopOffer offer = Assert.Single(ClientCashShop.Read(shop));
        Assert.Equal((9, 5, 2, 0, 100), (offer.Id, offer.Template, offer.Count, offer.Options[0].Price, offer.Options[1].Price));
        Assert.Throws<InvalidDataException>(() => ClientCashShop.Read(shop.AsSpan(0, 100)));
    }

    [Fact]
    public async Task PlayersThrowMoneyAndKeepWhatTheyDrop()
    {
        await using RunningListener server = new(ListenWithServices());
        string armor = Convert.ToBase64String([.. ServiceCatalog.FindItem(5)!.CreateData()[..^1], 9]);
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            character.Money = 1000;
            character.Items = $$"""[{"Slot":0,"Template":5,"Count":1,"Data":"{{armor}}"},{"Slot":1,"Template":6,"Count":30},{"Bag":1,"Slot":11,"Template":6,"Count":80}]""";
        });

        await AskAsync(client, GameDataRequest.ThrowMoney, "2C010000");
        string money = (await FindAsync(client, "1200"))[4..12];
        await WaitUntilStoredAsync(client);
        Assert.Equal(700, _characters.Find(1)!.Money);
        await AskAsync(client, GameDataRequest.ThrowMoney, "2C0A0000");
        await AskAsync(client, GameDataRequest.DropItem, "00" + "01000000");
        string item = (await FindAsync(client, "1200"))[4..12];

        await AskAsync(client, GameDataRequest.PickUpAll, "02000000" + money + "E40B0000" + item + "05000000");
        Assert.StartsWith("1E00" + "2C010000", await FindAsync(client, "1E00"));
        Assert.StartsWith("1F00" + "05000000", await FindAsync(client, "1F00"));
        await WaitUntilStoredAsync(client);
        AngelEmu.Persistence.Character stored = _characters.Find(1)!;
        Assert.Equal(1000, stored.Money);
        Assert.Equal(9, new Inventory(stored, ServiceCatalog).Find(Bag.Inventory, 0)!.Data[^1]);

        // The arrows fill the ones that the character uses.
        await AskAsync(client, GameDataRequest.AddToEquipment, "01" + "0B");
        Assert.Equal("3100" + "01" + "0B" + "14000000", await FindAsync(client, "3100"));
    }

    [Fact]
    public async Task ScrollsAndWingsTakeTheCharacter()
    {
        await using RunningListener server = new(ListenWithServices(new NpcSpawn(10, 1285, 219.6f, 1130, Health: 1000)));
        string wings = Convert.ToBase64String([10, 0, 0, 0, .. ServiceCatalog.FindItem(11)!.CreateData()[4..]]);
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            character.Items = $$"""[{"Slot":0,"Template":9,"Count":2},{"Slot":1,"Template":10,"Count":9},{"Bag":1,"Slot":12,"Template":11,"Count":1,"Data":"{{wings}}"}]""";
        });

        await AskAsync(client, GameDataRequest.UseItem, "00" + "0000" + "01000000" + "09000000");
        Assert.Equal("6B00" + "01000000" + "09000000" + "C800", await FindAsync(client, "6B00"));
        Assert.Equal("5B00" + "00" + "00" + "09000000" + "0100", await FindAsync(client, "5B00"));

        // Three stones are enough for the 90 that it can still hold.
        await AskAsync(client, GameDataRequest.ChargeOwnWings, "01" + "09000000");
        Assert.Equal("6200" + "01" + "0C" + "64000000", await FindAsync(client, "6200"));
        Assert.StartsWith("2E00" + "00" + "01" + "03000000", await FindAsync(client, "2E00"));
        await AskAsync(client, GameDataRequest.UseItem, "01" + "0C00" + "01000000" + "0B000000");
        await FindAsync(client, "5B00");
        await AskAsync(client, GameDataRequest.FlyFaster, "01000000");
        Assert.Equal("CF00" + "01", await FindAsync(client, "CF00"));
        await AskAsync(client, GameDataRequest.FlyFaster, "00000000");
        Assert.Equal("CF00" + "00", await FindAsync(client, "CF00"));
        Assert.Equal("6200" + "01" + "0C" + "63000000", await FindAsync(client, "6200"));

        await AskAsync(client, GameDataRequest.Npcs, "0100" + "02001084");
        Assert.StartsWith("0B00" + "02001084", await FindAsync(client, "0B00"));
    }

    [Fact]
    public async Task PlayersComeBackWithAScrollAndTeachTheGenie()
    {
        await using RunningListener server = new(ListenWithServices(new NpcSpawn(10, 1285, 219.6f, 1130, Health: 1000)));
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
        {
            byte[] genie = ServiceCatalog.FindItem(12)!.CreateData();
            genie[6] = 3;
            character.Level = 5;
            character.Spirit = 100;
            character.Experience = 50;
            character.Items = $$"""[{"Slot":0,"Template":3043,"Count":2},{"Bag":1,"Slot":23,"Template":12,"Count":1,"Data":"{{Convert.ToBase64String(genie)}}"}]""";
        });
        await AskAsync(client, GameDataRequest.AddGenieAttributes, "0000" + "0000" + "0200" + "0100");
        Assert.Equal("0901" + "05000000" + "0C000000" + "0000" + "0000" + "0200" + "0100", await FindAsync(client, "0901" + "05"));
        await AskAsync(client, GameDataRequest.AddGenieAttributes, "0000" + "0000" + "0200" + "0100");
        await FindAsync(client, "1900");
        await AskAsync(client, GameDataRequest.AddGenieAffinities, "0100" + "0000" + "0000" + "0000" + "0000");
        await FindAsync(client, "0901" + "06");
        await AskAsync(client, GameDataRequest.TeachGenie, "0A000000" + "01");
        // The answer to the next one comes after it was stored.
        await AskAsync(client, GameDataRequest.DoubleExperience, "");
        await FindAsync(client, "D500");
        AngelEmu.Persistence.Character stored = _characters.Find(1)!;
        Assert.Equal((90, 50), (stored.Spirit, stored.Experience));

        // It only works for the dead.
        await AskAsync(client, GameDataRequest.ReviveWithItem, "00000000");
        await AskAsync(client, GameDataRequest.DoubleExperience, "");
        await FindAsync(client, "D500");
        Assert.Equal(2, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 3043));
    }

    [Fact]
    public async Task PlayersBuyWithCash()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port);
        using (SQLite.SQLiteConnection database = new(_folder.File("test.db")))
            database.Execute("UPDATE User SET Cash = 1100");

        await AskAsync(client, GameDataRequest.Cash, "");
        Assert.Equal("FD00" + "4C040000", await FindAsync(client, "FD00"));
        // An option without a price, and one that disappears after a day.
        await AskAsync(client, GameDataRequest.BuyWithCash, "02000000" + "01000000" + "01000000" + "00000000" + "00000000" + "01000000" + "06000000" + "01000000" + "00000000");
        Assert.Equal("0F01" + "0000" + "01", await FindAsync(client, "0F01"));
        Assert.Equal("FD00" + "E8030000", await FindAsync(client, "FD00"));
        await AskAsync(client, GameDataRequest.BuyWithCash, "01000000" + "03000000" + "01000000" + "00000000" + "01000000");
        Assert.Equal("FD00" + "64000000", await FindAsync(client, "FD00"));
        await AskAsync(client, GameDataRequest.BuyWithCash, "01000000" + "01000000" + "01000000" + "4D000000" + "01000000");
        Assert.Equal("0F01" + "4D00" + "01", await FindAsync(client, "0F01"));
        Assert.Equal(15, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 1));
        Assert.Equal(100, _accounts.GetCash(1));

        // The page of the events, with its own offers and currency.
        await AskAsync(client, GameDataRequest.BuyWithDividend, "01000000" + "01000000" + "06000000" + "00000000" + "00000000");
        Assert.Equal("1A01" + "0000" + "01", await FindAsync(client, "1A01"));
        using (SQLite.SQLiteConnection database = new(_folder.File("test.db")))
            database.Execute("UPDATE User SET EventCash = 600");
        await AskAsync(client, GameDataRequest.BuyWithDividend, "01000000" + "02000000" + "06000000" + "25000000" + "00000000");
        Assert.Equal("1801" + "64000000", await FindAsync(client, "1801"));
        Assert.Equal(5, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 6));
        Assert.Contains("\"Expires\":", _characters.Find(1)!.Items);
        Assert.Equal((100, 100), (_accounts.GetCash(1), _accounts.GetEventCash(1)));
    }

    [Fact]
    public async Task PlayersSortTheirBags()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
            character.Items = """[{"Slot":0,"Template":6,"Count":2},{"Slot":3,"Template":1,"Count":4},{"Slot":5,"Template":8,"Count":1}]""");

        // One after the other: what was in slot 5 ends in slot 0. The last one does not exist.
        await AskAsync(client, GameDataRequest.SortItems, "00" + "03" + "0503" + "0300" + "4000");
        Assert.Equal("2C00" + "0503", await FindAsync(client, "2C00"));
        Assert.Equal("2C00" + "0300", await FindAsync(client, "2C00"));
        await FindAsync(client, "B500" + "00" + "0500");

        // A storage, without the NPC that keeps it.
        await AskAsync(client, GameDataRequest.SortItems, "03" + "01" + "0001");
        await AskAsync(client, GameDataRequest.Cash, "");
        await FindAsync(client, "FD00");
        Inventory inventory = new(_characters.Find(1)!, ServiceCatalog);
        Assert.Equal([(0, 8), (3, 6), (5, 1)], inventory[Bag.Inventory].OrderBy(i => i.Slot).Select(i => (i.Slot, i.Template)));
    }

    [Fact]
    public async Task PlayersSavePortals()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
            character.Items = """[{"Slot":0,"Template":13,"Count":2}]""");

        string Name(string text) => Convert.ToHexString(System.Text.Encoding.Unicode.GetBytes(text.PadRight(16, '\0')));
        await AskAsync(client, GameDataRequest.Portal, "00000000" + new string('0', 24) + Name("Home"));
        string added = await FindAsync(client, "A001");
        Assert.StartsWith("A001" + "01000000" + "01000000", added);
        Assert.EndsWith(Name("Home"), added);
        await AskAsync(client, GameDataRequest.Portal, "03000000" + "01000000" + Name("Town"));
        Assert.Equal("A201" + "01000000" + Name("Town"), await FindAsync(client, "A201"));

        // Without points it does not work.
        await AskAsync(client, GameDataRequest.Portal, "02000000" + "01000000");
        await AskAsync(client, GameDataRequest.UseItem, "00" + "0000" + "01000000" + "0D000000");
        Assert.Equal("A301" + "00" + "05000000", await FindAsync(client, "A301" + "00"));
        await AskAsync(client, GameDataRequest.Portal, "02000000" + "01000000");
        Assert.Equal("A301" + "01" + "04000000", await FindAsync(client, "A301" + "0104"));

        // This account may only have 3.
        for (int i = 0; i < 3; i++)
            await AskAsync(client, GameDataRequest.Portal, "00000000" + new string('0', 24) + Name("More"));
        await AskAsync(client, GameDataRequest.Portal, "01000000" + "02000000");
        Assert.Equal("A101" + "02000000", await FindAsync(client, "A101"));
        await WaitUntilStoredAsync(client);
        AngelEmu.Persistence.Character stored = _characters.Find(1)!;
        Assert.Equal(4, stored.SkyPoints);
        Assert.Equal([1, 3], System.Text.Json.JsonSerializer.Deserialize<Portal[]>(stored.Portals!)!.Select(p => p.Id));
    }

    [Fact]
    public async Task VipPlayersFindEnemiesAndComeBackWithCash()
    {
        await using RunningListener server = new(ListenWithServices());
        string armor = Convert.ToBase64String([.. ServiceCatalog.FindItem(5)!.CreateData().Select((b, i) => i == 12 ? (byte)20 : b)]);
        void PrepareAccounts(AngelEmu.Persistence.Character character)
        {
            using SQLite.SQLiteConnection database = new(_folder.File("test.db"));
            database.Execute("UPDATE User SET Cash = 300, VipPoints = 72, VipCheckedOn = ?", DateTime.UtcNow.Date.AddDays(-2));
            character.Money = 1000;
            character.Items = $$"""[{"Slot":0,"Template":48311,"Count":2},{"Bag":1,"Slot":4,"Template":5,"Count":1,"Data":"{{armor}}"}]""";
        }
        using TestClient first = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: PrepareAccounts);
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient second = await EnterWorldAsync("other", "Second", 2, port: server.Port, prepare: character =>
        {
            character.Money = 1000;
            character.Items = $$"""[{"Bag":1,"Slot":4,"Template":5,"Count":1,"Data":"{{armor}}"}]""";
        });

        // The other account has no level, so it can't repair from anywhere.
        await AskAsync(second, GameDataRequest.RepairFromAnywhere, "");
        await WaitUntilStoredAsync(second);
        Assert.Equal(1000, _characters.Find(2)!.Money);

        // The points of two days were lost, and it still has the last level.
        Assert.Equal(60, _accounts.LoseVipPoints(1, DateTime.UtcNow.Date, (points, _) => points));
        await AskAsync(first, GameDataRequest.RepairFromAnywhere, "");
        await FindAsync(first, "4A00");

        await SendPacketAsync(first, "80F0", FirstId + NoNumber);
        Assert.Equal("=80F10E" + NoNumber + FirstId + "00" + "00" + NoNumber, await FindAsync(first, "=80F1"));
        await AskAsync(first, GameDataRequest.ChangeEnemy, "00" + "63000000");
        Assert.Contains("00000004" + "00" + FirstId + "00000063", await FindAsync(first, "=80EF"));
        await AskAsync(first, GameDataRequest.ChangeEnemy, "00" + "02000000");
        string added = await FindAsync(first, "=80EF");
        Assert.Contains(NoNumber + "00" + FirstId + SecondId, added);
        Assert.Contains(Octets("Second"), added);
        // The client only learns the level and when it was last seen from this, after the empty one of the list.
        Assert.Equal("=80E60A" + FirstId + "0000" + NoNumber, await FindAsync(first, "=80E6"));
        Assert.Contains(SecondId + "00000001", (await FindAsync(first, "=80E6"))[6..]);
        await AskAsync(first, GameDataRequest.FindEnemy, "02000000");
        Assert.StartsWith("A901" + "02000000" + "01000000", await FindAsync(first, "A901"));
        Assert.Contains(NoNumber + "02" + FirstId + SecondId, await FindAsync(first, "=80EF"));
        await AskAsync(first, GameDataRequest.ChangeEnemy, "01" + "02000000");
        Assert.Contains(NoNumber + "01" + FirstId + SecondId, await FindAsync(first, "=80EF"));
        Assert.Equal(1, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 48311));

        // It only pays when it is dead.
        await AskAsync(first, GameDataRequest.ReviveWithCash, NoNumber);
        await AskAsync(first, GameDataRequest.Cash, "");
        Assert.Equal("FD00" + "2C010000", await FindAsync(first, "FD00"));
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
    public async Task PlayersSellFromStalls()
    {
        await using RunningListener server = new(ListenWithServices());
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: server.Port, prepare: character =>
        {
            character.Money = 100;
            character.Items = character.Id == 1 ? $$"""[{"Bag":0,"Slot":4,"Template":4,"Count":1,"Data":"AQI=","Expires":{{End}}}]"""
                : """[{"Bag":0,"Slot":6,"Template":1,"Count":5}]""";
        });
        using TestClient _ = first, __ = second;

        await AskAsync(first, GameDataRequest.PrepareStall, "");
        Assert.Equal("BC00", await FindAsync(first, "BC00"));
        string name = "41004200" + new string('0', 116);
        const string sold = "04000000", wanted = "01000000";
        // More money than there is for what it wants to buy, and then enough.
        await AskAsync(first, GameDataRequest.OpenStall, "0100" + name + wanted + "FFFF0000" + "03000000" + "28000000");
        Assert.Equal("1900" + "10000000", await FindAsync(first, "1900"));
        await AskAsync(first, GameDataRequest.OpenStall, "0200" + name + sold + "04000000" + "01000000" + "50000000" + wanted + "FFFF0000" + "03000000" + "0A000000");
        Assert.Equal("A700" + "0200" + sold + "0400" + "01000000" + "50000000" + wanted + "FFFF" + "03000000" + "0A000000", await FindAsync(first, "A700"));
        Assert.Equal("A600" + "01000000" + "01" + "04" + "41004200", await FindAsync(second, "A600"));
        await AskAsync(second, GameDataRequest.StallNames, "0100" + "01000000");
        Assert.Equal("AB00" + "01000000" + "01" + "04" + "41004200", await FindAsync(second, "AB00"));

        await AskAsync(second, GameDataRequest.Greet, "01000000");
        Assert.Equal("4600" + "01000000", await FindAsync(second, "4600"));
        await AskAsync(second, GameDataRequest.NpcServiceContent, "13000000");
        Assert.Equal("A900" + "01000000" + "01000000" + "02000000" + sold + "01000000" + "50000000" + EndNumber + "00000000" + "0200" + "0102"
            + wanted + "FDFFFFFF" + "0A000000", await FindAsync(second, "A900"));

        // Buys the weapon, which only exists once, and sells two of the others.
        string buy = "13000000" + "1C000000" + "01000000" + "00000000" + "00000000" + "01000000" + sold + "0000" + "0000" + "01000000";
        await AskAsync(second, GameDataRequest.NpcService, buy);
        Assert.Equal("4800" + "50000000" + "00000000" + "01" + "0100" + sold + EndNumber + "01000000" + "0000" + "00", await FindAsync(second, "4800"));
        Assert.Equal("BF00" + "0400" + "02000000" + "01000000" + sold, await FindAsync(first, "BF00"));
        Assert.Equal("AA00" + "01000000", await FindAsync(second, "AA00"));
        await AskAsync(second, GameDataRequest.NpcService, buy);
        Assert.Equal("1900" + "12000000", await FindAsync(second, "1900"));
        await AskAsync(second, GameDataRequest.NpcService,
            "15000000" + "1C000000" + "01000000" + "00000000" + "00000000" + "01000000" + wanted + "0600" + "0100" + "02000000");
        Assert.Equal("4800" + "14000000" + "00000000" + "01" + "0100" + wanted + "00000000" + "02000000" + "0000" + "01", await FindAsync(first, "4800"));
        Assert.StartsWith("2E00" + "00" + "06" + "02000000", await FindAsync(second, "2E00"));
        await AskAsync(second, GameDataRequest.NpcServiceContent, "13000000");
        Assert.Equal("A900" + "01000000" + "01000000" + "02000000" + "00000000" + wanted + "FFFFFFFF" + "0A000000", await FindAsync(second, "A900"));

        await AskAsync(first, GameDataRequest.CloseStall, "");
        Assert.Equal("A800" + "01000000", await FindAsync(second, "A800"));
        Assert.Equal((160, 40), (_characters.Find(1)!.Money, _characters.Find(2)!.Money));
        Assert.Contains($"\"Template\":4,\"Count\":1,\"Data\":\"AQI=\",\"Expires\":{End}", _characters.Find(2)!.Items);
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
