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

// The table and column names are those of the databases created before 2026.
[Table(TableName)]
public sealed class Account
{
    internal const string TableName = "User";

    [Column("ID"), PrimaryKey, AutoIncrement, NotNull]
    public uint Id { get; set; }

    [Column("name"), MaxLength(32), Unique, NotNull]
    public string Name { get; set; } = "";

    /// <summary>SHA-256 of the password, in hex.</summary>
    [Column("passwd"), NotNull]
    public string PasswordHash { get; set; } = "";

    /// <summary>The client shows more commands to them. It only changes by hand.</summary>
    public bool IsGameMaster { get; set; }

    /// <summary>For the cash shop, in hundredths. It only changes here, or by hand.</summary>
    public int Cash { get; set; }

    /// <summary>The same for the page of the events, where the cash is not accepted.</summary>
    public int EventCash { get; set; }

    /// <summary>They give the VIP level. Also added by hand, and some are lost each day.</summary>
    public int VipPoints { get; set; }

    /// <summary>Until when the points of each day were already lost.</summary>
    public DateTime? VipCheckedOn { get; set; }

    public DateTime? LastLoginAt { get => field is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null; set; }
}
