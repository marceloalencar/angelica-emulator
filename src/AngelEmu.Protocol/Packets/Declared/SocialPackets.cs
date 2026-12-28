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

// Friends and messages between players: reports, gifts, mass mail and what was sent to who was offline.

public sealed record ReportChat(
    int CharacterId, int RequestId, int ReportedId, string Text, byte[] Unknown1) : DeclaredPacket(PacketId.ReportChat);

public sealed record AccuseCharacter(int CharacterId, int AccusedId, string Reason) : DeclaredPacket(PacketId.AccuseCharacter);

public sealed record AccuseCharacterReply(int Result, int CharacterId, int AccusedId) : DeclaredPacket(PacketId.AccuseCharacterReply);

public sealed record SendReturnInvitation(
    int CharacterId, int FriendId, int Unknown1, int RequestId) : DeclaredPacket(PacketId.SendReturnInvitation);

public sealed record SendReturnInvitationReply(
    int Result, int FriendId, int RequestId) : DeclaredPacket(PacketId.SendReturnInvitationReply);

public sealed record GetSavedMessagesPage(int CharacterId, int RequestId, int Page) : DeclaredPacket(PacketId.GetSavedMessagesPage);

public sealed record GetSavedMessagesPageReply(
    byte Result, byte Unknown1, IReadOnlyList<StoredMessage> Messages, int CharacterId, int RequestId,
    int Page) : DeclaredPacket(PacketId.GetSavedMessagesPageReply);

public sealed record StoredMessage(byte Channel, string FromName, int FromId, string ToName, int ToId, string Text);

public sealed record SetProfile(int CharacterId, MatchProfile Profile) : DeclaredPacket(PacketId.SetProfile);

public sealed record MatchProfile(short Unknown1, short Unknown2, short Unknown3, byte Unknown4, byte Unknown5, short Unknown6);

public sealed record FindProfiles(int CharacterId, int Unknown1, int RequestId) : DeclaredPacket(PacketId.FindProfiles);

public sealed record FindProfilesReply(
    int Result, IReadOnlyList<ProfileMatch> Matches, int RequestId) : DeclaredPacket(PacketId.FindProfilesReply);

public sealed record ProfileMatch(int CharacterId, int Unknown1, int Unknown2, byte Unknown3, float Similarity);

public sealed record GiveGiftReply(int Result, int CharacterId, int ReceiverId, int Unknown1) : DeclaredPacket(PacketId.GiveGiftReply);

public sealed record AskForGiftReply(int Result, int CharacterId, int FriendId) : DeclaredPacket(PacketId.AskForGiftReply);

public sealed record AnswerFriendCall(int CharacterId, int FriendId, int Unknown1) : DeclaredPacket(PacketId.AnswerFriendCall);

public sealed record UniqueValuesChanged(
    int RequestId, IReadOnlyList<UniqueValueEntry> Values) : DeclaredPacket(PacketId.UniqueValuesChanged);

public sealed record UniqueValueEntry(int Id, UniqueValue Value);

public sealed record UniqueValue(byte Kind, byte[] Data, int Unknown1, short Version);

public sealed record SendMassMail(
    byte Kind, int FromId, int Unknown1, string FromName, string Title, string Text, IReadOnlyList<int> Receivers, int Unknown2,
    int Unknown3, int Unknown4, int Money, byte[] Unknown5, byte Unknown6) : DeclaredPacket(PacketId.SendMassMail);

public sealed record BroadcastPrivateChat(
    int FromId, IReadOnlyList<int> ToIds, string Text, int Unknown1) : DeclaredPacket(PacketId.BroadcastPrivateChat);

public sealed record ShowGift(
    int Unknown1, byte[] Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, byte[] Unknown7, byte[] Unknown8, int Unknown9,
    byte[] Unknown10, byte[] Unknown11, int Unknown12, byte[] Unknown13) : DeclaredPacket(PacketId.ShowGift);

public sealed record GameModificationNotice() : DeclaredPacket(PacketId.GameModificationNotice);
