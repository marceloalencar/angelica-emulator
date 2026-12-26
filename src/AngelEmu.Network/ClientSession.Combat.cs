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

/// <summary>Attacking monsters. They don't fight back yet.</summary>
internal sealed partial class ClientSession
{
    private CancellationTokenSource? _attack;
    private long _lastAttack;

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
            CharacterStats stats = rules.GetStats(character);
            TimeSpan timeBetweenAttacks = TimeSpan.FromSeconds(stats.AttackInterval / 20.0);

            // Asking again and again does not make it faster.
            TimeSpan wait = timeBetweenAttacks - TimeSpan.FromMilliseconds(Environment.TickCount64 - _lastAttack);
            if (wait > TimeSpan.Zero && _lastAttack != 0)
                await Task.Delay(wait, cancellation);

            if (world.FindAttackTarget(character.Id, this) is int target)
            {
                PostInWorld(character, new GameDataPacket(new AttackStartedData(target, stats.AttackInterval), StatusOf(character, true)));
                while (true)
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (world.Attack(character.Id, this, target, stats.Damage, stats.AttackInterval) is not World.Strike strike)
                        break;
                    _lastAttack = Environment.TickCount64;
                    if (strike.Kill is World.Kill kill)
                    {
                        // Counts even if the player leaves before the monster falls.
                        int levels = rules.AddExperience(character, kill.Experience);
                        character.Spirit += kill.Spirit;
                        characters.Update(character);
                        await kill.Death;
                        PostInWorld(character, new GameDataPacket(new ExperienceGainedData(kill.Experience, kill.Spirit)));
                        if (levels > 0)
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
        PostInWorld(character, new GameDataPacket(new AttackStoppedData(reason), StatusOf(character, false)));
    }

    private void ShowLevelUp(Character character)
    {
        logger.LogInformation("Character {Name} reached level {Level}", character.Name, character.Level);
        world.Show(character.Id, this, new LevelUpData(character.Id));
        PostInWorld(character, new GameDataPacket(new OwnPropertiesData(rules.GetStats(character))));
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
        CharacterStats stats = rules.GetStats(character);
        await SendAsync(new GameDataPacket(
            new AttributesAddedData(request, stats.FreePoints),
            new OwnPropertiesData(stats),
            StatusOf(character)), cancellation);
    }

    private OwnStatusData StatusOf(Character character, bool inCombat = false)
    {
        CharacterStats stats = rules.GetStats(character);
        return new OwnStatusData((ushort)character.Level, stats.Health, stats.Mana, character.Experience, character.Spirit, inCombat);
    }

    /// <param name="targetId">Who that character selected.</param>
    private GameData? DescribeStatus(int id, int targetId)
    {
        if ((id == _character!.Id ? _character : characters.Find(id)) is not Character character)
            return null;
        CharacterStats stats = rules.GetStats(character);
        return new CharacterStatusData(id, (ushort)character.Level, stats.Health, stats.Mana, targetId);
    }
}
