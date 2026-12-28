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

// Rooms for battles between players of any server.

public sealed record CreateSharedRoom(
    int CharacterId, int Unknown1, string Name, [Secret] string Password, byte Kind, byte Unknown2) : DeclaredPacket(PacketId.CreateSharedRoom);

public sealed record SharedRoomReply(int Result, int CharacterId, int Operation, int RoomId) : DeclaredPacket(PacketId.SharedRoomReply);

public sealed record GetSharedRooms(int CharacterId, int Page, byte Kind) : DeclaredPacket(PacketId.GetSharedRooms);

public sealed record GetSharedRoomsReply(
    IReadOnlyList<SharedRoomSummary> Rooms, int CharacterId, int Page, int Total) : DeclaredPacket(PacketId.GetSharedRoomsReply);

public sealed record SharedRoomSummary(
    int RoomId, byte Kind, byte Players, byte Capacity, byte Status, SharedRoomMember Owner, string Name, bool HasPassword);

public sealed record SharedRoomMember(int CharacterId, int ServerId);

public sealed record JoinSharedRoom(
    int CharacterId, int ServerId, int RoomId, [Secret] string Password, byte Unknown1) : DeclaredPacket(PacketId.JoinSharedRoom);

public sealed record LeaveSharedRoom(int CharacterId, int ServerId, int RoomId, int Unknown1) : DeclaredPacket(PacketId.LeaveSharedRoom);

public sealed record RenameSharedRoom(int CharacterId, int ServerId, int RoomId, string Name) : DeclaredPacket(PacketId.RenameSharedRoom);

public sealed record SetSharedRoomPassword(
    int CharacterId, int ServerId, int RoomId, [Secret] string Password) : DeclaredPacket(PacketId.SetSharedRoomPassword);

public sealed record SharedRoomState(SharedRoom Room, int CharacterId) : DeclaredPacket(PacketId.SharedRoomState);

public sealed record SharedRoom(
    int RoomId, int Unknown1, IReadOnlyList<SharedRoomTeam> Teams, SharedRoomMember Owner, string Name, byte Kind, byte Status,
    byte Capacity, byte Unknown2);

public sealed record SharedRoomTeam(IReadOnlyList<SharedRoomMember> Members);

public sealed record StartSharedRoom(int CharacterId, int ServerId, int RoomId) : DeclaredPacket(PacketId.StartSharedRoom);

public sealed record ChangeSharedRoomTeam(
    int CharacterId, int ServerId, int RoomId, int MemberId, int Team) : DeclaredPacket(PacketId.ChangeSharedRoomTeam);

public sealed record ExpelFromSharedRoom(
    int CharacterId, int ServerId, int RoomId, int MemberId, int MemberServerId) : DeclaredPacket(PacketId.ExpelFromSharedRoom);

public sealed record DismissSharedRoom(int CharacterId, int ServerId, int RoomId) : DeclaredPacket(PacketId.DismissSharedRoom);

public sealed record SharedRoomLeft(byte Reason, int CharacterId) : DeclaredPacket(PacketId.SharedRoomLeft);

public sealed record SharedRoomBattleReady(int CharacterId) : DeclaredPacket(PacketId.SharedRoomBattleReady);

public sealed record EnterSharedRoomBattle(
    int CharacterId, int ServerId, int RoomId, bool IsAccepted) : DeclaredPacket(PacketId.EnterSharedRoomBattle);

public sealed record SetSharedRoomBalance(
    int CharacterId, int ServerId, int RoomId, bool IsBalanced) : DeclaredPacket(PacketId.SetSharedRoomBalance);
