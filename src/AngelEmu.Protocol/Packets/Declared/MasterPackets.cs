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

// Masters and their apprentices.

public sealed record CancelLeavingMaster(int CharacterId, int MasterId) : DeclaredPacket(PacketId.CancelLeavingMaster);

public sealed record LeaveMaster(int CharacterId, int MasterId) : DeclaredPacket(PacketId.LeaveMaster);

public sealed record GetMasterAndApprentices(int CharacterId, int Unknown1) : DeclaredPacket(PacketId.GetMasterAndApprentices);

public sealed record GetOwnMasterReply(
    int Result, int CharacterId, int Unknown1, Apprenticeship Apprenticeship, byte[] Data) : DeclaredPacket(PacketId.GetOwnMasterReply);

public sealed record Apprenticeship(
    ApprenticeState Own, ApprenticeState Master, ApprenticeLeaving Leaving, IReadOnlyList<ApprenticeSummary> Apprentices, byte Unknown1);

public sealed record ApprenticeState(
    int CharacterId, int MasterId, int StartedAt, int Unknown1, int Unknown2, short Level, byte Class, byte Gender, byte Unknown3,
    byte Unknown4, byte Unknown5, byte Unknown6, int Unknown7, int Unknown8);

public sealed record ApprenticeLeaving(int MasterId, int ApprenticeId, byte Kind, int EndsAt);

public sealed record ApprenticeSummary(int CharacterId, int Unknown1, short Level, byte Class, byte Unknown2);

public sealed record GetOwnApprenticesReply(
    int Result, int CharacterId, int Unknown1, int Unknown2, Mastership Mastership,
    byte[] Data) : DeclaredPacket(PacketId.GetOwnApprenticesReply);

public sealed record Mastership(
    ApprenticeState Own, string Text, IReadOnlyList<ApprenticeState> Apprentices, IReadOnlyList<FormerApprentice> History,
    IReadOnlyList<ApprenticeLeaving> Leaving, int Unknown1, byte Unknown2);

public sealed record FormerApprentice(
    string Name, int CharacterId, int Unknown1, int StartedAt, int EndedAt, byte Class, short Level, int Unknown2);

public sealed record MasterError(int Result, int CharacterId, int Unknown1) : DeclaredPacket(PacketId.MasterError);

public sealed record GetMasterOnline(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetMasterOnline);

public sealed record GetMasterOnlineReply(
    int Result, int CharacterId, IReadOnlyDictionary<int, int> Online) : DeclaredPacket(PacketId.GetMasterOnlineReply);

public sealed record ExpelApprentice(int CharacterId, int ApprenticeId) : DeclaredPacket(PacketId.ExpelApprentice);

public sealed record GetMastersAvailable(int CharacterId, int Page) : DeclaredPacket(PacketId.GetMastersAvailable);

public sealed record GetMastersAvailableReply(
    int Result, int CharacterId, int Page, IReadOnlyList<AvailableMaster> Masters) : DeclaredPacket(PacketId.GetMastersAvailableReply);

public sealed record AvailableMaster(
    int CharacterId, byte Class, byte Gender, byte Unknown1, short Level, int Unknown2, int Unknown3, string Name, string Text);

public sealed record GetMasterApplications(int CharacterId) : DeclaredPacket(PacketId.GetMasterApplications);

public sealed record GetMasterApplicationsReply(
    int Result, int CharacterId, int Unknown1,
    IReadOnlyList<MasterApplication> Applications) : DeclaredPacket(PacketId.GetMasterApplicationsReply);

public sealed record MasterApplication(
    int CharacterId, int Unknown1, short Level, byte Class, byte Gender, int Time, int Unknown2, int Unknown3);

public sealed record CancelExpellingApprentice(int CharacterId, int ApprenticeId) : DeclaredPacket(PacketId.CancelExpellingApprentice);

public sealed record GetMasterRanking(int CharacterId) : DeclaredPacket(PacketId.GetMasterRanking);

public sealed record GetMasterRankingReply(
    int Result, int CharacterId, IReadOnlyList<RankedMaster> Masters) : DeclaredPacket(PacketId.GetMasterRankingReply);

public sealed record RankedMaster(int CharacterId, int Score, byte Class, byte Gender, short Level, short Unknown1, string Name);

public sealed record GetFormerApprentices(int CharacterId, int MasterId) : DeclaredPacket(PacketId.GetFormerApprentices);

public sealed record GetFormerApprenticesReply(
    int Result, int CharacterId, IReadOnlyList<FormerApprentice> Apprentices) : DeclaredPacket(PacketId.GetFormerApprenticesReply);

public sealed record GetMasterApplicationCount(int CharacterId) : DeclaredPacket(PacketId.GetMasterApplicationCount);

public sealed record GetMasterApplicationCountReply(
    int Result, int CharacterId, int Count, int Unknown1) : DeclaredPacket(PacketId.GetMasterApplicationCountReply);
