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
namespace AngelEmu.Network;

/// <summary>Who a skill can help.</summary>
public enum SupportScope
{
    Self,
    /// <summary>The selected character, or its own.</summary>
    Target,
    Group
}

/// <summary>What a temporary effect changes.</summary>
public enum BuffStat
{
    Health,
    Mana,
    Damage,
    MagicDamage,
    Defense,
    MagicDefense,
    Accuracy,
    Evasion,
    Speed
}

/// <param name="MagicPercent">Also restores this part of the magic damage of who heals.</param>
/// <param name="HealthPercent">Also restores this part of the maximum health of who receives it.</param>
public readonly record struct Healing(int Health, int MagicPercent = 0, int HealthPercent = 0);

/// <summary>An effect that lasts for some time.</summary>
/// <param name="Icon">Number of the effect in the client's buff_str.txt. Each character has only one of each.</param>
public sealed record BuffInfo(int Icon, TimeSpan Duration)
{
    /// <summary>Number of what is seen around the character, or 0 for nothing.</summary>
    public int VisibleEffect { get; init; }

    /// <summary>In percent. Negative numbers take away.</summary>
    public IReadOnlyDictionary<BuffStat, int> Changes { get; init; } = new Dictionary<BuffStat, int>();

    /// <summary>Restored little by little until the end.</summary>
    public Healing Healing { get; init; }
    public int HealthPerSecond { get; init; }
    public int ManaPerSecond { get; init; }

    /// <summary>In percent of the damage of who used the skill. The normal attacks do that much more.</summary>
    public int ExtraDamage { get; init; }
    public int ExtraMagicDamage { get; init; }

    /// <summary>A character has only one effect with the same text here, or null for no limit.</summary>
    public string? Exclusive { get; init; }
}

/// <summary>What a skill does to help.</summary>
public sealed record SupportEffect(SupportScope Scope, params IReadOnlyList<BuffInfo> Buffs)
{
    public Healing Healing { get; init; }

    /// <summary>Restores this part of the maximum mana.</summary>
    public int ManaPercent { get; init; }

    /// <summary>Only for someone dead, who may come back with this part of the health. Zero for the other skills.</summary>
    public int RevivalPercent { get; init; }
}
