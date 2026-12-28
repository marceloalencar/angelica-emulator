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

// The account and its connection: time left, bans, tickets, waiting line and cash.

public sealed record StatusAnnounce(int AccountId, int RequestId, byte Status) : DeclaredPacket(PacketId.StatusAnnounce);

public sealed record CharacterStatusAnnounce(
    byte Status, int Unknown1, int Unknown2, byte Unknown3, byte[] Unknown4) : DeclaredPacket(PacketId.CharacterStatusAnnounce);

public sealed record TimeLeftUpdate(
    int AccountId, int TimeLeft, int Unknown1, int Unknown2, int RequestId) : DeclaredPacket(PacketId.TimeLeftUpdate);

/// <summary>Information about the player's computer. AngelEmu ignores it.</summary>
public sealed record MachineInformation(int AccountId, byte[] Data) : DeclaredPacket(PacketId.MachineInformation);

public sealed record GetBaseInfoChecksums(
    int CharacterId, int RequestId, IReadOnlyList<int> CharacterIds) : DeclaredPacket(PacketId.GetBaseInfoChecksums);

public sealed record GetBaseInfoChecksumsReply(
    int Result, int CharacterId, int RequestId, IReadOnlyList<int> CharacterIds,
    IReadOnlyList<int> Checksums) : DeclaredPacket(PacketId.GetBaseInfoChecksumsReply);

public sealed record PunishmentAnnounce(int AccountId, int RequestId, Punishment Punishment) : DeclaredPacket(PacketId.PunishmentAnnounce);

public sealed record Punishment(byte Kind, int Seconds, int CreatedAt, string Reason);

public sealed record GetCoupons(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCoupons);

public sealed record GetCouponsReply(
    int Result, int CharacterId, int Unknown1, int Unknown2, int RequestId) : DeclaredPacket(PacketId.GetCouponsReply);

public sealed record ExchangeCoupons(int CharacterId, int Count, int RequestId) : DeclaredPacket(PacketId.ExchangeCoupons);

public sealed record ExchangeCouponsReply(
    int Result, int CharacterId, int Unknown1, int Unknown2, int RequestId) : DeclaredPacket(PacketId.ExchangeCouponsReply);

public sealed record AddCash(int AccountId, [Secret] byte[] CardNumber, [Secret] byte[] CardPassword, int RequestId) : DeclaredPacket(PacketId.AddCash);

public sealed record AddCashReply(int Result, int RequestId) : DeclaredPacket(PacketId.AddCashReply);

public sealed record SignInTicketRequest(
    [Secret] SignInUser User, int Unknown1, int Unknown2, byte[] Data, byte[] Unknown3) : DeclaredPacket(PacketId.SignInTicketRequest);

public sealed record SignInUser(byte Platform, long UserId, byte[] Account, byte[] Unknown1, byte[] Unknown2);

public sealed record SignInTicketReply(int Result, byte[] Ticket, byte[] Data, int RequestId) : DeclaredPacket(PacketId.SignInTicketReply);

public sealed record QuickPaymentDiscounts(
    int RequestId, IReadOnlyList<QuickPaymentDiscount> Discounts) : DeclaredPacket(PacketId.QuickPaymentDiscounts);

public sealed record QuickPaymentDiscount(int Id, string Name, IReadOnlyList<QuickPaymentDiscountLevel> Levels);

public sealed record QuickPaymentDiscountLevel(int Amount, int Discount);

public sealed record GetQuickPaymentServices(int CharacterId) : DeclaredPacket(PacketId.GetQuickPaymentServices);

public sealed record GetQuickPaymentServicesReply(
    int Result, IReadOnlyList<int> Services, int RequestId) : DeclaredPacket(PacketId.GetQuickPaymentServicesReply);

public sealed record QuickPayment(int CharacterId, int Cash, int Unknown1, int RequestId) : DeclaredPacket(PacketId.QuickPayment);

public sealed record QuickPaymentReply(
    int Result, int CharacterId, int Cash, int Unknown1, int RequestId) : DeclaredPacket(PacketId.QuickPaymentReply);

/// <summary>
/// Asks to take a character out of a place where it can't move, in the character list.
/// The highest bit of the number is on in the question and off in the answer.
/// </summary>
public sealed record ResetPosition(
    int Number, int CharacterId, int Unknown1, int Unknown2, int Unknown3, int Unknown4, float X, float Height,
    float Z) : DeclaredPacket(PacketId.ResetPosition);

public sealed record CharacterNameUpdate(
    int CharacterId, string Name, IReadOnlyList<int> Receivers) : DeclaredPacket(PacketId.CharacterNameUpdate);

public sealed record WaitingLineState(
    int AccountId, byte State, short Position, short Length, int SecondsLeft) : DeclaredPacket(PacketId.WaitingLineState);

public sealed record LeaveWaitingLine(int AccountId, int RequestId) : DeclaredPacket(PacketId.LeaveWaitingLine);

public sealed record LeaveWaitingLineReply(int AccountId, int RequestId) : DeclaredPacket(PacketId.LeaveWaitingLineReply);

public sealed record ChannelOperation(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6) : DeclaredPacket(PacketId.ChannelOperation);

public sealed record UserPrivilegesReply(int AccountId, byte[] Privileges) : DeclaredPacket(PacketId.UserPrivilegesReply);

public sealed record SecurityCardQuestion(int Position, int RequestId) : DeclaredPacket(PacketId.SecurityCardQuestion);

public sealed record SecurityCardAnswer(int Answer) : DeclaredPacket(PacketId.SecurityCardAnswer);

public sealed record SetAutoLock(int AccountId, int Seconds, int Unknown1, int RequestId) : DeclaredPacket(PacketId.SetAutoLock);

public sealed record SetAutoLockReply(int Result, int AccountId, int RequestId) : DeclaredPacket(PacketId.SetAutoLockReply);

public sealed record ChangeServerReply(
    int Result, int AccountId, int CharacterId, int ServerId, byte Kind, byte[] Address, int Port, int Unknown1,
    byte[] Key) : DeclaredPacket(PacketId.ChangeServerReply);

public sealed record ServerChanged(int Result, int RequestId) : DeclaredPacket(PacketId.ServerChanged);

public sealed record RestoreKey(int AccountId, int CharacterId, byte Kind, int ServerId, byte[] Key) : DeclaredPacket(PacketId.RestoreKey);

public sealed record RenameCharacterReply(
    int Result, int CharacterId, string Name, int RequestId) : DeclaredPacket(PacketId.RenameCharacterReply);

public sealed record LockCash(int CharacterId, [Secret] byte[] Password, int RequestId, byte Lock) : DeclaredPacket(PacketId.LockCash);

public sealed record LockCashReply(int Result, int RequestId) : DeclaredPacket(PacketId.LockCashReply);

public sealed record SetCashPassword(int CharacterId, [Secret] byte[] Password, int RequestId) : DeclaredPacket(PacketId.SetCashPassword);

public sealed record SetCashPasswordReply(int Result, int RequestId) : DeclaredPacket(PacketId.SetCashPasswordReply);
