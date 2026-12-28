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

// Game time and cash sold between players for the game's money.

public sealed record OrderCash(int CharacterId, bool IsSale, int Price, int Count, int RequestId) : DeclaredPacket(PacketId.OrderCash);

public sealed record GetCashOrders(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCashOrders);

public sealed record GetCashOrdersReply(
    int Result, IReadOnlyList<CashOrder> Orders, IReadOnlyList<CashOrderRecord> History) : DeclaredPacket(PacketId.GetCashOrdersReply);

public sealed record CashOrder(int Id, int AccountId, int Price, int Count, int CreatedAt, byte Status);

public sealed record CashOrderRecord(int OrderId, int Time, short Result, short Count, int Price);

public sealed record GetCashMarket(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetCashMarket);

public sealed record GetCashMarketReply(
    int Cash, int Money, IReadOnlyList<CashPrice> Prices, bool IsOpen, int RequestId) : DeclaredPacket(PacketId.GetCashMarketReply);

public sealed record CashPrice(int Price, int Count);

public sealed record OrderCashReply(
    int Result, int Cash, int Money, IReadOnlyList<CashPrice> Prices, int RequestId) : DeclaredPacket(PacketId.OrderCashReply);

public sealed record CashTradedReply(int Result, int Cash, int Money, int RequestId) : DeclaredPacket(PacketId.CashTradedReply);

public sealed record CancelCashOrder(int CharacterId, int OrderId, int Price, int RequestId) : DeclaredPacket(PacketId.CancelCashOrder);

public sealed record CancelCashOrderReply(int Result, int OrderId, int RequestId) : DeclaredPacket(PacketId.CancelCashOrderReply);

public sealed record SellPoints(int CharacterId, int Points, int Price, int RequestId) : DeclaredPacket(PacketId.SellPoints);

public sealed record SellPointsReply(int Result, int CharacterId, PointSale Sale) : DeclaredPacket(PacketId.SellPointsReply);

public sealed record PointSale(int SaleId, int CharacterId, int Points, int Price, int CreatedAt, int ExpiresAt, byte Status);

public sealed record GetPointSales(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetPointSales);

public sealed record GetPointSalesReply(int Result, IReadOnlyList<PointSale> Sales) : DeclaredPacket(PacketId.GetPointSalesReply);

public sealed record CancelPointSale(int CharacterId, int SaleId, int RequestId) : DeclaredPacket(PacketId.CancelPointSale);

public sealed record CancelPointSaleReply(int Result, int SaleId, int RequestId) : DeclaredPacket(PacketId.CancelPointSaleReply);

public sealed record BuyPoints(int CharacterId, int SaleId, int SellerId, int RequestId) : DeclaredPacket(PacketId.BuyPoints);

public sealed record BuyPointsReply(int Result, int SaleId, int SellerId, int RequestId) : DeclaredPacket(PacketId.BuyPointsReply);

public sealed record PointsSoldAnnounce(
    int SellerId, int BuyerId, int SaleId, int Points, int Price, int Time, int RequestId) : DeclaredPacket(PacketId.PointsSoldAnnounce);

public sealed record FindPointSales(int CharacterId, int Unknown1, byte Unknown2) : DeclaredPacket(PacketId.FindPointSales);

public sealed record FindPointSalesReply(int Result, IReadOnlyList<PointSale> Sales) : DeclaredPacket(PacketId.FindPointSalesReply);
