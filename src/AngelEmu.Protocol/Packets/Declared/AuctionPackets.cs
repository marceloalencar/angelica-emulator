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

// The auction house. An item is described as in the bags of a character.

public sealed record OpenAuction(
    int CharacterId, int RequestId, short Category, int ItemId, int Slot, int Count, int StartPrice, int BuyoutPrice, int Hours,
    int Deposit, byte[] Data) : DeclaredPacket(PacketId.OpenAuction);

public sealed record OpenAuctionReply(
    short Result, int AuctionId, Auction Auction, int RequestId) : DeclaredPacket(PacketId.OpenAuctionReply);

public sealed record Auction(int AuctionId, int BidPrice, int BuyoutPrice, int EndsAt, int ItemId, short Count, int SellerId, int BidderId);

public sealed record BidOnAuction(
    int CharacterId, int AuctionId, int Price, bool IsBuyout, int Unknown1, int RequestId) : DeclaredPacket(PacketId.BidOnAuction);

public sealed record BidOnAuctionReply(
    short Result, int AuctionId, int Price, Auction Auction, int RequestId) : DeclaredPacket(PacketId.BidOnAuctionReply);

public sealed record GetAuctions(
    int CharacterId, short Category, int ItemId, int Start, byte Order, int RequestId) : DeclaredPacket(PacketId.GetAuctions);

public sealed record GetAuctionsReply(
    int CharacterId, short Category, int End, IReadOnlyList<Auction> Auctions) : DeclaredPacket(PacketId.GetAuctionsReply);

public sealed record CloseAuction(int CharacterId, int AuctionId, byte Reason, int RequestId) : DeclaredPacket(PacketId.CloseAuction);

public sealed record CloseAuctionReply(short Result, int AuctionId, int RequestId) : DeclaredPacket(PacketId.CloseAuctionReply);

public sealed record GetAuction(int CharacterId, int AuctionId, int RequestId) : DeclaredPacket(PacketId.GetAuction);

public sealed record GetAuctionReply(
    short Result, int AuctionId, AuctionDetails Details, int RequestId) : DeclaredPacket(PacketId.GetAuctionReply);

public sealed record AuctionDetails(
    Auction Auction, short Category, int StartPrice, int Deposit, int Hours, int Prolongs, int CreatedAt, int Unknown1, int Unknown2,
    StoredItem Item);

public sealed record StoredItem(
    int ItemId, int Slot, int Count, int MaxCount, byte[] Data, int ProcType, int ExpiresAt, int Unknown1, int Unknown2, int Mask);

public sealed record GetOwnAuctions(int CharacterId, int Unknown1, int RequestId) : DeclaredPacket(PacketId.GetOwnAuctions);

public sealed record GetOwnAuctionsReply(
    int Result, int CharacterId, IReadOnlyList<Auction> Auctions) : DeclaredPacket(PacketId.GetOwnAuctionsReply);

public sealed record GiveUpBid(int CharacterId, int AuctionId, int RequestId) : DeclaredPacket(PacketId.GiveUpBid);

public sealed record GiveUpBidReply(int Result, int AuctionId, int RequestId) : DeclaredPacket(PacketId.GiveUpBidReply);

public sealed record GetAuctionItems(
    int CharacterId, IReadOnlyList<uint> AuctionIds, int RequestId) : DeclaredPacket(PacketId.GetAuctionItems);

public sealed record GetAuctionItemsReply(
    int Result, IReadOnlyList<uint> AuctionIds, IReadOnlyList<StoredItem> Items) : DeclaredPacket(PacketId.GetAuctionItemsReply);

public sealed record UpdateAuctions(
    int CharacterId, int Unknown1, IReadOnlyList<uint> AuctionIds) : DeclaredPacket(PacketId.UpdateAuctions);

public sealed record UpdateAuctionsReply(
    int Result, IReadOnlyList<uint> AuctionIds, IReadOnlyList<Auction> Auctions) : DeclaredPacket(PacketId.UpdateAuctionsReply);

public sealed record PostWebTrade(
    int CharacterId, int Bag, int Slot, int Count, int Price, int ShelfLife, int PostTime, int SellerId, int Unknown1, int Unknown2,
    byte[] Data) : DeclaredPacket(PacketId.PostWebTrade);

public sealed record PostWebTradeReply(
    int Result, long SerialNumber, WebTrade Trade, int RequestId) : DeclaredPacket(PacketId.PostWebTradeReply);

public sealed record WebTrade(
    long SerialNumber, int SellerId, int SellerAccountId, string SellerName, int PostType, int Money, int ItemId, int Count, int State,
    int PostEndsAt, int ShowEndsAt, int Price, int SellEndsAt, int BuyerId, int BuyerAccountId, string BuyerName, int CommodityId);

public sealed record CancelWebTrade(long SerialNumber, int CharacterId, int RequestId) : DeclaredPacket(PacketId.CancelWebTrade);

public sealed record CancelWebTradeReply(int Result, long SerialNumber, int RequestId) : DeclaredPacket(PacketId.CancelWebTradeReply);

public sealed record GetWebTrades(
    int CharacterId, int Category, int ItemId, byte Start, int RequestId) : DeclaredPacket(PacketId.GetWebTrades);

public sealed record GetWebTradesReply(
    int Category, int End, IReadOnlyList<WebTrade> Trades, int RequestId) : DeclaredPacket(PacketId.GetWebTradesReply);

public sealed record GetWebTradeItems(
    int CharacterId, IReadOnlyList<long> SerialNumbers, int RequestId) : DeclaredPacket(PacketId.GetWebTradeItems);

public sealed record GetWebTradeItemsReply(
    IReadOnlyList<long> SerialNumbers, IReadOnlyList<StoredItem> Items, IReadOnlyList<byte[]> Data,
    int RequestId) : DeclaredPacket(PacketId.GetWebTradeItemsReply);

public sealed record GetOwnWebTrades(int CharacterId, bool IsSeller, int Start, int RequestId) : DeclaredPacket(PacketId.GetOwnWebTrades);

public sealed record GetOwnWebTradesReply(
    bool IsSeller, int End, IReadOnlyList<WebTrade> Trades, int RequestId) : DeclaredPacket(PacketId.GetOwnWebTradesReply);

public sealed record GetWebTrade(int CharacterId, long SerialNumber, int RequestId) : DeclaredPacket(PacketId.GetWebTrade);

public sealed record GetWebTradeReply(
    int Result, long SerialNumber, WebTradeDetails Details, int RequestId) : DeclaredPacket(PacketId.GetWebTradeReply);

public sealed record WebTradeDetails(
    WebTrade Trade, StoredItem Item, long SerialNumber, int Unknown1, int Unknown2, string CharacterName, byte Class, short Level,
    int Unknown3, int Unknown4, int Unknown5, int Unknown6);

public sealed record UpdateWebTrade(long SerialNumber, int CharacterId, int RequestId) : DeclaredPacket(PacketId.UpdateWebTrade);

public sealed record UpdateWebTradeReply(
    int Result, long SerialNumber, WebTrade Trade, int RequestId) : DeclaredPacket(PacketId.UpdateWebTradeReply);

public sealed record PostCharacterTrade(
    int CharacterId, int Price, int ShelfLife, int Unknown1, int Unknown2, int RequestId) : DeclaredPacket(PacketId.PostCharacterTrade);

public sealed record CancelCharacterTrade(int CharacterId, int Unknown1, int RequestId) : DeclaredPacket(PacketId.CancelCharacterTrade);

public sealed record GetCharacterTrade(int CharacterId, int Unknown1, int RequestId) : DeclaredPacket(PacketId.GetCharacterTrade);

public sealed record GetSystemAuctions(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetSystemAuctions);

public sealed record GetSystemAuctionItems(
    int CharacterId, IReadOnlyList<uint> Indexes, int RequestId) : DeclaredPacket(PacketId.GetSystemAuctionItems);

public sealed record GetSystemAuctionItemsReply(
    IReadOnlyList<uint> Indexes, IReadOnlyList<StoredItem> Items, int RequestId) : DeclaredPacket(PacketId.GetSystemAuctionItemsReply);

public sealed record GetSystemAuctionAccount(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetSystemAuctionAccount);

public sealed record BidOnSystemAuction(
    int CharacterId, int AuctionId, int Price, int RequestId) : DeclaredPacket(PacketId.BidOnSystemAuction);

public sealed record BidOnSystemAuctionReply(
    int Result, int Cash, SystemAuction Auction, int RequestId) : DeclaredPacket(PacketId.BidOnSystemAuctionReply);

public sealed record SystemAuction(
    int AuctionId, int Index, int ItemId, int Count, int StartsAt, int EndsAt, int StartPrice, int BidPrice, int BidderId, int Unknown1,
    int Unknown2, int Unknown3);

public sealed record TransferSystemAuctionCash(
    int CharacterId, bool IsWithdrawal, int Cash, int RequestId, byte[] Data) : DeclaredPacket(PacketId.TransferSystemAuctionCash);

public sealed record TransferSystemAuctionCashReply(
    int Result, int Cash, int RequestId) : DeclaredPacket(PacketId.TransferSystemAuctionCashReply);
