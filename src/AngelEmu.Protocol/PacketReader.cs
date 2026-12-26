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

    public int ReadInt32() => BinaryPrimitives.ReadInt32BigEndian(ReadBytes(4));

    public uint ReadUInt32() => BinaryPrimitives.ReadUInt32BigEndian(ReadBytes(4));

    /// <summary>Bytes preceded by their length.</summary>
    public ReadOnlySpan<byte> ReadOctets() => ReadBytes(ReadCompactUInt());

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
