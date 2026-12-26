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
namespace AngelEmu.Tests;

/// <summary>The client's side of the compression, to check the server's.</summary>
internal sealed class MppcDecompressor
{
    private readonly List<byte> _history = [];
    private byte[] _data = [];
    private int _bit;

    public byte[] Decompress(byte[] data)
    {
        _data = data;
        _bit = 0;
        int start = _history.Count;
        while (_bit < data.Length * 8)
        {
            if (Read(1) == 0)
                _history.Add((byte)Read(7));
            else if (Read(1) == 0)
                _history.Add((byte)(0x80 | Read(7)));
            else
                ReadMatch();
        }
        return [.. _history[start..]];
    }

    private void ReadMatch()
    {
        int offset = Read(1) == 0 ? Read(13) + 0x140 : Read(1) == 0 ? Read(8) + 0x40 : Read(6);
        if (offset == 0)
        {
            _bit = _bit + 7 & ~7; // End of block
            return;
        }

        int bits = 1;
        while (Read(1) == 1)
            bits++;
        int length = bits == 1 ? 3 : (1 << bits) + Read(bits);
        for (int i = 0; i < length; i++)
            _history.Add(_history[^offset]);
    }

    private int Read(int count)
    {
        int value = 0;
        for (; count > 0; count--, _bit++)
            value = value << 1 | _data[_bit >> 3] >> 7 - (_bit & 7) & 1;
        return value;
    }
}
