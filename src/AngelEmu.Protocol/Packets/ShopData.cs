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

/// <summary>What the player has to spend in the cash shop.</summary>
/// <param name="Amount">In hundredths, as the prices there.</param>
public sealed record CashData(int Amount) : NumbersData(0xFD, Amount);

/// <summary>Something that a player buys in the cash shop.</summary>
/// <param name="Index">Of the item in the shop.</param>
/// <param name="Option">Of the ways to buy it.</param>
public readonly record struct CashPurchase(int Count, int Template, int Index, int Option)
{
    private const int MaxPurchases = 64;

    public static CashPurchase[] ParseList(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int count = reader.ReadInt32LittleEndian();
        if (count is < 0 or > MaxPurchases)
            throw new InvalidDataException("Too many items from the cash shop");
        CashPurchase[] purchases = new CashPurchase[count];
        for (int i = 0; i < count; i++)
        {
            purchases[i] = new CashPurchase(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(),
                reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
        }
        return purchases;
    }
}

/// <summary>Not recorded.</summary>
public sealed record CashPurchaseFailedData(ushort Index) : GameData(0x10F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Index);
        writer.WriteByte(1);                    // Why
    }
}

/// <summary>Another currency of the cash shop, for the page of the events.</summary>
/// <param name="Amount">In hundredths, as the prices there.</param>
public sealed record DividendData(int Amount) : NumbersData(0x118, Amount);

/// <summary>What an item costs in the cash shop.</summary>
/// <param name="Index">Of the item in the shop.</param>
/// <param name="Option">An item may be sold in up to three ways, such as different amounts.</param>
/// <param name="State">Such as new or on sale. Its values are not known.</param>
/// <param name="From">When the offer starts.</param>
/// <param name="Until">When it ends, or null.</param>
/// <param name="Lasts">For an item that disappears some time after the purchase, or zero.</param>
public sealed record CashShopItem(ushort Index, byte Option, int Template, int Price, int State, int Level, DateTimeOffset From,
    DateTimeOffset? Until = null, TimeSpan Lasts = default)
{
    internal static void WriteList(PacketWriter writer, ushort first, ushort last, IReadOnlyList<CashShopItem> items, bool withDates = true)
    {
        writer.WriteUInt16LittleEndian(first);
        writer.WriteUInt16LittleEndian(last);
        writer.WriteUInt16LittleEndian((ushort)items.Count);
        foreach (CashShopItem item in items)
        {
            writer.WriteUInt16LittleEndian(item.Index);
            writer.WriteByte(item.Option);
            writer.WriteInt32LittleEndian(item.Template);
            writer.WriteByte(0);                    // Always zero in the recorded ones. Unknown
            writer.WriteInt32LittleEndian((int)item.Lasts.TotalSeconds);
            writer.WriteInt32LittleEndian(item.Price);
            writer.WriteInt32LittleEndian(item.State);
            writer.WriteInt32LittleEndian(item.Level);  // Of the VIP, from 0 to 6
            if (!withDates)
                continue;
            writer.WriteInt32LittleEndian(1);       // Always the same. Unknown
            writer.WriteInt32LittleEndian((int)item.From.ToUnixTimeSeconds());
            writer.WriteInt32LittleEndian((int)(item.Until?.ToUnixTimeSeconds() ?? 0));
        }
    }
}

/// <summary>Answers <see cref="GameDataRequest.CashShopPrices"/>. Items that are not in it keep the price of the client's files.</summary>
/// <param name="Last">The index after the last one.</param>
public sealed record CashShopPricesData(ushort First, ushort Last, IReadOnlyList<CashShopItem> Items) : GameData(0x10E)
{
    protected override void WriteBody(PacketWriter writer) => CashShopItem.WriteList(writer, First, Last, Items);
}

/// <summary>
/// Answers <see cref="GameDataRequest.DividendShopPrices"/>: the page of the events, whose items cost
/// what <see cref="DividendData"/> has. Not recorded. The client reads it as the others, without the dates.
/// </summary>
/// <param name="Last">The index after the last one.</param>
public sealed record DividendShopPricesData(ushort First, ushort Last, IReadOnlyList<CashShopItem> Items) : GameData(0x119)
{
    protected override void WriteBody(PacketWriter writer) => CashShopItem.WriteList(writer, First, Last, Items, withDates: false);
}

/// <summary>Answers <see cref="GameDataRequest.VipShopPrices"/>.</summary>
/// <param name="Last">The index after the last one.</param>
public sealed record VipShopPricesData(ushort First, ushort Last, IReadOnlyList<CashShopItem> Items) : GameData(0x1A5)
{
    protected override void WriteBody(PacketWriter writer) => CashShopItem.WriteList(writer, First, Last, Items);
}

/// <summary>Answers <see cref="GameDataRequest.CashExchangeRate"/>: coins for what is spent in the cash shop.</summary>
/// <param name="Rate">0 when they can't be exchanged.</param>
public sealed record CashExchangeRateData(int Rate = 0, bool IsOpen = false) : GameData(0x15A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Rate);
        writer.WriteByte(IsOpen ? (byte)1 : (byte)0);
    }
}

/// <summary>The VIP level of the player and what leads to the next one.</summary>
public sealed record VipData(int Level = 0, int Points = 0) : NumbersData(0x1A7, Level, Points);

/// <summary>How many of the limited items the player already bought. Only recorded without any.</summary>
public sealed record PurchaseLimitsData() : GameData(0x1A8)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);
        writer.WriteByte(1);
    }
}

/// <summary>The same as <see cref="PurchaseLimitsData"/>, for limits that belong to the character.</summary>
public sealed record CharacterPurchaseLimitsData() : GameData(0x24F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);
        writer.WriteByte(1);
    }
}

/// <summary>What the player spent in the cash shop during an event.</summary>
/// <param name="End">Of the event. Null without one.</param>
public sealed record CashSpentData(DateTimeOffset? End = null, int Amount = 0)
    : NumbersData(0x24E, (int)(End?.ToUnixTimeSeconds() ?? 0), Amount);

/// <summary>What the player borrowed to spend in the cash shop. Only recorded without a loan.</summary>
public sealed record LoanData() : NumbersData(0x20E, 1, 0);

/// <summary>A gift for the first time that the player pays. Only recorded with zeros.</summary>
public sealed record FirstPaymentGiftData() : BlankData(0x202, 16);

/// <summary>When the coins of the character became the ones of the new version. It is the creation of a new character.</summary>
public sealed record MoneyConvertedData(DateTimeOffset Time) : NumbersData(0x20A, (int)Time.ToUnixTimeSeconds());
