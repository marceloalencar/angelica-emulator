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
    // TODO: the page of the events, with another currency, and the items that disappear after some time.
    private void BuyWithCash(CashPurchase[] purchases)
    {
        Character character = _character!;
        foreach (CashPurchase purchase in purchases)
        {
            // The position in the shop, or the number of the offer.
            CashShopOffer? offer = catalog.CashShop.ElementAtOrDefault(purchase.Index) is CashShopOffer at && at.Template == purchase.Template
                ? at : catalog.CashShop.FirstOrDefault(o => o.Id == purchase.Index && o.Template == purchase.Template);
            CashShopOption? option = offer?.Options.ElementAtOrDefault(purchase.Option);
            if (purchase.Count is <= 0 or > 99 || option is not { Price: > 0 } || option.Lasts != TimeSpan.Zero
                || (long)option.Price * purchase.Count > accounts.GetCash(_account!.Id)
                || _inventory!.TryAdd(offer!.Template, offer.Count * purchase.Count) is not List<ItemReceivedData> received)
            {
                logger.LogInformation("Character {Name} could not buy {Purchase} with cash", character.Name, purchase);
                Post(new GameDataPacket(new CashPurchaseFailedData((ushort)purchase.Index)));
                continue;
            }
            accounts.TryPayWithCash(_account.Id, option.Price * purchase.Count);
            characters.Update(character);
            Post(new GameDataPacket([.. received, new CashData(accounts.GetCash(_account.Id))]));
        }
    }
}
