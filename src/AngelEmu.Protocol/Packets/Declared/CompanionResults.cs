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

// Pets, plants, homes' animals, children and the monsters that players ride.

public sealed record PetExperienceData(int Slot, int Template, int Experience) : DeclaredData(0xED);

public sealed record PetLevelUpData(int Slot, int Template, int Level, int Experience) : DeclaredData(0xEE);

public sealed record PetLoyaltyData(int Slot, int Loyalty) : DeclaredData(0xF1);

public sealed record PetHungerData(int Slot, int Hunger) : DeclaredData(0xF2);

public sealed record PetDeadData(int Slot) : DeclaredData(0xF7);

public sealed record PetRevivedData(int Slot, float HealthShare) : DeclaredData(0xF8);

public sealed record PetHealthData(int Slot, float HealthShare, long Health, float ManaShare, int Mana) : DeclaredData(0xF9);

public sealed record PetModeData(byte Following, byte Aggression) : DeclaredData(0xFA);

public sealed record PetCooldownData(int Slot, int CooldownId, int Time) : DeclaredData(0xFC);

public sealed record PlantSummonedData(int Template, int NpcId, int Lifetime) : DeclaredData(0x125);

public sealed record PlantGoneData(int NpcId, byte Reason) : DeclaredData(0x126);

public sealed record PlantHealthData(int NpcId, float HealthShare, long Health, float ManaShare, int Mana) : DeclaredData(0x127);

public sealed record PetPropertiesData(int Slot, [Sized(42)] IReadOnlyList<int> Properties) : DeclaredData(0x128);

public sealed record PetInheritStartedData(int Slot, int Time) : DeclaredData(0x15B);

public sealed record PetInheritData([Sized(8)] IReadOnlyList<int> Values) : DeclaredData(0x15C);

public sealed record PetInheritEndedData(int Slot) : DeclaredData(0x15D);

public sealed record PetEvolvedData(int Slot) : DeclaredData(0x15E);

public sealed record PetNatureStartedData(int Slot, int Time) : DeclaredData(0x15F);

public sealed record PetNatureData([Sized(4)] IReadOnlyList<int> Values) : DeclaredData(0x160);

public sealed record PetNatureEndedData(int Slot) : DeclaredData(0x161);

public sealed record CarrierMountedData(int CharacterId, int CarrierId, int Seat) : DeclaredData(0x1C2);

public sealed record OwnCarrierMountedData(int CarrierId, int Seat, [Sized(6)] IReadOnlyList<int> Values) : DeclaredData(0x1C3);

public sealed record CarrierLeftData(int CharacterId, int CarrierId) : DeclaredData(0x1C4);

public sealed record CarrierStateData([Sized(6)] IReadOnlyList<int> Values) : DeclaredData(0x1C5);

public sealed record CarrierFactionData(int CarrierId, int FactionId, int Unknown1) : DeclaredData(0x1C8);

public sealed record CarrierCombinationData(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x1CA);

public sealed record CarrierCooldownData(int SkillId, int Time) : DeclaredData(0x1CC);

public sealed record CarrierTimeData(int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1CD);

public sealed record PetMasterPropertiesData([Sized(10)] IReadOnlyList<int> Values) : DeclaredData(0x21C);

public sealed record PetLookData(int Slot, int LookId) : DeclaredData(0x21D);

public sealed record AnimalCollectedData(
    int AnimalId, int Template, ushort NameLength, int Unknown1, [Sized("NameLength")] byte[] Name) : DeclaredData(0x228);

public sealed record AnimalRemovedData(int AnimalId, int Unknown1) : DeclaredData(0x229);

public sealed record AnimalRenamedData(int AnimalId, [Sized(SizeFormat.Int16)] string Name) : DeclaredData(0x22A);

public sealed record ChildCourseBoughtData(byte Course, byte Result) : DeclaredData(0x238);

public sealed record ChildCourseSoldData(byte Course) : DeclaredData(0x239);

public sealed record ChildAdoptedData(byte Result, [Sized(SizeFormat.Byte)] byte[] Name) : DeclaredData(0x23A);

public sealed record ChildCoursesData(byte Result, [Sized(5)] IReadOnlyList<int> Courses) : DeclaredData(0x23B);

public sealed record ChildSchoolLevelData(byte Level, int Experience) : DeclaredData(0x23C);

public sealed record ChildEquippedData(byte Slot, byte Result) : DeclaredData(0x23D);

public sealed record ChildCompositionData(byte Unknown1, byte Unknown2, byte Unknown3) : DeclaredData(0x23E);

public sealed record ChildScheduleData(int Schedule) : DeclaredData(0x23F);

public sealed record ChildPerceptionData(int Unknown1, int Unknown2) : DeclaredData(0x241);

public sealed record ChildAwakeData(int Unknown1, int Unknown2) : DeclaredData(0x242);

public sealed record ChildModelData(int CharacterId, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x245);
