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

// Items, money and what is made or changed with them.

public sealed record EmptySlotData(byte Bag, byte Slot) : DeclaredData(0x29);

public sealed record NpcServiceData(int NpcId, int Service, byte[] Content) : DeclaredData(0x47);

public sealed record MoneySpentData(int Amount) : DeclaredData(0x4D);

public sealed record TradeMoneyGainedData(int Amount) : DeclaredData(0x4E);

public sealed record TradeItemGainedData(int Template, int Count) : DeclaredData(0x4F);

/// <summary>
/// Don't send it. The client adds the item to the bag and then deletes it from memory,
/// so it crashes when the bag opens.
/// </summary>
public sealed record ItemTradedData(int Template, int ExpiresAt, int Count, int SlotCount, ushort Slot) : DeclaredData(0x51);

public sealed record ItemObtainedData(
    int Template, int ExpiresAt, int Count, int SlotCount, int Unknown1, byte Bag, byte Slot, byte Unknown2) : DeclaredData(0x63);

public sealed record UseStartedOnTargetData(int CharacterId, int TargetId, int Template, ushort Time) : DeclaredData(0x6E);

public sealed record StoragePasswordChangedData(bool HasPassword) : DeclaredData(0x80);

public sealed record ItemIdentifiedData(byte Slot, byte Result) : DeclaredData(0xA2);

public sealed record RefineResultData(int Result) : DeclaredData(0xFB);

public sealed record InventorySizeData(int Slots) : DeclaredData(0xFF);

public sealed record ItemUsedWithArgumentData(
    byte Bag, byte Slot, int Template, ushort Count, [Sized(SizeFormat.Int16)] byte[] Argument) : DeclaredData(0x102);

public sealed record ItemUsedWithArgumentNearbyData(
    int CharacterId, int Template, [Sized(SizeFormat.Int16)] byte[] Argument) : DeclaredData(0x103);

public sealed record GenieRefineShownData(int CharacterId, byte State) : DeclaredData(0x10C);

public sealed record StorageItemEquippedData(byte Storage, byte StorageSlot, byte EquipmentSlot) : DeclaredData(0x114);

public sealed record DividendPurchaseFailedData(ushort Index, byte Reason) : DeclaredData(0x11A);

public sealed record EngraveStartedData(int Time, int Unknown1) : DeclaredData(0x135);

public sealed record EngraveEndedData() : DeclaredData(0x136);

public sealed record EngraveResultData(int Result) : DeclaredData(0x137);

public sealed record AddonRemakeStartedData(int Time, int Unknown1) : DeclaredData(0x139);

public sealed record AddonRemakeEndedData() : DeclaredData(0x13A);

public sealed record AddonRemakeResultData(int Result) : DeclaredData(0x13B);

public sealed record FourOptionsItemData(
    int Template, int ExpiresAt, int Count, int Unknown1, int Unknown2, ushort Unknown3,
    [Sized(SizeFormat.Int16)] byte[] Content) : DeclaredData(0x148);

public sealed record AddonChangedData(byte Bag, byte Slot, byte Addon, int AddonId, int Unknown1) : DeclaredData(0x162);

public sealed record TouchPointsData(long Total, long Left, int Result) : DeclaredData(0x168);

public sealed record TouchPointsSpentData(long Total, long Left, int Index, int Count, int Price, int Result) : DeclaredData(0x169);

public sealed record TotalPaidData(long Amount) : DeclaredData(0x16A);

public sealed record GiftCardResultData(int Result, [Sized(7)] IReadOnlyList<int> Content) : DeclaredData(0x174);

public sealed record CardCollectedData(int Template) : DeclaredData(0x17C);

public sealed record RandomShopResultData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, byte Unknown7) : DeclaredData(0x182);

public sealed record InheritableAddonsData(
    int Template, byte Unknown1, [Sized(SizeFormat.Byte)] IReadOnlyList<int> Addons) : DeclaredData(0x189);

public sealed record VipPurchaseResultData(int Result) : DeclaredData(0x1A6);

public sealed record RunesResultData(int Operation, int Result, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1C6);

public sealed record BookRefineResultData(int Result) : DeclaredData(0x1E9);

public sealed record BookTransferResultData(int Result, int Unknown1, int Unknown2) : DeclaredData(0x1EA);

public sealed record MysticShopResultData(int Result, int Unknown1) : DeclaredData(0x1F0);

public sealed record EngravePropertiesData(IReadOnlyList<NewAddon> Addons) : DeclaredData(0x1F1);

public sealed record NewAddon(int AddonId, int Value1, int Value2, int Value3);

public sealed record SpiritVesselPropertiesData(IReadOnlyList<NewAddon> Addons) : DeclaredData(0x1FE);

public sealed record SpiritVesselResultData(int Operation, IReadOnlyList<int> Values) : DeclaredData(0x1FF);

public sealed record RandomShopRefundData(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5) : DeclaredData(0x205);

public sealed record SeparateItemEquippedData(
    byte Unknown1, byte Unknown2, byte Unknown3, byte Unknown4, byte[] Content) : DeclaredData(0x227);

public sealed record MaterialRefineResultData(int Result, int Unknown1) : DeclaredData(0x24D);

public sealed record BlindBoxResultData(int Operation, int Result, [Sized(42)] IReadOnlyList<int> Content) : DeclaredData(0x25C);

public sealed record DrawResultData(int Kind, IReadOnlyList<DrawnItem> Items) : DeclaredData(0x265);

public sealed record DrawnItem(int Template, int Count);

public sealed record RelicEquippedData(int Slot, int RelicSlot) : DeclaredData(0x26C);

public sealed record RelicSlotData(int Slot, int Unknown1, int Unknown2, OwnRelic Relic) : DeclaredData(0x26D);

public sealed record OwnRelic(
    int ItemId, int Experience, ushort Level, byte Quality, byte Unknown1, [Sized(4)] IReadOnlyList<OwnRelicAttribute> Attributes);

public sealed record OwnRelicAttribute(ushort Id, ushort Value);

public sealed record RelicSlotEmptiedData(int Slot) : DeclaredData(0x26E);

public sealed record RelicBoughtData(int Result, int Unknown1) : DeclaredData(0x26F);

public sealed record TigerMarketSaleData(byte Result, byte Unknown1, ushort Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x273);

public sealed record TigerMarketRewardData(int Unknown1, int Unknown2, int Unknown3, byte[] Content) : DeclaredData(0x274);

public sealed record EquipmentCodeData(byte[] Code) : DeclaredData(0x281);

public sealed record BatchUseStartedData() : DeclaredData(0x283);

public sealed record BatchUseEndedData(int Unknown1, int Unknown2, int Unknown3, IReadOnlyList<BatchUsedItem> Items) : DeclaredData(0x284);

public sealed record BatchUsedItem(int Template, int Count, int Unknown1);
