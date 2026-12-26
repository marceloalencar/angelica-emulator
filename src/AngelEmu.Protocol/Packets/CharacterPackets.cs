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
namespace AngelEmu.Protocol.Packets;

/// <summary>
/// The many packets that only have the character they are about: deleting it,
/// or asking for its friends, settings, mail and so on.
/// </summary>
public sealed record CharacterRequest(int CharacterId)
{
    public static CharacterRequest Parse(ReadOnlySpan<byte> body)
    {
        // Most of them have the session id after this.
        return new CharacterRequest(new PacketReader(body).ReadInt32());
    }
}

/// <summary>The result of an action on a character, such as deleting it.</summary>
public sealed record CharacterResult(PacketId Id, int Result, int CharacterId) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
    }
}
