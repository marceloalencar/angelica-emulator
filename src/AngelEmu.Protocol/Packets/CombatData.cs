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
using System.Text;

namespace AngelEmu.Protocol.Packets;

// NPCs, targets and combat. The layouts come from recorded sessions.

/// <summary>An NPC or monster, as the client needs it to show it.</summary>
/// <param name="Id">The highest bit is set, which tells it from a character.</param>
/// <param name="Template">Number of the NPC in the client's data, with its name and model.</param>
public readonly record struct NearbyNpc(int Id, int Template, Position Position, byte Direction)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Id);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Template);    // The one to show. Always the same when recorded
        writer.WritePosition(Position);
        writer.WriteUInt16LittleEndian(0);
        writer.WriteByte(Direction);
        writer.WriteInt32LittleEndian(0);           // State flags. Some add more fields
        writer.WriteInt32LittleEndian(0);           // More state flags
    }
}

public sealed record NpcsNearbyData(IReadOnlyList<NearbyNpc> Npcs) : GameData(0x09)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Npcs.Count);
        foreach (NearbyNpc npc in Npcs)
            npc.WriteTo(writer);
    }
}

public sealed record NpcAppearedData(NearbyNpc Npc) : GameData(0x0B)
{
    protected override void WriteBody(PacketWriter writer) => Npc.WriteTo(writer);
}

/// <summary>An NPC does something while it waits, until <see cref="AnimationStoppedData"/>.</summary>
/// <param name="Name">Of the animation in the client, in Chinese.</param>
public sealed record AnimationStartedData(int NpcId, string Name, TimeSpan Duration) : GameData(0x12F)
{
    private static readonly Encoding ClientEncoding = CodePagesEncodingProvider.Instance.GetEncoding(936)!;

    protected override void WriteBody(PacketWriter writer)
    {
        byte[] name = ClientEncoding.GetBytes(Name);
        writer.WriteInt32LittleEndian(NpcId);
        writer.WriteInt32LittleEndian(1);               // This and the zeros are always the same in the recorded ones
        writer.WriteInt32LittleEndian((int)Duration.TotalMilliseconds);
        writer.WriteByte(0);
        writer.WriteInt32LittleEndian(0);
        writer.WriteInt32LittleEndian(name.Length);
        writer.WriteBytes(name);
    }
}

public sealed record AnimationStoppedData(int NpcId) : GameData(0x130)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(NpcId);
}

/// <summary>The same as <see cref="CharacterDisappearedData"/>, for many characters or NPCs.</summary>
public sealed record ManyDisappearedData(IReadOnlyList<int> Ids) : GameData(0x22)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Ids.Count);
        foreach (int id in Ids)
            writer.WriteInt32LittleEndian(id);
    }
}

public sealed record TargetSelectedData(int TargetId) : GameData(0x34)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(TargetId);
}

public sealed record TargetClearedData() : GameData(0x27)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>For the player who selected the NPC.</summary>
/// <param name="TargetId">Who it fights with, or -1.</param>
public sealed record NpcStatusData(int NpcId, long Health, long MaxHealth, int TargetId = -1) : GameData(0x21)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(NpcId);
        writer.WriteInt64LittleEndian(Health);
        writer.WriteInt64LittleEndian(MaxHealth);
        writer.WriteInt32LittleEndian(TargetId);
    }
}

/// <summary>For the player who selected the character.</summary>
/// <param name="TargetId">Who the character selected.</param>
public sealed record CharacterStatusData(
    int CharacterId, ushort Level, long Health, long MaxHealth, int Mana, int MaxMana, int TargetId) : GameData(0x20)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteUInt16LittleEndian(Level);
        writer.WriteByte(0);                        // In combat
        writer.WriteByte(0);                        // Second level
        writer.WriteInt64LittleEndian(Health);
        writer.WriteInt64LittleEndian(MaxHealth);
        writer.WriteInt32LittleEndian(Mana);
        writer.WriteInt32LittleEndian(MaxMana);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt32LittleEndian(0);           // Unknown
    }
}

/// <summary>The NPC accepts to talk. The client opens the window by itself.</summary>
public sealed record NpcGreetingData(int NpcId) : GameData(0x46)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(NpcId);
}

/// <param name="Interval">Between attacks, in 1/20 s.</param>
public sealed record AttackStartedData(int TargetId, byte Interval) : GameData(0x54)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteUInt16LittleEndian(0);          // Arrows left?
        writer.WriteByte(Interval);
    }
}

/// <summary>Comes before each <see cref="AttackResultData"/>.</summary>
/// <param name="Ammunition">How many arrows and others it spent.</param>
public sealed record AttackMadeData(byte Ammunition = 0) : GameData(0x53)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(Ammunition);
}

/// <param name="Speed">Of the attack's animation, in 1/20 s.</param>
public sealed record AttackResultData(int TargetId, long Damage, byte Speed) : GameData(0x18)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteInt32LittleEndian(1);           // Always 1 when recorded. Critical and others?
        writer.WriteByte(Speed);
    }
}

/// <summary>For those who see someone else's normal attack.</summary>
public sealed record AttackSeenData(int AttackerId, int TargetId, long Damage, byte Speed) : GameData(0x78)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(AttackerId);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteInt32LittleEndian(1);           // As in AttackResultData
        writer.WriteByte(Speed);
    }
}

public sealed record AttackStoppedData(int Reason) : GameData(0x17)
{
    public const int Cancelled = 0;
    public const int TargetDied = 2;

    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Reason);
}

/// <summary>The client removes the NPC by itself some time later.</summary>
public sealed record NpcDiedData(int NpcId, int KillerId) : GameData(0x14)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(NpcId);
        writer.WriteInt32LittleEndian(KillerId);
    }
}

/// <summary>What the player gained. The totals are in <see cref="OwnStatusData"/>.</summary>
public sealed record ExperienceGainedData(int Experience, int Spirit) : GameData(0x24)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Experience);
        writer.WriteInt32LittleEndian(Spirit);
    }
}

/// <summary>Something hit the player.</summary>
/// <param name="WornSlot">Of the equipment that lost some durability, or null.</param>
public sealed record OwnDamageData(int AttackerId, long Damage, byte Speed, byte? WornSlot = null) : GameData(0x1A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(AttackerId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteByte((byte)(0x80 | (WornSlot ?? 0x7F)));
        writer.WriteInt32LittleEndian(1);           // As in AttackResultData
        writer.WriteByte(Speed);
    }
}

/// <summary>For the player who died.</summary>
public sealed record OwnDeathData(int KillerId, Position Position) : GameData(0x1C)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(KillerId);
        writer.WritePosition(Position);
    }
}

/// <summary>For those who see the character that died.</summary>
public sealed record CharacterDiedData(int KillerId, int CharacterId) : GameData(0x1B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(KillerId);
        writer.WriteInt32LittleEndian(CharacterId);
    }
}

public sealed record CharacterRevivedData(int CharacterId, Position Position) : GameData(0x1D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteUInt16LittleEndian(0);          // How. 0 is in a town
        writer.WritePosition(Position);
    }
}

/// <summary>A skill hit the player.</summary>
/// <param name="WornSlot">As in <see cref="OwnDamageData"/>.</param>
public sealed record OwnSkillDamageData(int AttackerId, int SkillId, long Damage, byte? WornSlot = null) : GameData(0x90)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(AttackerId);
        writer.WriteInt32LittleEndian(SkillId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteByte(WornSlot ?? 0x7F);
        writer.WriteInt32LittleEndian(0);           // Critical and others
        writer.WriteBytes([1, 0]);                  // As recorded
    }
}

/// <summary>For those who see someone else's skill hit. The player who used it receives <see cref="SkillResultData"/>.</summary>
public sealed record SkillHitSeenData(int AttackerId, int TargetId, int SkillId, long Damage) : GameData(0x8F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(AttackerId);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt32LittleEndian(SkillId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteInt32LittleEndian(0);           // Critical and others
        writer.WriteBytes([5, 0]);                  // As recorded
    }
}

/// <summary>What bleeding, poison and others take, a little at a time.</summary>
public sealed record EffectDamageData(int TargetId, long Damage) : GameData(0x7A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt64LittleEndian(Damage);
    }
}

/// <summary>Comes with <see cref="EffectDamageData"/> and says which skill caused it.</summary>
public sealed record EffectSourceData(int CharacterId, int TargetId, long Damage, int SkillId) : GameData(0x25B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteInt32LittleEndian(SkillId);
    }
}

/// <summary>The player took money from a monster. The total is in <see cref="MoneyData"/>.</summary>
public sealed record MoneyPickedUpData(int Amount) : GameData(0x1E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteByte(1);                        // Always 1 when recorded
    }
}

/// <summary>The same as <see cref="NpcAppearedData"/>, for one that came back to life instead of coming near.</summary>
public sealed record NpcRespawnedData(NearbyNpc Npc) : GameData(0x10)
{
    protected override void WriteBody(PacketWriter writer) => Npc.WriteTo(writer);
}

/// <summary>Tells those who see a character when it starts or stops to fight.</summary>
public sealed record CharacterFightingData(int CharacterId, bool IsFighting) : GameData(0x17F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(IsFighting ? (byte)1 : (byte)0);
    }
}
