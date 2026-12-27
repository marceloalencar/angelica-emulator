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
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>The skills of the monsters, and damage that continues after a skill.</summary>
internal sealed partial class World
{
    // The same as in the official server.
    private const int DamageInterval = 3;

    // Not from the client, where it is not known. The recorded skills did a little more than twice a normal hit.
    private const float MonsterSkillPower = 2.5f;

    // The class of the skills that only monsters have. The client's data about some monsters
    // has other numbers in the place of the skills, and they are not of this class.
    private const int MonsterClass = 127;

    // As recorded. The client does not know it: these skills have no cooldown there.
    private static readonly TimeSpan MonsterSkillInterval = TimeSpan.FromSeconds(10);

    // What is seen around who bleeds. The ones of the other effects are not known.
    private const int BleedingIcon = 17;
    private const int VisibleBleeding = 14;

    private readonly List<LaterDamage> _laterDamage = [];

    /// <returns>True when the monster is using a skill, or just started one.</returns>
    private bool ActWithSkill(Npc npc, MonsterInfo info, Presence target, long now)
    {
        if (npc.Skill is MonsterSkill current)
        {
            if (now < current.End)
                return true;
            npc.Skill = null;
            Damage(npc, target, (int)(Roll(info.Damage, info.MaxDamage) * MonsterSkillPower), info, now,
                damage => new OwnSkillDamageData(npc.Id, current.Id, damage), damage => new SkillHitSeenData(npc.Id, target.Id, current.Id, damage));
            return true;
        }
        if (now < npc.NextAttack || info.Skills.Count == 0)
            return false;

        // Each one waits for its own time, also in the beginning of the fight.
        npc.NextSkills ??= FindAttacks(info).ToDictionary(s => s.Id, s => now + GetInterval(s));
        foreach (SkillInfo skill in FindAttacks(info))
        {
            if (now < npc.NextSkills.GetValueOrDefault(skill.Id))
                continue;
            SkillLevel numbers = skill.Levels[0];
            npc.NextSkills[skill.Id] = now + GetInterval(skill);
            npc.NextAttack = now + (long)(Math.Max(0.5f, info.AttackInterval) * 1000);
            npc.Skill = new MonsterSkill(skill.Id, now + (long)numbers.CastTime.TotalMilliseconds);
            ShowToViewers(npc, new SkillCastData(npc.Id, target.Id, skill.Id, (ushort)Math.Min(numbers.CastTime.TotalMilliseconds, ushort.MaxValue), 1));
            return true;
        }
        return false;
    }

    // TODO: the ones that weaken the characters or help the monsters.
    private IEnumerable<SkillInfo> FindAttacks(MonsterInfo info)
    {
        return info.Skills.Select(_catalog.FindSkill).OfType<SkillInfo>().Where(s => s is { Type: SkillType.Attack, Class: MonsterClass, Levels.Count: > 0 });
    }

    private static long GetInterval(SkillInfo skill)
    {
        TimeSpan cooldown = skill.Levels[0].Cooldown;
        return (long)(cooldown > TimeSpan.Zero ? cooldown : MonsterSkillInterval).TotalMilliseconds;
    }

    private void ShowToViewers(Npc npc, params GameData[] items)
    {
        GameDataPacket packet = new(items);
        foreach (Presence player in _characters.Values)
        {
            if (player.VisibleNpcs.Contains(npc))
                player.Session.Post(packet);
        }
    }

    /// <summary>Starts the damage that a skill does after its hit. The same skill does not count twice.</summary>
    private void AddLaterDamage(Presence attacker, Npc npc, int skillId, AttackEffect effect, int defense)
    {
        int count = effect.Seconds / DamageInterval;
        if (count <= 0 || effect.Later <= 0 || npc.Health <= 0)
            return;
        _laterDamage.RemoveAll(d => d.Npc == npc && d.SkillId == skillId);
        int damage = Reduce((int)(effect.Later / count), defense, attacker.Fighter.Level);
        _laterDamage.Add(new LaterDamage(attacker.Id, attacker.Session, npc, skillId, damage, effect.Icon,
            DateTimeOffset.UtcNow.AddSeconds(effect.Seconds)) { Remaining = count, Next = Environment.TickCount64 + DamageInterval * 1000 });
        if (effect.Icon != 0)
            ShowToViewers(npc, DescribeEffects(npc));
    }

    private void AdvanceLaterDamage(long now)
    {
        foreach (LaterDamage later in _laterDamage.Where(d => now >= d.Next).ToList())
        {
            // Another one may have killed it now.
            if (!_laterDamage.Contains(later))
                continue;
            later.Next += DamageInterval * 1000;
            later.Remaining--;
            Kill? kill = Wound(later.Npc, later.Damage, later.AttackerId);
            if (_characters.TryGetValue(later.AttackerId, out Presence? attacker) && attacker.Session == later.Session)
            {
                later.Session.Post(new GameDataPacket(new EffectDamageData(later.Npc.Id, later.Damage),
                    new EffectSourceData(later.AttackerId, later.Npc.Id, later.Damage, later.SkillId)));
                if (kill != null)
                    later.Session.Receive(later.AttackerId, kill);
            }
            if (later.Remaining > 0 || !_laterDamage.Remove(later) || later.Icon == 0)
                continue;
            ShowToViewers(later.Npc, DescribeEffects(later.Npc));
        }
    }

    private GameData[] DescribeEffects(Npc npc)
    {
        LaterDamage[] effects = [.. _laterDamage.Where(d => d.Npc == npc && d.Icon != 0).GroupBy(d => d.Icon).Select(g => g.MaxBy(d => d.End)!)];
        return
        [
            new VisibleEffectsData(npc.Id, effects.Any(d => d.Icon == BleedingIcon) ? [VisibleBleeding] : []),
            new BuffsData(npc.Id, [.. effects.Select(d => new ActiveBuff(d.Icon, d.End))])
        ];
    }

    /// <param name="End">As in <see cref="Environment.TickCount64"/>.</param>
    private sealed record MonsterSkill(int Id, long End);

    /// <param name="damage">Each time.</param>
    private sealed class LaterDamage(int attackerId, ClientSession session, Npc npc, int skillId, int damage, int icon, DateTimeOffset end)
    {
        public int AttackerId => attackerId;
        public ClientSession Session => session;
        public Npc Npc => npc;
        public int SkillId => skillId;
        public int Damage => damage;
        public int Icon => icon;

        /// <summary>For the client, which counts the time by itself.</summary>
        public DateTimeOffset End => end;
        public required int Remaining { get; set; }

        /// <summary>As in <see cref="Environment.TickCount64"/>.</summary>
        public required long Next { get; set; }
    }
}
