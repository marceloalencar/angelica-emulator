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
using System.Text;

namespace AngelEmu.Protocol.Packets;

/// <summary>Tells those who see a character if it is in a team.</summary>
/// <param name="State">Only <see cref="Member"/> was recorded. The others come from the older versions.</param>
public sealed record TeamStateData(int CharacterId, byte State = TeamStateData.Member) : GameData(0x93)
{
    public const byte None = 0;
    public const byte Leader = 1;
    public const byte Member = 2;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(State);
    }
}

/// <summary>Answers <see cref="GameDataRequest.StallNames"/>, once for each character that sells from its own stall.</summary>
/// <param name="Checksum">Changes with the name. It is also in the state of the character.</param>
public sealed record StallNameData(int CharacterId, byte Checksum, string Name) : GameData(0xAB)
{
    protected override void WriteBody(PacketWriter writer)
    {
        byte[] name = Encoding.Unicode.GetBytes(Name);
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(Checksum);
        writer.WriteByte((byte)name.Length);
        writer.WriteBytes(name);
    }
}

/// <summary>The factions that are friends or enemies of the character's. Only recorded without any.</summary>
public sealed record FactionRelationsData() : BlankData(0x12C, 8);

/// <summary>When the character left its last faction, since it must wait before the next one.</summary>
public sealed record FactionLeftData(DateTimeOffset Time) : NumbersData(0x1DC, (int)Time.ToUnixTimeSeconds());

/// <summary>The country of the character in the war between countries, or 0.</summary>
public sealed record CountryData(int Country = 0) : NumbersData(0x14D, Country);

/// <summary>If the character is a king. Only recorded with zeros.</summary>
public sealed record KingData() : BlankData(0x163, 5);

/// <summary>The masters and disciples of the character. Only recorded without any.</summary>
public sealed record MastersData() : BlankData(0x1F4, 6);

/// <summary>What the character has with one of the forces, which are the ones that give their own quests.</summary>
public readonly record struct ForceStanding(int Force, int Reputation, int Contribution);

/// <param name="Current">The force that the character belongs to, or 0.</param>
public sealed record ForcesData(int Current, params ForceStanding[] Forces) : GameData(0x141)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Current);
        writer.WriteInt32LittleEndian(Forces.Length);
        foreach (ForceStanding force in Forces)
        {
            writer.WriteInt32LittleEndian(force.Force);
            writer.WriteInt32LittleEndian(force.Reputation);
            writer.WriteInt32LittleEndian(force.Contribution);
        }
    }
}

/// <summary>The character can now attack other players and be attacked by them.</summary>
public sealed record PvpEnabledData(int CharacterId) : GameData(0xB7)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(1);        // The same in the recorded ones. Unknown
    }
}

/// <summary>Undoes <see cref="PvpEnabledData"/>.</summary>
public sealed record PvpDisabledData(int CharacterId) : GameData(0xB8)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(1);        // The same in the recorded ones. Unknown
    }
}

/// <summary>How long until the player can leave the fights between players again.</summary>
/// <param name="Total">10 hours in the official server.</param>
public sealed record PvpCooldownData(TimeSpan Left, TimeSpan Total) : NumbersData(0xB9, (int)Left.TotalSeconds, (int)Total.TotalSeconds);

/// <summary>If this is a PvP server. In the others, the client lets each player choose to fight, from level 30.</summary>
public sealed record PvpModeData(bool IsPvP) : GameData(0x100)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(IsPvP ? (byte)1 : (byte)0);
}

/// <summary>The titles of a character. Answers <see cref="GameDataRequest.Titles"/>.</summary>
/// <param name="Expiring">The ones that end some day are not in <paramref name="Titles"/>.</param>
public sealed record TitlesData(int CharacterId, IReadOnlyCollection<ushort> Titles, IReadOnlyCollection<(int Title, DateTimeOffset End)>? Expiring = null)
    : GameData(0x16B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(Titles.Count);
        writer.WriteInt32LittleEndian(Expiring?.Count ?? 0);
        foreach (ushort title in Titles)
            writer.WriteUInt16LittleEndian(title);
        // Not recorded. This is how the older versions had it.
        foreach ((int title, DateTimeOffset end) in Expiring ?? [])
        {
            writer.WriteInt32LittleEndian(title);
            writer.WriteInt32LittleEndian((int)end.ToUnixTimeSeconds());
        }
    }
}
