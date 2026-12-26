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

/// <summary>
/// The many packets that only have the character they are about: deleting it,
/// or asking for its friends, settings, mail and so on.
/// </summary>
public sealed record CharacterRequest(int CharacterId)
{
    public static CharacterRequest Parse(ReadOnlySpan<byte> body)
    {
        // Most of them have the session id after this.
        return new CharacterRequest(new PacketReader(body).ReadInt32());
    }
}

/// <summary>Stores something of the client's, which the server does not need to understand.</summary>
public sealed record StoreDataRequest(int CharacterId, byte[] Data)
{
    public static StoreDataRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadInt32(); // Session id
        return new StoreDataRequest(characterId, reader.ReadOctets().ToArray());
    }
}

/// <summary>The result of an action on a character, such as deleting it.</summary>
public sealed record CharacterResult(PacketId Id, int Result, int CharacterId) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record SetCustomDataReply(int CharacterId) : ServerPacket(PacketId.SetCustomDataReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);           // Checksum?
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>Gives back what a <see cref="StoreDataRequest"/> stored.</summary>
public sealed record StoredDataReply(PacketId Id, int CharacterId, byte[] Data) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteOctets(Data);
    }
}

/// <summary>Asks for the custom data of some characters. Each one has its own reply.</summary>
public sealed record CustomDataRequest(int CharacterId, int[] Targets)
{
    public static CustomDataRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadInt32(); // Session id
        return new CustomDataRequest(characterId, reader.ReadInt32List());
    }
}

public sealed record CustomDataReply(int CharacterId, int Target, byte[] Data) : ServerPacket(PacketId.GetCustomDataReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(Target);
        writer.WriteOctets(Data);
    }
}

/// <summary>Asks for the name and class of some characters.</summary>
/// <param name="Reason">Returned in the reply, as <paramref name="Extra"/>.</param>
public sealed record BriefInfoRequest(int CharacterId, int[] Targets, byte Reason, int Extra)
{
    public static BriefInfoRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadInt32(); // Session id
        return new BriefInfoRequest(characterId, reader.ReadInt32List(), reader.ReadByte(), reader.ReadInt32());
    }
}

public sealed record BriefInfo(int CharacterId, byte Class, string Name, byte Gender);

public sealed record BriefInfoReply(BriefInfoRequest Request, IReadOnlyList<BriefInfo> Characters)
    : ServerPacket(PacketId.GetPlayerBriefInfoReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(Request.CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteCompactUInt((uint)Characters.Count);
        foreach (BriefInfo character in Characters)
        {
            writer.WriteInt32(character.CharacterId);
            writer.WriteByte(character.Class);
            writer.WriteOctets(Encoding.Unicode.GetBytes(character.Name));
            writer.WriteByte(character.Gender);
        }
        writer.WriteByte(Request.Reason);
        writer.WriteInt32(Request.Extra);
    }
}

public sealed record IdByNameRequest(string Name, byte Reason)
{
    public static IdByNameRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        string name = Encoding.Unicode.GetString(reader.ReadOctets());
        reader.ReadInt32(); // Session id
        return new IdByNameRequest(name, reader.ReadByte());
    }
}

/// <param name="CharacterId">Null when nobody has that name.</param>
public sealed record IdByNameReply(IdByNameRequest Request, int? CharacterId) : ServerPacket(PacketId.GetPlayerIdByNameReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId == null ? -1 : 0);
        writer.WriteUInt32(0);          // Session id
        writer.WriteOctets(Encoding.Unicode.GetBytes(Request.Name));
        writer.WriteInt32(CharacterId ?? 0);
        writer.WriteByte(Request.Reason);
    }
}

/// <summary>Sent when entering the world: the character is in no faction.</summary>
public sealed record PlayerFactionInfo(int CharacterId, string Name) : ServerPacket(PacketId.PlayerFactionInfo)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(CharacterId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteBytes(new byte[9]); // Faction and position in it
    }
}

/// <summary>The character left the world.</summary>
/// <param name="Reason">As in the request. After 1 the client goes back to the character list.</param>
public sealed record PlayerLogout(int Reason, int CharacterId) : ServerPacket(PacketId.PlayerLogout)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Reason);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(2);           // Link server?
        writer.WriteUInt32(0);          // Session id
    }
}

// The features below do not exist yet, so the replies are always empty.

public sealed record NoFriendsReply(int CharacterId) : ServerPacket(PacketId.GetFriendsReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteCompactUInt(0);     // Groups
        writer.WriteCompactUInt(0);     // Friends
        writer.WriteCompactUInt(0);     // Who is online
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record NoSavedMessagesReply(int CharacterId) : ServerPacket(PacketId.GetSavedMessagesReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteCompactUInt(0);     // Messages
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record NoMailReply(int CharacterId) : ServerPacket(PacketId.GetMailListReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteCompactUInt(0);     // Mails
    }
}

/// <summary>The territories that factions fight for: none.</summary>
public sealed record NoTerritoriesReply() : ServerPacket(PacketId.BattleGetMapReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(0);          // Result: success
        writer.WriteUInt16(0);          // Status
        writer.WriteInt32(0);           // Unknown
        writer.WriteCompactUInt(0);     // Territories
        writer.WriteBytes(new byte[16]); // Rewards
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record NoFactionBattleReply() : ServerPacket(PacketId.FactionBattleGetMapReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(-1);          // As sent by a server with no battle
        writer.WriteCompactUInt(0);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>The profile that a player may write about itself: none.</summary>
public sealed record NoProfileReply() : ServerPacket(PacketId.GetProfileReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[14]);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record NoArenaReply(int CharacterId) : ServerPacket(PacketId.ArenaQueryReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt16(0);          // Unknown
    }
}

public sealed record NoCrossMatchesReply(int CharacterId) : ServerPacket(PacketId.CrossMatchCountReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);           // Result: success
        writer.WriteCompactUInt(0);
        writer.WriteCompactUInt(0);
        writer.WriteBytes(new byte[8]); // Unknown
    }
}

/// <summary>The client asks for this when it sees a character for the first time.</summary>
public sealed record BaseInfoRequest(int[] Targets)
{
    public static BaseInfoRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadInt32(); // Character that asks
        reader.ReadInt32(); // Session id
        return new BaseInfoRequest(reader.ReadInt32List());
    }
}

/// <summary>Name and appearance of one character. Each one comes in its own packet.</summary>
/// <param name="CharacterId">Who asked.</param>
public sealed record BaseInfoReply(int CharacterId, int TargetId, CharacterInfo Info, DateTimeOffset CreatedAt)
    : ServerPacket(PacketId.GetPlayerBaseInfoReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteByte(1);            // Version
        writer.WriteInt32(TargetId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Info.Name));
        writer.WriteInt32(Info.Race);
        writer.WriteInt32(Info.Class);
        writer.WriteByte(Info.Gender);
        writer.WriteOctets(Info.Appearance);
        writer.WriteOctets([]);         // Interface settings, which are private
        writer.WriteInt32(0);           // Version of the appearance, the same as in NearbyCharacter
        writer.WriteByte(1);            // Status: normal
        writer.WriteInt32(0);           // When it was deleted
        writer.WriteInt32((int)CreatedAt.ToUnixTimeSeconds());
        writer.WriteInt32(0);           // Last login
        writer.WriteCompactUInt(0);     // Punishments
        writer.WriteOctets([]);         // Help states, which are private
        writer.WriteInt32(0);           // Spouse
        writer.WriteInt32(0);           // Account, which is private
        writer.WriteOctets([]);         // Unknown, empty in the recorded packets
        writer.WriteBytes(new byte[3]); // Unknown, zero in the recorded packets
    }
}
