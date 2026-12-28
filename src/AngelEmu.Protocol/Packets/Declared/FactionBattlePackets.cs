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

// Battles for the faction's fields, alone or between servers, and searching for a faction.

public sealed record GetStatue(int CharacterId, int StatueId) : DeclaredPacket(PacketId.GetStatue);

public sealed record GetStatueReply(int Result, int CharacterId, Statue Statue) : DeclaredPacket(PacketId.GetStatueReply);

public sealed record Statue(
    int StatueId, int CharacterId, byte Gender, int Class, int Level, int Unknown1, int Unknown2, int Unknown3, string Name,
    byte[] Appearance, byte[] Equipment, byte[] Unknown4, int Unknown5);

public sealed record DeclareFieldBattle(
    int Result, int FactionId, int FieldId, byte Unknown1, short Unknown2, byte Unknown3, byte Unknown4, byte Unknown5, short Unknown6,
    string FactionName, string TargetName) : DeclaredPacket(PacketId.DeclareFieldBattle);

public sealed record FieldBattleOpponent(
    int Result, int FactionId, byte Unknown1, int BattleId, int Unknown2, byte Unknown3,
    string OpponentName) : DeclaredPacket(PacketId.FieldBattleOpponent);

public sealed record InviteToFieldBattle(
    int CharacterId, int FactionId, int BattleId, IReadOnlyList<int> InvitedIds) : DeclaredPacket(PacketId.InviteToFieldBattle);

public sealed record AnswerFieldBattleInvitation(
    int CharacterId, int FactionId, int BattleId, int InvitedBy, int Answer) : DeclaredPacket(PacketId.AnswerFieldBattleInvitation);

public sealed record GetFieldBattles(int CharacterId, int FactionId) : DeclaredPacket(PacketId.GetFieldBattles);

public sealed record GetFieldBattlesReply(
    int Result, int CharacterId, FieldBattles Battles,
    IReadOnlyList<FieldBattleInvitation> Invitations) : DeclaredPacket(PacketId.GetFieldBattlesReply);

public sealed record FieldBattles(
    int FactionId, IReadOnlyDictionary<uint, FieldBattle> Fields, IReadOnlyList<FieldBattleRecord> History, int Unknown1, int Unknown2);

public sealed record FieldBattle(
    int BattleId, int FieldId, int AttackerId, int DefenderId, int StartsAt, int EndsAt, byte Status, short Unknown1, string OpponentName,
    IReadOnlyList<FieldBattleAlly> Allies, int Unknown2, int Unknown3);

public sealed record FieldBattleAlly(int FactionId, byte Unknown1, int Unknown2, int Unknown3);

public sealed record FieldBattleRecord(int Time, int FieldId, byte Result, short Unknown1, string OpponentName, int Unknown2);

public sealed record FieldBattleInvitation(int FactionId, int BattleId, byte Unknown1, byte Unknown2, int Unknown3, int Unknown4);

public sealed record GetFieldBattleScores(int CharacterId, int BattleId) : DeclaredPacket(PacketId.GetFieldBattleScores);

public sealed record GetFieldBattleScoresReply(
    int Result, int CharacterId, int BattleId, int FirstFactionId, int SecondFactionId, int FirstScore, int SecondScore,
    IReadOnlyDictionary<int, FieldBattlePlayer> FirstPlayers,
    IReadOnlyDictionary<int, FieldBattlePlayer> SecondPlayers) : DeclaredPacket(PacketId.GetFieldBattleScoresReply);

public sealed record FieldBattlePlayer(int CharacterId, int Score, short Kills, short Deaths, short Unknown1);

public sealed record FieldBattleAnnounce(
    int Result, int CharacterId, int Kind, int Unknown1, int Unknown2, byte Unknown3,
    byte[] Data) : DeclaredPacket(PacketId.FieldBattleAnnounce);

public sealed record FindFactionsReply(
    int Result, int CharacterId, bool IsLast, IReadOnlyList<RecruitingFaction> Factions) : DeclaredPacket(PacketId.FindFactionsReply);

public sealed record RecruitingFaction(int FactionId, int MasterId, byte Level, string Name);

public sealed record GetFactionApplicantsReply(
    int Result, int CharacterId, IReadOnlyList<FactionApplicant> Applicants) : DeclaredPacket(PacketId.GetFactionApplicantsReply);

public sealed record FactionApplicant(int CharacterId, byte Class, byte Level, byte Gender, string Name);

public sealed record FactionRecruitmentDone(
    int Result, int CharacterId, byte Operation, byte Unknown1, byte[] Data) : DeclaredPacket(PacketId.FactionRecruitmentDone);

public sealed record GetFactionRecruitmentReply(
    int Result, int CharacterId, byte Unknown1, byte Unknown2,
    FactionRecruitment Recruitment) : DeclaredPacket(PacketId.GetFactionRecruitmentReply);

public sealed record FactionRecruitment(
    int FactionId, byte Unknown1, byte Unknown2, byte Unknown3, int Time, string Text, IReadOnlyList<FactionApplicant> Applicants,
    int Unknown4);

public sealed record GetFieldBattleIdReply(
    int Result, int CharacterId, int BattleId, int Unknown1) : DeclaredPacket(PacketId.GetFieldBattleIdReply);

public sealed record GetFieldBattleId(int CharacterId, int FactionId) : DeclaredPacket(PacketId.GetFieldBattleId);

public sealed record GetSharedFieldBattleScoresReply(
    int Result, int CharacterId, int BattleId, int Unknown1, int FirstFactionId, int SecondFactionId, int FirstScore, int SecondScore,
    int Unknown2, IReadOnlyDictionary<int, FieldBattlePlayer> FirstPlayers,
    IReadOnlyDictionary<int, FieldBattlePlayer> SecondPlayers) : DeclaredPacket(PacketId.GetSharedFieldBattleScoresReply);

public sealed record GetSharedFieldBattleScores(
    int CharacterId, int BattleId, int Unknown1) : DeclaredPacket(PacketId.GetSharedFieldBattleScores);

public sealed record FactionAwards(
    int Result, int CharacterId, byte Kind, byte Unknown1, int Unknown2, IReadOnlyList<FactionMemberAward> Awards,
    byte[] Data) : DeclaredPacket(PacketId.FactionAwards);

public sealed record FactionMemberAward(int CharacterId, int Amount);

public sealed record FactionStorageReply(
    int Result, int CharacterId, byte Kind, byte Unknown1, FactionStorage Storage) : DeclaredPacket(PacketId.FactionStorageReply);

public sealed record FactionStorage(short Size, int Unknown1, int Unknown2, IReadOnlyList<StoredItem> Items);

public sealed record FactionShareForMasterReply(
    int Result, int CharacterId, byte Kind, byte Unknown1, byte Unknown2,
    FactionShare Share) : DeclaredPacket(PacketId.FactionShareForMasterReply);

public sealed record FactionShare(int FactionId, int Time, IReadOnlyDictionary<int, int> Materials, IReadOnlyList<SharedMaterial> Items);

public sealed record SharedMaterial(int ItemId, short Count, short Unknown1, int Unknown2, int Unknown3, byte Status);

public sealed record FactionShareReply(
    int Result, int CharacterId, byte Kind, IReadOnlyList<OwnSharedMaterial> Items) : DeclaredPacket(PacketId.FactionShareReply);

public sealed record OwnSharedMaterial(byte Unknown1, byte Unknown2, SharedMaterial Material);

public sealed record GetFactionRecords(
    int CharacterId, int FactionId, byte Kind, byte Unknown1, byte Unknown2) : DeclaredPacket(PacketId.GetFactionRecords);

public sealed record GetFactionRecordsReply(
    int Result, int CharacterId, int FactionId, byte Kind,
    IReadOnlyList<FactionRecord> Records) : DeclaredPacket(PacketId.GetFactionRecordsReply);

public sealed record FactionRecord(byte Kind, int Time, int Unknown1, int Unknown2, IReadOnlyList<uint> Values);

public sealed record FactionCheckInAnnounce(int CharacterId, int FactionId, byte Kind) : DeclaredPacket(PacketId.FactionCheckInAnnounce);

public sealed record FactionTargetsDone(
    int CharacterId, int FactionId, IReadOnlyList<int> Targets) : DeclaredPacket(PacketId.FactionTargetsDone);

public sealed record RegisterCrossBattle(
    int Result, int FactionId, int Unknown1, string FactionName, int ServerId,
    string MasterName) : DeclaredPacket(PacketId.RegisterCrossBattle);

public sealed record DeclareCrossBattle(
    int Result, int FactionId, string FactionName, int Unknown1, int Unknown2, int Unknown3, byte Unknown4, short Unknown5, byte Unknown6,
    byte Unknown7, byte Unknown8, string TargetName, int Unknown9) : DeclaredPacket(PacketId.DeclareCrossBattle);

public sealed record CrossBattleOpponent(
    int Result, int FactionId, string FactionName, int Unknown1, byte Unknown2, int Unknown3, int Unknown4, int Unknown5, byte Unknown6,
    string OpponentName) : DeclaredPacket(PacketId.CrossBattleOpponent);

public sealed record FindCrossBattleFactions(
    int CharacterId, int FactionId, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5,
    string Name) : DeclaredPacket(PacketId.FindCrossBattleFactions);

public sealed record FindCrossBattleFactionsReply(
    int Result, int CharacterId, int Page, int Total,
    IReadOnlyList<CrossBattleFaction> Factions) : DeclaredPacket(PacketId.FindCrossBattleFactionsReply);

public sealed record CrossBattleFaction(int FactionId, string Name, int ServerId, int Level, int Score, IReadOnlyList<int> Unknown1);

public sealed record GetCrossBattles(int CharacterId, int ServerId, int FactionId) : DeclaredPacket(PacketId.GetCrossBattles);

/// <param name="Result">0 when the faction takes part in them.</param>
public sealed record GetCrossBattlesReply(
    int Result, int CharacterId, int Unknown1, CrossBattles Battles,
    IReadOnlyDictionary<long, byte[]> Names) : DeclaredPacket(PacketId.GetCrossBattlesReply);

public sealed record CrossBattles(
    int FactionId, int ServerId, string FactionName, int Unknown1, string MasterName, int Unknown2,
    IReadOnlyDictionary<int, CrossBattle> Fields, IReadOnlyList<CrossBattleRecord> History, int Unknown3, int Unknown4, int Unknown5);

public sealed record CrossBattle(
    int BattleId, int FieldId, int OpponentId, int OpponentServerId, int StartsAt, int EndsAt, byte Status, string OpponentName,
    int Unknown1, int Unknown2);

public sealed record CrossBattleRecord(int Time, int FieldId, int OpponentId, byte Result, int Unknown1);

public sealed record CrossBattleAnnounce(
    int Result, int CharacterId, int Kind, int Unknown1, int Unknown2, int Unknown3,
    byte[] Data) : DeclaredPacket(PacketId.CrossBattleAnnounce);
