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

/// <summary>
/// Undoes <see cref="MppcCompressor"/>. The client does it with the server's packets,
/// and its data files are compressed in the same way.
/// </summary>
public sealed class MppcDecompressor
{
    private const int MaxLength = 0x10000;

    private readonly List<byte> _history = [];
    private byte[] _data = [];
    private int _bit;
    private bool _isIncomplete;

    /// <exception cref="InvalidDataException">The data is damaged or not compressed.</exception>
    public byte[] Decompress(byte[] data)
    {
        _data = data;
        _bit = 0;
        _isIncomplete = false;
        int start = _history.Count;
        while (_bit + 8 <= data.Length * 8) // Fewer bits only fill the last byte
            ReadNext();
        return _isIncomplete ? throw new InvalidDataException("The compressed data is incomplete") : [.. _history[start..]];
    }

    /// <summary>For data that comes in parts, which may end anywhere. What is still incomplete waits for the next call.</summary>
    /// <exception cref="InvalidDataException">The data is damaged or not compressed.</exception>
    public byte[] DecompressPart(byte[] part)
    {
        _data = [.. _data[(_bit >> 3)..], .. part];
        _bit &= 7;
        int start = _history.Count;
        while (_bit < _data.Length * 8)
        {
            int next = _bit;
            _isIncomplete = false;
            ReadNext();
            if (_isIncomplete)
            {
                _bit = next;
                break;
            }
        }
        return [.. _history[start..]];
    }

    /// <summary>Does nothing besides reading when there are bits missing.</summary>
    private void ReadNext()
    {
        if (Read(1) == 0)
            Add((byte)Read(7));
        else if (Read(1) == 0)
            Add((byte)(0x80 | Read(7)));
        else
            ReadMatch();
    }

    private void Add(byte value)
    {
        if (!_isIncomplete)
            _history.Add(value);
    }

    private void ReadMatch()
    {
        int offset = Read(1) == 0 ? Read(13) + 0x140 : Read(1) == 0 ? Read(8) + 0x40 : Read(6);
        if (_isIncomplete)
            return;
        if (offset == 0)
        {
            _bit = _bit + 7 & ~7; // End of block
            return;
        }

        int bits = 1;
        while (Read(1) == 1 && bits < 16)
            bits++;
        int length = bits == 1 ? 3 : (1 << bits) + Read(bits);
        if (_isIncomplete)
            return;
        if (offset > _history.Count || length > MaxLength)
            throw new InvalidDataException("Invalid compressed data");
        for (int i = 0; i < length; i++)
            _history.Add(_history[^offset]);
    }

    private int Read(int count)
    {
        int value = 0;
        if (_bit + count > _data.Length * 8)
        {
            _isIncomplete = true;
            _bit = _data.Length * 8;
            return 0;
        }

        for (; count > 0; count--, _bit++)
            value = value << 1 | _data[_bit >> 3] >> 7 - (_bit & 7) & 1;
        return value;
    }
}
