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
namespace AngelEmu.Protocol;

/// <summary>A packet whose body has not been interpreted yet.</summary>
public readonly record struct RawPacket(PacketId Id, byte[] Body);

/// <summary>
/// Splits the TCP stream into packets. A single read may hold part of a packet
/// or several of them.
/// </summary>
public sealed class PacketFramer
{
    public const int MaxBodySize = 64 * 1024;

    private byte[] _buffer = new byte[8192];
    private int _count;
    private Rc4? _cipher;

    /// <summary>What arrived after the last packet returned.</summary>
    public ReadOnlySpan<byte> Pending => _buffer.AsSpan(0, _count);

    /// <summary>Decrypts everything after the last packet returned.</summary>
    public void EnableEncryption(Rc4 cipher)
    {
        _cipher = cipher;
        cipher.Transform(_buffer.AsSpan(0, _count));
    }

    public void Append(ReadOnlySpan<byte> data)
    {
        if (_count + data.Length > _buffer.Length)
            Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, _count + data.Length));
        Span<byte> target = _buffer.AsSpan(_count, data.Length);
        data.CopyTo(target);
        _cipher?.Transform(target);
        _count += data.Length;
    }

    /// <returns>False when more data is needed to complete a packet.</returns>
    public bool TryRead(out RawPacket packet)
    {
        packet = default;
        ReadOnlySpan<byte> data = _buffer.AsSpan(0, _count);
        if (!CompactUInt.TryRead(data, out uint id, out int idSize) ||
            !CompactUInt.TryRead(data[idSize..], out uint length, out int lengthSize))
            return false;
        if (length > MaxBodySize)
            throw new InvalidDataException($"Packet 0x{id:X2} is too large: {length} bytes.");

        int start = idSize + lengthSize;
        int end = start + (int)length;
        if (_count < end)
            return false;

        packet = new RawPacket((PacketId)id, data[start..end].ToArray());
        _buffer.AsSpan(end, _count - end).CopyTo(_buffer);
        _count -= end;
        return true;
    }
}
