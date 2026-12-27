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
namespace AngelEmu.Protocol;

/// <summary>What a character is capable of, from its class, level and attributes.</summary>
/// <param name="FreePoints">For the player to add to the attributes.</param>
/// <param name="AttackInterval">In 1/20 s.</param>
public sealed record CharacterStats(
    int Vitality, int Magic, int Strength, int Dexterity, int FreePoints,
    int Health, int Mana, int HealthRecovery, int ManaRecovery,
    float WalkSpeed, float RunSpeed, float SwimSpeed, float FlySpeed,
    int Accuracy, int Evasion, int Damage, byte AttackInterval, float AttackRange)
{
    public int MaxDamage { get; init; } = Damage;
    public int MagicDamage { get; init; } = 1;
    public int MaxMagicDamage { get; init; } = 1;
    public int Defense { get; init; } = 1;
    public int MagicDefense { get; init; }

    // The part of the damage that comes from the equipment, which some skills use again.
    public int EquipmentDamage { get; init; }
    public int MaxEquipmentDamage { get; init; }
    public int EquipmentMagicDamage { get; init; }
    public int MaxEquipmentMagicDamage { get; init; }
}
