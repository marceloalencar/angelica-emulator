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

/// <summary>
/// Several packets in one. The client also accepts them compressed, and knows
/// that they are not because their size is the same as before the compression.
/// Not confirmed with a recorded session.
/// </summary>
public sealed record PacketGroup(params ServerPacket[] Packets) : ServerPacket(PacketId.PacketGroup)
{
    protected override void WriteBody(PacketWriter writer)
    {
        PacketWriter content = new();
        foreach (ServerPacket packet in Packets)
            content.WriteBytes(packet.ToBytes());
        writer.WriteOctets(content.Written);
    }
}

/// <summary>Answers <see cref="ResetPosition"/>, which has the same id. Not confirmed with a recorded session.</summary>
/// <param name="Number">The one of the question. Its highest bit is on there and off here.</param>
/// <param name="Result">0 when the character was moved.</param>
public sealed record ResetPositionReply(int Number, int Result) : ServerPacket(PacketId.ResetPosition)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Number & int.MaxValue);
        writer.WriteInt32(Result);
    }
}
