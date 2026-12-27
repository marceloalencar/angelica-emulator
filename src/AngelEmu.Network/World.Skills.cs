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

/// <summary>Damage that continues after a skill.</summary>
internal sealed partial class World
{
    // The same as in the official server.
    private const int DamageInterval = 3;

    // What is seen around who bleeds. The ones of the other effects are not known.
    private const int BleedingIcon = 17;
    private const int VisibleBleeding = 14;

    private readonly List<LaterDamage> _laterDamage = [];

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
