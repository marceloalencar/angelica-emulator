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
using System.Buffers;
using System.Buffers.Binary;

namespace AngelEmu.Protocol;

/// <summary>
/// Writes packet fields. Numbers are big endian, except in the methods that say
/// otherwise, used by <see cref="Packets.GameData"/>.
/// </summary>
public sealed class PacketWriter
{
    private readonly ArrayBufferWriter<byte> _buffer = new();

    public ReadOnlySpan<byte> Written => _buffer.WrittenSpan;

    public void WriteByte(byte value) => _buffer.Write([value]);

    public void WriteBytes(ReadOnlySpan<byte> value) => _buffer.Write(value);

    public void WriteUInt16(ushort value)
    {
        BinaryPrimitives.WriteUInt16BigEndian(_buffer.GetSpan(2), value);
        _buffer.Advance(2);
    }

    public void WriteInt32(int value) => WriteUInt32((uint)value);

    public void WriteUInt32(uint value)
    {
        BinaryPrimitives.WriteUInt32BigEndian(_buffer.GetSpan(4), value);
        _buffer.Advance(4);
    }

    public void WriteInt64(long value)
    {
        BinaryPrimitives.WriteInt64BigEndian(_buffer.GetSpan(8), value);
        _buffer.Advance(8);
    }

    public void WriteSingle(float value)
    {
        BinaryPrimitives.WriteSingleBigEndian(_buffer.GetSpan(4), value);
        _buffer.Advance(4);
    }

    public void WriteUInt16LittleEndian(ushort value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.GetSpan(2), value);
        _buffer.Advance(2);
    }

    public void WriteInt32LittleEndian(int value)
    {
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.GetSpan(4), value);
        _buffer.Advance(4);
    }

    public void WriteInt64LittleEndian(long value)
    {
        BinaryPrimitives.WriteInt64LittleEndian(_buffer.GetSpan(8), value);
        _buffer.Advance(8);
    }

    public void WriteSingleLittleEndian(float value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(_buffer.GetSpan(4), value);
        _buffer.Advance(4);
    }

    public void WritePosition(Position value)
    {
        WriteSingleLittleEndian(value.X);
        WriteSingleLittleEndian(value.Height);
        WriteSingleLittleEndian(value.Z);
    }

    /// <summary>Compact uint, see <see cref="CompactUInt"/>.</summary>
    public void WriteCompactUInt(uint value)
    {
        if (value < 0x80)
        {
            WriteByte((byte)value);
        }
        else if (value < 0x4000)
        {
            WriteUInt16((ushort)(value | 0x8000));
        }
        else if (value < 0x20000000)
        {
            WriteUInt32(value | 0xC0000000);
        }
        else
        {
            WriteByte(0xE0);
            WriteUInt32(value);
        }
    }

    /// <summary>Bytes preceded by their length.</summary>
    public void WriteOctets(ReadOnlySpan<byte> value)
    {
        WriteCompactUInt((uint)value.Length);
        WriteBytes(value);
    }
}
