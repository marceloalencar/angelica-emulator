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

/// <summary>Wings, mounts and genies. The requests run with the state locked.</summary>
internal sealed partial class ClientSession
{
    private const int WingsSlot = 12;

    // As recorded.
    private static readonly TimeSpan SummonTime = TimeSpan.FromSeconds(1);

    private PetList? _pets;
    private int _lastSummon;

    /// <summary>Takes off, or lands.</summary>
    private void UseWings(BagItem wings)
    {
        Character character = _character!;
        _lastSummon++;
        StopFlyingFaster();
        if (world.SetFlying(character.Id, this, !_fighter!.IsFlying))
            Post(new GameDataPacket(new ItemUsedData(Bag.Equipment, (byte)wings.Slot, wings.Template, 0)));
    }

    private ItemInfo? FindWings()
    {
        return _inventory!.Find(Bag.Equipment, WingsSlot) is BagItem item && catalog.FindItem(item.Template) is { Kind: ItemKind.Wings } info ? info : null;
    }

    private void Hatch(int slot, int egg)
    {
        Character character = _character!;
        if (_inventory!.Find(Bag.Inventory, slot) is not BagItem item || item.Template != egg
            || catalog.FindItem(egg) is not { Kind: ItemKind.Egg, Mount: MountInfo mount } info || character.Money < info.HatchPrice)
        {
            logger.LogInformation("Character {Name} cannot hatch item {Item}: it is not the egg of a mount, or there is not enough money", character.Name, egg);
            Refuse(RefusalReason.CannotHatch);
            return;
        }
        if (_pets!.TryAdd(mount.Template, egg) is not OwnPet pet)
        {
            logger.LogInformation("Character {Name} has no place for another pet", character.Name);
            Refuse(RefusalReason.CannotHatch);
            return;
        }
        TryPay(info.HatchPrice);
        _inventory.TryRemove(Bag.Inventory, slot, 1);
        Post(new GameDataPacket(new PetAddedData(pet), new ItemUsedData(Bag.Inventory, (byte)slot, egg, 1)));
    }

    /// <summary>Turns a pet into the egg that it came from.</summary>
    private void RestoreEgg(int index)
    {
        Character character = _character!;
        if (_pets!.Find(index) is not OwnPet pet || catalog.FindItem(pet.Egg) is not ItemInfo info
            || character.Money < info.RestorePrice || Keep(pet.Egg, 1) is not GameDataPacket received)
        {
            logger.LogInformation("Character {Name} cannot turn pet {Index} into an egg: there is not enough money or room, or no such pet", character.Name, index);
            Refuse(RefusalReason.CannotRestoreEgg);
            return;
        }
        TryPay(info.RestorePrice);
        Banish(index);
        Post(received);
    }

    private void Summon(int index)
    {
        Character character = _character!;
        if (_pets!.Find(index) is not OwnPet pet || catalog.FindItem(pet.Egg)?.Mount is not MountInfo info
            || character.Level < info.Level || (info.Classes >> new CharacterInfo(character.Info).Class & 1) == 0
            || _fighter!.IsFlying || _fighter.IsDead)
        {
            logger.LogInformation("Character {Name} cannot ride pet {Index} now", character.Name, index);
            return;
        }
        StopAttack();
        world.Dismount(character.Id, this);
        Post(new GameDataPacket(new PetSummoningData(index, pet.Template, SummonTime)));
        _ = SummonAsync(character, new Mount(index, pet.Template, info.Speed), ++_lastSummon);
    }

    /// <param name="number">Another one means that the player did something else since.</param>
    private async Task SummonAsync(Character character, Mount mount, int number)
    {
        await Task.Delay(SummonTime);
        lock (_stateLock)
        {
            if (!_inWorld || _character != character)
                return;
            if (_lastSummon != number || !world.Ride(character.Id, this, mount))
                Post(new GameDataPacket(new PetActionEndedData()));
        }
    }

    /// <summary>Also gives up on a mount that is still coming.</summary>
    private void Recall()
    {
        _lastSummon++;
        world.Dismount(_character!.Id, this);
    }

    private void Banish(int index)
    {
        if (_pets!.Find(index) is not OwnPet pet)
            return;
        Recall();
        _pets.Remove(index);
        Post(new GameDataPacket(new PetRemovedData(index, pet.Template)));
    }

    /// <returns>With a copy of its data.</returns>
    private (BagItem Item, ItemInfo Info, byte[] Data)? FindGenie()
    {
        return _inventory!.Find(Bag.Equipment, Genie.Slot) is BagItem item && catalog.FindItem(item.Template) is { Kind: ItemKind.Genie } info
            ? (item, info, item.Data.Length > 0 ? [.. item.Data] : info.CreateData()) : null;
    }

    private GenieEnergy? DescribeGenie() => FindGenie() is var (_, info, data) ? Genie.GetEnergy(info, data) : null;

    /// <summary>The genie that the character uses learns with it.</summary>
    private void TeachGenie(int experience)
    {
        if (experience > 0)
            AddGenieExperience(Genie.GetShare(experience));
    }

    private void AddGenieExperience(int experience)
    {
        if (FindGenie() is not var (item, info, data))
            return;
        (int attributes, int affinity) = Genie.AddExperience(data, experience, info.GrowthFactor, catalog.Rules);
        item = _inventory!.Update(Bag.Equipment, item with { Data = data });
        if (attributes == 0)
        {
            Post(new GameDataPacket(new GenieExperienceData(Genie.GetExperience(data))));
            return;
        }
        Post(new GameDataPacket(new GenieLevelUpData(item.Template, Genie.GetLevel(data), (ushort)attributes, (ushort)affinity)));
        world.Show(_character!.Id, this, new GenieLevelUpSeenData(_character.Id));
        Post(new GameDataPacket(new ItemDetailsData(Bag.Equipment, item)));
    }
}
