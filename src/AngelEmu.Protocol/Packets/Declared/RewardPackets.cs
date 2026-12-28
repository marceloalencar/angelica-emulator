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

// Invited friends, spending points, lottery and other rewards.

public sealed record GetInvitedPlayers(int CharacterId, int Start, int RequestId) : DeclaredPacket(PacketId.GetInvitedPlayers);

public sealed record GetInvitedPlayersReply(
    int Result, int Total, int BonusAvailable, int BonusTaken, int Unknown1, IReadOnlyList<InvitedPlayer> Players,
    int RequestId) : DeclaredPacket(PacketId.GetInvitedPlayersReply);

public sealed record InvitedPlayer(IReadOnlyList<byte[]> Names, int Level, int Status, int CashSpent, int BonusTaken, int LastLogin);

public sealed record TakeInvitationBonus(int CharacterId, int Amount) : DeclaredPacket(PacketId.TakeInvitationBonus);

public sealed record TakeInvitationBonusReply(
    int Result, int BonusAvailable, int RequestId) : DeclaredPacket(PacketId.TakeInvitationBonusReply);

public sealed record GetInvitationCode(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetInvitationCode);

public sealed record GetInvitationCodeReply(
    int Result, int Unknown1, int Unknown2, int Unknown3, byte[] Code, int RequestId) : DeclaredPacket(PacketId.GetInvitationCodeReply);

public sealed record GetSpendingRewards(int CharacterId, int Start, int RequestId) : DeclaredPacket(PacketId.GetSpendingRewards);

public sealed record GetSpendingRewardsReply(
    int Result, int Total, int Points, int Unknown1, int Unknown2, IReadOnlyList<SpendingReward> Rewards,
    int RequestId) : DeclaredPacket(PacketId.GetSpendingRewardsReply);

public sealed record SpendingReward(int Time, int Points);

public sealed record ExchangeSpendingPoints(int CharacterId, int Points, int RequestId) : DeclaredPacket(PacketId.ExchangeSpendingPoints);

public sealed record ExchangeSpendingPointsReply(
    int Result, int PointsLeft, int Bonus, int RequestId) : DeclaredPacket(PacketId.ExchangeSpendingPointsReply);

public sealed record SpendingPointsReady(int CharacterId, int Points, int Unknown1) : DeclaredPacket(PacketId.SpendingPointsReady);

public sealed record LotteryWinnerAnnounce(
    byte Kind, int CharacterId, int ItemId, int Count, int Unknown1, int Unknown2,
    string CharacterName) : DeclaredPacket(PacketId.LotteryWinnerAnnounce);

public sealed record GetLotteryFloor(int CharacterId) : DeclaredPacket(PacketId.GetLotteryFloor);

public sealed record GetLotteryFloorReply(
    int Result, int CharacterId, int Floor, int Unknown1) : DeclaredPacket(PacketId.GetLotteryFloorReply);
