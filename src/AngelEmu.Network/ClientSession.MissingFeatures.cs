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

/// <summary>
/// What the official server tells about the features that don't exist here yet, so
/// that the client knows that there is nothing in them.
/// </summary>
internal sealed partial class ClientSession
{
    private const float PvpCooldownHours = 10;

    /// <summary>Right after the character's own data, on entering the world.</summary>
    private GameData[] DescribeArrival(int characterId)
    {
        return [
            new PvpDisabledData(characterId),
            new PvpCooldownData(TimeSpan.Zero, TimeSpan.FromHours(PvpCooldownHours)),
            .. catalog.MapFiles is MapFilesData files ? [files] : Array.Empty<GameData>(),
            new MapEndData(),
            // TODO: the NPCs that can be used from afar. The client keeps the last list until it closes, so it needs an empty one.
            new ServiceNpcsData([]),
            new MapValuesData()];
    }

    /// <summary>
    /// The rest of the reply to <see cref="GameDataRequest.AllData"/>, as a new
    /// character receives it and in the same order. None of it is necessary, so
    /// removing one from here is enough if the client does not like it.
    /// </summary>
    private GameData[] DescribeMissingFeatures(Character character)
    {
        DateTimeOffset now = DateTimeOffset.Now;
        return [
            DescribeSet(character.Id, _inventory!),
            new StoragePasswordData(false),
            new PvpModeData(serverInfo.IsPvP),
            new CooldownsData(),
            new FlexibleCooldownsData(),
            new PvpCooldownData(TimeSpan.Zero, TimeSpan.FromHours(PvpCooldownHours)),
            new CashData(accounts.GetCash(_account!.Id)),
            new DividendData(0),
            new MapEndData(),
            new DoubleExperienceLeftData(TimeSpan.FromHours(12)),
            new DoubleExperienceData(),
            new MultipleExperienceData(),
            new MultipleExperienceStateData(),
            new FactionRelationsData(),
            new ForcesData(0),
            new OnlineRewardsData(TimeSpan.FromHours(12), [.. Enumerable.Repeat(new OnlineReward(-1, 0, 0), 4)]),
            new ProfitTimeData(TimeSpan.FromHours(8)),
            new CountryData(),
            new MeridiansData(),
            new DailyGiftData(now),
            new MonsterSpiritsData(),
            new KingData(),
            new ReincarnationBookData(),
            new RealmData(),
            new LeadershipData(),
            new WorldContributionData(),
            new CardCollectionData(),
            new AstrolabeData(),
            new SoloTowerData(),
            new SavedPlacesEnergyData(),
            new SavedPlacesData(),
            new PurchaseLimitsData(),
            new SavedFightsData(),
            new QuestStorageData(),
            new HomeQuestsData(),
            new BossRushRewardsData(),
            new StoragePasswordTriesData(),
            new LotteryStorageData(),
            new LotteryPrizesData(),
            new ExtraStoragesData(),
            new WorldSpeechData(0x01),
            new WorldSpeechData(0x12),
            new RunesStateData(),
            new OwnRunesData(),
            new CaromData(),
            new BestCardsData(),
            new StoriesData(),
            new SetBonusesData(),
            new MastersData(),
            new FirstPaymentGiftData(),
            new SecondLotteryPrizesData(),
            new MoneyConvertedData(new DateTimeOffset(DateTime.SpecifyKind(character.CreatedAt, DateTimeKind.Utc))),
            new LoanData(),
            new RedBookData(),
            new RedBookChestsData(),
            new ReturnInvitationData(),
            new PetLooksData(),
            new CampData(),
            CharacterValuesData.ForNewCharacter(now),
            new ChildrenData(),
            new GrownChildrenSystemData(),
            new GrownChildrenData(),
            new ChildrenRewardsData(),
            new CashSpentData(),
            new CharacterPurchaseLimitsData(),
            new ReturnSpendingData(),
            new PortraitsData(PortraitsData.First),
            new SurpriseStorageData(),
            new WarTokenData(),
            new RelicBagData(),
            new OwnRelicsData(),
            new GreenServerTradeData(),
            new GreenServerLimitData(),
            new StorageSizeData(6, 0),
            new StorageSizeData(4, 0),
            new StorageSizeData(3, 16),
            new SurvivalScoreData(),
            new VipData(),
            new GenieEnhancementData()];
    }

    /// <returns>The answer, which is empty for the ones that the official server did not answer either, or null when the request is not known.</returns>
    private ServerPacket[]? AnswerMissingFeature(GameDataRequest request)
    {
        Character character = _character!;
        switch (request.Id)
        {
            case GameDataRequest.CheckStoragePassword:
                // TODO: storages, which may have a password.
                return Answer(new StoragePasswordAcceptedData());

            case GameDataRequest.DoubleExperience:
                return Answer(new DoubleExperienceLeftData(TimeSpan.FromHours(12)));

            case GameDataRequest.ProfitTime:
                return Answer(new ProfitTimeData(TimeSpan.FromHours(8)));

            case GameDataRequest.DailyGift:
                // TODO: asking for the gifts. What they are is not in the client.
                return Answer(new DailyGiftData(DateTimeOffset.Now));

            case GameDataRequest.Runes:
                return Answer(new RunesStateData(), new OwnRunesData());

            case GameDataRequest.Camp:
                return Answer(new CampData());

            case GameDataRequest.Titles:
                return Answer(new TitlesData(new PacketReader(request.Data).ReadInt32LittleEndian(), []));

            case GameDataRequest.ParallelWorlds:
                return Answer(new ParallelWorldsData(1, 1, 1, 0));

            case GameDataRequest.ReincarnationBook:
                return Answer(new ReincarnationBookData());

            case GameDataRequest.ClassChanges:
                return Answer(new ClassChangesData());

            case GameDataRequest.WorldValues:
                return Answer(new WorldValuesData([.. GameDataRequest.ParseList(request.Data).Select(id => (id, WorldValuesData.Find(id)))]));

            case GameDataRequest.QuestRankings:
                return Answer(new QuestRankingsData(QuestRankingsData.ParseRequest(request.Data)));

            case GameDataRequest.Cash:
                return Answer(new CashData(accounts.GetCash(_account!.Id)));

            case GameDataRequest.CashExchangeRate:
                return Answer(new CashExchangeRateData());

            case GameDataRequest.CashShopPrices:
                return Answer(new CashShopPricesData(0, 0, []));

            case GameDataRequest.DividendShopPrices:
                return Answer(new DividendShopPricesData(0, 0, []));

            case GameDataRequest.VipShopPrices:
                return Answer(new VipShopPricesData(0, 0, []));

            case GameDataRequest.SystemAuction:
                int asked = new PacketReader(request.Data).ReadInt32LittleEndian();
                return asked == GameDataRequest.SystemAuctionItems ? [new NoSystemAuctionsReply()]
                    : asked == GameDataRequest.SystemAuctionAccount ? [new NoSystemAuctionAccountReply()] : null;

            case GameDataRequest.AutoTeamGoal:
                // TODO: bring together the players with the same goal, after there are teams.
                AutoTeamGoalRequest goal = AutoTeamGoalRequest.Parse(request.Data);
                AutoTeamGoalReply reply = new(character.Id, goal.Kind, goal.IsActive, goal.Goal);
                return goal.IsActive ? [reply] : [new AutoTeamLeft(character.Id), reply];

            case GameDataRequest.CastGenieSkill:
                // TODO: the skills of the genies.
                logger.LogInformation("Character {Name} cannot use skill {Skill} of the genie yet",
                    character.Name, CastGenieSkillRequest.Parse(request.Data).SkillId);
                return [];

            // TODO: SafeZoneEnteredData, when the server knows the safe zones. Without them it could not tell when the character leaves.
            case GameDataRequest.EnterSafeZone:

            // The official server did not answer these in the recorded sessions.
            case GameDataRequest.RandomShop:
            case GameDataRequest.ForceAttack:
            case GameDataRequest.EnterPvpProtection:
            case GameDataRequest.RegionPlaces:
            case GameDataRequest.Quiz:
            case GameDataRequest.Wardrobe:
                return [];

            default:
                return null;
        }

        static ServerPacket[] Answer(params GameData[] messages) => [new GameDataPacket(messages)];
    }
}
