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
using System.Numerics;

namespace AngelEmu.Protocol;

/// <summary>
/// MPPC compressor for the server to client stream. It keeps an 8 KiB history
/// shared with the client, so there must be one instance per connection.
/// </summary>
public sealed class MppcCompressor
{
    private const int HistorySize = 0x2000;

    private readonly byte[] _history = new byte[HistorySize];
    private readonly ushort[] _lastSeen = new ushort[HistorySize];
    private int _position;

    public byte[] Compress(ReadOnlySpan<byte> input)
    {
        if (input.IsEmpty)
            return [];

        // Worst case: 9 bits per byte, plus the end marker of each block and
        // the slack needed because BitWriter always stores 4 bytes.
        int blocks = input.Length / HistorySize + 2;
        BitWriter output = new(input.Length * 9 / 8 + blocks * 3 + 4);

        while (input.Length >= HistorySize - _position)
        {
            int size = HistorySize - _position;
            input[..size].CopyTo(_history.AsSpan(_position));
            CompressBlock(output, size);
            _position = 0;
            input = input[size..];
        }
        input.CopyTo(_history.AsSpan(_position));
        CompressBlock(output, input.Length);
        return output.ToArray();
    }

    // Compresses the bytes already copied to the history at _position.
    private void CompressBlock(BitWriter output, int size)
    {
        int end = _position + size;
        while (end - _position > 2)
        {
            int match = FindCandidate(_position);
            int length = match < _position ? MatchLength(match, _position, end) : 0;
            if (length >= 3)
            {
                WriteOffset(output, _position - match);
                WriteLength(output, length);
                _position += length;
            }
            else
            {
                WriteLiteral(output, _history[_position++]);
            }
        }
        while (_position < end)
            WriteLiteral(output, _history[_position++]);

        // End of block. The client only accepts something when at least 8 more bits follow
        // it, so without this the end of each packet would wait for the next one.
        WriteOffset(output, 0);
        output.PadToByte();
    }

    // Last position where the same three bytes were probably seen.
    private int FindCandidate(int position)
    {
        int key = _history[position + 2] ^ 16 * (_history[position + 1] ^ 16 * _history[position]);
        int slot = (0x9E5F * key >> 4) & (HistorySize - 1);
        int candidate = _lastSeen[slot];
        _lastSeen[slot] = (ushort)position;
        return candidate;
    }

    private int MatchLength(int match, int position, int end)
    {
        int length = 0;
        while (position + length < end && _history[match + length] == _history[position + length])
            length++;
        return length;
    }

    private static void WriteLiteral(BitWriter output, byte value)
    {
        if (value < 0x80)
            output.Write(value, 8);
        else
            output.Write(0x100 | value & 0x7F, 9);
    }

    private static void WriteOffset(BitWriter output, int offset)
    {
        if (offset < 0x40)
            output.Write(0x3C0 | offset, 10);
        else if (offset < 0x140)
            output.Write(0xE00 | offset - 0x40, 12);
        else
            output.Write(0xC000 | offset - 0x140, 16);
    }

    private static void WriteLength(BitWriter output, int length)
    {
        if (length == 3)
        {
            output.Write(0, 1);
            return;
        }
        int bits = BitOperations.Log2((uint)length);
        int prefix = (1 << bits - 1) - 1;
        output.Write(prefix << bits + 1 | length & (1 << bits) - 1, bits * 2);
    }

    private sealed class BitWriter(int capacity)
    {
        private readonly byte[] _buffer = new byte[capacity];
        private int _bits;

        public void Write(int value, int count)
        {
            Span<byte> target = _buffer.AsSpan(_bits >> 3);
            uint shifted = (uint)value << 32 - count - (_bits & 7);
            BinaryPrimitives.WriteUInt32BigEndian(target, shifted | (uint)target[0] << 24);
            _bits += count;
        }

        public void PadToByte() => _bits = _bits + 7 & ~7;

        public byte[] ToArray() => _buffer[..(_bits >> 3)];
    }
}
