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
using AngelEmu.Protocol;

namespace AngelEmu.Network;

/// <summary>What the client's data says about a monster.</summary>
/// <param name="Experience">Before any bonus, like the spirit.</param>
/// <param name="AttackInterval">In seconds.</param>
public sealed record MonsterInfo(int Level, int Health, int Experience, int Spirit)
{
    public int Defense { get; init; }
    public int Damage { get; init; }
    public int MaxDamage { get; init; }
    public float AttackRange { get; init; }
    public float AttackInterval { get; init; }
    public float RunSpeed { get; init; }
    public float SightRange { get; init; }

    /// <summary>Attacks the players without being attacked first.</summary>
    public bool IsAggressive { get; init; }
}

/// <summary>The numbers of the game, which come from the client's data.</summary>
/// <param name="towns">Where the characters appear after dying.</param>
public sealed class GameCatalog(
    CharacterRules rules,
    IReadOnlyDictionary<int, MonsterInfo> monsters,
    IReadOnlyList<Position> towns)
{
    /// <summary>For when the client's data is not available.</summary>
    public static GameCatalog Empty { get; } = Create(CharacterRules.Default);

    public CharacterRules Rules => rules;

    public static GameCatalog Create(CharacterRules rules)
    {
        return new GameCatalog(rules, new Dictionary<int, MonsterInfo>(), []);
    }

    public MonsterInfo? FindMonster(int template) => monsters.GetValueOrDefault(template);

    /// <returns>Null when no town is known.</returns>
    public Position? FindTown(Position from) => towns.Count == 0 ? null : towns.MinBy(from.DistanceTo);
}
