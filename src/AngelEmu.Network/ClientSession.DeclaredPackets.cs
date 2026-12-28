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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>
/// The packets known only from the client's code, about features that don't
/// exist here yet. The lists are answered as empty, and the others only logged.
/// </summary>
internal sealed partial class ClientSession
{
    private async Task HandleDeclaredAsync(RawPacket packet, CancellationToken cancellation)
    {
        DeclaredPacket? declared;
        try
        {
            declared = DeclaredPacket.Parse(packet.Id, packet.Body);
        }
        catch (InvalidDataException exception)
        {
            logger.LogWarning("Packet 0x{Id:X2} ({Name}) is not in the format of the client's code: {Error} {Body}",
                (uint)packet.Id, packet.Id, exception.Message, DescribeBody(packet));
            return;
        }

        if (declared == null)
            LogUnsupported(packet);
        else if (AnswerWithNothing(declared) is ServerPacket answer)
            await SendAsync(answer, cancellation);
        else
            logger.LogWarning("Packet 0x{Id:X2} is not supported yet, ignoring: {Packet}", (uint)packet.Id, declared);
    }

    private async Task HandleDeclaredAsync(GameDataRequest request, CancellationToken cancellation)
    {
        DeclaredRequest? declared = null;
        string? error = null;
        try
        {
            declared = DeclaredRequest.Parse(request);
        }
        catch (InvalidDataException exception)
        {
            error = exception.Message;
        }

        if (declared is IPacketCarrier carrier)
        {
            await HandleDeclaredAsync(new RawPacket((PacketId)carrier.PacketId, carrier.Body), cancellation);
            return;
        }

        // The client repeats some of them every second.
        if (!_unsupported.Add(request.Id))
            return;
        if (declared != null)
            logger.LogWarning("Game message 0x{Id:X2} is not supported yet, ignoring: {Message}", request.Id, declared);
        else if (error != null)
            logger.LogWarning("Game message 0x{Id:X2} is not in the format of the client's code: {Error} {Data}",
                request.Id, error, DeclaredRequest.HasSecrets(request.Id) ? "(hidden)" : Convert.ToHexString(request.Data));
        else
            logger.LogWarning("Game message 0x{Id:X2} is not supported yet, ignoring: {Data}", request.Id, Convert.ToHexString(request.Data));
    }

    /// <returns>Null when the packet doesn't ask for a list. Not confirmed with a recorded session.</returns>
    private static ServerPacket? AnswerWithNothing(DeclaredPacket packet) => packet switch
    {
        GetAuctions p => new GetAuctionsReply(p.CharacterId, p.Category, 0, []),
        GetOwnAuctions p => new GetOwnAuctionsReply(0, p.CharacterId, []),
        GetWebTrades p => new GetWebTradesReply(p.Category, 0, [], p.RequestId),
        GetOwnWebTrades p => new GetOwnWebTradesReply(p.IsSeller, 0, [], p.RequestId),
        GetCashOrders => new GetCashOrdersReply(0, [], []),
        GetPointSales => new GetPointSalesReply(0, []),
        FindPointSales => new FindPointSalesReply(0, []),
        GetPlayerShops p => new GetPlayerShopsReply(p.Page, []),
        FindPlayerShopItem p => new FindPlayerShopItemReply(p.Page, [], p.IsForSale, 0),
        GetOwnRelicSales p => new GetOwnRelicSalesReply(p.CharacterId, []),
        FindRelicSales p => new FindRelicSalesReply(p.ItemId, []),
        GetRelicSaleRecords p => new GetRelicSaleRecordsReply(p.CharacterId, []),
        GetRelicSales p => new GetRelicSalesReply(p.CharacterId, []),
        SearchRelicSales p => new SearchRelicSalesReply(p.CharacterId, []),
        GetRanking p => new GetRankingReply(0, p.CharacterId, p.Kind, []),
        GetFlowerRanking p => new GetFlowerRankingReply(0, p.CharacterId, []),
        GetLeagueRanking p => new GetLeagueRankingReply(0, [], p.RequestId),
        GetArenaPlayerRanking p => new GetArenaPlayerRankingReply(0, p.CharacterId, 0, [], p.TeamType),
        GetArenaTeamRanking p => new GetArenaTeamRankingReply(0, p.CharacterId, 0, p.TeamType, []),
        GetMasterRanking p => new GetMasterRankingReply(0, p.CharacterId, []),
        GetMastersAvailable p => new GetMastersAvailableReply(0, p.CharacterId, p.Page, []),
        GetMasterApplications p => new GetMasterApplicationsReply(0, p.CharacterId, 0, []),
        GetFormerApprentices p => new GetFormerApprenticesReply(0, p.CharacterId, []),
        GetFieldBattles p => new GetFieldBattlesReply(0, p.CharacterId, new FieldBattles(p.FactionId, new Dictionary<uint, FieldBattle>(), [], 0, 0), []),
        // With 0, the client thinks that the faction takes part in them.
        GetCrossBattles p => new GetCrossBattlesReply(1, p.CharacterId, 0, new CrossBattles(p.FactionId, p.ServerId, "", 0, "", 0,
            new Dictionary<int, CrossBattle>(), [], 0, 0, 0), new Dictionary<long, byte[]>()),
        GetResourceBattleRecords p => new GetResourceBattleRecordsReply(0, [], p.RequestId),
        GetSharedRooms p => new GetSharedRoomsReply([], p.CharacterId, p.Page, 0),
        FindProfiles p => new FindProfilesReply(0, [], p.RequestId),
        _ => null
    };

    /// <summary>What can be in the log, which must not have passwords.</summary>
    private string DescribeBody(RawPacket packet)
    {
        bool isSecret = packet.Id == PacketId.Login || DeclaredPacket.HasSecrets(packet.Id);
        if (packet.Id == PacketId.GameDataRequest && _account != null)
        {
            try
            {
                ushort id = GameDataRequest.Parse(packet.Body, _account.Id).Id;
                isSecret = id == GameDataRequest.CheckStoragePassword || DeclaredRequest.HasSecrets(id);
            }
            catch (InvalidDataException)
            {
                // Whoever handles it reports that.
            }
        }
        return isSecret ? "(hidden)" : Convert.ToHexString(packet.Body);
    }
}
