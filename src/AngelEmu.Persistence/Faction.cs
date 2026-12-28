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

/// <summary>A group of players with a name. The client calls it guild or clan, depending on the language.</summary>
public sealed class Faction
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, Unique, Collation("NOCASE")]
    public string Name { get; set; } = "";

    /// <summary>From 0 to 2.</summary>
    public byte Level { get; set; }

    /// <summary>What its members read in its window.</summary>
    [NotNull]
    public string Notice { get; set; } = "";

    public DateTime CreatedAt { get => DateTime.SpecifyKind(field, DateTimeKind.Utc); set; }
}
