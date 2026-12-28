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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>Monsters that fight back, death and recovery.</summary>
internal sealed partial class World
{
    private static readonly TimeSpan TickTime = TimeSpan.FromMilliseconds(500);

    // Farther than this from its place, a monster gives up.
    private const float ChaseDistance = 50;

    private const float MinAttackRange = 2;

    // In each meter. A floor that is higher than this is a wall, or a bridge over the monster.
    private const float MaxClimb = 1.5f;

    // Some platforms are not in the terrain. Who is up to this far above it may be on one.
    private const float MinPlatformHeight = 0.5f;
    private const float MaxPlatformHeight = 4;

    private const byte RunMode = 1;

    // Of the idle animations. The official server waits between 2 and 6 seconds in the recorded session.
    private const int AnimationTime = 3000;
    private const int MinAnimationPause = 2000;
    private const int MaxAnimationPause = 6000;

    private bool _evenTick;

    private void Tick(long now)
    {
        bool moved = false;
        foreach (Npc npc in _npcs)
        {
            if (npc is { IsPresent: true, Health: > 0, Info: MonsterInfo { MaxDamage: > 0 } info })
                moved |= Act(npc, info, now);
        }
        if (moved)
        {
            foreach (Presence player in _characters.Values)
                UpdateVisibleNpcs(player);
        }

        foreach (Npc npc in _npcs)
        {
            if (npc.Spawn.IdleAnimation is string animation && now >= npc.NextAnimation)
                Animate(npc, animation, now);
        }
        AdvanceLaterDamage(now);
        RemoveOldItems(now);
        _evenTick = !_evenTick;
        if (_evenTick)
        {
            AdvanceBuffs(now);
            Recover();
        }
    }

    private void Animate(Npc npc, string animation, long now)
    {
        npc.IsAnimated = !npc.IsAnimated;
        npc.NextAnimation = now + (npc.IsAnimated ? AnimationTime : Random.Shared.Next(MinAnimationPause, MaxAnimationPause));
        GameDataPacket packet = new(npc.IsAnimated
            ? new AnimationStartedData(npc.Id, animation, TimeSpan.FromMilliseconds(AnimationTime)) : new AnimationStoppedData(npc.Id));
        foreach (Presence player in _characters.Values)
        {
            if (player.VisibleNpcs.Contains(npc))
                player.Session.Post(packet);
        }
    }

    /// <returns>True when it moved.</returns>
    private bool Act(Npc npc, MonsterInfo info, long now)
    {
        if (npc.TargetId == null && info.IsAggressive)
        {
            npc.TargetId = _characters.Values
                .Where(p => p.Fighter is { IsDead: false, IsProtected: false } && MeasureCombat(p, npc.Position) <= info.SightRange)
                .MinBy(p => MeasureCombat(p, npc.Position))?.Id;
        }

        if (npc.TargetId is int id)
        {
            if (_characters.TryGetValue(id, out Presence? target) && target.Fighter is { IsDead: false, IsProtected: false }
                && MeasureCombat(target, npc.Spawn.Position) <= ChaseDistance)
            {
                float range = Math.Max(MinAttackRange, info.AttackRange);
                if (npc.Skill != null)
                {
                    ActWithSkill(npc, info, target, now);
                    return false;
                }
                if (MeasureCombat(target, npc.Position) > range)
                {
                    // It stays on the ground, under who flies.
                    // TODO: the monsters that also fly.
                    Position destination = target.Position;
                    if (target.Fighter.IsFlying)
                        destination = destination with { Height = _catalog.Terrain?.FindHeight(destination.X, destination.Z, destination.Height) ?? npc.Position.Height };
                    return Walk(npc, info, destination, destination.DistanceTo(npc.Position) - range / 2);
                }
                if (!ActWithSkill(npc, info, target, now) && now >= npc.NextAttack)
                {
                    npc.NextAttack = now + (long)(Math.Max(0.5f, info.AttackInterval) * 1000);
                    Hit(npc, info, target, now);
                }
                return false;
            }
            npc.StopFight();
        }

        // Back to its place, where it recovers.
        float away = npc.Position.DistanceTo(npc.Spawn.Position);
        if (away > 0.1f)
            return Walk(npc, info, npc.Spawn.Position, away);
        npc.Health = npc.MaxHealth;
        return false;
    }

    /// <summary>
    /// The height only counts for who flies: the server does not know all the floors, and
    /// nobody should escape by jumping.
    /// </summary>
    private static float MeasureCombat(Presence player, Position other)
    {
        return player.Fighter.IsFlying ? player.Position.DistanceInSpaceTo(other) : player.Position.DistanceTo(other);
    }

    /// <param name="distance">How far to go in that direction.</param>
    private bool Walk(Npc npc, MonsterInfo info, Position destination, float distance)
    {
        float total = npc.Position.DistanceTo(destination);
        float step = Math.Min(distance, info.RunSpeed * (float)TickTime.TotalSeconds);
        if (step <= 0 || total <= 0)
            return false;

        // TODO: avoid the obstacles.
        float part = Math.Min(1, step / total);
        Position next = new(
            npc.Position.X + (destination.X - npc.Position.X) * part,
            npc.Position.Height + (destination.Height - npc.Position.Height) * part,
            npc.Position.Z + (destination.Z - npc.Position.Z) * part);
        if (_catalog.Terrain is ITerrain terrain && !IsOnUnknownFloor(destination, terrain))
            next = next with { Height = FollowGround(npc.Position, next, terrain) };
        npc.Position = next;

        GameDataPacket packet = new(new CharacterMovedData(npc.Id, new MoveRequest(
            npc.Position, npc.Position, (ushort)TickTime.TotalMilliseconds, (ushort)(info.RunSpeed * 256), RunMode, 0)));
        foreach (Presence player in _characters.Values)
        {
            if (player.VisibleNpcs.Contains(npc))
                player.Session.Post(packet);
        }
        return true;
    }

    /// <returns>The height at the end, going one meter at a time.</returns>
    private static float FollowGround(Position from, Position to, ITerrain terrain)
    {
        int meters = (int)MathF.Ceiling(from.DistanceTo(to));
        float height = from.Height;
        for (int i = 1; i <= meters; i++)
        {
            float part = (float)i / meters;
            height = terrain.FindHeight(float.Lerp(from.X, to.X, part), float.Lerp(from.Z, to.Z, part), height + MaxClimb) ?? to.Height;
        }
        return height;
    }

    private static bool IsOnUnknownFloor(Position position, ITerrain terrain)
    {
        float above = position.Height - (terrain.FindHeight(position.X, position.Z, position.Height + MinPlatformHeight) ?? position.Height);
        return above is < -MinPlatformHeight or > MinPlatformHeight and < MaxPlatformHeight;
    }

    private void Hit(Npc npc, MonsterInfo info, Presence target, long now)
    {
        Damage(npc, target, Roll(info.Damage, info.MaxDamage), info, now,
            damage => new OwnDamageData(npc.Id, damage, (byte)Math.Clamp(info.AttackInterval * 20, 1, 255)));
    }

    /// <param name="describe">Tells the player about it, from what remained of the damage.</param>
    /// <param name="describeToOthers">The same for those who see the player, or null for nothing.</param>
    private void Damage(Npc npc, Presence target, int damage, MonsterInfo info, long now,
        Func<int, GameData> describe, Func<int, GameData>? describeToOthers = null)
    {
        Fighter fighter = target.Fighter;
        damage = Reduce(damage, fighter.Stats.Defense, info.Level);
        fighter.Health = Math.Max(0, fighter.Health - damage);
        fighter.LastFight = now;
        target.Session.Post(new GameDataPacket(describe(damage)));
        if (describeToOthers != null)
        {
            GameDataPacket seen = new(describeToOthers(damage));
            foreach (Presence other in target.Visible)
                other.Session.Post(seen);
        }
        ShowStatus(target);
        if (!fighter.IsDead)
            return;
        fighter.IsSitting = false;
        if (fighter.RemoveBuffs(_ => true))
            ShowBuffs(target);

        Dismount(target);
        if (fighter.IsFlying)
        {
            fighter.IsFlying = false;
            ShowToAll(target, new FlightEndedData(target.Id));
        }

        npc.StopFight();
        target.Session.Post(new GameDataPacket(new OwnDeathData(npc.Id, target.Position)));
        GameDataPacket death = new(new CharacterDiedData(npc.Id, target.Id));
        foreach (Presence other in target.Visible)
            other.Session.Post(death);
    }

    /// <summary>What remains of a hit after the defense. The formula is the one of older versions.</summary>
    private static int Reduce(int damage, int defense, int attackerLevel)
    {
        return Math.Max(1, (int)(damage * (1 - defense / (defense + Math.Max(1f, 40f * attackerLevel - 25)))));
    }

    private void Recover()
    {
        foreach (Presence player in _characters.Values)
        {
            if (player.Fighter.Recover())
                ShowStatus(player);
            if (player.Fighter.RecoverGenie() is GenieEnergyData energy)
                player.Session.Post(new GameDataPacket(energy));
            ShowFighting(player);
        }
    }

    /// <summary>Tells those who see the character when it starts or stops to fight.</summary>
    private static void ShowFighting(Presence player)
    {
        bool isFighting = player.Fighter.IsFighting;
        if (player.IsShownFighting == isFighting)
            return;
        player.IsShownFighting = isFighting;
        GameDataPacket packet = new(new CharacterFightingData(player.Id, isFighting));
        foreach (Presence other in player.Visible)
            other.Session.Post(packet);
    }

    /// <returns>False when it was not dead.</returns>
    public bool Revive(int characterId, ClientSession session, Position position)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: true } player)
                return false;
            player.Fighter.Health = Math.Max(1, player.Fighter.Stats.Health / 10);
            player.Fighter.Protect();
            CharacterRevivedData revived = new(characterId, position);
            // The client ignores the second one, and stays with the window of the dead, when something
            // else such as an attack replaced its state since the death. The first one brings it back.
            session.Post(new GameDataPacket(new OwnDeathData(0, player.Position), revived));
            GameDataPacket packet = new(revived);
            foreach (Presence other in player.Visible)
                other.Session.Post(packet);
            return true;
        }
    }

    /// <summary>Changes the character's state, for potions, new equipment and others.</summary>
    /// <returns>False when it is dead or not in the world.</returns>
    public bool Change(int characterId, ClientSession session, Action<Fighter> change)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } player)
                return false;
            change(player.Fighter);
            return true;
        }
    }
}
