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

// The arena: teams, their matches and rankings. The players and teams have ids with 8 bytes, unique between servers.

public sealed record ArenaAnnounce(
    int Result, int CharacterId, int Kind, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.ArenaAnnounce);

public sealed record CreateArenaTeam(
    int CharacterId, int RequestId, int TeamType, int ItemId, int Slot, int Count, int Unknown1, string Name,
    byte[] Data) : DeclaredPacket(PacketId.CreateArenaTeam);

public sealed record InviteToArenaTeamRequest(
    int CharacterId, int RequestId, int TeamType, int InvitedId) : DeclaredPacket(PacketId.InviteToArenaTeamRequest);

public sealed record InviteToArenaTeam(
    int Result, int CharacterId, int InvitedId, int TeamType, int Unknown1, string TeamName) : DeclaredPacket(PacketId.InviteToArenaTeam);

public sealed record LeaveArenaTeam(int CharacterId, int RequestId, int TeamType) : DeclaredPacket(PacketId.LeaveArenaTeam);

public sealed record ExpelFromArenaTeam(
    int CharacterId, int RequestId, int TeamType, int ExpelledId) : DeclaredPacket(PacketId.ExpelFromArenaTeam);

public sealed record PassArenaTeamCaptain(
    int CharacterId, int RequestId, int TeamType, int NewCaptainId) : DeclaredPacket(PacketId.PassArenaTeamCaptain);

public sealed record FindArenaMatch(
    int CharacterId, int TeamType, IReadOnlyList<int> CharacterIds, int Unknown1) : DeclaredPacket(PacketId.FindArenaMatch);

public sealed record ArenaBattleAnnounce(
    int Result, int CharacterId, int BattleId, byte[] Data) : DeclaredPacket(PacketId.ArenaBattleAnnounce);

public sealed record ArenaTeamAnnounce(
    int Result, int CharacterId, int Kind, ArenaTeamState Team, IReadOnlyList<ArenaPlayerState> Players,
    byte[] Data) : DeclaredPacket(PacketId.ArenaTeamAnnounce);

public sealed record ArenaTeamState(ArenaTeam Team);

public sealed record ArenaTeam(
    long TeamId, long CaptainId, byte TeamType, int CreatedAt, string Name, IReadOnlyList<ArenaTeamMember> Members,
    IReadOnlyList<long> ApplicantIds, int Score, int Wins, int Battles, int Unknown1, int Unknown2,
    IReadOnlyList<ArenaBattleRecord> Records, byte Unknown3, short Unknown4);

public sealed record ArenaTeamMember(long PlayerId, short Unknown1);

public sealed record ArenaBattleRecord(
    byte Season, int Score, int Wins, int Battles, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5);

public sealed record ArenaPlayerState(ArenaPlayer Player);

public sealed record ArenaPlayer(
    long PlayerId, long TeamId, byte Class, int Score, int Wins, int Battles, int Unknown1, int Unknown2, int Unknown3,
    IReadOnlyList<ArenaBattleRecord> Records, byte Unknown4, short Unknown5);

public sealed record ArenaPlayersAnnounce(
    int Result, int CharacterId, IReadOnlyList<ArenaPlayerState> Players, int Kind,
    byte[] Data) : DeclaredPacket(PacketId.ArenaPlayersAnnounce);

public sealed record ArenaTeamsAnnounce(
    int Result, int CharacterId, IReadOnlyList<ArenaTeamState> Teams, IReadOnlyList<ArenaPlayerState> Players, int Kind,
    byte[] Data) : DeclaredPacket(PacketId.ArenaTeamsAnnounce);

public sealed record TakeArenaMoney(int CharacterId, int TeamType, int RequestId) : DeclaredPacket(PacketId.TakeArenaMoney);

public sealed record ArenaMatchCanceled(
    int Result, int CharacterId, int TeamType, int CanceledBy) : DeclaredPacket(PacketId.ArenaMatchCanceled);

public sealed record GetArenaPlayerRanking(int CharacterId, int RequestId, byte TeamType) : DeclaredPacket(PacketId.GetArenaPlayerRanking);

public sealed record GetArenaPlayerRankingReply(
    int Result, int CharacterId, int Unknown1, IReadOnlyList<RankedArenaPlayer> Players,
    byte TeamType) : DeclaredPacket(PacketId.GetArenaPlayerRankingReply);

public sealed record RankedArenaPlayer(
    long PlayerId, long TeamId, int Rank, int Score, byte Class, int Wins, int Battles, byte Unknown1, string Name);

public sealed record GetArenaTeamRanking(int CharacterId, int RequestId, byte TeamType) : DeclaredPacket(PacketId.GetArenaTeamRanking);

public sealed record GetArenaTeamRankingReply(
    int Result, int CharacterId, int Unknown1, byte TeamType,
    IReadOnlyList<RankedArenaTeam> Teams) : DeclaredPacket(PacketId.GetArenaTeamRankingReply);

public sealed record RankedArenaTeam(
    long TeamId, long CaptainId, byte TeamType, int Rank, byte Unknown1, string Name, IReadOnlyList<long> MemberIds, int Score, int Wins,
    byte Unknown2);

public sealed record GetRankedArenaTeam(int CharacterId, long TeamId, byte TeamType) : DeclaredPacket(PacketId.GetRankedArenaTeam);

public sealed record GetRankedArenaTeamReply(
    int Result, int CharacterId, long TeamId, IReadOnlyList<RankedArenaPlayer> Players,
    byte TeamType) : DeclaredPacket(PacketId.GetRankedArenaTeamReply);

public sealed record GetArenaPlayer(int CharacterId, int PlayerId) : DeclaredPacket(PacketId.GetArenaPlayer);

public sealed record GetArenaPlayerReply(
    int Result, int CharacterId, IReadOnlyList<ArenaTeam> Teams,
    IReadOnlyList<ArenaPlayer> Players) : DeclaredPacket(PacketId.GetArenaPlayerReply);

public sealed record ArenaMembersOnline(
    int Result, int CharacterId, IReadOnlyList<ArenaMemberOnline> Members) : DeclaredPacket(PacketId.ArenaMembersOnline);

public sealed record ArenaMemberOnline(long PlayerId, bool IsOnline);

public sealed record CancelArenaMatch(int CharacterId, int TeamType, int RequestId) : DeclaredPacket(PacketId.CancelArenaMatch);
