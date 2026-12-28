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

// The wars of the factions: territories, bases, resource battles, and relations between factions.

public sealed record ChallengeTerritory(
    int CharacterId, short TerritoryId, int FactionId, int Deposit, int Unknown1, int Unknown2,
    byte Unknown3) : DeclaredPacket(PacketId.ChallengeTerritory);

public sealed record ChallengeTerritoryReply(
    short Result, int CharacterId, short TerritoryId, int FactionId, int Deposit, int Unknown1, int Unknown2,
    byte Unknown3) : DeclaredPacket(PacketId.ChallengeTerritoryReply);

public sealed record GetTerritoryChallenges(
    int CharacterId, int FactionId, int RequestId) : DeclaredPacket(PacketId.GetTerritoryChallenges);

public sealed record GetTerritoryChallengesReply(
    int Result, short Status, int MaxDeposit, IReadOnlyList<TerritoryChallenge> Challenges, int Unknown1, int Unknown2,
    IReadOnlyList<TerritoryWish> Wishes) : DeclaredPacket(PacketId.GetTerritoryChallengesReply);

public sealed record TerritoryChallenge(short TerritoryId, int ChallengerId, int Deposit, int Deadline);

public sealed record TerritoryWish(int FactionId, int Unknown1, short TerritoryId, byte Unknown2, byte Unknown3, int Unknown4);

public sealed record EnterTerritoryBattle(int CharacterId, int BattleId, int RequestId) : DeclaredPacket(PacketId.EnterTerritoryBattle);

public sealed record EnterTerritoryBattleReply(short Result, int RequestId) : DeclaredPacket(PacketId.EnterTerritoryBattleReply);

public sealed record GetTerritoryBattleState(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetTerritoryBattleState);

public sealed record GetTerritoryBattleStateReply(
    short Result, byte[] States, int RequestId) : DeclaredPacket(PacketId.GetTerritoryBattleStateReply);

public sealed record WatchTerritoryBattle(
    int CharacterId, int BattleId, int Unknown1, int Unknown2, int Unknown3) : DeclaredPacket(PacketId.WatchTerritoryBattle);

public sealed record WatchTerritoryBattleReply(
    int Result, int CharacterId, int RequestId) : DeclaredPacket(PacketId.WatchTerritoryBattleReply);

public sealed record CreateFactionBase(
    int CharacterId, int FactionId, byte[] Unknown1, byte[] Unknown2, byte[] Unknown3) : DeclaredPacket(PacketId.CreateFactionBase);

public sealed record CreateFactionBaseReply(int Result, FactionBase Base, int RequestId) : DeclaredPacket(PacketId.CreateFactionBaseReply);

public sealed record FactionBase(int FactionId, int Level, string FactionName, int Unknown1, int Unknown2);

public sealed record EnterFactionBase(int CharacterId, int FactionId, int RequestId) : DeclaredPacket(PacketId.EnterFactionBase);

public sealed record GetFactionBases(int CharacterId, int Start) : DeclaredPacket(PacketId.GetFactionBases);

public sealed record GetFactionBasesReply(
    int Result, int End, IReadOnlyList<FactionBase> Bases, int RequestId) : DeclaredPacket(PacketId.GetFactionBasesReply);

public sealed record ChallengeFactionBase(
    int CharacterId, int FactionId, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.ChallengeFactionBase);

public sealed record ChallengeFactionBaseReply(int Result, int RequestId) : DeclaredPacket(PacketId.ChallengeFactionBaseReply);

public sealed record GetFactionBaseBattles(int CharacterId) : DeclaredPacket(PacketId.GetFactionBaseBattles);

public sealed record GetFactionBaseBattlesReply(
    int Status, IReadOnlyList<FactionBaseBattle> Battles, int RequestId) : DeclaredPacket(PacketId.GetFactionBaseBattlesReply);

public sealed record FactionBaseBattle(int DefenderId, int AttackerId);

public sealed record GetFactionBase(int CharacterId, int FactionId) : DeclaredPacket(PacketId.GetFactionBase);

public sealed record GetFactionBaseReply(int Result, FactionBase Base, int RequestId) : DeclaredPacket(PacketId.GetFactionBaseReply);

public sealed record ResourceBattlePlayerState(
    int CharacterId, int Unknown1, short Unknown2, short Unknown3, byte Unknown4) : DeclaredPacket(PacketId.ResourceBattlePlayerState);

public sealed record GetResourceBattleRecords(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetResourceBattleRecords);

public sealed record GetResourceBattleRecordsReply(
    int Result, IReadOnlyList<ResourceBattleRecord> Records, int RequestId) : DeclaredPacket(PacketId.GetResourceBattleRecordsReply);

public sealed record ResourceBattleRecord(int FactionId, short Unknown1, short Unknown2, short Unknown3, int Unknown4);

public sealed record ResourceBattleEvent(
    byte Event, int CharacterId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.ResourceBattleEvent);

public sealed record UnlockFactionBase(
    int CharacterId, int FactionId, byte[] Unknown1, byte[] Unknown2) : DeclaredPacket(PacketId.UnlockFactionBase);

public sealed record UnlockFactionBaseReply(int Result, int CharacterId, int RequestId) : DeclaredPacket(PacketId.UnlockFactionBaseReply);

public sealed record FactionApplicationReply(
    int Result, int ApplicantId, int FactionId, int RequestId) : DeclaredPacket(PacketId.FactionApplicationReply);

public sealed record FactionBroadcastReply(
    int Result, int CharacterId, int RequestId, string Notice) : DeclaredPacket(PacketId.FactionBroadcastReply);

public sealed record FactionDowngraded(int Result, int CharacterId, int RequestId) : DeclaredPacket(PacketId.FactionDowngraded);

public sealed record AllianceApplicationReply(int Result, int FactionId, int RequestId) : DeclaredPacket(PacketId.AllianceApplicationReply);

public sealed record AllianceAnswerReply(
    int Result, int FactionId, bool IsAccepted, int RequestId) : DeclaredPacket(PacketId.AllianceAnswerReply);

public sealed record HostilityApplicationReply(
    int Result, int FactionId, int RequestId) : DeclaredPacket(PacketId.HostilityApplicationReply);

public sealed record HostilityAnswerReply(
    int Result, int FactionId, bool IsAccepted, int RequestId) : DeclaredPacket(PacketId.HostilityAnswerReply);

public sealed record EndRelationReply(int Result, int FactionId, bool IsForced, int RequestId) : DeclaredPacket(PacketId.EndRelationReply);

public sealed record EndRelationAnswerReply(
    int Result, int FactionId, bool IsAccepted, int RequestId) : DeclaredPacket(PacketId.EndRelationAnswerReply);

public sealed record FactionRelationAsked(int FactionId, int Kind, int EndsAt) : DeclaredPacket(PacketId.FactionRelationAsked);

public sealed record FactionRelationAnswered(
    int FactionId, bool IsAccepted, int Kind, int EndsAt) : DeclaredPacket(PacketId.FactionRelationAnswered);

public sealed record FactionLeavingAnnounce(
    int FactionId, byte Kind, int CharacterId, int Time, int Unknown1, int RequestId) : DeclaredPacket(PacketId.FactionLeavingAnnounce);

public sealed record FactionRenamed(int Result, int FactionId, string Name, int RequestId) : DeclaredPacket(PacketId.FactionRenamed);

public sealed record AllianceChat(
    byte Channel, byte Emotion, int CharacterId, string CharacterName, string Text, byte[] Data) : DeclaredPacket(PacketId.AllianceChat);
