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
using System.Text.Json;
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>The bags of a character. Every change is also written to the character.</summary>
public sealed class Inventory
{
    public const byte InventorySlots = 32;
    public const byte EquipmentSlots = 39;
    public const byte QuestSlots = 64;
    public const int WeaponSlot = 0;

    private readonly Character _character;
    private readonly GameCatalog _catalog;
    private readonly SortedDictionary<int, BagItem>[] _bags = [[], [], []];

    public Inventory(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        foreach (StoredItem item in JsonSerializer.Deserialize<StoredItem[]>(character.Items ?? "[]") ?? [])
            _bags[(int)item.Bag][item.Slot] = new BagItem(item.Slot, item.Template, item.Count, item.Data ?? []);
    }

    public IReadOnlyCollection<BagItem> this[Bag bag] => _bags[(int)bag].Values;

    /// <summary>What the equipment gives. The items that the client's data does not have are left out.</summary>
    public IEnumerable<ItemInfo> Equipment => this[Bag.Equipment].Select(i => _catalog.FindItem(i.Template)).OfType<ItemInfo>();

    /// <summary>Changes with the equipment. 0 when there is none.</summary>
    public ushort EquipmentChecksum
    {
        get
        {
            uint checksum = 0;
            foreach (BagItem item in this[Bag.Equipment])
                checksum = checksum * 31 + (uint)(item.Slot * 65537 + item.Template);
            return this[Bag.Equipment].Count == 0 ? (ushort)0 : (ushort)Math.Max(1, checksum % 65536);
        }
    }

    public BagItem? Find(Bag bag, int slot) => _bags[(int)bag].GetValueOrDefault(slot);

    public BagData Describe(Bag bag) => new(bag, SlotsOf(bag), [.. this[bag]]);

    /// <summary>Without the details, as the official server does for the quest items.</summary>
    public BagContentData DescribeContent(Bag bag) => new(bag, SlotsOf(bag), [.. this[bag]]);

    private static byte SlotsOf(Bag bag)
    {
        return bag switch { Bag.Inventory => InventorySlots, Bag.Equipment => EquipmentSlots, _ => QuestSlots };
    }

    /// <returns>How many of an item there are, in all the slots.</returns>
    public int Count(Bag bag, int template) => this[bag].Where(i => i.Template == template).Sum(i => i.Count);

    /// <summary>Counts a new slot for each stack. The items that the client's data does not have are left out.</summary>
    public bool HasRoomFor(IEnumerable<QuestItem> items)
    {
        return items.Select(i => (Bag: i.IsCommon ? Bag.Inventory : Bag.Quest, i.Count, Info: _catalog.FindItem(i.Template)))
            .Where(i => i.Info != null).GroupBy(i => i.Bag)
            .All(g => g.Sum(i => (i.Count + i.Info!.StackLimit - 1) / i.Info.StackLimit) <= SlotsOf(g.Key) - this[g.Key].Count);
    }

    /// <summary>Puts them with others of the same kind, or in the first empty slots.</summary>
    /// <returns>The slots that changed and how many each one received, or null when they don't fit.</returns>
    public List<ItemReceivedData>? TryAdd(int template, int count, Bag bag = Bag.Inventory)
    {
        List<ItemReceivedData>? received = TryPut(_bags[(int)bag], bag, template, count, null);
        if (received != null)
            Store();
        return received;
    }

    /// <summary>Gives some items and takes others, without changing anything yet.</summary>
    /// <returns>Null when something is missing or does not fit.</returns>
    public Exchanged? PrepareExchange(IReadOnlyCollection<TradedItem> given, IReadOnlyCollection<TradedItem> taken)
    {
        SortedDictionary<int, BagItem> items = new(_bags[(int)Bag.Inventory]);
        foreach (TradedItem item in given)
        {
            if (items.GetValueOrDefault(item.Slot) is not BagItem owned || owned.Template != item.Template || owned.Count < item.Count)
                return null;
            if (owned.Count == item.Count)
                items.Remove(item.Slot);
            else
                items[item.Slot] = owned with { Count = owned.Count - item.Count };
        }
        List<ItemReceivedData> received = [];
        foreach (TradedItem item in taken)
        {
            if (TryPut(items, Bag.Inventory, item.Template, item.Count, item.Data) is not List<ItemReceivedData> changes)
                return null;
            received.AddRange(changes);
        }
        return new Exchanged(items, received);
    }

    public void Apply(Exchanged result)
    {
        _bags[(int)Bag.Inventory] = result.Items;
        Store();
    }

    /// <param name="Items">The whole bag.</param>
    /// <param name="Received">The slots that received something.</param>
    public sealed record Exchanged(SortedDictionary<int, BagItem> Items, List<ItemReceivedData> Received);

    /// <param name="data">Its attributes, or null for a new one.</param>
    private List<ItemReceivedData>? TryPut(SortedDictionary<int, BagItem> items, Bag bag, int template, int count, byte[]? data)
    {
        if (count <= 0 || _catalog.FindItem(template) is not ItemInfo info)
            return null;

        List<ItemReceivedData> received = [];
        int missing = count;
        for (int pass = 0; pass < 2; pass++)
        {
            for (byte slot = 0; slot < SlotsOf(bag) && missing > 0; slot++)
            {
                BagItem? item = items.GetValueOrDefault(slot);
                if (pass == 0 ? item?.Template != template : item != null)
                    continue;
                int added = Math.Min(missing, info.StackLimit - (item?.Count ?? 0));
                if (added <= 0)
                    continue;
                received.Add(new ItemReceivedData(template, added, (item?.Count ?? 0) + added, bag, slot));
                missing -= added;
            }
        }
        if (missing > 0)
            return null;

        foreach (ItemReceivedData change in received)
        {
            items[change.Slot] = new BagItem(change.Slot, template, change.SlotCount,
                items.GetValueOrDefault(change.Slot)?.Data ?? data ?? info.CreateData());
        }
        return received;
    }

    /// <summary>For when the data of an item changes.</summary>
    public BagItem Update(Bag bag, BagItem item)
    {
        Set(bag, item.Slot, item);
        Store();
        return item;
    }

    /// <returns>What was removed, or null when there are not that many.</returns>
    public BagItem? TryRemove(Bag bag, int slot, int count)
    {
        if (count <= 0 || Find(bag, slot) is not BagItem item || item.Count < count)
            return null;
        Set(bag, slot, item with { Count = item.Count - count });
        Store();
        return item with { Count = count };
    }

    /// <summary>From any slot, up to that many.</summary>
    /// <returns>What was removed from each slot.</returns>
    public List<BagItem> RemoveAll(Bag bag, int template, int count)
    {
        List<BagItem> removed = [];
        foreach (BagItem item in this[bag].Where(i => i.Template == template).ToList())
        {
            int part = Math.Min(count, item.Count);
            if (part <= 0)
                break;
            count -= part;
            Set(bag, item.Slot, item with { Count = item.Count - part });
            removed.Add(item with { Count = part });
        }
        Store();
        return removed;
    }

    /// <summary>The slots change places. Any of them may be empty.</summary>
    public bool TryExchange(int slot, int other)
    {
        if (slot is < 0 or >= InventorySlots || other is < 0 or >= InventorySlots || slot == other)
            return false;
        Exchange(Bag.Inventory, slot, Bag.Inventory, other);
        return true;
    }

    /// <summary>Moves some of the items to an empty slot or to one with the same kind.</summary>
    public bool TryMove(int from, int to, int count)
    {
        if (from == to || to is < 0 or >= InventorySlots || count <= 0
            || Find(Bag.Inventory, from) is not BagItem item || item.Count < count)
            return false;
        BagItem? target = Find(Bag.Inventory, to);
        if (target != null && (target.Template != item.Template
            || target.Count + (long)count > (_catalog.FindItem(item.Template)?.StackLimit ?? 1)))
            return false;
        Set(Bag.Inventory, from, item with { Count = item.Count - count });
        Set(Bag.Inventory, to, item with { Slot = to, Count = (target?.Count ?? 0) + count });
        Store();
        return true;
    }

    /// <summary>Exchanges an inventory slot with an equipment slot. Any of them may be empty.</summary>
    /// <param name="stats">Without the item, to know if the character can use it.</param>
    public bool TryEquip(int slot, int equipmentSlot, byte characterClass, Protocol.CharacterStats stats)
    {
        if (slot is < 0 or >= InventorySlots || equipmentSlot is < 0 or >= EquipmentSlots)
            return false;
        if (Find(Bag.Inventory, slot) is BagItem item
            && !(_catalog.FindItem(item.Template) is ItemInfo info && FitsIn(info, equipmentSlot)
                && (info.Classes >> characterClass & 1) != 0 && _character.Level >= info.Level
                && stats.Strength >= info.Strength && stats.Dexterity >= info.Dexterity
                && stats.Magic >= info.Magic && stats.Vitality >= info.Vitality))
            return false;
        if (Find(Bag.Inventory, slot) == null && Find(Bag.Equipment, equipmentSlot) == null)
            return false;
        Exchange(Bag.Inventory, slot, Bag.Equipment, equipmentSlot);
        return true;
    }

    public bool TryExchangeEquipment(int slot, int other)
    {
        if (slot == other || !CanMove(slot, other) || !CanMove(other, slot))
            return false;
        Exchange(Bag.Equipment, slot, Bag.Equipment, other);
        return true;

        bool CanMove(int from, int to)
        {
            return from is >= 0 and < EquipmentSlots && (Find(Bag.Equipment, from) is not BagItem item
                || _catalog.FindItem(item.Template) is ItemInfo info && FitsIn(info, to));
        }
    }

    private static bool FitsIn(ItemInfo info, int slot) => (info.Slots >> slot & 1) != 0;

    private void Exchange(Bag bag, int slot, Bag otherBag, int otherSlot)
    {
        BagItem? item = Find(bag, slot);
        BagItem? other = Find(otherBag, otherSlot);
        Set(bag, slot, other);
        Set(otherBag, otherSlot, item);
        Store();
    }

    private void Set(Bag bag, int slot, BagItem? item)
    {
        if (item is { Count: > 0 })
            _bags[(int)bag][slot] = item with { Slot = slot };
        else
            _bags[(int)bag].Remove(slot);
    }

    private void Store()
    {
        _character.Items = JsonSerializer.Serialize(Enum.GetValues<Bag>().SelectMany(
            bag => this[bag].Select(i => new StoredItem(bag, i.Slot, i.Template, i.Count, i.Data))));
    }

    /// <param name="Data">Null when it was added by hand without it.</param>
    private sealed record StoredItem(Bag Bag, int Slot, int Template, int Count, byte[]? Data);
}
