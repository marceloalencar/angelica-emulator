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

// The shops that the players rent, open even when they are away.

public sealed record CreatePlayerShop(
    int CharacterId, int ShopType, int Unknown1, int Unknown2, int Unknown3, byte[] Data) : DeclaredPacket(PacketId.CreatePlayerShop);

public sealed record CreatePlayerShopReply(int Result, int RequestId) : DeclaredPacket(PacketId.CreatePlayerShopReply);

public sealed record AddWantedItem(int CharacterId, int ItemId, int Slot, int Count, int Price) : DeclaredPacket(PacketId.AddWantedItem);

public sealed record AddWantedItemReply(
    int Result, int CharacterId, int ItemId, int Slot, int Count, int Price,
    PlayerShopItem Item) : DeclaredPacket(PacketId.AddWantedItemReply);

public sealed record PlayerShopItem(StoredItem Item, int Price, int Unknown1, int Unknown2);

public sealed record AddItemForSale(
    int CharacterId, int ItemId, int BagSlot, int Count, int Price, int ShopSlot, byte[] Data) : DeclaredPacket(PacketId.AddItemForSale);

public sealed record AddItemForSaleReply(
    int Result, int CharacterId, int ItemId, int BagSlot, int Count, int Price, int ShopSlot,
    PlayerShopItem Item) : DeclaredPacket(PacketId.AddItemForSaleReply);

public sealed record RemovePlayerShopItem(int CharacterId, int Slot, int RequestId) : DeclaredPacket(PacketId.RemovePlayerShopItem);

public sealed record RemovePlayerShopItemReply(
    int Result, int Slot, int Unknown1, int RequestId, StoredItem Item) : DeclaredPacket(PacketId.RemovePlayerShopItemReply);

public sealed record BuyFromPlayerShop(
    int CharacterId, int ShopOwnerId, int ItemId, int Slot, int Count, long Money, int Unknown1,
    byte[] Data) : DeclaredPacket(PacketId.BuyFromPlayerShop);

public sealed record BuyFromPlayerShopReply(
    int Result, int CharacterId, int ShopOwnerId, int ItemId, int Slot, int Count,
    PlayerShopItem Item) : DeclaredPacket(PacketId.BuyFromPlayerShopReply);

public sealed record SellToPlayerShop(
    int CharacterId, int ShopOwnerId, int ItemId, int BagSlot, int Count, int ShopSlot, int Price,
    byte[] Data) : DeclaredPacket(PacketId.SellToPlayerShop);

public sealed record SellToPlayerShopReply(
    int Result, int CharacterId, int ShopOwnerId, int ItemId, int BagSlot, int ShopSlot,
    PlayerShopItem Item) : DeclaredPacket(PacketId.SellToPlayerShopReply);

public sealed record SetPlayerShopType(int CharacterId, int ShopType) : DeclaredPacket(PacketId.SetPlayerShopType);

public sealed record SetPlayerShopTypeReply(int Result, int CharacterId, int ShopType) : DeclaredPacket(PacketId.SetPlayerShopTypeReply);

public sealed record ActivatePlayerShop(
    int CharacterId, int ItemId, int Slot, int RequestId, byte[] Data) : DeclaredPacket(PacketId.ActivatePlayerShop);

public sealed record ActivatePlayerShopReply(
    int Result, int CharacterId, int ExpiresAt, int RequestId) : DeclaredPacket(PacketId.ActivatePlayerShopReply);

public sealed record MovePlayerShopMoney(
    int CharacterId, int Action, int Money, int RequestId, byte[] Data) : DeclaredPacket(PacketId.MovePlayerShopMoney);

public sealed record MovePlayerShopMoneyReply(
    int Result, int CharacterId, int Action, int Money) : DeclaredPacket(PacketId.MovePlayerShopMoneyReply);

public sealed record TakePlayerShopItem(int CharacterId, int Slot, byte[] Data) : DeclaredPacket(PacketId.TakePlayerShopItem);

public sealed record TakePlayerShopItemReply(int Result, int CharacterId, int Slot) : DeclaredPacket(PacketId.TakePlayerShopItemReply);

public sealed record ClearPlayerShop(int CharacterId) : DeclaredPacket(PacketId.ClearPlayerShop);

public sealed record ClearPlayerShopReply(
    int Result, int CharacterId, IReadOnlyList<PlayerShopItem> Items,
    IReadOnlyList<StoredItem> StoredItems) : DeclaredPacket(PacketId.ClearPlayerShopReply);

public sealed record GetOwnPlayerShop(int CharacterId) : DeclaredPacket(PacketId.GetOwnPlayerShop);

public sealed record GetOwnPlayerShopReply(
    int Result, int CharacterId, IReadOnlyList<StoredItem> StoredItems) : DeclaredPacket(PacketId.GetOwnPlayerShopReply);

public sealed record GetPlayerShop(int CharacterId, int ShopOwnerId) : DeclaredPacket(PacketId.GetPlayerShop);

public sealed record GetPlayerShopReply(int Result, int CharacterId, PlayerShop Shop) : DeclaredPacket(PacketId.GetPlayerShopReply);

public sealed record PlayerShop(
    int OwnerId, int ShopType, IReadOnlyList<PlayerShopItem> ItemsForSale, IReadOnlyList<PlayerShopItem> WantedItems);

public sealed record GetPlayerShops(int CharacterId, int ShopType, int Page) : DeclaredPacket(PacketId.GetPlayerShops);

public sealed record GetPlayerShopsReply(int Page, IReadOnlyList<PlayerShopEntry> Shops) : DeclaredPacket(PacketId.GetPlayerShopsReply);

public sealed record PlayerShopEntry(int OwnerId, int ShopType, int CreatedAt, int ExpiresAt);

public sealed record FindPlayerShopItem(
    int CharacterId, int ItemId, IReadOnlyList<int> Unknown1, bool IsForSale, int Page) : DeclaredPacket(PacketId.FindPlayerShopItem);

public sealed record FindPlayerShopItemReply(
    int Page, IReadOnlyList<PlayerShopItemEntry> Items, bool IsForSale, int Unknown1) : DeclaredPacket(PacketId.FindPlayerShopItemReply);

public sealed record PlayerShopItemEntry(int OwnerId, PlayerShopItem Item);
