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

// The league of the factions, between servers ("MN" in the client).

public sealed record JoinLeagueReply(int Result, byte Unknown1, int RequestId) : DeclaredPacket(PacketId.JoinLeagueReply);

public sealed record GetLeagueDomains(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetLeagueDomains);

public sealed record GetLeagueDomainsReply(
    int Result, IReadOnlyList<LeagueDomain> Domains, IReadOnlyList<LeagueApplication> Applications,
    int RequestId) : DeclaredPacket(PacketId.GetLeagueDomainsReply);

public sealed record LeagueDomain(
    int Id, byte Status, long OwnerId, string OwnerName, int OwnerServerId, byte[] Unknown1, int Unknown2, int Unknown3, long AttackerId,
    int AttackerServerId, string AttackerName, int Unknown4, long DefenderId, int DefenderServerId, string DefenderName, int Unknown5);

public sealed record LeagueApplication(int DomainId, byte Status);

public sealed record GetLastLeagueBattle(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetLastLeagueBattle);

public sealed record GetLastLeagueBattleReply(
    int Result, int CharacterId, byte Unknown1, int DomainId) : DeclaredPacket(PacketId.GetLastLeagueBattleReply);

public sealed record GetLeagueFactionSummary(
    int CharacterId, int FactionId, int ServerId, int RequestId) : DeclaredPacket(PacketId.GetLeagueFactionSummary);

public sealed record GetLeagueFactionSummaryReply(
    int Result, int FactionId, int ServerId, LeagueFactionSummary Faction,
    int RequestId) : DeclaredPacket(PacketId.GetLeagueFactionSummaryReply);

public sealed record LeagueFactionSummary(int Rank, string Name, string MasterName, int ServerId, int Points);

public sealed record GetLeagueRanking(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetLeagueRanking);

public sealed record GetLeagueRankingReply(
    int Result, IReadOnlyList<LeagueFactionSummary> Factions, int RequestId) : DeclaredPacket(PacketId.GetLeagueRankingReply);

public sealed record GetLeagueFaction(int CharacterId, long FactionId) : DeclaredPacket(PacketId.GetLeagueFaction);

public sealed record GetLeagueFactionReply(
    int Result, LeagueFaction Faction, int RequestId) : DeclaredPacket(PacketId.GetLeagueFactionReply);

public sealed record LeagueFaction(
    long FactionId, int ServerId, string Name, string MasterName, int Points, byte[] Domains, int Unknown1, int Unknown2, int Unknown3,
    int Unknown4, int Unknown5, int Unknown6, int Unknown7);

public sealed record LeagueBattleEntered(int CharacterId, long FactionId, int DomainId) : DeclaredPacket(PacketId.LeagueBattleEntered);
