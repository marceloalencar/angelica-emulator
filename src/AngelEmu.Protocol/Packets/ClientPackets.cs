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
    private const ushort HidingKey = 0x25A;

    /// <summary>Asks for everything about the player's own character.</summary>
    public const ushort AllData = 0x27;

    /// <summary>The client handled everything up to <see cref="AllDataSent"/>.</summary>
    public const ushort AllDataReceived = 0x142;

    public const ushort Logout = 0x01;
    public const ushort Move = 0x00;
    public const ushort StopMoving = 0x07;
    public const ushort SitDown = 0x2E;
    public const ushort StandUp = 0x2F;
    public const ushort Emote = 0x30;

    /// <summary>What the characters nearby wear.</summary>
    public const ushort Equipment = 0x21;
    public const ushort ServerTime = 0x8A;

    /// <summary>Asks for <see cref="InspectedCharacterData"/>.</summary>
    public const ushort Inspect = 0x63;

    /// <summary>See <see cref="QuestRequest"/>.</summary>
    public const ushort Quest = 0x31;

    /// <summary>The player chose a character or an NPC. <see cref="ClearTarget"/> undoes it.</summary>
    public const ushort SelectTarget = 0x02;
    public const ushort ClearTarget = 0x08;

    /// <summary>Attacks the target until it dies or the player does something else.</summary>
    public const ushort Attack = 0x03;
    public const ushort CancelAction = 0x2A;

    /// <summary>Starts to talk with an NPC.</summary>
    public const ushort Greet = 0x23;

    /// <summary>Asks for <see cref="OwnPropertiesData"/> again. The client does it after an attack starts.</summary>
    public const ushort OwnProperties = 0x15;

    /// <summary>Spends the points that come with the levels.</summary>
    public const ushort AddAttributes = 0x16;

    /// <summary>After dying.</summary>
    public const ushort ReviveInTown = 0x04;

    /// <summary>A <see cref="GatherRequest"/>.</summary>
    public const ushort Gather = 0x36;

    /// <summary>Accepts a <see cref="RevivalOfferData"/>.</summary>
    public const ushort AcceptRevival = 0x57;
    public const ushort PickUp = 0x06;

    /// <summary>Of one slot, after receiving an equipment.</summary>
    public const ushort ItemDetails = 0x09;

    /// <summary>Of several slots, after a purchase.</summary>
    public const ushort ItemsDetails = 0x35;

    /// <summary>Asks for <see cref="BagData"/> again.</summary>
    public const ushort BagDetails = 0x0B;

    /// <summary>Of the inventory. The slots change places.</summary>
    public const ushort ExchangeItems = 0x0C;

    /// <summary>Several exchanges, one after the other: the client sorts a bag. It is an <see cref="ExchangeItemsRequest"/>.</summary>
    public const ushort SortItems = 0x7E;

    /// <summary>Moves part of the items to another slot.</summary>
    public const ushort MoveItem = 0x0D;
    public const ushort DropItem = 0x0E;
    public const ushort DropEquipment = 0x0F;

    /// <summary>Two rings, for example.</summary>
    public const ushort ExchangeEquipment = 0x10;

    /// <summary>Exchanges a slot of the inventory with one of the equipment.</summary>
    public const ushort Equip = 0x11;

    /// <summary>See <see cref="NpcServiceRequest"/>.</summary>
    public const ushort NpcService = 0x25;
    public const ushort UseItem = 0x28;

    /// <summary>With the place of the pet. Only this one was recorded, and the next two come from the older versions.</summary>
    public const ushort SummonPet = 0x64;
    public const ushort RecallPet = 0x65;
    public const ushort BanishPet = 0x66;

    /// <summary>From the skills window, without an NPC.</summary>
    public const ushort LearnSkill = 0x141;

    /// <summary>See <see cref="CastSkillRequest"/>.</summary>
    public const ushort CastSkill = 0x29;

    /// <summary>The same as <see cref="CastSkill"/>, for the skills without cast time.</summary>
    public const ushort CastInstantSkill = 0x50;

    /// <summary>The client measures the time until the same number comes back.</summary>
    public const ushort Ping = 0x80;

    /// <summary>With the character. Everything about teams comes from the client's code, since it was not recorded.</summary>
    public const ushort InviteToTeam = 0x1B;

    /// <summary>With the leader and the number of <see cref="TeamInvitationData"/>.</summary>
    public const ushort AcceptTeamInvitation = 0x1C;
    public const ushort RefuseTeamInvitation = 0x1D;
    public const ushort LeaveTeam = 0x1E;
    public const ushort KickFromTeam = 0x1F;

    /// <summary>Asks for <see cref="TeamMemberPositionData"/> of some members, after their count.</summary>
    public const ushort TeamPositions = 0x20;

    /// <summary>The player teleported, and wants the others to know where it is.</summary>
    public const ushort ShowPositionToTeam = 0x58;
    public const ushort AskToJoinTeam = 0x41;

    /// <summary>With who asked, and if the leader accepts it.</summary>
    public const ushort AnswerTeamJoinRequest = 0x42;
    public const ushort ChangeTeamLeader = 0x48;

    /// <summary>With two places of the team's window.</summary>
    public const ushort MoveInTeam = 0x13D;

    /// <summary>See <see cref="PickUpMode"/>. The first one is for before there is a team.</summary>
    public const ushort SetPickUpMode = 0x22;
    public const ushort ChangePickUpMode = 0x13E;

    /// <summary>Answers <see cref="PickUpModeVoteData"/>.</summary>
    public const ushort VoteOnPickUpMode = 0x13F;

    /// <summary>Selects what someone of the team has selected.</summary>
    public const ushort SelectTargetOf = 0x32;

    // The next ones were not recorded either.
    public const ushort AskToDuel = 0x5C;

    /// <summary>With who asked, and 0 to accept or 2 to refuse.</summary>
    public const ushort AnswerDuel = 0x5D;

    /// <summary>With a <see cref="CarryKind"/> and the other character.</summary>
    public const ushort AskToBeCarried = 0x5E;
    public const ushort OfferToCarry = 0x5F;

    /// <summary>With the same as the question, and 0 to accept it.</summary>
    public const ushort AnswerCarryRequest = 0x60;
    public const ushort AnswerCarryInvitation = 0x61;
    public const ushort StopCarrying = 0x62;

    /// <summary>An emote that lasts until the character does something else.</summary>
    public const ushort Pose = 0x45;

    /// <summary>With the emote and the other character.</summary>
    public const ushort ShareEmote = 0x46;

    /// <summary>To attack other players and be attacked by them.</summary>
    public const ushort EnablePvp = 0x52;
    public const ushort DisablePvp = 0x53;

    // Most of the next ones belong to features that don't exist yet. The answers are the ones for a new character.

    /// <summary>See <see cref="CastGenieSkillRequest"/>.</summary>
    public const ushort CastGenieSkill = 0x74;

    /// <summary>With the character. The client thinks that it is in a safe zone, such as a city.</summary>
    public const ushort EnterSafeZone = 0x4B;

    /// <summary>Asks for <see cref="StallNameData"/>, after seeing characters that sell.</summary>
    // Of the storage. The slots come after the bag, which is always the storage.
    public const ushort StorageContent = 0x37;
    public const ushort ExchangeStorageItems = 0x38;
    public const ushort MoveStorageItem = 0x39;
    public const ushort ExchangeStorageAndInventory = 0x3A;
    public const ushort TakeFromStorage = 0x3B;
    public const ushort PutInStorage = 0x3C;
    public const ushort MoveStorageMoney = 0x3D;

    // Of the stalls of the players.
    public const ushort OpenStall = 0x4C;
    public const ushort CloseStall = 0x4D;
    public const ushort StallNames = 0x4E;
    public const ushort PrepareStall = 0x54;

    /// <summary>What is in the list of a service. The players' stalls also use it.</summary>
    public const ushort NpcServiceContent = 0x24;

    public const ushort SwitchFashionMode = 0x55;

    /// <summary>Asks for <see cref="StoragePasswordAcceptedData"/>. The client tries an empty one by itself.</summary>
    public const ushort CheckStoragePassword = 0x78;

    /// <summary>With the packet that would ask for the same, 0x10FF for the items or 0x1103 for the account.</summary>
    public const ushort SystemAuction = 0x7F;
    public const int SystemAuctionItems = 0x10FF;
    public const int SystemAuctionAccount = 0x1103;

    /// <summary>Asks for <see cref="CashData"/>.</summary>
    public const ushort Cash = 0x6E;

    /// <summary>With an item, where the character died.</summary>
    public const ushort ReviveWithItem = 0x05;

    /// <summary>Puts more of the same item with the equipment, as the arrows.</summary>
    public const ushort AddToEquipment = 0x12;
    public const ushort ThrowMoney = 0x14;

    /// <summary>The wings that the character uses.</summary>
    public const ushort ChargeOwnWings = 0x2B;

    /// <summary>The ones in the bag.</summary>
    public const ushort ChargeWings = 0x2C;

    /// <summary>Asks again for characters that it should know.</summary>
    public const ushort Characters = 0x43;

    /// <summary>The same for NPCs and monsters.</summary>
    public const ushort Npcs = 0x44;

    public const ushort FlyFaster = 0x5A;
    public const ushort DoubleExperience = 0x5B;
    public const ushort AddGenieAttributes = 0x6F;
    public const ushort AddGenieAffinities = 0x70;
    public const ushort TeachGenie = 0x71;
    public const ushort ProfitTime = 0x87;
    public const ushort DailyGift = 0x9F;
    public const ushort PickUpAll = 0xB8;

    public const ushort BuyWithCash = 0x6A;

    /// <summary>In the page of the events of the cash shop. It is a <see cref="BuyWithDividendRequest"/>.</summary>
    public const ushort BuyWithDividend = 0x7A;

    /// <summary>Asks for <see cref="CashShopPricesData"/>.</summary>
    public const ushort CashShopPrices = 0x76;

    /// <summary>Asks for <see cref="DividendShopPricesData"/>.</summary>
    public const ushort DividendShopPrices = 0x7B;

    /// <summary>Asks for <see cref="VipShopPricesData"/>.</summary>
    public const ushort VipShopPrices = 0xBB;

    // The next ones are only for game masters.

    /// <summary>With the position, but without its height.</summary>
    public const ushort GoToPlace = 0x13;

    /// <summary>With the character, as the next one.</summary>
    public const ushort GoToPlayer = 0x2711;
    public const ushort CallPlayer = 0x2712;
    public const ushort ToggleInvisibility = 0x2714;
    public const ushort ToggleInvincibility = 0x2715;

    /// <summary>With the template of the item.</summary>
    public const ushort CreateItem = 0x2716;

    /// <summary>A <see cref="CreateMonstersRequest"/>.</summary>
    public const ushort CreateMonsters = 0x2718;

    /// <summary>A <see cref="PortalRequest"/>.</summary>
    public const ushort Portal = 0xB9;

    // The client only sends these when the VIP level is enough.
    public const ushort RepairFromAnywhere = 0xBA;

    /// <summary>With an <see cref="EnemyOperation"/> and the character.</summary>
    public const ushort ChangeEnemy = 0xBD;

    /// <summary>Asks for <see cref="EnemyPlaceData"/>. It spends an item.</summary>
    public const ushort FindEnemy = 0xBE;
    public const ushort ReviveWithCash = 0xBF;

    /// <summary>Asks for <see cref="CashExchangeRateData"/>.</summary>
    public const ushort CashExchangeRate = 0x8C;

    /// <summary>Opening the cash shop also sends it, with a number and zeros.</summary>
    public const ushort RandomShop = 0xAF;

    /// <summary>Asks for <see cref="TitlesData"/> of a character.</summary>
    public const ushort Titles = 0x9A;

    /// <summary>Asks for <see cref="ParallelWorldsData"/>.</summary>
    public const ushort ParallelWorlds = 0xA1;

    /// <summary>Asks for <see cref="ReincarnationBookData"/>.</summary>
    public const ushort ReincarnationBook = 0xA2;

    /// <summary>Asks for <see cref="ClassChangesData"/>.</summary>
    public const ushort ClassChanges = 0x128;

    /// <summary>Asks for <see cref="WorldValuesData"/>, with the ids after their count.</summary>
    public const ushort WorldValues = 0xA5;

    /// <summary>Asks for <see cref="RunesStateData"/> and <see cref="OwnRunesData"/> when the first number is 3.</summary>
    public const ushort Runes = 0xCA;

    /// <summary>Asks for <see cref="CampData"/> when the first number is 3.</summary>
    public const ushort Camp = 0xF0;

    /// <summary>See <see cref="QuestRankingsData.ParseRequest"/>.</summary>
    public const ushort QuestRankings = 0xF2;

    /// <summary>See <see cref="AutoTeamGoalRequest"/>.</summary>
    public const ushort AutoTeamGoal = 0xA6;

    // The official server did not answer these in the recorded sessions.

    /// <summary>If the player wants to attack characters that are not enemies.</summary>
    public const ushort ForceAttack = 0x79;
    public const ushort EnterPvpProtection = 0x88;

    /// <summary>The places of the region where the character is, after their count in one byte.</summary>
    public const ushort RegionPlaces = 0xB2;
    public const ushort Quiz = 0xE6;
    public const ushort Wardrobe = 0xFA;

    /// <param name="accountId">The client hides the number of each message with it.</param>
    public static GameDataRequest Parse(ReadOnlySpan<byte> body, uint accountId)
    {
        PacketReader content = new(new PacketReader(body).ReadOctets());
        ushort id = (ushort)(content.ReadUInt16LittleEndian() ^ HidingKey ^ accountId);
        return new GameDataRequest(id, content.ReadBytes((uint)content.Remaining).ToArray());
    }

    /// <summary>Numbers after their count.</summary>
    /// <summary>For the ones that have the number of items in two bytes.</summary>
    public static int[] ParseShortList(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int[] list = new int[Math.Min(reader.ReadUInt16LittleEndian(), reader.Remaining / 4)];
        for (int i = 0; i < list.Length; i++)
            list[i] = reader.ReadInt32LittleEndian();
        return list;
    }

    public static int[] ParseList(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int count = reader.ReadInt32LittleEndian();
        // Checked before allocating, since the count comes from the client.
        if (count < 0 || count > reader.Remaining / 4)
            throw new InvalidDataException($"List of {count} numbers in {reader.Remaining} bytes");
        int[] list = new int[count];
        for (int i = 0; i < list.Length; i++)
            list[i] = reader.ReadInt32LittleEndian();
        return list;
    }
}

/// <summary>The player wants a team for something, or gave up.</summary>
public sealed record AutoTeamGoalRequest(byte Kind, bool IsActive, int Goal)
{
    public static AutoTeamGoalRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        return new AutoTeamGoalRequest(reader.ReadByte(), reader.ReadByte() != 0, reader.ReadInt32LittleEndian());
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
