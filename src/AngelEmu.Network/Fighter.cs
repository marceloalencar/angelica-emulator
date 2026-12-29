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

/// <summary>The state of a character in the world. The world changes it, under its lock.</summary>
internal sealed class Fighter(CharacterStats stats, int level, int? health, int? mana)
{
    // Nobody recovers while fighting.
    private const long RecoveryDelay = 5000;

    // Not from the official server, where it is not known.
    private const long ProtectionTime = 30_000;

    // Also not from the official server: sitting restores this part of the maximum every second.
    private const int SittingPart = 50;

    private readonly List<Buff> _buffs = [];
    private long _protectedUntil = long.MinValue;
    private int _genieEnergy; // In hundredths

    /// <summary>With the temporary effects.</summary>
    public CharacterStats Stats { get; private set; } = stats;

    /// <summary>Without the temporary effects.</summary>
    public CharacterStats BaseStats { get; private set; } = stats;

    public IReadOnlyList<Buff> Buffs => _buffs;
    public int ExtraDamage => _buffs.Sum(b => b.ExtraDamage);
    public int Level { get; private set; } = level;

    /// <summary>Only to show it to the others.</summary>
    public byte Cultivation { get; set; }

    // Someone who left while dead comes back with a little health.
    public int Health { get; set; } = health is int h ? Math.Clamp(h, Math.Min(stats.Health, Math.Max(1, stats.Health / 10)), stats.Health) : stats.Health;
    public int Mana { get; set; } = mana is int m ? Math.Clamp(m, 0, stats.Mana) : stats.Mana;
    public bool IsDead => Health <= 0;

    /// <summary>Who sits recovers faster, until it moves or attacks.</summary>
    public bool IsSitting { get; set; }

    public ushort EquipmentChecksum { get; set; }

    public bool IsFlying { get; set; }

    /// <summary>What it rides, or null.</summary>
    public Mount? Mount { get; private set; }

    public void Ride(Mount? mount)
    {
        Mount = mount;
        UpdateBuffs();
    }

    /// <summary>When it last hit or was hit, as in <see cref="Environment.TickCount64"/>.</summary>
    public long LastFight { get; set; } = long.MinValue / 2;

    /// <summary>It attacked a player who had done nothing. As in <see cref="Environment.TickCount64"/>, or null.</summary>
    public long? InvaderUntil { get; set; }

    /// <summary>How many of them it killed, until <see cref="MurdererUntil"/>.</summary>
    public int Murders { get; set; }
    public DateTime MurdererUntil { get; set; }

    /// <summary>Anyone who accepts to fight can attack it freely.</summary>
    public bool IsGuilty => InvaderUntil != null || Murders > 0;

    /// <summary>A game master that nothing hurts.</summary>
    public bool IsInvincible { get; set; }

    /// <summary>A game master that nobody sees.</summary>
    public bool IsInvisible { get; set; }

    /// <summary>Monsters ignore who has just revived, until it attacks.</summary>
    public bool IsProtected => IsInvincible || IsInvisible || Environment.TickCount64 < _protectedUntil;

    public void Protect() => _protectedUntil = Environment.TickCount64 + ProtectionTime;

    public void StartFight()
    {
        LastFight = Environment.TickCount64;
        IsSitting = false;
        _protectedUntil = long.MinValue;
    }

    public bool IsFighting => Environment.TickCount64 - LastFight < RecoveryDelay;

    /// <summary>After changing the level, the attributes or the equipment. Who was complete remains so.</summary>
    /// <summary>The slots of the equipment that wears out when something hits the character.</summary>
    public IReadOnlyList<byte> WornArmor { get; set; } = [];

    public void Update(CharacterStats baseStats, int level)
    {
        CharacterStats stats = ApplyBuffs(baseStats);
        if (!IsDead)
        {
            Health = Health >= Stats.Health || level > Level ? stats.Health : Math.Min(Health, stats.Health);
            Mana = Mana >= Stats.Mana || level > Level ? stats.Mana : Math.Min(Mana, stats.Mana);
        }
        BaseStats = baseStats;
        Stats = stats;
        Level = level;
    }

    /// <summary>Restores up to the maximum. The dead stay dead.</summary>
    public void Restore(int health, int mana)
    {
        if (IsDead)
            return;
        Health = (int)Math.Clamp((long)Health + health, 1, Stats.Health);
        Mana = (int)Math.Clamp((long)Mana + mana, 0, Stats.Mana);
    }

    /// <summary>For every second.</summary>
    /// <returns>False when nothing changed.</returns>
    public bool Recover()
    {
        if (IsDead || IsFighting || Health >= Stats.Health && Mana >= Stats.Mana)
            return false;
        Restore(Stats.HealthRecovery + (IsSitting ? 1 + Stats.Health / SittingPart : 0),
            Stats.ManaRecovery + (IsSitting ? 1 + Stats.Mana / SittingPart : 0));
        return true;
    }

    // What it wears, which the session knows, and when each one can work again.
    private Charm? _healthCharm;
    private Charm? _manaCharm;
    private long _nextHealthCharm = long.MinValue;
    private long _nextManaCharm = long.MinValue;

    public void SetCharms(Charm? health, Charm? mana) => (_healthCharm, _manaCharm) = (health, mana);

    /// <summary>For every second, also while fighting. A charm gives all that is missing, or what it still has.</summary>
    /// <param name="now">As in <see cref="Environment.TickCount64"/>.</param>
    /// <returns>What each one gave.</returns>
    public (int Health, int Mana) UseCharms(long now)
    {
        if (IsDead)
            return default;
        int health = Use(ref _healthCharm, ref _nextHealthCharm, Health, Stats.Health);
        int mana = Use(ref _manaCharm, ref _nextManaCharm, Mana, Stats.Mana);
        Restore(health, mana);
        return (health, mana);

        int Use(ref Charm? charm, ref long next, int current, int maximum)
        {
            if (charm is not { Amount: > 0 } || now < next || current >= maximum * charm.Trigger)
                return 0;
            int given = Math.Min(maximum - current, charm.Amount);
            next = now + (long)charm.Cooldown.TotalMilliseconds;
            charm = charm with { Amount = charm.Amount - given };
            return given;
        }
    }

    /// <summary>The genie that it uses, or null. Another one starts without energy.</summary>
    public GenieEnergy? Genie
    {
        get;
        set
        {
            if (field?.Template != value?.Template)
                _genieEnergy = 0;
            field = value;
        }
    }

    /// <summary>For every second, also while fighting.</summary>
    /// <returns>What the genie has now, or null when nothing changed.</returns>
    public GenieEnergyData? RecoverGenie()
    {
        if (Genie == null || _genieEnergy >= Genie.Maximum * 100)
            return null;
        _genieEnergy = Math.Min(_genieEnergy + Genie.Recovery, Genie.Maximum * 100);
        return new GenieEnergyData(_genieEnergy / 100, Genie.Maximum, Genie.Recovery);
    }

    /// <summary>For who comes back to the world, before anything else.</summary>
    /// <param name="health">With the effects, which may allow more than without them. Null when complete.</param>
    public void Resume(IEnumerable<Buff> buffs, int? health, int? mana)
    {
        _buffs.AddRange(buffs);
        if (_buffs.Count == 0)
            return;
        Stats = ApplyBuffs(BaseStats);
        Health = Math.Clamp(health ?? Stats.Health, Math.Min(Health, Stats.Health), Stats.Health);
        Mana = Math.Clamp(mana ?? Stats.Mana, 0, Stats.Mana);
    }

    public void Add(Buff buff)
    {
        _buffs.RemoveAll(buff.Replaces);
        _buffs.Add(buff);
        UpdateBuffs();
    }

    /// <returns>True when there was any.</returns>
    public bool RemoveBuffs(Predicate<Buff> match)
    {
        if (_buffs.RemoveAll(match) == 0)
            return false;
        UpdateBuffs();
        return true;
    }

    private void UpdateBuffs()
    {
        Stats = ApplyBuffs(BaseStats);
        Health = Math.Min(Health, Stats.Health);
        Mana = Math.Min(Mana, Stats.Mana);
    }

    // The official server only counts the equipment for some of them, but the character has little without it.
    private CharacterStats ApplyBuffs(CharacterStats stats)
    {
        if (_buffs.Count > 0)
            stats = ApplyChanges(stats);
        // The effects don't make a mount faster. Walking is a quarter of its speed, as recorded.
        return Mount == null ? stats : stats with { WalkSpeed = Mount.Speed / 4, RunSpeed = Mount.Speed };
    }

    private CharacterStats ApplyChanges(CharacterStats stats)
    {
        float speed = Factor(BuffStat.Speed);
        return stats with
        {
            Health = Math.Max(1, Change(stats.Health, BuffStat.Health)),
            Mana = Change(stats.Mana, BuffStat.Mana),
            Damage = Change(stats.Damage, BuffStat.Damage),
            MaxDamage = Change(stats.MaxDamage, BuffStat.Damage),
            MagicDamage = Change(stats.MagicDamage, BuffStat.MagicDamage),
            MaxMagicDamage = Change(stats.MaxMagicDamage, BuffStat.MagicDamage),
            Defense = Change(stats.Defense, BuffStat.Defense),
            MagicDefense = Change(stats.MagicDefense, BuffStat.MagicDefense),
            Accuracy = Change(stats.Accuracy, BuffStat.Accuracy),
            Evasion = Change(stats.Evasion, BuffStat.Evasion),
            WalkSpeed = stats.WalkSpeed * speed,
            RunSpeed = stats.RunSpeed * speed,
            FlySpeed = stats.FlySpeed * speed
        };

        int Change(int value, BuffStat stat) => (int)Math.Min(int.MaxValue, value * (double)Factor(stat));

        float Factor(BuffStat stat)
        {
            IEnumerable<int> changes = _buffs.Select(b => b.Info.Changes.GetValueOrDefault(stat));
            // Of the speed, only the best one counts.
            return Math.Max(0, 1 + (stat == BuffStat.Speed ? changes.Max() : changes.Sum()) / 100f);
        }
    }
}
