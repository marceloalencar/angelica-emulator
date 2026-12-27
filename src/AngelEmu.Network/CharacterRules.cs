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
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <param name="HealthPerLevel">For each level after the first, like the mana and the damage.</param>
/// <param name="AttackInterval">In seconds.</param>
public sealed record CharacterClass(
    int HealthRecovery, int ManaRecovery,
    float WalkSpeed, float RunSpeed, float SwimSpeed, float FlySpeed,
    int HealthPerVitality, int ManaPerMagic, int AccuracyPerDexterity, int EvasionPerDexterity,
    int HealthPerLevel, int ManaPerLevel, float DamagePerLevel,
    float AttackInterval, float AttackRange);

/// <summary>How the characters grow.</summary>
/// <param name="classes">By the number that the client uses.</param>
/// <param name="experience">What each level needs to reach the next one, from the first level.</param>
public sealed class CharacterRules(IReadOnlyDictionary<byte, CharacterClass> classes, IReadOnlyList<int> experience)
{
    private const int MaxLevel = 105;
    private const int StartAttribute = 5;
    private const int PointsPerLevel = 5;

    // TODO: the bare hands should do 1, but new characters have no weapon yet. A weapon never does less.
    private const int StartDamage = 10;

    private static readonly CharacterClass Unknown = new(1, 1, 2, 5, 3, 5, 20, 20, 1, 1, 0, 0, 0, 0.8f, 2.5f);

    /// <summary>For when the client's data is not available. Every class is the same and nobody levels up.</summary>
    public static CharacterRules Default { get; } = new(new Dictionary<byte, CharacterClass>(), []);

    // Two-handed bows and guns, whose damage depends on the dexterity.
    private static readonly int[] RangedWeapons = [13, 59831];

    /// <param name="equipment">What the character wears.</param>
    public CharacterStats GetStats(Character character, IEnumerable<ItemInfo>? equipment = null)
    {
        ItemInfo[] items = [.. equipment ?? []];
        ItemInfo? weapon = Array.Find(items, i => i.Kind == ItemKind.Weapon);
        CharacterClass type = classes.GetValueOrDefault(new CharacterInfo(character.Info).Class, Unknown);
        int levels = character.Level - 1;
        int vitality = StartAttribute + character.AddedVitality;
        int magic = StartAttribute + character.AddedMagic;
        int dexterity = StartAttribute + character.AddedDexterity;
        int strength = StartAttribute + character.AddedStrength;

        // TODO: find the exact formula. This is an approximation of older versions.
        float bonus = 1 + (weapon != null && RangedWeapons.Contains(weapon.WeaponType) ? dexterity : strength) / 150f;
        float magicBonus = 1 + magic / 150f;
        int damage = (int)(levels * type.DamagePerLevel);
        return new CharacterStats(
            vitality, magic, strength, dexterity, GetFreePoints(character),
            vitality * type.HealthPerVitality + levels * type.HealthPerLevel + items.Sum(i => i.Health),
            magic * type.ManaPerMagic + levels * type.ManaPerLevel + items.Sum(i => i.Mana),
            type.HealthRecovery, type.ManaRecovery,
            type.WalkSpeed, type.RunSpeed, type.SwimSpeed, type.FlySpeed + items.Sum(i => i.FlySpeed),
            dexterity * type.AccuracyPerDexterity, dexterity * type.EvasionPerDexterity + items.Sum(i => i.Evasion),
            damage + Math.Max(StartDamage, (int)(items.Sum(i => i.Damage) * bonus)),
            (byte)Math.Clamp(MathF.Round((weapon?.AttackInterval ?? type.AttackInterval) * 20), 1, byte.MaxValue), weapon?.AttackRange ?? type.AttackRange)
        {
            MaxDamage = damage + Math.Max(StartDamage, (int)(items.Sum(i => i.MaxDamage) * bonus)),
            MagicDamage = 1 + (int)(items.Sum(i => i.MagicDamage) * magicBonus),
            MaxMagicDamage = 1 + (int)(items.Sum(i => i.MaxMagicDamage) * magicBonus),
            Defense = 1 + items.Sum(i => i.Defense),
            MagicDefense = items.Sum(i => i.MagicDefense),
            EquipmentDamage = items.Sum(i => i.Damage),
            MaxEquipmentDamage = items.Sum(i => i.MaxDamage),
            EquipmentMagicDamage = items.Sum(i => i.MagicDamage),
            MaxEquipmentMagicDamage = items.Sum(i => i.MaxMagicDamage)
        };
    }

    /// <returns>How many levels it went up.</returns>
    public int AddExperience(Character character, int amount)
    {
        int before = character.Level;
        long total = (long)character.Experience + amount;
        while (character.Level < MaxLevel && character.Level <= experience.Count && total >= experience[character.Level - 1])
        {
            total -= experience[character.Level - 1];
            character.Level++;
        }
        character.Experience = (int)Math.Min(total, int.MaxValue);
        return character.Level - before;
    }

    /// <returns>What a character needs to leave this level, or null when it is the last one.</returns>
    public int? GetExperience(int level) => level is >= 1 and < MaxLevel && level <= experience.Count ? experience[level - 1] : null;

    /// <returns>False when it does not have that many points.</returns>
    public static bool TryAddAttributes(Character character, AddAttributesRequest request)
    {
        if (request is not { Vitality: >= 0, Magic: >= 0, Strength: >= 0, Dexterity: >= 0 }
            || (long)request.Vitality + request.Magic + request.Strength + request.Dexterity > GetFreePoints(character))
            return false;
        character.AddedVitality += request.Vitality;
        character.AddedMagic += request.Magic;
        character.AddedStrength += request.Strength;
        character.AddedDexterity += request.Dexterity;
        return true;
    }

    private static int GetFreePoints(Character character)
    {
        return (character.Level - 1) * PointsPerLevel
            - character.AddedVitality - character.AddedMagic - character.AddedStrength - character.AddedDexterity;
    }
}
