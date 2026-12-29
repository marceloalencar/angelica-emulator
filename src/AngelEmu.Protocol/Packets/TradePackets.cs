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

// None of these packets was recorded. Their formats and codes come from the client's
// code. The ones after the start of a trade have the character that did something, and
// both players receive them.

public enum TradeResult
{
    Success = 0,

    /// <summary>The client only says that the item cannot be traded.</summary>
    NotAllowed = 74,

    /// <summary>Only one of the players accepted what is there.</summary>
    OneAccepted = 76,
    BothAccepted = 77,
    Done = 80,
    OneConfirmed = 81,

    /// <summary>The items don't fit in the bag of one of them.</summary>
    NoRoom = 84
}

/// <summary>An item in a trade.</summary>
/// <param name="Slot">In the bag of its owner.</param>
public sealed record TradedItem(int Slot, int Template, int Count, byte[] Data)
{
    /// <summary>See <see cref="BagItem.Expires"/>.</summary>
    public int Expires { get; init; }

    /// <summary>Nothing, for when only the money changes.</summary>
    public static TradedItem None { get; } = new(0, 0, 0, []);

    internal static TradedItem Read(ref PacketReader reader)
    {
        int template = reader.ReadInt32();
        int slot = reader.ReadInt32();
        int count = reader.ReadInt32();
        reader.ReadInt32();     // Stack limit
        reader.ReadOctets();    // The server has its own data
        reader.ReadBytes(20);   // Flags, end, two numbers of its identity and mask
        return new TradedItem(slot, template, count, []);
    }

    internal void Write(PacketWriter writer)
    {
        writer.WriteInt32(Template);
        writer.WriteInt32(Slot);
        writer.WriteInt32(Count);
        writer.WriteInt32(Count);
        writer.WriteOctets(Data);
        writer.WriteInt32(0);   // Flags
        writer.WriteInt32(Expires);
        writer.WriteInt32(0);
        writer.WriteInt32(0);
        writer.WriteInt32(0);
    }
}

/// <summary>The player asks another one to trade.</summary>
public sealed record TradeStartRequest(int CharacterId, int PartnerId)
{
    public static TradeStartRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int character = reader.ReadInt32();
        reader.ReadInt32(); // The connection
        return new TradeStartRequest(character, reader.ReadInt32());
    }
}

/// <summary>What the player does in a trade.</summary>
/// <param name="Item">Only when items change.</param>
/// <param name="Money">What to add or remove.</param>
/// <param name="TargetSlot">Where to move the item to, in the bag.</param>
public sealed record TradeRequest(int TradeId, TradedItem Item, int Money, byte TargetSlot)
{
    public static TradeRequest Parse(PacketId id, ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int trade = reader.ReadInt32();
        reader.ReadBytes(8); // The character and the connection
        TradedItem item = id is PacketId.AddToTrade or PacketId.RemoveFromTrade or PacketId.MoveInTrade
            ? TradedItem.Read(ref reader) : TradedItem.None;
        int money = id is PacketId.AddToTrade or PacketId.RemoveFromTrade ? reader.ReadInt32() : 0;
        return new TradeRequest(trade, item, money, id == PacketId.MoveInTrade ? reader.ReadByte() : (byte)0);
    }
}

/// <summary>A question that the player must answer, with the same number.</summary>
public abstract record Question(PacketId Id, int Number) : ServerPacket(Id)
{
    private const uint IsQuestion = 0x80000000;

    protected sealed override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32((uint)Number | IsQuestion);
        WriteContent(writer);
    }

    protected abstract void WriteContent(PacketWriter writer);

    internal static int ReadNumber(ref PacketReader reader) => (int)(reader.ReadUInt32() & ~IsQuestion);
}

/// <summary>Someone wants to trade.</summary>
public sealed record TradeQuestion(int Number, int CharacterId, int AskingId) : Question(PacketId.TradeQuestion, Number)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);   // The connection
        writer.WriteInt32(AskingId);
    }
}

/// <param name="Result">0 when accepted.</param>
public sealed record TradeAnswer(int Number, int Result)
{
    public static TradeAnswer Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new TradeAnswer(Question.ReadNumber(ref reader), reader.ReadInt32());
    }
}

/// <summary>The trade starts, or could not.</summary>
/// <param name="PartnerId">When it did not start, who refused it, or 0 if it was for another reason.</param>
public sealed record TradeStartReply(bool Started, int TradeId, int PartnerId) : ServerPacket(PacketId.TradeStartReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Started ? 0 : (int)TradeResult.NotAllowed);
        writer.WriteInt32(TradeId);
        writer.WriteInt32(PartnerId);
        writer.WriteInt32(0);
        writer.WriteInt32(0);
    }
}

/// <summary>Items or money entered or left the trade. Both players must accept it again.</summary>
/// <param name="Id">Of <see cref="PacketId.AddToTradeReply"/> or <see cref="PacketId.RemoveFromTradeReply"/>.</param>
public sealed record TradeChangedReply(PacketId Id, TradeResult Result, int TradeId, int CharacterId, TradedItem Item, int Money) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(TradeId);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);
        writer.WriteInt32(0);
        Item.Write(writer);
        writer.WriteInt32(Money);
    }
}

/// <summary>An item changed places in the bag during a trade. Only for its owner.</summary>
public sealed record MoveInTradeReply(bool Moved, int TradeId, int CharacterId, byte From, int Count, byte To) : ServerPacket(PacketId.MoveInTradeReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Moved ? 0 : (int)TradeResult.NotAllowed);
        writer.WriteInt32(TradeId);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);
        writer.WriteByte(From);
        writer.WriteInt32(Count);
        writer.WriteByte(To);
    }
}

/// <summary>Someone accepted, confirmed or cancelled the trade.</summary>
/// <param name="Id">One of the replies to these.</param>
public sealed record TradeStepReply(PacketId Id, TradeResult Result, int TradeId, int CharacterId) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(TradeId);
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);
        writer.WriteInt32(0);
    }
}

/// <summary>Closes the window of the trade.</summary>
/// <param name="IsExpected">Else the client says that something went wrong.</param>
public sealed record TradeEnd(int TradeId, bool IsExpected, int CharacterId) : ServerPacket(PacketId.TradeEnd)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(TradeId);
        writer.WriteByte((byte)(IsExpected ? 1 : 0));
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);
    }
}

/// <summary>The money that came with a trade. The client adds it.</summary>
public sealed record MoneyTradedData(int Amount) : GameData(0x50)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Amount);
}
