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
namespace AngelEmu.Protocol;

/// <summary>
/// A place in a map. The coordinates that the client shows to the player are
/// 400 + X / 10, 550 + Z / 10 and Height / 10.
/// </summary>
public readonly record struct Position(float X, float Height, float Z)
{
    /// <summary>Without the height.</summary>
    public float DistanceTo(Position other) => MathF.Sqrt((X - other.X) * (X - other.X) + (Z - other.Z) * (Z - other.Z));

    public float DistanceInSpaceTo(Position other)
    {
        return new System.Numerics.Vector3(X - other.X, Height - other.Height, Z - other.Z).Length();
    }

    public bool IsFinite => float.IsFinite(X) && float.IsFinite(Height) && float.IsFinite(Z);
}
