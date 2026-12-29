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

    // For how long a monster ignores the characters after it found no way to one.
    private const int NoWayTime = 3000;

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

    // Between the times that it looks for items that must disappear.
    private const long ItemCheckTime = 5000;

    private bool _evenTick;
    private long _nextItemCheck;

    private void Tick(long now)
    {
        RemoveOldMonsters(now);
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
        AdvanceDuels(now);
        _evenTick = !_evenTick;
        if (_evenTick)
        {
            AdvanceBuffs(now);
            Recover(now);
            UpdateTeams(now);
            if (now >= _nextItemCheck)
            {
                _nextItemCheck = now + ItemCheckTime;
                foreach (Presence player in _characters.Values)
                    player.Session.RemoveExpired(player.Id);
            }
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
        if (npc.TargetId == null && info.IsAggressive && now >= npc.NextChase)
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
                if (MeasureCombat(target, npc.Position) <= range)
                {
                    if (!ActWithSkill(npc, info, target, now) && now >= npc.NextAttack)
                    {
                        npc.NextAttack = now + (long)(Math.Max(0.5f, info.AttackInterval) * 1000);
                        Hit(npc, info, target, now);
                    }
                    return false;
                }

                // It stays on the ground, under who flies.
                // TODO: the monsters that also fly.
                Position destination = target.Position;
                if (target.Fighter.IsFlying)
                    destination = destination with { Height = _catalog.Terrain?.FindHeight(destination.X, destination.Z, destination.Height) ?? npc.Position.Height };
                if (FindWay(npc, destination, range, target.Fighter.IsFlying) is List<Position> way)
                    return Walk(npc, info, way, destination, range / 2);
                npc.NextChase = now + NoWayTime;
            }
            npc.StopFight();
        }

        // Back to its place, where it recovers.
        Position home = npc.Spawn.Position;
        if (npc.Position.DistanceTo(home) > 0.1f)
        {
            List<Position> wayHome = _pathFinder?.FindWay(npc.Position, home, home) ?? [];
            if (wayHome.Count == 0 || wayHome[^1] != home)
                wayHome.Add(home);
            return Walk(npc, info, wayHome, home, 0);
        }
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

    /// <param name="range">How far from the character it can attack.</param>
    /// <returns>Null when it can't be reached.</returns>
    private List<Position>? FindWay(Npc npc, Position target, float range, bool isFlying)
    {
        if (_pathFinder == null || _catalog.Terrain is not ITerrain terrain)
            return [target];
        List<Position> way = _pathFinder.FindWay(npc.Position, target, npc.Spawn.Position);
        if ((way.Count > 0 ? way[^1] : npc.Position).DistanceTo(target) <= range)
            return way;

        // Someone who stands on a blocked place shows that it is a floor that the terrain does not know.
        if (isFlying || terrain.IsFree((int)MathF.Floor(target.X), (int)MathF.Floor(target.Z)))
            return null;
        way.Add(target);
        return way;
    }

    /// <param name="way">Where to turn, and where to stop.</param>
    /// <param name="margin">How far from the destination it can already stop.</param>
    /// <returns>True when it moved.</returns>
    private bool Walk(Npc npc, MonsterInfo info, List<Position> way, Position destination, float margin)
    {
        float total = 0;
        Position last = npc.Position;
        foreach (Position place in way)
        {
            total += last.DistanceTo(place);
            last = place;
        }
        float step = Math.Min(total - Math.Max(0, margin - last.DistanceTo(destination)), info.RunSpeed * (float)TickTime.TotalSeconds);
        if (step <= 0)
            return false;

        float walked = 0;
        Position next = npc.Position;
        foreach (Position place in way)
        {
            float distance = next.DistanceTo(place);
            if (distance <= 0)
                continue;
            float part = Math.Min(1, (step - walked) / distance);
            Position turned = next with { X = float.Lerp(next.X, place.X, part), Z = float.Lerp(next.Z, place.Z, part) };
            // The client shows it going straight, which can't be through a corner.
            if (walked > 0 && _pathFinder?.IsFree(npc.Position, turned) == false)
                break;
            next = turned;
            walked += distance * part;
            if (part < 1)
                break;
        }
        next = next with
        {
            Height = _catalog.Terrain is ITerrain terrain && !IsOnUnknownFloor(destination, terrain)
                ? FollowGround(npc.Position, next, terrain)
                : float.Lerp(npc.Position.Height, destination.Height, walked / total)
        };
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
        byte speed = (byte)Math.Clamp(info.AttackInterval * 20, 1, 255);
        Damage(npc, target, Roll(info.Damage, info.MaxDamage), info, now,
            damage => new OwnDamageData(npc.Id, damage, speed), damage => new AttackSeenData(npc.Id, target.Id, damage, speed));
    }

    /// <param name="describe">Tells the player about it, from what remained of the damage.</param>
    /// <param name="describeToOthers">The same for those who see the player, or null for nothing.</param>
    private void Damage(Npc npc, Presence target, int damage, MonsterInfo info, long now,
        Func<int, GameData> describe, Func<int, GameData>? describeToOthers = null)
    {
        damage = Reduce(damage, target.Fighter.Stats.Defense, info.Level);
        Hurt(npc.Id, target, damage, now, describe, describeToOthers);
        if (target.Fighter.IsDead)
            npc.StopFight();
    }

    /// <param name="describe">Tells the player about it, from the damage.</param>
    /// <param name="describeToOthers">The same for those who see the player, or null for nothing.</param>
    /// <param name="attacker">Another player, who already knows about it.</param>
    private void Hurt(int attackerId, Presence target, int damage, long now, Func<int, GameData> describe, Func<int, GameData>? describeToOthers,
        Presence? attacker = null)
    {
        Fighter fighter = target.Fighter;
        if (fighter.IsInvincible)
            damage = 0;
        fighter.Health = Math.Max(0, fighter.Health - damage);
        fighter.LastFight = now;
        target.Pose = null;
        // Nobody dies in a duel.
        Duel? lost = fighter.IsDead ? _duels.Find(d => d.HasStarted && d.Has(target) && d.Other(target).Id == attackerId) : null;
        if (lost != null)
            fighter.Health = 1;
        byte? worn = fighter.WornArmor.Count > 0 ? fighter.WornArmor[Random.Shared.Next(fighter.WornArmor.Count)] : null;
        target.Session.Post(new GameDataPacket(describe(damage) switch
        {
            OwnDamageData hit => hit with { WornSlot = worn },
            OwnSkillDamageData hit => hit with { WornSlot = worn },
            GameData other => other
        }));
        if (worn is byte slot)
            target.Session.WearArmor(target.Id, slot);
        if (describeToOthers != null)
        {
            GameDataPacket seen = new(describeToOthers(damage));
            foreach (Presence other in target.Viewers.Where(o => o != attacker))
                other.Session.Post(seen);
        }
        ShowStatus(target);
        if (lost != null)
            EndDuel(lost, lost.Other(target));
        if (!fighter.IsDead)
            return;
        GiveUpDuel(target);
        StopCarrying(target);
        BreakTrade(target);
        CloseStall(target);
        fighter.IsSitting = false;
        if (fighter.RemoveBuffs(_ => true))
            ShowBuffs(target);

        Dismount(target);
        if (fighter.IsFlying)
        {
            fighter.IsFlying = false;
            ShowToAll(target, new FlightEndedData(target.Id));
        }

        target.Session.Post(new GameDataPacket(new OwnDeathData(attackerId, target.Position)));
        target.Session.OfferRevival(target.Id);
        GameDataPacket death = new(new CharacterDiedData(attackerId, target.Id));
        foreach (Presence other in target.Viewers)
            other.Session.Post(death);
    }

    /// <summary>What remains of a hit after the defense. The formula is the one of older versions.</summary>
    private static int Reduce(int damage, int defense, int attackerLevel)
    {
        return Math.Max(1, (int)(damage * (1 - defense / (defense + Math.Max(1f, 40f * attackerLevel - 25)))));
    }

    private void Recover(long now)
    {
        foreach (Presence player in _characters.Values)
        {
            (int health, int mana) = player.Fighter.UseCharms(now);
            if (health > 0 || mana > 0)
                player.Session.SpendCharms(player.Id, health, mana);
            if (player.Fighter.Recover() || health > 0 || mana > 0)
                ShowStatus(player);
            if (player.Fighter.RecoverGenie() is GenieEnergyData energy)
                player.Session.Post(new GameDataPacket(energy));
            ShowFighting(player);
            Forgive(player, now);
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
        foreach (Presence other in player.Viewers)
            other.Session.Post(packet);
    }

    /// <returns>False when it was not dead.</returns>
    public bool Revive(int characterId, ClientSession session, Position position)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: true } player)
                return false;
            Revive(player, position, 10);
            return true;
        }
    }

    private static void Revive(Presence player, Position position, int healthPercent)
    {
        player.Revival = null;
        player.Fighter.Health = Math.Max(1, (int)((long)player.Fighter.Stats.Health * healthPercent / 100));
        player.Fighter.Protect();
        CharacterRevivedData revived = new(player.Id, position);
        // The client ignores the second one, and stays with the window of the dead, when something
        // else such as an attack replaced its state since the death. The first one brings it back.
        player.Session.Post(new GameDataPacket(new OwnDeathData(0, player.Position), revived));
        GameDataPacket packet = new(revived);
        foreach (Presence other in player.Viewers)
            other.Session.Post(packet);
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
