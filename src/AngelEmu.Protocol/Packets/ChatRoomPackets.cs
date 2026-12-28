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

/// <summary>What the client shows when something about a chat room does not work.</summary>
public enum ChatRoomResult : ushort
{
    Success = 0,
    CreationFailed = 0x97,
    InvalidName = 0x98,
    NotFound = 0x99,
    Refused = 0x9A,
    InvitationRefused = 0x9B,

    /// <summary>The client asks for the password.</summary>
    NeedsPassword = 0x9C,
    Full = 0xA0
}

public sealed record CreateChatRoomRequest(string Subject, ushort Capacity, string Password)
{
    public static CreateChatRoomRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadInt32();             // Character
        return new CreateChatRoomRequest(reader.ReadText(), reader.ReadUInt16(), reader.ReadText());
    }
}

public sealed record ChatRoomCreatedReply(ChatRoomResult Result, ushort RoomId, string Subject, ushort Capacity, bool HasPassword) : ServerPacket(PacketId.ChatRoomCreated)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16((ushort)Result);
        writer.WriteUInt16(RoomId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Subject));
        writer.WriteUInt16(Capacity);
        writer.WriteByte(HasPassword ? (byte)1 : (byte)0);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <param name="InvitedId">0 to use the name.</param>
public sealed record InviteToChatRoomRequest(ushort RoomId, int InvitedId, string InvitedName)
{
    public static InviteToChatRoomRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        ushort room = reader.ReadUInt16();
        int invited = reader.ReadInt32();
        reader.ReadInt32();             // Who invites
        return new InviteToChatRoomRequest(room, invited, reader.ReadText());
    }
}

/// <summary>The client answers with a <see cref="JoinChatRoomRequest"/> that has the password, or with <see cref="ChatRoomInvitationReply"/>.</summary>
public sealed record ChatRoomInvitation(ushort RoomId, int InvitedId, int InvitedBy, string InvitedByName, string Subject, ushort Members, ushort Capacity, string Password)
    : ServerPacket(PacketId.InviteToChatRoom)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(RoomId);
        writer.WriteInt32(InvitedId);
        writer.WriteInt32(InvitedBy);
        writer.WriteOctets(Encoding.Unicode.GetBytes(InvitedByName));
        writer.WriteOctets(Encoding.Unicode.GetBytes(Subject));
        writer.WriteUInt16(Members);
        writer.WriteUInt16(Capacity);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Password));
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>It is the same in both directions.</summary>
public sealed record ChatRoomInvitationReply(ushort RoomId, int InvitedId, int InvitedBy, ChatRoomResult Result) : ServerPacket(PacketId.ChatRoomInvitationReply)
{
    public static ChatRoomInvitationReply Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new ChatRoomInvitationReply(reader.ReadUInt16(), reader.ReadInt32(), reader.ReadInt32(), (ChatRoomResult)reader.ReadUInt16());
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(RoomId);
        writer.WriteInt32(InvitedId);
        writer.WriteInt32(InvitedBy);
        writer.WriteUInt16((ushort)Result);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <param name="RoomId">0 to look for the room of <paramref name="OwnerName"/>.</param>
public sealed record JoinChatRoomRequest(ushort RoomId, string OwnerName, string Password)
{
    public static JoinChatRoomRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        ushort room = reader.ReadUInt16();
        reader.ReadInt32();             // Always 0
        string owner = reader.ReadText();
        reader.ReadInt32();             // Character
        return new JoinChatRoomRequest(room, owner, reader.ReadText());
    }
}

/// <param name="Members">Who was there before, with the owner first.</param>
public sealed record ChatRoomJoinedReply(ChatRoomResult Result, ushort RoomId, int CharacterId, string Name, string Subject, string OwnerName,
    ushort Capacity, bool HasPassword, IReadOnlyCollection<(int Id, string Name)> Members) : ServerPacket(PacketId.ChatRoomJoined)
{
    public ChatRoomJoinedReply(ChatRoomResult problem, ushort roomId, int characterId) : this(problem, roomId, characterId, "", "", "", 0, false, [])
    {
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16((ushort)Result);
        writer.WriteUInt16(RoomId);
        writer.WriteInt32(CharacterId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteUInt16(RoomId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Subject));
        writer.WriteOctets(Encoding.Unicode.GetBytes(OwnerName));
        writer.WriteUInt16(Capacity);
        writer.WriteByte(HasPassword ? (byte)1 : (byte)0);
        writer.WriteCompactUInt((uint)Members.Count);
        foreach ((int id, string name) in Members)
        {
            writer.WriteInt32(id);
            writer.WriteOctets(Encoding.Unicode.GetBytes(name));
        }
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>Someone left. It is the same in both directions.</summary>
/// <param name="CharacterId">0 when the room does not exist anymore.</param>
public sealed record ChatRoomLeft(ushort RoomId, int CharacterId) : ServerPacket(PacketId.LeaveChatRoom)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(RoomId);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>The owner made someone leave. It is the same in both directions.</summary>
public sealed record ExpelledFromChatRoom(ushort RoomId, int CharacterId, int OwnerId) : ServerPacket(PacketId.ExpelFromChatRoom)
{
    public static ExpelledFromChatRoom Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new ExpelledFromChatRoom(reader.ReadUInt16(), reader.ReadInt32(), reader.ReadInt32());
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(RoomId);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(OwnerId);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>It is the same in both directions.</summary>
/// <param name="To">Who it is a secret for, or 0 for everyone in the room.</param>
public sealed record ChatRoomMessage(ushort RoomId, byte Emotion, byte[] Text, int From, int To) : ServerPacket(PacketId.ChatRoomMessage)
{
    public static ChatRoomMessage Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new ChatRoomMessage(reader.ReadUInt16(), reader.ReadByte(), reader.ReadOctets().ToArray(), reader.ReadInt32(), reader.ReadInt32());
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(RoomId);
        writer.WriteByte(Emotion);
        writer.WriteOctets(Text);
        writer.WriteInt32(From);
        writer.WriteInt32(To);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <param name="Start">The rooms after this one or, backwards, the ones until it.</param>
public sealed record ChatRoomsRequest(ushort Start, bool IsBackwards)
{
    public static ChatRoomsRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new ChatRoomsRequest(reader.ReadUInt16(), reader.ReadByte() != 0);
    }
}

public sealed record ChatRoomInfo(ushort Id, string Subject, string OwnerName, ushort Members, ushort Capacity, bool HasPassword);

public sealed record ChatRoomsReply(IReadOnlyCollection<ChatRoomInfo> Rooms, bool IsBackwards) : ServerPacket(PacketId.ChatRoomsReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16(0);          // Result
        writer.WriteCompactUInt((uint)Rooms.Count);
        foreach (ChatRoomInfo room in Rooms)
        {
            writer.WriteUInt16(room.Id);
            writer.WriteOctets(Encoding.Unicode.GetBytes(room.Subject));
            writer.WriteOctets(Encoding.Unicode.GetBytes(room.OwnerName));
            writer.WriteUInt16(room.Members);
            writer.WriteUInt16(room.Capacity);
            writer.WriteByte(room.HasPassword ? (byte)1 : (byte)0);
        }
        writer.WriteByte(IsBackwards ? (byte)1 : (byte)0);
        writer.WriteUInt32(0);          // Session id
    }
}
