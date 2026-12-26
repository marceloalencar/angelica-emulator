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
namespace AngelEmu.Protocol.Packets;

// The list comes from a recorded session, and the others from older versions,
// checked with the sizes that the client expects.

/// <summary>The skills that the character learned.</summary>
/// <param name="Skills">The level of each one.</param>
public sealed record SkillsData(IReadOnlyDictionary<int, int> Skills) : GameData(0x5A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Skills.Count);
        writer.WriteInt64LittleEndian(0);               // Sizes of two other lists
        foreach ((int id, int level) in Skills.OrderBy(s => s.Key))
        {
            writer.WriteUInt16LittleEndian((ushort)id);
            writer.WriteBytes([(byte)level, 0, 0]);     // Unknown
        }
    }
}

/// <summary>A new skill, or a new level of one. Found in the client's code.</summary>
public sealed record SkillLearnedData(int SkillId, int Level) : GameData(0x5F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(SkillId);
        writer.WriteInt32LittleEndian(Level);
    }
}

/// <summary>A character starts to use a skill. Those who see it also receive it.</summary>
/// <param name="CastTime">In milliseconds.</param>
public sealed record SkillCastData(int CharacterId, int TargetId, int SkillId, ushort CastTime, byte Level) : GameData(0x55)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt32LittleEndian(SkillId);
        writer.WriteUInt16LittleEndian(CastTime);
        writer.WriteByte(Level);
    }
}

/// <summary>For those who see a character that stopped before the end.</summary>
public sealed record SkillInterruptedData(int CharacterId) : GameData(0x56)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

public sealed record OwnSkillInterruptedData() : GameData(0x57)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(0);
}

/// <summary>The player's own skill was cast.</summary>
public sealed record OwnSkillCompletedData() : GameData(0x58)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>For the player who used the skill.</summary>
public sealed record SkillResultData(int TargetId, int SkillId, long Damage, byte Speed) : GameData(0x8E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteInt32LittleEndian(SkillId);
        writer.WriteInt64LittleEndian(Damage);
        writer.WriteInt32LittleEndian(1);               // As in AttackResultData
        writer.WriteByte(Speed);
        writer.WriteByte(0);                            // Part of the skill, for the ones with many hits
    }
}

/// <param name="Targets">The first one is the selected.</param>
public sealed record CastSkillRequest(int SkillId, int[] Targets)
{
    public static CastSkillRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int skill = reader.ReadInt32LittleEndian();
        reader.ReadByte();                              // Attack even other players
        int[] targets = new int[reader.ReadByte()];
        for (int i = 0; i < targets.Length; i++)
            targets[i] = reader.ReadInt32LittleEndian();
        return new CastSkillRequest(skill, targets);
    }
}
