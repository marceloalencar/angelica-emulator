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

namespace AngelEmu.Network;

/// <summary>What the characters exchange directly with each other.</summary>
internal sealed partial class World
{
    // As many as the client has space for.
    private const int MaxTradedItems = 24;

    private readonly Dictionary<int, Trade> _trades = [];
    private int _lastTrade;

    public void AskToTrade(int characterId, ClientSession session, int partnerId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            if (player.Trade != null || player.Fighter.IsDead || player.Visible.FirstOrDefault(v => v.Id == partnerId) is not { Trade: null, Fighter.IsDead: false } partner)
            {
                session.Post(new TradeStartReply(false, 0, 0));
                return;
            }
            // Who asked is the number of the question, since there is only one at a time for the same player.
            if (TryAsk(AskedFor.Trade, player, partner))
                partner.Session.Post(new TradeQuestion(characterId, partnerId, characterId));
        }
    }

    public void AnswerTrade(int characterId, ClientSession session, int askingId, bool accepted)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !TryTakeAnswer(AskedFor.Trade, askingId, characterId, out _)
                || !_characters.TryGetValue(askingId, out Presence? asking))
                return;
            if (!accepted || !player.Visible.Contains(asking) || player.Trade != null || asking.Trade != null
                || player.Fighter.IsDead || asking.Fighter.IsDead)
            {
                asking.Session.Post(new TradeStartReply(false, 0, accepted ? 0 : characterId));
                if (accepted)
                    session.Post(new TradeStartReply(false, 0, 0));
                return;
            }
            Trade trade = new(++_lastTrade, new TradeSide(askingId, asking.Session), new TradeSide(characterId, session));
            _trades.Add(trade.Id, trade);
            asking.Trade = player.Trade = trade;
            asking.Session.Post(new TradeStartReply(true, trade.Id, characterId));
            session.Post(new TradeStartReply(true, trade.Id, askingId));
        }
    }

    /// <param name="item">What the character really has there, with the count to offer.</param>
    /// <param name="available">How many it has in the slot.</param>
    /// <param name="money">To add, up to <paramref name="funds"/> in total.</param>
    public void AddToTrade(int characterId, ClientSession session, int tradeId, TradedItem item, int available, int money, int funds)
    {
        lock (_lock)
        {
            if (FindTrade(characterId, session, tradeId) is not (Trade trade, TradeSide side))
                return;
            TradedItem? offered = side.Items.GetValueOrDefault(item.Slot);
            long count = (long)(offered?.Count ?? 0) + item.Count;
            bool hasItem = item.Template != 0;
            if (money < 0 || side.Money + (long)money > funds
                || hasItem && (item.Count <= 0 || count > available || offered == null && side.Items.Count >= MaxTradedItems)
                || !hasItem && money == 0)
            {
                session.Post(new TradeChangedReply(PacketId.AddToTradeReply, TradeResult.NotAllowed, tradeId, characterId, item, money));
                return;
            }
            if (hasItem)
                side.Items[item.Slot] = item with { Count = (int)count };
            side.Money += money;
            trade.Reopen();
            trade.Post(new TradeChangedReply(PacketId.AddToTradeReply, TradeResult.Success, tradeId, characterId, item, money));
        }
    }

    public void RemoveFromTrade(int characterId, ClientSession session, int tradeId, TradedItem item, int money)
    {
        lock (_lock)
        {
            if (FindTrade(characterId, session, tradeId) is not (Trade trade, TradeSide side))
                return;
            TradedItem? offered = side.Items.GetValueOrDefault(item.Slot);
            bool hasItem = item.Template != 0;
            if (money < 0 || money > side.Money || !hasItem && money == 0
                || hasItem && (offered?.Template != item.Template || item.Count <= 0 || item.Count > offered.Count))
            {
                session.Post(new TradeChangedReply(PacketId.RemoveFromTradeReply, TradeResult.NotAllowed, tradeId, characterId, item, money));
                return;
            }
            if (hasItem && item.Count == offered!.Count)
                side.Items.Remove(item.Slot);
            else if (hasItem)
                side.Items[item.Slot] = offered! with { Count = offered.Count - item.Count };
            side.Money -= money;
            trade.Reopen();
            trade.Post(new TradeChangedReply(PacketId.RemoveFromTradeReply, TradeResult.Success, tradeId, characterId, item, money));
        }
    }

    /// <summary>If a slot of the bag can change while the character trades.</summary>
    public bool IsOffered(int characterId, ClientSession session, int slot)
    {
        lock (_lock)
            return Find(characterId, session) is { Trade: Trade trade } && trade.SideOf(characterId).Items.ContainsKey(slot);
    }

    /// <summary>The character accepts what is there.</summary>
    /// <returns>The trade when both did, to check if everything fits.</returns>
    public Trade? AcceptTrade(int characterId, ClientSession session, int tradeId)
    {
        lock (_lock)
        {
            if (FindTrade(characterId, session, tradeId) is not (Trade trade, TradeSide side))
                return null;
            side.IsAccepted = true;
            if (trade.First.IsAccepted && trade.Second.IsAccepted)
                return trade;
            trade.Post(new TradeStepReply(PacketId.AcceptTradeReply, TradeResult.OneAccepted, tradeId, characterId));
            return null;
        }
    }

    /// <summary>After <see cref="AcceptTrade"/>.</summary>
    /// <param name="fits">Else they must change something.</param>
    public void ShowAccepted(int characterId, Trade trade, bool fits)
    {
        lock (_lock)
        {
            if (!_trades.ContainsKey(trade.Id))
                return;
            if (!fits)
                trade.Reopen();
            trade.Post(new TradeStepReply(PacketId.AcceptTradeReply, fits ? TradeResult.BothAccepted : TradeResult.NoRoom, trade.Id, characterId));
        }
    }

    /// <summary>The last step, after both accepted.</summary>
    /// <returns>The trade when both confirmed. It already ended, so nobody can change it.</returns>
    public Trade? ConfirmTrade(int characterId, ClientSession session, int tradeId)
    {
        lock (_lock)
        {
            if (FindTrade(characterId, session, tradeId) is not (Trade trade, TradeSide side)
                || !trade.First.IsAccepted || !trade.Second.IsAccepted)
                return null;
            side.IsConfirmed = true;
            if (!trade.First.IsConfirmed || !trade.Second.IsConfirmed)
            {
                trade.Post(new TradeStepReply(PacketId.ConfirmTradeReply, TradeResult.OneConfirmed, tradeId, characterId));
                return null;
            }
            Forget(trade);
            return trade;
        }
    }

    public void CancelTrade(int characterId, ClientSession session, int tradeId)
    {
        lock (_lock)
        {
            if (FindTrade(characterId, session, tradeId) is not (Trade trade, _))
                return;
            Forget(trade);
            trade.Post(new TradeStepReply(PacketId.CancelTradeReply, TradeResult.Success, tradeId, characterId));
            trade.Post(new TradeEnd(tradeId, true, characterId));
        }
    }

    /// <summary>Something happened to the character, so it cannot continue.</summary>
    private void BreakTrade(Presence player)
    {
        if (player.Trade is not Trade trade)
            return;
        Forget(trade);
        trade.Post(new TradeEnd(trade.Id, false, player.Id));
    }

    private void Forget(Trade trade)
    {
        _trades.Remove(trade.Id);
        foreach (Presence player in _characters.Values.Where(c => c.Trade == trade))
            player.Trade = null;
    }

    private (Trade, TradeSide)? FindTrade(int characterId, ClientSession session, int tradeId)
    {
        return Find(characterId, session) is { Trade: Trade trade } && trade.Id == tradeId ? (trade, trade.SideOf(characterId)) : null;
    }

    public sealed class Trade(int id, TradeSide first, TradeSide second)
    {
        public int Id { get; } = id;
        public TradeSide First { get; } = first;
        public TradeSide Second { get; } = second;

        public TradeSide SideOf(int characterId) => First.CharacterId == characterId ? First : Second;

        /// <summary>Both must accept it again.</summary>
        public void Reopen() => First.IsAccepted = Second.IsAccepted = First.IsConfirmed = Second.IsConfirmed = false;

        public void Post(ServerPacket packet)
        {
            First.Session.Post(packet);
            Second.Session.Post(packet);
        }
    }

    /// <summary>What one of the characters gives.</summary>
    public sealed class TradeSide(int characterId, ClientSession session)
    {
        public int CharacterId { get; } = characterId;
        public ClientSession Session { get; } = session;

        /// <summary>By slot.</summary>
        public Dictionary<int, TradedItem> Items { get; } = [];
        public int Money { get; set; }
        public bool IsAccepted { get; set; }
        public bool IsConfirmed { get; set; }
    }
}
