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

/// <summary>What has to be done. The numbers are the ones of the client's data.</summary>
public enum QuestGoal
{
    /// <summary>Only its parts.</summary>
    None,
    Kill,
    Collect,
    Talk,
    Reach,
    Wait,

    // See QuestInfo.IsDecidedByClient. The names are guesses, from the quests that have them.
    ClanLoyalty = 26,
    FirstUse = 29,
    OpenWindow = 30,
    ClientCondition = 34,
    ItemOperation = 40
}

/// <summary>How long until a quest can be done again. The numbers are the ones of the client's data.</summary>
public enum QuestPeriod
{
    None,
    Day,
    Week,
    Month,
    Year
}

/// <param name="IsCommon">It goes with the other items. The others have their own bag.</param>
/// <param name="Chance">From 0 to 1.</param>
/// <param name="Lasts">In seconds, from when the character receives it. 0 for ever.</param>
public readonly record struct QuestItem(int Template, int Count, bool IsCommon = true, float Chance = 1, int Lasts = 0);

/// <param name="Count">How many to kill, or 0 when only what it leaves matters.</param>
/// <param name="Drop">What the monster only leaves for who has the quest, and how many are needed.</param>
public readonly record struct QuestKill(int Monster, int Count, QuestItem? Drop = null);

public readonly record struct QuestArea(int Map, Position From, Position To)
{
    public bool Contains(Position position, float tolerance)
    {
        return Map == 1
            && position.X >= From.X - tolerance && position.X <= To.X + tolerance
            && position.Height >= From.Height - tolerance && position.Height <= To.Height + tolerance
            && position.Z >= From.Z - tolerance && position.Z <= To.Z + tolerance;
    }
}

/// <summary>Items that the player can choose as a reward.</summary>
/// <param name="OnlyOne">One of them, by chance. Otherwise each one has its own chance.</param>
public sealed record RewardChoice(bool OnlyOne, IReadOnlyList<QuestItem> Items)
{
    public List<QuestItem> Roll(Random random)
    {
        if (!OnlyOne)
            return [.. Items.Where(i => random.NextDouble() < i.Chance)];
        double value = random.NextDouble() * Items.Sum(i => (double)i.Chance);
        foreach (QuestItem item in Items)
        {
            value -= item.Chance;
            if (value < 0)
                return [item];
        }
        return [];
    }
}

public sealed record QuestReward
{
    public int Money { get; init; }
    public int Experience { get; init; }
    public int Spirit { get; init; }
    public int Reputation { get; init; }

    /// <summary>The new one, or 0 for the same.</summary>
    public int Cultivation { get; init; }

    /// <summary>Starts by itself after this one, or 0.</summary>
    public int NextQuest { get; init; }

    /// <summary>Where the character is taken to, or null.</summary>
    public Position? Destination { get; init; }
    public IReadOnlyList<RewardChoice> Choices { get; init; } = [];
}

/// <summary>What the client's data says about a quest, or a part of one.</summary>
/// <param name="Id">See <see cref="QuestNumber"/>.</param>
public sealed record QuestInfo(int Id, string Name, QuestGoal Goal)
{
    /// <summary>What the client has room for in the progress of a quest.</summary>
    public const int MaxKills = 5;

    /// <summary>False when it needs something that the server does not have yet.</summary>
    public bool IsSupported { get; init; } = true;

    // Who can start it.
    public int MinLevel { get; init; }

    /// <summary>0 for no limit.</summary>
    public int MaxLevel { get; init; }

    public int Cultivation { get; init; }
    public int Reputation { get; init; }

    /// <summary>As in <see cref="CharacterInfo.Gender"/>, or null for both.</summary>
    public byte? Gender { get; init; }

    /// <summary>Empty for all.</summary>
    public IReadOnlyList<int> Classes { get; init; } = [];
    public IReadOnlyList<int> RequiredQuests { get; init; } = [];

    /// <summary>How many of <see cref="RequiredQuests"/> are enough, or 0 for all.</summary>
    public int RequiredQuestCount { get; init; }

    /// <summary>It can't be done together with these, or after them.</summary>
    public IReadOnlyList<int> ExcludedQuests { get; init; } = [];

    /// <summary>Kept until the end, and then taken.</summary>
    public IReadOnlyList<QuestItem> RequiredItems { get; init; } = [];
    public int Price { get; init; }
    public IReadOnlyList<QuestItem> GivenItems { get; init; } = [];

    // What it asks for.
    public IReadOnlyList<QuestKill> Kills { get; init; } = [];
    public IReadOnlyList<QuestItem> Items { get; init; } = [];
    public int Money { get; init; }
    public IReadOnlyList<QuestArea> Areas { get; init; } = [];
    public TimeSpan Wait { get; init; }

    /// <summary>False when it ends without one.</summary>
    public bool EndsAtNpc { get; init; } = true;

    /// <summary>No NPC receives it, but the player still has to choose the reward.</summary>
    public bool EndsWithChoice { get; init; }

    /// <summary>The items that it asked for go away in the end.</summary>
    public bool TakesItems { get; init; } = true;
    public QuestReward Reward { get; init; } = new();

    // Doing it again.
    public QuestPeriod Period { get; init; }

    /// <summary>How many times it can be finished in each period, or ever when it has none. 0 when the client does not count them.</summary>
    public byte MaxTimes { get; init; }
    public bool CanAbandon { get; init; } = true;
    public bool CanRepeat { get; init; }
    public bool CanRetry { get; init; } = true;

    /// <summary>The client keeps a list of these after they are done.</summary>
    public bool IsRecorded { get; init; } = true;

    /// <summary>No NPC gives it.</summary>
    public bool IsAutomatic { get; init; }

    /// <summary>
    /// It may ask for something that the server does not check. The client does check it, and only
    /// asks to start an automatic quest when it can, but someone may have changed the client.
    /// </summary>
    public bool HasUnknownConditions { get; init; }

    /// <summary>
    /// The client can start it just by asking, as in the recorded sessions. Many of these are prizes,
    /// such as the one of level 25, so nobody can have the same one again and again.
    /// </summary>
    public bool CanStartByItself => IsAutomatic
        && (!IsFree || !HasUnknownConditions && (Period != QuestPeriod.None || IsRecorded && !CanRepeat));

    /// <summary>Asks for nothing after it starts, or for something that the server can't check.</summary>
    public bool IsFree => Price == 0 && RequiredItems.Count == 0
        && (Goal == QuestGoal.None && Parts.All(p => p.IsFree) || Goal == QuestGoal.Wait && Wait <= TimeSpan.Zero || IsDecidedByClient);

    /// <summary>Only the client knows when it is done, and then it says so. Most of these present something of the game.</summary>
    public bool IsDecidedByClient => Goal > QuestGoal.Wait;

    /// <summary>The client counts it apart from the ones that the player sees.</summary>
    public bool IsHidden { get; init; }

    public IReadOnlyList<QuestInfo> Parts { get; init; } = [];

    /// <summary>One part after the other, instead of all at the same time.</summary>
    public bool PartsInOrder { get; init; }

    /// <summary>For a part. The other ones are not needed after it.</summary>
    public bool CompletesParent { get; init; }

    /// <summary>How much room it takes in the client's list, which counts it in the same way.</summary>
    public int Weight => 1 + (Parts.Count == 0 ? 0 : PartsInOrder ? Parts.Max(p => p.Weight) : Parts.Sum(p => p.Weight));

    /// <summary>Everything that has to be in the bags in the end.</summary>
    public IEnumerable<QuestItem> ItemsInTheEnd => Items
        .Concat(Kills.Select(k => k.Drop).OfType<QuestItem>()).Concat(RequiredItems)
        .GroupBy(i => (i.Template, i.IsCommon)).Select(g => g.MaxBy(i => i.Count));
}
