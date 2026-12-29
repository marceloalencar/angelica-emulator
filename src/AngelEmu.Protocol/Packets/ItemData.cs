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
namespace AngelEmu.Protocol.Packets;

// Items, bags and shops. Most layouts come from recorded sessions, and the rest from
// older versions, checked with the sizes that the client expects.

/// <param name="Data">Attributes of this one, in the client's own format. Empty for most items.</param>
public sealed record BagItem(int Slot, int Template, int Count, byte[] Data)
{
    /// <summary>When it disappears, in seconds since 1970, or 0 for never.</summary>
    public int Expires { get; init; }
}

/// <summary>Everything in a bag.</summary>
public sealed record BagData(Bag Bag, byte Slots, IReadOnlyList<BagItem> Items) : GameData(0x2B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slots);
        WriteItems(writer, Items);
    }

    /// <summary>All the items, after their size.</summary>
    internal static void WriteItems(PacketWriter writer, IReadOnlyList<BagItem> items)
    {
        PacketWriter content = new();
        content.WriteInt32LittleEndian(items.Count);
        foreach (BagItem item in items)
        {
            content.WriteInt32LittleEndian(item.Slot);
            content.WriteInt32LittleEndian(item.Template);
            content.WriteInt32LittleEndian(item.Expires);
            content.WriteInt32LittleEndian(0);          // Flags, such as not being tradable
            content.WriteInt32LittleEndian(item.Count);
            content.WriteUInt16LittleEndian(0);         // Checksum of the data
            content.WriteUInt16LittleEndian((ushort)item.Data.Length);
            content.WriteBytes(item.Data);
        }

        writer.WriteInt32LittleEndian(content.Written.Length);
        writer.WriteBytes(content.Written);
    }
}

/// <summary>What another character wears, with the details. The client opens a window with it.</summary>
public sealed record InspectedCharacterData(int CharacterId, IReadOnlyList<BagItem> Equipment) : GameData(0xE4)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(0);               // A time in the recorded one, meaning unknown
        BagData.WriteItems(writer, Equipment);
    }
}

/// <summary>An item on the ground, or a plant.</summary>
/// <param name="Id">The two highest bits are set, which tells it from characters and NPCs.</param>
public readonly record struct GroundItem(int Id, int Template, Position Position, byte Direction, bool IsPlant = false)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Id);
        writer.WriteInt32LittleEndian(Template);
        writer.WritePosition(Position);
        // The first three are the direction, and stand it up. The fourth has flags. One adds more fields.
        writer.WriteBytes(IsPlant ? [0xC0, 0x40, Direction, 0, 0] : [0, 0, Direction, 0, 0]);
    }
}

public sealed record ItemsNearbyData(IReadOnlyList<GroundItem> Items) : GameData(0x0A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Items.Count);
        foreach (GroundItem item in Items)
            item.WriteTo(writer);
    }
}

public sealed record ItemAppearedData(GroundItem Item) : GameData(0x12)
{
    protected override void WriteBody(PacketWriter writer) => Item.WriteTo(writer);
}

/// <summary>Someone took the item from the ground. The client removes it.</summary>
public sealed record ItemTakenData(int ItemId, int CharacterId) : GameData(0x98)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(ItemId);
        writer.WriteInt32LittleEndian(CharacterId);
    }
}

/// <summary>For who took it.</summary>
/// <param name="SlotCount">How many are in that slot now.</param>
public sealed record ItemReceivedData(int Template, int Count, int SlotCount, Bag Bag, byte Slot) : GameData(0x1F)
{
    /// <summary>See <see cref="BagItem.Expires"/>.</summary>
    public int Expires { get; init; }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Expires);
        writer.WriteInt32LittleEndian(0);               // Unknown
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(SlotCount);
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slot);
    }
}

/// <summary>
/// The answer to <see cref="GameDataRequest.ItemDetails"/>. The client can't use an
/// equipment before this. Found in the client's code.
/// </summary>
public sealed record ItemDetailsData(Bag Bag, BagItem Item) : GameData(0x28)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, (byte)Item.Slot]);
        writer.WriteInt32LittleEndian(Item.Template);
        writer.WriteInt32LittleEndian(Item.Expires);
        writer.WriteInt32LittleEndian(0);               // Flags
        writer.WriteInt32LittleEndian(Item.Count);
        writer.WriteInt32LittleEndian(0);               // Only used with one of the flags
        writer.WriteInt32LittleEndian(0);
        writer.WriteUInt16LittleEndian(0);              // Checksum of the data
        writer.WriteUInt16LittleEndian((ushort)Item.Data.Length);
        writer.WriteBytes(Item.Data);
    }
}

/// <param name="Amount">What it gave. The client adds it to the money.</param>
public sealed record ItemSoldData(ushort Slot, int Template, int Count, int Amount) : GameData(0x49)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Slot);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt32LittleEndian(0);               // In another currency, 64 bits
        writer.WriteInt32LittleEndian(0);
    }
}

/// <summary>The client shows how long until something can be used again.</summary>
/// <param name="Number">Of a kind of item, or <see cref="FirstSkill"/> plus the skill.</param>
public sealed record CooldownData(int Number, TimeSpan Duration) : GameData(0xC6)
{
    public const int FirstSkill = 1024;

    /// <summary>Of the scroll of resurrection. Meanwhile the client disables its button in the window of the dead.</summary>
    public const int Resurrection = 10;

    // Of the charms, from the client's code.
    public const int HealthCharm = 24;
    public const int ManaCharm = 25;

    /// <summary>Of seeing what other characters wear.</summary>
    public const int Inspect = 17;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Number);
        writer.WriteInt32LittleEndian((int)Duration.TotalMilliseconds);
    }
}

public sealed record ItemsExchangedData(byte Slot, byte OtherSlot) : GameData(0x2C)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([Slot, OtherSlot]);
}

public sealed record ItemMovedData(byte From, byte To, int Count) : GameData(0x2D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([From, To]);
        writer.WriteInt32LittleEndian(Count);
    }
}

public enum ItemLostReason : byte
{
    /// <summary>The client only removes it. With 0 it says that a GM destroyed the item.</summary>
    Dropped = 1,
    Used = 12, // The one in the recorded sessions
    Expired = 13
}

/// <summary>Some items left a bag.</summary>
public sealed record ItemLostData(Bag Bag, byte Slot, int Count, int Template, ItemLostReason Reason) : GameData(0x2E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, Slot]);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteByte((byte)Reason);
    }
}

/// <summary>
/// The client locks a slot when it asks to change it, and the item can't be used
/// again before this. Found in the client's code.
/// </summary>
public sealed record SlotUnlockedData(Bag Bag, ushort Slot) : GameData(0xB5)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Bag);
        writer.WriteUInt16LittleEndian(Slot);
    }
}

public sealed record EquipmentExchangedData(byte Slot, byte OtherSlot) : GameData(0x2F)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([Slot, OtherSlot]);
}

/// <summary>An item from the inventory changed places with one in use.</summary>
/// <param name="InventoryCount">How many are there now, or 0 when empty.</param>
public sealed record ItemEquippedData(byte InventorySlot, byte EquipmentSlot, int InventoryCount, int EquipmentCount) : GameData(0x30)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([InventorySlot, EquipmentSlot]);
        writer.WriteInt32LittleEndian(InventoryCount);
        writer.WriteInt32LittleEndian(EquipmentCount);
    }
}

public readonly record struct RepairRequest(int Template, Bag Bag, byte Slot)
{
    private const int All = -1;
    private const int AllWithFaction = -2;

    public static RepairRequest Everything => new(All, Bag.Inventory, 0);

    /// <summary>Everything that the character wears.</summary>
    public bool IsAll => Template == All;

    /// <summary>The same, but the faction pays a part.</summary>
    public bool IsPaidByFaction => Template == AllWithFaction;
}

public sealed record EquipmentRepairedData(int Cost) : GameData(0x4A)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Cost);
}

public sealed record ItemRepairedData(Bag Bag, byte Slot, int Cost) : GameData(0x4B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, Slot]);
        writer.WriteInt32LittleEndian(Cost);
    }
}

/// <summary>It has no durability anymore, and does nothing until it is repaired.</summary>
public sealed record EquipmentBrokenData(byte Slot) : GameData(0x44)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes([Slot, 0]);     // 1 would destroy it
}

/// <param name="Expires">See <see cref="BagItem.Expires"/>.</param>
public readonly record struct PurchasedItem(int Template, int Count, ushort Slot, byte StallPosition = 0, int Expires = 0);

/// <summary>An NPC sold these to the player, or another player from a stall.</summary>
public sealed record ItemsPurchasedData(int Cost, IReadOnlyList<PurchasedItem> Items, bool IsFromStall = false) : GameData(0x48)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Cost);
        writer.WriteInt32LittleEndian(0);               // Paid in another currency
        writer.WriteByte((byte)(IsFromStall ? 1 : 0));
        writer.WriteUInt16LittleEndian((ushort)Items.Count);
        foreach (PurchasedItem item in Items)
        {
            writer.WriteInt32LittleEndian(item.Template);
            writer.WriteInt32LittleEndian(item.Expires);
            writer.WriteInt32LittleEndian(item.Count);
            writer.WriteUInt16LittleEndian(item.Slot);
            writer.WriteByte(item.StallPosition);
        }
    }
}

/// <summary>Something that a character wears, as the others see it.</summary>
/// <param name="Look">The color of fashion clothes. For the others it was 0 in most of the recorded messages.</param>
public readonly record struct WornItem(int Template, ushort Look = 0)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteUInt16LittleEndian(Look);
    }
}

/// <summary>What a character wears, for the players who see it.</summary>
/// <param name="Checksum">The same as in <see cref="NearbyCharacter"/>.</param>
/// <param name="Items">By slot.</param>
public sealed record EquipmentData(int CharacterId, ushort Checksum, IReadOnlyDictionary<int, WornItem> Items) : GameData(0x42)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Checksum);
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt64LittleEndian(Items.Keys.Aggregate(0L, (mask, slot) => mask | 1L << slot));
        writer.WriteBytes(new byte[40]);                // Five fashion items and their colors
        foreach (int slot in Items.Keys.Order())
            Items[slot].WriteTo(writer);
    }
}

/// <param name="Slot">In the shop, counting every page.</param>
public readonly record struct PurchaseItem(int Template, int Slot, int Count);

public readonly record struct SaleItem(int Template, int Slot, int Count);

/// <summary>What the player asks to an NPC, with the content that depends on the service.</summary>
public sealed record NpcServiceRequest(int Service, byte[] Content)
{
    public const int Buy = 1;
    public const int Sell = 2;
    public const int Repair = 3;
    public const int Heal = 4;
    public const int Teleport = 5;
    public const int HandInQuest = 6;
    public const int AcceptQuest = 7;
    public const int LearnSkill = 9;
    public const int PlaceStone = 0x0A;
    public const int RemoveStones = 0x0B;
    public const int Craft = 0x0C;
    public const int Decompose = 0x0D;
    public const int OpenStorage = 0x0F;
    public const int Faction = 0x12;
    public const int BuyFromStall = 0x13;
    public const int SellToStall = 0x15;
    public const int Mail = 0x19;
    public const int HatchPet = 0x1C;
    public const int RestoreEgg = 0x1D;

    private const int MaxItems = 256;

    public static NpcServiceRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int service = reader.ReadInt32LittleEndian();
        return new NpcServiceRequest(service, reader.ReadBytes((uint)reader.ReadInt32LittleEndian()).ToArray());
    }

    public int ParseNumber() => new PacketReader(Content).ReadInt32LittleEndian();

    /// <returns>The packet inside the request, for the services that have their own.</returns>
    public RawPacket ParsePacket()
    {
        PacketReader reader = new(Content);
        return new RawPacket((PacketId)reader.ReadInt32LittleEndian(), reader.ReadBytes((uint)reader.Remaining).ToArray());
    }

    public RepairRequest ParseRepair()
    {
        PacketReader reader = new(Content);
        return new RepairRequest(reader.ReadInt32LittleEndian(), (Bag)reader.ReadByte(), reader.ReadByte());
    }

    public CraftRequest ParseCraft()
    {
        PacketReader reader = new(Content);
        return new CraftRequest(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    public DecomposeRequest ParseDecompose()
    {
        PacketReader reader = new(Content);
        return new DecomposeRequest(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    public SocketRequest ParseStone()
    {
        PacketReader reader = new(Content);
        return new SocketRequest(reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    public (int Slot, int Template) ParseStones()
    {
        PacketReader reader = new(Content);
        return (reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    /// <returns>The quest, and the pool that it was drawn from or 0. Without a quest, it asks to draw others from the pool.</returns>
    public (int Quest, int Pool) ParseAccept()
    {
        // Then what the client thinks that drawing costs: an item and an amount of money.
        PacketReader reader = new(Content);
        return (reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    /// <returns>The quest, and which of its rewards the player chose.</returns>
    public (int Quest, int Reward) ParseHandIn()
    {
        PacketReader reader = new(Content);
        return (reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    /// <returns>Where the egg is, and its template.</returns>
    public (int Slot, int Egg) ParseHatch()
    {
        PacketReader reader = new(Content);
        return (reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
    }

    public PurchaseItem[] ParsePurchase()
    {
        PacketReader reader = new(Content);
        reader.ReadBytes(32);                           // Zero. Other ways to pay
        PurchaseItem[] items = new PurchaseItem[ReadCount(ref reader)];
        for (int i = 0; i < items.Length; i++)
            items[i] = new PurchaseItem(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
        return items;
    }

    public SaleItem[] ParseSale()
    {
        PacketReader reader = new(Content);
        SaleItem[] items = new SaleItem[ReadCount(ref reader)];
        for (int i = 0; i < items.Length; i++)
        {
            items[i] = new SaleItem(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
            reader.ReadInt32LittleEndian();             // Price?
        }
        return items;
    }

    private static int ReadCount(ref PacketReader reader)
    {
        int count = reader.ReadInt32LittleEndian();
        return count is >= 0 and <= MaxItems ? count : throw new InvalidDataException("Too many items");
    }
}

public sealed record UseItemRequest(Bag Bag, ushort Slot, int Template)
{
    public static UseItemRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        Bag bag = (Bag)reader.ReadByte();
        ushort slot = reader.ReadUInt16LittleEndian();
        reader.ReadInt32LittleEndian();                 // Count, always 1
        return new UseItemRequest(bag, slot, reader.ReadInt32LittleEndian());
    }
}

/// <summary>Some of an item went from the bag to the equipment that already had it.</summary>
public sealed record EquipmentAddedData(byte Slot, byte EquipmentSlot, int Count) : GameData(0x31)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([Slot, EquipmentSlot]);
        writer.WriteInt32LittleEndian(Count);
    }
}

/// <summary>A character starts to use an item that takes some time.</summary>
public sealed record ItemUseStartedData(int CharacterId, int Template, TimeSpan Duration) : GameData(0x6B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteUInt16LittleEndian((ushort)Math.Min(Duration.TotalMilliseconds, ushort.MaxValue));
    }
}

/// <summary>It did something else before the end.</summary>
public sealed record ItemUseCanceledData(int CharacterId) : GameData(0x6C)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>For those who see it. The player who used the item receives <see cref="ItemUsedData"/>.</summary>
public sealed record ItemUseSeenData(int CharacterId, int Template) : GameData(0x6D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(Template);
    }
}

/// <summary>For how many seconds some wings can still fly faster.</summary>
public sealed record WingsTimeData(Bag Bag, byte Slot, int Time) : GameData(0x62)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, Slot]);
        writer.WriteInt32LittleEndian(Time);
    }
}

public sealed record FastFlightData(bool IsActive) : GameData(0xCF)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(IsActive ? (byte)1 : (byte)0);
}

/// <summary>The player used an item.</summary>
/// <param name="Count">How many of them the client has to remove.</param>
public sealed record ItemUsedData(Bag Bag, byte Slot, int Template, ushort Count) : GameData(0x5B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([(byte)Bag, Slot]);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteUInt16LittleEndian(Count);
    }
}

/// <summary>What a bag has, without the details. The official server uses it for the quest items.</summary>
public sealed record BagContentData(Bag Bag, byte Slots, IReadOnlyList<BagItem> Items) : GameData(0x2A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        PacketWriter content = new();
        for (int slot = 0; slot < Slots; slot++)
        {
            BagItem? item = Items.FirstOrDefault(i => i.Slot == slot);
            content.WriteInt32LittleEndian(item?.Template ?? -1);
            if (item == null)
                continue;
            content.WriteInt32LittleEndian(item.Expires);
            content.WriteInt32LittleEndian(item.Count);
        }
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slots);
        writer.WriteInt32LittleEndian(content.Written.Length);
        writer.WriteBytes(content.Written);
    }
}

/// <summary>An item on the ground is no longer there, and nobody took it.</summary>
public sealed record GroundItemGoneData(int ItemId) : NumbersData(0x15, ItemId);

/// <summary>What another character put on and took off, since <see cref="EquipmentData"/>.</summary>
/// <param name="Added">By slot.</param>
public sealed record EquipmentChangedData(int CharacterId, ushort Checksum, IReadOnlyDictionary<int, WornItem> Added, IReadOnlyCollection<int> Removed)
    : GameData(0x43)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Checksum);
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt64LittleEndian(Added.Keys.Aggregate(0L, (mask, slot) => mask | 1L << slot));
        writer.WriteInt64LittleEndian(Removed.Aggregate(0L, (mask, slot) => mask | 1L << slot));
        foreach (int slot in Added.Keys.Order())
            Added[slot].WriteTo(writer);
    }
}

/// <summary>
/// What a character wears in the slots that count for the bonus of a complete
/// set. It goes to the player after each change, and with <see cref="InspectedCharacterData"/>.
/// </summary>
/// <param name="Items">Templates by slot.</param>
public sealed record SetItemsData(int CharacterId, IReadOnlyDictionary<int, int> Items) : GameData(0x1FB)
{
    private const int Slots = 12;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        // Items whose bonus the player chose instead of the one it wears.
        writer.WriteBytes(new byte[Slots * 4]);
        for (int slot = 0; slot < Slots; slot++)
            writer.WriteInt32LittleEndian(Items.GetValueOrDefault(slot));
    }
}

/// <summary>How many bonuses the player can keep to choose in <see cref="SetItemsData"/>. An old character has 3.</summary>
public sealed record SetBonusesData() : NumbersData(0x1FC, 4, 0);

/// <summary>The times that are still running when the character enters the world. See <see cref="CooldownData"/>.</summary>
public sealed record CooldownsData(params (ushort Number, TimeSpan Left, TimeSpan Total)[] Cooldowns) : GameData(0xBA)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Cooldowns.Length);
        foreach ((ushort number, TimeSpan left, TimeSpan total) in Cooldowns)
        {
            writer.WriteUInt16LittleEndian(number);
            writer.WriteInt32LittleEndian((int)left.TotalMilliseconds);
            writer.WriteInt32LittleEndian((int)total.TotalMilliseconds);
        }
    }
}

/// <summary>More of <see cref="CooldownsData"/>. Only recorded empty.</summary>
public sealed record FlexibleCooldownsData() : BlankData(0x1F9, 4);

/// <summary>If the player's storage has a password.</summary>
public sealed record StoragePasswordData(bool HasPassword) : GameData(0x81)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(HasPassword ? (byte)1 : (byte)0);
}

/// <summary>Answers <see cref="GameDataRequest.CheckStoragePassword"/> when it is right.</summary>
public sealed record StoragePasswordAcceptedData() : BlankData(0x115, 0);

/// <summary>How many wrong passwords the player can still try. Only recorded in this state.</summary>
public sealed record StoragePasswordTriesData() : NumbersData(0x1B0, 0, 5, 0);

/// <summary>The size of one of the player's storages.</summary>
/// <param name="Storage">3, 4 and 6 were recorded. The first one starts with 16 slots, and the others with none.</param>
public sealed record StorageSizeData(byte Storage, int Slots) : GameData(0xD0)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Storage);
        writer.WriteInt32LittleEndian(Slots);
        writer.WriteByte(1);        // The same in the recorded ones. Unknown
    }
}

/// <summary>Storages that the player bought. Only recorded without any.</summary>
public sealed record ExtraStoragesData() : BlankData(0x1B7, 4);

/// <summary>What came from lottery tickets and is still kept. Only recorded without anything.</summary>
public sealed record LotteryStorageData() : BlankData(0x1B1, 4);
public sealed record LotteryPrizesData() : BlankData(0x1B2, 17);

/// <summary>The number of another lottery, probably, and what the player won.</summary>
public sealed record SecondLotteryPrizesData() : NumbersData(0x20B, 27, 0, 0);

/// <summary>What came from a machine of surprises and is still kept. Only recorded without anything.</summary>
public sealed record SurpriseStorageData() : BlankData(0x266, 4);

/// <summary>The bag of relics. Only recorded empty.</summary>
public sealed record RelicBagData() : BlankData(0x26A, 8);

/// <summary>One of the ten relics that a character can wear. The meaning of the numbers after the first one is unknown.</summary>
public sealed record Relic(int Template, int Experience, int MainBonus, int Bonus1, int Bonus2, int Bonus3, int Bonus4)
{
    private const int Slots = 10;

    internal static void WriteList(PacketWriter writer, IReadOnlyList<Relic> relics)
    {
        writer.WriteInt32LittleEndian(Slots);
        for (int i = 0; i < Slots; i++)
        {
            Relic relic = i < relics.Count ? relics[i] : new Relic(0, 0, 0, 0, 0, 0, 0);
            foreach (int number in (int[])[relic.Template, relic.Experience, relic.MainBonus, relic.Bonus1, relic.Bonus2, relic.Bonus3, relic.Bonus4])
                writer.WriteInt32LittleEndian(number);
        }
    }
}

/// <summary>The relics that the player's own character wears.</summary>
public sealed record OwnRelicsData(params Relic[] Relics) : GameData(0x26B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);
        Relic.WriteList(writer, Relics);
    }
}

/// <summary>The relics of another character, after <see cref="InspectedCharacterData"/>.</summary>
public sealed record InspectedRelicsData(int CharacterId, params Relic[] Relics) : GameData(0x271)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        Relic.WriteList(writer, Relics);
    }
}

/// <summary>A rune in one of the 16 slots that a character has for them. The numbers are probably the template and the skill that it changes.</summary>
public readonly record struct Rune(int First, int Second)
{
    private const int Slots = 16;

    internal static void WriteList(PacketWriter writer, IReadOnlyDictionary<int, Rune>? runes)
    {
        writer.WriteInt32LittleEndian(Slots);
        for (int slot = 0; slot < Slots; slot++)
        {
            Rune rune = runes?.GetValueOrDefault(slot) ?? default;
            writer.WriteInt32LittleEndian(slot);
            writer.WriteInt32LittleEndian(rune.First);
            writer.WriteInt32LittleEndian(rune.Second);
        }
    }
}

/// <summary>Answers <see cref="GameDataRequest.Runes"/>, before <see cref="OwnRunesData"/>. The second number is 1 in an old character.</summary>
public sealed record RunesStateData() : BlankData(0x1BC, 12);

/// <summary>The runes of the player's own character.</summary>
public sealed record OwnRunesData(IReadOnlyDictionary<int, Rune>? Runes = null) : GameData(0x1BD)
{
    protected override void WriteBody(PacketWriter writer) => Rune.WriteList(writer, Runes);
}

/// <summary>The runes of another character, after <see cref="InspectedCharacterData"/>.</summary>
public sealed record InspectedRunesData(int CharacterId, IReadOnlyDictionary<int, Rune>? Runes = null) : GameData(0x272)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        Rune.WriteList(writer, Runes);
    }
}
