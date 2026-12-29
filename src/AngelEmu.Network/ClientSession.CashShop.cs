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
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>What the players buy with cash. It belongs to the account, and only who runs the server can add to it.</summary>
internal sealed partial class ClientSession
{
    /// <param name="fromEvents">The page of the events, which has its own offers and currency.</param>
    private void BuyWithCash(IEnumerable<CashPurchase> purchases, bool fromEvents = false)
    {
        Character character = _character!;
        uint account = _account!.Id;
        IReadOnlyList<CashShopOffer> shop = fromEvents ? catalog.EventShop : catalog.CashShop;
        foreach (CashPurchase purchase in purchases)
        {
            // The position in the shop, or the number of the offer.
            CashShopOffer? offer = shop.ElementAtOrDefault(purchase.Index) is CashShopOffer at && at.Template == purchase.Template
                ? at : shop.FirstOrDefault(o => o.Id == purchase.Index && o.Template == purchase.Template);
            CashShopOption? option = offer?.Options.ElementAtOrDefault(purchase.Option);
            if (purchase.Count is <= 0 or > 99 || option is not { Price: > 0 }
                || (long)option.Price * purchase.Count > (fromEvents ? accounts.GetEventCash(account) : accounts.GetCash(account))
                || _inventory!.TryAdd(offer!.Template, offer.Count * purchase.Count, expires: GetEnd(option.Lasts)) is not List<ItemReceivedData> received)
            {
                logger.LogInformation("Character {Name} could not buy {Purchase} with {Currency}", character.Name, purchase, fromEvents ? "event cash" : "cash");
                Post(new GameDataPacket(fromEvents ? new DividendPurchaseFailedData((ushort)purchase.Index, 1) : new CashPurchaseFailedData((ushort)purchase.Index)));
                continue;
            }
            int price = option.Price * purchase.Count;
            if (fromEvents)
                accounts.TryPayWithEventCash(account, price);
            else
                accounts.TryPayWithCash(account, price);
            characters.Update(character);
            Post(new GameDataPacket([.. received, fromEvents ? new DividendData(accounts.GetEventCash(account)) : new CashData(accounts.GetCash(account))]));
        }

        static int GetEnd(TimeSpan lasts)
        {
            return lasts == TimeSpan.Zero ? 0 : (int)Math.Min(int.MaxValue, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (long)lasts.TotalSeconds);
        }
    }
}
