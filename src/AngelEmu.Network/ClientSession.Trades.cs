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
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>Trades with other players.</summary>
internal sealed partial class ClientSession
{
    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleTrade(RawPacket packet)
    {
        int id = _character!.Id;
        switch (packet.Id)
        {
            case PacketId.TradeStart:
                world.AskToTrade(id, this, TradeStartRequest.Parse(packet.Body).PartnerId);
                return true;

            case PacketId.TradeQuestion:
                TradeAnswer answer = TradeAnswer.Parse(packet.Body);
                world.AnswerTrade(id, this, answer.Number, answer.Result == 0);
                return true;

            case PacketId.AddToTrade or PacketId.RemoveFromTrade or PacketId.MoveInTrade
                or PacketId.AcceptTrade or PacketId.ConfirmTrade or PacketId.CancelTrade:
                HandleTrade(packet.Id, TradeRequest.Parse(packet.Id, packet.Body));
                return true;

            default:
                return false;
        }
    }

    private void HandleTrade(PacketId step, TradeRequest request)
    {
        int id = _character!.Id;
        switch (step)
        {
            case PacketId.AddToTrade:
                lock (_stateLock)
                    Offer(request);
                break;

            case PacketId.RemoveFromTrade:
                world.RemoveFromTrade(id, this, request.TradeId, request.Item, request.Money);
                break;

            case PacketId.MoveInTrade:
                lock (_stateLock)
                    MoveInTrade(request);
                break;

            case PacketId.AcceptTrade:
                if (world.AcceptTrade(id, this, request.TradeId) is World.Trade accepted)
                    world.ShowAccepted(id, accepted, Exchange(accepted, false));
                break;

            case PacketId.ConfirmTrade:
                if (world.ConfirmTrade(id, this, request.TradeId) is World.Trade trade)
                {
                    bool done = Exchange(trade, true);
                    if (done)
                        trade.Post(new TradeStepReply(PacketId.ConfirmTradeReply, TradeResult.Done, trade.Id, id));
                    trade.Post(new TradeEnd(trade.Id, done, id));
                }
                break;

            case PacketId.CancelTrade:
                world.CancelTrade(id, this, request.TradeId);
                break;
        }
    }

    private void Offer(TradeRequest request)
    {
        TradedItem item = request.Item;
        BagItem? owned = item.Template == 0 ? null : _inventory!.Find(Bag.Inventory, item.Slot);
        bool isAllowed = owned?.Template == item.Template && catalog.FindItem(item.Template)?.Flags.HasFlag(ItemFlags.CannotTrade) == false;
        world.AddToTrade(_character!.Id, this, request.TradeId, item with { Data = owned?.Data ?? [], Expires = owned?.Expires ?? 0 }, isAllowed ? owned!.Count : 0,
            request.Money, _character.Money);
    }

    private void MoveInTrade(TradeRequest request)
    {
        TradedItem item = request.Item;
        int id = _character!.Id;
        // The client exchanges the slots when the items are different.
        bool moved = !world.IsOffered(id, this, item.Slot) && !world.IsOffered(id, this, request.TargetSlot)
            && (_inventory!.TryMove(item.Slot, request.TargetSlot, item.Count) || _inventory.TryExchange(item.Slot, request.TargetSlot));
        if (moved)
            characters.Update(_character);
        Post(new MoveInTradeReply(moved, request.TradeId, id, (byte)item.Slot, item.Count, request.TargetSlot));
    }

    /// <param name="keep">Else it only checks if it is possible.</param>
    /// <returns>False when something is missing or does not fit, and nothing changed.</returns>
    private bool Exchange(World.Trade trade, bool keep)
    {
        World.TradeSide first = trade.First, second = trade.Second;
        ClientSession one = first.Session, other = second.Session;
        // Always in the same order, since other trades may be doing the same.
        (ClientSession before, ClientSession after) = first.CharacterId < second.CharacterId ? (one, other) : (other, one);
        lock (before._stateLock)
        {
            lock (after._stateLock)
            {
                if (one._character?.Id != first.CharacterId || other._character?.Id != second.CharacterId || !one._inWorld || !other._inWorld)
                    return false;
                Character giver = one._character, taker = other._character;
                Inventory.Exchanged? ofFirst = one._inventory!.PrepareExchange([.. first.Items.Values], [.. second.Items.Values]);
                Inventory.Exchanged? ofSecond = other._inventory!.PrepareExchange([.. second.Items.Values], [.. first.Items.Values]);
                if (ofFirst == null || ofSecond == null
                    || !CanReceive(giver, first.Money, second.Money) || !CanReceive(taker, second.Money, first.Money))
                    return false;
                if (!keep)
                    return true;

                // The fights also give money at any moment, but never take it.
                one._inventory.Apply(ofFirst);
                other._inventory.Apply(ofSecond);
                one.ChangeMoney(second.Money - first.Money);
                other.ChangeMoney(first.Money - second.Money);
                characters.Update(giver, taker);
                one.ShowExchanged(first, second.Money, ofFirst);
                other.ShowExchanged(second, first.Money, ofSecond);
                return true;
            }
        }

        static bool CanReceive(Character character, int given, int received)
        {
            return character.Money >= given && character.Money - (long)given + received <= MoneyData.Limit;
        }
    }

    private void ChangeMoney(int difference)
    {
        lock (_moneyLock)
            _character!.Money = (int)Math.Clamp(_character.Money + (long)difference, 0, MoneyData.Limit);
    }

    // TODO: find in a capture which message the items have. This one works, but 0x51 is the one made for trades.
    private void ShowExchanged(World.TradeSide given, int money, Inventory.Exchanged result)
    {
        List<GameData> changes = [
            .. given.Items.Values.Select(i => new ItemLostData(Bag.Inventory, (byte)i.Slot, i.Count, i.Template, ItemLostReason.Dropped)),
            .. result.Received];
        if (money > 0)
            changes.Add(new MoneyTradedData(money));
        changes.Add(new MoneyData(_character!.Money));
        Post(new GameDataPacket([.. changes]));
    }
}
