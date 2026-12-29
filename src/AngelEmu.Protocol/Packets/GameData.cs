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

/// <summary>
/// Something that happened in the world. These have their own ids, and unlike
/// the other packets their numbers are little endian. The client ignores, without
/// disconnecting, the ones whose size is not exactly what it expects.
/// </summary>
public abstract record GameData(ushort Id)
{
    internal void WriteTo(PacketWriter writer)
    {
        PacketWriter data = new();
        data.WriteUInt16LittleEndian(Id);
        WriteBody(data);

        PacketWriter content = new();
        content.WriteOctets(data.Written);
        writer.WriteByte(0x22);
        writer.WriteOctets(content.Written);
    }

    protected abstract void WriteBody(PacketWriter writer);
}

/// <summary>One that only has integers.</summary>
public abstract record NumbersData(ushort Id, params int[] Numbers) : GameData(Id)
{
    protected sealed override void WriteBody(PacketWriter writer)
    {
        foreach (int number in Numbers)
            writer.WriteInt32LittleEndian(number);
    }
}

/// <summary>One without content, or whose content was only recorded with zeros and is still unknown.</summary>
public abstract record BlankData(ushort Id, int Size) : GameData(Id)
{
    protected sealed override void WriteBody(PacketWriter writer) => writer.WriteBytes(new byte[Size]);
}

/// <summary>Carries one or more <see cref="GameData"/>.</summary>
public sealed record GameDataPacket(params GameData[] Items) : ServerPacket(PacketId.GameData)
{
    protected override void WriteBody(PacketWriter writer)
    {
        foreach (GameData item in Items)
            item.WriteTo(writer);
    }
}

/// <summary>
/// The player's own character and where it is. The client waits for it for 30
/// seconds after asking to enter the world. The state flags announce optional
/// fields at the end, so other values change the size.
/// </summary>
public sealed record OwnCharacterData(int CharacterId, Position Position, byte Direction = 0, int Experience = 0, int Spirit = 0,
    ushort EquipmentChecksum = 0, byte Cultivation = 0, bool IsGameMaster = false) : GameData(0x08)
{
    private const int GameMasterFlag = 0x4000;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Experience);
        writer.WriteInt32LittleEndian(Spirit);
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WritePosition(Position);
        writer.WriteUInt16LittleEndian(EquipmentChecksum);
        writer.WriteUInt16LittleEndian(0);      // Checksum of the appearance
        writer.WriteByte(Direction);
        writer.WriteByte(Cultivation);
        writer.WriteInt32LittleEndian(IsGameMaster ? GameMasterFlag : 0); // State flags
        writer.WriteInt32LittleEndian(0);       // More state flags, not present in older versions
        writer.WriteInt32LittleEndian(0);       // Zero in a recorded packet, meaning unknown
    }
}

/// <summary>
/// Level, health and mana of the player's own character, as recorded from a 1.8.7
/// server. Health has 8 bytes there, instead of the 4 of older versions.
/// </summary>
public sealed record OwnStatusData(
    ushort Level, long Health, long MaxHealth, int Mana, int MaxMana, int Experience, int Spirit, bool InCombat = false,
    byte Cultivation = 0) : GameData(0x26)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian(Level);
        writer.WriteByte(InCombat ? (byte)1 : (byte)0);
        writer.WriteByte(Cultivation);
        writer.WriteInt64LittleEndian(Health);
        writer.WriteInt64LittleEndian(MaxHealth);
        writer.WriteInt32LittleEndian(Mana);
        writer.WriteInt32LittleEndian(MaxMana);
        writer.WriteInt32LittleEndian(Experience);
        writer.WriteInt32LittleEndian(Spirit);
        writer.WriteInt32LittleEndian(0);       // Chi
        writer.WriteInt32LittleEndian(0);       // Maximum chi
    }
}

/// <summary>
/// Attributes, speeds and combat values of the player's own character. The layout
/// comes from recorded packets, where many of the fields are still unknown.
/// </summary>
/// <param name="Health">The current one, or null when complete.</param>
public sealed record OwnPropertiesData(CharacterStats Stats, long? Health = null, CharacterStats? BaseStats = null) : GameData(0x32)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Stats.FreePoints);
        writer.WriteBytes(new byte[44]);        // Criticals and others
        WriteProperties(writer, Stats);         // With equipment and effects
        WriteProperties(writer, BaseStats ?? Stats); // Without the effects
        writer.WriteBytes(new byte[40]);        // Unknown
        writer.WriteInt64LittleEndian(Health ?? Stats.Health); // Current. It replaces the one in OwnStatusData
        writer.WriteInt64LittleEndian(Stats.Health); // Maximum
        writer.WriteInt32LittleEndian(Stats.Mana);   // Maximum
        writer.WriteBytes(new byte[40]);        // Unknown
    }

    private static void WriteProperties(PacketWriter writer, CharacterStats stats)
    {
        writer.WriteInt32LittleEndian(stats.Vitality);
        writer.WriteInt32LittleEndian(stats.Magic);
        writer.WriteInt32LittleEndian(stats.Strength);
        writer.WriteInt32LittleEndian(stats.Dexterity);
        writer.WriteInt64LittleEndian(stats.Health);
        writer.WriteInt32LittleEndian(stats.Mana);
        writer.WriteInt32LittleEndian(stats.HealthRecovery);
        writer.WriteInt32LittleEndian(stats.ManaRecovery);
        writer.WriteSingleLittleEndian(stats.WalkSpeed);
        writer.WriteSingleLittleEndian(stats.RunSpeed);
        writer.WriteSingleLittleEndian(stats.SwimSpeed);
        writer.WriteSingleLittleEndian(stats.FlySpeed);
        writer.WriteInt32LittleEndian(stats.Accuracy);
        writer.WriteInt32LittleEndian(stats.Damage);    // Minimum
        writer.WriteInt32LittleEndian(stats.MaxDamage);
        writer.WriteInt32LittleEndian(stats.AttackInterval);
        writer.WriteSingleLittleEndian(stats.AttackRange);
        writer.WriteBytes(new byte[40]);        // Damage of the elements
        writer.WriteInt32LittleEndian(stats.MagicDamage);
        writer.WriteInt32LittleEndian(stats.MaxMagicDamage);
        for (int i = 0; i < 5; i++)
            writer.WriteInt32LittleEndian(stats.MagicDefense);  // One for each element
        writer.WriteInt32LittleEndian(stats.Defense);
        writer.WriteInt32LittleEndian(stats.Evasion);
        writer.WriteInt64LittleEndian(0);       // Maximum chi and unknown
    }
}

/// <summary>A character reached another level. Those who see it also receive it.</summary>
public sealed record LevelUpData(int CharacterId) : GameData(0x25)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

/// <summary>Answers <see cref="GameDataRequest.AddAttributes"/> with what was added.</summary>
public sealed record AttributesAddedData(AddAttributesRequest Added, int FreePoints) : GameData(0x33)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Added.Vitality);
        writer.WriteInt32LittleEndian(Added.Magic);
        writer.WriteInt32LittleEndian(Added.Strength);
        writer.WriteInt32LittleEndian(Added.Dexterity);
        writer.WriteInt32LittleEndian(FreePoints);
    }
}

public enum Bag : byte
{
    Inventory = 0,
    Equipment = 1,
    Quest = 2,

    // With the NPCs that keep items.
    Storage = 3,
    MaterialStorage = 4,
    FashionStorage = 5
}

public sealed record MoneyData(int Amount) : GameData(0x52)
{
    public const int Limit = 1_000_000_000;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt32LittleEndian(Limit);
        writer.WriteInt64LittleEndian(0);       // Unknown
    }
}

/// <summary>The places that the character can teleport to. The NPCs only show these.</summary>
public sealed record TeleportPointsData(IReadOnlyCollection<int> Places) : GameData(0xB4)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Places.Count);
        foreach (int place in Places)
            writer.WriteUInt16LittleEndian((ushort)place);
    }
}

/// <summary>Numbered values about the whole world. Without the first one, zooming the map crashes the client.</summary>
public sealed record WorldValuesData(params (int Id, int Value)[] Values) : GameData(0x173)
{
    /// <summary>Which version of the world this is, which chooses the pictures of the map.</summary>
    public const int Version = 0;

    /// <summary>The same version as the official server.</summary>
    public const int CurrentVersion = 32;

    /// <returns>0 for the ones that are not known.</returns>
    public static int Find(int id) => id == Version ? CurrentVersion : 0;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Values.Length);
        foreach ((int id, int value) in Values)
        {
            writer.WriteInt32LittleEndian(id);
            writer.WriteInt32LittleEndian(1);   // An integer
            writer.WriteInt32LittleEndian(4);   // Size
            writer.WriteInt32LittleEndian(value);
        }
    }
}

/// <summary>Puts the player's own character somewhere, loading the map if needed.</summary>
public sealed record OwnPlaceData(Position Position) : GameData(0x0E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WritePosition(Position);
        writer.WriteInt32LittleEndian(1);       // Map
        writer.WriteInt32LittleEndian(0);       // Copy of the map
    }
}

public sealed record ServerTimeData(DateTimeOffset Time) : GameData(0x72)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Time.ToUnixTimeSeconds());
        writer.WriteInt32LittleEndian(-(int)Time.Offset.TotalMinutes);
        writer.WriteInt32LittleEndian(0);       // Unknown
    }
}

/// <summary>Answers <see cref="GameDataRequest.Ping"/>.</summary>
public sealed record PingData(byte[] Stamp) : GameData(0x123)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteBytes(Stamp);
}

/// <summary>The character is now in a safe zone, such as a city.</summary>
public sealed record SafeZoneEnteredData(int CharacterId) : NumbersData(0xA4, CharacterId);

/// <summary>Undoes <see cref="SafeZoneEnteredData"/>. The official server also sends it when a character in a safe zone leaves the world.</summary>
public sealed record SafeZoneLeftData(int CharacterId) : NumbersData(0xA5, CharacterId);

/// <summary>Something that the player asked for was refused. The client shows the reason.</summary>
public sealed record RefusedData(RefusalReason Reason) : NumbersData(0x19, (int)Reason);

/// <summary>The numbers of the texts in the client's configs/server_error.txt.</summary>
public enum RefusalReason
{
    WrongTarget = 1,
    TooFar = 2,
    CannotPickUp = 6,
    BagIsFull = 7,
    CannotEquip = 8,
    CannotInvite = 10,
    CannotJoin = 11,
    AlreadyInvited = 12,
    InvitationExpired = 13,
    ServiceNotAvailable = 14,
    NotEnoughMoney = 16,
    ItemNotAvailable = 18,
    QuestNotAvailable = 19,
    SkillNotAvailable = 20,
    CannotLearnSkill = 22,
    TeamRequestRefused = 38,
    CannotLeavePvp = 47,
    DuelAlreadyAsked = 64,
    CannotInteract = 68,
    CannotHatch = 76,
    CannotRestoreEgg = 77,
    CannotDrop = 96
}

/// <summary>Ends the reply to <see cref="GameDataRequest.AllData"/>.</summary>
public sealed record AllDataSent() : BlankData(0x27B, 0);

/// <summary>
/// Answers <see cref="GameDataRequest.AllDataReceived"/>. The client only considers
/// itself in the world, and starts to send its position, after this.
/// </summary>
public sealed record AllDataConfirmed() : GameData(0x282)
{
    protected override void WriteBody(PacketWriter writer)
    {
    }
}

/// <summary>A character of another player, as the client needs it to show it.</summary>
/// <param name="Mount">Template of what it rides, or 0.</param>
public readonly record struct NearbyCharacter(int CharacterId, Position Position, byte Direction, ushort EquipmentChecksum = 0,
    bool IsFlying = false, int Mount = 0, bool WearsFashion = false, byte? StallVersion = null, int FactionId = 0, byte FactionRole = 0,
    bool IsGameMaster = false)
{
    private const int FlyingFlag = 0x10;
    private const int FactionFlag = 0x400;
    private const int StallFlag = 0x1000;
    private const int FashionFlag = 0x2000;
    private const int GameMasterFlag = 0x4000;
    private const int MountedFlag = 0x80000;

    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WritePosition(Position);
        writer.WriteUInt16LittleEndian(EquipmentChecksum);
        writer.WriteUInt16LittleEndian(0);  // Version of the appearance
        writer.WriteByte(Direction);
        writer.WriteByte(0);                // Second level
        // State flags. Many of them add more fields.
        writer.WriteInt32LittleEndian((IsFlying ? FlyingFlag : 0) | (Mount != 0 ? MountedFlag : 0) | (WearsFashion ? FashionFlag : 0)
            | (StallVersion != null ? StallFlag : 0) | (FactionId != 0 ? FactionFlag : 0) | (IsGameMaster ? GameMasterFlag : 0));
        writer.WriteInt32LittleEndian(0);   // More state flags
        writer.WriteInt32LittleEndian(0);   // Unknown
        if (FactionId != 0)
        {
            writer.WriteInt32LittleEndian(FactionId);
            writer.WriteInt32LittleEndian(FactionRole);
        }
        if (StallVersion is byte version)
            writer.WriteByte(version);
        if (Mount != 0)
        {
            writer.WriteUInt16LittleEndian(0);  // Color
            writer.WriteInt32LittleEndian(Mount);
        }
        if (WearsFashion)
            writer.WriteByte(0);                // Not with the weapon, as in FashionModeData. Without it the client ignores the message.
    }
}

/// <summary>The characters that are already near.</summary>
public sealed record CharactersNearbyData(IReadOnlyList<NearbyCharacter> Characters) : GameData(0x04)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt16LittleEndian((ushort)Characters.Count);
        foreach (NearbyCharacter character in Characters)
            character.WriteTo(writer);
    }
}

public sealed record CharacterAppearedData(NearbyCharacter Character) : GameData(0x0C)
{
    protected override void WriteBody(PacketWriter writer) => Character.WriteTo(writer);
}

/// <summary>The same as <see cref="CharacterAppearedData"/>, alone. The client's code reads it the same way. Not confirmed with a recorded session.</summary>
public sealed record CharacterInformationData(NearbyCharacter Character) : GameData(0x00)
{
    protected override void WriteBody(PacketWriter writer) => Character.WriteTo(writer);
}

/// <summary>The same as <see cref="CharacterAppearedData"/>, for one that entered the world instead of coming near.</summary>
public sealed record CharacterEnteredData(NearbyCharacter Character) : GameData(0x11)
{
    protected override void WriteBody(PacketWriter writer) => Character.WriteTo(writer);
}

/// <summary>A character did something that others see, such as a jump. Only the action 0x48 was recorded.</summary>
public sealed record CharacterActionData(int CharacterId, byte Action) : GameData(0x8D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteByte(Action);
    }
}

public sealed record CharacterDisappearedData(int CharacterId) : GameData(0x0D)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

public sealed record CharacterMovedData(int CharacterId, MoveRequest Move) : GameData(0x0F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WritePosition(Move.Next);
        writer.WriteUInt16LittleEndian(Move.Time);
        writer.WriteUInt16LittleEndian(Move.RawSpeed);
        writer.WriteByte(Move.Mode);
    }
}

public sealed record CharacterStoppedData(int CharacterId, StopMovingRequest Stop) : GameData(0x23)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WritePosition(Stop.Position);
        writer.WriteUInt16LittleEndian(Stop.RawSpeed);
        writer.WriteByte(Stop.Direction);
        writer.WriteByte(Stop.Mode);
    }
}

/// <summary>Puts the player's own character back, when it can't be where the client said.</summary>
/// <param name="Stamp">Of the refused step. The client continues to count from it.</param>
public sealed record PositionCorrectedData(Position Position, ushort Stamp) : GameData(0xB1)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WritePosition(Position);
        writer.WriteUInt16LittleEndian(Stamp);
    }
}

public sealed record CharacterSatDownData(int CharacterId) : GameData(0x6F)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

public sealed record CharacterStoodUpData(int CharacterId) : GameData(0x70)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(CharacterId);
}

public sealed record EmoteData(int CharacterId, ushort Emote) : GameData(0x71)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteUInt16LittleEndian(Emote);
    }
}

/// <summary>
/// When the server's files about a map and the cash shop were made. The client
/// compares them with its own, and does not open the shop when they are different.
/// </summary>
public sealed record MapFilesData(int Map, int Regions, int Precincts, int Shop, int Shop2, int Shop3)
    : NumbersData(0xCE, Map, Regions, Precincts, Shop, Shop2, Shop3);

/// <summary>Until when the map exists. The normal ones never end.</summary>
public sealed record MapEndData(int Seconds = -1) : NumbersData(0x120, Seconds, 0);

/// <summary>Numbers of the map that everyone in it sees. Only recorded without any.</summary>
public sealed record MapValuesData() : BlankData(0x10B, 0);

/// <summary>
/// Answers <see cref="GameDataRequest.ParallelWorlds"/>. A crowded map has copies,
/// and the player can choose between them.
/// </summary>
/// <param name="Current">Starts at 1.</param>
/// <param name="Load">Of the current copy, from 0 to 1.</param>
public sealed record ParallelWorldsData(int Map, int Current, int Count, float Load) : GameData(0x16F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Map);
        writer.WriteInt32LittleEndian(Current);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteSingleLittleEndian(Load);
    }
}

/// <summary>
/// The NPCs of the map that can be used from afar. The client does not open the
/// usual window of most of them, so the others can't be here.
/// </summary>
public sealed record ServiceNpcsData(IReadOnlyCollection<(int Template, int Id)> Npcs) : GameData(0x186)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Npcs.Count);
        foreach ((int template, int id) in Npcs)
        {
            writer.WriteInt32LittleEndian(template);
            writer.WriteInt32LittleEndian(id);
        }
    }
}

/// <summary>
/// For some time after entering the world, the player can't sell, trade or drop
/// anything, in case someone stole the account.
/// </summary>
/// <param name="State">2 for a new character and 3 for an old one. Their meaning is unknown.</param>
public sealed record SafeLockData(byte State, DateTimeOffset Now, TimeSpan Duration, bool Unknown = false) : GameData(0x105)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(State);
        writer.WriteInt32LittleEndian((int)Now.ToUnixTimeSeconds());
        writer.WriteInt32LittleEndian((int)Duration.TotalSeconds);
        writer.WriteByte(Unknown ? (byte)1 : (byte)0);
    }
}
