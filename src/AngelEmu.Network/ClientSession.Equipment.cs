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

    /// <returns>How many arrows and others the weapon spends each time, when there are.</returns>
    private byte GetSpentAmmunition()
    {
        return _inventory!.Find(Bag.Equipment, Inventory.WeaponSlot) is BagItem weapon && catalog.FindItem(weapon.Template) is { Ammunition: not 0 }
            && _inventory.Find(Bag.Equipment, Inventory.AmmunitionSlot) != null ? (byte)1 : (byte)0;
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
