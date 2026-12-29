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
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Quests, from accepting to the reward. All of it runs with the state locked.</summary>
internal sealed partial class ClientSession
{
    // The client only asks a few times, and its clock and position may be a little different.
    private static readonly TimeSpan WaitTolerance = TimeSpan.FromSeconds(2);
    private const float PlaceTolerance = 5;

    private QuestLog? _quests;

    // The client keeps asking for the ones that it can start by itself, and the log only needs to say it once.
    private readonly HashSet<int> _refusedQuests = [];

    private void HandleQuest(QuestRequest request)
    {
        switch (request.Kind)
        {
            // The client may ask twice, before it knows about the first answer.
            case QuestRequest.Start when _quests!.Find(request.QuestId) != null:
                break;

            case QuestRequest.Start when catalog.FindQuest(request.QuestId) is { CanStartByItself: true } quest:
                StartQuest(quest);
                break;

            case QuestRequest.Start:
                if (_refusedQuests.Add(request.QuestId))
                    logger.LogInformation("Quest {Quest} cannot start by itself", request.QuestId);
                break;

            // There are none, and the client does not need to know.
            case QuestRequest.AddedQuests:
                break;

            case QuestRequest.Abandon:
                AbandonQuest(request.QuestId);
                break;

            case QuestRequest.PlaceReached:
                if (_quests!.Find(request.QuestId) is { Info.Goal: QuestGoal.Reach, IsReady: false } place
                    && place.Info.Areas.Any(a => a.Contains(PositionOf(_character!), PlaceTolerance)))
                    MakeReady(place);
                break;

            case QuestRequest.Finish:
                if (_quests!.Find(request.QuestId) is { Info: { EndsAtNpc: false, EndsWithChoice: false } } entry && IsDone(entry))
                    FinishQuest(entry, 0);
                break;

            case QuestRequest.ChooseReward:
                if (_quests!.Find(request.QuestId) is { Info.EndsWithChoice: true } chosen && IsDone(chosen))
                    FinishQuest(chosen, request.Choice);
                break;

            case QuestRequest.Pools:
                ShowPools();
                break;

            default:
                logger.LogInformation("Request {Kind} about quest {Quest} is not supported yet", request.Kind, request.QuestId);
                break;
        }
    }

    private void AcceptQuest(NpcServices services, int id, int poolId)
    {
        if (services.Pool is QuestPool pool && pool.Id == poolId)
        {
            if (id == 0)
                DrawAgain(pool);
            else
                AcceptDrawn(pool, id);
        }
        else if (services.QuestsGiven.Contains(id) && catalog.FindQuest(id) is QuestInfo quest)
            StartQuest(quest);
        else
            logger.LogInformation("Quest {Quest} is not known, or this NPC does not give it", id);
    }

    private void AcceptDrawn(QuestPool pool, int id)
    {
        if (_quests!.FindDrawn(pool) is not DrawnQuests drawn || !drawn.Quests.Contains((ushort)id)
            || pool.MaxAccepted > 0 && drawn.Accepted >= pool.MaxAccepted
            || pool.Item != 0 && !Has(new QuestItem(pool.Item, 1)) || catalog.FindQuest(id) is not QuestInfo quest)
        {
            logger.LogInformation("Character {Name} cannot accept quest {Quest}: it was not drawn, item {Item} is missing, or there were enough today",
                _character!.Name, id, pool.Item);
            return;
        }
        if (!StartQuest(quest))
            return;
        if (pool.Item != 0)
            Take([new QuestItem(pool.Item, 1)]);
        _quests.RemoveDrawn(pool, id);
        Post(new GameDataPacket(_quests.DescribePools()));
    }

    private void DrawAgain(QuestPool pool)
    {
        CharacterInfo info = new(_character!.Info);
        QuestItem item = new(pool.RedrawItem, 1);
        // The client only refuses by itself when there are no more quests to accept.
        if (_quests!.FindDrawn(pool) is not DrawnQuests drawn || drawn.Draws > pool.MaxRedraws
            || pool.MaxAccepted > 0 && drawn.Accepted >= pool.MaxAccepted
            || (item.Template != 0 ? !Has(item) : _character.Money < pool.RedrawPrice)
            || !_quests.TryDraw(pool, info.Class, info.Gender, DateTimeOffset.Now))
        {
            logger.LogInformation("Character {Name} cannot draw the quests of pool {Pool} again: there were enough draws today, or item {Item} or {Price} coins are missing",
                _character.Name, pool.Id, pool.RedrawItem, pool.RedrawPrice);
            return;
        }
        if (item.Template != 0)
            Take([item]);
        else
            TryPay(pool.RedrawPrice);
        Post(new GameDataPacket(_quests.DescribePools()));
    }

    /// <summary>Also draws the quests of the day.</summary>
    private void ShowPools()
    {
        CharacterInfo info = new(_character!.Info);
        foreach (QuestPool pool in catalog.QuestPools)
            _quests!.DrawDaily(pool, info.Class, info.Gender, DateTimeOffset.Now);
        Post(new GameDataPacket(_quests!.DescribePools()));
    }

    private bool StartQuest(QuestInfo quest)
    {
        Character character = _character!;
        CharacterInfo info = new(character.Info);
        DateTimeOffset now = DateTimeOffset.Now;
        if (!_quests!.CanStart(quest, info.Class, info.Gender, now)
            || !quest.RequiredItems.All(Has) || !_inventory!.HasRoomFor(quest.GivenItems) || !TryPay(quest.Price))
        {
            if (!quest.CanStartByItself || _refusedQuests.Add(quest.Id))
            {
                logger.LogInformation("Character {Name} cannot start quest {Quest}, {Title}{Reason}", character.Name, quest.Id, quest.Name,
                    quest.IsSupported ? "" : ", which needs something that is not supported yet");
            }
            return false;
        }
        _quests.Start(quest, now);
        logger.LogInformation("Character {Name} started quest {Quest}, {Title}", character.Name, quest.Id, quest.Name);
        Post(new GameDataPacket(new QuestStartedData(quest.Id, now)));
        Give(quest.GivenItems.Where(i => Random.Shared.NextDouble() < i.Chance));
        return true;
    }

    private void AbandonQuest(int id)
    {
        if (_quests!.Find(id) is not { Parent: null, Info.CanAbandon: true } entry)
            return;
        IEnumerable<QuestItem> items = _quests.Entries.Where(e => IsPartOf(e, entry)).SelectMany(e => e.Info.ItemsInTheEnd.Concat(e.Info.GivenItems)).ToList();
        _quests.Abandon(entry);
        Post(new GameDataPacket(new QuestAbandonedData(id)));

        // The common ones may have come from somewhere else.
        Take(items.Where(i => !i.IsCommon).Select(i => i with { Count = int.MaxValue }));

        static bool IsPartOf(QuestEntry? part, QuestEntry whole) => part != null && (part == whole || IsPartOf(part.Parent, whole));
    }

    private void HandIn(NpcServices services, int id, int reward)
    {
        if (services.QuestsTaken.Contains(id) && _quests!.Find(id) is { Info.EndsAtNpc: true } entry && IsDone(entry))
            FinishQuest(entry, reward);
        else
            logger.LogInformation("Quest {Quest} is not done, or this NPC does not receive it", id);
    }

    private bool IsDone(QuestEntry entry)
    {
        QuestInfo quest = entry.Info;
        return entry.Parts.Count == 0 && _character!.Money >= quest.Money && quest.ItemsInTheEnd.All(Has) && quest.Goal switch
        {
            QuestGoal.Kill => HasKills(entry),
            QuestGoal.Reach => entry.IsReady,
            QuestGoal.Wait => DateTimeOffset.Now - entry.StartedAt >= quest.Wait - WaitTolerance,
            _ => true
        };
    }

    private static bool HasKills(QuestEntry entry) => entry.Info.Kills.Zip(entry.Kills).All(k => k.Second >= k.First.Count);

    /// <param name="reward">Which choice, when there are several.</param>
    private void FinishQuest(QuestEntry entry, int reward)
    {
        Character character = _character!;
        QuestInfo quest = entry.Info;
        if (quest.Reward.Choices.Count > 1 && (reward < 0 || reward >= quest.Reward.Choices.Count))
            return;
        List<QuestItem> items = Roll(quest, reward);
        if (!_inventory!.HasRoomFor(items))
        {
            logger.LogInformation("Character {Name} has no room for the reward of quest {Quest}", character.Name, quest.Id);
            return;
        }
        if (quest.Money > 0 && !TryPay(quest.Money))
            return;

        DateTimeOffset now = DateTimeOffset.Now;
        List<QuestInfo> finished = _quests!.Finish(entry, now);
        // In this order in a recorded server.
        Reward(quest, items);
        Post(new GameDataPacket(new QuestCompletedData(quest.Id, now)));
        foreach (QuestInfo done in finished)
        {
            logger.LogInformation("Character {Name} finished quest {Quest}, {Title}", character.Name, done.Id, done.Name);
            if (done.TakesItems)
                Take(done.ItemsInTheEnd);
            if (done != quest)
                Reward(done, Roll(done, 0));
            if (done.Reward.Destination is Position destination)
                Teleport(destination);
            if (done.Reward.NextQuest != 0 && catalog.FindQuest(done.Reward.NextQuest) is QuestInfo next)
                StartQuest(next);
        }

        static List<QuestItem> Roll(QuestInfo quest, int choice)
        {
            return quest.Reward.Choices.Count == 0 ? [] : quest.Reward.Choices[quest.Reward.Choices.Count == 1 ? 0 : choice].Roll(Random.Shared);
        }
    }

    private void Reward(QuestInfo quest, List<QuestItem> items)
    {
        Character character = _character!;
        QuestReward reward = quest.Reward;
        int id = quest.Id;
        if (reward.Money > 0)
        {
            AddMoney(character, reward.Money);
            Post(new GameDataPacket(new QuestMoneyData(reward.Money, character.Money)));
        }
        if (reward.Cultivation > character.Cultivation)
        {
            character.Cultivation = reward.Cultivation;
            _fighter!.Cultivation = (byte)reward.Cultivation;
            Post(new GameDataPacket(new QuestCultivationData(character.Id, character.Cultivation)));
            PostStatus();
        }
        if (reward.Experience > 0 || reward.Spirit > 0)
        {
            int levels = catalog.Rules.AddExperience(character, reward.Experience);
            character.Spirit = (int)Math.Min(int.MaxValue, (long)character.Spirit + reward.Spirit);
            if (reward.Experience > 0)
                Post(new GameDataPacket(new QuestRewardData(id, QuestRewardData.Type.Experience, reward.Experience), new QuestExperienceData(reward.Experience, 0)));
            if (reward.Spirit > 0)
                Post(new GameDataPacket(new QuestRewardData(id, QuestRewardData.Type.Spirit, reward.Spirit), new QuestExperienceData(0, reward.Spirit)));
            if (levels > 0)
                ShowLevelUp(character);
            PostStatus();
            TeachGenie(reward.Experience);
        }
        if (reward.Reputation != 0)
        {
            character.Reputation = (int)Math.Clamp((long)character.Reputation + reward.Reputation, 0, int.MaxValue);
            Post(new GameDataPacket(new ReputationGainedData(reward.Reputation, character.Reputation)));
        }
        foreach (QuestItem item in items.Where(TryGive))
            Post(new GameDataPacket(new QuestRewardData(id, QuestRewardData.Type.Item, item.Count, item.Template)));
    }

    /// <summary>Counts for all the quests that want this monster.</summary>
    private void CountKill(int monster)
    {
        foreach (QuestEntry entry in _quests!.Entries.Where(e => e.Info.Goal == QuestGoal.Kill && (!e.IsReady || !IsDone(e))).ToList())
        {
            // Another one may have ended the whole quest.
            if (!_quests.Entries.Contains(entry))
                continue;
            for (int i = 0; i < entry.Info.Kills.Count; i++)
            {
                QuestKill kill = entry.Info.Kills[i];
                if (kill.Monster != monster)
                    continue;
                if (entry.Kills[i] < kill.Count)
                {
                    entry.Kills[i]++;
                    _quests.Store();
                    Post(new GameDataPacket(new QuestMonsterKilledData(entry.Info.Id, monster, entry.Kills[i])));
                }
                if (kill.Drop is QuestItem drop && !Has(drop) && Random.Shared.NextDouble() < drop.Chance)
                    Give([drop with { Count = 1 }]);
            }

            if (!IsDone(entry))
                continue;
            if (!entry.Info.EndsAtNpc && !entry.Info.EndsWithChoice)
                FinishQuest(entry, 0);
            else if (!entry.IsReady)
                MakeReady(entry);
        }
    }

    /// <summary>For quests that were done without the client knowing, before it receives the list.</summary>
    private void UpdateReadyQuests()
    {
        foreach (QuestEntry entry in _quests!.Entries.Where(e => e is { Info.Goal: QuestGoal.Kill, IsReady: false } && IsDone(e)))
            entry.IsReady = true;
        _quests.Store();
    }

    /// <summary>
    /// The client needs this to offer to hand in quests of killing monsters, also when
    /// they ask for items. In quests of only collecting, it counts the items by itself.
    /// </summary>
    private void MakeReady(QuestEntry entry)
    {
        entry.IsReady = true;
        _quests!.Store();
        Post(new GameDataPacket(new QuestReadyData(entry.Info.Id)));
        if (!entry.Info.EndsAtNpc && !entry.Info.EndsWithChoice && IsDone(entry))
            FinishQuest(entry, 0);
    }

    private bool Has(QuestItem item) => _inventory!.Count(BagOf(item), item.Template) >= item.Count;

    private void Give(IEnumerable<QuestItem> items)
    {
        foreach (QuestItem item in items)
            TryGive(item);
    }

    private bool TryGive(QuestItem item)
    {
        int expires = item.Lasts == 0 ? 0 : (int)Math.Min(int.MaxValue, DateTimeOffset.UtcNow.ToUnixTimeSeconds() + item.Lasts);
        if (_inventory!.TryAdd(item.Template, item.Count, BagOf(item), expires: expires) is not List<ItemReceivedData> received)
        {
            logger.LogWarning("Character {Name} did not receive item {Item} of a quest, which has no room or is of a kind that is not supported yet",
                _character!.Name, item.Template);
            return false;
        }
        Post(new GameDataPacket([.. received.Select(r => new QuestItemReceivedData(r.Template, r.Count, r.SlotCount, r.Bag, r.Slot, r.Expires))]));
        return true;
    }

    /// <summary>As many as there are.</summary>
    private void Take(IEnumerable<QuestItem> items)
    {
        foreach (QuestItem item in items)
        {
            Bag bag = BagOf(item);
            foreach (BagItem taken in _inventory!.RemoveAll(bag, item.Template, item.Count))
                Post(new GameDataPacket(new ItemLostData(bag, (byte)taken.Slot, taken.Count, taken.Template, ItemLostReason.Dropped)));
        }
    }

    private static Bag BagOf(QuestItem item) => item.IsCommon ? Bag.Inventory : Bag.Quest;
}
