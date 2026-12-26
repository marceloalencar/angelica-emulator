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

/// <summary>Attacking monsters, and what the player gains.</summary>
internal sealed partial class ClientSession
{
    private CancellationTokenSource? _attack;
    private long _lastAttack;
    private Fighter? _fighter;

    /// <summary>Attacks the selected target in the background, until something stops it.</summary>
    private void StartAttack()
    {
        StopAttack();
        _attack = new CancellationTokenSource();
        _ = AttackAsync(_character!, _attack.Token);
    }

    private void StopAttack()
    {
        _attack?.Cancel();
        _attack = null;
    }

    private async Task AttackAsync(Character character, CancellationToken cancellation)
    {
        int reason = AttackStoppedData.Cancelled;
        try
        {
            CharacterStats stats = _fighter!.Stats;
            TimeSpan timeBetweenAttacks = TimeSpan.FromSeconds(stats.AttackInterval / 20.0);

            // Asking again and again does not make it faster.
            TimeSpan wait = timeBetweenAttacks - TimeSpan.FromMilliseconds(Environment.TickCount64 - _lastAttack);
            if (wait > TimeSpan.Zero && _lastAttack != 0)
                await Task.Delay(wait, cancellation);

            Fighter attacker = _fighter;
            if (world.StartAttack(character.Id, this, id => PostInWorld(character, new GameDataPacket(
                new AttackStartedData(id, stats.AttackInterval), StatusOf(character, attacker, true)))) is int target)
            {
                while (true)
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (world.Attack(character.Id, this, target) is not World.Strike strike)
                        break;
                    _lastAttack = Environment.TickCount64;
                    if (strike.Kill is World.Kill kill)
                    {
                        // Counts even if the player leaves before the monster falls.
                        int levels = catalog.Rules.AddExperience(character, kill.Experience);
                        character.Spirit += kill.Spirit;
                        characters.Update(character);
                        await kill.Death;
                        PostInWorld(character, new GameDataPacket(new ExperienceGainedData(kill.Experience, kill.Spirit)));
                        if (levels > 0 && _inWorld && _character == character)
                            ShowLevelUp(character);
                        reason = AttackStoppedData.TargetDied;
                        break;
                    }
                    await Task.Delay(timeBetweenAttacks, cancellation);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            logger.LogError(e, "The attack of {Name} failed", character.Name);
        }
        if (_fighter is Fighter fighter)
            PostInWorld(character, new GameDataPacket(new AttackStoppedData(reason), StatusOf(character, fighter)));
    }

    private void ShowLevelUp(Character character)
    {
        logger.LogInformation("Character {Name} reached level {Level}", character.Name, character.Level);
        world.Show(character.Id, this, new LevelUpData(character.Id));
        UpdateStats();
    }

    private void UpdateStats()
    {
        Character character = _character!;
        CharacterStats stats = catalog.Rules.GetStats(character);
        world.Change(character.Id, this, fighter => fighter.Update(stats, character.Level));
        PostInWorld(character, new GameDataPacket(new OwnPropertiesData(stats, _fighter!.Health)));
    }

    private void ReviveInTown()
    {
        Position town = catalog.FindTown(PositionOf(_character!)) ?? StartPosition;
        if (!world.Revive(_character!.Id, this, town))
            return;
        MoveTo(town);
        Post(new GameDataPacket(new OwnPlaceData(town)));
        PostStatus();
        world.Teleport(_character.Id, this, town);
    }

    /// <summary>The attack may end after the player went back to the character list.</summary>
    private void PostInWorld(Character character, ServerPacket packet)
    {
        if (_inWorld && _character == character)
            Post(packet);
    }

    private async Task AddAttributesAsync(AddAttributesRequest request, CancellationToken cancellation)
    {
        Character character = _character!;
        if (!CharacterRules.TryAddAttributes(character, request))
        {
            logger.LogWarning("Character {Name} does not have the points for {Request}", character.Name, request);
            return;
        }
        characters.Update(character);
        CharacterStats stats = catalog.Rules.GetStats(character);
        world.Change(character.Id, this, fighter => fighter.Update(stats, character.Level));
        await SendAsync(new GameDataPacket(
            new AttributesAddedData(request, stats.FreePoints),
            new OwnPropertiesData(stats, _fighter!.Health),
            StatusOf(character, _fighter)), cancellation);
    }

    /// <summary>Tells the player its health, experience and others.</summary>
    public void PostStatus()
    {
        if (_character is Character character && _fighter is Fighter fighter)
            PostInWorld(character, new GameDataPacket(StatusOf(character, fighter, fighter.IsFighting)));
    }

    private static OwnStatusData StatusOf(Character character, Fighter fighter, bool inCombat = false)
    {
        return new OwnStatusData((ushort)character.Level, fighter.Health, fighter.Stats.Health, fighter.Mana, fighter.Stats.Mana,
            character.Experience, character.Spirit, inCombat);
    }
}
