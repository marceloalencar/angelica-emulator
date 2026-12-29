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
using System.Text;
using AngelEmu.Network;
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using AngelEmu.Server;

namespace AngelEmu.Tests;

public sealed class ClientDataTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void WithoutTheFileThereAreNoNpcs()
    {
        Assert.Empty(NpcFile.Read(_folder.File("npcs.json")));
    }

    [Fact]
    public void MonstersAreCompletedFromTheClient()
    {
        string path = Write("""
            [
              // Comments are allowed.
              { "Template": 20, "X": 1.5, "Height": 2, "Z": -3, "Direction": 64 },
              { "Template": 20, "X": 1, "Height": 2, "Z": 3, "Health": 7, "RespawnSeconds": 5 },
              { "Template": 99, "X": 1, "Height": 2, "Z": 3 },
            ]
            """);
        NpcSpawn[] expected =
        [
            new(20, 1.5f, 2, -3, 64, 2000, 300, 40),
            new(20, 1, 2, 3, 0, 7, 300, 40, 5),
            new(99, 1, 2, 3)
        ];
        GameCatalog catalog = LoadClient().ReadCatalog(_folder.File(""), new HashSet<int> { 20, 99 });
        Assert.Equal(expected, NpcFile.Complete(NpcFile.Read(path), catalog));
        Assert.Null(NpcFile.Read(path)[0].Health);
    }

    [Theory]
    [InlineData("[")]
    [InlineData("[null]")]
    [InlineData("""[{ "X": 1 }]""")]
    [InlineData("""[{ "Template": 1, "RespawnSeconds": 0 }]""")]
    [InlineData("""[{ "Template": 1, "Health": -1 }]""")]
    public void InvalidFilesAreRejected(string content)
    {
        string path = Write(content);
        Assert.Throws<InvalidDataException>(() => NpcFile.Read(path));
    }

    [Fact]
    public void CharactersGrowAsTheClientSays()
    {
        CharacterRules rules = LoadClient().ReadRules();
        Character character = CreateCharacter(1);
        CharacterStats start = rules.GetStats(character);
        Assert.Equal((75, 45, 0, 10, 16), (start.Health, start.Mana, start.FreePoints, start.Damage, start.AttackInterval));
        Assert.Equal((3, 2, 2f, 5f, 3f, 5f, 2.5f),
            (start.HealthRecovery, start.ManaRecovery, start.WalkSpeed, start.RunSpeed, start.SwimSpeed, start.FlySpeed, start.AttackRange));

        // 220 and 495 for the first two levels, the only ones in the file.
        Assert.Equal(0, rules.AddExperience(character, 219));
        Assert.Equal(2, rules.AddExperience(character, 500));
        Assert.Equal((3, 4), (character.Level, character.Experience));
        Assert.Equal(0, rules.AddExperience(character, int.MaxValue));
        Assert.Equal((3, int.MaxValue), (character.Level, character.Experience));

        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(0, 11, 0, 0)));
        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(20, -15, 0, 0)));
        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(int.MaxValue, int.MaxValue, 0, 0)));
        Assert.True(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(4, 3, 2, 1)));
        CharacterStats grown = rules.GetStats(character);
        Assert.Equal((9 * 15 + 2 * 30, 8 * 9 + 2 * 18, 0, 12), (grown.Health, grown.Mana, grown.FreePoints, grown.Damage));
        Assert.Equal((9, 8, 7, 6), (grown.Vitality, grown.Magic, grown.Strength, grown.Dexterity));
    }

    [Fact]
    public void ItemsStackMoveAndAreStored()
    {
        Character character = CreateCharacter(5);
        Inventory inventory = new(character, Items);
        Assert.Equal([(0, 10), (1, 2)], inventory.TryAdd(1, 12)!.Select(r => ((int)r.Slot, r.SlotCount)));
        Assert.Equal([(1, 10), (2, 1)], inventory.TryAdd(1, 9)!.Select(r => ((int)r.Slot, r.SlotCount)));
        Assert.Null(inventory.TryAdd(99, 1));
        Assert.Null(inventory.TryAdd(1, 0));
        Assert.Null(inventory.TryAdd(1, 10 * Inventory.InventorySlots)); // Doesn't fit, so nothing changes
        Assert.Equal(21, inventory[Bag.Inventory].Sum(i => i.Count));

        Assert.False(inventory.TryMove(0, 1, 1));
        Assert.False(inventory.TryMove(0, 5, 11));
        Assert.False(inventory.TryMove(0, Inventory.InventorySlots, 1));
        Assert.True(inventory.TryMove(0, 5, 4));
        Assert.True(inventory.TryMove(2, 5, 1));
        Assert.True(inventory.TryExchange(5, 31));
        Assert.Null(inventory.TryRemove(Bag.Inventory, 31, 6));
        Assert.Equal(5, inventory.TryRemove(Bag.Inventory, 31, 5)!.Count);

        Inventory stored = new(character, Items);
        Assert.Equal([(0, 6), (1, 10)], stored[Bag.Inventory].Select(i => (i.Slot, i.Count)));
    }

    [Fact]
    public void ItemsThatEndAreKeptApart()
    {
        Character character = CreateCharacter(5);
        Inventory inventory = new(character, Items);
        inventory.TryAdd(1, 5, expires: 2000);
        inventory.TryAdd(1, 3);
        Assert.Equal((0, 6, 2000), Assert.Single(inventory.TryAdd(1, 1, expires: 2000)!.Select(r => ((int)r.Slot, r.SlotCount, r.Expires))));
        inventory.TryAdd(1, 1, expires: 3000);
        Assert.False(inventory.TryMove(0, 1, 1));
        Assert.True(inventory.TryMove(0, 5, 2)); // Half of them, which still end

        inventory = new(character, Items);
        Assert.Equal([(0, 4, 2000), (1, 3, 0), (2, 1, 3000), (5, 2, 2000)], inventory[Bag.Inventory].Select(i => (i.Slot, i.Count, i.Expires)));
        Assert.Empty(inventory.RemoveExpired(1999));
        Assert.Equal([0, 5], inventory.RemoveExpired(2000).Select(e => e.Item.Slot));
        Assert.Equal([1, 2], new Inventory(character, Items)[Bag.Inventory].Select(i => i.Slot));
    }

    [Fact]
    public void EquipmentNeedsTheRightSlotAndAttributes()
    {
        Character character = CreateCharacter(5);
        Inventory inventory = new(character, Items);
        CharacterStats stats = CharacterRules.Default.GetStats(character);
        inventory.TryAdd(2, 1);
        inventory.TryAdd(3, 1);
        inventory.TryAdd(4, 1);
        Assert.False(inventory.TryEquip(0, 1, 0, stats));   // A weapon on the head
        Assert.False(inventory.TryEquip(0, 0, 1, stats));   // Another class
        Assert.False(inventory.TryEquip(2, 0, 0, stats));   // Too strong
        Assert.False(inventory.TryEquip(9, 0, 0, stats));   // Nothing there
        Assert.Equal(0, inventory.EquipmentChecksum);
        Assert.True(inventory.TryEquip(0, 0, 0, stats));
        Assert.True(inventory.TryEquip(1, 9, 0, stats));
        Assert.NotEqual(0, inventory.EquipmentChecksum);
        Assert.True(inventory.TryExchangeEquipment(9, 10));
        Assert.False(inventory.TryExchangeEquipment(0, 10));

        // 5 of strength give 1/30 more.
        CharacterStats equipped = CharacterRules.Default.GetStats(character, inventory.Equipment);
        Assert.Equal((103, 206, 24, 107), (equipped.Damage, equipped.MaxDamage, equipped.AttackInterval, equipped.Health));

        // The weakest weapons are not worse than none.
        CharacterStats weak = CharacterRules.Default.GetStats(character, [new ItemInfo(5, ItemKind.Weapon, 1, 1, 2, 1) { Damage = 5, MaxDamage = 6 }]);
        Assert.Equal((10, 10), (weak.Damage, weak.MaxDamage));

        Assert.True(inventory.TryEquip(0, 0, 0, stats));    // Takes it off
        Assert.Equal(2, inventory.Find(Bag.Inventory, 0)!.Template);
        Assert.Null(inventory.Find(Bag.Equipment, 0));
    }

    [Fact]
    public void MonstersDropWithTheChancesOfTheClient()
    {
        MonsterInfo monster = new(1, 1, 1, 1) { DropRolls = 2, DropCounts = [0.5f, 0.5f], Drops = [new Drop(1, 0.25f), new Drop(2, 0.75f)] };
        Random random = new(1);
        List<int> drops = [.. Enumerable.Range(0, 10_000).SelectMany(_ => monster.RollDrops(random))];
        Assert.InRange(drops.Count, 9_700, 10_300);
        Assert.InRange(drops.Count(d => d == 1), 2_300, 2_700);
        Assert.Empty(new MonsterInfo(1, 1, 1, 1).RollDrops(random));
    }

    /// <summary>A potion, a weapon, a ring and a weapon for the strong.</summary>
    private static GameCatalog Items { get; } = new(CharacterRules.Default, new ItemInfo[]
    {
        new(1, ItemKind.Potion, 10, 1, 2),
        new(2, ItemKind.Weapon, 1, 1, 2, 1, 1) { Damage = 100, MaxDamage = 200, AttackInterval = 1.2f, AttackRange = 3 },
        new(3, ItemKind.Ornament, 1, 1, 2, 1 << 9 | 1 << 10) { Health = 7 },
        new(4, ItemKind.Weapon, 1, 1, 2, 1, 1) { Strength = 6 }
    }.ToDictionary(i => i.Id), new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), []);

    [Fact]
    public void OtherFilesAreRejected()
    {
        File.WriteAllBytes(_folder.File("elements.data"), new byte[5000]);
        Assert.Throws<InvalidDataException>(() => ClientElements.Load(_folder.File("")));
    }

    [Fact]
    public void ReadsTheRealClient()
    {
        // Only where there is one, since the game can't be distributed.
        if (Environment.GetEnvironmentVariable("ANGELEMU_TEST_CLIENT") is not string client)
            return;
        ClientElements elements = ClientElements.Load(client);
        Dictionary<int, MonsterInfo> monsters = elements.ReadMonsters(new HashSet<int> { 13641, 9189, 35659 });
        MonsterInfo snowman = monsters[13641], bear = monsters[9189];
        Assert.Equal((150, 1, 10, 2), (snowman.Level, snowman.Health, snowman.Experience, snowman.Spirit));
        Assert.Equal((20, 2014, 102, 23), (bear.Level, bear.Health, bear.Experience, bear.Spirit));
        Assert.Equal((417, 111, 135, 4.6f, 2.5f, 4f, true), (bear.Defense, bear.Damage, bear.MaxDamage, bear.AttackRange, bear.AttackInterval, bear.RunSpeed, bear.IsAggressive));
        Assert.Equal((63, 47, 1), (bear.Money, bear.MoneyVariation, bear.DropRolls));
        Assert.Equal(1, bear.DropCounts.Sum(), 3);
        Assert.Contains(snowman.Drops, d => d.Template == 5634); // Taken in a recorded session
        Assert.Equal(2, monsters.Count);

        // Recorded
        Assert.Equal(new MapFilesData(1, 1740624854, 1740624854, 1797300126, 1795598628, 1789023158).ToString(), ClientMapFiles.Read(client).ToString());

        // Where the characters start, and a place far from the cities.
        IReadOnlyList<SafeZone> zones = ClientMapFiles.ReadSafeZones(client);
        Assert.Equal(84, zones.Count);
        Assert.Contains(zones, z => z.Contains(new(1285, 219.6f, 1130)));
        Assert.DoesNotContain(zones, z => z.Contains(new(1529, 224, 659)));

        GameCatalog crafting = elements.ReadCatalog(client, new HashSet<int>(), cashShop: ClientCashShop.Load(client),
            eventShop: ClientCashShop.Load(client, ClientCashShop.EventFile));
        Recipe blade = crafting.FindRecipe(4)!;
        Assert.Equal([new Material(826, 5), new Material(772, 3), new Material(6754, 1)], blade.Materials);
        Assert.Equal((158, 2, 50, 15, 12), (blade.Skill, blade.SkillLevel, blade.Experience, blade.Spirit, blade.Duration.TotalSeconds));
        Assert.All(blade.Results, r => Assert.Equal(ItemKind.Weapon, crafting.FindItem(r.Template)!.Kind));
        ItemInfo weapon = crafting.FindItem(blade.Results[0].Template)!;
        Assert.Equal(1, weapon.Sockets.Sum(), 2);
        Assert.Equal(16, crafting.FindItem(1996)!.Stone!.Weapon!.Damage);
        Assert.Contains(crafting.CashShop, o => o.Options.Any(p => p.Price > 0) && crafting.FindItem(o.Template) != null);
        Assert.Contains(crafting.EventShop, o => o.Options.Any(p => p.Price > 0 && p.Lasts == TimeSpan.Zero) && crafting.FindItem(o.Template) != null);

        // The start, then a bridge that has a street under it.
        ClientTerrain terrain = ClientTerrain.Load(client);
        Assert.Equal(219.6f, terrain.FindHeight(1284, 1130, 1000)!.Value, 0.1f);
        Assert.Equal(231.3f, terrain.FindHeight(1520, 630, 1000)!.Value, 0.5f);
        Assert.InRange(terrain.FindHeight(1520, 630, 224)!.Value, 200, 224);
        Assert.Null(terrain.FindHeight(5000, 0, 1000));

        // On that bridge and beside it.
        Assert.True(terrain.IsFree(1520, 630));
        Assert.False(terrain.IsFree(1515, 630));
        Assert.True(terrain.IsFree(5000, 0));

        using (ClientQuests quests = ClientQuests.Load(client)!)
        {
            QuestInfo hunt = quests.Find(2460)!;
            Assert.Equal((102, 150, 63750, 637500, 127500), (hunt.MinLevel, hunt.MaxLevel, hunt.Reward.Money, hunt.Reward.Experience, hunt.Reward.Spirit));
            Assert.Equal(new QuestKill(7016, 20), Assert.Single(hunt.Kills));
            Assert.True(hunt.IsSupported && Assert.Single(hunt.Reward.Choices).OnlyOne);
            Assert.InRange(quests.Ids.Count(id => quests.Find(id) == null), 0, 1);
            QuestInfo[] all = [.. quests.Ids.Select(quests.Find).OfType<QuestInfo>()];

            // A prize for reaching level 25, and others for entering the character's home and for something that never ends.
            QuestInfo prize = quests.Find(30550)!;
            Assert.True(prize is { CanStartByItself: true, IsFree: true, IsSupported: true, MinLevel: 25, MaxLevel: 150, EndsAtNpc: false });
            Assert.Equal([(1800, 1000), (1808, 1000), (36309, 50)], Assert.Single(prize.Reward.Choices).Items.Select(i => (i.Template, i.Count)));
            Assert.True(quests.Find(43934) is { IsAutomatic: true, HasUnknownConditions: true, CanStartByItself: false });
            Assert.True(quests.Find(44494) is { IsAutomatic: true, CanRepeat: true, CanStartByItself: false });
            Assert.True(quests.Find(53541)!.CanStartByItself);  // Recorded

            // The recorded ones that only the client knows when to end, and one of the second list with a number of the first.
            foreach (int id in new[] { 30826, 32394, 40605, 51173, 53540, 53542, 53543, 53566, 53612, 53635, QuestNumber.Create(1, 1), QuestNumber.Create(1, 17) })
                Assert.True(quests.Find(id) is { CanStartByItself: true, IsSupported: true });
            Assert.Equal((200, true), (quests.Find(QuestNumber.Create(1, 17))!.Reward.Reputation, quests.Find(QuestNumber.Create(1, 17))!.IsHidden));
            Assert.NotEqual(quests.Find(17)!.Name, quests.Find(QuestNumber.Create(1, 17))!.Name);
            Assert.Equal((QuestPeriod.Day, 1, false), (quests.Find(26830)!.Period, quests.Find(26830)!.MaxTimes, quests.Find(26830)!.IsRecorded));
            Assert.Equal((QuestPeriod.Day, 0), (quests.Find(51173)!.Period, quests.Find(51173)!.MaxTimes));
            Assert.Equal([(35370, 86400), (35376, 86400)], Assert.Single(quests.Find(26830)!.Reward.Choices).Items.Select(i => (i.Template, i.Lasts)));
            Assert.InRange(all.Count(q => q.Reward.Reputation > 0), 100, 20_000);
            Assert.All(all, q => Assert.InRange(q.Reward.Reputation, -1_000_000, 1_000_000));
        }

        // Recorded items. Only what refining and extra attributes change is different.
        Dictionary<int, ItemInfo> items = elements.ReadItems();
        ItemInfo axe = items[50203];
        Assert.Equal((100, 255, 300, 50, 927, 24f, 3.5f), (axe.Level, axe.Classes, axe.Strength, axe.Dexterity, axe.Damage, axe.AttackInterval * 20, axe.AttackRange));
        Assert.StartsWith("6400FF002C01000032000000", Convert.ToHexString(axe.CreateData()));
        Assert.StartsWith("5F00FFFFF500000035000000", Convert.ToHexString(items[32526].CreateData()));
        Assert.Equal((1088, 1L << 4), (items[32526].Defense, items[32526].Slots));
        Assert.Equal((1L << 9 | 1L << 10, 77), (items[6190].Slots, items[6190].Damage));
        Assert.Equal((1000, 10, 480), (items[5634].StackLimit, items[5634].Price, items[5634].ShopPrice));
        Assert.Equal((100, 999, 999), (items[6799].StackLimit, items[6921].StackLimit, items[6925].StackLimit));
        Assert.Equal((30, 11, 15), (items[8617].Health, items[8617].CooldownId, items[8617].Cooldown.TotalSeconds));
        Assert.Equal((12, 3, 13), (items[1804].CooldownId, items[1812].CooldownId, items[1817].CooldownId));

        // Also recorded, except for the time that the wings already had.
        Assert.Equal("84030000" + "84030000" + "0100" + "0100" + "18400000" + "0F000000" + "0000803F" + "00000040" + "01000302", Convert.ToHexString(items[45781].CreateData()));
        Assert.Equal("50C300000000003F" + "50C300000000403F", Convert.ToHexString([.. items[35370].CreateData(), .. items[35376].CreateData()]));
        Assert.Equal((1L << 20, 1L << 21), (items[35370].Slots, items[35376].Slots));
        ItemInfo egg = items[56628];
        Assert.Equal(new MountInfo(56627, 56628, 1, 0x1FFFF, 10), egg.Mount);
        Assert.Equal((10_000, 1), (egg.HatchPrice, egg.RestorePrice));
        Assert.Equal("01000000" + "FFFF0100" + "00000000" + "33DD0000" + "00000000" + "34DD0000" + "00000000" + "01000000" + new string('0', 56),
            Convert.ToHexString(egg.CreateData()));
        ItemInfo genie = items[23753];
        Assert.Equal((0.4f, 1015), (genie.GrowthFactor, Assert.Single(genie.Skills)));
        Assert.Equal(new GenieEnergy(23753, 105, 130), Genie.GetEnergy(genie, genie.CreateData())); // As recorded
        Assert.Equal(50, genie.CreateData().Length);
        Assert.Equal(new Drop(53579, 1), Assert.Single(items[84422].Quests));
        Assert.Equal([2392, 2387], elements.ReadMonsters(new HashSet<int> { 44591 })[44591].Skills);

        GameCatalog catalog = elements.ReadCatalog(client, new HashSet<int> { 2161, 2168, 2171, 3479, 8542, 13641, 44674, 2974, 9305, 29029 });
        // The first NPC gives this quest, and the other one receives it, as seen in the client.
        NpcServices giver = catalog.FindServices(2974)!, taker = catalog.FindServices(9305)!;
        Assert.True(giver.QuestsGiven.Contains(31883) && !giver.QuestsTaken.Contains(31883));
        Assert.True(taker.QuestsTaken.Contains(31883) && !taker.QuestsGiven.Contains(31883));
        // The server has to choose from this one's list, so the client does not offer it by itself.
        NpcServices emissary = catalog.FindServices(29029)!;
        Assert.True(emissary.QuestsTaken.Contains(22631) && emissary.QuestsGiven.Count == 0);
        QuestPool pool = Assert.Single(catalog.QuestPools);
        Assert.Same(emissary.Pool, pool);
        Assert.Equal((1, 54, 2, 29429, 29947, 0, 2, 0),
            (pool.Id, pool.Quests.Count, pool.Size, pool.Item, pool.RedrawItem, pool.RedrawPrice, pool.MaxRedraws, pool.MaxAccepted));
        Assert.Contains(22631, pool.Quests);
        Assert.Equal(36, catalog.FindServices(2161)!.Shop[0]);
        Assert.NotNull(catalog.FindItem(36));
        Assert.True(catalog.FindServices(3479)!.HasFactions && catalog.FindServices(2168)!.HasStorage && catalog.FindServices(8542)!.HasMailbox);
        Assert.True(catalog.FindItem(8617)!.Flags.HasFlag(ItemFlags.CannotTrade));
        Assert.False(catalog.FindItem(800)!.Flags.HasFlag(ItemFlags.CannotTrade));
        Assert.False(catalog.FindServices(2161)!.HasFactions || catalog.FindServices(2161)!.HasMailbox);
        Assert.Equal((0, 8546), (catalog.FindItem(36)!.Ammunition, catalog.FindItem(212)!.Ammunition)); // A bow, which needs arrows

        // The client refuses the arrows without the levels of the bows, and shows them as broken without the durability.
        Assert.Equal("0000" + "FFFF" + "0000000000000000" + "64000000" + "64000000" + "14000000" + "62210000" + "03000000" + "00000000" + "01000000" + "12000000" + "0000000000000000",
            Convert.ToHexString(catalog.FindItem(410)!.CreateData()));
        Assert.Equal((0, 1), (catalog.FindItem(410)!.Price, catalog.FindItem(410)!.ShopPrice));
        // Kept from before the server knew that they have data. The other arrows need a better bow, and a sword does not use them.
        Assert.Equal((true, false), Shoots(212, 410));
        Assert.Equal((false, true), Shoots(212, 411));
        Assert.Equal((false, true), Shoots(212, 0));
        Assert.Equal((false, false), Shoots(36, 410));

        (bool HasAmmunition, bool NeedsAmmunition) Shoots(int weapon, int arrows)
        {
            Inventory inventory = new(new AngelEmu.Persistence.Character
            {
                Items = $$"""[{"Bag":1,"Slot":0,"Template":{{weapon}},"Count":1},{"Bag":1,"Slot":11,"Template":{{arrows}},"Count":9,"Data":""}]"""
            }, catalog);
            Assert.Equal(catalog.FindItem(arrows)?.CreateData() ?? [], inventory.Find(Bag.Equipment, Inventory.AmmunitionSlot)!.Data);
            return (inventory.HasAmmunition, inventory.NeedsAmmunition);
        }
        Destination destination = catalog.FindServices(2171)!.Destinations[3]; // Vila dos Eremitas
        Assert.Equal((2103, 200, 1, 974f), (destination.Id, destination.Price, destination.Level, MathF.Round(destination.Position.X)));
        Assert.Null(catalog.FindServices(13641));
        Assert.Superset(new HashSet<int> { 2103, 3802 }, catalog.TeleportPoints.ToHashSet());
        Assert.InRange(catalog.TeleportPoints.Max(), 1, ushort.MaxValue);
        Assert.Superset(new HashSet<int> { 1, 2, 54 }, catalog.FindServices(44674)!.Skills.ToHashSet());

        if (ClientSkills.Load(client) is ClientSkills skills)
        {
            SkillInfo tiger = skills.Find(54)!;
            Assert.Equal((0, SkillType.Attack, 10), (tiger.Class, tiger.Type, tiger.Levels.Count));
            Assert.Equal(new SkillLevel(9, 1000, 0, 12, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(1)), tiger.Levels[0] with { Attack = null });
            Assert.Equal((54, 64000, 75), (tiger.Levels[9].RequiredLevel, tiger.Levels[9].Spirit, tiger.Levels[9].Mana));
            Assert.Equal((4, SkillType.Passive), (skills.Find(82)!.Class, skills.Find(6)!.Type));
            Assert.Null(skills.Find(65000));

            // The numbers of the descriptions that the client shows.
            Assert.Null(tiger.Levels[0].Support);
            Assert.Equal(new Healing(665, 40), skills.Find(113)!.Levels[9].Support!.Healing);
            Assert.Equal(new Healing(1230), Assert.Single(skills.Find(116)!.Levels[9].Support!.Buffs).Healing);
            // One or two, always of the same material.
            PlantInfo root = elements.ReadPlants(new HashSet<int> { 3074 })[3074];
            Assert.Equal((1, 5, 10, 10, 5, 0), (root.Level, root.MinSeconds, root.MaxSeconds, root.Experience, root.Spirit, root.Tool));
            Assert.Equal([new Drop(795, 1)], root.Drops);
            Assert.Equal([(1, 0.9f), (2, 0.1f)], root.Counts);

            Assert.All(skills.Find(18)!.Levels, l => Assert.Equal((10, 0), (l.Support!.RevivalPercent, l.Support.ManaPercent)));
            Assert.Equal((40, 40), (skills.Find(548)!.Levels[0].Support!.RevivalPercent, skills.Find(549)!.Levels[0].Support!.ManaPercent));
            BuffInfo speed = Assert.Single(skills.Find(76)!.Levels[9].Support!.Buffs);
            Assert.Equal((44, 90, TimeSpan.FromSeconds(15)), (speed.Icon, speed.Changes[BuffStat.Speed], speed.Duration));
            Assert.Equal(TimeSpan.FromSeconds(10), skills.Find(2596)!.Levels[9].Support!.Buffs[0].Duration);
            foreach (int id in new[] { 15, 77, 82, 83, 89, 90, 91, 96, 111, 114, 115, 120, 121, 122, 124, 155, 176, 177, 178, 179, 180, 181, 191, 192, 193, 194,
                244, 254, 307, 308, 762, 1124, 1139, 1360, 1379, 1381, 1382, 4944 })
                Assert.All(skills.Find(id)!.Levels, l => Assert.NotNull(l.Support));

            // A recorded character did between 199 and 269 with the first one, and 45 each time with the bleeding.
            Assert.Equal(new AttackEffect(false) { Extra = 174.4 }, Round(skills.Find(102)!.Levels[1].Attack!));
            Assert.Equal(new AttackEffect(false) { Later = 297.7, Seconds = 15, Icon = 17 }, Round(skills.Find(195)!.Levels[1].Attack!));
            Assert.Equal(new AttackEffect(true) { Base = 90, Equipment = 70.2, Extra = 269.1 }, Round(skills.Find(2571)!.Levels[2].Attack!));
            Assert.Equal(new AttackEffect(false) { Equipment = 65, Extra = 3871.3 }, Round(skills.Find(63)!.Levels[2].Attack!));
            List<string> wrong = [];
            foreach (SkillInfo skill in Enumerable.Range(1, 5200).Select(skills.Find).OfType<SkillInfo>().Where(s => s.Levels.Any(l => l.Attack != null)))
            {
                Assert.Equal(SkillType.Attack, skill.Type);
                for (int i = 0; i < skill.Levels.Count; i++)
                {
                    AttackEffect attack = skill.Levels[i].Attack!;
                    if (!(attack is { Base: >= 0 and <= 300, Equipment: >= 0 and <= 1000, Extra: >= 0 and < 100_000, Later: >= 0 and < 100_000 }
                        && attack.Base + attack.Equipment >= 40 && attack.Extra + attack.Later + attack.Equipment + (attack.Base - 100) > 1))
                        wrong.Add($"{skill.Id} level {i + 1}: {attack}");
                }
                if (Sum(skill.Levels[^1]) < Sum(skill.Levels[0]))
                    wrong.Add($"{skill.Id} gets weaker");
            }
            Assert.True(wrong.Count == 0, string.Join('\n', wrong));
            Assert.Equal((110, 642.7), (skills.Find(126)!.Levels[0].Attack!.Equipment, Math.Round(skills.Find(126)!.Levels[0].Attack!.Extra, 1)));
            Assert.Equal((127, 1200), (skills.Find(2392)!.Class, skills.Find(2392)!.Levels[0].CastTime.TotalMilliseconds));

            static double Sum(SkillLevel level) => level.Attack!.Equipment + level.Attack.Extra + level.Attack.Later;
            static AttackEffect Round(AttackEffect e) => e with { Equipment = Math.Round(e.Equipment, 1), Extra = Math.Round(e.Extra, 1), Later = Math.Round(e.Later, 1) };
            SkillInfo first = skills.Find(1)!;
            Assert.Equal((0, SkillType.Attack), (first.Class, first.Type));
            Assert.InRange(first.Levels[0].RequiredLevel, 0, 6);
        }

        // A recorded character of the first class: 62 of vitality and 3 of magic.
        CharacterRules rules = elements.ReadRules();
        Character character = CreateCharacter(101);
        character.AddedVitality = 57;
        character.AddedMagic = -2;
        CharacterStats stats = rules.GetStats(character);
        Assert.Equal((3930, 1827, 3, 2), (stats.Health, stats.Mana, stats.HealthRecovery, stats.ManaRecovery));

        Character beginner = CreateCharacter(1);
        Assert.Equal(1, rules.AddExperience(beginner, 55));
        Assert.Equal(1, rules.AddExperience(beginner, 220));
        Assert.Equal(1, rules.AddExperience(beginner, 495));
    }

    /// <summary>Of the class 0.</summary>
    private static Character CreateCharacter(int level)
    {
        // Everything is empty: the name, the appearance and the equipment too.
        return new Character { Level = level, Info = new byte[50] };
    }

    private string Write(string content)
    {
        string path = _folder.File("npcs.json");
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void GeniesGrowWithTheirFactor()
    {
        // As in a recorded one, which needed 22 and 88 for the first levels.
        CharacterRules rules = new(new Dictionary<byte, CharacterClass>(), [55, 220, 495, 880, 1400]);
        byte[] data = new ItemInfo(1, ItemKind.Genie, 1, 0, 0) { Skills = [7] }.CreateData();
        Assert.Equal((0, 0), Genie.AddExperience(data, 21, 0.4f, rules));
        Assert.Equal((21, 1), (Genie.GetExperience(data), Genie.GetLevel(data)));
        Assert.Equal((1, 0), Genie.AddExperience(data, 80, 0.4f, rules));
        Assert.Equal((79, 2), (Genie.GetExperience(data), Genie.GetLevel(data)));
        Assert.Equal((3, 1), Genie.AddExperience(data, 9 + 198 + 352, 0.4f, rules));
        Assert.Equal((0, 5, 4, 2), (Genie.GetExperience(data), Genie.GetLevel(data), BitConverter.ToInt16(data, 6), BitConverter.ToInt16(data, 16)));
        Assert.Equal((1, 45), (Genie.GetShare(10), Genie.GetShare(1000)));
    }

    [Fact]
    public void GeniesHaveEnergy()
    {
        // Another recorded one, with 5 of vitality and 38 of energy that the player added.
        ItemInfo info = new(1, ItemKind.Genie, 1, 0, 0) { GenieVitality = 3, GenieEnergy = 5 };
        byte[] data = info.CreateData();
        (data[12], data[14]) = (5, 38);
        Assert.Equal(new GenieEnergy(1, 108, 186), Genie.GetEnergy(info, data));
    }

    // A header, a table of something else and the ones that the server uses.
    [Fact]
    public void QuestsAreReadWithTheirParts()
    {
        byte[] quest = Quest(0x1234, [Quest(0x1235, [], (0x591, 1), (0x59D, 1), (0x595, 0))],
            (0x1B4, 20), (0x1B8, 40), (0x1D8, 0), (0x5A1, 1), (0x591, 0), (0x595, 1));
        byte[] second = Quest(0x1234, [], (0, 1), (2, 0x1234), (0x591, 29), (0x7EA, 0x10), (0x7EB, 0x10));
        byte[] repeated = Quest(0x1236, [Quest(0x1237, [], (0x591, 29))], (0x7EA, 0x12));
        byte[] file = [1, 2, 3, 4, 237, 0, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 28, 0, 0, 0, .. BitConverter.GetBytes(28 + quest.Length),
            .. BitConverter.GetBytes(28 + quest.Length + repeated.Length), .. quest, .. repeated, .. second];
        File.WriteAllBytes(_folder.File("tasks.data"), file);
        File.WriteAllBytes(_folder.File("elements.data"), []);
        using (ClientQuests quests = ClientQuests.Load(_folder.File(""))!)
        {
            Assert.Null(quests.Find(0x1235));
            QuestInfo read = quests.Find(0x1234)!;
            Assert.Equal(("Name", 20, 40, QuestGoal.None, true, true), (read.Name, read.MinLevel, read.MaxLevel, read.Goal, read.EndsAtNpc, read.IsSupported));
            Assert.Equal(new QuestItem(7, 3, true, 0.5f), Assert.Single(read.Items));
            QuestInfo part = Assert.Single(read.Parts);
            Assert.Equal((0x1235, QuestGoal.Kill, false), (part.Id, part.Goal, part.EndsAtNpc));
            Assert.Equal(new QuestKill(7, 3), Assert.Single(part.Kills) with { Drop = null });

            // The same number in the other list.
            Assert.Equal([0x1234, 0x1236, 0x11234], quests.Ids.Order());
            Assert.True(quests.Find(0x11234) is { Id: 0x11234, Name: "Name", IsDecidedByClient: true, CanStartByItself: true, IsSupported: true });

            // The client decides a part of it, and it can be repeated.
            Assert.True(quests.Find(0x1236) is { IsSupported: false, Parts: [{ IsDecidedByClient: true, IsSupported: true }] });
        }

        // It ends too early, or is of another version.
        File.WriteAllBytes(_folder.File("tasks.data"), file[..^4]);
        using (ClientQuests damaged = ClientQuests.Load(_folder.File(""))!)
            Assert.Null(damaged.Find(0x11234));
        file[4] = 1;
        File.WriteAllBytes(_folder.File("tasks.data"), file);
        Assert.Throws<InvalidDataException>(() => ClientQuests.Load(_folder.File("")));
    }

    /// <summary>With one item, or one monster, of number 7 when there is a count for it.</summary>
    private static byte[] Quest(int id, byte[][] parts, params (int Offset, object Value)[] fields)
    {
        byte[] start = Record(0x7FB, [(2, id), .. fields]);
        for (int i = 0; i < 30; i++)
            BitConverter.GetBytes((ushort)((i < 4 ? "Name"[i] : 0) ^ id)).CopyTo(start, 6 + 2 * i);
        byte[] kill = BitConverter.ToInt32(start, 0x59D) == 1 ? Record(34, (0, 7), (4, 3)) : [];
        byte[] item = BitConverter.ToInt32(start, 0x5A1) == 1 ? Record(21, (0, 7), (4, 1), (5, 3), (9, 0.5f)) : [];
        const int rewards = 2 * 0x15E + 10 * 4 + 24 * 4 + 28 * 2 + 20 * 2 + 128 * 2, texts = 4 * 4 + 5 * 136;
        return [.. start, .. kill, .. item, .. new byte[rewards + texts], .. BitConverter.GetBytes(parts.Length), .. parts.SelectMany(p => p)];
    }

    private ClientElements LoadClient()
    {
        byte[] monster = Record(1852, (0, 20), (544, 30), (556, 2000), (592, 300), (596, 40));
        byte[] first = Record(1852, (0, 13641));
        (int Size, int Id)[] others = [(1560, 6), (356, 2), (1164, 128), (72, 127), (1172, 174), (72, 172), (376, 1796), (368, 399),
            (352, 5634), (344, 2590), (344, 6799), (356, 12812), (356, 12815), (208, 2106), (2116, 2312), (2152, 2309), (892, 410), (1092, 2109), (5448, 2241), (1096, 2252), (460, 2918),
            (1188, 2092), (908, 8794), (1088, 8784), (1356, 22181), (856, 2140),
            (476, 1996), (348, 2100), (348, 48338), (352, 3043), (84, 216), (472, 4), (1232, 2098), (72, 2099), (744, 3951), (72, 3937), (980, 3074)];
        byte[] other = [5, 0, 0, 0, .. Encoding.Unicode.GetBytes("Other")];
        File.WriteAllBytes(_folder.File("elements.data"), [0x5A, 0x02, 0x00, 0x30, 9, 9, 9, .. Table(other), .. Table(first, monster),
            .. Table(Class(0), Class(1)), .. Table(Record(668, (0, 202), (68, 220), (72, 495))),
            .. others.SelectMany(t => Table(Record(t.Size, (0, t.Id))))]);
        return ClientElements.Load(_folder.File(""));
    }

    private static byte[] Class(int number)
    {
        return Record(208, (0, number + 2), (68, number), (80, 0.8f), (84, 2.5f), (88, 3), (92, 2), (96, 2f), (100, 5f), (104, 3f), (108, 5f),
            (116, 15), (120, 9), (124, 10), (128, 10), (132, 30), (136, 18), (140, 1f));
    }

    private static byte[] Record(int size, params (int Offset, object Value)[] fields)
    {
        byte[] record = new byte[size];
        foreach ((int offset, object value) in fields)
            (value is float number ? BitConverter.GetBytes(number) : BitConverter.GetBytes((int)value)).CopyTo(record, offset);
        return record;
    }

    private static byte[] Table(params byte[][] records)
    {
        byte[][] compressed = [.. records.Select(r => new MppcCompressor().Compress(r).ToArray())];
        return
        [
            .. BitConverter.GetBytes(records.Length),
            .. records.SelectMany((r, i) => (byte[])[.. r[..4], .. BitConverter.GetBytes((ushort)compressed[i].Length)]),
            .. BitConverter.GetBytes(compressed.Sum(c => c.Length)),
            .. compressed.SelectMany(c => c)
        ];
    }
}
