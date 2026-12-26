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
/// Variable length integer, big endian. The high bits of the first byte give
/// the size: 0xxxxxxx = 1 byte, 10xxxxxx = 2, 110xxxxx = 4, 111xxxxx = 1 + 4.
/// </summary>
public static class CompactUInt
{
    /// <returns>False when the data ends before the value does.</returns>
    public static bool TryRead(ReadOnlySpan<byte> data, out uint value, out int size)
    {
        value = 0;
        size = 0;
        if (data.IsEmpty)
            return false;

        byte first = data[0];
        int needed = first < 0x80 ? 1 : first < 0xC0 ? 2 : first < 0xE0 ? 4 : 5;
        if (data.Length < needed)
            return false;

        value = needed switch { 1 => first, 2 => first & 0x3Fu, 4 => first & 0x1Fu, _ => 0 };
        for (int i = 1; i < needed; i++)
            value = value << 8 | data[i];
        size = needed;
        return true;
    }
}
