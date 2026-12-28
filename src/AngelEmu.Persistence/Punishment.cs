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
using SQLite;

namespace AngelEmu.Persistence;

/// <summary>What game masters decided about a character or an account.</summary>
internal sealed class Punishment
{
    [PrimaryKey]
    public string Id { get; set; } = "";

    public DateTime BannedUntil { get; set; }
    public DateTime SilencedUntil { get; set; }

    public static string OfCharacter(int id) => $"character {id}";
    public static string OfAccount(uint id) => $"account {id}";
}
