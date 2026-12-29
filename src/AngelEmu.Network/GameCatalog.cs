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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

public enum ItemKind
{
    Other,
    Weapon,
    Armor,
    Ornament,
    Potion,
    Wings,

    /// <summary>A pet comes from it.</summary>
    Egg,
    Genie,

    /// <summary>Starts a quest when used.</summary>
    QuestStarter,

    /// <summary>To make other items.</summary>
    Material,

    /// <summary>Clothes that only change the appearance.</summary>
    Fashion,

    /// <summary>Takes the character to a town.</summary>
    TownScroll,

    /// <summary>Feeds the wings.</summary>
    EnergyStone,

    /// <summary>Gives the points that the portals spend.</summary>
    SkyStone,

    /// <summary>Arrows and bullets.</summary>
    Ammunition,

    // While worn, they recover the character by themselves. See ItemInfo.Charm.
    HealthCharm,
    ManaCharm
}

/// <summary>An item that recovers the character by itself, until its amount ends.</summary>
/// <param name="Trigger">It only works below this part of the maximum, from 0 to 1.</param>
public sealed record Charm(int Amount, float Trigger, TimeSpan Cooldown);

/// <summary>What the client's data says about a pet that can be ridden.</summary>
/// <param name="Level">That the character needs.</param>
/// <param name="Classes">One bit for each class that can ride it.</param>
/// <param name="Egg">The item that it comes from.</param>
public sealed record MountInfo(int Template, int Egg, int Level, int Classes, float Speed);

/// <summary>What cannot be done with an item. The other bits are not understood yet.</summary>
[Flags]
public enum ItemFlags
{
    None = 0,
    CannotDrop = 0x02,
    CannotSell = 0x04,
    CannotTrade = 0x10
}

/// <summary>What the client's data says about an item.</summary>
/// <param name="StackLimit">How many fit in a slot.</param>
/// <param name="Price">What the NPCs pay for it.</param>
/// <param name="ShopPrice">What they ask for it.</param>
/// <param name="Slots">One bit for each equipment slot where it can be.</param>
/// <param name="Classes">One bit for each class that can use it.</param>
public sealed record ItemInfo(int Id, ItemKind Kind, int StackLimit, int Price, int ShopPrice, long Slots = 0, int Classes = -1)
{
    private const ushort White = 0x7FFF;

    public ItemFlags Flags { get; init; }

    // Requirements.
    public int Level { get; init; }
    public int Strength { get; init; }
    public int Dexterity { get; init; }
    public int Magic { get; init; }
    public int Vitality { get; init; }

    /// <summary>Of the characters that can wear it, or null for any.</summary>
    public byte? Gender { get; init; }

    // What it gives.
    public int Damage { get; init; }
    public int MaxDamage { get; init; }
    public int MagicDamage { get; init; }
    public int MaxMagicDamage { get; init; }
    public int Defense { get; init; }
    public int MagicDefense { get; init; }
    public int Evasion { get; init; }

    /// <summary>For the potions, what they recover.</summary>
    public int Health { get; init; }
    public int Mana { get; init; }

    public int Durability { get; init; }

    /// <summary>What the NPCs ask to repair it when it has no durability left.</summary>
    public int RepairPrice { get; init; }

    // Of the weapons.
    public int WeaponType { get; init; }
    public int WeaponLevel { get; init; }

    /// <summary>The type that it shoots, or 0 when it does not need any. Also of the arrows themselves.</summary>
    public int Ammunition { get; init; }

    /// <summary>Of the weapons that can shoot these arrows.</summary>
    public int MaxWeaponLevel { get; init; }
    public float AttackInterval { get; init; }
    public float AttackRange { get; init; }

    /// <summary>Of a new charm, or null for the other items.</summary>
    public Charm? Charm { get; init; }

    /// <summary>What it gives in a socket, or null when it is not a stone.</summary>
    public Stone? Stone { get; init; }

    /// <summary>What is left when an NPC takes it apart, or null when that is not possible.</summary>
    public Remains? Remains { get; init; }

    /// <summary>The chance of each number of sockets, from none, for the ones that players make.</summary>
    public IReadOnlyList<float> Sockets { get; init; } = [];

    // Of the wings. The speeds are added to the ones of the character, and the times are in seconds.
    public float FlySpeed { get; init; }
    public float FastFlySpeed { get; init; }
    public int FlyTime { get; init; }

    /// <summary>What the wings gain with each point of <see cref="Energy"/>.</summary>
    public int TimePerElement { get; init; }

    /// <summary>Of the stones that feed the wings, or the points of the ones for the portals.</summary>
    public int Energy { get; init; }

    /// <summary>How long it takes to use it.</summary>
    public TimeSpan UseTime { get; init; }

    /// <summary>What comes from an egg, or null when it is a kind of pet that is not supported yet.</summary>
    public MountInfo? Mount { get; init; }
    public int HatchPrice { get; init; }

    /// <summary>What it costs to turn the pet into the egg again.</summary>
    public int RestorePrice { get; init; }

    // Of the genies.
    public float GrowthFactor { get; init; }
    public int GenieVitality { get; init; }
    public int GenieEnergy { get; init; }
    public IReadOnlyList<int> Skills { get; init; } = [];

    /// <summary>One of these starts when the item is used.</summary>
    public IReadOnlyList<Drop> Quests { get; init; } = [];

    /// <returns>One of <see cref="Quests"/>, or null when none came out.</returns>
    public int? PickQuest(Random random)
    {
        int chosen = Drop.Pick([.. Quests.Select(q => q.Chance)], random);
        return chosen < 0 ? null : Quests[chosen].Template;
    }

    /// <summary>Of the potions.</summary>
    public TimeSpan Cooldown { get; init; }

    /// <summary>The potions with the same number wait together. 0 when it is not known.</summary>
    public int CooldownId { get; init; }

    public ItemInfo Add(ItemBonus bonus) => this with
    {
        Damage = Damage + bonus.Damage,
        MaxDamage = MaxDamage + bonus.MaxDamage,
        MagicDamage = MagicDamage + bonus.MagicDamage,
        MaxMagicDamage = MaxMagicDamage + bonus.MaxMagicDamage,
        Defense = Defense + bonus.Defense,
        MagicDefense = MagicDefense + bonus.MagicDefense,
        Health = Health + bonus.Health,
        Mana = Mana + bonus.Mana,
        Evasion = Evasion + bonus.Evasion
    };

    /// <summary>The attributes of a new one, as the client expects them. Checked with recorded items.</summary>
    /// <param name="sockets">Only for weapons and armors.</param>
    public byte[] CreateData(int sockets = 0)
    {
        switch (Kind)
        {
            case ItemKind.Wings:
                return CreateWings();
            case ItemKind.Egg when Mount != null:
                return CreateEgg(Mount);
            case ItemKind.Genie:
                return CreateGenie();
            case ItemKind.Fashion:
                return CreateFashion();
            case ItemKind.HealthCharm or ItemKind.ManaCharm when Charm != null:
                PacketWriter charm = new();
                charm.WriteInt32LittleEndian(Charm.Amount);
                charm.WriteSingleLittleEndian(Charm.Trigger);
                return charm.Written.ToArray();
        }
        if (Kind is not (ItemKind.Weapon or ItemKind.Armor or ItemKind.Ornament or ItemKind.Ammunition))
            return [];

        PacketWriter writer = new();
        foreach (int value in new[] { Level, Classes, Strength, Vitality, Dexterity, Magic })
            writer.WriteUInt16LittleEndian((ushort)value);
        writer.WriteInt32LittleEndian(Durability * 100);
        writer.WriteInt32LittleEndian(Durability * 100);    // Maximum
        writer.WriteUInt16LittleEndian((ushort)(Kind switch { ItemKind.Weapon => 44, ItemKind.Ammunition => 20, _ => 36 })); // Size of the values
        writer.WriteUInt16LittleEndian(0);                  // Who made it
        switch (Kind)
        {
            case ItemKind.Weapon:
                foreach (int value in new[] { Ammunition != 0 ? 1 : 0, WeaponType, WeaponLevel, Ammunition, Damage, MaxDamage, MagicDamage, MaxMagicDamage })
                    writer.WriteInt32LittleEndian(value);
                writer.WriteInt32LittleEndian((int)MathF.Round(AttackInterval * 20));
                writer.WriteSingleLittleEndian(AttackRange);
                writer.WriteInt32LittleEndian(0);           // Minimum range
                break;

            case ItemKind.Ammunition:
                foreach (int value in new[] { Ammunition, Damage, 0, WeaponLevel, MaxWeaponLevel })
                    writer.WriteInt32LittleEndian(value);
                break;

            case ItemKind.Armor:
                foreach (int value in new[] { Defense, Evasion, Mana, Health })
                    writer.WriteInt32LittleEndian(value);
                break;

            case ItemKind.Ornament:
                foreach (int value in new[] { Damage, MagicDamage, Defense, Evasion })
                    writer.WriteInt32LittleEndian(value);
                break;
        }
        for (int i = 0; i < 5 && Kind is (ItemKind.Armor or ItemKind.Ornament); i++)
            writer.WriteInt32LittleEndian(MagicDefense);    // One for each element
        writer.WriteUInt16LittleEndian((ushort)sockets);
        writer.WriteUInt16LittleEndian(0);                  // The client keeps it, but does not use it
        writer.WriteBytes(new byte[4 * sockets]);           // The stones
        writer.WriteInt32LittleEndian(0);                   // Extra attributes
        return writer.Written.ToArray();
    }

    private byte[] CreateWings()
    {
        PacketWriter writer = new();
        writer.WriteInt32LittleEndian(FlyTime);
        writer.WriteInt32LittleEndian(FlyTime);             // Maximum
        writer.WriteUInt16LittleEndian((ushort)Level);
        writer.WriteUInt16LittleEndian(1);                  // Grade
        writer.WriteInt32LittleEndian(Classes);
        writer.WriteInt32LittleEndian(TimePerElement);
        writer.WriteSingleLittleEndian(FlySpeed);
        writer.WriteSingleLittleEndian(FastFlySpeed);
        writer.WriteBytes([1, 0, 3, 2]);                    // Unknown, as recorded
        return writer.Written.ToArray();
    }

    private byte[] CreateFashion()
    {
        PacketWriter writer = new();
        writer.WriteInt32LittleEndian(Level);
        writer.WriteUInt16LittleEndian(White);
        writer.WriteUInt16LittleEndian(Gender ?? 0);
        return writer.Written.ToArray();
    }

    /// <summary>Of fashion clothes with these attributes, with 5 bits for each of red, green and blue.</summary>
    public static ushort GetColor(ReadOnlySpan<byte> fashion) => fashion.Length < 6 ? White : BinaryPrimitives.ReadUInt16LittleEndian(fashion[4..]);

    private static byte[] CreateEgg(MountInfo mount)
    {
        PacketWriter writer = new();
        writer.WriteInt32LittleEndian(mount.Level);
        writer.WriteInt32LittleEndian(mount.Classes);
        writer.WriteInt32LittleEndian(0);                   // Loyalty
        writer.WriteInt32LittleEndian(mount.Template);
        writer.WriteInt32LittleEndian(0);                   // The one to show, when it is another
        writer.WriteInt32LittleEndian(mount.Egg);
        writer.WriteInt32LittleEndian(0);                   // Kind: a mount
        writer.WriteInt32LittleEndian(1);                   // Level
        writer.WriteBytes(new byte[28]);
        return writer.Written.ToArray();
    }

    private byte[] CreateGenie()
    {
        PacketWriter writer = new();
        writer.WriteInt32LittleEndian(0);                   // Experience
        writer.WriteUInt16LittleEndian(1);                  // Level
        writer.WriteUInt16LittleEndian(0);                  // Attribute points
        writer.WriteBytes(new byte[8]);                     // Attributes that the player added
        writer.WriteUInt16LittleEndian(1);                  // Affinity
        writer.WriteBytes(new byte[12]);                    // How it is used, and the refinement
        writer.WriteInt32LittleEndian(20_000);              // Stamina, as recorded
        writer.WriteInt32LittleEndian(0);                   // Status
        writer.WriteInt32LittleEndian(0);                   // Its own equipment
        writer.WriteInt32LittleEndian(Skills.Count);
        foreach (int skill in Skills)
        {
            writer.WriteUInt16LittleEndian((ushort)skill);
            writer.WriteUInt16LittleEndian(1);              // Level
        }
        return writer.Written.ToArray();
    }
}

/// <param name="Chance">From 0 to 1.</param>
public readonly record struct Drop(int Template, float Chance)
{
    /// <returns>The position of one of them, or -1 when the chances don't add up to 1 and none came out.</returns>
    public static int Pick(IReadOnlyList<float> chances, Random random)
    {
        double value = random.NextDouble();
        for (int i = 0; i < chances.Count; i++)
        {
            value -= chances[i];
            if (value < 0)
                return i;
        }
        return -1;
    }
}

/// <summary>What the client's data says about a monster.</summary>
/// <param name="Experience">Before any bonus, like the spirit.</param>
/// <param name="AttackInterval">In seconds.</param>
/// <param name="DropRolls">How many times it drops something.</param>
/// <param name="DropCounts">The chance of dropping 0, 1, 2 and 3 items each time.</param>
public sealed record MonsterInfo(int Level, int Health, int Experience, int Spirit)
{
    public int Money { get; init; }
    public int MoneyVariation { get; init; }
    public int Defense { get; init; }
    public int Damage { get; init; }
    public int MaxDamage { get; init; }
    public float AttackRange { get; init; }
    public float AttackInterval { get; init; }
    public float RunSpeed { get; init; }
    public float SightRange { get; init; }

    /// <summary>Attacks the players without being attacked first.</summary>
    public bool IsAggressive { get; init; }

    /// <summary>What it uses while it fights. Some of the numbers may not be skills of monsters.</summary>
    public IReadOnlyList<int> Skills { get; init; } = [];

    public int DropRolls { get; init; }
    public IReadOnlyList<float> DropCounts { get; init; } = [];
    public IReadOnlyList<Drop> Drops { get; init; } = [];

    /// <returns>The templates of what the monster leaves.</returns>
    public List<int> RollDrops(Random random)
    {
        List<int> result = [];
        for (int roll = 0; roll < DropRolls; roll++)
        {
            int count = Drop.Pick(DropCounts, random);
            for (int i = 0; i < count; i++)
            {
                int drop = Drop.Pick([.. Drops.Select(d => d.Chance)], random);
                if (drop >= 0)
                    result.Add(Drops[drop].Template);
            }
        }
        return result;
    }
}

/// <summary>Something in the cash shop.</summary>
/// <param name="Count">How many items come with each purchase.</param>
/// <param name="Options">The ways to buy it. Only the ones with a price exist.</param>
public sealed record CashShopOffer(int Id, int Template, int Count, IReadOnlyList<CashShopOption> Options);

/// <param name="Lasts">For the items that disappear some time after the purchase, or zero.</param>
public sealed record CashShopOption(int Price, TimeSpan Lasts);

/// <summary>The VIP levels of the accounts, which the client calls crown.</summary>
public sealed record VipRules
{
    /// <summary>The points of each level, from the first one.</summary>
    public IReadOnlyList<int> Needed { get; init; } = [];

    /// <summary>At each level.</summary>
    public IReadOnlyList<int> LostEachDay { get; init; } = [];

    /// <summary>For coming back to life, in hundredths.</summary>
    public int RevivalPrice { get; init; }

    public int GetLevel(int points) => Needed.Count(n => points >= n);

    /// <returns>The points that remain.</returns>
    public int LoseDays(int points, int days)
    {
        for (int day = 0; day < days && GetLevel(points) is > 0 and int level; day++)
            points -= Math.Clamp(LostEachDay[level - 1], 1, points);
        return points;
    }
}

/// <param name="Price">For going there.</param>
public sealed record Destination(int Id, Position Position, int Price, int Level);

/// <summary>What an attribute adds to an item.</summary>
public sealed record ItemBonus
{
    public int Damage { get; init; }
    public int MaxDamage { get; init; }
    public int MagicDamage { get; init; }
    public int MaxMagicDamage { get; init; }
    public int Defense { get; init; }
    public int MagicDefense { get; init; }
    public int Health { get; init; }
    public int Mana { get; init; }
    public int Evasion { get; init; }
}

/// <param name="Price">For putting it in a socket.</param>
/// <param name="RemovalPrice">For removing it, which destroys it.</param>
/// <param name="Weapon">What it gives in a weapon, or null when the server does not use it yet.</param>
public sealed record Stone(int Price, int RemovalPrice, ItemBonus? Weapon, ItemBonus? Armor);

public sealed record Remains(int Template, int Count, int Price, TimeSpan Duration);

/// <summary>How to make an item.</summary>
/// <param name="Results">Only one of them comes out.</param>
/// <param name="FailureChance">From 0 to 1. The materials are lost.</param>
/// <param name="Skill">0 when it does not need any.</param>
public sealed record Recipe(int Id, IReadOnlyList<Drop> Results, int Count, IReadOnlyList<Material> Materials, int Price, TimeSpan Duration,
    float FailureChance, int Skill, int SkillLevel, int Experience, int Spirit)
{
    /// <param name="random">From 0 to 1.</param>
    /// <returns>The item to make.</returns>
    public int Choose(double random)
    {
        foreach (Drop result in Results)
        {
            random -= result.Chance;
            if (random < 0)
                return result.Template;
        }
        return Results[0].Template;
    }
}

public readonly record struct Material(int Template, int Count);

/// <summary>What an NPC offers.</summary>
/// <param name="Shop">The items by their position in the shop. The empty positions are left out.</param>
/// <param name="Destinations">By their position in the list.</param>
/// <param name="Skills">The ones that it teaches.</param>
public sealed record NpcServices(
    IReadOnlyDictionary<int, int> Shop, IReadOnlyList<Destination> Destinations, IReadOnlySet<int> Skills, bool Heals)
{
    public bool Repairs { get; init; }

    /// <summary>What the players can make there.</summary>
    public IReadOnlySet<int> Recipes { get; init; } = new HashSet<int>();

    /// <summary>What a character needs for taking items apart there, 0 for nothing, or null when the NPC does not do it.</summary>
    public int? DecomposingSkill { get; init; }

    public bool PlacesStones { get; init; }
    public bool RemovesStones { get; init; }

    /// <summary>Keeps items and money.</summary>
    public bool HasStorage { get; init; }

    /// <summary>Creates factions.</summary>
    public bool HasFactions { get; init; }

    public bool HasMailbox { get; init; }

    public IReadOnlySet<int> QuestsGiven { get; init; } = new HashSet<int>();

    /// <summary>The ones that are handed in to it, and also the parts of quests.</summary>
    public IReadOnlySet<int> QuestsTaken { get; init; } = new HashSet<int>();

    /// <summary>For an NPC that offers a few quests to each character, instead of the same ones to all.</summary>
    public QuestPool? Pool { get; init; }
}

/// <summary>Quests from which the server draws a few for each character every day.</summary>
/// <param name="Id">From 1 to 32.</param>
/// <param name="Size">How many are offered at a time.</param>
public sealed record QuestPool(int Id, IReadOnlyCollection<int> Quests, int Size)
{
    /// <summary>One of it is used to accept a quest, or 0.</summary>
    public int Item { get; init; }

    /// <summary>One of it is used to draw again, or 0 when that costs <see cref="RedrawPrice"/>.</summary>
    public int RedrawItem { get; init; }
    public int RedrawPrice { get; init; }

    /// <summary>How many times in a day, without counting the first draw, which is free.</summary>
    public int MaxRedraws { get; init; }

    /// <summary>How many can be accepted in a day, or 0 for no limit.</summary>
    public int MaxAccepted { get; init; }
}

/// <summary>The numbers of the game, which come from the client's data.</summary>
/// <param name="towns">Where the characters appear after dying.</param>
/// <param name="skills">Finds a skill by its number.</param>
/// <param name="quests">Finds a quest by its number. Not the parts.</param>
/// <param name="teleportPoints">All the places where the NPCs teleport to.</param>
public sealed class GameCatalog(
    CharacterRules rules,
    IReadOnlyDictionary<int, ItemInfo> items,
    IReadOnlyDictionary<int, MonsterInfo> monsters,
    IReadOnlyDictionary<int, NpcServices> services,
    IReadOnlyList<Position> towns,
    Func<int, SkillInfo?>? skills = null,
    IReadOnlyCollection<int>? teleportPoints = null,
    Func<int, QuestInfo?>? quests = null)
{
    /// <summary>For when the client's data is not available.</summary>
    public static GameCatalog Empty { get; } = Create(CharacterRules.Default);

    public CharacterRules Rules => rules;

    public IReadOnlyDictionary<int, Recipe> Recipes { get; init; } = new Dictionary<int, Recipe>();

    public Recipe? FindRecipe(int id) => Recipes.GetValueOrDefault(id);

    public IReadOnlyDictionary<int, PlantInfo> Plants { get; init; } = new Dictionary<int, PlantInfo>();

    public PlantInfo? FindPlant(int template) => Plants.GetValueOrDefault(template);

    /// <summary>In the order of the client.</summary>
    public IReadOnlyList<CashShopOffer> CashShop { get; init; } = [];

    /// <summary>The page of the events of the cash shop, also in the order of the client.</summary>
    public IReadOnlyList<CashShopOffer> EventShop { get; init; } = [];

    public VipRules Vip { get; init; } = new();

    /// <summary>Null when it is not known.</summary>
    public ITerrain? Terrain { get; init; }

    public IReadOnlyList<SafeZone> SafeZones { get; init; } = [];

    public bool IsSafe(Position position) => SafeZones.Any(z => z.Contains(position));

    /// <summary>Null when it is not known.</summary>
    public MapFilesData? MapFiles { get; init; }

    public IReadOnlyCollection<int> TeleportPoints => teleportPoints ?? [];

    /// <summary>Several NPCs may have the same one.</summary>
    public IReadOnlyList<QuestPool> QuestPools { get; } = [.. services.Values.Select(s => s.Pool).OfType<QuestPool>().DistinctBy(p => p.Id)];

    public static GameCatalog Create(CharacterRules rules)
    {
        return new GameCatalog(rules, new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), []);
    }

    public ItemInfo? FindItem(int template) => items.GetValueOrDefault(template);

    public MonsterInfo? FindMonster(int template) => monsters.GetValueOrDefault(template);

    /// <summary>For the monsters that are not in the world from the start. It is slow. Null when it is not possible.</summary>
    public Func<int, MonsterInfo?>? FindOtherMonster { get; init; }

    public NpcServices? FindServices(int template) => services.GetValueOrDefault(template);

    public SkillInfo? FindSkill(int id) => skills?.Invoke(id);

    public QuestInfo? FindQuest(int id) => quests?.Invoke(id);

    /// <returns>Null when no town is known.</returns>
    public Position? FindTown(Position from) => towns.Count == 0 ? null : towns.MinBy(from.DistanceTo);
}
