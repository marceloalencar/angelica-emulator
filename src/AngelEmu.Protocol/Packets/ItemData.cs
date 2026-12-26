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

// Items and bags. Most layouts come from recorded sessions, and the rest from
// older versions, checked with the sizes that the client expects.

/// <param name="Data">Attributes of this one, in the client's own format. Empty for most items.</param>
public sealed record BagItem(int Slot, int Template, int Count, byte[] Data);

/// <summary>Everything in a bag.</summary>
public sealed record BagData(Bag Bag, byte Slots, IReadOnlyList<BagItem> Items) : GameData(0x2B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        PacketWriter content = new();
        content.WriteInt32LittleEndian(Items.Count);
        foreach (BagItem item in Items)
        {
            content.WriteInt32LittleEndian(item.Slot);
            content.WriteInt32LittleEndian(item.Template);
            content.WriteInt32LittleEndian(0);          // Expires: never
            content.WriteInt32LittleEndian(0);          // Flags, such as not being tradable
            content.WriteInt32LittleEndian(item.Count);
            content.WriteUInt16LittleEndian(0);         // Checksum of the data
            content.WriteUInt16LittleEndian((ushort)item.Data.Length);
            content.WriteBytes(item.Data);
        }

        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slots);
        writer.WriteInt32LittleEndian(content.Written.Length);
        writer.WriteBytes(content.Written);
    }
}

/// <summary>An item on the ground.</summary>
/// <param name="Id">The two highest bits are set, which tells it from characters and NPCs.</param>
public readonly record struct GroundItem(int Id, int Template, Position Position, byte Direction)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Id);
        writer.WriteInt32LittleEndian(Template);
        writer.WritePosition(Position);
        writer.WriteBytes([0, 0, Direction, 0, 0]);     // The fourth has flags. One adds more fields
    }
}

public sealed record ItemsNearbyData(IReadOnlyList<GroundItem> Items) : GameData(0x0A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Items.Count);
        foreach (GroundItem item in Items)
            item.WriteTo(writer);
    }
}

public sealed record ItemAppearedData(GroundItem Item) : GameData(0x12)
{
    protected override void WriteBody(PacketWriter writer) => Item.WriteTo(writer);
}

/// <summary>Someone took the item from the ground. The client removes it.</summary>
public sealed record ItemTakenData(int ItemId, int CharacterId) : GameData(0x98)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(ItemId);
        writer.WriteInt32LittleEndian(CharacterId);
    }
}

/// <summary>For who took it.</summary>
/// <param name="SlotCount">How many are in that slot now.</param>
public sealed record ItemReceivedData(int Template, int Count, int SlotCount, Bag Bag, byte Slot) : GameData(0x1F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(0);               // Expires: never
        writer.WriteInt32LittleEndian(0);               // Unknown
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(SlotCount);
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slot);
    }
}

/// <summary>
/// The answer to <see cref="GameDataRequest.ItemDetails"/>. The client can't use an
/// equipment before this. Found in the client's code.
/// </summary>
public sealed record ItemDetailsData(Bag Bag, BagItem Item) : GameData(0x28)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, (byte)Item.Slot]);
        writer.WriteInt32LittleEndian(Item.Template);
        writer.WriteInt32LittleEndian(0);               // Expires: never
        writer.WriteInt32LittleEndian(0);               // Flags
        writer.WriteInt32LittleEndian(Item.Count);
        writer.WriteInt32LittleEndian(0);               // Only used with one of the flags
        writer.WriteInt32LittleEndian(0);
        writer.WriteUInt16LittleEndian(0);              // Checksum of the data
        writer.WriteUInt16LittleEndian((ushort)Item.Data.Length);
        writer.WriteBytes(Item.Data);
    }
}

/// <summary>The client shows how long until something can be used again.</summary>
/// <param name="Number">Of a kind of item.</param>
public sealed record CooldownData(int Number, TimeSpan Duration) : GameData(0xC6)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Number);
        writer.WriteInt32LittleEndian((int)Duration.TotalMilliseconds);
    }
}

public sealed record ItemsExchangedData(byte Slot, byte OtherSlot) : GameData(0x2C)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([Slot, OtherSlot]);
}

public sealed record ItemMovedData(byte From, byte To, int Count) : GameData(0x2D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([From, To]);
        writer.WriteInt32LittleEndian(Count);
    }
}

public enum ItemLostReason : byte
{
    /// <summary>The client only removes it. With 0 it says that a GM destroyed the item.</summary>
    Dropped = 1,
    Used = 12 // The one in the recorded sessions
}

/// <summary>Some items left a bag.</summary>
public sealed record ItemLostData(Bag Bag, byte Slot, int Count, int Template, ItemLostReason Reason) : GameData(0x2E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, Slot]);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteByte((byte)Reason);
    }
}

/// <summary>
/// The client locks a slot when it asks to change it, and the item can't be used
/// again before this. Found in the client's code.
/// </summary>
public sealed record SlotUnlockedData(Bag Bag, ushort Slot) : GameData(0xB5)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Bag);
        writer.WriteUInt16LittleEndian(Slot);
    }
}

public sealed record EquipmentExchangedData(byte Slot, byte OtherSlot) : GameData(0x2F)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([Slot, OtherSlot]);
}

/// <summary>An item from the inventory changed places with one in use.</summary>
/// <param name="InventoryCount">How many are there now, or 0 when empty.</param>
public sealed record ItemEquippedData(byte InventorySlot, byte EquipmentSlot, int InventoryCount, int EquipmentCount) : GameData(0x30)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([InventorySlot, EquipmentSlot]);
        writer.WriteInt32LittleEndian(InventoryCount);
        writer.WriteInt32LittleEndian(EquipmentCount);
    }
}

/// <summary>What a character wears, for the players who see it.</summary>
/// <param name="Checksum">The same as in <see cref="NearbyCharacter"/>.</param>
/// <param name="Items">The templates, by slot.</param>
public sealed record EquipmentData(int CharacterId, ushort Checksum, IReadOnlyDictionary<int, int> Items) : GameData(0x42)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Checksum);
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt64LittleEndian(Items.Keys.Aggregate(0L, (mask, slot) => mask | 1L << slot));
        writer.WriteBytes(new byte[40]);                // Five fashion items and their colors
        foreach (int slot in Items.Keys.Order())
        {
            writer.WriteInt32LittleEndian(Items[slot]);
            writer.WriteUInt16LittleEndian(0);          // Refinement and others
        }
    }
}

public sealed record UseItemRequest(Bag Bag, ushort Slot, int Template)
{
    public static UseItemRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        Bag bag = (Bag)reader.ReadByte();
        ushort slot = reader.ReadUInt16LittleEndian();
        reader.ReadInt32LittleEndian();                 // Count, always 1
        return new UseItemRequest(bag, slot, reader.ReadInt32LittleEndian());
    }
}
