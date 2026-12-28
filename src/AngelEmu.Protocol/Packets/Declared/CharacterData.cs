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

// Characters: what they look like, their attributes and what happens to them.

public sealed record CharacterLeftData(int CharacterId) : DeclaredData(0x13);

public sealed record CharacterAttributesData(
    int CharacterId, int Vitality, int Energy, int Strength, int Agility, long MaxHealth, int MaxMana, int HealthRecovery,
    int ManaRecovery) : DeclaredData(0x35);

public sealed record CharacterAttackData(
    int CharacterId, int Accuracy, int MinimumDamage, int MaximumDamage, int AttackSpeed, float AttackRange,
    [Sized(10)] IReadOnlyList<int> ElementalDamage, int MinimumMagicDamage, int MaximumMagicDamage) : DeclaredData(0x37);

public sealed record CharacterDefenseData(
    int CharacterId, [Sized(5)] IReadOnlyList<int> Resistances, int Defense, int Evasion) : DeclaredData(0x38);

public sealed record AdvertisementSetData(int CharacterId, int Value1, int Value2) : DeclaredData(0x91);

public sealed record AdvertisementClearedData(int CharacterId) : DeclaredData(0x92);

public sealed record SharedEmoteRequestData(int CharacterId, ushort Emote) : DeclaredData(0x96);

public sealed record ShapeChangedData(int CharacterId, byte Shape, int Unknown1) : DeclaredData(0xA3);

public sealed record SkillAbilityData(int SkillId, int Ability) : DeclaredData(0xBB);

public sealed record BreathData(int Breath, int MaxBreath) : DeclaredData(0xBD);

public sealed record DivingStoppedData() : DeclaredData(0xBE);

public sealed record EffectStartedData(int CharacterId, ushort Effect) : DeclaredData(0xC3);

public sealed record EffectEndedData(int CharacterId, ushort Effect) : DeclaredData(0xC4);

public sealed record FaceChangeStartedData(ushort TicketSlot) : DeclaredData(0xC9);

public sealed record FaceChangeEndedData(ushort TicketSlot) : DeclaredData(0xCA);

public sealed record FaceChangedData(int CharacterId, ushort AppearanceVersion) : DeclaredData(0xCB);

public sealed record SpouseChangedData(int CharacterId, int SpouseId) : DeclaredData(0x104);

public sealed record PlayTimeData(
    bool IsLimited, byte Level, int PlayTime, int LightTime, int HeavyTime, int Unknown1) : DeclaredData(0x101);

public sealed record InspectedAttributesData(
    int CharacterId, long Health, int Mana, int MinimumDamage, int MaximumDamage, int MinimumMagicDamage, int MaximumMagicDamage,
    int Defense, [Sized(5)] IReadOnlyList<int> Resistances, int Accuracy, int Evasion, int AttackSpeed, float RunSpeed, int AttackLevel,
    int DefenseLevel, int CriticalRate, int DamageReduction, int ChannelingSpeed, int CriticalDamage, int Stealth, int StealthDetection,
    int Penetration, int Resilience, int Spirit, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x111);

public sealed record InvisibilityLevelData(int ObjectId, int Level) : DeclaredData(0x116);

public sealed record EquipmentDisabledData(int CharacterId, long Mask) : DeclaredData(0x12D);

public sealed record SpecialItemsData(
    int CharacterId, int Template, [Sized(SizeFormat.Rest)] IReadOnlyList<SpecialItem> Items) : DeclaredData(0x12E);

public sealed record SpecialItem(byte Bag, byte Slot, int Count);

public sealed record LimitChangedData(int Limit, bool IsOn) : DeclaredData(0x13D);

public sealed record InventoryDetailsData(int CharacterId, int Money, byte Slots, byte[] Content) : DeclaredData(0x140);

public sealed record ForceChangedData(int CharacterId, int ForceId) : DeclaredData(0x142);

public sealed record ForceProgressData(int ForceId, int Reputation, int Contribution) : DeclaredData(0x143);

public sealed record AllForcesData(bool IsReady, IReadOnlyList<ForceStatus> Forces) : DeclaredData(0x144);

public sealed record ForceStatus(int ForceId, int Players, int Development, int Construction, int Activity, int ActivityLevel);

public sealed record CountryChangedData(int CharacterId, int Country) : DeclaredData(0x14E);

public sealed record KingChangedData(int CharacterId, bool IsKing) : DeclaredData(0x164);

public sealed record MeridiansResultData(int Kind, int Result) : DeclaredData(0x166);

public sealed record TitleChangedData(int CharacterId, ushort TitleId) : DeclaredData(0x16C);

public sealed record TitleReceivedData(ushort TitleId, int ExpiresAt, bool IsLost) : DeclaredData(0x16D);

public sealed record ReincarnationData(int CharacterId, int Count) : DeclaredData(0x170);

public sealed record ReincarnationBookActivatedData(bool IsActive) : DeclaredData(0x172);

public sealed record RealmChangedData(int CharacterId, byte Level) : DeclaredData(0x176);

public sealed record BodyScaleData(int CharacterId, int Unknown1, float Scale) : DeclaredData(0x1AC);

public sealed record ExtraSpiritData(int Unknown1, int Unknown2) : DeclaredData(0x1AD);

public sealed record CharacterLongStatusData(
    int CharacterId, ushort Level, byte InCombat, byte Cultivation, byte Realm, long Health, long MaxHealth, int Mana, int MaxMana,
    int TargetId) : DeclaredData(0x1BF);

/// <summary>The two highest bits of each state tell how many of the parameters are its own, up to 3. Each state has a time.</summary>
public sealed record StatesChangedData(
    int ObjectId, [Sized(SizeFormat.Int16)] IReadOnlyList<ushort> States, [Sized(SizeFormat.Int16)] IReadOnlyList<int> Parameters,
    [Sized(SizeFormat.Int16)] IReadOnlyList<StateTime> Times) : DeclaredData(0x1C0);

public sealed record StateTime(int EndsAt, int Time);

public sealed record CharacterStatusExtraData(int CharacterId, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1C9);

public sealed record DrunkData(int Unknown1, int Unknown2) : DeclaredData(0x1D8);

public sealed record SitDownNoticeData(int CharacterId) : DeclaredData(0x1DD);

public sealed record FalseNameData(int CharacterId, int Unknown1, int Unknown2) : DeclaredData(0x204);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record VirtualPropertiesData(
    int CharacterId, int Unknown1, byte Unknown2, [Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x20D);

public sealed record ImmuneStateData(int CharacterId, int State) : DeclaredData(0x247);

public sealed record TrackingKeyData(int Key) : DeclaredData(0x248);

public sealed record PointsMultipliedData(int Points) : DeclaredData(0x24C);

public sealed record CanSynchronizeDirectionData(int CharacterId, bool IsAllowed) : DeclaredData(0x254);

public sealed record DirectionData(int CharacterId, Position Direction) : DeclaredData(0x255);

public sealed record VisualStateChangedData(int CharacterId, int State) : DeclaredData(0x27C);
