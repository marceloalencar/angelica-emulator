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
using System.Text;

namespace AngelEmu.Protocol.Packets;

/// <param name="PasswordHash">SHA-256 of the password.</param>
public sealed record LoginRequest(string UserName, byte[] PasswordHash)
{
    public static LoginRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        string userName = Encoding.ASCII.GetString(reader.ReadOctets());
        return new LoginRequest(userName, reader.ReadOctets().ToArray());
    }
}

/// <param name="Key">Key for the server to client direction.</param>
public sealed record ClientKeyExchange(byte[] Key)
{
    public static ClientKeyExchange Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        byte[] key = reader.ReadOctets().ToArray();
        reader.ReadByte(); // Unknown
        return new ClientKeyExchange(key);
    }
}

/// <summary>Asks for the next character. The client repeats it until the list ends.</summary>
/// <param name="Slot">The last character received, or -1 at the start.</param>
public sealed record RoleListRequest(uint UserId, int Slot)
{
    public static RoleListRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        uint userId = reader.ReadUInt32();
        reader.ReadInt32(); // Session id?
        return new RoleListRequest(userId, reader.ReadInt32());
    }
}

/// <summary>The player chose a character to enter the world with.</summary>
public sealed record SelectRoleRequest(int CharacterId)
{
    public static SelectRoleRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadByte(); // Unknown
        return new SelectRoleRequest(characterId);
    }
}

public sealed record CreateRoleRequest(uint UserId, CharacterInfo Character)
{
    public static CreateRoleRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        uint userId = reader.ReadUInt32();
        reader.ReadInt32(); // Session id?
        return new CreateRoleRequest(userId, new CharacterInfo(reader.ReadBytes((uint)reader.Remaining)));
    }
}
