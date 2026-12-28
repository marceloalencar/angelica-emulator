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

// Nothing about the storage was recorded. The formats come from the client's code.

/// <summary>Whose storage it is.</summary>
public enum StorageOwner : byte
{
    Character = 0,

    /// <summary>The same one for all the characters of the account.</summary>
    Account = 1
}

/// <summary>Opens the window. The client then asks for what is there with <see cref="GameDataRequest.StorageContent"/>.</summary>
public sealed record StorageOpenedData(StorageOwner Owner, ushort Slots, ushort MaterialSlots, ushort FashionSlots) : GameData(0x82)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Owner);
        writer.WriteUInt16LittleEndian(Slots);
        writer.WriteUInt16LittleEndian(MaterialSlots);
        writer.WriteUInt16LittleEndian(FashionSlots);
    }
}

/// <summary>Closes the window, which the client does not do by itself.</summary>
public sealed record StorageClosedData(StorageOwner Owner) : GameData(0x83)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte((byte)Owner);
}

public sealed record StorageMoneyData(StorageOwner Owner, int Amount) : GameData(0x84)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Owner);
        writer.WriteInt32LittleEndian(Amount);
    }
}

/// <summary>Two slots of the same storage changed places.</summary>
public sealed record StorageItemsExchangedData(Bag Storage, byte Slot, byte OtherSlot) : GameData(0x85)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([(byte)Storage, Slot, OtherSlot]);
}

/// <summary>Items went to another slot of the same storage.</summary>
public sealed record StorageItemMovedData(Bag Storage, byte From, byte To, int Count) : GameData(0x86)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Storage, From, To]);
        writer.WriteInt32LittleEndian(Count);
    }
}

/// <summary>A slot of the storage and one of the inventory changed places.</summary>
public sealed record StorageAndInventoryExchangedData(Bag Storage, byte StorageSlot, byte InventorySlot) : GameData(0x87)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([(byte)Storage, StorageSlot, InventorySlot]);
}

public sealed record ItemStoredData(Bag Storage, byte InventorySlot, byte StorageSlot, int Count) : GameData(0x88)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Storage, InventorySlot, StorageSlot]);
        writer.WriteInt32LittleEndian(Count);
    }
}

public sealed record ItemTakenFromStorageData(Bag Storage, byte StorageSlot, byte InventorySlot, int Count) : GameData(0x89)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Storage, StorageSlot, InventorySlot]);
        writer.WriteInt32LittleEndian(Count);
    }
}

/// <summary>What each one gained, or lost when it is negative.</summary>
public sealed record StorageMoneyMovedData(StorageOwner Owner, int InventoryChange, int StorageChange) : GameData(0x8A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Owner);
        writer.WriteInt32LittleEndian(InventoryChange);
        writer.WriteInt32LittleEndian(StorageChange);
    }
}

/// <summary>A character started or stopped showing its fashion clothes instead of the armor.</summary>
public sealed record FashionModeData(int CharacterId, bool IsOn) : GameData(0xC0)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteBytes([(byte)(IsOn ? 1 : 0), 0]);   // The second one is about the weapon
    }
}
