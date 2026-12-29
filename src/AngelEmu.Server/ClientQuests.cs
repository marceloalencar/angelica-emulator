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
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text;
using AngelEmu.Network;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Win32.SafeHandles;

namespace AngelEmu.Server;

/// <summary>
/// The quests in the client's tasks.data. Each one has a part of fixed size, where
/// the counts of the lists after it are, and then its parts in the same format.
/// Numbers are little endian. The file is big, so quests are only read when needed.
/// </summary>
public sealed class ClientQuests : IDisposable
{
    private const int Version = 237;
    private const int MaxQuests = 100_000;
    private const int MaxParts = 200;
    private const int WorldMap = 1;

    private const int FixedSize = 0x7FB;
    private const int RewardSize = 0x15E;
    private const int ExpressionSize = 576;
    private const int ItemSize = 21;
    private const int KillSize = 34;
    private const int AreaSize = 32;

    // Position of each count in the fixed part, and the size of what it counts.
    private static readonly (int Count, int Size)[] FirstLists =
        [(0x7C, 48), (0xF9, 13), (0xFD, 13), (0x101, 13), (0x111, ExpressionSize), (0x115, 16)];
    private static readonly (int Count, int Size)[] SecondLists =
        [(0xC5, 32), (0xCD, 32), (0xD5, 32), (0x1AF, 12), (0x1D0, ItemSize), (0x1D4, 32), (RequiredItems, ItemSize), (GivenItems, ItemSize)];
    private static readonly (int Count, int Size)[] ThirdLists =
    [
        (0x44B, 4), (0x58D, KillSize), (Kills, KillSize), (0x599, 41), (WantedItems, ItemSize), (0x7B3, ItemSize), (0x6AB, 16), (0x6B3, 8),
        (0x66A, ExpressionSize), (0x676, 128), (0x66E, ExpressionSize), (0x67A, 128), (0x672, ExpressionSize), (0x67E, 128),
        (Areas, AreaSize), (0x5DE, 32), (0x6CB, 8)
    ];
    private static readonly int[] ShortLists = [0x755, 0x757, 0x759];
    private static readonly (int Count, int Size)[] RewardLists =
        [(0xE6, 12), (0xAD, 13), (0xB1, 13), (0xB5, 13), (0xB9, 13), (0xC6, 4), (0xCA, ExpressionSize), (0xCE, 128), (0x110, 8)];

    // Rewards that depend on something, such as the time. Before each group there is a table of this size.
    private static readonly int[] OtherRewards = [24, 24, 28, 28, 24, 24, 20, 20, 128, 128];

    // Only some quests have something here, such as what depends on the character's home, title or
    // achievements. The prizes that the official server gave in the recorded sessions have nothing.
    private static readonly Range[] UnknownConditions = [0x111..0x115, 0x250..0x278, 0x3AB..0x447, 0x44B..0x45F, 0x463..0x58D];

    private const int RequiredItems = 0x1D8;
    private const int GivenItems = 0x1DC;
    private const int Kills = 0x59D;
    private const int WantedItems = 0x5A1;
    private const int Areas = 0x5C1;

    private readonly SafeFileHandle _file;
    private readonly Dictionary<int, (long Position, int Size)> _places = [];
    private readonly ConcurrentDictionary<int, QuestInfo?> _quests = [];

    /// <exception cref="InvalidDataException">The file has another format.</exception>
    private ClientQuests(string path)
    {
        _file = File.OpenHandle(path);
        try
        {
            long length = RandomAccess.GetLength(_file);
            byte[] header = Read(0, 16);
            int count = ReadInt32(header, 8);
            if (ReadInt32(header, 4) != Version || count is <= 0 or > MaxQuests)
                throw new InvalidDataException($"tasks.data is of version {ReadInt32(header, 4)}, and only {Version} is supported.");

            byte[] positions = Read(16, 4 * count);
            for (int i = 0; i < count; i++)
            {
                long position = BinaryPrimitives.ReadUInt32LittleEndian(positions.AsSpan(4 * i));
                long end = i + 1 < count ? BinaryPrimitives.ReadUInt32LittleEndian(positions.AsSpan(4 * i + 4)) : length;
                if (end - position < FixedSize || end > length || end - position > int.MaxValue)
                    throw new InvalidDataException("tasks.data is damaged.");
                byte[] start = Read(position, 6);
                _places[QuestNumber.Create(start[0], ReadInt32(start, 2))] = (position, (int)(end - position));
            }
        }
        catch
        {
            _file.Dispose();
            throw;
        }
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    /// <returns>Null when the client does not have the file.</returns>
    public static ClientQuests? Load(string clientPath)
    {
        string? path = ClientSignatureReader.FindEntry(ClientSignatureReader.FindDataFolder(clientPath), "tasks.data");
        return path == null ? null : new ClientQuests(path);
    }

    /// <summary>See <see cref="QuestNumber"/>.</summary>
    public IReadOnlyCollection<int> Ids => _places.Keys;

    /// <returns>Null when it does not exist, is a part of another or can't be understood.</returns>
    public QuestInfo? Find(int id)
    {
        if (!_places.TryGetValue(id, out (long Position, int Size) place))
            return null;
        return _quests.GetOrAdd(id, _ =>
        {
            try
            {
                Cursor cursor = new(Read(place.Position, place.Size));
                QuestInfo quest = ReadQuest(cursor);
                if (cursor.Position != place.Size)
                    return null;
                // The server can't check these, so nobody can have the reward again and again.
                return DependsOnClient(quest) && (quest.CanRepeat || !quest.IsRecorded) ? quest with { IsSupported = false } : quest;
            }
            catch (Exception e) when (e is InvalidDataException or ArgumentException or OverflowException)
            {
                return null;
            }
        });

        static bool DependsOnClient(QuestInfo quest) => quest.IsDecidedByClient || quest.Parts.Any(DependsOnClient);
    }

    public void Dispose() => _file.Dispose();

    private byte[] Read(long position, int size)
    {
        byte[] data = new byte[size];
        for (int read = 0; read < size;)
        {
            int count = RandomAccess.Read(_file, data.AsSpan(read), position + read);
            if (count == 0)
                throw new InvalidDataException("tasks.data ends too early.");
            read += count;
        }
        return data;
    }

    private static QuestInfo ReadQuest(Cursor cursor)
    {
        int start = cursor.Position;
        byte[] data = cursor.Data;
        cursor.Skip(FixedSize);
        if (HasFlag(0x7E8, 6))
            cursor.Skip(60);
        ReadLists(cursor, start, FirstLists);
        if (Number(0x19B) != 0)
            cursor.Skip(10 + 16L * ReadInt32(data, cursor.Position));
        Dictionary<int, int> lists = ReadLists(cursor, start, SecondLists);
        if (HasFlag(0x7E2, 5))
            cursor.Skip(38L * Number(0x3AB));
        foreach ((int count, int position) in ReadLists(cursor, start, ThirdLists))
            lists[count] = position;
        foreach (int count in ShortLists)
            cursor.Skip(10L * BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(start + count)));

        QuestReward reward = ReadReward(cursor);
        ReadReward(cursor);     // For failing
        bool hasOtherRewards = false;
        foreach (int table in OtherRewards)
        {
            int count = cursor.ReadInt32();
            cursor.Skip(table);
            hasOtherRewards |= count > 0;
            for (int i = 0; i < count; i++)
                ReadReward(cursor);
        }
        SkipValues(cursor, Number(0x7F7));
        SkipTexts(cursor);

        int parts = cursor.ReadInt32();
        if (parts is < 0 or > MaxParts)
            throw new InvalidDataException("Too many parts");
        List<QuestInfo> children = [];
        for (int i = 0; i < parts; i++)
            children.Add(ReadQuest(cursor));

        int id = Number(2);
        QuestGoal goal = (QuestGoal)Number(0x591);
        List<QuestKill> kills = ReadKills(data, lists[Kills], Number(Kills));
        List<QuestArea> areas = ReadAreas(data, lists[Areas], Number(Areas));
        return new QuestInfo(QuestNumber.Create(data[start], id), ReadName(data.AsSpan(start + 6, 60), (ushort)id), goal)
        {
            IsSupported = Enum.IsDefined(goal) && (goal == QuestGoal.None || children.Count == 0) && children.All(c => c.IsSupported)
                && !hasOtherRewards && AsksForSomething()
                && id is > 0 and <= ushort.MaxValue
                && data[start] <= 1 && data[start + 1] == 0         // Of another list
                && kills.Count <= QuestInfo.MaxKills
                && Number(0x7C) == 0                                // Only at certain times
                && Number(0x9C) <= 1                                // Once every several periods
                && Number(0x280) == 0                               // Faction
                && Number(0x3E3) == 0 && Number(0x3EB) == 0         // Only when a number of the server has some value
                && !(HasFlag(0x7DF, 2) && Number(0x1C0) > 0)        // Having started again from the first level
                && !(HasFlag(0x7DF, 4) && Number(0x1C8) > 0)
                && !HasFlag(0x7E9, 3) && !HasFlag(0x7E9, 4)         // Only one of the parts
                && !HasFlag(0x7EE, 7)                               // Counted by the client
                && !HasFlag(0x7EF, 4),                              // Listed apart
            MinLevel = Number(0x1B4),
            MaxLevel = Number(0x1B8),
            Cultivation = Number(0x27C),
            Reputation = Number(0x1F4),
            Gender = Number(0x288) switch { 1 => 0, 2 => 1, _ => null },
            Classes = ReadNumbers(0x28C, 0x290, 30),
            RequiredQuests = ReadNumbers(0x1FC, 0x200, 20),
            RequiredQuestCount = Number(0x278),
            ExcludedQuests = ReadNumbers(0x30A, 0x336, 20),
            RequiredItems = ReadItems(data, lists[RequiredItems], Number(RequiredItems)),
            GivenItems = ReadItems(data, lists[GivenItems], Number(GivenItems)),
            Price = Number(0x1F0),
            Kills = kills,
            Items = ReadItems(data, lists[WantedItems], Number(WantedItems)),
            Money = Number(0x5A5),
            Areas = areas,
            Wait = TimeSpan.FromSeconds(Number(0x5C9)),
            EndsAtNpc = Number(0x595) == 1,
            EndsWithChoice = Number(0x595) == 2,
            TakesItems = HasFlag(0x7EC, 1),
            Reward = reward,
            Period = (QuestPeriod)Math.Clamp(Number(0x98), 0, (int)QuestPeriod.Year),
            // Some count them, but the client still does not let them be done again in the same period.
            MaxTimes = (byte)(HasFlag(0x7EF, 0) && !HasFlag(0x7F1, 7) ? Math.Clamp(Number(0xA0), 1, byte.MaxValue) : 0),
            CanAbandon = HasFlag(0x7EA, 0),
            CanRepeat = HasFlag(0x7EA, 1),
            CanRetry = HasFlag(0x7EA, 2),
            IsRecorded = HasFlag(0x7EA, 4),
            IsAutomatic = HasFlag(0x7EB, 4),
            HasUnknownConditions = UnknownConditions.Any(r => data.AsSpan(start, FixedSize)[r].ContainsAnyExcept((byte)0)),
            IsHidden = HasFlag(0x7ED, 1),
            Parts = children,
            PartsInOrder = HasFlag(0x7E9, 5),
            CompletesParent = HasFlag(0x7E9, 7)
        };

        int Number(int position) => ReadInt32(data, start + position);

        // The others want something that is not known, and would be free.
        bool AsksForSomething()
        {
            return Number(0x5A9) == 0 && goal switch
            {
                QuestGoal.Kill => kills.Count > 0,
                QuestGoal.Collect => Number(WantedItems) + Number(RequiredItems) > 0 || Number(0x5A5) > 0,
                QuestGoal.Reach => areas.Count > 0,
                _ => true
            };
        }

        bool HasFlag(int position, int bit) => (data[start + position] >> bit & 1) != 0;

        List<int> ReadNumbers(int count, int position, int limit)
        {
            return [.. Enumerable.Range(0, Math.Clamp(Number(count), 0, limit)).Select(i => Number(position + 4 * i))];
        }
    }

    /// <summary>The name is hidden with the number of the quest.</summary>
    private static string ReadName(ReadOnlySpan<byte> data, ushort key)
    {
        StringBuilder name = new();
        for (int i = 0; i < data.Length; i += 2)
        {
            char c = (char)(BinaryPrimitives.ReadUInt16LittleEndian(data[i..]) ^ key);
            if (c == 0)
                break;
            name.Append(c);
        }
        return name.ToString();
    }

    private static QuestReward ReadReward(Cursor cursor)
    {
        int start = cursor.Position;
        byte[] data = cursor.Data;
        cursor.Skip(RewardSize);
        List<RewardChoice> choices = [];
        for (int i = Number(0x69); i > 0; i--)
        {
            bool onlyOne = data[cursor.Position] != 0;
            cursor.Skip(1);
            int count = cursor.ReadInt32();
            choices.Add(new RewardChoice(onlyOne, ReadItems(data, cursor.Position, count)));
            cursor.Skip((long)count * ItemSize);
        }
        if (Number(0x6D) is int ranks and > 0)
            cursor.Skip(6 + 16L * ranks);
        if (Number(0xA9) is int others and > 0)
            cursor.Skip(1 + 21L * others);
        ReadLists(cursor, start, RewardLists);
        if (Number(0x145) is int rows and > 0 && Number(0x149) is int columns and > 0)
            cursor.Skip(200L * rows * columns);

        // TODO: chi and everything else that the characters don't have yet.
        return new QuestReward
        {
            Money = Math.Max(0, Number(0)),
            Experience = Math.Max(0, Number(4)),
            Cultivation = Math.Clamp(Number(0x25), 0, byte.MaxValue),
            NextQuest = Number(0x19),
            Spirit = Math.Max(0, Number(0x1D)),
            Reputation = Number(0x21),
            Destination = Number(0x49) == WorldMap
                ? new Position(ReadSingle(data, start + 0x51), ReadSingle(data, start + 0x55), ReadSingle(data, start + 0x59)) : null,
            Choices = choices
        };

        int Number(int position) => ReadInt32(data, start + position);
    }

    private static List<QuestItem> ReadItems(byte[] data, int position, int count)
    {
        CheckList(data, position, count, ItemSize);
        return [.. Enumerable.Range(0, count).Select(i => position + i * ItemSize).Select(p =>
            new QuestItem(ReadInt32(data, p), ReadInt32(data, p + 5), data[p + 4] != 0, ReadSingle(data, p + 9),
                Math.Max(0, ReadInt32(data, p + 13))))];
    }

    private static List<QuestKill> ReadKills(byte[] data, int position, int count)
    {
        CheckList(data, position, count, KillSize);
        return [.. Enumerable.Range(0, count).Select(i => position + i * KillSize).Select(p => new QuestKill(
            ReadInt32(data, p), ReadInt32(data, p + 4),
            ReadInt32(data, p + 8) is > 0 and int item ? new QuestItem(item, ReadInt32(data, p + 12), data[p + 16] != 0, ReadSingle(data, p + 17)) : null))];
    }

    private static List<QuestArea> ReadAreas(byte[] data, int position, int count)
    {
        CheckList(data, position, count, AreaSize);
        return [.. Enumerable.Range(0, count).Select(i => position + i * AreaSize).Select(p => new QuestArea(
            ReadInt32(data, p),
            new Position(ReadSingle(data, p + 8), ReadSingle(data, p + 12), ReadSingle(data, p + 16)),
            new Position(ReadSingle(data, p + 20), ReadSingle(data, p + 24), ReadSingle(data, p + 28))))];
    }

    private static void CheckList(byte[] data, int position, int count, int size)
    {
        if (count < 0 || position + (long)count * size > data.Length)
            throw new InvalidDataException("A list is too long");
    }

    /// <returns>Where each list starts, by the position of its count.</returns>
    private static Dictionary<int, int> ReadLists(Cursor cursor, int start, (int Count, int Size)[] lists)
    {
        Dictionary<int, int> positions = [];
        foreach ((int count, int size) in lists)
        {
            positions[count] = cursor.Position;
            cursor.Skip((long)ReadInt32(cursor.Data, start + count) * size);
        }
        return positions;
    }

    /// <summary>Some of them are also the sizes of two lists.</summary>
    private static void SkipValues(Cursor cursor, int count)
    {
        long size = 0;
        for (int i = 0; i < count; i++)
        {
            int key = cursor.ReadInt32(), value = cursor.ReadInt32();
            cursor.Skip(4);
            size += key switch { 6 => 8L * Math.Max(0, value), 3 => 4L * Math.Max(0, value), _ => 0 };
        }
        cursor.Skip(size);
    }

    /// <summary>The descriptions, and then what the NPCs say.</summary>
    private static void SkipTexts(Cursor cursor)
    {
        for (int i = 0; i < 4; i++)
            cursor.Skip(2L * cursor.ReadInt32());
        for (int i = 0; i < 5; i++)
        {
            cursor.Skip(132);
            for (int windows = cursor.ReadInt32(); windows > 0; windows--)
            {
                cursor.Skip(8);
                cursor.Skip(2L * cursor.ReadInt32());
                cursor.Skip(136L * cursor.ReadInt32());
            }
        }
    }

    private static int ReadInt32(byte[] data, int position) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));

    private static float ReadSingle(byte[] data, int position) => BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(position));

    private sealed class Cursor(byte[] data)
    {
        public byte[] Data => data;
        public int Position { get; private set; }

        public int ReadInt32()
        {
            Skip(4);
            return ClientQuests.ReadInt32(data, Position - 4);
        }

        public void Skip(long size)
        {
            if (size < 0 || Position + size > data.Length)
                throw new InvalidDataException("The quest ends too early");
            Position += (int)size;
        }
    }
}
