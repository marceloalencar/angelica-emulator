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
    private const float SkillDistance = 40;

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

            // The effects may have ended while the player looked at something else.
            if (player.Visible.FirstOrDefault(c => c.Id == targetId) is Presence selected)
                session.Post(new GameDataPacket(DescribeBuffs(selected)));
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
            if (Find(characterId, session) is not Presence player)
                return;
            if (player.VisibleNpcs.FirstOrDefault(n => n.Id == npcId) is Npc npc && player.Position.DistanceTo(npc.Position) <= TalkDistance)
            {
                player.TalkingTo = npc;
                session.Post(new GameDataPacket(new NpcGreetingData(npcId)));
            }
            else if (player.Visible.FirstOrDefault(p => p.Id == npcId) is { Stall: not null } owner
                && player.Position.DistanceTo(owner.Position) <= TalkDistance)
            {
                player.StallOwner = owner;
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
            Presence? player = Find(characterId, session);
            if ((FindAttackTarget(player)?.Id ?? FindAttackRival(player)?.Id) is not int id)
                return null;
            player!.Pose = null;
            start(id);
            return id;
        }
    }

    /// <summary>Hits the player's target once.</summary>
    /// <param name="targetId">Nothing happens when the player selected something else since.</param>
    /// <returns>Null when it can't be attacked anymore.</returns>
    /// <param name="ammunition">What the attack spends.</param>
    public Strike? Attack(int characterId, ClientSession session, int targetId, byte ammunition = 0)
    {
        lock (_lock)
        {
            Presence? attacker = Find(characterId, session);
            if (attacker == null || attacker.TargetId != targetId)
                return null;
            Fighter fighter = attacker.Fighter;
            int damage = Roll(fighter.Stats.Damage, fighter.Stats.MaxDamage) + fighter.ExtraDamage;
            byte speed = fighter.Stats.AttackInterval;
            if (FindAttackRival(attacker) is Presence rival)
            {
                HitRival(attacker, rival, damage, false,
                    dealt => new GameDataPacket(new AttackMadeData(ammunition), new AttackResultData(rival.Id, dealt, speed)),
                    dealt => new OwnDamageData(characterId, dealt, speed), dealt => new AttackSeenData(characterId, rival.Id, dealt, speed));
                return new Strike(null);
            }
            if (FindAttackTarget(attacker) is not Npc npc)
                return null;
            return HitNpc(attacker, npc, damage, dealt =>
            {
                GameDataPacket seen = new(new AttackSeenData(characterId, npc.Id, dealt, speed));
                foreach (Presence other in attacker.Viewers)
                    other.Session.Post(seen);
                return new GameDataPacket(new AttackMadeData(ammunition), new AttackResultData(npc.Id, dealt, speed));
            });
        }
    }

    public bool CanCast(int characterId, ClientSession session, int targetId)
    {
        lock (_lock)
        {
            Presence? caster = Find(characterId, session);
            return FindSkillTarget(caster, targetId) != null || FindRival(caster, targetId, SkillDistance) != null;
        }
    }

    /// <summary>Hits with a skill, whose animation already ended.</summary>
    /// <param name="effect">Null when it is not known what the skill does.</param>
    /// <param name="power">Used without the effect. Multiplies the character's damage, the physical or the magic one, whichever is higher.</param>
    /// <returns>Null when it can't be done anymore.</returns>
    public Strike? CastAt(int characterId, ClientSession session, int targetId, int skillId, int mana, AttackEffect? effect, float power)
    {
        lock (_lock)
        {
            Presence? caster = Find(characterId, session);
            Presence? rival = FindRival(caster, targetId, SkillDistance);
            Npc? npc = FindSkillTarget(caster, targetId);
            if (caster == null || npc == null && rival == null || caster.Fighter.Mana < mana)
                return null;
            CharacterStats stats = caster.Fighter.Stats;
            caster.Fighter.Mana -= mana;
            bool isMagic = effect?.IsMagic ?? stats.MaxMagicDamage > stats.MaxDamage;
            double damage = isMagic ? Roll(stats.MagicDamage, stats.MaxMagicDamage) : Roll(stats.Damage, stats.MaxDamage);
            damage = effect == null ? damage * power : damage * effect.Base / 100 + effect.Extra + effect.Equipment / 100
                * (isMagic ? Roll(stats.EquipmentMagicDamage, stats.MaxEquipmentMagicDamage) : Roll(stats.EquipmentDamage, stats.MaxEquipmentDamage));
            if (npc == null)
            {
                // TODO: the damage that continues after the skill.
                HitRival(caster, rival!, (int)Math.Min(damage, int.MaxValue), isMagic,
                    dealt => new GameDataPacket(new SkillResultData(targetId, skillId, dealt, stats.AttackInterval)),
                    dealt => new OwnSkillDamageData(characterId, skillId, dealt), dealt => new SkillHitSeenData(characterId, targetId, skillId, dealt));
                return new Strike(null);
            }
            Strike strike = HitNpc(caster, npc, (int)Math.Min(damage, int.MaxValue), dealt =>
            {
                GameDataPacket seen = new(new SkillHitSeenData(characterId, npc.Id, skillId, dealt));
                foreach (Presence other in caster.Viewers)
                    other.Session.Post(seen);
                return new GameDataPacket(new SkillResultData(npc.Id, skillId, dealt, stats.AttackInterval));
            });
            if (effect != null)
                AddLaterDamage(caster, npc, skillId, effect, npc.Info?.Defense ?? 0);
            return strike;
        }
    }

    private static int Roll(int minimum, int maximum) => Random.Shared.Next(minimum, Math.Max(minimum, maximum) + 1);

    /// <param name="describe">Tells the player about the hit, from what remained of the damage.</param>
    private Strike HitNpc(Presence attacker, Npc npc, int damage, Func<int, GameDataPacket> describe)
    {
        attacker.Fighter.StartFight();
        if (npc.Info is { MaxDamage: > 0 })
            npc.TargetId ??= attacker.Id;
        damage = Reduce(damage, npc.Info?.Defense ?? 0, attacker.Fighter.Level);
        attacker.Session.Post(describe(damage));
        return new Strike(Wound(npc, damage, attacker.Id));
    }

    /// <returns>Null when it is still alive.</returns>
    private Kill? Wound(Npc npc, int damage, int attackerId)
    {
        npc.Health = Math.Max(0, npc.Health - damage);
        foreach (Presence player in _characters.Values)
        {
            if (player.TargetId == npc.Id)
                player.Session.Post(new GameDataPacket(npc.DescribeStatus()));
        }
        if (npc.Health > 0)
            return null;
        _laterDamage.RemoveAll(d => d.Npc == npc);
        return Share(npc, attackerId, new Kill(
            npc.Spawn.Template, npc.Spawn.Experience ?? 0, npc.Spawn.Spirit ?? 0, RollMoney(npc.Info), DieAsync(npc, attackerId)));
    }

    /// <summary>
    /// Gives the same to everyone of the team who is near, and lets it count for
    /// the quests of them all. How the official server shares it is not known.
    /// </summary>
    /// <returns>The part of who killed it.</returns>
    private Kill Share(Npc npc, int killerId, Kill kill)
    {
        if (!_characters.TryGetValue(killerId, out Presence? killer) || killer.Team == null)
            return kill;
        Presence[] others = [.. FindTeamNear(killer).Where(m => m != killer && m.Position.DistanceTo(npc.Position) <= AppearDistance)];
        int count = others.Length + 1;
        Kill part = kill with
        {
            Experience = (kill.Experience + count - 1) / count,
            Spirit = (kill.Spirit + count - 1) / count,
            Money = (kill.Money + count - 1) / count
        };
        foreach (Presence member in others)
            member.Session.Receive(member.Id, part);
        return part;
    }

    // The client only casts from the skill's own range, which the server does not know.
    private static Npc? FindSkillTarget(Presence? player, int targetId)
    {
        return player is { Fighter.IsDead: false }
            && player.VisibleNpcs.FirstOrDefault(n => n.Id == targetId) is Npc { MaxHealth: > 0, Health: > 0 } npc
            && MeasureCombat(player, npc.Position) <= SkillDistance ? npc : null;
    }

    private static Npc? FindAttackTarget(Presence? player)
    {
        return player is { Fighter.IsDead: false }
            && player.VisibleNpcs.FirstOrDefault(n => n.Id == player.TargetId) is Npc { MaxHealth: > 0, Health: > 0 } npc
            && MeasureCombat(player, npc.Position) <= GetAttackDistance(player) ? npc : null;
    }

    private Presence? FindAttackRival(Presence? player) => player == null ? null : FindRival(player, player.TargetId, GetAttackDistance(player));

    private static float GetAttackDistance(Presence player) => Math.Max(AttackDistance, player.Fighter.Stats.AttackRange + 4);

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
            if (npc.IsTemporary)
            {
                _npcs.Remove(npc);
                return;
            }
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
            npc.StopFight();
            npc.IsPresent = true;
            foreach (Presence player in _characters.Values)
            {
                if (player.Position.DistanceTo(npc.Position) <= AppearDistance && player.VisibleNpcs.Add(npc))
                    player.Session.Post(new GameDataPacket(new NpcRespawnedData(npc.Describe())));
            }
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
    public sealed record Kill(int Template, int Experience, int Spirit, int Money, Task Death);

    private sealed class Npc(int id, NpcSpawn spawn, MonsterInfo? info)
    {
        /// <summary>Null when the client's data does not have it as a monster.</summary>
        public MonsterInfo? Info => info;
        public Position Position { get; set; } = spawn.Position;

        /// <summary>It does not come back after it dies.</summary>
        public bool IsTemporary { get; init; }

        /// <summary>As in <see cref="Environment.TickCount64"/>, or null when it stays.</summary>
        public long? LeavesAt { get; init; }

        /// <summary>The character that it fights with, or null.</summary>
        public int? TargetId { get; set; }

        /// <summary>As in <see cref="Environment.TickCount64"/>.</summary>
        public long NextAttack { get; set; }

        /// <summary>When it looks for characters again, after it found no way to one.</summary>
        public long NextChase { get; set; }

        /// <summary>The one that it is using, or null.</summary>
        public MonsterSkill? Skill { get; set; }

        /// <summary>When it can use each one, or null before the fight.</summary>
        public Dictionary<int, long>? NextSkills { get; set; }

        public void StopFight()
        {
            TargetId = null;
            Skill = null;
            NextSkills = null;
        }

        /// <summary>When the idle animation starts or stops.</summary>
        public long NextAnimation { get; set; }
        public bool IsAnimated { get; set; }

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
