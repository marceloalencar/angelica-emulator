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

// What the player does with items, storages, shops and the genie.

public sealed record UseItemOnTargetRequest(byte Bag, byte Count, ushort Slot, int Template) : DeclaredRequest(0x2D);

public sealed record StoreItemRequest(byte Storage, byte InventorySlot, byte StorageSlot, int Count) : DeclaredRequest(0x3C);

public sealed record UseItemWithArgumentRequest(
    byte Bag, ushort Slot, int Template, int Count, [Sized(SizeFormat.Rest)] byte[] Argument) : DeclaredRequest(0x6D);

public sealed record EquipGenieItemRequest(byte Slot) : DeclaredRequest(0x72);

public sealed record ChangeGenieLockRequest(bool IsLocked) : DeclaredRequest(0x73);

public sealed record RechargeGenieRequest(byte Slot, int Count) : DeclaredRequest(0x75);

public sealed record EquipFashionRequest(
    byte Unknown1, byte Unknown2, byte Unknown3, byte Unknown4, byte Unknown5, byte Unknown6) : DeclaredRequest(0x77);

public sealed record BuyWithDividendRequest(IReadOnlyList<CashPurchase> Purchases) : DeclaredRequest(0x7A);

public sealed record ExchangeItemsRequest(byte Bag, [Sized(SizeFormat.Byte)] IReadOnlyList<SlotPair> Pairs) : DeclaredRequest(0x7E);

public sealed record SlotPair(byte First, byte Second);

public sealed record ChooseFourOptionsItemRequest(bool IsAccepted) : DeclaredRequest(0x84);

public sealed record ExchangeMoneyNoteRequest(bool IsSale, int Count) : DeclaredRequest(0x93);

public sealed record EquipStorageItemRequest(byte Storage, byte StorageSlot, byte EquipmentSlot) : DeclaredRequest(0xAB);

public sealed record GetInheritableAddonsRequest(int Template, byte Slot) : DeclaredRequest(0xB1);

public sealed record BuyWithVipRequest(IReadOnlyList<CashPurchase> Purchases) : DeclaredRequest(0xBC);

public sealed record AdditionalStorageRequest(int Operation, int Unknown1, int Unknown2) : DeclaredRequest(0xC7);

public sealed record ChooseEngraveRequest(bool IsAccepted) : DeclaredRequest(0xDD);

public sealed record ChooseSetAddonRequest(int Unknown1, int Unknown2) : DeclaredRequest(0xE0);

public sealed record SpiritVesselRequest(int Operation, IReadOnlyList<int> Arguments) : DeclaredRequest(0xE1);

public sealed record ItemSpiritRequest(int Operation, IReadOnlyList<int> Arguments) : DeclaredRequest(0xE2);

public sealed record UseItemOnRequest(byte Bag, byte Count, ushort Slot, int Template, int TargetId) : DeclaredRequest(0xE7);

public sealed record UseItemOnSelfRequest(byte Bag, byte Count, ushort Slot, int Template) : DeclaredRequest(0xE8);

public sealed record SafeLockPasswordRequest(
    int OldLength, int NewLength, [Secret] [Sized("OldLength")] byte[] OldPassword,
    [Secret] [Sized("NewLength")] byte[] NewPassword) : DeclaredRequest(0xE9);

public sealed record ConvertMoneyRequest(byte Kind, int Amount) : DeclaredRequest(0xEA);

public sealed record BlindBoxRequest(int Operation, int Unknown1) : DeclaredRequest(0x119);

public sealed record DrawRequest(int Kind, int Count) : DeclaredRequest(0x123);

public sealed record TakeDrawnItemRequest(int Index) : DeclaredRequest(0x124);

public sealed record ReturnFashionRequest(int Index) : DeclaredRequest(0x127);

public sealed record WearRelicRequest(int InventorySlot, int RelicSlot) : DeclaredRequest(0x12A);

public sealed record StrengthenRelicRequest(int Slot, int Kind, IReadOnlyList<int> Materials) : DeclaredRequest(0x12B);

public sealed record RelicSystemRequest(byte Operation, byte Unknown1, int Unknown2) : DeclaredRequest(0x12D);

public sealed record RemakeRelicRequest(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5) : DeclaredRequest(0x12E);

public sealed record ProduceWithFurnaceRequest(int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0x12F);

public sealed record SellRelicRequest(ushort Bag, ushort Slot, int Price) : DeclaredRequest(0x130);

public sealed record CancelRelicSaleRequest(long SaleId) : DeclaredRequest(0x131);

public sealed record BuyRelicRequest(long SaleId, int ItemId, int Price) : DeclaredRequest(0x132);

public sealed record LockRelicRequest(bool IsLocked, int Unknown1, int Unknown2) : DeclaredRequest(0x134);

public sealed record WithdrawRelicCashRequest() : DeclaredRequest(0x135);

public sealed record SellInTigerMarketRequest(int Unknown1) : DeclaredRequest(0x137);

public sealed record TakeFromTigerMarketRequest() : DeclaredRequest(0x138);
