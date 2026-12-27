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

// The official server tells all of these when a character enters the world, even
// when there is nothing in them. AngelEmu doesn't have most of these features, so
// it sends what a new character receives. The names come from the ones in the
// client. The content of many was only recorded empty, and is still unknown.

/// <summary>Bonus of experience that the player activates, and its time.</summary>
public sealed record DoubleExperienceData() : BlankData(0xD4, 8);

/// <summary>How long the player can still activate <see cref="DoubleExperienceData"/>.</summary>
public sealed record DoubleExperienceLeftData(TimeSpan Time) : NumbersData(0xD5, (int)Time.TotalSeconds);

/// <summary>Bonus of experience from events.</summary>
public sealed record MultipleExperienceData() : BlankData(0x11E, 8);

/// <summary>The state of <see cref="MultipleExperienceData"/>.</summary>
/// <param name="Rate">In tenths.</param>
public sealed record MultipleExperienceStateData(int Rate = 10) : GameData(0x11F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[13]);
        writer.WriteInt32LittleEndian(Rate);
    }
}

/// <summary>A reward for the time in the game.</summary>
/// <param name="Kind">-1 for none.</param>
public readonly record struct OnlineReward(int Kind, int Time, int Unknown);

/// <param name="Limit">The most that counts in a day.</param>
public sealed record OnlineRewardsData(TimeSpan Limit, params OnlineReward[] Rewards) : GameData(0x149)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Limit.TotalSeconds);
        writer.WriteInt32LittleEndian(Rewards.Length);
        foreach (OnlineReward reward in Rewards)
        {
            writer.WriteInt32LittleEndian(reward.Kind);
            writer.WriteInt32LittleEndian(reward.Time);
            writer.WriteInt32LittleEndian(reward.Unknown);
        }
    }
}

/// <summary>For how long the character can still gain more in the special maps.</summary>
public sealed record ProfitTimeData(TimeSpan Left, int Level = 2) : GameData(0x14B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes([1, 0]);  // The same in the recorded ones. Unknown
        writer.WriteInt32LittleEndian((int)Left.TotalSeconds);
        writer.WriteInt32LittleEndian(Level);
    }
}

/// <summary>The meridians, which are improved every day. The first one is the level.</summary>
public sealed record MeridiansData() : NumbersData(0x165, 0, 0, 0, 200, 100, 1, 0, 0, 0);

/// <summary>The days in which the player asked for the daily gift.</summary>
public sealed record DailyGiftData(DateTimeOffset Now) : GameData(0x16E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[9]);
        writer.WriteInt32LittleEndian((int)Now.ToUnixTimeSeconds());
        writer.WriteBytes([0, 0, 0, 1, 0]);     // 01 01 00 01 00 in an old character
    }
}

/// <summary>When a character started again from level 1.</summary>
public readonly record struct Reincarnation(int Level, DateTimeOffset Time, int Experience);

/// <summary>Answers <see cref="GameDataRequest.ReincarnationBook"/>.</summary>
public sealed record ReincarnationBookData(int Experience = 0, bool IsActive = false, params Reincarnation[] Reincarnations) : GameData(0x171)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Experience);
        writer.WriteByte(IsActive ? (byte)1 : (byte)0);
        writer.WriteInt32LittleEndian(Reincarnations.Length);
        foreach (Reincarnation reincarnation in Reincarnations)
        {
            writer.WriteInt32LittleEndian(reincarnation.Level);
            writer.WriteInt32LittleEndian((int)reincarnation.Time.ToUnixTimeSeconds());
            writer.WriteInt32LittleEndian(reincarnation.Experience);
        }
    }
}

/// <summary>The realm of the character, another kind of level.</summary>
public sealed record RealmData(int Experience = 0) : NumbersData(0x175, Experience, 0, 0);

/// <summary>What limits the cards that the character can use.</summary>
public sealed record LeadershipData(int Total = 0, int Free = 0) : NumbersData(0x17A, Total, Free);

/// <summary>The cards that the character already had.</summary>
/// <param name="Collected">One bit for each card.</param>
public sealed record CardCollectionData(params byte[] Collected) : GameData(0x17B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Collected.Length);
        writer.WriteBytes(Collected);
    }
}

/// <summary>The spirits of monsters, which strengthen the equipment. The second number is how many kinds there are.</summary>
public sealed record MonsterSpiritsData() : NumbersData(0x17D, 0, 6, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

public sealed record WorldContributionData() : BlankData(0x184, 10);
public sealed record AstrolabeData() : BlankData(0x18D, 5);

/// <summary>The tower that a character climbs alone.</summary>
public sealed record SoloTowerData() : BlankData(0x18F, 32);

/// <summary>The places that the player saved to teleport to, and the energy that it takes.</summary>
public sealed record SavedPlacesEnergyData() : GameData(0x1A3)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(1);
        writer.WriteInt32LittleEndian(0);
    }
}

public sealed record SavedPlacesData() : BlankData(0x1A4, 4);

/// <summary>When the character can speak to the whole world again.</summary>
/// <param name="Kind">1 and 0x12 were recorded, one after the other.</param>
/// <param name="Value">Seconds to wait, or a time in the past in an old character.</param>
public sealed record WorldSpeechData(byte Kind, int Value = 60) : GameData(0x1B8)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Kind);
        writer.WriteInt32LittleEndian(Value);
        writer.WriteInt32LittleEndian(0);
    }
}

public sealed record CaromData() : BlankData(0x1C7, 1);

/// <summary>What improves the best cards.</summary>
public sealed record BestCardsData() : BlankData(0x1E0, 8);

/// <summary>Rewards of fighting one boss after the other.</summary>
public sealed record BossRushRewardsData() : BlankData(0x1E7, 4);

/// <summary>The stories that the player already saw, one bit for each.</summary>
public sealed record StoriesData() : BlankData(0x1F7, 32);

/// <summary>The red book, a list of tasks with rewards that changes from time to time.</summary>
public sealed record RedBookData() : GameData(0x212)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[21]);
        writer.WriteInt32LittleEndian(500);
        writer.WriteInt64LittleEndian(0);
        writer.WriteInt32LittleEndian(500);
        writer.WriteInt64LittleEndian(0);
    }
}

/// <summary>The three chests of <see cref="RedBookData"/>.</summary>
public sealed record RedBookChestsData() : GameData(0x213)
{
    private const int Chests = 3;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Chests);
        for (int i = 0; i < Chests; i++)
        {
            writer.WriteInt32LittleEndian(i);
            writer.WriteBytes(new byte[44]);
        }
    }
}

/// <summary>Rewards for players who come back after a long time.</summary>
public sealed record ReturnInvitationData() : BlankData(0x215, 28);

/// <summary>Camps. Answers <see cref="GameDataRequest.Camp"/>. The 100 is probably a limit.</summary>
public sealed record CampData() : GameData(0x217)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteBytes(new byte[24]);
        writer.WriteInt32LittleEndian(100);
        writer.WriteBytes(new byte[50]);
    }
}

/// <summary>
/// Children that the character raises. The first numbers are ids that change with
/// the character. They are never 0 in the recorded ones, so this keeps the ones
/// of a new character.
/// </summary>
public sealed record ChildrenData() : GameData(0x240)
{
    protected override void WriteBody(PacketWriter writer)
    {
        foreach (int id in (int[])[66233, 66230, 66233, 66232, 66225])
            writer.WriteInt32LittleEndian(id);
        writer.WriteBytes([1, 1]);
        writer.WriteBytes(new byte[106]);
    }
}

/// <summary>The children that already grew up, and which one is with the character. -1 for none.</summary>
public sealed record GrownChildrenSystemData() : NumbersData(0x243, -1, -1);

public sealed record GrownChildrenData() : BlankData(0x244, 8);
public sealed record ChildrenRewardsData() : BlankData(0x246, 8);

/// <summary>What the player spent after coming back to the game.</summary>
public sealed record ReturnSpendingData() : BlankData(0x256, 12);

/// <summary>How many fights the character can save to watch later.</summary>
public sealed record SavedFightsData(int Slots = 2) : NumbersData(0x257, Slots);

/// <summary>The pictures that the player can use as a portrait, by template. The recorded characters had only this one.</summary>
public sealed record PortraitsData(params int[] Portraits) : GameData(0x25E)
{
    public const int First = 74891;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Portraits.Length);
        foreach (int portrait in Portraits)
            writer.WriteInt32LittleEndian(portrait);
    }
}

/// <summary>The war token, with levels and rewards for a season. The number is probably the one of the season.</summary>
public sealed record WarTokenData(int Season = 18) : GameData(0x263)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(0);
        writer.WriteInt32LittleEndian(Season);
        writer.WriteInt64LittleEndian(0);
    }
}

/// <summary>The times that the character changed its class. Answers <see cref="GameDataRequest.ClassChanges"/>.</summary>
public sealed record ClassChangesData() : BlankData(0x269, 4);

/// <summary>When the items can be traded, in one kind of server.</summary>
public sealed record GreenServerTradeData() : BlankData(0x279, 8);

/// <summary>How much can be spent in the same kind of server. The first one is a time in the past.</summary>
public sealed record GreenServerLimitData() : NumbersData(0x27A, 1211166000, 0);

/// <summary>Points of the fights where the last one standing wins. The meaning of the numbers is unknown.</summary>
public sealed record SurvivalScoreData() : NumbersData(0x280, 7, 0, 99, 0);

/// <summary>
/// More numbers about the character, as <see cref="WorldValuesData"/> has for the
/// world. The names of the ids are not known.
/// </summary>
/// <param name="IsComplete">False when it only has what changed.</param>
public sealed record CharacterValuesData(bool IsComplete, params (int Id, int Value)[] Values) : GameData(0x22E)
{
    /// <summary>What the official server sends for a new character.</summary>
    public static CharacterValuesData ForNewCharacter(DateTimeOffset now) => new(true,
        (23, 0), (266, 0), (267, 0), (311, 0), (317, 0), (318, 0), (319, 0), (320, 0), (321, 0), (341, 0), (342, 1),
        (343, 0), (344, 0), (369, 18), (1414, 0), (1415, 392), (1416, 0), (1417, 0), (1520, 0), (1521, 0), (1522, 0),
        (990002, (int)now.ToUnixTimeSeconds()));

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(IsComplete ? (byte)1 : (byte)0);
        writer.WriteInt32LittleEndian(Values.Length);
        foreach ((int id, int value) in Values)
        {
            writer.WriteInt32LittleEndian(id);
            writer.WriteInt32LittleEndian(value);
        }
    }
}
