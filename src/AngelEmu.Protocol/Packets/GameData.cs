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
namespace AngelEmu.Protocol.Packets;

/// <summary>
/// Something that happened in the world. These have their own ids, and unlike
/// the other packets their numbers are little endian. The client ignores, without
/// disconnecting, the ones whose size is not exactly what it expects.
/// </summary>
public abstract record GameData(ushort Id)
{
    internal void WriteTo(PacketWriter writer)
    {
        PacketWriter data = new();
        data.WriteUInt16LittleEndian(Id);
        WriteBody(data);

        PacketWriter content = new();
        content.WriteOctets(data.Written);
        writer.WriteByte(0x22);
        writer.WriteOctets(content.Written);
    }

    protected abstract void WriteBody(PacketWriter writer);
}

/// <summary>Carries one or more <see cref="GameData"/>.</summary>
public sealed record GameDataPacket(params GameData[] Items) : ServerPacket(PacketId.GameData)
{
    protected override void WriteBody(PacketWriter writer)
    {
        foreach (GameData item in Items)
            item.WriteTo(writer);
    }
}

/// <summary>
/// The player's own character and where it is. The client waits for it for 30
/// seconds after asking to enter the world. The state flags announce optional
/// fields at the end, so other values change the size.
/// </summary>
public sealed record OwnCharacterData(int CharacterId, Position Position, byte Direction = 0) : GameData(0x08)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);       // Experience
        writer.WriteInt32LittleEndian(0);       // Spirit
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WritePosition(Position);
        writer.WriteUInt16LittleEndian(0);      // Checksum of the equipment
        writer.WriteUInt16LittleEndian(0);      // Checksum of the appearance
        writer.WriteByte(Direction);
        writer.WriteByte(0);                    // Second level
        writer.WriteInt32LittleEndian(0);       // State flags: none
        writer.WriteInt32LittleEndian(0);       // More state flags, not present in older versions
        writer.WriteInt32LittleEndian(0);       // Zero in a recorded packet, meaning unknown
    }
}

/// <summary>
/// Level, health and mana of the player's own character, as recorded from a 1.8.7
/// server. Health has 8 bytes there, instead of the 4 of older versions.
/// </summary>
public sealed record OwnStatusData(ushort Level, long Health, int Mana) : GameData(0x26)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Level);
        writer.WriteUInt16LittleEndian(0);      // Second level
        writer.WriteInt64LittleEndian(Health);
        writer.WriteInt64LittleEndian(Health);  // Maximum
        writer.WriteInt32LittleEndian(Mana);
        writer.WriteInt32LittleEndian(Mana);    // Maximum
        writer.WriteInt32LittleEndian(0);       // Experience
        writer.WriteInt32LittleEndian(0);       // Spirit
        writer.WriteInt32LittleEndian(0);       // Chi
        writer.WriteInt32LittleEndian(0);       // Maximum chi
    }
}

/// <summary>
/// Attributes, speeds and combat values of the player's own character. The layout
/// comes from recorded packets, where many of the fields are still unknown.
/// </summary>
public sealed record OwnPropertiesData(long Health, int Mana) : GameData(0x32)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[48]);        // Free points, criticals and others
        WriteProperties(writer);                // With equipment and effects
        WriteProperties(writer);                // Without them
        writer.WriteBytes(new byte[40]);        // Unknown
        writer.WriteInt64LittleEndian(Health);  // Current. It replaces the one in OwnStatusData
        writer.WriteInt64LittleEndian(Health);  // Maximum
        writer.WriteInt32LittleEndian(Mana);    // Maximum
        writer.WriteBytes(new byte[40]);        // Unknown
    }

    // TODO: these depend on the class and the level.
    private void WriteProperties(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(5);       // Vitality
        writer.WriteInt32LittleEndian(5);       // Magic
        writer.WriteInt32LittleEndian(5);       // Strength
        writer.WriteInt32LittleEndian(5);       // Dexterity
        writer.WriteInt64LittleEndian(Health);
        writer.WriteInt32LittleEndian(Mana);
        writer.WriteInt32LittleEndian(1);       // Health recovery
        writer.WriteInt32LittleEndian(1);       // Mana recovery
        writer.WriteSingleLittleEndian(2);      // Walking speed
        writer.WriteSingleLittleEndian(5);      // Running
        writer.WriteSingleLittleEndian(3);      // Swimming
        writer.WriteSingleLittleEndian(5);      // Flying
        writer.WriteInt32LittleEndian(1);       // Accuracy
        writer.WriteInt32LittleEndian(1);       // Minimum damage
        writer.WriteInt32LittleEndian(1);       // Maximum damage
        writer.WriteInt32LittleEndian(16);      // Attack interval, in 1/20 s
        writer.WriteSingleLittleEndian(2.5f);   // Attack range
        writer.WriteBytes(new byte[84]);        // Magic damage, defenses and others
    }
}

/// <summary>A bag with nothing inside.</summary>
public sealed record EmptyBagData(Bag Bag, byte Slots) : GameData(0x2B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slots);
        writer.WriteInt32LittleEndian(4);       // Size of the rest
        writer.WriteInt32LittleEndian(0);       // Number of items
    }
}

public enum Bag : byte
{
    Inventory = 0,
    Equipment = 1,
    Quest = 2
}

public sealed record MoneyData(int Amount) : GameData(0x52)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt32LittleEndian(1_000_000_000); // Limit?
        writer.WriteInt64LittleEndian(0);       // Unknown
    }
}

/// <summary>The skills the character learned: none.</summary>
public sealed record NoSkillsData() : GameData(0x5A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);       // Number of skills
        writer.WriteInt64LittleEndian(0);       // Unknown
    }
}

/// <summary>The quests of the character: none. The client fills empty lists with zeros.</summary>
public sealed record NoQuestsData() : GameData(0x69)
{
    protected override void WriteBody(PacketWriter writer)
    {
        // Sizes of the active, finished and three other lists.
        for (int i = 0; i < 5; i++)
            writer.WriteInt32LittleEndian(0);
    }
}

/// <summary>Puts the player's own character somewhere, loading the map if needed.</summary>
public sealed record OwnPlaceData(Position Position) : GameData(0x0E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WritePosition(Position);
        writer.WriteInt32LittleEndian(1);       // Map
        writer.WriteInt32LittleEndian(0);       // Copy of the map
    }
}

public sealed record ServerTimeData(DateTimeOffset Time) : GameData(0x72)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Time.ToUnixTimeSeconds());
        writer.WriteInt32LittleEndian(-(int)Time.Offset.TotalMinutes);
        writer.WriteInt32LittleEndian(0);       // Unknown
    }
}

/// <summary>Answers <see cref="GameDataRequest.Ping"/>.</summary>
public sealed record PingData(byte[] Stamp) : GameData(0x123)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes(Stamp);
}

/// <summary>A character left the world. Its own player also receives it.</summary>
public sealed record CharacterLeftData(int CharacterId) : GameData(0xA5)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>Ends the reply to <see cref="GameDataRequest.AllData"/>.</summary>
public sealed record AllDataSent() : GameData(0x115)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>
/// Answers <see cref="GameDataRequest.AllDataReceived"/>. The client only considers
/// itself in the world, and starts to send its position, after this.
/// </summary>
public sealed record AllDataConfirmed() : GameData(0x282)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}
