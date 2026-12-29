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
/// The client has two lists of quests, and the same number may be in both. The second one is small and
/// presents the game. Here the number of a quest also has its list, after the 16 bits that the client uses.
/// </summary>
public static class QuestNumber
{
    public static int Create(byte list, int number) => list << 16 | number;

    public static byte ListOf(int quest) => (byte)(quest >> 16);
}

/// <summary>A quest that the character is doing, with the parts of it that are also being done.</summary>
/// <param name="Weight">How much of the character's quest capacity it takes. Only counts for a quest that is not a part of another.</param>
/// <param name="IsHidden">Counted apart from the quests that the player sees. Only counts for a quest that is not a part of another.</param>
public sealed record ActiveQuest(ushort Id, DateTimeOffset StartedAt, byte Weight = 1, bool IsHidden = false)
{
    public IReadOnlyList<ActiveQuest> Parts { get; init; } = [];

    /// <summary>For quests of killing monsters, how many of each kind were killed. At most 5 kinds.</summary>
    public IReadOnlyList<ushort> Progress { get; init; } = [];

    /// <summary>Everything is done.</summary>
    public bool CanHandIn { get; init; }
}

/// <summary>A quest that the character is done with.</summary>
/// <param name="Times">How many times in this period, for the quests that count it. The client lets the others be 0.</param>
public readonly record struct FinishedQuest(ushort Id, bool Failed = false, byte Times = 0);

/// <summary>When the character last did a quest, for the ones that have to wait before being repeated.</summary>
public readonly record struct QuestTime(ushort Id, DateTimeOffset Time);

/// <summary>
/// The quests of the character, sent once when entering the world. It has five
/// lists, each after its size. The last two are how many times quests were done and
/// values that quests store, which are not known well enough and are sent empty.
/// </summary>
public sealed record QuestsData(IReadOnlyList<ActiveQuest> Active, IReadOnlyCollection<FinishedQuest> Finished,
    IReadOnlyCollection<QuestTime> Times) : GameData(0x69)
{
    private const int MaxTimes = 3000;

    protected override void WriteBody(PacketWriter writer)
    {
        QuestLists.WriteList(writer, list => QuestLists.WriteActive(list, Active, 0));
        // The client converts an older format when it is 0.
        QuestLists.WriteList(writer, list => QuestLists.WriteFinished(list, Finished, 1));
        QuestLists.WriteList(writer, WriteTimes);
        QuestLists.WriteList(writer, list => list.WriteUInt16LittleEndian(0));
        QuestLists.WriteList(writer, _ => { });
    }

    private void WriteTimes(PacketWriter writer)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Times.Count, MaxTimes);
        writer.WriteUInt16LittleEndian((ushort)Times.Count);
        foreach (QuestTime time in Times)
        {
            writer.WriteUInt16LittleEndian(time.Id);
            writer.WriteInt32LittleEndian((int)time.Time.ToUnixTimeSeconds());
        }
    }
}

/// <summary>Like <see cref="QuestsData"/>, for the second list of quests. See <see cref="QuestNumber"/>.</summary>
public sealed record SecondQuestsData(IReadOnlyList<ActiveQuest> Active, IReadOnlyCollection<FinishedQuest> Finished) : GameData(0x1F8)
{
    protected override void WriteBody(PacketWriter writer)
    {
        // The last values are not known, but the recorded ones are always these.
        QuestLists.WriteList(writer, list => QuestLists.WriteActive(list, Active, 1));
        QuestLists.WriteList(writer, list => QuestLists.WriteFinished(list, Finished, 0));
    }
}

/// <summary>What the messages with quests of a character have in common.</summary>
internal static class QuestLists
{
    /// <summary>The client clears the list and ignores later quest messages when it is another one.</summary>
    private const ushort Version = 1;

    /// <summary>What the client has room for. It clears all the quests when there are more.</summary>
    private const int MaxActive = 175, MaxFinished = 8192;

    private const int MaxProgress = 5;
    private const byte None = 0xFF;

    /// <summary>After its size.</summary>
    public static void WriteList(PacketWriter writer, Action<PacketWriter> write)
    {
        PacketWriter list = new();
        write(list);
        writer.WriteInt32LittleEndian(list.Written.Length);
        writer.WriteBytes(list.Written);
    }

    /// <param name="extra">Probably extra room for quests.</param>
    public static void WriteActive(PacketWriter writer, IReadOnlyList<ActiveQuest> quests, byte extra)
    {
        List<Entry> entries = [];
        AddEntries(entries, quests, None);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(entries.Count, MaxActive);

        writer.WriteByte((byte)entries.Count);
        writer.WriteByte(checked((byte)quests.Sum(q => q.Weight)));
        writer.WriteUInt16LittleEndian(Version);
        writer.WriteByte((byte)quests.Count(q => !q.IsHidden));
        writer.WriteByte(extra);
        writer.WriteByte((byte)quests.Count(q => q.IsHidden));
        writer.WriteByte(0);                    // Quests of a special kind
        foreach (Entry entry in entries)
        {
            writer.WriteUInt16LittleEndian(entry.Quest.Id);
            writer.WriteByte(entry.Parent);
            writer.WriteByte(entry.Previous);
            writer.WriteByte(entry.Next);
            writer.WriteByte(entry.FirstPart);
            writer.WriteByte((byte)(entry.Quest.CanHandIn ? 3 : 2)); // 2 means that it did not fail
            writer.WriteInt32LittleEndian((int)entry.Quest.StartedAt.ToUnixTimeSeconds());
            writer.WriteUInt16LittleEndian(0);  // Another quest related to it
            writer.WriteInt64LittleEndian(0);   // The client fills it
            ArgumentOutOfRangeException.ThrowIfGreaterThan(entry.Quest.Progress.Count, MaxProgress);
            for (int i = 0; i < MaxProgress; i++)
                writer.WriteUInt16LittleEndian(i < entry.Quest.Progress.Count ? entry.Quest.Progress[i] : (ushort)0);
            writer.WriteByte(0);
        }
    }

    /// <summary>The client wants each quest before its parts, and siblings in order.</summary>
    private static void AddEntries(List<Entry> entries, IReadOnlyList<ActiveQuest> quests, byte parent)
    {
        Entry? previous = null;
        foreach (ActiveQuest quest in quests)
        {
            byte index = checked((byte)entries.Count);
            Entry entry = new(quest, parent);
            entries.Add(entry);
            // Quests that are not a part of another are not linked to each other.
            if (parent != None && previous != null)
            {
                entry.Previous = (byte)entries.IndexOf(previous);
                previous.Next = index;
            }
            if (quest.Parts.Count > 0)
                entry.FirstPart = checked((byte)entries.Count);
            AddEntries(entries, quest.Parts, index);
            previous = entry;
        }
    }

    public static void WriteFinished(PacketWriter writer, IReadOnlyCollection<FinishedQuest> quests, byte format)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quests.Count, MaxFinished);
        writer.WriteUInt16LittleEndian((ushort)quests.Count);
        writer.WriteByte(format);
        writer.WriteByte(0);
        // The official server sends them in order.
        foreach (FinishedQuest quest in quests.OrderBy(q => q.Id))
        {
            writer.WriteUInt16LittleEndian(quest.Id);
            writer.WriteByte(quest.Failed ? (byte)1 : (byte)0);
            writer.WriteByte(quest.Times);
        }
    }

    private sealed class Entry(ActiveQuest quest, byte parent)
    {
        public ActiveQuest Quest => quest;
        public byte Parent => parent;
        public byte Previous { get; set; } = None;
        public byte Next { get; set; } = None;
        public byte FirstPart { get; set; } = None;
    }
}

/// <summary>
/// Something changed in one quest. The client then changes its own list, including
/// the other parts of the same quest. Found in the client's code.
/// </summary>
/// <param name="QuestId">See <see cref="QuestNumber"/>.</param>
public abstract record QuestChangedData(int QuestId) : GameData(0x6A)
{
    private protected abstract byte Kind { get; }

    protected sealed override void WriteBody(PacketWriter writer)
    {
        PacketWriter content = new();
        content.WriteByte(Kind);
        content.WriteByte(QuestNumber.ListOf(QuestId));
        content.WriteUInt16LittleEndian((ushort)QuestId);
        WriteChange(content);
        writer.WriteInt32LittleEndian(content.Written.Length);
        writer.WriteBytes(content.Written);
    }

    private protected virtual void WriteChange(PacketWriter writer)
    {
    }
}

public sealed record QuestStartedData(int QuestId, DateTimeOffset Time) : QuestChangedData(QuestId)
{
    private protected override byte Kind => 1;

    private protected override void WriteChange(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Time.ToUnixTimeSeconds());
        writer.WriteInt32LittleEndian(0);               // Another quest related to it
        writer.WriteBytes([0, 0, 0]);                   // For the quests with random parts
    }
}

/// <summary>The quest was handed in, or one of its parts.</summary>
public sealed record QuestCompletedData(int QuestId, DateTimeOffset Time) : QuestChangedData(QuestId)
{
    private protected override byte Kind => 2;

    private protected override void WriteChange(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Time.ToUnixTimeSeconds());
        writer.WriteBytes([3, 0, 0]);                   // The state, without failing, and nothing else
    }
}

public sealed record QuestAbandonedData(int QuestId) : QuestChangedData(QuestId)
{
    private protected override byte Kind => 3;
}

/// <param name="Count">How many of them until now.</param>
public sealed record QuestMonsterKilledData(int QuestId, int Monster, ushort Count) : QuestChangedData(QuestId)
{
    private protected override byte Kind => 4;

    private protected override void WriteChange(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Monster);
        writer.WriteUInt16LittleEndian(Count);
        writer.WriteInt64LittleEndian(0);               // Damage, for the quests that measure it
    }
}

/// <summary>Everything is done, so it can be handed in.</summary>
public sealed record QuestReadyData(int QuestId) : QuestChangedData(QuestId)
{
    private protected override byte Kind => 5;
}

/// <summary>Quests of a pool that the server chose for the character.</summary>
/// <param name="Pool">From 1 to 32.</param>
/// <param name="Draws">How many times it was done in that day, with the free one.</param>
/// <param name="Time">Of the last draw.</param>
/// <param name="Accepted">How many of them were accepted in that day.</param>
public sealed record DrawnQuests(int Pool, IReadOnlyList<ushort> Quests, int Draws, DateTimeOffset Time, int Accepted)
{
    /// <summary>What the client has room for.</summary>
    public const int MaxQuests = 10;
}

/// <summary>All the pools at the same time. The client ignores it when the size is another one.</summary>
public sealed record QuestPoolsData(IReadOnlyCollection<DrawnQuests> Pools) : QuestChangedData(0)
{
    private const int PoolCount = 32;

    private protected override byte Kind => 11;

    private protected override void WriteChange(PacketWriter writer)
    {
        DrawnQuests?[] pools = [.. Enumerable.Range(1, PoolCount).Select(id => Pools.FirstOrDefault(p => p.Pool == id))];
        foreach (DrawnQuests? pool in pools)
        {
            for (int i = 0; i < DrawnQuests.MaxQuests; i++)
                writer.WriteUInt16LittleEndian(i < pool?.Quests.Count ? pool.Quests[i] : (ushort)0);
        }
        foreach (DrawnQuests? pool in pools)
            writer.WriteUInt16LittleEndian((ushort)(pool?.Draws ?? 0));
        foreach (DrawnQuests? pool in pools)
            writer.WriteInt32LittleEndian((int)(pool?.Time.ToUnixTimeSeconds() ?? 0));
        foreach (DrawnQuests? pool in pools)
            writer.WriteByte((byte)Math.Min(pool?.Accepted ?? 0, byte.MaxValue));
    }
}

/// <summary>
/// The client shows it as a part of the reward. The messages that really give it
/// are <see cref="QuestExperienceData"/> and <see cref="QuestItemReceivedData"/>.
/// </summary>
/// <param name="Template">The item, or 0.</param>
public sealed record QuestRewardData(int QuestId, QuestRewardData.Type Reward, int Amount, int Template = 0) : QuestChangedData(QuestId)
{
    public enum Type
    {
        Item,
        Experience,

        /// <summary>The recorded server puts the amount of experience in this one too, probably by mistake.</summary>
        Spirit
    }

    private protected override byte Kind => 20;

    private protected override void WriteChange(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt32LittleEndian((int)Reward);
    }
}

/// <summary>The reputation changed, because of a quest.</summary>
/// <param name="Total">What the character has now.</param>
public sealed record ReputationGainedData(int Amount, int Total) : GameData(0x9D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt32LittleEndian(Total);
    }
}

/// <summary>For who enters the world.</summary>
public sealed record ReputationData(int Total) : GameData(0xA1)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteInt32LittleEndian(Total);
}

/// <summary>Money that a quest gives.</summary>
/// <param name="Total">What the character has now.</param>
public sealed record QuestMoneyData(int Amount, long Total) : GameData(0x9F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Amount);
        writer.WriteInt64LittleEndian(Total);
    }
}

/// <summary>What a quest gives. The recorded server sends one message for each of them.</summary>
public sealed record QuestExperienceData(int Experience, int Spirit) : GameData(0x9E)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Experience);
        writer.WriteInt32LittleEndian(Spirit);
    }
}

/// <summary>Like <see cref="ItemReceivedData"/>, for what comes from a quest.</summary>
/// <param name="SlotCount">How many are in that slot now.</param>
/// <param name="Expires">See <see cref="BagItem.Expires"/>.</param>
public sealed record QuestItemReceivedData(int Template, int Count, int SlotCount, Bag Bag, byte Slot, int Expires = 0) : GameData(0x9C)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Template);
        writer.WriteInt32LittleEndian(Expires);
        writer.WriteInt32LittleEndian(Count);
        writer.WriteInt32LittleEndian(SlotCount);
        writer.WriteByte((byte)Bag);
        writer.WriteByte(Slot);
    }
}

/// <summary>What the client asks about a quest, outside of the conversations with NPCs.</summary>
/// <param name="QuestId">See <see cref="QuestNumber"/>.</param>
/// <param name="Choice">Which reward, for <see cref="ChooseReward"/>.</param>
public sealed record QuestRequest(byte Kind, int QuestId, byte Choice = 0)
{
    /// <summary>It thinks that everything is done, in a quest that no NPC has to receive.</summary>
    public const byte Finish = 1;
    public const byte Abandon = 2;

    /// <summary>The character is in the place that the quest wants.</summary>
    public const byte PlaceReached = 3;

    /// <summary>To start one that no NPC gives.</summary>
    public const byte Start = 4;

    /// <summary>Which quests the server adds to the ones in the client's files.</summary>
    public const byte AddedQuests = 7;

    /// <summary>For <see cref="QuestPoolsData"/>.</summary>
    public const byte Pools = 12;

    /// <summary>Ends a quest that no NPC has to receive, with the reward that the player chose.</summary>
    public const byte ChooseReward = 18;

    /// <returns>Null for the kinds that have more data, which are about other things.</returns>
    public static QuestRequest? Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int size = reader.ReadInt32LittleEndian();
        byte kind = reader.ReadByte();
        if (size != (kind == ChooseReward ? 5 : 4))
            return null;
        byte list = reader.ReadByte();
        return new QuestRequest(kind, QuestNumber.Create(list, reader.ReadUInt16LittleEndian()), kind == ChooseReward ? reader.ReadByte() : (byte)0);
    }
}

/// <summary>A quest gave another cultivation to the character.</summary>
public sealed record QuestCultivationData(int CharacterId, int Cultivation) : NumbersData(0xA0, CharacterId, Cultivation);

/// <summary>Quests of the character's home. The first number is probably the size of the rest, without the last part.</summary>
public sealed record HomeQuestsData() : GameData(0x1AB)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(64);
        writer.WriteBytes(new byte[72]);
    }
}

/// <summary>Answers <see cref="GameDataRequest.QuestRankings"/>.</summary>
/// <param name="Quests">The same ones that the client asked for.</param>
public sealed record QuestRankingsData(IReadOnlyList<int> Quests) : GameData(0x21A)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Quests.Count);
        foreach (int quest in Quests)
        {
            writer.WriteInt32LittleEndian(quest);
            writer.WriteByte(0);        // Nobody in the ranking
        }
    }

    /// <returns>The quests that the client asked for.</returns>
    public static int[] ParseRequest(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int count = reader.ReadInt32LittleEndian();
        if (count < 0 || count > reader.Remaining / 16)
            return [];
        int[] quests = new int[count];
        for (int i = 0; i < quests.Length; i++)
        {
            quests[i] = reader.ReadInt32LittleEndian();
            reader.ReadBytes(12);       // 7, 1, 1 in the recorded ones. Unknown
        }
        return quests;
    }
}
