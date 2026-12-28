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

/// <summary>A plant, an ore or a chest, and what it gives to who gathers it.</summary>
/// <param name="Level">The lowest one that the character needs.</param>
/// <param name="Drops">Gives only one of these.</param>
/// <param name="Counts">How many of it, with the chance of each number.</param>
public sealed record PlantInfo(int Level, IReadOnlyList<Drop> Drops, IReadOnlyList<(int Count, float Chance)> Counts)
{
    /// <summary>Template of what the character needs in the bag, or 0.</summary>
    public int Tool { get; init; }

    public bool SpendsTool { get; init; }

    public int MinSeconds { get; init; } = 1;
    public int MaxSeconds { get; init; } = 1;
    public int Experience { get; init; }
    public int Spirit { get; init; }

    /// <summary>The quest that the character must have, or 0.</summary>
    public int Quest { get; init; }

    /// <returns>Null when it gives nothing.</returns>
    public (int Template, int Count)? Roll(Random random)
    {
        int which = Drop.Pick([.. Counts.Select(c => c.Chance)], random), drop = Drop.Pick([.. Drops.Select(d => d.Chance)], random);
        return which >= 0 && drop >= 0 && Counts[which].Count > 0 && Drops[drop].Template > 0 ? (Drops[drop].Template, Counts[which].Count) : null;
    }
}
