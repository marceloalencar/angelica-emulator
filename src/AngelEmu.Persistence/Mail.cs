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

/// <summary>A letter that a character received, maybe with an item and money.</summary>
public sealed class Mail
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int To { get; set; }

    /// <summary>In the mailbox. The client only has a byte for it.</summary>
    public byte Number { get; set; }

    public int From { get; set; }

    [NotNull]
    public string FromName { get; set; } = "";

    [NotNull]
    public string Title { get; set; } = "";

    [NotNull]
    public string Text { get; set; } = "";

    public DateTime SentAt { get => DateTime.SpecifyKind(field, DateTimeKind.Utc); set; }
    public bool IsRead { get; set; }

    /// <summary>The player asked not to lose it.</summary>
    public bool IsKept { get; set; }

    /// <summary>0 for none.</summary>
    public int ItemTemplate { get; set; }
    public int ItemCount { get; set; }
    public byte[]? ItemData { get; set; }

    /// <summary>When the item disappears, in seconds since 1970, or 0 for never.</summary>
    public int ItemExpires { get; set; }
    public int Money { get; set; }
}
