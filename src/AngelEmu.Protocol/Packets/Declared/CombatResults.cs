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

// Fights: roots, invisible objects, healing, and skills that work in a different way.

public sealed record RootedData(int ObjectId, Position Position) : DeclaredData(0x73);

public sealed record RootEndedData(byte Kind) : DeclaredData(0x74);

public sealed record OwnRootData(Position Position, byte Kind) : DeclaredData(0x8C);

public sealed record InvaderData(int CharacterId) : DeclaredData(0x75);

public sealed record MurdererData(int CharacterId, byte Level) : DeclaredData(0x76);

public sealed record InvaderEndedData(int CharacterId) : DeclaredData(0x77);

public sealed record HurtData(int AttackerId, long Damage, bool IsInvader) : DeclaredData(0x79);

public sealed record FreePvpData(bool IsOn) : DeclaredData(0xC1);

public sealed record InvalidObjectData(int ObjectId) : DeclaredData(0xC2);

public sealed record CastOnPositionData(
    int CasterId, Position Position, int TargetId, int SkillId, ushort Time, byte Level) : DeclaredData(0xCC);

public sealed record MoveStampData(ushort Stamp) : DeclaredData(0xCD);

public sealed record NpcKilledData(int NpcId, int KillerId) : DeclaredData(0xD1);

public sealed record PvpCombatData(int CharacterId, bool IsOn) : DeclaredData(0xD3);

public sealed record MurdererTimeData(int Seconds) : DeclaredData(0xE6);

public sealed record RuneSkillCastData(int CasterId, int TargetId, int SkillId, ushort Time, byte Level) : DeclaredData(0x112);

public sealed record InstantRuneSkillCastData(int CasterId, int TargetId, int SkillId, byte Level) : DeclaredData(0x113);

public sealed record HealthStolenData(long Amount) : DeclaredData(0x117);

public sealed record KnockedBackData(int CharacterId, Position Position, int AttackerId, int Time) : DeclaredData(0x124);

public sealed record InvisibleObjectsData(int CharacterId, IReadOnlyList<int> Ids) : DeclaredData(0x13C);

public sealed record CharacterTeleportedData(int CharacterId, Position Position, ushort Time, byte Mode) : DeclaredData(0x13E);

public sealed record UntargetableData(int ObjectId, bool IsOn) : DeclaredData(0x13F);

public sealed record SharedEffectAddedData(int ObjectId, int TargetId, byte Effect) : DeclaredData(0x145);

public sealed record SharedEffectRemovedData(int ObjectId, int TargetId, byte Effect) : DeclaredData(0x146);

public sealed record NoPenaltyPvpData(bool IsOn) : DeclaredData(0x14C);

public sealed record DefenseRuneData(byte Kind, bool IsOn) : DeclaredData(0x157);

public sealed record ComboSkillReadyData(int SkillId, int Time, [Sized(3)] IReadOnlyList<int> Arguments) : DeclaredData(0x18A);

public sealed record SkillsOfMomentData(ushort Unknown1, byte Unknown2, IReadOnlyList<SkillValue> Skills) : DeclaredData(0x1B4);

public sealed record SkillValue(int SkillId, int Value);

public sealed record SkillFeaturesData(int Unknown1, IReadOnlyList<SkillValue> Skills) : DeclaredData(0x1CB);

public sealed record CharacterKilledData(int CharacterId) : DeclaredData(0x1D1);

public sealed record FlexibleCooldownData(int CooldownId, int Time, int Unknown1, int Unknown2) : DeclaredData(0x1FA);

public sealed record RecastSkillData(int SkillId, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1FD);

public sealed record DamageTypeData(int CharacterId, byte Kind) : DeclaredData(0x200);

public sealed record ShieldEnergyData(ushort Energy, ushort Maximum) : DeclaredData(0x201);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record IndependentSkillStoppedData([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x206);

public sealed record FalseMonsterData(int NpcId, int Template, Position Position, int Unknown1, byte Unknown2) : DeclaredData(0x24A);

public sealed record MovementLimitData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, int Unknown7) : DeclaredData(0x250);

public sealed record HealedData(int HealerId, int TargetId, long Amount, int Unknown1) : DeclaredData(0x25A);

public sealed record WeaponFormData(int CharacterId, int Form) : DeclaredData(0x267);

public sealed record RhythmEnergyData(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x268);

public sealed record SkillActivatedData(bool IsActive, int SkillId) : DeclaredData(0x270);

public sealed record VirtualRuneSkillsData(IReadOnlyList<int> Skills) : DeclaredData(0x287);

public sealed record VirtualPassiveSkillsData(byte Unknown1, IReadOnlyList<SkillValue> Skills) : DeclaredData(0x288);
