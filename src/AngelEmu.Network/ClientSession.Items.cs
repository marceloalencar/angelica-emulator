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

/// <summary>Items, equipment and what the NPCs offer.</summary>
internal sealed partial class ClientSession
{
    // The attacks run in the background, and also change the bags and the quests.
    private readonly Lock _stateLock = new();
    private readonly Lock _moneyLock = new();
    private static readonly TimeSpan InspectCooldown = TimeSpan.FromSeconds(5);
    private Inventory? _inventory;
    private readonly Dictionary<int, long> _nextPotion = [];

    // What the others know, by slot. They ask for all of it when they see the character, and then only receive the changes.
    private Dictionary<int, WornItem> _shownEquipment = [];

    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleItems(GameDataRequest request)
    {
        lock (_stateLock)
            return TryHandleLocked(request);
    }

    private bool TryHandleLocked(GameDataRequest request)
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

            case GameDataRequest.ItemsDetails:
                Bag several = (Bag)reader.ReadByte();
                ShowDetails(several, reader.ReadBytes(reader.ReadByte()).ToArray());
                break;

            case GameDataRequest.BagDetails:
                // The client also asks for the bag of the sold items, which does not exist here.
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

            case GameDataRequest.SortItems when DeclaredRequest.Parse(request) is ExchangeItemsRequest sorted:
                SortItems((Bag)sorted.Bag, sorted.Pairs);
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

            case GameDataRequest.SummonPet:
                Summon(reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.RecallPet:
                Recall();
                break;

            case GameDataRequest.BanishPet:
                Banish(reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.LearnSkill:
                Learn(null, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.CastSkill:
            case GameDataRequest.CastInstantSkill:
                Cast(CastSkillRequest.Parse(request.Data));
                break;

            case GameDataRequest.NpcService:
                Serve(NpcServiceRequest.Parse(request.Data));
                break;

            case GameDataRequest.Quest:
                if (QuestRequest.Parse(request.Data) is QuestRequest quest)
                    HandleQuest(quest);
                break;

            case GameDataRequest.Inspect:
                Inspect(reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.ReviveInTown:
                Position town = catalog.FindTown(PositionOf(character)) ?? StartPosition;
                if (world.Revive(character.Id, this, town))
                    Teleport(town);
                break;

            case GameDataRequest.Gather:
                Gather(GatherRequest.Parse(request.Data));
                break;

            case GameDataRequest.AcceptRevival:
                if (world.AcceptRevival(character.Id, this, PositionOf(character)))
                    PostStatus();
                break;

            case GameDataRequest.ReviveWithItem:
                ReviveWithItem();
                break;

            case GameDataRequest.AddToEquipment:
                byte moreFrom = reader.ReadByte();
                byte moreTo = reader.ReadByte();
                int more = inventory.AddToEquipment(moreFrom, moreTo);
                if (more > 0)
                    Post(new GameDataPacket(new EquipmentAddedData(moreFrom, moreTo, more)));
                Unlock(Bag.Inventory, moreFrom);
                Unlock(Bag.Equipment, moreTo);
                break;

            case GameDataRequest.PickUpAll:
                int items = Math.Min(reader.ReadInt32LittleEndian(), MaxPickedUp);
                for (int i = 0; i < items; i++)
                {
                    world.PickUp(character.Id, this, reader.ReadInt32LittleEndian(), Keep);
                    reader.ReadInt32LittleEndian();     // Its template
                }
                break;

            case GameDataRequest.ThrowMoney:
                int thrown = reader.ReadInt32LittleEndian();
                if (thrown > 0 && TryPay(thrown))
                {
                    Post(new GameDataPacket(new MoneyData(character.Money)));
                    world.Drop(character.Id, this, Money, thrown);
                }
                break;

            case GameDataRequest.ChargeOwnWings:
                ChargeWings(reader.ReadByte(), Bag.Equipment, WingsSlot, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.ChargeWings:
                ChargeWings(reader.ReadByte(), Bag.Inventory, reader.ReadByte(), reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.FlyFaster:
                FlyFaster(reader.ReadInt32LittleEndian() != 0);
                break;

            case GameDataRequest.AddGenieAttributes:
                ushort[] attributes = [reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian()];
                ChangeGenie(data => Genie.TryAddAttributes(data, attributes),
                    genie => new GenieAttributesAddedData(genie, attributes[0], attributes[1], attributes[2], attributes[3]));
                break;

            case GameDataRequest.AddGenieAffinities:
                ushort[] affinities = [reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian(),
                    reader.ReadUInt16LittleEndian(), reader.ReadUInt16LittleEndian()];
                ChangeGenie(data => Genie.TryAddAffinities(data, affinities), genie => new GenieAffinitiesAddedData(genie));
                break;

            case GameDataRequest.TeachGenie:
                GiveToGenie(reader.ReadInt32LittleEndian(), reader.ReadByte() == 1);
                break;

            case GameDataRequest.BuyWithCash:
                BuyWithCash(CashPurchase.ParseList(request.Data));
                break;

            case GameDataRequest.BuyWithDividend when DeclaredRequest.Parse(request) is BuyWithDividendRequest events:
                BuyWithCash(events.Purchases, true);
                break;

            case GameDataRequest.SwitchFashionMode:
                SwitchFashionMode();
                break;

            default:
                return TryHandleStorage(request) || TryHandleVip(request) || TryHandleGameMaster(request);
        }
        characters.Update(character);
        return true;
    }

    /// <summary>Shows what another character wears.</summary>
    private void Inspect(int id)
    {
        if (!world.CanSee(_character!.Id, this, id) || characters.Find(id) is not Character other)
            return;
        Inventory equipment = new(other, catalog);
        Post(new GameDataPacket(
            new CooldownData(CooldownData.Inspect, InspectCooldown),
            new InspectedCharacterData(id, [.. equipment[Bag.Equipment]]),
            DescribeSet(id, equipment),
            new InspectedRelicsData(id),
            new InspectedRunesData(id)));
    }

    /// <summary>The client already knows the order that it wants, and asks for the exchanges that lead to it.</summary>
    private void SortItems(Bag bag, IReadOnlyList<SlotPair> pairs)
    {
        bool isStorage = Inventory.Storages.Contains(bag);
        if (bag != Bag.Inventory && !(isStorage && world.FindServices(_character!.Id, this) is { HasStorage: true }))
        {
            logger.LogInformation("Character {Name} cannot sort {Bag}", _character!.Name, bag);
            return;
        }
        List<GameData> exchanged = [];
        foreach ((byte slot, byte other) in pairs)
        {
            if (_inventory!.TryExchange(bag, slot, bag, other))
                exchanged.Add(isStorage ? new StorageItemsExchangedData(bag, slot, other) : new ItemsExchangedData(slot, other));
        }
        if (exchanged.Count > 0)
            Post(new GameDataPacket([.. exchanged]));
        Unlock(bag, [.. pairs.SelectMany(p => new ushort[] { p.First, p.Second }).Distinct()]);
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

    private GameDataPacket? Keep(int template, int count, byte[]? data = null, int expires = 0)
    {
        if (template == Money)
        {
            lock (_moneyLock)
                _character!.Money = (int)Math.Min((long)_character.Money + count, MoneyData.Limit);
            return new GameDataPacket(new MoneyPickedUpData(count), new MoneyData(_character.Money));
        }
        return _inventory!.TryAdd(template, count, data: data, expires: expires) is List<ItemReceivedData> received ? new GameDataPacket([.. received]) : null;
    }

    private void Drop(Bag bag, byte slot, int count)
    {
        if (_inventory!.Find(bag, slot) is BagItem owned && catalog.FindItem(owned.Template)?.Flags.HasFlag(ItemFlags.CannotDrop) == true)
        {
            Refuse(RefusalReason.CannotDrop);
            return;
        }
        if (_inventory!.TryRemove(bag, slot, count) is not BagItem item)
            return;
        Post(new GameDataPacket(new ItemLostData(bag, slot, count, item.Template, ItemLostReason.Dropped)));
        world.Drop(_character!.Id, this, item.Template, count, item.Data, item.Expires);
        if (bag == Bag.Equipment)
            ShowEquipment();
    }

    private void Equip(byte slot, byte equipmentSlot)
    {
        Character character = _character!;
        Inventory inventory = _inventory!;
        if (!inventory.TryEquip(slot, equipmentSlot, new CharacterInfo(character.Info).Class, catalog.Rules.GetStats(character), new CharacterInfo(character.Info).Gender))
        {
            logger.LogInformation("Character {Name} cannot use the item in slot {Slot} as equipment {Equipment}", character.Name, slot, equipmentSlot);
            Refuse(RefusalReason.CannotEquip);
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
        if (_fighter!.IsFlying && FindWings() == null)
            world.SetFlying(_character!.Id, this, false);
        UpdateStats();
        PostStatus();
        Post(new GameDataPacket(DescribeSet(_character!.Id, _inventory!)));

        Dictionary<int, WornItem> equipment = _inventory!.DescribeEquipment();
        world.ShowToOthers(_character.Id, this, new EquipmentChangedData(_character.Id, _inventory.EquipmentChecksum,
            equipment.Except(_shownEquipment).ToDictionary(), [.. _shownEquipment.Keys.Except(equipment.Keys)]));
        _shownEquipment = equipment;
    }

    private static SetItemsData DescribeSet(int characterId, Inventory inventory)
    {
        return new SetItemsData(characterId, inventory[Bag.Equipment].ToDictionary(i => i.Slot, i => i.Template));
    }

    private void UpdateStats()
    {
        Character character = _character!;
        CharacterStats stats = catalog.Rules.GetStats(character, _inventory!.Equipment);
        world.Change(character.Id, this, fighter =>
        {
            fighter.WornArmor = _inventory.WornArmor;
            SetCharms(fighter);
            fighter.Update(stats, character.Level);
            fighter.EquipmentChecksum = _inventory.EquipmentChecksum;
            fighter.Genie = DescribeGenie();
        });
        PostInWorld(character, new GameDataPacket(
            new OwnPropertiesData(_fighter!.Stats, _fighter.Health, _fighter.BaseStats), new ExtraSkillLevelsData()));
    }

    private static EquipmentData DescribeEquipment(int characterId, Inventory inventory)
    {
        return new EquipmentData(characterId, inventory.EquipmentChecksum, inventory.DescribeEquipment());
    }

    private void UseItem(UseItemRequest request)
    {
        if (request is { Bag: Bag.Equipment, Slot: WingsSlot } && _inventory!.Find(Bag.Equipment, WingsSlot) is BagItem wings && FindWings() != null)
        {
            UseWings(wings);
            return;
        }
        if (request.Bag == Bag.Inventory && _inventory!.Find(Bag.Inventory, request.Slot) is BagItem starter && starter.Template == request.Template
            && catalog.FindItem(starter.Template) is { Kind: ItemKind.QuestStarter } starterInfo)
        {
            UseQuestStarter(starter, starterInfo);
            return;
        }

        if (request.Bag == Bag.Inventory && _inventory!.Find(Bag.Inventory, request.Slot) is BagItem scroll && scroll.Template == request.Template
            && catalog.FindItem(scroll.Template) is { Kind: ItemKind.TownScroll } scrollInfo)
        {
            UseTownScroll(scroll, scrollInfo);
            return;
        }

        if (request.Bag == Bag.Inventory && _inventory!.Find(Bag.Inventory, request.Slot) is BagItem stone && stone.Template == request.Template
            && catalog.FindItem(stone.Template) is { Kind: ItemKind.SkyStone } stoneInfo)
        {
            UseSkyStone(stone, stoneInfo);
            return;
        }

        // TODO: food, boxes and everything else.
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

    private void UseQuestStarter(BagItem item, ItemInfo info)
    {
        if (info.PickQuest(Random.Shared) is not int id || catalog.FindQuest(id) is not QuestInfo quest)
        {
            logger.LogInformation("The quest of item {Template} is not known", item.Template);
            return;
        }
        if (!StartQuest(quest))
            return;
        _inventory!.TryRemove(Bag.Inventory, item.Slot, 1);
        Post(new GameDataPacket(new ItemUsedData(Bag.Inventory, (byte)item.Slot, item.Template, 1)));
    }

    private void Serve(NpcServiceRequest request)
    {
        Character character = _character!;
        if (world.FindServices(character.Id, this) is not NpcServices services)
        {
            logger.LogInformation("Character {Name} asked for service {Service}, but talks with nobody who has it", character.Name, request.Service);
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        switch (request.Service)
        {
            case NpcServiceRequest.Buy:
                Buy(services, request.ParsePurchase());
                break;

            case NpcServiceRequest.Sell when services.Shop.Count > 0:
                Sell(request.ParseSale());
                break;

            case NpcServiceRequest.Heal when services.Heals:
                world.Change(character.Id, this, fighter =>
                {
                    fighter.Health = fighter.Stats.Health;
                    fighter.Mana = fighter.Stats.Mana;
                });
                PostStatus();
                break;

            case NpcServiceRequest.Teleport:
                // The position in the list, or maybe the number of the place.
                int number = request.ParseNumber();
                Destination? destination = services.Destinations.FirstOrDefault(d => d.Id == number)
                    ?? services.Destinations.ElementAtOrDefault(number);
                if (destination == null || character.Level < destination.Level || !TryPay(destination.Price))
                {
                    logger.LogInformation("Character {Name} cannot teleport to {Number}, which needs level {Level} and {Price} coins",
                        character.Name, number, destination?.Level, destination?.Price);
                    Refuse(destination != null && character.Money < destination.Price ? RefusalReason.NotEnoughMoney : RefusalReason.ServiceNotAvailable);
                    break;
                }
                Teleport(destination.Position);
                break;

            case NpcServiceRequest.AcceptQuest:
                (int accepted, int pool) = request.ParseAccept();
                AcceptQuest(services, accepted, pool);
                break;

            case NpcServiceRequest.HandInQuest:
                (int quest, int reward) = request.ParseHandIn();
                HandIn(services, quest, reward);
                break;

            case NpcServiceRequest.Repair when services.Repairs:
                Repair(request.ParseRepair());
                break;

            case NpcServiceRequest.Faction when services.HasFactions:
                ChangeFactionAtNpc(request.ParseNumber(), request.Content[4..]);
                break;

            case NpcServiceRequest.Craft:
                Craft(services, request.ParseCraft());
                break;

            case NpcServiceRequest.Decompose:
                Decompose(services, request.ParseDecompose());
                break;

            case NpcServiceRequest.PlaceStone when services.PlacesStones:
                PlaceStone(request.ParseStone());
                break;

            case NpcServiceRequest.RemoveStones when services.RemovesStones:
                (int stoneSlot, int stoneItem) = request.ParseStones();
                RemoveStones(stoneSlot, stoneItem);
                break;

            // The same packets that also come alone.
            case NpcServiceRequest.Mail when services.HasMailbox && TryHandleMail(request.ParsePacket()):
                break;

            case NpcServiceRequest.OpenStorage when services.HasStorage:
                OpenStorage();
                break;

            case NpcServiceRequest.HatchPet:
                (int place, int egg) = request.ParseHatch();
                Hatch(place, egg);
                Unlock(Bag.Inventory, (ushort)place);
                break;

            case NpcServiceRequest.RestoreEgg:
                RestoreEgg(request.ParseNumber());
                break;

            case NpcServiceRequest.LearnSkill:
                Learn(services, request.ParseNumber());
                break;

            default:
                logger.LogWarning("NPC service {Service} is not supported yet: {Content}", request.Service, Convert.ToHexString(request.Content));
                break;
        }
    }

    private void Buy(NpcServices services, PurchaseItem[] items)
    {
        long cost = 0;
        List<PurchasedItem> bought = [];
        foreach (PurchaseItem item in items)
        {
            // The price comes from the server's data, and a free one means that it is sold for something else.
            if (services.Shop.GetValueOrDefault(item.Slot) != item.Template || item.Count <= 0
                || catalog.FindItem(item.Template) is not { ShopPrice: > 0 } info
                || cost + (long)info.ShopPrice * item.Count > _character!.Money
                || _inventory!.TryAdd(item.Template, item.Count) is not List<ItemReceivedData> received)
                continue;
            cost += (long)info.ShopPrice * item.Count;
            bought.AddRange(received.Select(r => new PurchasedItem(r.Template, r.Count, r.Slot)));
        }
        if (bought.Count == 0 || !TryPay((int)cost))
            return;
        Post(new GameDataPacket(new ItemsPurchasedData((int)cost, bought), new MoneyData(_character!.Money)));
    }

    private void Sell(SaleItem[] items)
    {
        foreach (SaleItem item in items)
        {
            if (_inventory!.Find(Bag.Inventory, item.Slot)?.Template != item.Template
                || catalog.FindItem(item.Template) is not { Price: > 0 } info || info.Flags.HasFlag(ItemFlags.CannotSell)
                || _inventory.TryRemove(Bag.Inventory, item.Slot, item.Count) == null)
                continue;
            long amount = (long)info.Price * item.Count;
            Post(new GameDataPacket(new ItemSoldData((ushort)item.Slot, item.Template, item.Count, (int)Math.Min(amount, MoneyData.Limit))));
            AddMoney(_character!, amount); // Also sends the total, in case it reached the limit
        }
        Unlock(Bag.Inventory, [.. items.Select(i => (ushort)i.Slot)]);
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

    private bool TryPay(int amount)
    {
        Character character = _character!;
        lock (_moneyLock)
        {
            if (amount < 0 || character.Money < amount)
                return false;
            character.Money -= amount;
        }
        Post(new GameDataPacket(new MoneyData(character.Money)));
        return true;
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
