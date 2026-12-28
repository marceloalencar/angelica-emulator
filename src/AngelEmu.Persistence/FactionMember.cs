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

/// <summary>
/// The place of a character in a faction. It is not with the character itself,
/// since other players change it.
/// </summary>
public sealed class FactionMember
{
    /// <summary>The numbers of the client.</summary>
    public const byte Master = 2, ViceMaster = 3, Member = 6;

    [PrimaryKey]
    public int CharacterId { get; set; }

    /// <summary>0 for one that already left.</summary>
    [Indexed]
    public int FactionId { get; set; }

    /// <summary>From <see cref="Master"/> to <see cref="Member"/>.</summary>
    public byte Role { get; set; }

    /// <summary>Given by the others.</summary>
    [NotNull]
    public string Title { get; set; } = "";

    /// <summary>Null when it never left one.</summary>
    public DateTime? LeftAt { get => field is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null; set; }
}
