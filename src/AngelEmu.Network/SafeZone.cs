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

/// <summary>Where the players can't attack each other, such as a city.</summary>
/// <param name="Corners">In order. Their height does not count.</param>
public sealed record SafeZone(IReadOnlyList<Position> Corners)
{
    public bool Contains(Position position)
    {
        // Counts the sides that a line from there to the right crosses.
        bool isInside = false;
        for (int i = 0; i < Corners.Count; i++)
        {
            Position a = Corners[i], b = Corners[(i + 1) % Corners.Count];
            if (a.Z > position.Z != b.Z > position.Z && position.X < (b.X - a.X) * (position.Z - a.Z) / (b.Z - a.Z) + a.X)
                isInside = !isInside;
        }
        return isInside;
    }
}
