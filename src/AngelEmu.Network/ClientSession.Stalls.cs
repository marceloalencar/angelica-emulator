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
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>The stalls of the players, and what the others buy there.</summary>
internal sealed partial class ClientSession
{
    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleStall(GameDataRequest request)
    {
        int id = _character!.Id;
        switch (request.Id)
        {
            case GameDataRequest.PrepareStall:
                if (world.CanOpenStall(id, this))
                    Post(new GameDataPacket(new StallAllowedData()));
                else
                    Refuse(RefusalReason.ServiceNotAvailable);
                return true;

            case GameDataRequest.OpenStall:
                lock (_stateLock)
                    OpenStall(OpenStallRequest.Parse(request.Data));
                return true;

            case GameDataRequest.CloseStall:
                world.CloseStall(id, this);
                return true;

            case GameDataRequest.StallNames:
                PacketReader reader = new(request.Data);
                int[] owners = new int[Math.Min(reader.ReadUInt16LittleEndian(), reader.Remaining / 4)];
                for (int i = 0; i < owners.Length; i++)
                    owners[i] = reader.ReadInt32LittleEndian();
                world.ShowStallNames(id, this, owners);
                return true;

            case GameDataRequest.NpcServiceContent when new PacketReader(request.Data).ReadInt32LittleEndian() == NpcServiceRequest.BuyFromStall:
                world.ShowStall(id, this);
                return true;

            case GameDataRequest.NpcService:
                NpcServiceRequest service = NpcServiceRequest.Parse(request.Data);
                if (service.Service is not (NpcServiceRequest.BuyFromStall or NpcServiceRequest.SellToStall))
                    return false;
                StallDealRequest deal = StallDealRequest.Parse(service.Content);
                if (deal.Deals.Count > 0 && (world.FindVisitedStall(id, this, deal.StallId) is not World.Stall stall
                    || !Deal(stall, deal.Deals, service.Service == NpcServiceRequest.BuyFromStall)))
                {
                    logger.LogInformation("Character {Name} could not deal with stall {Id}", _character.Name, deal.StallId);
                    Refuse(RefusalReason.ItemNotAvailable);
                }
                return true;

            default:
                return false;
        }
    }

    private void OpenStall(OpenStallRequest request)
    {
        Character character = _character!;
        List<StallItem> items = [];
        long cost = 0;
        foreach (StallItem item in request.Items)
        {
            BagItem? owned = item.IsWanted ? null : _inventory!.Find(Bag.Inventory, item.Slot);
            if (item.Count <= 0 || item.Price <= 0 || catalog.FindItem(item.Template)?.Flags.HasFlag(ItemFlags.CannotTrade) != false
                || !item.IsWanted && (owned?.Template != item.Template || owned.Count < item.Count || items.Exists(i => i.Slot == item.Slot)))
            {
                Refuse(RefusalReason.ItemNotAvailable);
                return;
            }
            cost += item.IsWanted ? (long)item.Price * item.Count : 0;
            items.Add(item with { Data = owned?.Data ?? [] });
        }
        if (cost > character.Money)
            Refuse(RefusalReason.NotEnoughMoney);
        else if (items.Count == 0 || !world.OpenStall(character.Id, this, request.Name, items))
            Refuse(RefusalReason.ServiceNotAvailable);
    }

    /// <summary>All or nothing. Must not be called with any state locked.</summary>
    private bool Deal(World.Stall stall, IReadOnlyList<StallDeal> deals, bool isPurchase)
    {
        ClientSession owner = stall.Session;
        int id = _character!.Id;
        (ClientSession before, ClientSession after) = id < stall.OwnerId ? (this, owner) : (owner, this);
        lock (before._stateLock)
        {
            lock (after._stateLock)
            {
                // It may have been closed or sold meanwhile.
                if (world.FindVisitedStall(id, this, stall.Id) != stall || owner._character?.Id != stall.OwnerId || !owner._inWorld || !_inWorld)
                    return false;
                (ClientSession seller, ClientSession buyer) = isPurchase ? (owner, this) : (this, owner);

                List<TradedItem> given = [];
                List<StallDeal> done = [];
                long price = 0;
                foreach (StallDeal deal in deals)
                {
                    if (FindPlace(deal) is not (ushort position, ushort slot) || done.Exists(d => d.Position == position))
                        return false;
                    done.Add(deal with { Position = position });
                    given.Add(new TradedItem(slot, deal.Template, deal.Count, seller._inventory!.Find(Bag.Inventory, slot)?.Data ?? []));
                    price += (long)stall.Items[position].Price * deal.Count;
                }
                if (price > buyer._character!.Money || price + seller._character!.Money > MoneyData.Limit
                    || seller._inventory!.PrepareExchange(given, []) is not Inventory.Exchanged ofSeller
                    || buyer._inventory!.PrepareExchange([], given) is not Inventory.Exchanged ofBuyer)
                    return false;

                seller._inventory.Apply(ofSeller);
                buyer._inventory.Apply(ofBuyer);
                seller.ChangeMoney((int)price);
                buyer.ChangeMoney((int)-price);
                characters.Update(seller._character, buyer._character);
                world.ChangeStall(id, this, stall, done);
                seller.Post(new GameDataPacket([
                    .. given.Select(i => isPurchase ? (GameData)new StallItemSoldData((ushort)i.Slot, id, i.Count, i.Template)
                        : new ItemLostData(Bag.Inventory, (byte)i.Slot, i.Count, i.Template, ItemLostReason.Dropped)),
                    new MoneyData(seller._character.Money)]));
                buyer.Post(new GameDataPacket(new ItemsPurchasedData((int)price, [.. ofBuyer.Received.Select(
                    r => new PurchasedItem(r.Template, r.Count, r.Slot, (byte)done.Find(d => d.Template == r.Template).Position))], true),
                    new MoneyData(buyer._character.Money)));
                return true;
            }
        }

        // The position in the stall and the slot of the item. When selling, it is not sure which of the two numbers is which.
        (ushort Position, ushort Slot)? FindPlace(StallDeal deal)
        {
            foreach ((ushort position, ushort other) in new[] { (deal.Position, deal.Other), (deal.Other, deal.Position) })
            {
                if (position < stall.Items.Count && stall.Items[position] is StallItem item && item.Template == deal.Template
                    && item.IsWanted != isPurchase && deal.Count > 0 && item.Count >= deal.Count
                    && (isPurchase || _inventory!.Find(Bag.Inventory, other)?.Template == deal.Template))
                    return (position, isPurchase ? item.Slot : other);
                if (isPurchase)
                    break;
            }
            return null;
        }
    }
}
