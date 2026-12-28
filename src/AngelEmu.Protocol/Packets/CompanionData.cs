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

// Flying, mounts and genies. The layouts come from a recorded session and the client's code.

/// <summary>A character opened its wings. Those who see it also receive it.</summary>
public sealed record FlightStartedData(int CharacterId) : GameData(0x60)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

public sealed record FlightEndedData(int CharacterId) : GameData(0x61)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>A pet that belongs to the character. Only the mounts are supported.</summary>
/// <param name="Index">The place where it is kept.</param>
/// <param name="Egg">The item that it came from.</param>
public readonly record struct OwnPet(int Index, int Template, int Egg)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Index);
        writer.WriteInt32LittleEndian(0);       // Loyalty
        writer.WriteInt32LittleEndian(1);       // Hunger
        writer.WriteInt32LittleEndian(0);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(0);       // The one to show, when it is another
        writer.WriteInt32LittleEndian(Egg);
        writer.WriteInt32LittleEndian(0);       // Kind: a mount
        writer.WriteSingleLittleEndian(1);      // Part of the health
        writer.WriteUInt16LittleEndian(1);      // Level
        writer.WriteBytes(new byte[158]);       // Color, name, experience, skills and others
    }
}

/// <summary>All the pets, when entering the world.</summary>
public sealed record PetsData(IReadOnlyCollection<OwnPet> Pets) : GameData(0xEF)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Pets.Count);
        foreach (OwnPet pet in Pets)
            pet.WriteTo(writer);
    }
}

/// <summary>How many pets the character can have.</summary>
public sealed record PetCapacityData(int Capacity) : GameData(0xF0)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Capacity);
}

public sealed record PetAddedData(OwnPet Pet) : GameData(0xE7)
{
    protected override void WriteBody(PacketWriter writer) => Pet.WriteTo(writer);
}

public sealed record PetRemovedData(int Index, int Template) : GameData(0xE8)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Index);
        writer.WriteInt32LittleEndian(Template);
    }
}

/// <summary>The player calls a pet, which takes some time.</summary>
public sealed record PetSummoningData(int Index, int Template, TimeSpan Delay) : GameData(0xEB)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Index);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian((int)(Delay.TotalMilliseconds / 50));
        writer.WriteInt32LittleEndian(0);       // What it does. The others are not known
    }
}

/// <summary>The action of <see cref="PetSummoningData"/> ended.</summary>
public sealed record PetActionEndedData() : GameData(0xEC)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

public sealed record PetSummonedData(int Index, int Template) : GameData(0xE9)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Index);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt64LittleEndian(0);       // Its number in the world, which a mount does not have
    }
}

public sealed record PetRecalledData(int Index, int Template) : GameData(0xEA)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Index);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteByte(0);                    // Reason
    }
}

/// <summary>A character is now on a mount, or left it. Those who see it also receive it.</summary>
/// <param name="Template">0 for none.</param>
public sealed record MountedData(int CharacterId, int Template) : GameData(0xE3)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteUInt16LittleEndian(0);      // Color
    }
}

/// <summary>The experience of the genie that the player uses, since its current level.</summary>
public sealed record GenieExperienceData(int Experience) : GameData(0x11B)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Experience);
}

/// <summary>Every second, until it is complete.</summary>
/// <param name="Recovery">Every second, in hundredths.</param>
public sealed record GenieEnergyData(int Energy, int Maximum, int Recovery) : GameData(0x106)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Energy);
        writer.WriteInt32LittleEndian(Maximum);
        writer.WriteInt32LittleEndian(Recovery);
    }
}

/// <param name="Attributes">Points that it gained, for the player to use, like the affinity.</param>
public sealed record GenieLevelUpData(int Template, int Level, ushort Attributes, ushort Affinity) : GameData(0x109)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(0);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Level);
        writer.WriteUInt16LittleEndian(Attributes);
        writer.WriteUInt16LittleEndian(Affinity);
    }
}

/// <summary>What is seen when the genie of a character reaches another level.</summary>
public sealed record GenieLevelUpSeenData(int CharacterId) : GameData(0x110)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>Spent by the skills of the genie, and recovered with items.</summary>
public sealed record GenieStaminaData(int Stamina) : NumbersData(0x108, Stamina);

/// <summary>The player gave points to the attributes of the genie.</summary>
public sealed record GenieAttributesAddedData(int Template, ushort Strength, ushort Dexterity, ushort Vitality, ushort Energy) : GameData(0x109)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(5);           // What happened
        writer.WriteInt32LittleEndian(Template);
        foreach (ushort value in new[] { Strength, Dexterity, Vitality, Energy })
            writer.WriteUInt16LittleEndian(value);
    }
}

/// <summary>The same for the affinities with the elements.</summary>
public sealed record GenieAffinitiesAddedData(int Template) : GameData(0x109)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(6);
        writer.WriteInt32LittleEndian(Template);
        writer.WriteBytes(new byte[8]);
    }
}

/// <summary>Temporary points of the genie, which some items give. It goes after <see cref="GenieEnergyData"/> on entering and equipping.</summary>
public sealed record GenieEnhancementData() : BlankData(0x107, 8);

/// <summary>A genie used a skill. Those who see the character also receive it.</summary>
/// <param name="CharacterId">The one that uses the genie.</param>
public sealed record GenieSkillCastData(int CharacterId, int TargetId, ushort SkillId, byte Level) : GameData(0x10D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(TargetId);
        writer.WriteUInt16LittleEndian(SkillId);
        writer.WriteUInt16LittleEndian(0);      // The rest of the skill, probably
        writer.WriteByte(Level);
    }
}

/// <summary>The skills of the pet that just came, which a mount doesn't have.</summary>
public sealed record PetSkillsData() : BlankData(0x21B, 68);

/// <summary>Other looks for the pets. Only recorded without any.</summary>
public sealed record PetLooksData() : BlankData(0x21E, 4);

/// <summary>What the player asked its genie to do.</summary>
public sealed record CastGenieSkillRequest(ushort SkillId, byte Flags, int[] Targets)
{
    public static CastGenieSkillRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        ushort skillId = reader.ReadUInt16LittleEndian();
        byte flags = reader.ReadByte();         // 0 in the recorded one
        int[] targets = new int[reader.ReadByte()];
        for (int i = 0; i < targets.Length; i++)
            targets[i] = reader.ReadInt32LittleEndian();
        return new CastGenieSkillRequest(skillId, flags, targets);
    }
}
