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

        // Recorded items. Only what refining and extra attributes change is different.
        Dictionary<int, ItemInfo> items = elements.ReadItems();
        ItemInfo axe = items[50203];
        Assert.Equal((100, 255, 300, 50, 927, 24f, 3.5f), (axe.Level, axe.Classes, axe.Strength, axe.Dexterity, axe.Damage, axe.AttackInterval * 20, axe.AttackRange));
        Assert.StartsWith("6400FF002C01000032000000", Convert.ToHexString(axe.CreateData()));
        Assert.StartsWith("5F00FFFFF500000035000000", Convert.ToHexString(items[32526].CreateData()));
        Assert.Equal((1088, 1L << 4), (items[32526].Defense, items[32526].Slots));
        Assert.Equal((1L << 9 | 1L << 10, 77), (items[6190].Slots, items[6190].Damage));
        Assert.Equal((1000, 10, 480), (items[5634].StackLimit, items[5634].Price, items[5634].ShopPrice));
        Assert.Equal((30, 11, 15), (items[8617].Health, items[8617].CooldownId, items[8617].Cooldown.TotalSeconds));
        Assert.Equal((12, 3, 13), (items[1804].CooldownId, items[1812].CooldownId, items[1817].CooldownId));

        GameCatalog catalog = elements.ReadCatalog(client, new HashSet<int> { 2161, 2171, 13641, 44674 });
        Assert.Equal(36, catalog.FindServices(2161)!.Shop[0]);
        Assert.NotNull(catalog.FindItem(36));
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
            Assert.Equal(new SkillLevel(9, 1000, 0, 12, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(1)), tiger.Levels[0]);
            Assert.Equal((54, 64000, 75), (tiger.Levels[9].RequiredLevel, tiger.Levels[9].Spirit, tiger.Levels[9].Mana));
            Assert.Equal((4, SkillType.Passive), (skills.Find(82)!.Class, skills.Find(6)!.Type));
            Assert.Null(skills.Find(65000));

            // The numbers of the descriptions that the client shows.
            Assert.Null(tiger.Levels[0].Support);
            Assert.Equal(new Healing(665, 40), skills.Find(113)!.Levels[9].Support!.Healing);
            Assert.Equal(new Healing(1230), Assert.Single(skills.Find(116)!.Levels[9].Support!.Buffs).Healing);
            BuffInfo speed = Assert.Single(skills.Find(76)!.Levels[9].Support!.Buffs);
            Assert.Equal((44, 90, TimeSpan.FromSeconds(15)), (speed.Icon, speed.Changes[BuffStat.Speed], speed.Duration));
            Assert.Equal(TimeSpan.FromSeconds(10), skills.Find(2596)!.Levels[9].Support!.Buffs[0].Duration);
            foreach (int id in new[] { 15, 77, 82, 83, 89, 90, 91, 96, 111, 114, 115, 120, 121, 122, 124, 155, 176, 177, 178, 179, 180, 181, 191, 192, 193, 194,
                244, 254, 307, 308, 762, 1124, 1139, 1360, 1379, 1381, 1382, 4944 })
                Assert.All(skills.Find(id)!.Levels, l => Assert.NotNull(l.Support));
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

    // A header, a table of something else and the ones that the server uses.
    private ClientElements LoadClient()
    {
        byte[] monster = Record(1852, (0, 20), (544, 30), (556, 2000), (592, 300), (596, 40));
        byte[] first = Record(1852, (0, 13641));
        (int Size, int Id)[] others = [(1560, 6), (356, 2), (1164, 128), (72, 127), (1172, 174), (72, 172), (376, 1796), (368, 399),
            (352, 5634), (892, 410), (1092, 2109), (5448, 2241), (1096, 2252), (460, 2918)];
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
