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

/// <summary>NPCs, targets and combat.</summary>
internal sealed partial class World
{
    // The client knows by the first bits that it is an NPC.
    private const int FirstNpcId = unchecked((int)0x84100001);

    // What the official server sends for the NPCs that can't be attacked.
    private const long InvulnerableHealth = 100_000_000;

    // The client only attacks from its own range. This leaves room for delays and big monsters.
    private const float AttackDistance = 10;
    private const float TalkDistance = 15;

    // The recorded lists have up to 29.
    private const int MaxNpcsPerMessage = 29;

    // Between the last hit and the death, for the animation. Measured in a recorded session.
    private static readonly TimeSpan DeathDelay = TimeSpan.FromMilliseconds(800);

    /// <summary>Selects a character or NPC that the player sees, or its own character.</summary>
    public void Select(int characterId, ClientSession session, int targetId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;

            GameData status;
            if (player.VisibleNpcs.FirstOrDefault(n => n.Id == targetId) is Npc npc)
                status = npc.DescribeStatus();
            else if (targetId == characterId)
                status = DescribeStatus(player, targetId);
            else if (player.Visible.FirstOrDefault(c => c.Id == targetId) is Presence other)
                status = DescribeStatus(other, other.TargetId ?? -1);
            else
                return;

            player.TargetId = targetId;
            session.Post(new GameDataPacket(new TargetSelectedData(targetId), status));
        }
    }

    public void ClearTarget(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            player.TargetId = null;
            session.Post(new GameDataPacket(new TargetClearedData()));
        }
    }

    public void Greet(int characterId, ClientSession session, int npcId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player
                && player.VisibleNpcs.FirstOrDefault(n => n.Id == npcId) is Npc npc
                && player.Position.DistanceTo(npc.Position) <= TalkDistance)
            {
                player.TalkingTo = npc;
                session.Post(new GameDataPacket(new NpcGreetingData(npcId)));
            }
        }
    }

    /// <returns>What the NPC that the player talks with offers, or null when there is none near.</returns>
    public NpcServices? FindServices(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            return Find(characterId, session) is { TalkingTo: Npc npc, Fighter.IsDead: false } player
                && player.Position.DistanceTo(npc.Position) <= TalkDistance
                ? _catalog.FindServices(npc.Spawn.Template) : null;
        }
    }

    private static CharacterStatusData DescribeStatus(Presence player, int targetId)
    {
        Fighter fighter = player.Fighter;
        return new CharacterStatusData(
            player.Id, (ushort)fighter.Level, fighter.Health, fighter.Stats.Health, fighter.Mana, fighter.Stats.Mana, targetId);
    }

    /// <returns>The id of the player's target, or null when it can't be attacked from there.</returns>
    /// <param name="start">Tells the player that it starts, which must never come after its own death.</param>
    public int? StartAttack(int characterId, ClientSession session, Action<int> start)
    {
        lock (_lock)
        {
            if (FindAttackTarget(Find(characterId, session)) is not Npc npc)
                return null;
            start(npc.Id);
            return npc.Id;
        }
    }

    /// <summary>Hits the player's target once.</summary>
    /// <param name="targetId">Nothing happens when the player selected something else since.</param>
    /// <returns>Null when it can't be attacked anymore.</returns>
    public Strike? Attack(int characterId, ClientSession session, int targetId)
    {
        lock (_lock)
        {
            Presence? attacker = Find(characterId, session);
            if (attacker == null || FindAttackTarget(attacker) is not Npc npc || npc.Id != targetId)
                return null;

            Fighter fighter = attacker.Fighter;
            fighter.LastFight = Environment.TickCount64;
            if (npc.Info is { MaxDamage: > 0 })
                npc.TargetId ??= characterId;
            int damage = Reduce(
                Random.Shared.Next(fighter.Stats.Damage, Math.Max(fighter.Stats.Damage, fighter.Stats.MaxDamage) + 1),
                npc.Info?.Defense ?? 0, fighter.Level);
            byte speed = fighter.Stats.AttackInterval;
            npc.Health = Math.Max(0, npc.Health - damage);
            session.Post(new GameDataPacket(new AttackMadeData(), new AttackResultData(npc.Id, damage, speed)));
            foreach (Presence player in _characters.Values)
            {
                if (player.TargetId == npc.Id)
                    player.Session.Post(new GameDataPacket(npc.DescribeStatus()));
            }
            if (npc.Health > 0)
                return new Strike(null);
            return new Strike(new Kill(npc.Spawn.Experience ?? 0, npc.Spawn.Spirit ?? 0, RollMoney(npc.Info), DieAsync(npc, characterId)));
        }
    }

    private static Npc? FindAttackTarget(Presence? player)
    {
        return player is { Fighter.IsDead: false }
            && player.VisibleNpcs.FirstOrDefault(n => n.Id == player.TargetId) is Npc { MaxHealth: > 0, Health: > 0 } npc
            && player.Position.DistanceTo(npc.Position) <= Math.Max(AttackDistance, player.Fighter.Stats.AttackRange + 4) ? npc : null;
    }

    /// <summary>Completes when the players know about the death. It appears again later.</summary>
    private async Task DieAsync(Npc npc, int killerId)
    {
        await Task.Delay(DeathDelay);
        lock (_lock)
        {
            GameDataPacket death = new(new NpcDiedData(npc.Id, killerId));
            foreach (Presence player in _characters.Values)
            {
                if (player.VisibleNpcs.Remove(npc))
                    player.Session.Post(death);
                if (player.TargetId == npc.Id)
                    player.TargetId = null;
            }
            npc.IsPresent = false;
            DropItems(npc);
        }
        _ = RespawnAsync(npc);
    }

    private async Task RespawnAsync(Npc npc)
    {
        await Task.Delay(TimeSpan.FromSeconds(npc.Spawn.RespawnSeconds));
        lock (_lock)
        {
            npc.Health = npc.MaxHealth;
            npc.Position = npc.Spawn.Position;
            npc.TargetId = null;
            npc.IsPresent = true;
            foreach (Presence player in _characters.Values)
                UpdateVisibleNpcs(player);
        }
    }

    /// <summary>Shows and hides the NPCs, after the player moved or they changed.</summary>
    private void UpdateVisibleNpcs(Presence player)
    {
        List<NearbyNpc> appeared = [];
        List<int> disappeared = [];
        foreach (Npc npc in _npcs)
        {
            float distance = player.Position.DistanceTo(npc.Position);
            if (player.VisibleNpcs.Contains(npc))
            {
                if (distance <= DisappearDistance)
                    continue;
                player.VisibleNpcs.Remove(npc);
                disappeared.Add(npc.Id);
            }
            else if (npc.IsPresent && distance <= AppearDistance)
            {
                player.VisibleNpcs.Add(npc);
                appeared.Add(npc.Describe());
            }
        }

        if (disappeared.Count > 0)
        {
            player.Session.Post(new GameDataPacket(
                disappeared.Count == 1 ? new CharacterDisappearedData(disappeared[0]) : new ManyDisappearedData(disappeared)));
            if (player.TargetId is int target && disappeared.Contains(target))
            {
                player.TargetId = null;
                player.Session.Post(new GameDataPacket(new TargetClearedData()));
            }
        }
        foreach (NearbyNpc[] group in appeared.Chunk(MaxNpcsPerMessage))
        {
            player.Session.Post(new GameDataPacket(
                group.Length == 1 ? new NpcAppearedData(group[0]) : new NpcsNearbyData(group)));
        }
    }

    /// <param name="Kill">Null when the target is still alive.</param>
    public sealed record Strike(Kill? Kill);

    /// <param name="Death">Completes when the players know about it.</param>
    public sealed record Kill(int Experience, int Spirit, int Money, Task Death);

    private sealed class Npc(int id, NpcSpawn spawn, MonsterInfo? info)
    {
        /// <summary>Null when the client's data does not have it as a monster.</summary>
        public MonsterInfo? Info => info;
        public Position Position { get; set; } = spawn.Position;

        /// <summary>The character that it fights with, or null.</summary>
        public int? TargetId { get; set; }

        /// <summary>As in <see cref="Environment.TickCount64"/>.</summary>
        public long NextAttack { get; set; }

        public int Id => id;
        public NpcSpawn Spawn => spawn;
        public long MaxHealth => spawn.Health ?? 0;
        public long Health { get; set; } = spawn.Health ?? 0;

        /// <summary>False from the death until it appears again.</summary>
        public bool IsPresent { get; set; } = true;

        public NearbyNpc Describe() => new(Id, Spawn.Template, Position, Spawn.Direction);

        public GameData DescribeStatus()
        {
            return MaxHealth > 0
                ? new NpcStatusData(Id, Health, MaxHealth, TargetId ?? -1)
                : new NpcStatusData(Id, InvulnerableHealth, InvulnerableHealth);
        }
    }
}
