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

namespace AngelEmu.Server;

/// <summary>
/// The numbers in the description of a skill, in the order that the client's library gives them.
/// The first one is the level, except in the few descriptions that don't show it.
/// </summary>
public readonly struct SkillNumbers(long[] values)
{
    /// <summary>For the ones that are floating-point numbers. The others can't be read like this.</summary>
    public double Fraction(int place)
    {
        double value = BitConverter.Int64BitsToDouble(values[place]);
        return double.IsFinite(value) ? Math.Max(0, value) : 0;
    }

    // The upper half may have anything.
    public int this[int place] => (int)values[place];

    public TimeSpan Seconds(int place) => TimeSpan.FromSeconds(Math.Max(0, this[place]));

    /// <summary>For the skills that have it as a floating-point number.</summary>
    public TimeSpan FractionalSeconds(int place) => TimeSpan.FromSeconds(Math.Clamp(BitConverter.Int64BitsToDouble(values[place]), 0, 3600));
}

/// <summary>
/// What the skills that heal or strengthen do. The client only says it in the descriptions, so the meaning of
/// each number comes from reading them. The fixed numbers are also written there.
/// </summary>
internal static class SupportSkills
{
    private static readonly TimeSpan Short = TimeSpan.FromSeconds(15), HalfMinute = TimeSpan.FromSeconds(30),
        TenMinutes = TimeSpan.FromMinutes(10), QuarterHour = TimeSpan.FromMinutes(15), HalfHour = TimeSpan.FromMinutes(30), Hour = TimeSpan.FromHours(1);

    // TODO: the ones that absorb or return damage, need chi or change the form of the character,
    // and the improved versions from level 89 on.
    private static readonly Dictionary<int, Func<SkillNumbers, SupportEffect>> Effects = new()
    {
        // Warrior
        [76] = n => new(SupportScope.Self, Speed(n[2], Short)),
        [77] = n => new(SupportScope.Group, Change(65, HalfHour, (BuffStat.Defense, n[2]))),
        [176] = _ => new(SupportScope.Self, Speed(100, Short), Change(34, Short, (BuffStat.Evasion, 100))),
        [177] = n => new(SupportScope.Self, Change(62, HalfMinute, (BuffStat.MagicDefense, n[1]), (BuffStat.Defense, -n[2])) with { Exclusive = "sutra" }),
        [178] = n => new(SupportScope.Self, Change(61, HalfMinute, (BuffStat.Defense, n[1]), (BuffStat.MagicDefense, -n[2])) with { Exclusive = "sutra" }),
        [179] = n => new(SupportScope.Self, Heal(new Healing(n[2]), Short)) { Healing = new Healing(0, HealthPercent: 20) },

        // Mage
        [89] = n => new(SupportScope.Self, Change(29, HalfHour, (BuffStat.Mana, n[2]))),
        [90] = n => new(SupportScope.Target) { Healing = new Healing(n[3], n[4]) },
        [91] = n => new(SupportScope.Target, new BuffInfo(38, QuarterHour) { VisibleEffect = 16, ExtraMagicDamage = n[3] }),
        // TODO: the armors also resist one element, when the elements count.
        [96] = n => new(SupportScope.Self, new BuffInfo(6, QuarterHour) { VisibleEffect = 24, HealthPerSecond = n[3], Exclusive = "armor" }),
        [180] = n => new(SupportScope.Self, new BuffInfo(7, QuarterHour) { VisibleEffect = 25, ManaPerSecond = n[3], Exclusive = "armor" }),
        [181] = n => new(SupportScope.Self, Change(11, QuarterHour, (BuffStat.Defense, n[3])) with { VisibleEffect = 26, Exclusive = "armor" }),

        // Venomancer
        [307] = n => new(SupportScope.Self) { Healing = new Healing(0, HealthPercent: n[1]) },
        [308] = n => new(SupportScope.Self) { ManaPercent = n[1] },
        [762] = n => new(SupportScope.Self, Speed(n[2], TimeSpan.FromMinutes(5), 81)),

        // Barbarian
        [82] = n => new(SupportScope.Group, Change(28, HalfHour, (BuffStat.Health, n[2]))),
        [83] = n => new(SupportScope.Group, Change(66, HalfHour, (BuffStat.Damage, n[2]))),
        [111] = n => new(SupportScope.Self, Change(67, TenMinutes, (BuffStat.Health, -n[2]), (BuffStat.Accuracy, n[3]))),
        [155] = n => new(SupportScope.Self, new BuffInfo(40, QuarterHour) { VisibleEffect = 1, ExtraDamage = n[2] }),

        // Assassin and psychic
        [1124] = n => new(SupportScope.Self, Speed(n[2], TimeSpan.FromSeconds(10))),
        [1139] = n => new(SupportScope.Self, Speed(n[2], Short)),

        // Archer
        [244] = n => new(SupportScope.Self, new BuffInfo(70, TenMinutes) { VisibleEffect = 30, ExtraDamage = n[2] }),
        [254] = n => new(SupportScope.Group, Change(34, HalfHour, (BuffStat.Evasion, n[2])), Speed(15, n.Seconds(3))),

        // Priest
        [18] = n => Revival(n[4]),
        // The descriptions of these don't have the level.
        [548] = n => Revival(n[2]) with { ManaPercent = n[2] },
        [549] = n => Revival(n[2]) with { ManaPercent = n[2] },
        [15] = n => new(SupportScope.Group) { Healing = new Healing(n[3], n[4]) },
        [113] = n => new(SupportScope.Target) { Healing = new Healing(n[3], n[4]) },
        [114] = n => new(SupportScope.Target, Heal(new Healing(n[3], n[4]), Short)),
        [115] = n => new(SupportScope.Target) { Healing = new Healing(n[3], n[4]) },
        [116] = n => new(SupportScope.Target, Heal(new Healing(n[5]), Short)) { Healing = new Healing(n[3], n[4]) },
        [120] = n => new(SupportScope.Target, Change(30, HalfHour, (BuffStat.Defense, n[3]))),
        [121] = _ => new(SupportScope.Group, Change(31, Hour, (BuffStat.MagicDefense, 60))),
        [122] = _ => new(SupportScope.Group, Recovery(10, Hour)),
        [124] = _ => new(SupportScope.Group, Change(46, Hour, (BuffStat.MagicDamage, 70))),
        [191] = n => new(SupportScope.Target, Change(31, HalfHour, (BuffStat.MagicDefense, n[3]))),
        [192] = n => new(SupportScope.Target, Recovery(n[3], HalfHour)),
        [193] = n => new(SupportScope.Target, Change(46, HalfHour, (BuffStat.MagicDamage, n[3]))),
        [194] = _ => new(SupportScope.Group, Change(30, Hour, (BuffStat.Defense, 60))),

        // Seeker and mystic
        [1360] = n => new(SupportScope.Self, Speed(n[2], Short)),
        [1379] = n => new(SupportScope.Self, Change(179, HalfHour, (BuffStat.Defense, n[2]))),
        [1381] = n => new(SupportScope.Target) { Healing = new Healing(n[3], n[4]) },
        [1382] = n => new(SupportScope.Group) { Healing = new Healing(n[3], n[4]) },

        // The newer classes
        [2596] = n => new(SupportScope.Self, Speed(50, n.FractionalSeconds(2))),
        [4944] = n => new(SupportScope.Self, Speed(50, n.FractionalSeconds(2)))
    };

    public static bool Contains(int skillId) => Effects.ContainsKey(skillId);

    public static SupportEffect Describe(int skillId, SkillNumbers numbers) => Effects[skillId](numbers);

    private static BuffInfo Change(int icon, TimeSpan duration, params (BuffStat Stat, int Percent)[] changes)
    {
        return new BuffInfo(icon, duration) { VisibleEffect = 1, Changes = changes.ToDictionary(c => c.Stat, c => c.Percent) };
    }

    private static SupportEffect Revival(int percent) => new(SupportScope.Target) { RevivalPercent = percent };

    private static BuffInfo Speed(int percent, TimeSpan duration, int icon = 44) => Change(icon, duration, (BuffStat.Speed, percent));

    private static BuffInfo Heal(Healing healing, TimeSpan duration) => new(41, duration) { VisibleEffect = 1, Healing = healing };

    private static BuffInfo[] Recovery(int perSecond, TimeSpan duration)
    {
        return [new(26, duration) { VisibleEffect = 1, HealthPerSecond = perSecond }, new(27, duration) { ManaPerSecond = perSecond }];
    }
}
