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
using System.Buffers.Binary;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    public const int AmmunitionSlot = 11;
    public const int HealthCharmSlot = 20;
    public const int ManaCharmSlot = 21;

    // In the data of the equipment, after the requirements. The maximum comes next.
    private const int DurabilityPosition = 12;

    // TODO: start with less and get more with the items for that. The official numbers were not recorded.
    public const byte StorageSlots = 32;

    public static readonly Bag[] Storages = [Bag.Storage, Bag.MaterialStorage, Bag.FashionStorage];

    private readonly Character _character;
    private readonly GameCatalog _catalog;
    private readonly SortedDictionary<int, BagItem>[] _bags = [[], [], [], [], [], []];

    public Inventory(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        foreach (StoredItem item in JsonSerializer.Deserialize<StoredItem[]>(character.Items ?? "[]") ?? [])
        {
            byte[] data = item.Data ?? [];
            // From before the server knew the attributes of the arrows.
            if (data.Length == 0 && catalog.FindItem(item.Template) is { Kind: ItemKind.Ammunition } arrows)
                data = arrows.CreateData();
            _bags[(int)item.Bag][item.Slot] = new BagItem(item.Slot, item.Template, item.Count, data) { Expires = item.Expires };
        }
    }

    public IReadOnlyCollection<BagItem> this[Bag bag] => _bags[(int)bag].Values;

    /// <summary>What the equipment gives. The items that broke or that the client's data does not have are left out.</summary>
    public IEnumerable<ItemInfo> Equipment => this[Bag.Equipment].Where(i => GetDurability(i) is not (0, > 0)).Select(Describe).OfType<ItemInfo>()
        .Where(i => i.Kind != ItemKind.Ammunition || HasAmmunition);

    /// <summary>Whether the weapon can use the arrows or others that the character has. The client has the same rule.</summary>
    public bool HasAmmunition => FindInfo(WeaponSlot) is { Ammunition: not 0 } weapon && FindInfo(AmmunitionSlot) is ItemInfo ammunition
        && ammunition.Ammunition == weapon.Ammunition && weapon.WeaponLevel >= ammunition.WeaponLevel && weapon.WeaponLevel <= ammunition.MaxWeaponLevel;

    /// <summary>Some weapons do nothing without arrows or others.</summary>
    public bool NeedsAmmunition => FindInfo(WeaponSlot) is { Ammunition: not 0 } && !HasAmmunition;

    private ItemInfo? FindInfo(int equipmentSlot) => Find(Bag.Equipment, equipmentSlot) is BagItem item ? _catalog.FindItem(item.Template) : null;

    /// <summary>What is left in a charm that the character wears, or null when there is none.</summary>
    public Charm? FindCharm(int equipmentSlot)
    {
        return Find(Bag.Equipment, equipmentSlot) is { Data.Length: >= 4 } item && _catalog.FindItem(item.Template)?.Charm is Charm charm
            ? charm with { Amount = BinaryPrimitives.ReadInt32LittleEndian(item.Data) } : null;
    }

    /// <returns>The charm with what is left, which is nothing when it was removed. Null when there was none.</returns>
    public (BagItem Item, int Left)? SpendCharm(int equipmentSlot, int amount)
    {
        if (FindCharm(equipmentSlot) is not Charm charm)
            return null;
        BagItem item = Find(Bag.Equipment, equipmentSlot)!;
        int left = Math.Max(0, charm.Amount - amount);
        byte[] data = [.. item.Data];
        BinaryPrimitives.WriteInt32LittleEndian(data, left);
        item = item with { Data = data };
        Set(Bag.Equipment, equipmentSlot, left > 0 ? item : null);
        Store();
        return (item, left);
    }

    /// <summary>With what the stones in its sockets give.</summary>
    private ItemInfo? Describe(BagItem item)
    {
        ItemInfo? info = _catalog.FindItem(item.Template);
        if (info == null)
            return null;
        foreach (Stone stone in GetStones(item).Select(s => _catalog.FindItem(s)?.Stone).OfType<Stone>())
        {
            if ((info.Kind == ItemKind.Weapon ? stone.Weapon : stone.Armor) is ItemBonus bonus)
                info = info.Add(bonus);
        }
        return info;
    }

    /// <summary>Changes with the equipment. 0 when there is none.</summary>
    public ushort EquipmentChecksum
    {
        get
        {
            uint checksum = 0;
            foreach ((int slot, WornItem item) in DescribeEquipment())
                checksum = checksum * 31 + (uint)(slot * 65537 + item.Template + item.Look);
            return this[Bag.Equipment].Count == 0 ? (ushort)0 : (ushort)Math.Max(1, checksum % 65536);
        }
    }

    /// <summary>As the other players see it, by slot.</summary>
    public Dictionary<int, WornItem> DescribeEquipment()
    {
        return this[Bag.Equipment].ToDictionary(i => i.Slot, i => new WornItem(i.Template,
            _catalog.FindItem(i.Template)?.Kind == ItemKind.Fashion ? ItemInfo.GetColor(i.Data) : (ushort)0));
    }

    public BagItem? Find(Bag bag, int slot) => _bags[(int)bag].GetValueOrDefault(slot);

    public BagData Describe(Bag bag) => new(bag, SlotsOf(bag), [.. this[bag]]);

    /// <summary>Without the details, as the official server does for the quest items.</summary>
    public BagContentData DescribeContent(Bag bag) => new(bag, SlotsOf(bag), [.. this[bag]]);

    private static byte SlotsOf(Bag bag)
    {
        return bag switch { Bag.Inventory => InventorySlots, Bag.Equipment => EquipmentSlots, Bag.Quest => QuestSlots, _ => StorageSlots };
    }

    private bool CanBeIn(Bag bag, BagItem? item)
    {
        return item == null || bag switch
        {
            Bag.MaterialStorage => _catalog.FindItem(item.Template)?.Kind == ItemKind.Material,
            Bag.FashionStorage => _catalog.FindItem(item.Template)?.Kind == ItemKind.Fashion,
            _ => true
        };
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
    /// <param name="made">By a player, which may give it sockets.</param>
    /// <param name="data">Its attributes, or null for a new one.</param>
    /// <param name="expires">See <see cref="BagItem.Expires"/>.</param>
    public List<ItemReceivedData>? TryAdd(int template, int count, Bag bag = Bag.Inventory, bool made = false, byte[]? data = null, int expires = 0)
    {
        data ??= made && _catalog.FindItem(template) is { Sockets.Count: > 0 } info
            ? info.CreateData(Math.Max(0, Drop.Pick(info.Sockets, Random.Shared))) : null;
        List<ItemReceivedData>? received = TryPut(_bags[(int)bag], bag, template, count, data, expires);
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
            if (TryPut(items, Bag.Inventory, item.Template, item.Count, item.Data, item.Expires) is not List<ItemReceivedData> changes)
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

    /// <summary>The items that disappear at different times stay in different slots.</summary>
    /// <param name="data">Its attributes, or null for a new one.</param>
    private List<ItemReceivedData>? TryPut(SortedDictionary<int, BagItem> items, Bag bag, int template, int count, byte[]? data, int expires)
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
                if (pass == 0 ? item?.Template != template || item.Expires != expires : item != null)
                    continue;
                int added = Math.Min(missing, info.StackLimit - (item?.Count ?? 0));
                if (added <= 0)
                    continue;
                received.Add(new ItemReceivedData(template, added, (item?.Count ?? 0) + added, bag, slot) { Expires = expires });
                missing -= added;
            }
        }
        if (missing > 0)
            return null;

        foreach (ItemReceivedData change in received)
        {
            items[change.Slot] = new BagItem(change.Slot, template, change.SlotCount,
                items.GetValueOrDefault(change.Slot)?.Data ?? data ?? info.CreateData()) { Expires = expires };
        }
        return received;
    }

    /// <summary>The slots of what wears out when something hits the character.</summary>
    public byte[] WornArmor => [.. this[Bag.Equipment].Where(i => i.Slot != WeaponSlot && GetDurability(i).Current > 0).Select(i => (byte)i.Slot)];

    /// <returns>Zero for the items that don't wear out.</returns>
    private (int Current, int Maximum) GetDurability(BagItem item)
    {
        return _catalog.FindItem(item.Template)?.Kind is ItemKind.Weapon or ItemKind.Armor or ItemKind.Ornament && item.Data.Length >= DurabilityPosition + 8
            ? (BinaryPrimitives.ReadInt32LittleEndian(item.Data.AsSpan(DurabilityPosition)),
                BinaryPrimitives.ReadInt32LittleEndian(item.Data.AsSpan(DurabilityPosition + 4))) : (0, 0);
    }

    /// <summary>The stones in the sockets of an item, with 0 for the empty ones.</summary>
    public int[] GetStones(BagItem item)
    {
        return FindSockets(item) is (int position, int count)
            ? [.. Enumerable.Range(0, count).Select(i => BinaryPrimitives.ReadInt32LittleEndian(item.Data.AsSpan(position + 4 * i)))] : [];
    }

    public bool HasEmptySocket(BagItem item) => GetStones(item).Contains(0);

    /// <summary>Fills the first empty socket.</summary>
    public BagItem PlaceStone(BagItem item, int stone)
    {
        int[] stones = GetStones(item);
        stones[Array.IndexOf(stones, 0)] = stone;
        return SetStones(item, stones);
    }

    public BagItem RemoveStones(BagItem item) => SetStones(item, new int[GetStones(item).Length]);

    private BagItem SetStones(BagItem item, int[] stones)
    {
        byte[] data = [.. item.Data];
        int position = FindSockets(item)!.Value.Position;
        for (int i = 0; i < stones.Length; i++)
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(position + 4 * i), stones[i]);
        return Update(Bag.Inventory, item with { Data = data });
    }

    // They come after the values of the item, whose size is after the durability, and the name of who made it.
    private (int Position, int Count)? FindSockets(BagItem item)
    {
        const int Sizes = DurabilityPosition + 8;
        if (_catalog.FindItem(item.Template)?.Kind is not (ItemKind.Weapon or ItemKind.Armor) || item.Data.Length < Sizes + 4)
            return null;
        int position = Sizes + 4 + BinaryPrimitives.ReadUInt16LittleEndian(item.Data.AsSpan(Sizes)) + item.Data[Sizes + 3];
        if (item.Data.Length < position + 4)
            return null;
        int count = BinaryPrimitives.ReadUInt16LittleEndian(item.Data.AsSpan(position));
        return item.Data.Length < position + 4 + 4 * count ? null : (position + 4, count);
    }

    /// <returns>True when the equipment broke.</returns>
    public bool Wear(int slot, int amount)
    {
        if (Find(Bag.Equipment, slot) is not BagItem item || GetDurability(item).Current is not (> 0 and int current))
            return false;
        SetDurability(Bag.Equipment, item, Math.Max(0, current - amount));
        return current <= amount;
    }

    /// <returns>The same that the client shows, or 0 when there is nothing to repair.</returns>
    public int GetRepairPrice(params IEnumerable<BagItem> items)
    {
        // Only the total is rounded.
        bool isWorn = false;
        float total = 0;
        foreach (BagItem item in items)
        {
            (int current, int maximum) = GetDurability(item);
            if (current >= maximum)
                continue;
            isWorn = true;
            total += (float)(maximum - current) / maximum * (_catalog.FindItem(item.Template)?.RepairPrice ?? 0);
        }
        return isWorn ? Math.Max(1, (int)total) : 0;
    }

    public void Repair(Bag bag, BagItem item)
    {
        if (GetDurability(item) is (int current, int maximum) && current < maximum)
            SetDurability(bag, item, maximum);
    }

    private void SetDurability(Bag bag, BagItem item, int value)
    {
        byte[] data = [.. item.Data];
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(DurabilityPosition), value);
        Update(bag, item with { Data = data });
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

    /// <summary>Takes from all the bags what does not exist anymore.</summary>
    /// <param name="now">In seconds since 1970.</param>
    public List<(Bag Bag, BagItem Item)> RemoveExpired(long now)
    {
        List<(Bag Bag, BagItem Item)> expired = [.. Enum.GetValues<Bag>().SelectMany(b => this[b].Where(i => i.Expires != 0 && i.Expires <= now).Select(i => (b, i)))];
        foreach ((Bag bag, BagItem item) in expired)
            Set(bag, item.Slot, null);
        if (expired.Count > 0)
            Store();
        return expired;
    }

    /// <summary>The slots change places. Any of them may be empty.</summary>
    public bool TryExchange(int slot, int other) => TryExchange(Bag.Inventory, slot, Bag.Inventory, other);

    /// <summary>For the inventory and the storages.</summary>
    public bool TryExchange(Bag bag, int slot, Bag otherBag, int other)
    {
        if (slot < 0 || slot >= SlotsOf(bag) || other < 0 || other >= SlotsOf(otherBag) || (bag, slot) == (otherBag, other)
            || !CanBeIn(otherBag, Find(bag, slot)) || !CanBeIn(bag, Find(otherBag, other)))
            return false;
        Exchange(bag, slot, otherBag, other);
        return true;
    }

    /// <summary>Moves some of the items to an empty slot or to one with the same kind.</summary>
    public bool TryMove(int from, int to, int count) => TryMove(Bag.Inventory, from, Bag.Inventory, to, count);

    /// <summary>For the inventory and the storages.</summary>
    public bool TryMove(Bag bag, int from, Bag toBag, int to, int count)
    {
        if ((bag, from) == (toBag, to) || to < 0 || to >= SlotsOf(toBag) || count <= 0
            || Find(bag, from) is not BagItem item || item.Count < count || !CanBeIn(toBag, item))
            return false;
        BagItem? target = Find(toBag, to);
        if (target != null && (target.Template != item.Template || target.Expires != item.Expires
            || target.Count + (long)count > (_catalog.FindItem(item.Template)?.StackLimit ?? 1)))
            return false;
        Set(bag, from, item with { Count = item.Count - count });
        Set(toBag, to, item with { Slot = to, Count = (target?.Count ?? 0) + count });
        Store();
        return true;
    }

    /// <summary>Exchanges an inventory slot with an equipment slot. Any of them may be empty.</summary>
    /// <param name="stats">Without the item, to know if the character can use it.</param>
    public bool TryEquip(int slot, int equipmentSlot, byte characterClass, Protocol.CharacterStats stats, byte gender = 0)
    {
        if (slot is < 0 or >= InventorySlots || equipmentSlot is < 0 or >= EquipmentSlots)
            return false;
        if (Find(Bag.Inventory, slot) is BagItem item
            && !(_catalog.FindItem(item.Template) is ItemInfo info && FitsIn(info, equipmentSlot)
                && (info.Classes >> characterClass & 1) != 0 && _character.Level >= info.Level
                && (info.Gender == null || info.Gender == gender)
                && stats.Strength >= info.Strength && stats.Dexterity >= info.Dexterity
                && stats.Magic >= info.Magic && stats.Vitality >= info.Vitality))
            return false;
        if (Find(Bag.Inventory, slot) == null && Find(Bag.Equipment, equipmentSlot) == null)
            return false;
        Exchange(Bag.Inventory, slot, Bag.Equipment, equipmentSlot);
        return true;
    }

    /// <summary>Puts more of an item with the equipment that already has it.</summary>
    /// <returns>How many went there.</returns>
    public int AddToEquipment(int slot, int equipmentSlot)
    {
        if (Find(Bag.Inventory, slot) is not BagItem item || Find(Bag.Equipment, equipmentSlot) is not BagItem worn || worn.Template != item.Template
            || worn.Expires != item.Expires)
            return 0;
        int added = Math.Min(item.Count, (_catalog.FindItem(item.Template)?.StackLimit ?? 1) - worn.Count);
        if (added <= 0)
            return 0;
        Set(Bag.Inventory, slot, item with { Count = item.Count - added });
        Set(Bag.Equipment, equipmentSlot, worn with { Count = worn.Count + added });
        Store();
        return added;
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
            bag => this[bag].Select(i => new StoredItem(bag, i.Slot, i.Template, i.Count, i.Data, i.Expires))));
    }

    /// <param name="Data">Null when it was added by hand without it.</param>
    /// <param name="Expires">Not there when the item never does.</param>
    private sealed record StoredItem(Bag Bag, int Slot, int Template, int Count, byte[]? Data,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Expires = 0);
}
