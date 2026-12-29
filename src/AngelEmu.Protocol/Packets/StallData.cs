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

// Nothing about the stalls was recorded. The formats come from the client's code.

/// <summary>The player may choose what to sell. Answers <see cref="GameDataRequest.PrepareStall"/>.</summary>
public sealed record StallAllowedData() : BlankData(0xBC, 0);

/// <summary>Something that a character sells, or wants to buy.</summary>
/// <param name="Slot">In the bag of who sells it, or <see cref="Wanted"/>.</param>
/// <param name="Price">Of each one.</param>
public sealed record StallItem(int Template, ushort Slot, int Count, int Price)
{
    public const ushort Wanted = 0xFFFF;

    public bool IsWanted => Slot == Wanted;

    /// <summary>Its attributes.</summary>
    public byte[] Data { get; init; } = [];

    /// <summary>See <see cref="BagItem.Expires"/>.</summary>
    public int Expires { get; init; }
}

public sealed record OpenStallRequest(string Name, IReadOnlyList<StallItem> Items)
{
    private const int NameSize = 62;
    private const int MaxItems = 64;

    public static OpenStallRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int count = reader.ReadUInt16LittleEndian();
        if (count > MaxItems)
            throw new InvalidDataException("Too many items in a stall");

        // The rest of it has zeros.
        string name = Encoding.Unicode.GetString(reader.ReadBytes(NameSize)).Split('\0')[0];
        StallItem[] items = new StallItem[count];
        for (int i = 0; i < count; i++)
        {
            int template = reader.ReadInt32LittleEndian();
            items[i] = new StallItem(template, (ushort)reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
        }
        return new OpenStallRequest(name, items);
    }
}

/// <summary>For the owner of the stall.</summary>
public sealed record OwnStallOpenedData(IReadOnlyList<StallItem> Items) : GameData(0xA7)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Items.Count);
        foreach (StallItem item in Items)
        {
            writer.WriteInt32LittleEndian(item.Template);
            writer.WriteUInt16LittleEndian(item.Slot);
            writer.WriteInt32LittleEndian(item.Count);
            writer.WriteInt32LittleEndian(item.Price);
        }
    }
}

/// <summary>For the others who see it.</summary>
/// <param name="Version">Changes with the name.</param>
public sealed record StallOpenedData(int CharacterId, byte Version, string Name) : GameData(0xA6)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(Version);
        writer.WriteByte((byte)(Name.Length * 2));
        writer.WriteBytes(Encoding.Unicode.GetBytes(Name));
    }
}

public sealed record StallClosedData(int CharacterId) : GameData(0xA8)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>What there is, for who looks at it. What was already sold stays with a count of 0, to keep the positions of the others.</summary>
public sealed record StallContentData(int CharacterId, int StallId, IReadOnlyList<StallItem> Items) : GameData(0xA9)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(StallId);
        writer.WriteInt32LittleEndian(Items.Count);
        foreach (StallItem item in Items)
        {
            writer.WriteInt32LittleEndian(item.Count == 0 ? 0 : item.Template);
            if (item.Count == 0)
                continue;
            writer.WriteInt32LittleEndian(item.IsWanted ? -item.Count : item.Count);
            writer.WriteInt32LittleEndian(item.Price);
            if (item.IsWanted)
                continue;
            writer.WriteInt32LittleEndian(item.Expires);
            writer.WriteInt32LittleEndian(0);       // What can be done with it
            writer.WriteUInt16LittleEndian((ushort)item.Data.Length);
            writer.WriteBytes(item.Data);
        }
    }
}

/// <summary>Someone bought or sold something. Who is looking at the stall asks for its content again.</summary>
public sealed record StallChangedData(int CharacterId) : GameData(0xAA)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>The owner of the stall sold something. The client takes it from the bag.</summary>
public sealed record StallItemSoldData(ushort Slot, int BuyerId, int Count, int Template) : GameData(0xBF)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Slot);
        writer.WriteInt32LittleEndian(BuyerId);     // The client does not use it
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(Template);    // Nor this
    }
}

/// <summary>What a player buys from a stall or sells to it.</summary>
/// <param name="Position">In the stall.</param>
/// <param name="Other">Of the item in the bag of who sells to the stall.</param>
public readonly record struct StallDeal(int Template, ushort Position, ushort Other, int Count);

/// <summary>Comes as a service of an NPC.</summary>
public sealed record StallDealRequest(int StallId, IReadOnlyList<StallDeal> Deals)
{
    private const int MaxDeals = 64;

    public static StallDealRequest Parse(ReadOnlySpan<byte> content)
    {
        PacketReader reader = new(content);
        int stall = reader.ReadInt32LittleEndian();
        reader.ReadBytes(8);                        // Other ways to pay
        int count = reader.ReadInt32LittleEndian();
        if (count is < 0 or > MaxDeals)
            throw new InvalidDataException("Too many items from a stall");
        StallDeal[] deals = new StallDeal[count];
        for (int i = 0; i < count; i++)
        {
            deals[i] = new StallDeal(reader.ReadInt32LittleEndian(), reader.ReadUInt16LittleEndian(),
                reader.ReadUInt16LittleEndian(), reader.ReadInt32LittleEndian());
        }
        return new StallDealRequest(stall, deals);
    }
}
