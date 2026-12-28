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

/// <summary>What a friend wrote to a character that was not in the world.</summary>
public sealed class SavedMessage
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int To { get; set; }

    public int From { get; set; }

    [NotNull]
    public string FromName { get; set; } = "";

    /// <summary>As the client sent it.</summary>
    [NotNull]
    public byte[] Text { get; set; } = [];

    public DateTime SentAt { get => DateTime.SpecifyKind(field, DateTimeKind.Utc); set; }
}
