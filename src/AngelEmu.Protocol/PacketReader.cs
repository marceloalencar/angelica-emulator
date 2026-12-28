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
using System.Buffers.Binary;
using System.Text;

namespace AngelEmu.Protocol;

/// <summary>
/// Reads packet fields. Numbers are big endian. Throws
/// <see cref="InvalidDataException"/> when the packet is shorter than expected.
/// </summary>
public ref struct PacketReader(ReadOnlySpan<byte> data)
{
    private ReadOnlySpan<byte> _data = data;

    public readonly int Remaining => _data.Length;

    public byte ReadByte() => ReadBytes(1)[0];

    public int ReadInt32LittleEndian() => BinaryPrimitives.ReadInt32LittleEndian(ReadBytes(4));
    public ushort ReadUInt16() => BinaryPrimitives.ReadUInt16BigEndian(ReadBytes(2));

    public ushort ReadUInt16LittleEndian() => BinaryPrimitives.ReadUInt16LittleEndian(ReadBytes(2));

    public float ReadSingleLittleEndian() => BinaryPrimitives.ReadSingleLittleEndian(ReadBytes(4));

    public int ReadInt32() => BinaryPrimitives.ReadInt32BigEndian(ReadBytes(4));

    public uint ReadUInt32() => BinaryPrimitives.ReadUInt32BigEndian(ReadBytes(4));

    public long ReadInt64() => BinaryPrimitives.ReadInt64BigEndian(ReadBytes(8));

    public long ReadInt64LittleEndian() => BinaryPrimitives.ReadInt64LittleEndian(ReadBytes(8));

    public float ReadSingle() => BinaryPrimitives.ReadSingleBigEndian(ReadBytes(4));

    /// <summary>Bytes preceded by their length.</summary>
    public Position ReadPosition() => new(ReadSingleLittleEndian(), ReadSingleLittleEndian(), ReadSingleLittleEndian());

    /// <summary>A list of numbers after its size.</summary>
    public int[] ReadInt32List()
    {
        uint count = ReadCompactUInt();
        // Checked before allocating, since the count comes from the client.
        if (count > Remaining / 4)
            throw new InvalidDataException($"List of {count} numbers in {Remaining} bytes");
        int[] list = new int[count];
        for (int i = 0; i < list.Length; i++)
            list[i] = ReadInt32();
        return list;
    }

    public ReadOnlySpan<byte> ReadOctets() => ReadBytes(ReadCompactUInt());

    public string ReadText() => Encoding.Unicode.GetString(ReadOctets());

    public uint ReadCompactUInt()
    {
        if (!CompactUInt.TryRead(_data, out uint value, out int size))
            throw Truncated();
        _data = _data[size..];
        return value;
    }

    public ReadOnlySpan<byte> ReadBytes(uint count)
    {
        if (count > _data.Length)
            throw Truncated();
        ReadOnlySpan<byte> result = _data[..(int)count];
        _data = _data[(int)count..];
        return result;
    }

    private static InvalidDataException Truncated() => new("The packet is shorter than expected.");
}
