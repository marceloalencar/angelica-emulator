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

// Only the empty list was recorded. The formats, the codes and the postage come from
// the client's code.

[Flags]
public enum MailContent : byte
{
    None = 0,
    Unread = 0x01,
    Item = 0x02,
    Money = 0x04,

    /// <summary>The player wants to keep it. The others show how many days are left.</summary>
    Kept = 0x10
}

/// <param name="Number">In the mailbox of who received it.</param>
/// <param name="FromId">A character.</param>
public sealed record MailHeader(byte Number, int FromId, string FromName, int ToId, string Title, DateTimeOffset SentAt, MailContent Content)
{
    private const byte FromCharacter = 0;

    internal void Write(PacketWriter writer)
    {
        writer.WriteByte(Number);
        writer.WriteInt32(FromId);
        writer.WriteByte(FromCharacter);
        writer.WriteInt32(ToId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Title));
        writer.WriteInt32((int)SentAt.ToUnixTimeSeconds());
        writer.WriteByte((byte)Content);
        writer.WriteOctets(Encoding.Unicode.GetBytes(FromName));
    }
}

/// <summary>The player has something that was not read yet.</summary>
public sealed record NewMailAnnounce(int CharacterId) : ServerPacket(PacketId.NewMailAnnounce)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(0);           // Seconds until it arrives
        writer.WriteByte(0);            // 1 when it is a gift from the shop
    }
}

public sealed record MailListReply(int CharacterId, IReadOnlyList<MailHeader> Mails) : ServerPacket(PacketId.GetMailListReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteCompactUInt((uint)Mails.Count);
        foreach (MailHeader mail in Mails)
            mail.Write(writer);
    }
}

/// <summary>What the player does with a mail.</summary>
/// <param name="Value">What to take from it, or if it is to be kept.</param>
public sealed record MailRequest(byte Number, byte Value)
{
    public static MailRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadBytes(8);            // The character and the connection
        return new MailRequest(reader.ReadByte(), reader.Remaining > 0 ? reader.ReadByte() : (byte)0);
    }
}

public enum MailResult
{
    Success = 0,

    /// <summary>Any other number has the same message.</summary>
    Failed = 1,
    WrongAttachment = 0xD5,
    ToItself = 0xD6,
    MailboxIsFrozen = 0xD7,
    MailboxIsFull = 0xD9
}

/// <summary>A mail, with what came in it.</summary>
public sealed record MailReply(int CharacterId, MailHeader Header, string Text, TradedItem Item, int Money) : ServerPacket(PacketId.GetMailReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)MailResult.Success);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        Header.Write(writer);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Text));
        Item.Write(writer);
        writer.WriteInt32(Money);
    }
}

/// <summary>The player took what was in a mail.</summary>
/// <param name="MoneyLeft">What is still there, and the same for the items.</param>
public sealed record MailContentReply(MailResult Result, byte Number, int MoneyLeft, int ItemsLeft) : ServerPacket(PacketId.TakeMailContentReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteByte(Number);
        writer.WriteInt32(MoneyLeft);
        writer.WriteInt32(ItemsLeft);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record DeleteMailReply(MailResult Result, int CharacterId, byte Number) : ServerPacket(PacketId.DeleteMailReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteByte(Number);
    }
}

public sealed record KeepMailReply(MailResult Result, int CharacterId, byte Number, bool IsKept) : ServerPacket(PacketId.KeepMailReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteByte(Number);
        writer.WriteByte((byte)(IsKept ? 1 : 0));
    }
}

/// <param name="Template">Of the item to send, or 0 for none.</param>
/// <param name="Slot">Where the item is, in the bag.</param>
public sealed record SendMailRequest(int ToId, string Title, string Text, int Template, int Count, int Slot, int Money)
{
    public static SendMailRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadBytes(8);            // The character and the connection
        return new SendMailRequest(
            reader.ReadInt32(),
            Encoding.Unicode.GetString(reader.ReadOctets()),
            Encoding.Unicode.GetString(reader.ReadOctets()),
            reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        // Then come two texts and a number that are only for the letters to NPCs.
    }
}

public sealed record SendMailReply(MailResult Result, int CharacterId, SendMailRequest Request) : ServerPacket(PacketId.SendMailReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(Request.Template);
        writer.WriteInt32(Request.Count);
        writer.WriteInt32(Request.Slot);
        writer.WriteInt32(Request.Money);
    }
}
