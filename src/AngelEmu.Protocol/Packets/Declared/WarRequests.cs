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

// Factions, countries, arenas and the other battles.

public sealed record GetFactionBaseRequest() : DeclaredRequest(0x81);

public sealed record AnswerGatheringCallRequest(byte Kind, bool IsAccepted, int CallerId) : DeclaredRequest(0x82);

public sealed record GetAllForcesRequest() : DeclaredRequest(0x83);

public sealed record GetCountryBattleScoreRequest() : DeclaredRequest(0x89);

public sealed record LeaveCountryBattleRequest() : DeclaredRequest(0x8B);

public sealed record GetStrongholdsRequest() : DeclaredRequest(0x97);

public sealed record GoToTeamGoalRequest(int Goal) : DeclaredRequest(0xA7);

public sealed record LeaveChariotBattleRequest() : DeclaredRequest(0xA8);

public sealed record UpgradeChariotRequest(int ChariotId) : DeclaredRequest(0xA9);

public sealed record GetChariotsRequest() : DeclaredRequest(0xAC);

public sealed record GetCountryBattleShowRequest() : DeclaredRequest(0xAD);

/// <summary>The packet SendMassMail, sent as a game message.</summary>
public sealed record MassMailRequest(int PacketId, [Sized(SizeFormat.Rest)] byte[] Body) : DeclaredRequest(0xAE), IPacketCarrier;

public sealed record GetFactionPvpRequest(int FactionId) : DeclaredRequest(0xB0);

public sealed record AnswerInstanceReturnRequest(bool IsAccepted) : DeclaredRequest(0xB3);

public sealed record GetLeagueDomainDataRequest() : DeclaredRequest(0xB7);

public sealed record PlayingInformationRequest(byte Unknown1) : DeclaredRequest(0xC8);

/// <summary>A packet about the arena, sent as a game message.</summary>
public sealed record ArenaOperationRequest(int PacketId, byte[] Body) : DeclaredRequest(0xC9), IPacketCarrier;

public sealed record EnterArenaServerRequest(int ServerId) : DeclaredRequest(0xCB);

public sealed record LeaveArenaRequest() : DeclaredRequest(0xCC);

public sealed record MountCarrierRequest(int CarrierId, int Seat, int Unknown1) : DeclaredRequest(0xCD);

public sealed record LeaveCarrierRequest(int CarrierId, int Seat) : DeclaredRequest(0xCE);

public sealed record RefuseArenaInvitationRequest(int CharacterId, int TeamType) : DeclaredRequest(0xD0);

/// <summary>A packet about the battles for the faction's fields, sent as a game message.</summary>
public sealed record FieldBattleOperationRequest(int PacketId, byte[] Body) : DeclaredRequest(0xD1), IPacketCarrier;

public sealed record FactionOperationRequest(int Operation, byte[] Body) : DeclaredRequest(0xD2);

public sealed record GetFactionPetRequest() : DeclaredRequest(0xD5);

public sealed record GetFactionFarmRequest() : DeclaredRequest(0xD6);

public sealed record EnterLimitedRegionRequest() : DeclaredRequest(0xD7);

public sealed record LeaveSpecialRegionRequest() : DeclaredRequest(0xD8);

/// <summary>A packet about the battles between servers, sent as a game message.</summary>
public sealed record CrossBattleOperationRequest(int PacketId, byte[] Body) : DeclaredRequest(0xD9), IPacketCarrier;

public sealed record LeaveFactionBaseRequest() : DeclaredRequest(0xDB);

public sealed record OfflineWarRequest(int Operation, int Unknown1) : DeclaredRequest(0xDC);

public sealed record BindRecallRequest([Sized(4)] IReadOnlyList<int> Values, byte Unknown1) : DeclaredRequest(0xEF);

public sealed record CampTokenRequest(int Operation, IReadOnlyList<int> Arguments) : DeclaredRequest(0xF1);

public sealed record CrossMatchRequest(int Operation, int Unknown1, int Unknown2) : DeclaredRequest(0x104);

public sealed record EnterCrossMatchServerRequest(int ServerId) : DeclaredRequest(0x105);

public sealed record ChooseSurvivalPlaceRequest(float X, float Z) : DeclaredRequest(0x106);

public sealed record ChangeSurvivalEquipmentRequest(int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0x107);

public sealed record LeaveSurvivalBattleRequest() : DeclaredRequest(0x108);

public sealed record LeaveWatchedBattleRequest() : DeclaredRequest(0x112);

public sealed record LeaveSharedRoomRequest() : DeclaredRequest(0x113);

public sealed record BattleOperationRequest(int Operation, int Unknown1, int Unknown2) : DeclaredRequest(0x11D);

public sealed record EnterPeakServerRequest(int ServerId) : DeclaredRequest(0x11E);

public sealed record GoToGlobalPlaceRequest(int Place) : DeclaredRequest(0x125);

public sealed record WatchArenaRequest(int Unknown1, int Unknown2) : DeclaredRequest(0x126);

public sealed record CancelTournamentMatchRequest() : DeclaredRequest(0x13A);

public sealed record TakeTournamentRewardRequest(ushort Index) : DeclaredRequest(0x13B);

public sealed record ResetTournamentLivesRequest() : DeclaredRequest(0x13C);

public sealed record WatchLeagueBattleRequest(int BattleId, int Operation) : DeclaredRequest(0x143);
