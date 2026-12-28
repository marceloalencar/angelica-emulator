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

/// <summary>The ground of the map, with the floors of the buildings.</summary>
public interface ITerrain
{
    /// <param name="highest">The floors above this don't count, such as a bridge over who passes under it.</param>
    /// <returns>Null outside of the map, or when it can't be read.</returns>
    float? FindHeight(float x, float z, float highest);

    /// <summary>
    /// Whether nothing blocks the square of 1 m that starts there, such as a wall or water. It is also
    /// false in some places where the characters can go, such as the floors of some buildings.
    /// </summary>
    bool IsFree(int x, int z);
}
