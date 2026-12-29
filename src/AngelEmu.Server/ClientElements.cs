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
using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using AngelEmu.Network;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Server;

/// <summary>
/// The client's elements.data, where most of the game's numbers are. Since 1.8.7
/// it is a sequence of tables, each with the number of records, their ids and
/// compressed sizes, the total size and the records. Numbers are little endian.
/// </summary>
public sealed class ClientElements
{
    private const int MaxRecords = 60_000;
    private const int PlayerCurveId = 202;
    private const int MountType = 8781;

    // The tables have no names, and their order may change. They are found by the size of
    // their records, once decompressed, and one of the ids, which is the same in every version.
    private static readonly TableType Weapons = new(1560, 6);
    private static readonly TableType WeaponTypes = new(356, 2);
    private static readonly TableType Armors = new(1164, 128);
    private static readonly TableType ArmorTypes = new(72, 127);
    private static readonly TableType Ornaments = new(1172, 174);
    private static readonly TableType OrnamentTypes = new(72, 172);
    private static readonly TableType Potions = new(376, 1796);
    private static readonly TableType Materials = new(368, 399);
    private static readonly TableType Stones = new(352, 5634);
    private static readonly TableType SocketStones = new(476, 1996);
    private static readonly TableType TownScrolls = new(348, 2100);
    private static readonly TableType SkyStones = new(348, 48338);

    /// <summary>The scroll of resurrection, the money on the ground and others.</summary>
    private static readonly TableType SpecialItems = new(352, 3043);
    private static readonly TableType Attributes = new(84, 216);
    private static readonly TableType Recipes = new(472, 4);
    private static readonly TableType Craftsmen = new(1232, 2098);
    private static readonly TableType Decomposers = new(72, 2099);
    private static readonly TableType OtherItems = new(344, 2590);

    /// <summary>They call monsters. The game master's window of the client only creates these.</summary>
    private static readonly TableType MonsterCallers = new(344, 6799);
    private static readonly TableType QuestItems = new(208, 2106);
    private static readonly TableType FashionClothes = new(744, 3951);
    private static readonly TableType FashionTypes = new(72, 3937);
    private static readonly TableType Ammunition = new(892, 410);
    private static readonly TableType HealthCharms = new(356, 12812);
    private static readonly TableType ManaCharms = new(356, 12815);
    private static readonly TableType Wings = new(1188, 2092);
    private static readonly TableType Eggs = new(908, 8794);
    private static readonly TableType Pets = new(1088, 8784);
    private static readonly TableType Genies = new(1356, 22181);
    private static readonly TableType QuestStarters = new(856, 2140);
    private static readonly TableType Monsters = new(1852, 13641);
    private static readonly TableType Plants = new(980, 3074);
    private static readonly TableType Npcs = new(1092, 2109);
    private static readonly TableType Shops = new(5448, 2241);
    private static readonly TableType Teachers = new(1096, 2252);
    private static readonly TableType Teleports = new(460, 2918);
    private static readonly TableType QuestsGiven = new(2152, 2309);
    private static readonly TableType QuestsTaken = new(2116, 2312);
    private static readonly TableType Classes = new(208, 2);
    private static readonly TableType Curves = new(668, PlayerCurveId);

    private readonly byte[] _file;
    private readonly List<Table> _tables = [];

    /// <exception cref="InvalidDataException">The file has another format.</exception>
    private ClientElements(byte[] file)
    {
        _file = file;

        // The start of the file is not understood yet, so this looks for the tables.
        for (int position = 0; position < file.Length - 14;)
        {
            if (ReadTable(file, position) is Table table)
            {
                _tables.Add(table);
                position = table.End;
            }
            else
            {
                position++;
            }
        }
        if (_tables.Count == 0)
            throw new InvalidDataException("elements.data has no tables that this version understands.");
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    public static ClientElements Load(string clientPath)
    {
        string folder = ClientSignatureReader.FindDataFolder(clientPath);
        return new ClientElements(File.ReadAllBytes(ClientSignatureReader.FindEntry(folder, "elements.data")!));
    }

    /// <summary>Everything that the server uses, for the NPCs that it has.</summary>
    /// <param name="clientPath">Also has the places where the NPCs teleport to.</param>
    /// <param name="templates">The NPCs and monsters to look for. The ones that don't exist are left out.</param>
    public GameCatalog ReadCatalog(string clientPath, IReadOnlySet<int> templates, Func<int, SkillInfo?>? skills = null, Func<int, QuestInfo?>? quests = null,
        ITerrain? terrain = null, MapFilesData? mapFiles = null, IReadOnlyList<CashShopOffer>? cashShop = null, VipRules? vip = null,
        IReadOnlyList<CashShopOffer>? eventShop = null, IReadOnlyList<SafeZone>? safeZones = null)
    {
        Dictionary<int, Place> places = ReadPlaces(clientPath);
        return new GameCatalog(
            ReadRules(), ReadItems(ClientAttributes.Load(clientPath)), ReadMonsters(templates), ReadServices(templates, places),
            [.. places.Values.Where(p => p.Map == 1).Select(p => p.Position)], skills,
            [.. ReadRecords(Teleports).SelectMany(r => ReadDestinations(r, places)).Where(d => d.Price != int.MaxValue).Select(d => d.Id).Distinct().Order()], quests)
        {
            CashShop = cashShop ?? [],
            EventShop = eventShop ?? [],
            Vip = vip ?? new VipRules(),
            Recipes = ReadRecipes(),
            Plants = ReadPlants(templates),
            Terrain = terrain,
            SafeZones = safeZones ?? [],
            // Without keeping the whole file in memory.
            FindOtherMonster = id => Load(clientPath).ReadMonsters(new HashSet<int> { id }).GetValueOrDefault(id),
            MapFiles = mapFiles
        };
    }

    public Dictionary<int, MonsterInfo> ReadMonsters(IReadOnlySet<int> ids)
    {
        return ReadRecords(Monsters, ids.Contains).ToDictionary(r => ReadInt32(r, 0), r => new MonsterInfo(
            Level: ReadInt32(r, 544),
            Health: ReadInt32(r, 556),
            Experience: ReadInt32(r, 592),
            Spirit: ReadInt32(r, 596))
        {
            Defense = ReadInt32(r, 564),
            Money = ReadInt32(r, 600),
            MoneyVariation = ReadInt32(r, 604),
            SightRange = ReadInt32(r, 612),
            Damage = ReadInt32(r, 624),
            MaxDamage = ReadInt32(r, 628),
            AttackRange = ReadSingle(r, 672),
            AttackInterval = ReadSingle(r, 676),
            RunSpeed = ReadSingle(r, 736),
            IsAggressive = ReadInt32(r, 772) == 1,
            Skills = [.. Enumerable.Range(0, 4).Select(i => ReadInt32(r, 1716 + 4 * i)).Where(id => id > 0)],
            DropCounts = [.. Enumerable.Range(0, 4).Select(i => ReadSingle(r, 1284 + 4 * i))],
            DropRolls = Math.Clamp(ReadInt32(r, 1300), 0, 100),
            Drops = [.. Enumerable.Range(0, 32).Select(i => new Drop(ReadInt32(r, 1308 + 8 * i), ReadSingle(r, 1312 + 8 * i)))
                .Where(d => d.Template > 0 && d.Chance > 0)]
        });
    }

    /// <summary>Plants, ores and chests.</summary>
    public Dictionary<int, PlantInfo> ReadPlants(IReadOnlySet<int> ids)
    {
        return ReadRecords(Plants, ids.Contains).ToDictionary(r => ReadInt32(r, 0), r => new PlantInfo(ReadInt32(r, 76),
            [.. Enumerable.Range(0, 16).Select(i => new Drop(ReadInt32(r, 232 + 12 * i), ReadSingle(r, 236 + 12 * i))).Where(d => d.Chance > 0)],
            [.. Enumerable.Range(0, 2).Select(i => (ReadInt32(r, 424 + 8 * i), ReadSingle(r, 428 + 8 * i))).Where(c => c.Item2 > 0)])
        {
            Tool = ReadInt32(r, 80),
            SpendsTool = ReadInt32(r, 84) == 1,
            MinSeconds = Math.Max(0, ReadInt32(r, 88)),
            MaxSeconds = Math.Max(0, ReadInt32(r, 92)),
            Experience = Math.Max(0, ReadInt32(r, 96)),
            Spirit = Math.Max(0, ReadInt32(r, 100)),
            Quest = ReadInt32(r, 444)
        });
    }

    /// <summary>The kinds of items that the server understands. The fields were checked with recorded items.</summary>
    /// <param name="attributeTypes">What each attribute of the stones changes.</param>
    public Dictionary<int, ItemInfo> ReadItems(IReadOnlyDictionary<int, int>? attributeTypes = null)
    {
        Dictionary<int, ItemBonus?> attributes = ReadRecords(Attributes).ToDictionary(r => ReadInt32(r, 0),
            r => attributeTypes != null && attributeTypes.TryGetValue(ReadInt32(r, 0), out int type) ? ClientAttributes.Describe(type, ReadInt32(r, 72)) : null);
        Dictionary<int, float> intervals = ReadRecords(WeaponTypes).ToDictionary(r => ReadInt32(r, 0), r => ReadSingle(r, 344));
        Dictionary<int, long> slots = ReadRecords(ArmorTypes).Concat(ReadRecords(OrnamentTypes)).Concat(ReadRecords(FashionTypes))
            .ToDictionary(r => ReadInt32(r, 0), r => (long)ReadInt32(r, 68));

        IEnumerable<ItemInfo> weapons = ReadRecords(Weapons).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Weapon, 1, ReadInt32(r, 680), ReadInt32(r, 684), 1 << Inventory.WeaponSlot, ReadInt32(r, 608))
        {
            Flags = (ItemFlags)ReadInt32(r, 1556),
            Strength = ReadInt32(r, 592),
            Dexterity = ReadInt32(r, 596),
            Magic = ReadInt32(r, 600),
            Vitality = ReadInt32(r, 604),
            Level = ReadInt32(r, 612),
            WeaponType = ReadInt32(r, 4),
            WeaponLevel = ReadInt32(r, 620),
            Ammunition = ReadInt32(r, 76),
            Damage = ReadInt32(r, 632),
            MaxDamage = ReadInt32(r, 640),
            MagicDamage = ReadInt32(r, 644),
            MaxMagicDamage = ReadInt32(r, 652),
            AttackRange = ReadSingle(r, 656),
            AttackInterval = intervals.GetValueOrDefault(ReadInt32(r, 8), 1),
            Durability = ReadInt32(r, 664),
            RepairPrice = ReadInt32(r, 688),
            Sockets = [.. Enumerable.Range(0, 3).Select(i => ReadSingle(r, 704 + 4 * i))],
            Remains = ReadRemains(r, 1524)
        });
        IEnumerable<ItemInfo> armors = ReadRecords(Armors).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Armor, 1, ReadInt32(r, 492), ReadInt32(r, 496), slots.GetValueOrDefault(ReadInt32(r, 8)), ReadInt32(r, 388))
        {
            Flags = (ItemFlags)ReadInt32(r, 1124),
            Strength = ReadInt32(r, 372),
            Dexterity = ReadInt32(r, 376),
            Magic = ReadInt32(r, 380),
            Vitality = ReadInt32(r, 384),
            Level = ReadInt32(r, 392),
            Defense = ReadInt32(r, 404),
            MagicDefense = ReadInt32(r, 412),
            Mana = ReadInt32(r, 452),
            Health = ReadInt32(r, 460),
            Evasion = ReadInt32(r, 468),
            Durability = ReadInt32(r, 476),
            RepairPrice = ReadInt32(r, 500),
            Sockets = [.. Enumerable.Range(0, 5).Select(i => ReadSingle(r, 524 + 4 * i))],
            Remains = ReadRemains(r, 1084)
        });
        IEnumerable<ItemInfo> ornaments = ReadRecords(Ornaments).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Ornament, 1, ReadInt32(r, 584), ReadInt32(r, 588), slots.GetValueOrDefault(ReadInt32(r, 8)), ReadInt32(r, 480))
        {
            Flags = (ItemFlags)ReadInt32(r, 1168),
            Level = ReadInt32(r, 484),
            Damage = ReadInt32(r, 496),
            MaxDamage = ReadInt32(r, 496),
            MagicDamage = ReadInt32(r, 504),
            MaxMagicDamage = ReadInt32(r, 504),
            Defense = ReadInt32(r, 512),
            Durability = ReadInt32(r, 568),
            RepairPrice = ReadInt32(r, 592),
            Remains = ReadRemains(r, 1136)
        });
        IEnumerable<ItemInfo> potions = ReadRecords(Potions).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Potion, Stack(r, 364), ReadInt32(r, 356), ReadInt32(r, 360))
        {
            Flags = (ItemFlags)ReadInt32(r, 372),
            Level = ReadInt32(r, 332),
            Cooldown = TimeSpan.FromMilliseconds(ReadInt32(r, 336)),
            CooldownId = ReadInt32(r, 4) switch // From the client's code
            {
                1794 => 11,         // Health
                1802 => 12,         // Mana
                1810 => 3,          // Both
                1815 or 2038 => 13, // Antidotes
                _ => 0
            },
            Health = ReadInt32(r, 340),
            Mana = ReadInt32(r, 348)
        });
        IEnumerable<ItemInfo> materials = ReadRecords(Materials).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Material, Stack(r, 356), ReadInt32(r, 332), ReadInt32(r, 336)) { Flags = (ItemFlags)ReadInt32(r, 364) });
        IEnumerable<ItemInfo> stones = ReadRecords(Stones).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.EnergyStone, Stack(r, 336), ReadInt32(r, 328), ReadInt32(r, 332))
        {
            Flags = (ItemFlags)ReadInt32(r, 344),
            Energy = ReadInt32(r, 324)
        });
        IEnumerable<ItemInfo> skyStones = ReadRecords(SkyStones).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.SkyStone, Stack(r, 336), ReadInt32(r, 328), ReadInt32(r, 332))
        {
            Flags = (ItemFlags)ReadInt32(r, 344),
            Energy = Math.Max(0, ReadInt32(r, 324))
        });
        IEnumerable<ItemInfo> townScrolls = ReadRecords(TownScrolls).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.TownScroll, Stack(r, 336), ReadInt32(r, 328), ReadInt32(r, 332))
        {
            Flags = (ItemFlags)ReadInt32(r, 344),
            UseTime = TimeSpan.FromSeconds(Math.Clamp(ReadSingle(r, 324), 0, 60))
        });
        IEnumerable<ItemInfo> specialItems = ReadRecords(SpecialItems).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Other, Stack(r, 340), ReadInt32(r, 332), ReadInt32(r, 336))
        {
            Flags = (ItemFlags)ReadInt32(r, 348),
            Cooldown = TimeSpan.FromMilliseconds(Math.Max(0, ReadInt32(r, 328)))
        });
        IEnumerable<ItemInfo> socketStones = ReadRecords(SocketStones).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Other, Stack(r, 424), ReadInt32(r, 336), ReadInt32(r, 340))
        {
            Flags = (ItemFlags)ReadInt32(r, 432),
            Stone = new Stone(ReadInt32(r, 344), ReadInt32(r, 348), attributes.GetValueOrDefault(ReadInt32(r, 352)), attributes.GetValueOrDefault(ReadInt32(r, 356)))
        });
        IEnumerable<ItemInfo> clothes = ReadRecords(FashionClothes).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Fashion, 1, ReadInt32(r, 380), ReadInt32(r, 384), slots.GetValueOrDefault(ReadInt32(r, 8)))
        {
            Flags = (ItemFlags)ReadInt32(r, 408),
            Level = ReadInt32(r, 372),
            Gender = (byte)ReadInt32(r, 388)
        });
        IEnumerable<ItemInfo> ammunition = ReadRecords(Ammunition).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Ammunition, Stack(r, 880), ReadInt32(r, 856), ReadInt32(r, 860), 1 << 11)
        {
            Flags = (ItemFlags)ReadInt32(r, 888),
            Ammunition = ReadInt32(r, 4),
            WeaponLevel = ReadInt32(r, 840),
            MaxWeaponLevel = ReadInt32(r, 844),
            Damage = ReadInt32(r, 848),
            MaxDamage = ReadInt32(r, 848),
            Durability = 1      // They don't wear out, but without this the client shows them as broken
        });

        IEnumerable<ItemInfo> charms = ReadCharms(HealthCharms, ItemKind.HealthCharm, Inventory.HealthCharmSlot)
            .Concat(ReadCharms(ManaCharms, ItemKind.ManaCharm, Inventory.ManaCharmSlot));

        IEnumerable<ItemInfo> others = ReadRecords(OtherItems).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Other, Stack(r, 332), ReadInt32(r, 324), ReadInt32(r, 328)) { Flags = (ItemFlags)ReadInt32(r, 340) });
        // TODO: call the monster at 328 when the item is used.
        IEnumerable<ItemInfo> monsterCallers = ReadRecords(MonsterCallers).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Other, Stack(r, 332), 0, 0) { Flags = (ItemFlags)ReadInt32(r, 340) });
        IEnumerable<ItemInfo> questItems = ReadRecords(QuestItems).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Other, Stack(r, 196), 0, 0) { Flags = (ItemFlags)ReadInt32(r, 204) });
        IEnumerable<ItemInfo> wings = ReadRecords(Wings).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.Wings, 1, ReadInt32(r, 708), ReadInt32(r, 712), 1L << 12, ReadInt32(r, 756))
        {
            Flags = (ItemFlags)ReadInt32(r, 900),
            // Each one may have a little more, but this only uses the minimum.
            Level = ReadInt32(r, 720),
            FlySpeed = ReadSingle(r, 724),
            FastFlySpeed = ReadSingle(r, 732),
            FlyTime = (int)ReadSingle(r, 740),
            TimePerElement = (int)ReadSingle(r, 748)
        });
        Dictionary<int, byte[]> mounts = ReadRecords(Pets).Where(r => ReadInt32(r, 4) == MountType).ToDictionary(r => ReadInt32(r, 0));
        IEnumerable<ItemInfo> eggs = ReadRecords(Eggs).Select(r => new ItemInfo(ReadInt32(r, 0), ItemKind.Egg, Stack(r, 608), 0, 0)
        {
            Flags = (ItemFlags)ReadInt32(r, 624),
            HatchPrice = Math.Max(0, ReadInt32(r, 612)),
            RestorePrice = Math.Max(0, ReadInt32(r, 616)),
            Mount = mounts.TryGetValue(ReadInt32(r, 324), out byte[]? pet)
                ? new MountInfo(ReadInt32(pet, 0), ReadInt32(r, 0), ReadInt32(pet, 464), ReadInt32(pet, 456), ReadSingle(pet, 512)) : null
        });
        IEnumerable<ItemInfo> genies = ReadRecords(Genies).Select(r => new ItemInfo(ReadInt32(r, 0), ItemKind.Genie, 1, 0, 0, 1L << 23)
        {
            Flags = (ItemFlags)ReadInt32(r, 1352),
            GrowthFactor = ReadSingle(r, 1220),
            GenieEnergy = ReadInt32(r, 1232),
            GenieVitality = ReadInt32(r, 1236),
            Skills = [.. Enumerable.Range(0, 3).Select(i => ReadInt32(r, 1252 + 4 * i)).Where(id => id > 0)]
        });
        IEnumerable<ItemInfo> questStarters = ReadRecords(QuestStarters).Select(r => new ItemInfo(
            ReadInt32(r, 0), ItemKind.QuestStarter, Stack(r, 816), 0, 0)
        {
            Flags = (ItemFlags)ReadInt32(r, 824),
            Quests = [.. Enumerable.Range(0, 8).Select(i => new Drop(ReadInt32(r, 328 + 8 * i), ReadSingle(r, 332 + 8 * i))).TakeWhile(q => q.Template > 0)]
        });

        Dictionary<int, ItemInfo> items = [];
        foreach (ItemInfo item in others.Concat(monsterCallers).Concat(questItems).Concat(weapons).Concat(armors).Concat(ornaments).Concat(potions).Concat(materials).Concat(stones).Concat(townScrolls).Concat(skyStones).Concat(specialItems).Concat(socketStones).Concat(ammunition)
            .Concat(charms).Concat(clothes).Concat(wings).Concat(eggs).Concat(genies).Concat(questStarters))
            items[item.Id] = item;
        return items;

        IEnumerable<ItemInfo> ReadCharms(TableType type, ItemKind kind, int slot) => ReadRecords(type).Where(r => ReadInt32(r, 324) > 0).Select(r => new ItemInfo(
            ReadInt32(r, 0), kind, Stack(r, 344), ReadInt32(r, 336), ReadInt32(r, 340), 1L << slot)
        {
            Flags = (ItemFlags)ReadInt32(r, 352),
            Charm = new Charm(ReadInt32(r, 324), ReadSingle(r, 328), TimeSpan.FromMilliseconds(Math.Max(0, ReadInt32(r, 332))))
        });

        static int Stack(byte[] record, int position) => Math.Clamp(ReadInt32(record, position), 1, 99_999);

        static Remains? ReadRemains(byte[] record, int position)
        {
            int template = ReadInt32(record, position + 8), count = ReadInt32(record, position + 12);
            return template > 0 && count > 0
                ? new Remains(template, count, Math.Max(0, ReadInt32(record, position)), TimeSpan.FromSeconds(Math.Clamp(ReadInt32(record, position + 4), 0, 600))) : null;
        }
    }

    private Dictionary<int, Recipe> ReadRecipes()
    {
        return ReadRecords(Recipes).Select(r => new Recipe(ReadInt32(r, 0),
            [.. Enumerable.Range(0, 4).Select(i => new Drop(ReadInt32(r, 92 + 8 * i), ReadSingle(r, 96 + 8 * i))).Where(d => d.Template > 0)],
            Math.Max(1, ReadInt32(r, 128)),
            [.. Enumerable.Range(0, 32).Select(i => new Material(ReadInt32(r, 148 + 8 * i), ReadInt32(r, 152 + 8 * i))).Where(m => m.Template > 0 && m.Count > 0)],
            Math.Max(0, ReadInt32(r, 132)), TimeSpan.FromSeconds(Math.Clamp(ReadSingle(r, 136), 0, 600)), ReadSingle(r, 124),
            ReadInt32(r, 80), ReadInt32(r, 84), ReadInt32(r, 140), ReadInt32(r, 144)))
            .Where(r => r.Results.Count > 0 && r.Materials.Count > 0).ToDictionary(r => r.Id);
    }

    private Dictionary<int, NpcServices> ReadServices(IReadOnlySet<int> templates, Dictionary<int, Place> places)
    {
        List<byte[]> npcs = [.. ReadRecords(Npcs, templates.Contains)];
        Dictionary<int, byte[]> shops = Find(Shops, 740), teachers = Find(Teachers, 772), teleports = Find(Teleports, 780);
        Dictionary<int, byte[]> craftsmen = Find(Craftsmen, 796), decomposers = Find(Decomposers, 800);
        Dictionary<int, byte[]> given = Find(QuestsGiven, 760), taken = Find(QuestsTaken, 764);
        return npcs.ToDictionary(r => ReadInt32(r, 0), r => new NpcServices(
            shops.TryGetValue(ReadInt32(r, 740), out byte[]? shop) ? ReadShop(shop) : [],
            teleports.TryGetValue(ReadInt32(r, 780), out byte[]? teleport) ? ReadDestinations(teleport, places) : [],
            teachers.TryGetValue(ReadInt32(r, 772), out byte[]? teacher)
                ? ReadNumbers(teacher, 68) : new HashSet<int>(),
            ReadInt32(r, 776) != 0)
        {
            // With a number after the name, the server chooses some of them for each player,
            // and the client does not offer the list by itself.
            QuestsGiven = given.TryGetValue(ReadInt32(r, 760), out byte[]? giver) && ReadInt32(giver, 68) == 0
                ? ReadNumbers(giver, 104, 8) : new HashSet<int>(),
            Repairs = ReadInt32(r, 748) != 0,
            PlacesStones = ReadInt32(r, 752) != 0,
            RemovesStones = ReadInt32(r, 756) != 0,
            Recipes = craftsmen.TryGetValue(ReadInt32(r, 796), out byte[]? craftsman) ? ReadRecipePages(craftsman) : new HashSet<int>(),
            DecomposingSkill = decomposers.TryGetValue(ReadInt32(r, 800), out byte[]? decomposer) ? ReadInt32(decomposer, 68) : null,
            HasStorage = ReadInt32(r, 792) != 0,
            HasFactions = (ReadInt32(r, 852) & 0x10) != 0,
            HasMailbox = (ReadInt32(r, 852) & 0x40) != 0,
            Pool = giver != null && ReadInt32(giver, 68) is > 0 and <= 32 ? ReadPool(giver) : null,
            QuestsTaken = taken.TryGetValue(ReadInt32(r, 764), out byte[]? taker) ? ReadNumbers(taker, 68) : new HashSet<int>()
        });

        // Each of the 8 pages has a title and 32 recipes.
        static HashSet<int> ReadRecipePages(byte[] record)
        {
            return Enumerable.Range(0, 8 * 32).Select(i => ReadInt32(record, 92 + 144 * (i / 32) + 4 * (i % 32))).Where(id => id > 0).ToHashSet();
        }

        // From there to the end of the record. The empty places have 0.
        static HashSet<int> ReadNumbers(byte[] record, int start, int step = 4)
        {
            return Enumerable.Range(0, (record.Length - start) / step).Select(i => ReadInt32(record, start + step * i)).Where(id => id > 0).ToHashSet();
        }

        // The number of quests is there twice, with the same value except in one of them.
        static QuestPool ReadPool(byte[] record) => new(ReadInt32(record, 68), ReadNumbers(record, 104, 8), ReadInt32(record, 92))
        {
            Item = ReadInt32(record, 72),
            RedrawItem = ReadInt32(record, 76),
            RedrawPrice = ReadInt32(record, 80),
            MaxRedraws = ReadInt32(record, 84),
            MaxAccepted = ReadInt32(record, 96)
        };

        Dictionary<int, byte[]> Find(TableType type, int field)
        {
            HashSet<int> ids = [.. npcs.Select(r => ReadInt32(r, field))];
            return ReadRecords(type, ids.Contains).ToDictionary(r => ReadInt32(r, 0));
        }
    }

    /// <summary>8 pages of 32 items. The ones with other numbers are not sold for money.</summary>
    private static Dictionary<int, int> ReadShop(byte[] record)
    {
        Dictionary<int, int> items = [];
        for (int i = 0; i < 8 * 32; i++)
        {
            int position = 100 + i / 32 * 672 + i % 32 * 20;
            if (ReadInt32(record, position) is > 0 and int item
                && record.AsSpan(position + 4, 16).IndexOfAnyExcept((byte)0) < 0)
                items[i] = item;
        }
        return items;
    }

    private static List<Destination> ReadDestinations(byte[] record, Dictionary<int, Place> places)
    {
        List<Destination> destinations = [];
        for (int i = 72; i + 12 <= 456 && ReadInt32(record, i) != 0; i += 12)
        {
            // Position 0 of the client's list must remain the first, so nothing is left out.
            Place? place = places.GetValueOrDefault(ReadInt32(record, i));
            bool isReachable = place is { Map: 1 };
            destinations.Add(new Destination(
                ReadInt32(record, i), place?.Position ?? default, ReadInt32(record, i + 4), isReachable ? ReadInt32(record, i + 8) : int.MaxValue));
        }
        return destinations;
    }

    /// <summary>One in each line: id, "name", map, "position" and others, separated by tabs.</summary>
    private static Dictionary<int, Place> ReadPlaces(string clientPath)
    {
        string path = Path.Combine(ClientSignatureReader.FindDataFolder(clientPath), "..", "maps", "world", "world_targets.txt");
        Dictionary<int, Place> places = [];
        if (!File.Exists(path))
            return places;
        foreach (string line in File.ReadLines(path, Encoding.Unicode))
        {
            string[] fields = [.. line.Split('\t').Select(f => f.Trim(' ', '"', '\r'))];
            if (fields.Length < 4 || !int.TryParse(fields[0], out int id) || !int.TryParse(fields[2], out int map))
                continue;
            float[] position = [.. fields[3].Split(',').Select(p => float.TryParse(p, CultureInfo.InvariantCulture, out float n) ? n : float.NaN)];
            if (position.Length == 3 && position.All(float.IsFinite))
                places[id] = new Place(map, new Position(position[0], position[1], position[2]));
        }
        return places;
    }

    /// <summary>Checked with a recorded level 101 character, whose health and mana come out exact.</summary>
    public CharacterRules ReadRules()
    {
        Dictionary<byte, CharacterClass> classes = ReadRecords(Classes).ToDictionary(r => (byte)ReadInt32(r, 68), r => new CharacterClass(
            HealthRecovery: ReadInt32(r, 88),
            ManaRecovery: ReadInt32(r, 92),
            WalkSpeed: ReadSingle(r, 96),
            RunSpeed: ReadSingle(r, 100),
            SwimSpeed: ReadSingle(r, 104),
            FlySpeed: ReadSingle(r, 108),
            HealthPerVitality: ReadInt32(r, 116),
            ManaPerMagic: ReadInt32(r, 120),
            AccuracyPerDexterity: ReadInt32(r, 124),
            EvasionPerDexterity: ReadInt32(r, 128),
            HealthPerLevel: ReadInt32(r, 132),
            ManaPerLevel: ReadInt32(r, 136),
            DamagePerLevel: ReadSingle(r, 140),
            AttackInterval: ReadSingle(r, 80),
            AttackRange: ReadSingle(r, 84)));

        byte[] curve = ReadRecords(Curves, id => id == PlayerCurveId).Single();
        int[] experience = [.. Enumerable.Range(0, (curve.Length - 68) / 4).Select(i => ReadInt32(curve, 68 + 4 * i)).TakeWhile(e => e > 0)];
        return new CharacterRules(classes, experience);
    }

    /// <summary>Accepts only a table whose sizes add up.</summary>
    private static Table? ReadTable(byte[] file, int position)
    {
        int count = ReadInt32(file, position);
        if (count is <= 0 or > MaxRecords || position + 8L + 6L * count > file.Length)
            return null;
        int records = position + 8 + 6 * count;
        int total = ReadInt32(file, records - 4);
        if (total <= 0 || total > file.Length - records)
            return null;

        long sum = 0;
        for (int i = 0; i < count; i++)
        {
            int size = ReadSize(file, position, i);
            sum += size;
            if (size == 0 || sum > total)
                return null;
        }
        return sum == total ? new Table(position, count, records, records + total) : null;
    }

    /// <exception cref="InvalidDataException">It is not in the file.</exception>
    private IEnumerable<byte[]> ReadRecords(TableType type, Func<int, bool>? filter = null)
    {
        Table table = _tables.Find(t => IsOfType(t, type))
            ?? throw new InvalidDataException($"elements.data has no table with {type.KnownId} and records of {type.RecordSize} bytes.");
        int position = table.Records;
        for (int i = 0; i < table.Count; i++)
        {
            int id = ReadId(_file, table.Start, i);
            int size = ReadSize(_file, table.Start, i);
            if (filter == null || filter(id))
            {
                byte[] record = Decompress(_file, position, size);
                if (record.Length != type.RecordSize || ReadInt32(record, 0) != id)
                    throw new InvalidDataException($"Record {id} in elements.data is damaged.");
                yield return record;
            }
            position += size;
        }
    }

    private bool IsOfType(Table table, TableType type)
    {
        int position = table.Records;
        for (int i = 0; i < table.Count; i++)
        {
            int size = ReadSize(_file, table.Start, i);
            if (ReadId(_file, table.Start, i) == type.KnownId)
            {
                try
                {
                    return Decompress(_file, position, size).Length == type.RecordSize;
                }
                catch (InvalidDataException)
                {
                    return false;
                }
            }
            position += size;
        }
        return false;
    }

    private static byte[] Decompress(byte[] file, int position, int size)
    {
        return new MppcDecompressor().Decompress(file[position..(position + size)]);
    }

    private static int ReadId(byte[] file, int table, int index) => ReadInt32(file, table + 4 + 6 * index);

    private static int ReadSize(byte[] file, int table, int index)
    {
        return BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(table + 8 + 6 * index));
    }

    private static int ReadInt32(byte[] data, int position) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));

    private static float ReadSingle(byte[] data, int position) => BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(position));

    private readonly record struct TableType(int RecordSize, int KnownId);

    private sealed record Place(int Map, Position Position);

    private sealed record Table(int Start, int Count, int Records, int End);
}
