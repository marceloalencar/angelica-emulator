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

/// <param name="Skill">The one that the recipe needs.</param>
public readonly record struct CraftRequest(int Skill, int Recipe, int Count);

/// <param name="Skill">The one that the NPC asks for.</param>
public readonly record struct DecomposeRequest(int Skill, int Slot, int Template);

/// <summary>Puts a stone in an empty socket of an item.</summary>
public readonly record struct SocketRequest(ushort StoneSlot, ushort Slot, int Stone, int Template);

/// <summary>The bar of the window starts to fill.</summary>
/// <param name="Duration">Of each item.</param>
public sealed record CraftingStartedData(TimeSpan Duration, ushort Count, int Recipe) : GameData(0x64)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(CraftingTime.Encode(Duration));
        writer.WriteUInt16LittleEndian(Count);
        writer.WriteInt32LittleEndian(Recipe);
    }
}

/// <summary>One item is ready, or a part of it when it takes more than one slot.</summary>
public sealed record ItemCraftedData(int Template, int Count, int SlotCount, Bag Bag, byte Slot) : GameData(0x65)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(SlotCount);
        writer.WriteBytes([(byte)Bag, Slot]);
    }
}

public sealed record CraftingFinishedData() : GameData(0x66)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>The materials were lost and nothing was made.</summary>
public sealed record CraftingFailedData(int Recipe) : GameData(0xD2)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Recipe);
}

public sealed record DecomposingStartedData(TimeSpan Duration, int Template) : GameData(0x67)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(CraftingTime.Encode(Duration));
        writer.WriteInt32LittleEndian(Template);
    }
}

public sealed record DecomposingFinishedData() : GameData(0x68)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>The stone left the bag, and now it is in the other item.</summary>
public sealed record StonePlacedData(byte StoneSlot, byte Slot) : GameData(0x5C)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([StoneSlot, Slot]);
}

/// <summary>The sockets of an item are empty again. The client takes the money by itself.</summary>
public sealed record StonesRemovedData(ushort Slot, int Cost) : GameData(0x5D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Slot);
        writer.WriteInt32LittleEndian(Cost);
    }
}

internal static class CraftingTime
{
    /// <returns>In 1/20 s.</returns>
    public static ushort Encode(TimeSpan duration) => (ushort)Math.Clamp(duration.TotalSeconds * 20, 0, ushort.MaxValue);
}
