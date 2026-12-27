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

namespace AngelEmu.Network;

/// <summary>The state of a character in the world. The world changes it, under its lock.</summary>
internal sealed class Fighter(CharacterStats stats, int level, int? health, int? mana)
{
    // Nobody recovers while fighting.
    private const long RecoveryDelay = 5000;

    // Not from the official server, where it is not known.
    private const long ProtectionTime = 30_000;

    private long _protectedUntil = long.MinValue;

    public CharacterStats Stats { get; private set; } = stats;
    public int Level { get; private set; } = level;

    // Someone who left while dead comes back with a little health.
    public int Health { get; set; } = health is int h ? Math.Clamp(h, Math.Min(stats.Health, Math.Max(1, stats.Health / 10)), stats.Health) : stats.Health;
    public int Mana { get; set; } = mana is int m ? Math.Clamp(m, 0, stats.Mana) : stats.Mana;
    public bool IsDead => Health <= 0;
    public ushort EquipmentChecksum { get; set; }

    /// <summary>When it last hit or was hit, as in <see cref="Environment.TickCount64"/>.</summary>
    public long LastFight { get; set; } = long.MinValue / 2;

    /// <summary>Monsters ignore who has just revived, until it attacks.</summary>
    public bool IsProtected => Environment.TickCount64 < _protectedUntil;

    public void Protect() => _protectedUntil = Environment.TickCount64 + ProtectionTime;

    public void StartFight()
    {
        LastFight = Environment.TickCount64;
        _protectedUntil = long.MinValue;
    }

    public bool IsFighting => Environment.TickCount64 - LastFight < RecoveryDelay;

    /// <summary>After changing the level, the attributes or the equipment. Who was complete remains so.</summary>
    public void Update(CharacterStats stats, int level)
    {
        if (!IsDead)
        {
            Health = Health >= Stats.Health || level > Level ? stats.Health : Math.Min(Health, stats.Health);
            Mana = Mana >= Stats.Mana || level > Level ? stats.Mana : Math.Min(Mana, stats.Mana);
        }
        Stats = stats;
        Level = level;
    }
}
