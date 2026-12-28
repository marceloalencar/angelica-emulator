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

// Rankings, camps, matches between servers and other lists that the client asks for.

public sealed record GetRedBookRankingReply(
    int Result, int CharacterId, int OwnRank, IReadOnlyList<RankedRedBook> Players) : DeclaredPacket(PacketId.GetRedBookRankingReply);

public sealed record RankedRedBook(string Name, byte Class, byte Unknown1, int Score);

public sealed record GetSoloChallengeRankingReply(
    int Result, int CharacterId, byte Kind, byte Class, int OwnRank, IReadOnlyList<RankedChallenger> Players,
    int RequestId) : DeclaredPacket(PacketId.GetSoloChallengeRankingReply);

public sealed record RankedChallenger(
    int CharacterId, int Rank, int Unknown1, int Unknown2, string Name, byte Class, byte Gender, int Unknown3, short Level, int Unknown4,
    int Unknown5);

public sealed record GetCampRankingReply(
    int Result, int CharacterId, int Camp, RankedCampPlayer Own,
    IReadOnlyList<RankedCampPlayer> Best) : DeclaredPacket(PacketId.GetCampRankingReply);

public sealed record RankedCampPlayer(int CharacterId, byte Class, int Score, int Rank);

public sealed record GetCampKillRankingReply(
    int Result, byte Camp, int CharacterId, int Unknown1, int Unknown2, RankedCampKiller Own,
    IReadOnlyList<RankedCampKiller> Best) : DeclaredPacket(PacketId.GetCampKillRankingReply);

public sealed record RankedCampKiller(int CharacterId, byte Class, short Kills);

public sealed record FactionCampChanged(int FactionId, byte Camp) : DeclaredPacket(PacketId.FactionCampChanged);

public sealed record GetWardrobe(
    int CharacterId, int OwnerId, byte Kind, int RequestId, byte[] Data) : DeclaredPacket(PacketId.GetWardrobe);

public sealed record PeakGamesReply(
    short Kind, short Unknown1, int CharacterId, int Unknown2, int Unknown3, int Unknown4,
    IReadOnlyList<PeakResult> Results) : DeclaredPacket(PacketId.PeakGamesReply);

public sealed record PeakResult(IReadOnlyList<PeakScore> Scores);

public sealed record PeakScore(byte First, byte Second);

public sealed record PeakAnnounce(
    short Kind, short Unknown1, int CharacterId, int Unknown2, int Unknown3) : DeclaredPacket(PacketId.PeakAnnounce);

public sealed record CrossMatchTeamAnnounce(
    int Result, int CharacterId, int Unknown1, int Unknown2, CrossMatchTeam Team) : DeclaredPacket(PacketId.CrossMatchTeamAnnounce);

public sealed record CrossMatchTeam(int TeamId, IReadOnlyList<CrossMatchGroup> Groups);

public sealed record CrossMatchGroup(int ServerId, int LeaderId, int Unknown1, IReadOnlyList<CrossMatchPlayer> Players);

public sealed record CrossMatchPlayer(int CharacterId, byte Class, byte Unknown1, byte Unknown2);

public sealed record GetCrossMatchTime(int CharacterId, int Kind) : DeclaredPacket(PacketId.GetCrossMatchTime);

public sealed record GetCrossMatchTimeReply(
    int CharacterId, int Result, int Kind, int Time) : DeclaredPacket(PacketId.GetCrossMatchTimeReply);

public sealed record GetRanking(int CharacterId, int Kind) : DeclaredPacket(PacketId.GetRanking);

public sealed record GetRankingReply(
    int Result, int CharacterId, int Kind, IReadOnlyList<RankedEntry> Entries) : DeclaredPacket(PacketId.GetRankingReply);

public sealed record RankedEntry(int CharacterId, byte[] Data);

public sealed record GetPlayerExtras(int CharacterId, int TargetId, int Kind, int RequestId) : DeclaredPacket(PacketId.GetPlayerExtras);

public sealed record GetPlayerExtrasReply(
    int Result, int CharacterId, IReadOnlyList<PlayerLink> Links, PlayerExtras Extras) : DeclaredPacket(PacketId.GetPlayerExtrasReply);

public sealed record PlayerLink(int Kind, int Value);

public sealed record PlayerExtras(IReadOnlyList<WardrobeEntry> Wardrobe, byte[] Data, IReadOnlyList<StoredItem> Items, int Unknown1);

public sealed record WardrobeEntry(int ItemId, int Value);

public sealed record GetFlowerRanking(int CharacterId) : DeclaredPacket(PacketId.GetFlowerRanking);

public sealed record GetFlowerRankingReply(
    int Result, int CharacterId, IReadOnlyList<RankedNumber> Players) : DeclaredPacket(PacketId.GetFlowerRankingReply);

public sealed record RankedNumber(int CharacterId, int Score);
