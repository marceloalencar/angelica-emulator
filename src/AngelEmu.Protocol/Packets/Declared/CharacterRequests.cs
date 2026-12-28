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

// The player's own character: skills, progress and appearance.

public sealed record ContinueActionRequest() : DeclaredRequest(0x33);

public sealed record TrickActionRequest(byte Action) : DeclaredRequest(0x3E);

public sealed record SetAdvertisementRequest(int Value1, int Value2) : DeclaredRequest(0x3F);

public sealed record EnterInstanceRequest(int TransportId, int InstanceId) : DeclaredRequest(0x56);

public sealed record CastOnPositionRequest(
    int SkillId, Position Position, byte ForceAttack, [Sized(SizeFormat.Byte)] IReadOnlyList<int> Targets) : DeclaredRequest(0x59);

public sealed record ChooseMultipleExperienceRequest(int Index) : DeclaredRequest(0x7C);

public sealed record ToggleMultipleExperienceRequest(bool IsOn) : DeclaredRequest(0x7D);

public sealed record AskForGiftRequest(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredRequest(0x95);

public sealed record OpenMeridianRequest(int Kind) : DeclaredRequest(0x96);

public sealed record GetTouchPointsRequest() : DeclaredRequest(0x98);

public sealed record SpendTouchPointsRequest(
    int Index, int Template, int Count, int Price, int Unknown1, int Unknown2) : DeclaredRequest(0x99);

public sealed record ChangeTitleRequest(ushort TitleId) : DeclaredRequest(0x9B);

public sealed record ChangeWorldLineRequest(int Line) : DeclaredRequest(0xA0);

public sealed record RewriteReincarnationBookRequest(int Slot, int Experience) : DeclaredRequest(0xA3);

public sealed record ActivateReincarnationBookRequest(bool IsActive) : DeclaredRequest(0xA4);

public sealed record AbsorbCardRequest(byte EquipmentSlot, byte InventorySlot, byte Unknown1, int Count) : DeclaredRequest(0xAA);

public sealed record AstrolabeRequest(int Operation, [Sized(SizeFormat.Rest)] byte[] Arguments) : DeclaredRequest(0xB4);

public sealed record GetFightScoreRequest(int Unknown1) : DeclaredRequest(0xB6);

public sealed record VoteRequest(int VoteId, int Answer) : DeclaredRequest(0xCF);

public sealed record CardRequest(
    int Operation, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5) : DeclaredRequest(0xDA);

public sealed record CastIndependentSkillRequest(
    int SkillId, byte ForceAttack, [Sized(SizeFormat.Byte)] IReadOnlyList<int> Targets) : DeclaredRequest(0xE3);

public sealed record EndAppearanceChangeRequest(int Unknown1) : DeclaredRequest(0xEB);

public sealed record GetVirtualPropertiesRequest(int CharacterId, int Unknown1) : DeclaredRequest(0xED);

public sealed record CollectWardrobeRequest(int Template) : DeclaredRequest(0xF6);

public sealed record TakeIllustrationRewardRequest(int Unknown1, int Unknown2) : DeclaredRequest(0xF7);

public sealed record CoverWardrobeRequest(int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0xF8);

public sealed record EquipWardrobeRequest(
    int Unknown1, int Count, byte Unknown2, [Sized("Count")] IReadOnlyList<WardrobeChoice> Choices) : DeclaredRequest(0xF9);

public sealed record WardrobeChoice(int Unknown1, int Unknown2, int Unknown3);

public sealed record CollectAirportRequest(int Template) : DeclaredRequest(0xFB);

public sealed record EquipAirportRequest(int Template) : DeclaredRequest(0xFC);

public sealed record TakeIllustrationTotalRewardRequest(int Index) : DeclaredRequest(0x102);

public sealed record CollectWardrobeEggRequest(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6) : DeclaredRequest(0x103);

public sealed record ToggleFashionWeaponRequest() : DeclaredRequest(0x10F);

public sealed record SendDirectionRequest(Position Direction) : DeclaredRequest(0x114);

public sealed record GetSavedFightRequest(int Slot) : DeclaredRequest(0x116);

public sealed record SaveFightRequest(int Slot) : DeclaredRequest(0x117);

public sealed record DeleteSavedFightRequest(int Slot) : DeclaredRequest(0x118);

public sealed record WearPortraitRequest(int PortraitId) : DeclaredRequest(0x11A);

public sealed record ChangeFashionLookRequest(int Template) : DeclaredRequest(0x11B);

public sealed record TakeAchievementRewardRequest(int AchievementId) : DeclaredRequest(0x129);
