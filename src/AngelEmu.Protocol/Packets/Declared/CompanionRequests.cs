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

// Pets, animals, children, homes, the spouse and the master.

public sealed record PetCommandRequest(int TargetId, int Command, [Sized(SizeFormat.Rest)] byte[] Argument) : DeclaredRequest(0x67);

public sealed record EvolvePetRequest(int Slot, int Unknown1) : DeclaredRequest(0x8D);

public sealed record FeedPetExperienceRequest(int Slot, int Unknown1) : DeclaredRequest(0x8E);

public sealed record RemakePetNatureRequest(int Slot, int Unknown1) : DeclaredRequest(0x8F);

public sealed record RemakePetInheritanceRequest(int Slot, int Unknown1) : DeclaredRequest(0x90);

public sealed record ChoosePetInheritanceRequest(bool IsAccepted) : DeclaredRequest(0x91);

public sealed record ChoosePetNatureRequest(bool IsAccepted) : DeclaredRequest(0x92);

/// <summary>A packet about the player's home, sent as a game message.</summary>
public sealed record HomeOperationRequest(int PacketId, byte[] Body) : DeclaredRequest(0xC0), IPacketCarrier;

public sealed record LeaveHomeRequest(byte Unknown1) : DeclaredRequest(0xC1);

public sealed record RefreshHomeQuestsRequest(byte Kind) : DeclaredRequest(0xC2);

public sealed record ExpelFromHomeRequest(IReadOnlyList<int> Characters) : DeclaredRequest(0xC3);

public sealed record EnterHomeRequest(int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0xC4);

public sealed record HomeCopyRequest(byte[] Body) : DeclaredRequest(0xC6);

public sealed record MasterRequest(int Operation, [Sized(SizeFormat.Rest)] byte[] Arguments) : DeclaredRequest(0xDE);

public sealed record SpouseRequest(int Operation) : DeclaredRequest(0xE4);

public sealed record EditPetSkillRequest(int Slot, int SkillId) : DeclaredRequest(0xF3);

public sealed record GetPetPropertiesRequest() : DeclaredRequest(0xF4);

public sealed record PetLookRequest(int Operation, int Slot, int LookId) : DeclaredRequest(0xF5);

public sealed record CollectAnimalRequest(int Template) : DeclaredRequest(0xFF);

public sealed record PlaceAnimalRequest(int AnimalId) : DeclaredRequest(0x100);

public sealed record RemoveAnimalRequest(int AnimalId) : DeclaredRequest(0x101);

public sealed record ChildOperationRequest(byte Operation, byte Unknown1) : DeclaredRequest(0x109);

public sealed record EquipChildRequest(byte Slot, byte ItemSlot) : DeclaredRequest(0x10A);

public sealed record ComposeChildItemRequest(byte Unknown1, byte Unknown2, byte Unknown3) : DeclaredRequest(0x10B);

public sealed record GrownChildRequest(int Operation, [Sized(3)] IReadOnlyList<int> Arguments) : DeclaredRequest(0x10C);
