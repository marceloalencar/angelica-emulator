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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>What the client only offers to the accounts with some VIP level, which it calls crown, and the portals, which are more for them.</summary>
internal sealed partial class ClientSession
{
    private const int LevelToRepair = 1;
    private const int LevelToRevive = 5;
    private const int LevelForEnemies = 6;

    // The client has the same limits.
    private static readonly int[] MaxPortals = [3, 3, 3, 3, 3, 6, 10];
    private const int MaxPortalName = 6;
    private const int MaxEnemies = 100;

    /// <summary>The client also checks if the character has one.</summary>
    private static readonly int[] EnemyTrackers = [48312, 48311];

    private int _vipPoints;
    private int _vipLevel;
    private List<Portal> _portals = [];
    private List<Enemy> _enemies = [];

    private void LoadVip()
    {
        Character character = _character!;
        _vipPoints = accounts.LoseVipPoints(_account!.Id, DateTime.UtcNow.Date, catalog.Vip.LoseDays);
        _vipLevel = catalog.Vip.GetLevel(_vipPoints);
        _portals = JsonSerializer.Deserialize<List<Portal>>(character.Portals ?? "[]")!;
        _enemies = JsonSerializer.Deserialize<List<Enemy>>(character.Enemies ?? "[]")!;
    }

    private VipData DescribeVip() => new(_vipLevel, _vipPoints);

    private GameData[] DescribePortals() => [new SkyPointsData(_character!.SkyPoints), new PortalsData(_portals)];

    /// <returns>False when it is not one of these.</returns>
    private bool TryHandleVip(GameDataRequest request)
    {
        PacketReader reader = new(request.Data);
        switch (request.Id)
        {
            case GameDataRequest.RepairFromAnywhere:
                if (HasVipLevel(LevelToRepair))
                    Repair(RepairRequest.Everything);
                return true;

            case GameDataRequest.ReviveWithCash:
                if (HasVipLevel(LevelToRevive))
                    ReviveWithCash();
                return true;

            case GameDataRequest.Portal:
                HandlePortal(PortalRequest.Parse(request.Data));
                return true;

            case GameDataRequest.ChangeEnemy:
                EnemyOperation operation = (EnemyOperation)reader.ReadByte();
                int id = reader.ReadInt32LittleEndian();
                if (!HasVipLevel(LevelForEnemies))
                    return true;
                if (operation == EnemyOperation.Add)
                    AddEnemy(id);
                else if (operation == EnemyOperation.Remove)
                    RemoveEnemy(id);
                return true;

            case GameDataRequest.FindEnemy:
                if (HasVipLevel(LevelForEnemies))
                    FindEnemy(reader.ReadInt32LittleEndian());
                return true;

            default:
                return false;
        }
    }

    private bool HasVipLevel(int level)
    {
        if (_vipLevel >= level)
            return true;
        logger.LogInformation("Character {Name} asked for something of VIP level {Level}, but has {Current}", _character!.Name, level, _vipLevel);
        return false;
    }

    /// <summary>Another session may call it, with the world locked.</summary>
    public void OfferRevival(int characterId)
    {
        _ = Task.Run(() =>
        {
            lock (_stateLock)
            {
                if (_inWorld && _character?.Id == characterId && _vipLevel >= LevelToRevive)
                    Post(new GameDataPacket(new CashRevivalData(catalog.Vip.RevivalPrice, accounts.GetCash(_account!.Id))));
            }
        });
    }

    // TODO: the official server increases the price for some time after each one, but the client does not have how much.
    private void ReviveWithCash()
    {
        if (!_fighter!.IsDead || !accounts.TryPayWithCash(_account!.Id, catalog.Vip.RevivalPrice))
            return;
        world.Revive(_character!.Id, this, PositionOf(_character));
        Post(new GameDataPacket(new CashData(accounts.GetCash(_account.Id))));
        PostStatus();
    }

    private void HandlePortal(PortalRequest request)
    {
        Character character = _character!;
        int index = _portals.FindIndex(p => p.Id == request.Id);
        bool hasGoodName = request.Name.Length is > 0 and <= MaxPortalName && !request.Name.Any(char.IsControl);
        switch (request.Operation)
        {
            case PortalOperation.Add when hasGoodName && !_fighter!.IsDead && _portals.Count < MaxPortals[Math.Min(_vipLevel, MaxPortals.Length - 1)]:
                Portal portal = new(_portals.Select(p => p.Id).DefaultIfEmpty().Max() + 1, request.Name, PositionOf(character));
                _portals.Add(portal);
                Post(new GameDataPacket(new PortalAddedData(portal)));
                break;

            case PortalOperation.Remove when index >= 0:
                _portals.RemoveAt(index);
                Post(new GameDataPacket(new PortalRemovedData(request.Id)));
                break;

            case PortalOperation.Rename when index >= 0 && hasGoodName:
                _portals[index] = _portals[index] with { Name = request.Name };
                Post(new GameDataPacket(new PortalRenamedData(request.Id, request.Name)));
                break;

            case PortalOperation.Use when index >= 0 && character.SkyPoints > 0 && !_fighter!.IsDead:
                character.SkyPoints--;
                Post(new GameDataPacket(new SkyPointsData(character.SkyPoints)));
                Teleport(_portals[index].Position);
                break;

            default:
                logger.LogInformation("Character {Name} could not do this with a portal: {Request}", character.Name, request);
                return;
        }
        character.Portals = JsonSerializer.Serialize(_portals);
        characters.Update(character);
    }

    private void UseSkyStone(BagItem stone, ItemInfo info)
    {
        Character character = _character!;
        int slot = stone.Slot;
        if (_inventory!.TryRemove(Bag.Inventory, slot, 1) == null)
            return;
        character.SkyPoints = (int)Math.Min(int.MaxValue, (long)character.SkyPoints + info.Energy);
        characters.Update(character);
        Post(new GameDataPacket(
            new ItemLostData(Bag.Inventory, (byte)slot, 1, info.Id, ItemLostReason.Used),
            new SkyPointsData(character.SkyPoints, true)));
    }

    /// <summary>The client says that the list needs a higher level when it is answered without it.</summary>
    private void ShowEnemies()
    {
        if (_vipLevel < LevelForEnemies)
            return;
        Post(new EnemiesReply(_character!.Id, [.. _enemies.Select(e => (e, world.IsIn(e.CharacterId)))]));
        ShowFriendDetails();
    }

    private void AddEnemy(int id)
    {
        Character character = _character!;
        Character? other = characters.Find(id);
        Enemy? oldest = _enemies.Where(e => !e.IsLocked).MinBy(e => e.AddedAt);
        EnemyResult result =
            other == null || id == character.Id || _enemies.Exists(e => e.CharacterId == id) ? EnemyResult.Failed :
            _friends!.Has(id) ? EnemyResult.IsFriend :
            !world.IsIn(id) ? EnemyResult.NotOnline :
            _enemies.Count >= MaxEnemies && oldest == null ? EnemyResult.ListIsFull : EnemyResult.Success;
        Enemy enemy = new(id, other?.Name ?? "", other == null ? (byte)0 : new CharacterInfo(other.Info).Class, false, (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        if (result == EnemyResult.Success)
        {
            // The client does the same.
            if (_enemies.Count >= MaxEnemies)
                _enemies.Remove(oldest!);
            _enemies.Add(enemy);
            StoreEnemies();
        }
        Post(new EnemyChangedReply(result, EnemyOperation.Add, character.Id, enemy));
        if (result == EnemyResult.Success)
            ShowFriendDetails();
    }

    private void RemoveEnemy(int id)
    {
        if (_enemies.Find(e => e.CharacterId == id) is not Enemy enemy)
            return;
        _enemies.Remove(enemy);
        StoreEnemies();
        Post(new EnemyChangedReply(EnemyResult.Success, EnemyOperation.Remove, _character!.Id, enemy));
    }

    private void FindEnemy(int id)
    {
        Character character = _character!;
        int index = _enemies.FindIndex(e => e.CharacterId == id);
        int tracker = EnemyTrackers.FirstOrDefault(t => _inventory!.Count(Bag.Inventory, t) > 0);
        if (index < 0 || tracker == 0)
            return;
        if (world.FindPlace(id) is not Position place)
        {
            // Without the enemy, since the client would say that it is already in the list.
            Post(new EnemyChangedReply(EnemyResult.NotOnline, EnemyOperation.Add, character.Id, new Enemy(0, "", 0, false, 0)));
            return;
        }
        BagItem used = _inventory!.RemoveAll(Bag.Inventory, tracker, 1)[0];
        Post(new GameDataPacket(
            new ItemLostData(Bag.Inventory, (byte)used.Slot, 1, used.Template, ItemLostReason.Used),
            new EnemyPlaceData(id, place)));
        if (!_enemies[index].IsLocked)
        {
            _enemies[index] = _enemies[index] with { IsLocked = true };
            Post(new EnemyChangedReply(EnemyResult.Success, EnemyOperation.Lock, character.Id, _enemies[index]));
        }
        StoreEnemies();
    }

    private void StoreEnemies()
    {
        _character!.Enemies = JsonSerializer.Serialize(_enemies);
        characters.Update(_character);
    }
}
