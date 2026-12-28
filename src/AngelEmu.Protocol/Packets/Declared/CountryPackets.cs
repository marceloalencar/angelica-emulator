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

// The war of the countries, the election of the king, and the servers that players of other servers share.

public sealed record MoveInCountryWar(int CharacterId, int DestinationId, int RequestId) : DeclaredPacket(PacketId.MoveInCountryWar);

public sealed record MoveInCountryWarReply(
    int Result, int CharacterId, int DestinationId, int Seconds) : DeclaredPacket(PacketId.MoveInCountryWarReply);

public sealed record CountryWarPlayerPlace(
    int CharacterId, int Unknown1, int PlaceId, int Unknown2) : DeclaredPacket(PacketId.CountryWarPlayerPlace);

public sealed record GetCountryMap(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCountryMap);

public sealed record GetCountryMapReply(
    int Result, IReadOnlyList<CountryDomain> Domains, IReadOnlyList<int> CountryPoints,
    int RequestId) : DeclaredPacket(PacketId.GetCountryMapReply);

public sealed record CountryDomain(int Id, byte Owner, byte Challenger, byte Unknown1, byte Status, int Time, IReadOnlyList<int> Players);

public sealed record GetCountryWarPlace(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCountryWarPlace);

public sealed record GetCountryWarSettings(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCountryWarSettings);

public sealed record GetCountryWarSettingsReply(
    int Result, int Unknown1, int Unknown2, byte Unknown3, byte Unknown4, int Unknown5,
    int RequestId) : DeclaredPacket(PacketId.GetCountryWarSettingsReply);

public sealed record GetCountryWarScores(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCountryWarScores);

public sealed record GetCountryWarScoresReply(
    int Result, IReadOnlyList<int> Scores, int RequestId) : DeclaredPacket(PacketId.GetCountryWarScoresReply);

public sealed record CountryBattleReady(
    int CharacterId, int BattleId, int Seconds, int Unknown1) : DeclaredPacket(PacketId.CountryBattleReady);

public sealed record EnterCountryBattle(int CharacterId, int BattleId) : DeclaredPacket(PacketId.EnterCountryBattle);

public sealed record CountryWarResult(
    int Result, IReadOnlyList<int> Scores, IReadOnlyList<int> Bonuses, int RequestId) : DeclaredPacket(PacketId.CountryWarResult);

public sealed record ReturnToCapital(int CharacterId) : DeclaredPacket(PacketId.ReturnToCapital);

public sealed record CountryBattleEnded(
    int CharacterId, int DomainId, int Result, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.CountryBattleEnded);

public sealed record SetAttackTarget(int CharacterId, int DomainId, byte Kind) : DeclaredPacket(PacketId.SetAttackTarget);

public sealed record SetAttackTargetReply(
    int Result, int DomainId, byte Kind, int CommandPoints, int RequestId) : DeclaredPacket(PacketId.SetAttackTargetReply);

public sealed record SetCountryBattleLimits(
    int CharacterId, int DomainId, byte Unknown1,
    IReadOnlyList<CountryBattleLimit> Limits) : DeclaredPacket(PacketId.SetCountryBattleLimits);

public sealed record CountryBattleLimit(byte Kind, int Maximum);

public sealed record GetCountryBattleLimits(int CharacterId, int DomainId) : DeclaredPacket(PacketId.GetCountryBattleLimits);

public sealed record GetCountryBattleLimitsReply(
    int Result, int DomainId, IReadOnlyList<CountryBattleLimit> Limits,
    int RequestId) : DeclaredPacket(PacketId.GetCountryBattleLimitsReply);

public sealed record GetCommandPoints(int CharacterId) : DeclaredPacket(PacketId.GetCommandPoints);

public sealed record GetCommandPointsReply(int Result, int Points) : DeclaredPacket(PacketId.GetCommandPointsReply);

public sealed record GetSharedServerSettings(int CharacterId, IReadOnlyList<int> Ids) : DeclaredPacket(PacketId.GetSharedServerSettings);

public sealed record GetSharedServerSettingsReply(
    IReadOnlyList<NumberedData> Settings, int RequestId) : DeclaredPacket(PacketId.GetSharedServerSettingsReply);

public sealed record NumberedData(int Id, byte[] Data);

public sealed record GetKingElection(int CharacterId) : DeclaredPacket(PacketId.GetKingElection);

public sealed record GetKingElectionReply(
    int Status, ElectedKing King, IReadOnlyList<KingCandidate> Candidates, int RequestId) : DeclaredPacket(PacketId.GetKingElectionReply);

public sealed record ElectedKing(int CharacterId, int Country, int StartsAt, int EndsAt, int Unknown1);

public sealed record KingCandidate(int Number, int CharacterId, int Deposit, int Unknown1, int Votes, int Unknown2, int Unknown3);

public sealed record ApplyForKing(int CharacterId, int ItemId, int Deposit, byte[] Data) : DeclaredPacket(PacketId.ApplyForKing);

public sealed record ApplyForKingReply(int Result, int RequestId) : DeclaredPacket(PacketId.ApplyForKingReply);

public sealed record VoteForKing(
    int CharacterId, int CandidateId, int ItemId, int Slot, int Count, byte[] Data) : DeclaredPacket(PacketId.VoteForKing);

public sealed record VoteForKingReply(int Result, int RequestId) : DeclaredPacket(PacketId.VoteForKingReply);

public sealed record JoinTankBattleReply(int Result, int CharacterId, int BattleId) : DeclaredPacket(PacketId.JoinTankBattleReply);

public sealed record GetTankBattleRanking(int CharacterId, int Model) : DeclaredPacket(PacketId.GetTankBattleRanking);

public sealed record GetTankBattleRankingReply(
    int Result, int CharacterId, int Model, TankBattleScore Own,
    IReadOnlyList<TankBattleScore> Best) : DeclaredPacket(PacketId.GetTankBattleRankingReply);

public sealed record TankBattleScore(int CharacterId, int Class, int Rank, int Score, int Unknown1);
