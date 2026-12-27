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
using System.Text.Json;

namespace AngelEmu.Network;

/// <summary>A temporary effect that a character has.</summary>
/// <param name="start">As in <see cref="Environment.TickCount64"/>.</param>
/// <param name="health">Everything that it restores until the end.</param>
/// <param name="extraDamage">Of the normal attacks.</param>
internal sealed class Buff(BuffInfo info, long start, int health, int extraDamage)
{
    private readonly long _duration = Math.Max(1, (long)info.Duration.TotalMilliseconds);
    private long _restoredHealth, _restoredMana;

    public BuffInfo Info => info;
    public int ExtraDamage => extraDamage;

    /// <summary>For the client, which counts the time by itself.</summary>
    public DateTimeOffset End { get; } = DateTimeOffset.UtcNow + info.Duration - TimeSpan.FromMilliseconds(Environment.TickCount64 - start);

    public bool HasEnded(long now) => now - start >= _duration;

    /// <returns>What it restores since the last time.</returns>
    public (int Health, int Mana) Advance(long now)
    {
        long elapsed = Math.Clamp(now - start, 0, _duration);
        long totalHealth = health * elapsed / _duration + info.HealthPerSecond * elapsed / 1000;
        long totalMana = info.ManaPerSecond * elapsed / 1000;
        (int, int) restored = ((int)(totalHealth - _restoredHealth), (int)(totalMana - _restoredMana));
        (_restoredHealth, _restoredMana) = (totalHealth, totalMana);
        return restored;
    }

    /// <summary>For when the character leaves the world. The time stops until it comes back.</summary>
    public static string Store(IEnumerable<Buff> buffs, long now) => JsonSerializer.Serialize(buffs.Select(b => b.Describe(now)));

    public static List<Buff> Read(string? stored, long now)
    {
        List<Buff> buffs = [];
        foreach (StoredBuff item in JsonSerializer.Deserialize<StoredBuff[]>(stored ?? "[]") ?? [])
        {
            Buff buff = new(item.Info, now - item.Elapsed, item.Health, item.ExtraDamage);
            buff.Advance(now);      // It already restored this part
            buffs.Add(buff);
        }
        return buffs;
    }

    private StoredBuff Describe(long now) => new(info, Math.Clamp(now - start, 0, _duration), health, extraDamage);

    private sealed record StoredBuff(BuffInfo Info, long Elapsed, int Health, int ExtraDamage);

    /// <summary>True when a character can't have both.</summary>
    public bool Replaces(Buff other)
    {
        return Info.Icon == other.Info.Icon || Info.Exclusive != null && Info.Exclusive == other.Info.Exclusive;
    }
}
