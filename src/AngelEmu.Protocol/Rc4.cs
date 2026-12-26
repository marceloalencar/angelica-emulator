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

/// <summary>RC4 stream cipher. Encrypting and decrypting are the same operation.</summary>
public sealed class Rc4
{
    private readonly byte[] _state = new byte[256];
    private int _x;
    private int _y;

    public Rc4(ReadOnlySpan<byte> key)
    {
        for (int i = 0; i < 256; i++)
            _state[i] = (byte)i;

        int j = 0;
        for (int i = 0; i < 256; i++)
        {
            j = (j + key[i % key.Length] + _state[i]) & 255;
            (_state[i], _state[j]) = (_state[j], _state[i]);
        }
    }

    /// <summary>Transforms the data in place and advances the stream.</summary>
    public void Transform(Span<byte> data)
    {
        for (int i = 0; i < data.Length; i++)
        {
            _x = (_x + 1) & 255;
            _y = (_y + _state[_x]) & 255;
            (_state[_x], _state[_y]) = (_state[_y], _state[_x]);
            data[i] ^= _state[(_state[_x] + _state[_y]) & 255];
        }
    }
}
