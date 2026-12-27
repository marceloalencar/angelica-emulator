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

/// <summary>An NPC or monster and the place where it stands.</summary>
/// <param name="Template">Number of the NPC in the client's data.</param>
/// <param name="Direction">Where it looks at. 256 is a full turn.</param>
/// <param name="Health">0 or null when it can't be attacked.</param>
/// <param name="Experience">For who kills it, like the spirit.</param>
/// <param name="IdleAnimation">What it does from time to time, by its name in the client, or null.</param>
public sealed record NpcSpawn(
    int Template, float X, float Height, float Z, byte Direction = 0,
    long? Health = null, int? Experience = null, int? Spirit = null, int RespawnSeconds = 60,
    string? IdleAnimation = null)
{
    internal Position Position => new(X, Height, Z);
}
