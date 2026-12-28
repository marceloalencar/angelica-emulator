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

// The league of the teams ("LD" in the client), with its list of battles and its rooms.

public sealed record ChangeLeagueBattles(
    int CharacterId, LeagueBattle Battle, int Operation, int Unknown1) : DeclaredPacket(PacketId.ChangeLeagueBattles);

public sealed record LeagueBattle(
    int BattleId, int Status, LeagueTeam First, LeagueTeam Second, int StartsAt, int EndsAt, int Winner, int Unknown1, byte Unknown2);

public sealed record LeagueTeam(
    string Name, long TeamId, int ServerId, int Score, IReadOnlyList<int> CharacterIds, IReadOnlyList<long> SharedIds);

public sealed record LeagueBattles(
    IReadOnlyList<LeagueBattle> Battles, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.LeagueBattles);

public sealed record LeagueTeams(IReadOnlyList<LeagueTeam> Teams, int Unknown1) : DeclaredPacket(PacketId.LeagueTeams);

public sealed record GetLeagueBattle(int CharacterId, int BattleId) : DeclaredPacket(PacketId.GetLeagueBattle);

public sealed record LeagueBattleReady(int CharacterId, int BattleId, int Seconds) : DeclaredPacket(PacketId.LeagueBattleReady);

public sealed record FactionLeagueBattles(
    int Result, int CharacterId, IReadOnlyList<FactionLeagueBattle> Battles) : DeclaredPacket(PacketId.FactionLeagueBattles);

public sealed record FactionLeagueBattle(int BattleId, long FirstFactionId, long SecondFactionId);

public sealed record GetFactionLeagueBattles(int CharacterId) : DeclaredPacket(PacketId.GetFactionLeagueBattles);

public sealed record LeagueRoomReady(
    int CharacterId, int RoomId, int State, IReadOnlyList<int> CharacterIds) : DeclaredPacket(PacketId.LeagueRoomReady);

public sealed record LeagueRoomOperation(
    int CharacterId, int Operation, int RoomId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.LeagueRoomOperation);

public sealed record GetLeagueRooms(int CharacterId, int Unknown1, int Unknown2, int Unknown3) : DeclaredPacket(PacketId.GetLeagueRooms);

public sealed record LeaguePlayerState(int CharacterId, int RoomId, int State, int Unknown1) : DeclaredPacket(PacketId.LeaguePlayerState);

public sealed record LeagueRoomOperationDone(
    int Result, int CharacterId, int Operation, int RoomId, int Unknown1, int Unknown2,
    int Unknown3) : DeclaredPacket(PacketId.LeagueRoomOperationDone);

public sealed record LeagueRoomState(
    int Result, int CharacterId, int Operation, int Unknown1, LeagueRoom Room,
    IReadOnlyDictionary<int, int> Players) : DeclaredPacket(PacketId.LeagueRoomState);

public sealed record LeagueRoom(
    int RoomId, int BattleId, int Status, int Unknown1, int Unknown2, string FirstName, string SecondName, IReadOnlyList<int> FirstPlayers,
    IReadOnlyList<int> SecondPlayers);

public sealed record LeagueRoomPlayers(
    int CharacterId, int RoomId, IReadOnlyList<int> CharacterIds) : DeclaredPacket(PacketId.LeagueRoomPlayers);

public sealed record WatchableLeagueBattles(
    IReadOnlyList<WatchableLeagueBattle> Battles, int Unknown1) : DeclaredPacket(PacketId.WatchableLeagueBattles);

public sealed record WatchableLeagueBattle(
    int BattleId, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, int Unknown7, int Unknown8,
    string FirstName, string SecondName);
