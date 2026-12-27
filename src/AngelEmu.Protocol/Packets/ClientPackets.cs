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

/// <param name="PasswordHash">SHA-256 of the password.</param>
public sealed record LoginRequest(string UserName, byte[] PasswordHash)
{
    public static LoginRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        string userName = Encoding.ASCII.GetString(reader.ReadOctets());
        return new LoginRequest(userName, reader.ReadOctets().ToArray());
    }
}

/// <param name="Key">Key for the server to client direction.</param>
public sealed record ClientKeyExchange(byte[] Key)
{
    public static ClientKeyExchange Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        byte[] key = reader.ReadOctets().ToArray();
        reader.ReadByte(); // Unknown
        return new ClientKeyExchange(key);
    }
}

/// <summary>Asks for the next character. The client repeats it until the list ends.</summary>
/// <param name="Slot">The last character received, or -1 at the start.</param>
public sealed record RoleListRequest(uint UserId, int Slot)
{
    public static RoleListRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        uint userId = reader.ReadUInt32();
        reader.ReadInt32(); // Session id?
        return new RoleListRequest(userId, reader.ReadInt32());
    }
}

/// <summary>The player chose a character to enter the world with.</summary>
public sealed record SelectRoleRequest(int CharacterId)
{
    public static SelectRoleRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadByte(); // Unknown
        return new SelectRoleRequest(characterId);
    }
}

/// <summary>The client is ready to enter the world with the character it selected.</summary>
public sealed record EnterWorldRequest(int CharacterId)
{
    public static EnterWorldRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        int characterId = reader.ReadInt32();
        reader.ReadBytes(20); // Unknown, always 0
        return new EnterWorldRequest(characterId);
    }
}

public sealed record CreateRoleRequest(uint UserId, CharacterInfo Character)
{
    public static CreateRoleRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        uint userId = reader.ReadUInt32();
        reader.ReadInt32(); // Session id?
        return new CreateRoleRequest(userId, new CharacterInfo(reader.ReadBytes((uint)reader.Remaining)));
    }
}

/// <summary>What the player does in the world. The counterpart of <see cref="GameData"/>.</summary>
/// <param name="Data">Its numbers are little endian.</param>
public sealed record GameDataRequest(ushort Id, byte[] Data)
{
    /// <summary>Asks for everything about the player's own character.</summary>
    public const ushort AllData = 0x27C;

    /// <summary>The client handled everything up to <see cref="AllDataSent"/>.</summary>
    public const ushort AllDataReceived = 0x319;

    public const ushort Logout = 0x25A;
    public const ushort Move = 0x25B;
    public const ushort StopMoving = 0x25C;
    public const ushort SitDown = 0x275;
    public const ushort StandUp = 0x274;
    public const ushort Emote = 0x26B;

    /// <summary>What the characters nearby wear.</summary>
    public const ushort Equipment = 0x27A;
    public const ushort ServerTime = 0x2D1;

    /// <summary>Asks for <see cref="InspectedCharacterData"/>.</summary>
    public const ushort Inspect = 0x238;

    /// <summary>See <see cref="QuestRequest"/>.</summary>
    public const ushort Quest = 0x26A;

    /// <summary>The player chose a character or an NPC. <see cref="ClearTarget"/> undoes it.</summary>
    public const ushort SelectTarget = 0x259;
    public const ushort ClearTarget = 0x253;

    /// <summary>Attacks the target until it dies or the player does something else.</summary>
    public const ushort Attack = 0x258;
    public const ushort CancelAction = 0x271;

    /// <summary>Starts to talk with an NPC.</summary>
    public const ushort Greet = 0x278;

    /// <summary>Asks for <see cref="OwnPropertiesData"/> again. The client does it after an attack starts.</summary>
    public const ushort OwnProperties = 0x24E;

    /// <summary>Spends the points that come with the levels.</summary>
    public const ushort AddAttributes = 0x24D;

    // The numbers are the ones of older versions, hidden with 0x25B.

    /// <summary>After dying.</summary>
    public const ushort ReviveInTown = 0x25F;
    public const ushort PickUp = 0x25D;

    /// <summary>Of one slot, after receiving an equipment.</summary>
    public const ushort ItemDetails = 0x252;

    /// <summary>Of several slots, after a purchase.</summary>
    public const ushort ItemsDetails = 0x26E;

    /// <summary>Asks for <see cref="BagData"/> again.</summary>
    public const ushort BagDetails = 0x250;

    /// <summary>Of the inventory. The slots change places.</summary>
    public const ushort ExchangeItems = 0x257;

    /// <summary>Moves part of the items to another slot.</summary>
    public const ushort MoveItem = 0x256;
    public const ushort DropItem = 0x255;
    public const ushort DropEquipment = 0x254;

    /// <summary>Two rings, for example.</summary>
    public const ushort ExchangeEquipment = 0x24B;

    /// <summary>Exchanges a slot of the inventory with one of the equipment.</summary>
    public const ushort Equip = 0x24A;

    /// <summary>See <see cref="NpcServiceRequest"/>.</summary>
    public const ushort NpcService = 0x27E;
    public const ushort UseItem = 0x273;

    /// <summary>With the place of the pet. Only this one was recorded, and the next two come from the older versions.</summary>
    public const ushort SummonPet = 0x23F;
    public const ushort RecallPet = 0x23E;
    public const ushort BanishPet = 0x23D;

    /// <summary>From the skills window, without an NPC.</summary>
    public const ushort LearnSkill = 0x31A;

    /// <summary>See <see cref="CastSkillRequest"/>.</summary>
    public const ushort CastSkill = 0x272;

    /// <summary>The same as <see cref="CastSkill"/>, for the skills without cast time.</summary>
    public const ushort CastInstantSkill = 0x20B;

    /// <summary>The client measures the time until the same number comes back.</summary>
    public const ushort Ping = 0x2DB;

    public static GameDataRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader content = new(new PacketReader(body).ReadOctets());
        ushort id = content.ReadUInt16LittleEndian();
        return new GameDataRequest(id, content.ReadBytes((uint)content.Remaining).ToArray());
    }
}

/// <summary>How many points to add to each attribute.</summary>
public sealed record AddAttributesRequest(int Vitality, int Magic, int Strength, int Dexterity)
{
    public static AddAttributesRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        return new AddAttributesRequest(
            reader.ReadInt32LittleEndian(),
            reader.ReadInt32LittleEndian(),
            reader.ReadInt32LittleEndian(),
            reader.ReadInt32LittleEndian());
    }
}

/// <summary>One step of the character. The client decides where it goes.</summary>
/// <param name="Time">Duration in milliseconds.</param>
/// <param name="RawSpeed">In 1/256 of a meter per second.</param>
/// <param name="Mode">Walking, running, jumping and so on.</param>
/// <param name="Stamp">Number of the step.</param>
public sealed record MoveRequest(Position Position, Position Next, ushort Time, ushort RawSpeed, byte Mode, ushort Stamp)
{
    public static MoveRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        return new MoveRequest(
            reader.ReadPosition(),
            reader.ReadPosition(),
            reader.ReadUInt16LittleEndian(),
            reader.ReadUInt16LittleEndian(),
            reader.ReadByte(),
            reader.ReadUInt16LittleEndian());
    }
}

/// <param name="Direction">Where it looks at. 256 is a full turn.</param>
public sealed record StopMovingRequest(Position Position, ushort RawSpeed, byte Direction, byte Mode, ushort Stamp, ushort Time)
{
    public static StopMovingRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        return new StopMovingRequest(
            reader.ReadPosition(),
            reader.ReadUInt16LittleEndian(),
            reader.ReadByte(),
            reader.ReadByte(),
            reader.ReadUInt16LittleEndian(),
            reader.ReadUInt16LittleEndian());
    }
}
