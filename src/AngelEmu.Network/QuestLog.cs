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
using System.Text.Json;
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>A quest that the character is doing, or a part of one.</summary>
internal sealed class QuestEntry(QuestInfo info, QuestEntry? parent, DateTimeOffset startedAt)
{
    public QuestInfo Info => info;
    public QuestEntry? Parent => parent;
    public DateTimeOffset StartedAt => startedAt;

    /// <summary>How many of each one of <see cref="QuestInfo.Kills"/>.</summary>
    public ushort[] Kills { get; init; } = new ushort[info.Kills.Count];

    /// <summary>What the client was told. The items may be lost later, so they are still checked in the end.</summary>
    public bool IsReady { get; set; }

    /// <summary>The ones that remain.</summary>
    public List<QuestEntry> Parts { get; } = [];

    public ActiveQuest Describe() => new((ushort)info.Id, startedAt, (byte)info.Weight, info.IsHidden)
    {
        Parts = [.. Parts.Select(p => p.Describe())],
        Progress = Kills,
        CanHandIn = IsReady
    };
}

/// <summary>
/// The quests of a character. Every change is also written to the character. The
/// client changes its own list in the same way, so the rules here follow its code.
/// </summary>
internal sealed class QuestLog
{
    private const int Capacity = 175;

    private readonly Character _character;
    private readonly GameCatalog _catalog;
    private readonly List<QuestEntry> _active = [];

    // Of the ones that the client's data does not have now. They may come back.
    private readonly List<StoredQuest> _unknown = [];
    private readonly Dictionary<int, bool> _finished = [];
    private readonly Dictionary<int, DateTimeOffset> _times = [];

    // Of the quests that count them, since the time above.
    private readonly Dictionary<int, byte> _counts = [];
    private readonly Dictionary<int, DrawnQuests> _pools = [];

    public QuestLog(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        if (character.Quests == null || JsonSerializer.Deserialize<StoredQuests>(character.Quests) is not StoredQuests stored)
            return;
        foreach (StoredQuest quest in stored.Active)
        {
            if (catalog.FindQuest(quest.Id) is QuestInfo info && Restore(quest, info, null) is QuestEntry entry)
                _active.Add(entry);
            else
                _unknown.Add(quest);
        }
        _finished = stored.Finished;
        _times = stored.Times;
        _counts = stored.Counts ?? [];
        _pools = stored.Pools ?? [];
    }

    /// <summary>Also the parts.</summary>
    public IEnumerable<QuestEntry> Entries => Flatten(_active);

    public QuestEntry? Find(int id) => Entries.FirstOrDefault(e => e.Info.Id == id);

    public QuestsData Describe() => new(DescribeActive(0), DescribeFinished(0),
        [.. _times.Where(t => QuestNumber.ListOf(t.Key) == 0).Select(t => new QuestTime((ushort)t.Key, t.Value))]);

    public SecondQuestsData DescribeSecond() => new(DescribeActive(1), DescribeFinished(1));

    /// <summary>Does not check the items and the money.</summary>
    public bool CanStart(QuestInfo quest, byte characterClass, byte gender, DateTimeOffset now)
    {
        return quest.IsSupported && Find(quest.Id) == null
            && _active.Where(e => QuestNumber.ListOf(e.Info.Id) == QuestNumber.ListOf(quest.Id)).Sum(e => e.Info.Weight) + quest.Weight <= Capacity
            && _character.Level >= quest.MinLevel && (quest.MaxLevel == 0 || _character.Level <= quest.MaxLevel)
            && HasCultivation(quest.Cultivation) && _character.Reputation >= quest.Reputation
            && (quest.Gender == null || quest.Gender == gender)
            && (quest.Classes.Count == 0 || quest.Classes.Contains(characterClass))
            && !IsDoneFor(quest)
            && !IsDoneForNow(quest, now)
            && quest.RequiredQuests.Count(IsCompleted) >= (quest.RequiredQuestCount == 0 ? quest.RequiredQuests.Count : quest.RequiredQuestCount)
            && !quest.ExcludedQuests.Any(id => Find(id) != null || _catalog.FindQuest(id) is QuestInfo other && IsDoneFor(other));
    }

    public QuestPoolsData DescribePools() => new([.. _pools.Values]);

    public DrawnQuests? FindDrawn(QuestPool pool) => _pools.GetValueOrDefault(pool.Id);

    /// <summary>The first draw of the day, unless it was already done.</summary>
    public void DrawDaily(QuestPool pool, byte characterClass, byte gender, DateTimeOffset now)
    {
        // Without any quest it did not count, as the character may be able to do some of them later.
        if (_pools.TryGetValue(pool.Id, out DrawnQuests? drawn) && IsSamePeriod(QuestPeriod.Day, drawn.Time, now))
            return;
        _pools.Remove(pool.Id);
        TryDraw(pool, characterClass, gender, now);
        Store();
    }

    /// <summary>Replaces what was drawn before. Only draws quests that the character can start now.</summary>
    public bool TryDraw(QuestPool pool, byte characterClass, byte gender, DateTimeOffset now)
    {
        QuestInfo[] quests = [.. pool.Quests.Select(_catalog.FindQuest).OfType<QuestInfo>().Where(q => CanStart(q, characterClass, gender, now))];
        if (quests.Length == 0)
            return false;
        Random.Shared.Shuffle(quests);
        DrawnQuests? last = FindDrawn(pool);
        _pools[pool.Id] = new DrawnQuests(pool.Id, [.. quests.Take(Math.Min(pool.Size, DrawnQuests.MaxQuests)).Select(q => (ushort)q.Id)],
            (last?.Draws ?? 0) + 1, now, last?.Accepted ?? 0);
        Store();
        return true;
    }

    /// <summary>After starting a quest that was drawn.</summary>
    public void RemoveDrawn(QuestPool pool, int id)
    {
        if (FindDrawn(pool) is not DrawnQuests drawn)
            return;
        _pools[pool.Id] = drawn with { Quests = [.. drawn.Quests.Where(q => q != id)], Accepted = drawn.Accepted + 1 };
        Store();
    }

    public QuestEntry Start(QuestInfo quest, DateTimeOffset now)
    {
        QuestEntry entry = Create(quest, null, now);
        _active.Add(entry);
        if (quest.Period != QuestPeriod.None || quest.MaxTimes > 0)
        {
            if (!IsSamePeriodAsLast(quest, now))
                _counts.Remove(quest.Id);
            _times[quest.Id] = now;
        }
        Store();
        return entry;
    }

    /// <returns>The quest, and then the ones that ended because of it.</returns>
    public List<QuestInfo> Finish(QuestEntry entry, DateTimeOffset now)
    {
        List<QuestInfo> finished = [];
        for (QuestEntry? current = entry; current != null;)
        {
            finished.Add(current.Info);
            current = Remove(current, now);
        }
        Store();
        return finished;
    }

    private List<ActiveQuest> DescribeActive(byte list)
    {
        return [.. _active.Where(e => QuestNumber.ListOf(e.Info.Id) == list).Select(e => e.Describe())];
    }

    private List<FinishedQuest> DescribeFinished(byte list)
    {
        // The ones that count how many times are also there when they are not recorded.
        return [.. _finished.Keys.Union(_counts.Keys).Where(id => QuestNumber.ListOf(id) == list)
            .Select(id => new FinishedQuest((ushort)id, _finished.GetValueOrDefault(id), _counts.GetValueOrDefault(id)))];
    }

    /// <returns>The parent, when it also ends now.</returns>
    private QuestEntry? Remove(QuestEntry entry, DateTimeOffset now)
    {
        if (entry.Parent is not QuestEntry parent)
        {
            _active.Remove(entry);
            if (entry.Info.IsRecorded)
                _finished[entry.Info.Id] = false;
            if (entry.Info.MaxTimes > 0)
                _counts[entry.Info.Id] = (byte)Math.Min(_counts.GetValueOrDefault(entry.Info.Id) + 1, byte.MaxValue);
            return null;
        }

        parent.Parts.Remove(entry);
        if (entry.Info.CompletesParent)
        {
            parent.Parts.Clear();
        }
        else if (parent.Parts.Count == 0 && parent.Info.PartsInOrder)
        {
            QuestInfo? next = parent.Info.Parts.SkipWhile(p => p.Id != entry.Info.Id).Skip(1).FirstOrDefault();
            if (next != null)
                parent.Parts.Add(Create(next, parent, now));
        }
        if (parent.Parts.Count > 0)
            return null;
        parent.IsReady = true;
        return parent.Info.EndsAtNpc ? null : parent;
    }

    public void Abandon(QuestEntry entry)
    {
        _active.Remove(entry);
        Store();
    }

    /// <summary>Also has to be called after changing an entry.</summary>
    public void Store()
    {
        _character.Quests = JsonSerializer.Serialize(new StoredQuests([.. _active.Select(ToStored), .. _unknown], _finished, _times, _pools, _counts));

        static StoredQuest ToStored(QuestEntry entry) =>
            new(entry.Info.Id, entry.StartedAt, entry.Kills, entry.IsReady, [.. entry.Parts.Select(ToStored)]);
    }

    private static QuestEntry Create(QuestInfo quest, QuestEntry? parent, DateTimeOffset now)
    {
        QuestEntry entry = new(quest, parent, now);
        entry.Parts.AddRange((quest.PartsInOrder ? quest.Parts.Take(1) : quest.Parts).Select(p => Create(p, entry, now)));
        return entry;
    }

    /// <returns>Null when the client's data changed too much.</returns>
    private static QuestEntry? Restore(StoredQuest stored, QuestInfo info, QuestEntry? parent)
    {
        if (stored.Kills.Length != info.Kills.Count)
            return null;
        QuestEntry entry = new(info, parent, stored.StartedAt) { Kills = stored.Kills, IsReady = stored.IsReady };
        foreach (StoredQuest part in stored.Parts)
        {
            if (info.Parts.FirstOrDefault(p => p.Id == part.Id) is not QuestInfo partInfo || Restore(part, partInfo, entry) is not QuestEntry restored)
                return null;
            entry.Parts.Add(restored);
        }
        return entry;
    }

    private static IEnumerable<QuestEntry> Flatten(IEnumerable<QuestEntry> entries)
    {
        return entries.SelectMany(e => Flatten(e.Parts).Prepend(e));
    }

    private bool IsCompleted(int id) => _finished.TryGetValue(id, out bool failed) && !failed;

    /// <summary>True when it was done and can't be repeated.</summary>
    private bool IsDoneFor(QuestInfo quest)
    {
        return _finished.TryGetValue(quest.Id, out bool failed) && !(failed ? quest.CanRetry : quest.CanRepeat);
    }

    /// <summary>The quests of a path are only for who is in it, or did not choose one yet.</summary>
    private bool HasCultivation(int required)
    {
        int current = _character.Cultivation;
        // TODO: from 40 the paths are together again, and the client also knows the one of before.
        return current >= required && (required is < 20 or >= 40 || required / 10 == current / 10);
    }

    /// <summary>True when it has to wait for the next period, or was done as many times as possible.</summary>
    private bool IsDoneForNow(QuestInfo quest, DateTimeOffset now)
    {
        return IsSamePeriodAsLast(quest, now) && (quest.MaxTimes == 0 || _counts.GetValueOrDefault(quest.Id) >= quest.MaxTimes);
    }

    /// <summary>Since it was last started. The ones that count without having a period always are in the same one.</summary>
    private bool IsSamePeriodAsLast(QuestInfo quest, DateTimeOffset now)
    {
        return _times.TryGetValue(quest.Id, out DateTimeOffset last)
            && (quest.Period == QuestPeriod.None ? quest.MaxTimes > 0 : IsSamePeriod(quest.Period, last, now));
    }

    private static bool IsSamePeriod(QuestPeriod period, DateTimeOffset last, DateTimeOffset now)
    {
        DateTime one = last.LocalDateTime.Date, other = now.LocalDateTime.Date;
        return period switch
        {
            QuestPeriod.None => false,
            QuestPeriod.Day => one == other,
            QuestPeriod.Week => Monday(one) == Monday(other),
            QuestPeriod.Month => (one.Year, one.Month) == (other.Year, other.Month),
            _ => one.Year == other.Year
        };

        static DateTime Monday(DateTime date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
    }

    private sealed record StoredQuests(List<StoredQuest> Active, Dictionary<int, bool> Finished, Dictionary<int, DateTimeOffset> Times,
        Dictionary<int, DrawnQuests>? Pools = null, Dictionary<int, byte>? Counts = null);

    private sealed record StoredQuest(int Id, DateTimeOffset StartedAt, ushort[] Kills, bool IsReady, List<StoredQuest> Parts);
}
