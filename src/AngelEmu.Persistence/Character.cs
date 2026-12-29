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

public sealed class Character
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public uint AccountId { get; set; }

    [Unique, NotNull, Collation("NOCASE")]
    public string Name { get; set; } = "";

    public DateTime CreatedAt { get => DateTime.SpecifyKind(field, DateTimeKind.Utc); set; } // The database does not keep the kind

    /// <summary>The character as sent by the client, see CharacterInfo in the protocol.</summary>
    [NotNull]
    public byte[] Info { get; set; } = [];

    // The columns below were added later, so they are empty in older databases.

    /// <summary>When the player asked to delete it. They may still change their mind.</summary>
    public DateTime? DeletedAt { get => field is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null; set; }

    /// <summary>Where it left the world, or null when it never entered.</summary>
    public float? X { get; set; }
    public float? Height { get; set; }
    public float? Z { get; set; }
    public byte? Direction { get; set; }

    public int Level { get => Math.Max(field, 1); set; } // 0 in older databases

    /// <summary>Since the current level.</summary>
    public int Experience { get; set; }
    public int Spirit { get; set; }

    /// <summary>The second level, which only quests give. From 20 to 29 it is one path, and from 30 to 39 another.</summary>
    public int Cultivation { get; set; }

    public int Money { get; set; }
    public int Reputation { get; set; }

    /// <summary>Null when complete, as for new characters.</summary>
    public int? Health { get; set; }
    public int? Mana { get; set; }

    /// <summary>The bags and the learned skills, in JSON.</summary>
    public string? Items { get; set; }
    public string? Skills { get; set; }

    /// <summary>Also in JSON. The temporary effects continue when the character comes back.</summary>
    public string? Quests { get; set; }
    public string? Buffs { get; set; }
    public string? Pets { get; set; }

    /// <summary>With the NPCs that keep it.</summary>
    public int StoredMoney { get; set; }

    /// <summary>Shows the fashion clothes instead of the armor.</summary>
    public bool WearsFashion { get; set; }

    /// <summary>The friends and their groups, in JSON.</summary>
    public string? Friends { get; set; }

    /// <summary>Those of the list of enemies, in JSON.</summary>
    public string? Enemies { get; set; }

    /// <summary>The places that it saved, in JSON, and how many times it may go to one.</summary>
    public string? Portals { get; set; }
    public int SkyPoints { get; set; }

    /// <summary>When it last left the world.</summary>
    public DateTime? LastSeenAt { get => field is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null; set; }

    /// <summary>How many players who had done nothing it killed, and until when that counts.</summary>
    public int Murders { get; set; }
    public DateTime? MurdererUntil { get => field is DateTime time ? DateTime.SpecifyKind(time, DateTimeKind.Utc) : null; set; }

    // Points that the player added to the attributes.
    public int AddedVitality { get; set; }
    public int AddedMagic { get; set; }
    public int AddedStrength { get; set; }
    public int AddedDexterity { get; set; }

    // Kept for the client, which is the one that understands them.
    public byte[]? UIConfig { get; set; }
    public byte[]? HelpStates { get; set; }
    public byte[]? CustomData { get; set; }
}
