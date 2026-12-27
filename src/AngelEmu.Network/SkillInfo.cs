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

public enum SkillType
{
    Attack = 1,
    Blessing = 2,
    Curse = 3,
    Passive = 5
}

/// <param name="RequiredLevel">Of the character, to learn it.</param>
/// <param name="Spirit">What it costs to learn, like the money.</param>
public sealed record SkillLevel(int RequiredLevel, int Spirit, int Money, int Mana, TimeSpan Cooldown, TimeSpan CastTime)
{
    /// <summary>Null when it does not help anyone, or when what it does is not supported yet.</summary>
    public SupportEffect? Support { get; init; }
}

/// <summary>What the client says about a skill.</summary>
/// <param name="Class">The one that can learn it, or <see cref="AnyClass"/>.</param>
/// <param name="Levels">From the first one.</param>
public sealed record SkillInfo(int Id, int Class, SkillType Type, IReadOnlyList<SkillLevel> Levels)
{
    public const int AnyClass = 255;
}
