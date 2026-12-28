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

/// <summary>To gather a plant, an ore or what is in a chest.</summary>
/// <param name="Slot">Where the tool is. Zero, as the next one, when it does not need any.</param>
public sealed record GatherRequest(int PlantId, Bag Bag, int Slot, int Tool)
{
    public static GatherRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        return new GatherRequest(reader.ReadInt32LittleEndian(), (Bag)reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(), reader.ReadInt32LittleEndian());
    }
}

/// <summary>A character works on a plant. Goes to itself and to the others.</summary>
public sealed record GatheringStartedData(int CharacterId, int PlantId, byte Seconds) : GameData(0x7E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(PlantId);
        writer.WriteByte(Seconds);
    }
}

/// <summary>It finished, or gave up.</summary>
public sealed record GatheringStoppedData(int CharacterId) : NumbersData(0x7F, CharacterId);
