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

/// <summary>The text is UTF-16. The data describes an item linked in it.</summary>
public sealed record PublicChatRequest(byte Channel, byte Emotion, byte[] Text, byte[] Data)
{
    public const byte Local = 0;
    public const byte World = 1;
    public const byte Team = 2;

    /// <summary>The announcements of game masters.</summary>
    public const byte System = 9;

    public static PublicChatRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        byte channel = reader.ReadByte();
        byte emotion = reader.ReadByte();
        reader.ReadInt32(); // Character
        reader.ReadInt32(); // Session id
        return new PublicChatRequest(channel, emotion, reader.ReadOctets().ToArray(), reader.ReadOctets().ToArray());
    }
}

/// <summary>Something said nearby or in the team. The client finds out the name from the id.</summary>
public sealed record ChatMessage(int CharacterId, int Level, PublicChatRequest Message) : ServerPacket(PacketId.ChatMessage)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Message.Channel);
        writer.WriteByte(Message.Emotion);
        writer.WriteInt32(CharacterId);
        writer.WriteOctets(Message.Text);
        writer.WriteOctets(Message.Data);
        writer.WriteInt32(Level);
    }
}

public sealed record WorldChat(int CharacterId, string Name, PublicChatRequest Message) : ServerPacket(PacketId.WorldChat)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Message.Channel);
        writer.WriteByte(Message.Emotion);
        writer.WriteInt32(CharacterId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteOctets(Message.Text);
        writer.WriteOctets(Message.Data);
        writer.WriteByte(0);            // Unknown
    }
}

/// <summary>The same in both directions. The client shows its own ones only after the server sends them back.</summary>
/// <param name="Channel">The client only shows the name of the other character in <see cref="Normal"/> and in the answers to it.</param>
public sealed record PrivateChat(
    byte Channel, byte Emotion, string From, int FromId, string To, int ToId, byte[] Text, byte[] Data, int Level, int Unknown)
    : ServerPacket(PacketId.PrivateChat)
{
    public const byte Normal = 0;
    public const byte Friend = 2;

    /// <summary>
    /// The clients ask each other about a friend, without showing it: "R", which is answered with the level ("L30") and the area ("A3804").
    /// The answers only have the id of who asked, without the name.
    /// </summary>
    public const byte FriendDetails = 4;

    /// <summary>The first one to a character. The server sends it as <see cref="Normal"/>.</summary>
    public const byte FirstNormal = 7;

    /// <summary>The first one from the window of the friends. The server sends it as <see cref="Friend"/>.</summary>
    public const byte FirstFriend = 8;

    public static PrivateChat Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new PrivateChat(
            reader.ReadByte(),
            reader.ReadByte(),
            Encoding.Unicode.GetString(reader.ReadOctets()),
            reader.ReadInt32(),
            Encoding.Unicode.GetString(reader.ReadOctets()),
            reader.ReadInt32(),
            reader.ReadOctets().ToArray(),
            reader.ReadOctets().ToArray(),
            reader.ReadInt32(),
            reader.ReadInt32());
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Channel);
        writer.WriteByte(Emotion);
        writer.WriteOctets(Encoding.Unicode.GetBytes(From));
        writer.WriteInt32(FromId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(To));
        writer.WriteInt32(ToId);
        writer.WriteOctets(Text);
        writer.WriteOctets(Data);
        writer.WriteInt32(Level);
        writer.WriteInt32(Unknown);
    }
}
