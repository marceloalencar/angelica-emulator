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

/// <summary>Items, equipment and money.</summary>
internal sealed partial class ClientSession
{
    private readonly Lock _moneyLock = new();
    private Inventory? _inventory;
    private readonly Dictionary<int, long> _nextPotion = [];

    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleItems(GameDataRequest request)
    {
        PacketReader reader = new(request.Data);
        Character character = _character!;
        Inventory inventory = _inventory!;
        switch (request.Id)
        {
            case GameDataRequest.PickUp:
                world.PickUp(character.Id, this, reader.ReadInt32LittleEndian(), Keep);
                break;

            case GameDataRequest.ItemDetails:
                Bag bag = (Bag)reader.ReadByte();
                ShowDetails(bag, [reader.ReadByte()]);
                break;

            case GameDataRequest.BagDetails:
                // The client also asks for bags that do not exist here.
                Bag whole = (Bag)reader.ReadByte();
                if (Enum.IsDefined(whole))
                    Post(new GameDataPacket(inventory.Describe(whole)));
                break;

            case GameDataRequest.ExchangeItems:
                byte slot = reader.ReadByte();
                byte other = reader.ReadByte();
                if (inventory.TryExchange(slot, other))
                    Post(new GameDataPacket(new ItemsExchangedData(slot, other)));
                Unlock(Bag.Inventory, slot, other);
                break;

            case GameDataRequest.MoveItem:
                byte from = reader.ReadByte();
                byte to = reader.ReadByte();
                int moved = reader.ReadInt32LittleEndian();
                if (inventory.TryMove(from, to, moved))
                    Post(new GameDataPacket(new ItemMovedData(from, to, moved)));
                Unlock(Bag.Inventory, from, to);
                break;

            case GameDataRequest.DropItem:
                byte dropped = reader.ReadByte();
                Drop(Bag.Inventory, dropped, reader.ReadInt32LittleEndian());
                Unlock(Bag.Inventory, dropped);
                break;

            case GameDataRequest.DropEquipment:
                byte droppedEquipment = reader.ReadByte();
                Drop(Bag.Equipment, droppedEquipment, 1);
                Unlock(Bag.Equipment, droppedEquipment);
                break;

            case GameDataRequest.Equip:
                byte worn = reader.ReadByte();
                byte place = reader.ReadByte();
                Equip(worn, place);
                Unlock(Bag.Inventory, worn);
                Unlock(Bag.Equipment, place);
                break;

            case GameDataRequest.ExchangeEquipment:
                byte equipped = reader.ReadByte();
                byte otherEquipped = reader.ReadByte();
                if (inventory.TryExchangeEquipment(equipped, otherEquipped))
                {
                    Post(new GameDataPacket(new EquipmentExchangedData(equipped, otherEquipped)));
                    ShowEquipment();
                }
                Unlock(Bag.Equipment, equipped, otherEquipped);
                break;

            case GameDataRequest.UseItem:
                UseItemRequest use = UseItemRequest.Parse(request.Data);
                UseItem(use);
                Unlock(use.Bag, (ushort)use.Slot);
                break;

            case GameDataRequest.ReviveInTown:
                Position town = catalog.FindTown(PositionOf(character)) ?? StartPosition;
                if (world.Revive(character.Id, this, town))
                    Teleport(town);
                break;

            default:
                return false;
        }
        characters.Update(character);
        return true;
    }

    private void ShowDetails(Bag bag, byte[] slots)
    {
        if (!Enum.IsDefined(bag))
            return;
        foreach (byte slot in slots)
        {
            if (_inventory!.Find(bag, slot) is BagItem item)
                Post(new GameDataPacket(new ItemDetailsData(bag, item)));
        }
    }

    /// <summary>After every request that changes slots, even if it was refused.</summary>
    private void Unlock(Bag bag, params ushort[] slots)
    {
        if (slots.Length > 0)
            Post(new GameDataPacket([.. slots.Select(s => new SlotUnlockedData(bag, s))]));
    }

    private GameDataPacket? Keep(int template, int count)
    {
        return _inventory!.TryAdd(template, count) is List<ItemReceivedData> received ? new GameDataPacket([.. received]) : null;
    }

    private void Drop(Bag bag, byte slot, int count)
    {
        if (_inventory!.TryRemove(bag, slot, count) is not BagItem item)
            return;
        Post(new GameDataPacket(new ItemLostData(bag, slot, count, item.Template, ItemLostReason.Dropped)));
        world.Drop(_character!.Id, this, item.Template, count);
        if (bag == Bag.Equipment)
            ShowEquipment();
    }

    private void Equip(byte slot, byte equipmentSlot)
    {
        Character character = _character!;
        Inventory inventory = _inventory!;
        if (!inventory.TryEquip(slot, equipmentSlot, new CharacterInfo(character.Info).Class, catalog.Rules.GetStats(character)))
        {
            logger.LogInformation("Character {Name} cannot use the item in slot {Slot} as equipment {Equipment}", character.Name, slot, equipmentSlot);
            return;
        }
        Post(new GameDataPacket(new ItemEquippedData(slot, equipmentSlot,
            inventory.Find(Bag.Inventory, slot)?.Count ?? 0, inventory.Find(Bag.Equipment, equipmentSlot)?.Count ?? 0)));
        ShowEquipment();
    }

    /// <summary>After it changed.</summary>
    private void ShowEquipment()
    {
        StopAttack();
        UpdateStats();
        PostStatus();
        world.ShowToOthers(_character!.Id, this, DescribeEquipment(_character.Id, _inventory!));
    }

    private void UpdateStats()
    {
        Character character = _character!;
        CharacterStats stats = catalog.Rules.GetStats(character, _inventory!.Equipment);
        world.Change(character.Id, this, fighter =>
        {
            fighter.Update(stats, character.Level);
            fighter.EquipmentChecksum = _inventory.EquipmentChecksum;
        });
        PostInWorld(character, new GameDataPacket(new OwnPropertiesData(stats, _fighter!.Health)));
    }

    private static EquipmentData DescribeEquipment(int characterId, Inventory inventory)
    {
        return new EquipmentData(characterId, inventory.EquipmentChecksum, inventory[Bag.Equipment].ToDictionary(i => i.Slot, i => i.Template));
    }

    private void UseItem(UseItemRequest request)
    {
        // TODO: scrolls, food, boxes and everything else.
        if (request.Bag != Bag.Inventory || _inventory!.Find(Bag.Inventory, request.Slot) is not BagItem item || item.Template != request.Template
            || catalog.FindItem(item.Template) is not { Kind: ItemKind.Potion } info || _character!.Level < info.Level)
        {
            logger.LogInformation("Item {Template} cannot be used yet", request.Template);
            return;
        }
        long now = Environment.TickCount64;
        if (now < _nextPotion.GetValueOrDefault(info.CooldownId) || !world.Change(_character.Id, this, fighter =>
        {
            fighter.Health = Math.Min(fighter.Stats.Health, fighter.Health + info.Health);
            fighter.Mana = Math.Min(fighter.Stats.Mana, fighter.Mana + info.Mana);
        }))
            return;
        _nextPotion[info.CooldownId] = now + (long)info.Cooldown.TotalMilliseconds;
        _inventory.TryRemove(Bag.Inventory, request.Slot, 1);
        Post(new GameDataPacket(new ItemLostData(Bag.Inventory, (byte)request.Slot, 1, item.Template, ItemLostReason.Used)));
        if (info.CooldownId != 0)
            Post(new GameDataPacket(new CooldownData(info.CooldownId, info.Cooldown)));
        PostStatus();
    }

    /// <summary>The attacks run in the background and also give money.</summary>
    private void AddMoney(Character character, long amount)
    {
        if (amount <= 0)
            return;
        lock (_moneyLock)
            character.Money = (int)Math.Min(character.Money + amount, MoneyData.Limit);
        PostInWorld(character, new GameDataPacket(new MoneyData(character.Money)));
    }

    private void Teleport(Position position)
    {
        StopAttack();
        MoveTo(position);
        Post(new GameDataPacket(new OwnPlaceData(position)));
        PostStatus();
        world.Teleport(_character!.Id, this, position);
    }
}
