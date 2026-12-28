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

/// <summary>Healing and temporary effects.</summary>
internal sealed partial class World
{
    /// <param name="selectedId">What the player selected, or null.</param>
    /// <returns>The id of the character that the skill would help, or null when it can't be done.</returns>
    public int? FindSupportTarget(int characterId, ClientSession session, int? selectedId, SupportScope scope)
    {
        lock (_lock)
        {
            return FindSupportTarget(Find(characterId, session), selectedId, scope)?.Id;
        }
    }

    /// <summary>Helps with a skill, whose animation already ended.</summary>
    /// <returns>False when it can't be done anymore.</returns>
    public bool Support(int characterId, ClientSession session, int targetId, int skillId, int level, int mana, SupportEffect effect)
    {
        lock (_lock)
        {
            // TODO: the skills for groups should help the whole squad, when there are squads.
            Presence? caster = Find(characterId, session);
            if (caster == null || caster.Fighter.Mana < mana || FindSupportTarget(caster, targetId, effect.Scope) is not Presence target
                || target.Id != targetId)
                return false;

            // TODO: spend the chi, when there is chi.
            caster.Fighter.Mana -= mana;
            CharacterStats stats = caster.Fighter.Stats;
            int damage = Average(stats.Damage, stats.MaxDamage), magicDamage = Average(stats.MagicDamage, stats.MaxMagicDamage);

            GameDataPacket result = new(new SupportResultData(characterId, target.Id, skillId, (byte)level));
            session.Post(result);
            foreach (Presence other in caster.Viewers)
                other.Session.Post(result);

            Fighter fighter = target.Fighter;
            long now = Environment.TickCount64;
            foreach (BuffInfo buff in effect.Buffs)
            {
                fighter.Add(new Buff(buff, now, Resolve(buff.Healing),
                    Part(damage, buff.ExtraDamage) + Part(magicDamage, buff.ExtraMagicDamage)));
            }
            fighter.Restore(Resolve(effect.Healing), Part(fighter.Stats.Mana, effect.ManaPercent));
            if (effect.Buffs.Count > 0)
                ShowBuffs(target);
            ShowStatus(target);
            if (target != caster)
                ShowStatus(caster);
            return true;

            int Resolve(Healing healing)
            {
                return healing.Health + Part(magicDamage, healing.MagicPercent) + Part(fighter.Stats.Health, healing.HealthPercent);
            }
        }

        static int Average(int minimum, int maximum) => (int)(((long)minimum + maximum) / 2);
        static int Part(int value, int percent) => (int)((long)value * percent / 100);
    }

    private static Presence? FindSupportTarget(Presence? caster, int? selectedId, SupportScope scope)
    {
        if (caster is not { Fighter.IsDead: false })
            return null;

        // With a monster selected, for example, it is for its own character.
        if (scope != SupportScope.Target || caster.Visible.FirstOrDefault(c => c.Id == selectedId) is not Presence other)
            return caster;
        return !other.Fighter.IsDead && caster.Position.DistanceTo(other.Position) <= SkillDistance ? other : null;
    }

    /// <summary>What the effects restore, and the end of them.</summary>
    private void AdvanceBuffs(long now)
    {
        foreach (Presence player in _characters.Values)
        {
            Fighter fighter = player.Fighter;
            if (fighter.Buffs.Count == 0)
                continue;
            (int health, int mana) = (fighter.Health, fighter.Mana);
            foreach (Buff buff in fighter.Buffs)
            {
                (int restoredHealth, int restoredMana) = buff.Advance(now);
                fighter.Restore(restoredHealth, restoredMana);
            }
            bool ended = fighter.RemoveBuffs(b => b.HasEnded(now));
            if (ended)
                ShowBuffs(player);
            if (ended || health != fighter.Health || mana != fighter.Mana)
                ShowStatus(player);
        }
    }

    /// <summary>Tells the player its health and mana, and also those who selected the character.</summary>
    private void ShowStatus(Presence player)
    {
        player.Session.PostStatus();
        foreach (Presence other in _characters.Values)
        {
            if (other.TargetId == player.Id && other != player)
                other.Session.Post(new GameDataPacket(DescribeStatus(player, player.TargetId ?? -1)));
        }
    }

    /// <summary>After they changed.</summary>
    private static void ShowBuffs(Presence player)
    {
        Fighter fighter = player.Fighter;
        VisibleEffectsData effects = DescribeEffects(player);
        BuffsData buffs = DescribeBuffs(player);
        player.Session.Post(new GameDataPacket(
            new OwnPropertiesData(fighter.Stats, fighter.Health, fighter.BaseStats), new ExtraSkillLevelsData(),
            new OwnSpeedData(player.Id, fighter.Stats), effects, buffs));
        foreach (Presence other in player.Viewers)
            other.Session.Post(other.TargetId == player.Id ? new GameDataPacket(effects, buffs) : new GameDataPacket(effects));
    }

    /// <summary>For who comes back to the world with temporary effects.</summary>
    public void ShowOwnBuffs(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is { Fighter.Buffs.Count: > 0 } player)
                ShowBuffs(player);
        }
    }

    /// <summary>For someone who starts to see the character. Nothing when there is nothing to see.</summary>
    private static void ShowEffects(Presence player, Presence to)
    {
        if (DescribeEffects(player) is { Effects.Count: > 0 } effects)
            to.Session.Post(new GameDataPacket(effects));
        if (player.Team != null)
            to.Session.Post(new GameDataPacket(DescribeTeamState(player)));
        if (player.IsInPvp)
            to.Session.Post(new GameDataPacket(new PvpEnabledData(player.Id)));
        if (player.Pose is ushort pose)
            to.Session.Post(new GameDataPacket(new PoseData(player.Id, pose)));
        // Whoever of the two appears last completes it.
        if ((player.CarriedBy ?? player) is { Carried.Count: > 0 } carrier)
            to.Session.Post(new GameDataPacket(DescribeCarried(carrier)));
    }

    private static VisibleEffectsData DescribeEffects(Presence player)
    {
        return new VisibleEffectsData(player.Id, [.. player.Fighter.Buffs.Select(b => b.Info.VisibleEffect).Where(e => e > 0)]);
    }

    private static BuffsData DescribeBuffs(Presence player)
    {
        return new BuffsData(player.Id, [.. player.Fighter.Buffs.Select(b => new ActiveBuff(b.Info.Icon, b.End))]);
    }
}
