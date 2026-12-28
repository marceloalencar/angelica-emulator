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

/// <summary>What the character leaves with the NPCs that keep items.</summary>
internal sealed partial class ClientSession
{
    private bool _isStorageOpen;

    // TODO: the password, which needs to be found in the client, and the storage of the account.
    private void OpenStorage()
    {
        _isStorageOpen = true;
        Post(new GameDataPacket(new StorageOpenedData(StorageOwner.Character,
            Inventory.StorageSlots, Inventory.StorageSlots, Inventory.StorageSlots)));
    }

    /// <summary>The client asks to cancel and waits for this. Until then the window stays there and the character can't move.</summary>
    private void CloseStorage()
    {
        if (!_isStorageOpen)
            return;
        _isStorageOpen = false;
        Post(new GameDataPacket(new StorageClosedData(StorageOwner.Character)));
    }

    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleStorage(GameDataRequest request)
    {
        if (request.Id is < GameDataRequest.StorageContent or > GameDataRequest.MoveStorageMoney)
            return false;

        Character character = _character!;
        if (world.FindServices(character.Id, this) is not { HasStorage: true })
        {
            logger.LogInformation("Character {Name} asked for the storage, but talks with nobody who has it", character.Name);
            Refuse(RefusalReason.ServiceNotAvailable);
            return true;
        }
        PacketReader reader = new(request.Data);
        if (request.Id == GameDataRequest.StorageContent)
        {
            if (reader.ReadByte() == (byte)StorageOwner.Character)
            {
                Post(new GameDataPacket([.. Inventory.Storages.Select(_inventory!.Describe),
                    new StorageMoneyData(StorageOwner.Character, character.StoredMoney)]));
            }
        }
        else if (request.Id == GameDataRequest.MoveStorageMoney)
        {
            if (reader.ReadByte() == (byte)StorageOwner.Character)
                MoveStorageMoney(reader.ReadInt32LittleEndian(), reader.ReadInt32LittleEndian());
        }
        else
        {
            Bag storage = (Bag)reader.ReadByte();
            byte slot = reader.ReadByte();
            byte other = reader.ReadByte();
            int count = reader.Remaining >= 4 ? reader.ReadInt32LittleEndian() : 0;
            if (Inventory.Storages.Contains(storage))
                MoveInStorage(request.Id, storage, slot, other, count);
        }
        characters.Update(character);
        return true;
    }

    private void MoveInStorage(ushort request, Bag storage, byte slot, byte other, int count)
    {
        Inventory inventory = _inventory!;
        (Bag from, Bag to, GameData moved) = request switch
        {
            GameDataRequest.ExchangeStorageItems => (storage, storage, new StorageItemsExchangedData(storage, slot, other)),
            GameDataRequest.MoveStorageItem => (storage, storage, new StorageItemMovedData(storage, slot, other, count)),
            GameDataRequest.ExchangeStorageAndInventory => (storage, Bag.Inventory, new StorageAndInventoryExchangedData(storage, slot, other)),
            GameDataRequest.TakeFromStorage => (storage, Bag.Inventory, new ItemTakenFromStorageData(storage, slot, other, count)),
            _ => (Bag.Inventory, storage, (GameData)new ItemStoredData(storage, slot, other, count))
        };
        bool isExchange = request is GameDataRequest.ExchangeStorageItems or GameDataRequest.ExchangeStorageAndInventory;
        if (isExchange ? inventory.TryExchange(from, slot, to, other) : inventory.TryMove(from, slot, to, other, count))
            Post(new GameDataPacket(moved));
        else
            logger.LogInformation("Character {Name} cannot move an item from {From} {Slot} to {To} {Other}", _character!.Name, from, slot, to, other);
        Unlock(from, slot);
        Unlock(to, other);
    }

    private void MoveStorageMoney(int stored, int taken)
    {
        Character character = _character!;
        long change = (long)taken - stored;
        if (stored < 0 || taken < 0 || character.Money + change is < 0 or > MoneyData.Limit
            || character.StoredMoney - change is < 0 or > MoneyData.Limit)
            return;
        ChangeMoney((int)change);
        character.StoredMoney -= (int)change;
        Post(new GameDataPacket(new StorageMoneyMovedData(StorageOwner.Character, (int)change, (int)-change)));
    }

    private void SwitchFashionMode()
    {
        Character character = _character!;
        character.WearsFashion = !character.WearsFashion;
        world.SetFashionMode(character.Id, this, character.WearsFashion);
    }
}
