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

/// <summary>More about a friend than its name.</summary>
/// <param name="LastLogin">Or when it left. The recorded ones are years apart.</param>
/// <param name="Updated">When the server last looked.</param>
public sealed record FriendDetails(uint AccountId, int CharacterId, int Level, DateTimeOffset LastLogin, DateTimeOffset Updated);

/// <summary>Goes right after the list of friends.</summary>
/// <param name="Contacts">Characters and a time, probably of the last message to them.</param>
public sealed record FriendDetailsReply(int CharacterId, IReadOnlyList<FriendDetails> Friends, IReadOnlyList<(int CharacterId, DateTimeOffset Time)> Contacts)
    : ServerPacket(PacketId.FriendDetails)
{
    public FriendDetailsReply(int characterId) : this(characterId, [], [])
    {
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteCompactUInt((uint)Friends.Count);
        foreach (FriendDetails friend in Friends)
        {
            writer.WriteUInt32(friend.AccountId);
            writer.WriteInt32(friend.CharacterId);
            writer.WriteInt32(friend.Level);
            writer.WriteInt32((int)friend.LastLogin.ToUnixTimeSeconds());
            writer.WriteInt32((int)friend.Updated.ToUnixTimeSeconds());
            writer.WriteBytes(new byte[12]);    // Unknown. One of the recorded ones has a 1 at the start
        }
        writer.WriteCompactUInt((uint)Contacts.Count);
        foreach ((int id, DateTimeOffset time) in Contacts)
        {
            writer.WriteInt32(id);
            writer.WriteInt32((int)time.ToUnixTimeSeconds());
        }
        writer.WriteUInt32(0);                  // Session id
    }
}

/// <summary>Answers <see cref="GameDataRequest.AutoTeamGoal"/>.</summary>
/// <param name="Goal">A quest or a place, to be in a team with others that want the same.</param>
/// <param name="IsActive">False after the player gave up.</param>
public sealed record AutoTeamGoalReply(int CharacterId, byte Kind, bool IsActive, int Goal) : ServerPacket(PacketId.AutoTeamGoalReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Kind);
        writer.WriteByte(IsActive ? (byte)1 : (byte)0);
        writer.WriteInt32(Goal);
        writer.WriteInt32(0);           // Unknown
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>A player is no longer looking for a team.</summary>
/// <param name="Reason">2 when it gave up.</param>
public sealed record AutoTeamLeft(int CharacterId, byte Reason = 2) : ServerPacket(PacketId.AutoTeamLeft)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Reason);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>What the server itself auctions: nothing. Answers <see cref="GameDataRequest.SystemAuction"/>.</summary>
public sealed record NoSystemAuctionsReply() : ServerPacket(PacketId.SystemAuctionsReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteCompactUInt(0);     // Items
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>What the player has to spend in <see cref="NoSystemAuctionsReply"/>. Also answers <see cref="GameDataRequest.SystemAuction"/>.</summary>
public sealed record NoSystemAuctionAccountReply() : ServerPacket(PacketId.SystemAuctionAccountReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[9]);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>Asks for the names of factions, such as the ones of the characters nearby.</summary>
public sealed record FactionInfoRequest(int CharacterId, int[] Factions)
{
    public static FactionInfoRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadBytes(8);            // Zeros. One is the session id
        return new FactionInfoRequest(characterId, reader.ReadInt32List());
    }
}

/// <summary>Answers <see cref="FactionInfoRequest"/>, once for each faction.</summary>
/// <param name="Level">From 0 to 2.</param>
/// <param name="Unknown">Not understood. Both are 0 in a new faction.</param>
public sealed record FactionInfoReply(int CharacterId, int FactionId, string Name, byte Level, ushort Members, (int, int) Unknown = default)
    : ServerPacket(PacketId.GetFactionInfoReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(FactionId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteByte(Level);
        writer.WriteUInt16(Members);
        writer.WriteInt32(Unknown.Item1);
        writer.WriteInt32(Unknown.Item2);
        writer.WriteInt32(0);           // Unknown
    }
}

/// <summary>What the player asks about its faction, with a content that depends on the operation.</summary>
/// <param name="Operation">0x15 and 0x32 come on entering the world, even without a faction.</param>
public sealed record FactionRequest(int Operation, int CharacterId, byte[] Content)
{
    public static FactionRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int operation = reader.ReadInt32();
        int characterId = reader.ReadInt32();
        return new FactionRequest(operation, characterId, reader.ReadOctets().ToArray());
    }
}

/// <summary>Asks about the home of a character.</summary>
/// <param name="OwnerId">The same character on entering the world.</param>
public sealed record HomeRequest(int CharacterId, int OwnerId)
{
    public static HomeRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new HomeRequest(reader.ReadInt32(), reader.ReadInt32());
    }
}

/// <summary>Something that a home has.</summary>
public readonly record struct HomeItem(ushort Id, ushort Level, int Count);

/// <summary>Answers <see cref="HomeRequest"/> for a character that has a home. The others get no answer.</summary>
/// <param name="Rest">The buildings and others, which are still unknown. It is always 1048 bytes in the recorded ones.</param>
public sealed record HomeReply(int CharacterId, IReadOnlyList<HomeItem> Items, byte[] Rest) : ServerPacket(PacketId.HomeReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteBytes(new byte[12]);
        writer.WriteCompactUInt((uint)Items.Count);
        foreach (HomeItem item in Items)
        {
            writer.WriteUInt16(item.Id);
            writer.WriteUInt16(item.Level);
            writer.WriteInt32(item.Count);
        }
        writer.WriteBytes(Rest);
    }
}

/// <summary>
/// The looks and pictures that the player collected, one bit for each: none. The
/// official server sends it when a character enters the world.
/// </summary>
public sealed record NoCollectionReply(int CharacterId) : ServerPacket(PacketId.CollectionReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteBytes(new byte[17]);
        writer.WriteOctets(new byte[16]);
        writer.WriteInt32(0);
        writer.WriteOctets(new byte[12]);
        writer.WriteInt32(0);
        writer.WriteOctets(new byte[8]);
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
