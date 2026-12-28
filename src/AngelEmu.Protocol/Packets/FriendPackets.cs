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

// Only the lists were recorded. The formats and the codes of the other packets come
// from the client's code.

/// <param name="Id">Chosen by the client. 0 is for those without a group.</param>
public sealed record FriendGroup(byte Id, string Name);

public sealed record Friend(int CharacterId, byte Class, byte Group, string Name, bool IsOnline)
{
    internal void Write(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Class);
        writer.WriteByte(Group);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
    }
}

public sealed record FriendsReply(int CharacterId, IReadOnlyList<FriendGroup> Groups, IReadOnlyList<Friend> Friends) : ServerPacket(PacketId.GetFriendsReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteCompactUInt((uint)Groups.Count);
        foreach (FriendGroup group in Groups)
        {
            writer.WriteByte(group.Id);
            writer.WriteOctets(Encoding.Unicode.GetBytes(group.Name));
        }
        writer.WriteCompactUInt((uint)Friends.Count);
        foreach (Friend friend in Friends)
            friend.Write(writer);
        // The position of each one that is not offline, and its state. The client ignores positions after 127.
        byte[] states = [.. Friends.Index().Where(f => f.Item.IsOnline && f.Index <= sbyte.MaxValue).SelectMany(f => new byte[] { (byte)f.Index, 1 })];
        writer.WriteOctets(states);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>More about a friend or an enemy than its name.</summary>
/// <param name="LastLogin">Or when it left. The recorded ones are years apart.</param>
/// <param name="Updated">When the server last looked.</param>
/// <param name="Note">What the player wrote about it.</param>
public sealed record FriendDetails(uint AccountId, int CharacterId, int Level, DateTimeOffset LastLogin, DateTimeOffset Updated, string Note = "");

/// <summary>Goes right after the list of friends or of enemies.</summary>
/// <param name="Contacts">Characters and a time, probably of the last message to them.</param>
public sealed record FriendDetailsReply(int CharacterId, IReadOnlyList<FriendDetails> Friends, IReadOnlyList<(int CharacterId, DateTimeOffset Time)> Contacts)
    : ServerPacket(PacketId.FriendDetails)
{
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
            writer.WriteByte(0);                // How many times it started again from the first level
            writer.WriteOctets(Encoding.Unicode.GetBytes(friend.Note));
            writer.WriteBytes(new byte[10]);    // Unknown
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

/// <summary>What the player asks about the list of friends.</summary>
/// <param name="FriendId">0 when the client only knows the name.</param>
/// <param name="Text">A name or a note.</param>
public sealed record FriendRequest(int FriendId, byte Group, string Text)
{
    public static FriendRequest Parse(PacketId id, ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        byte group = id == PacketId.SetFriendGroup ? reader.ReadByte() : (byte)0;
        reader.ReadInt32(); // The character
        if (id == PacketId.SetGroupName)
            return new FriendRequest(0, reader.ReadByte(), ReadText(ref reader));
        int friend = reader.ReadInt32();
        return new FriendRequest(friend, group, id is PacketId.AddFriend or PacketId.SetFriendNote ? ReadText(ref reader) : "");
    }

    private static string ReadText(ref PacketReader reader) => Encoding.Unicode.GetString(reader.ReadOctets());
}

public enum AddFriendResult : byte
{
    Success = 0,
    NotOnline = 1,
    Refused = 2,
    TimedOut = 3,
    ListIsFull = 4,
    AlreadyFriend = 7
}

/// <param name="Friend">Null when it was not added.</param>
public sealed record AddFriendReply(AddFriendResult Result, Friend? Friend) : ServerPacket(PacketId.AddFriendReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Result);
        (Friend ?? new Friend(0, 0, 0, "", false)).Write(writer);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>Someone wants the player as a friend.</summary>
public sealed record FriendQuestion(int Number, int AskingId, string AskingName) : Question(PacketId.FriendQuestion, Number)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(AskingId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(AskingName));
        writer.WriteUInt32(0);          // Session id
    }
}

/// <param name="Result">0 when accepted.</param>
public sealed record FriendAnswer(int Number, byte Result)
{
    public static FriendAnswer Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new FriendAnswer(Question.ReadNumber(ref reader), reader.ReadByte());
    }
}

/// <param name="Name">Empty when the group was removed.</param>
public sealed record SetGroupNameReply(int CharacterId, byte Group, string Name) : ServerPacket(PacketId.SetGroupNameReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Group);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record SetFriendGroupReply(int CharacterId, int FriendId, byte Group) : ServerPacket(PacketId.SetFriendGroupReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteByte(Group);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(FriendId);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record DeleteFriendReply(int CharacterId, int FriendId) : ServerPacket(PacketId.DeleteFriendReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(FriendId);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record SetFriendNoteReply(int CharacterId, int FriendId, string Note) : ServerPacket(PacketId.SetFriendNoteReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(FriendId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Note));
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>A friend entered or left the world. The client tells the player.</summary>
public sealed record FriendStatus(int FriendId, bool IsOnline) : ServerPacket(PacketId.FriendStatus)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(FriendId);
        writer.WriteByte((byte)(IsOnline ? 1 : 0));
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>What the friends wrote while the character was not in the world.</summary>
public sealed record SavedMessagesReply(int CharacterId, IReadOnlyList<PrivateChat> Messages) : ServerPacket(PacketId.GetSavedMessagesReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);            // Result: success
        writer.WriteCompactUInt((uint)Messages.Count);
        foreach (PrivateChat message in Messages)
        {
            writer.WriteByte(message.Channel);
            writer.WriteOctets(Encoding.Unicode.GetBytes(message.From));
            writer.WriteInt32(message.FromId);
            writer.WriteOctets(Encoding.Unicode.GetBytes(message.To));
            writer.WriteInt32(message.ToId);
            writer.WriteOctets(message.Text);
        }
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
    }
}
