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
using System.Security.Cryptography;
using System.Text;

namespace AngelEmu.Protocol;

public static class SessionKeys
{
    /// <summary>RC4 key for one direction, from the key its receiver sent.</summary>
    public static byte[] Derive(string userName, ReadOnlySpan<byte> passwordHash, ReadOnlySpan<byte> exchangedKey)
    {
        byte[] data = [.. passwordHash, .. exchangedKey];
        return HMACMD5.HashData(Encoding.ASCII.GetBytes(userName), data);
    }
}
