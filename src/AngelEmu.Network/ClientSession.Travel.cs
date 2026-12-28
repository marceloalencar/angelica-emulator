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
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Scrolls, the time of the wings and what the player gives to the genie.</summary>
internal sealed partial class ClientSession
{
    /// <summary>What the money looks like on the ground.</summary>
    private const int Money = 3044;
    private const int ResurrectionScroll = 3043;
    private const int MaxPickedUp = 64;

    // The client shows this many points of experience for each point of spirit.
    private const int ExperiencePerSpirit = 5;

    private long _nextResurrection = long.MinValue;
    private long? _fastFlight; // When it started

    private void ReviveWithItem()
    {
        Character character = _character!;
        long now = Environment.TickCount64;
        if (_inventory!.Count(Bag.Inventory, ResurrectionScroll) == 0 || now < _nextResurrection)
        {
            logger.LogInformation("Character {Name} has no scroll of resurrection, or used one a short time ago", character.Name);
            return;
        }
        if (!world.Revive(character.Id, this, PositionOf(character)))
            return;
        TimeSpan cooldown = catalog.FindItem(ResurrectionScroll)?.Cooldown ?? TimeSpan.Zero;
        _nextResurrection = now + (long)cooldown.TotalMilliseconds;
        BagItem used = _inventory.RemoveAll(Bag.Inventory, ResurrectionScroll, 1)[0];
        Post(new GameDataPacket(new ItemLostData(Bag.Inventory, (byte)used.Slot, 1, used.Template, ItemLostReason.Used),
            new CooldownData(CooldownData.Resurrection, cooldown)));
        PostStatus();
    }

    /// <summary>Goes to the nearest town after some time, if nothing stops it.</summary>
    private void UseTownScroll(BagItem scroll, ItemInfo info)
    {
        if (_fighter!.IsDead)
            return;
        StopAttack();
        Recall();
        _attack = new CancellationTokenSource();
        _ = UseTownScrollAsync(_character!, scroll, info, _attack.Token);
    }

    private async Task UseTownScrollAsync(Character character, BagItem scroll, ItemInfo info, CancellationToken cancellation)
    {
        try
        {
            world.Show(character.Id, this, new ItemUseStartedData(character.Id, info.Id, info.UseTime));
            await Task.Delay(info.UseTime, cancellation);
            lock (_stateLock)
            {
                // The scroll may be somewhere else now.
                if (!_inWorld || _character != character || cancellation.IsCancellationRequested || _fighter!.IsDead
                    || _inventory!.Find(Bag.Inventory, scroll.Slot)?.Template != scroll.Template)
                    return;
                _inventory.TryRemove(Bag.Inventory, scroll.Slot, 1);
                Post(new GameDataPacket(new ItemUsedData(Bag.Inventory, (byte)scroll.Slot, scroll.Template, 1)));
                world.ShowToOthers(character.Id, this, new ItemUseSeenData(character.Id, scroll.Template));
                Teleport(catalog.FindTown(PositionOf(character)) ?? StartPosition);
                characters.Update(character);
            }
        }
        catch (OperationCanceledException)
        {
            world.Show(character.Id, this, new ItemUseCanceledData(character.Id));
        }
        catch (Exception e)
        {
            logger.LogError(e, "The scroll of {Name} failed", character.Name);
        }
    }

    /// <summary>Feeds some wings with stones.</summary>
    private void ChargeWings(int slot, Bag bag, int wingsSlot, int count)
    {
        Inventory inventory = _inventory!;
        if (inventory.Find(Bag.Inventory, slot) is not BagItem stone || catalog.FindItem(stone.Template) is not { Kind: ItemKind.EnergyStone, Energy: > 0 } energy
            || inventory.Find(bag, wingsSlot) is not BagItem wings || catalog.FindItem(wings.Template) is not { Kind: ItemKind.Wings, TimePerElement: > 0 } info
            || wings.Data.Length < 8)
            return;
        int time = BinaryPrimitives.ReadInt32LittleEndian(wings.Data), missing = BinaryPrimitives.ReadInt32LittleEndian(wings.Data.AsSpan(4)) - time;
        long each = (long)energy.Energy * info.TimePerElement;
        int used = (int)Math.Min(Math.Min(count, stone.Count), (missing + each - 1) / each);
        if (used <= 0)
            return;
        inventory.TryRemove(Bag.Inventory, slot, used);
        SetWingsTime(bag, wings, time + (int)Math.Min(missing, used * each));
        Post(new GameDataPacket(new ItemLostData(Bag.Inventory, (byte)slot, used, stone.Template, ItemLostReason.Used)));
    }

    private void SetWingsTime(Bag bag, BagItem wings, int time)
    {
        byte[] data = [.. wings.Data];
        BinaryPrimitives.WriteInt32LittleEndian(data, time);
        _inventory!.Update(bag, wings with { Data = data });
        Post(new GameDataPacket(new WingsTimeData(bag, (byte)wings.Slot, time)));
    }

    /// <summary>While it lasts, it spends the time of the wings.</summary>
    private void FlyFaster(bool faster)
    {
        if (!faster)
        {
            StopFlyingFaster();
            return;
        }
        if (_fastFlight != null || !_fighter!.IsFlying || FindWings() == null || _inventory!.Find(Bag.Equipment, WingsSlot)!.Data is not { Length: >= 8 } data
            || BinaryPrimitives.ReadInt32LittleEndian(data) is not (> 0 and int time))
            return;
        long started = Environment.TickCount64;
        _fastFlight = started;
        Post(new GameDataPacket(new FastFlightData(true)));
        _ = WatchFastFlightAsync(_character!, started, time);
    }

    private async Task WatchFastFlightAsync(Character character, long started, int time)
    {
        for (int i = 0; i < time; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            if (!_inWorld || _character != character || _fastFlight != started)
                return;
            if (!_fighter!.IsFlying)
                break;
        }
        lock (_stateLock)
        {
            if (_inWorld && _character == character && _fastFlight == started)
            {
                StopFlyingFaster();
                characters.Update(character);
            }
        }
    }

    private void StopFlyingFaster()
    {
        if (_fastFlight is not long started)
            return;
        _fastFlight = null;
        Post(new GameDataPacket(new FastFlightData(false)));
        if (_inventory!.Find(Bag.Equipment, WingsSlot) is { Data.Length: >= 8 } wings && FindWings() != null)
        {
            int spent = Math.Max(1, (int)((Environment.TickCount64 - started + 999) / 1000));
            SetWingsTime(Bag.Equipment, wings, Math.Max(0, BinaryPrimitives.ReadInt32LittleEndian(wings.Data) - spent));
        }
    }

    /// <param name="change">Receives a copy of its data. Returns false when it is not possible.</param>
    /// <param name="describe">Receives the template of the genie.</param>
    private void ChangeGenie(Func<byte[], bool> change, Func<int, GameData> describe)
    {
        if (FindGenie() is not var (item, _, data) || !change(data))
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        item = _inventory!.Update(Bag.Equipment, item with { Data = data });
        GenieEnergy? energy = DescribeGenie();
        world.Change(_character!.Id, this, fighter => fighter.Genie = energy);
        Post(new GameDataPacket(describe(item.Template), new ItemDetailsData(Bag.Equipment, item)));
    }

    /// <summary>The genie learns with what the character gives up. It can't have a higher level than the character.</summary>
    private void GiveToGenie(int amount, bool isSpirit)
    {
        Character character = _character!;
        if (amount <= 0 || amount > (isSpirit ? character.Spirit : character.Experience)
            || FindGenie() is not var (_, _, data) || Genie.GetLevel(data) >= character.Level)
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        if (isSpirit)
            character.Spirit -= amount;
        else
            character.Experience -= amount;
        PostStatus();
        AddGenieExperience(isSpirit ? (int)Math.Min((long)amount * ExperiencePerSpirit, int.MaxValue) : amount);
    }
}
