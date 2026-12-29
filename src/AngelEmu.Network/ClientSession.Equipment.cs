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

/// <summary>The equipment wears out in the fights, and the NPCs repair it.</summary>
internal sealed partial class ClientSession
{
    // The client takes the same from what it shows. Each point of the durability is 100 of these.
    private const int WeaponWear = 2;
    private const int ArmorWear = 25;

    /// <summary>After an attack with the weapon.</summary>
    private void WearWeapon(Character character, byte ammunition)
    {
        lock (_stateLock)
        {
            if (!_inWorld || _character != character)
                return;
            if (ammunition > 0)
                _inventory!.TryRemove(Bag.Equipment, Inventory.AmmunitionSlot, ammunition);
            Wear(Inventory.WeaponSlot, WeaponWear);
        }
    }

    /// <summary>After something hit the character. Does not wait for anything.</summary>
    public void WearArmor(int characterId, byte slot)
    {
        _ = Task.Run(() =>
        {
            lock (_stateLock)
            {
                if (_inWorld && _character?.Id == characterId)
                    Wear(slot, ArmorWear);
            }
        });
    }

    private void Wear(int slot, int amount)
    {
        if (!_inventory!.Wear(slot, amount))
            return;
        logger.LogInformation("The equipment of {Name} in slot {Slot} broke", _character!.Name, slot);
        Post(new GameDataPacket(new EquipmentBrokenData((byte)slot)));
        ShowEquipment();
        characters.Update(_character);
    }

    /// <summary>After the charms recovered the character. Does not wait for anything.</summary>
    public void SpendCharms(int characterId, int health, int mana)
    {
        _ = Task.Run(() =>
        {
            lock (_stateLock)
            {
                if (!_inWorld || _character?.Id != characterId)
                    return;
                bool isOver = SpendCharm(Inventory.HealthCharmSlot, health, CooldownData.HealthCharm);
                isOver |= SpendCharm(Inventory.ManaCharmSlot, mana, CooldownData.ManaCharm);
                if (isOver)
                    ShowEquipment();
                characters.Update(_character);
            }
        });
    }

    /// <returns>True when nothing is left.</returns>
    private bool SpendCharm(int slot, int amount, int cooldown)
    {
        if (amount == 0 || _inventory!.FindCharm(slot) is not Charm charm || _inventory.SpendCharm(slot, amount) is not (BagItem item, int left))
            return false;
        Post(new GameDataPacket(new CooldownData(cooldown, charm.Cooldown), left > 0 ? new ItemDetailsData(Bag.Equipment, item)
            : new ItemLostData(Bag.Equipment, (byte)slot, 1, item.Template, ItemLostReason.Used)));
        return left == 0;
    }

    private void SetCharms(Fighter fighter) => fighter.SetCharms(_inventory!.FindCharm(Inventory.HealthCharmSlot), _inventory.FindCharm(Inventory.ManaCharmSlot));

    /// <summary>Takes the items whose time ended. Does not wait for anything.</summary>
    public void RemoveExpired(int characterId)
    {
        _ = Task.Run(() =>
        {
            lock (_stateLock)
            {
                if (_inWorld && _character?.Id == characterId)
                    RemoveExpired();
            }
        });
    }

    private void RemoveExpired()
    {
        List<(Bag Bag, BagItem Item)> expired = _inventory!.RemoveExpired(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (expired.Count == 0)
            return;
        foreach ((Bag bag, BagItem item) in expired)
            logger.LogInformation("The time of item {Template} of {Name} ended", item.Template, _character!.Name);
        // The client does not have the others before opening them.
        GameData[] lost = [.. expired.Where(e => _isStorageOpen || !Inventory.Storages.Contains(e.Bag))
            .Select(e => new ItemLostData(e.Bag, (byte)e.Item.Slot, e.Item.Count, e.Item.Template, ItemLostReason.Expired))];
        if (lost.Length > 0)
            Post(new GameDataPacket(lost));
        if (expired.Exists(e => e.Bag == Bag.Equipment))
            ShowEquipment();
        characters.Update(_character!);
    }

    private void Repair(RepairRequest request)
    {
        Inventory inventory = _inventory!;
        if (request.IsAll)
        {
            int cost = inventory.GetRepairPrice(inventory[Bag.Equipment]);
            if (cost == 0)
                return;
            if (!TryPay(cost))
            {
                Refuse(RefusalReason.NotEnoughMoney);
                return;
            }
            foreach (BagItem item in inventory[Bag.Equipment].ToList())
                inventory.Repair(Bag.Equipment, item);
            Post(new GameDataPacket(new EquipmentRepairedData(cost), new MoneyData(_character!.Money)));
            ShowEquipment();
            return;
        }

        // TODO: the funds of the faction.
        if (request.IsPaidByFaction)
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }

        if (!Enum.IsDefined(request.Bag) || inventory.Find(request.Bag, request.Slot) is not BagItem worn || worn.Template != request.Template)
            return;
        int price = inventory.GetRepairPrice(worn);
        if (price == 0)
            return;
        if (!TryPay(price))
        {
            Refuse(RefusalReason.NotEnoughMoney);
            return;
        }
        inventory.Repair(request.Bag, worn);
        Post(new GameDataPacket(new ItemRepairedData(request.Bag, request.Slot, price), new MoneyData(_character!.Money)));
        if (request.Bag == Bag.Equipment)
            ShowEquipment();
    }
}
