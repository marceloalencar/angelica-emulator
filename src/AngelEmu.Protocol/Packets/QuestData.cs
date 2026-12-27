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

/// <summary>A quest that the character is doing, with the parts of it that are also being done.</summary>
/// <param name="Weight">How much of the character's quest capacity it takes. Only counts for a quest that is not a part of another.</param>
/// <param name="IsHidden">Counted apart from the quests that the player sees. Only counts for a quest that is not a part of another.</param>
public sealed record ActiveQuest(ushort Id, DateTimeOffset StartedAt, byte Weight = 1, bool IsHidden = false)
{
    public IReadOnlyList<ActiveQuest> Parts { get; init; } = [];

    /// <summary>For quests of killing monsters, how many of each kind were killed. At most 5 kinds.</summary>
    public IReadOnlyList<ushort> Progress { get; init; } = [];
}

/// <summary>A quest that the character is done with.</summary>
public readonly record struct FinishedQuest(ushort Id, bool Failed = false);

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
    /// <summary>The client clears the list and ignores later quest messages when it is another one.</summary>
    private const ushort Version = 1;

    /// <summary>What the client has room for. It clears all the quests when there are more.</summary>
    private const int MaxActive = 175, MaxFinished = 8192, MaxTimes = 3000;

    private const int MaxProgress = 5;
    private const byte None = 0xFF;

    protected override void WriteBody(PacketWriter writer)
    {
        WriteList(writer, WriteActive);
        WriteList(writer, WriteFinished);
        WriteList(writer, WriteTimes);
        WriteList(writer, list => list.WriteUInt16LittleEndian(0));
        WriteList(writer, _ => { });
    }

    private static void WriteList(PacketWriter writer, Action<PacketWriter> write)
    {
        PacketWriter list = new();
        write(list);
        writer.WriteInt32LittleEndian(list.Written.Length);
        writer.WriteBytes(list.Written);
    }

    private void WriteActive(PacketWriter writer)
    {
        List<Entry> entries = [];
        AddEntries(entries, Active, None);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(entries.Count, MaxActive);

        writer.WriteByte((byte)entries.Count);
        writer.WriteByte(checked((byte)Active.Sum(q => q.Weight)));
        writer.WriteUInt16LittleEndian(Version);
        writer.WriteByte((byte)Active.Count(q => !q.IsHidden));
        writer.WriteByte(0);                    // Probably extra room for quests
        writer.WriteByte((byte)Active.Count(q => q.IsHidden));
        writer.WriteByte(0);                    // Quests of a special kind
        foreach (Entry entry in entries)
        {
            writer.WriteUInt16LittleEndian(entry.Quest.Id);
            writer.WriteByte(entry.Parent);
            writer.WriteByte(entry.Previous);
            writer.WriteByte(entry.Next);
            writer.WriteByte(entry.FirstPart);
            writer.WriteByte(2);                // Not failed. 1 is added when it can be handed in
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

    private void WriteFinished(PacketWriter writer)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Finished.Count, MaxFinished);
        writer.WriteUInt16LittleEndian((ushort)Finished.Count);
        writer.WriteByte(1);                    // This format. The client converts an older one when it is 0
        writer.WriteByte(0);
        // The official server sends them in order.
        foreach (FinishedQuest quest in Finished.OrderBy(q => q.Id))
        {
            writer.WriteUInt16LittleEndian(quest.Id);
            writer.WriteUInt16LittleEndian((ushort)(quest.Failed ? 1 : 0));
        }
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

    private sealed class Entry(ActiveQuest quest, byte parent)
    {
        public ActiveQuest Quest => quest;
        public byte Parent => parent;
        public byte Previous { get; set; } = None;
        public byte Next { get; set; } = None;
        public byte FirstPart { get; set; } = None;
    }
}
