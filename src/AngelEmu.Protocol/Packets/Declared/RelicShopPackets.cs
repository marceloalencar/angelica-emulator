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

// The shop where players sell relics to each other for cash.

public sealed record GetOwnRelicSales(int CharacterId) : DeclaredPacket(PacketId.GetOwnRelicSales);

public sealed record GetOwnRelicSalesReply(
    int CharacterId, IReadOnlyList<RelicSale> Sales) : DeclaredPacket(PacketId.GetOwnRelicSalesReply);

public sealed record RelicSale(long SaleId, int SellerId, int Price, SoldRelic Item);

public sealed record SoldRelic(
    int ItemId, int Experience, short Level, byte Quality, byte Unknown1, IReadOnlyList<SoldRelicAttribute> Attributes);

public sealed record SoldRelicAttribute(short Id, short Value);

public sealed record FindRelicSales(int CharacterId, int ItemId) : DeclaredPacket(PacketId.FindRelicSales);

public sealed record FindRelicSalesReply(int ItemId, IReadOnlyList<long> SaleIds) : DeclaredPacket(PacketId.FindRelicSalesReply);

public sealed record GetRelicCash(int CharacterId) : DeclaredPacket(PacketId.GetRelicCash);

public sealed record GetRelicCashReply(int CharacterId, int Cash) : DeclaredPacket(PacketId.GetRelicCashReply);

public sealed record GetRelicSaleRecords(int CharacterId) : DeclaredPacket(PacketId.GetRelicSaleRecords);

public sealed record GetRelicSaleRecordsReply(
    int CharacterId, IReadOnlyList<RelicSaleRecord> Records) : DeclaredPacket(PacketId.GetRelicSaleRecordsReply);

public sealed record RelicSaleRecord(int ItemId, int Price, int Time);

public sealed record GetRelicSales(int CharacterId, IReadOnlyList<long> SaleIds) : DeclaredPacket(PacketId.GetRelicSales);

public sealed record GetRelicSalesReply(int CharacterId, IReadOnlyList<RelicSale> Sales) : DeclaredPacket(PacketId.GetRelicSalesReply);

public sealed record GetRecommendedRelics(int CharacterId) : DeclaredPacket(PacketId.GetRecommendedRelics);

public sealed record GetRecommendedRelicsReply(
    int CharacterId, byte[] Data, int Unknown1) : DeclaredPacket(PacketId.GetRecommendedRelicsReply);

public sealed record SearchRelicSales(
    int CharacterId, byte[] Unknown1, byte[] Unknown2, byte[] Unknown3, byte[] Unknown4, byte Unknown5, byte Unknown6,
    IReadOnlyList<short> MainAttributes, IReadOnlyList<RelicAttributeRange> Attributes) : DeclaredPacket(PacketId.SearchRelicSales);

public sealed record RelicAttributeRange(IReadOnlyList<short> Ids, short Minimum, short Maximum);

public sealed record SearchRelicSalesReply(int CharacterId, IReadOnlyList<long> SaleIds) : DeclaredPacket(PacketId.SearchRelicSalesReply);
