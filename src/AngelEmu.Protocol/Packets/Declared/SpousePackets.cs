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

// The married characters.

public sealed record SpouseCheckIn(int CharacterId) : DeclaredPacket(PacketId.SpouseCheckIn);

public sealed record SpouseAnnounce(
    int Result, int CharacterId, int Kind, Marriage Marriage, byte[] Data) : DeclaredPacket(PacketId.SpouseAnnounce);

public sealed record Marriage(
    int CharacterId, int SpouseId, int MarriedAt, int Affection, int Unknown1, int Unknown2, short Unknown3, short Unknown4, int Unknown5,
    int Unknown6, int Unknown7, Divorce Divorce, int Unknown8, int Unknown9, int Unknown10);

public sealed record Divorce(int AskedBy, int EndsAt);

public sealed record ConfirmDivorce(int CharacterId) : DeclaredPacket(PacketId.ConfirmDivorce);

public sealed record CancelDivorce(int CharacterId) : DeclaredPacket(PacketId.CancelDivorce);

public sealed record GetSpouseLastLogin(int CharacterId, int SpouseId) : DeclaredPacket(PacketId.GetSpouseLastLogin);

public sealed record GetSpouseLastLoginReply(
    int Result, int CharacterId, int SpouseId, int Time) : DeclaredPacket(PacketId.GetSpouseLastLoginReply);

public sealed record SpouseError(int Result, int CharacterId, int Unknown1) : DeclaredPacket(PacketId.SpouseError);
