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

// Territories, countries, arenas, leagues and the other battles.

public sealed record FactionTradeStartedData() : DeclaredData(0x9A);

public sealed record FactionTradeEndedData() : DeclaredData(0x9B);

public sealed record BattleEnteredData(int Role, int BattleId, int EndsAt) : DeclaredData(0xF3);

public sealed record WarMachineLeaderData(int MachineId, int LeaderId) : DeclaredData(0xF4);

public sealed record BattleResultData(int Result) : DeclaredData(0xF5);

public sealed record BattleScoreData(int DefenderScore, int DefenderMaximum, int AttackerScore, int AttackerMaximum) : DeclaredData(0xF6);

public sealed record FactionContributionData(int Consumable, int Total, int Accumulated) : DeclaredData(0x129);

public sealed record FactionBaseData(
    int FactionId, int Level, int Experience, int ExperienceToday, int ExperienceTime, int TechnologyPoints,
    [Sized(5)] IReadOnlyList<int> Technologies, [Sized(8)] IReadOnlyList<int> Materials, IReadOnlyList<FactionBuilding> Buildings,
    int Unknown1) : DeclaredData(0x12A);

public sealed record FactionBuilding(int Template, int FinishesAt);

public sealed record FactionBaseEnteredData(int Role, int FactionId, int EndsAt) : DeclaredData(0x12B);

public sealed record DamageRankingData(
    int Time, byte Count, byte Unknown1, [Sized("Count")] IReadOnlyList<DamageRank> Entries) : DeclaredData(0x138);

public sealed record DamageRank(int CharacterId, byte Level, int Value);

public sealed record CountryBattleEnteredData(
    int Role, int BattleId, int EndsAt, int AttackerCountry, int DefenderCountry) : DeclaredData(0x14F);

public sealed record CountryBattleResultData(int Result) : DeclaredData(0x150);

public sealed record CountryBattleScoreData(
    int AttackerScore, int AttackerMaximum, int DefenderScore, int DefenderMaximum) : DeclaredData(0x151);

public sealed record CountryBattleRevivalsData(int RevivalsLeft) : DeclaredData(0x152);

public sealed record FlagCarrierData(int CharacterId, Position Position, bool IsAttacker) : DeclaredData(0x153);

public sealed record OwnFlagData(bool IsCarrier) : DeclaredData(0x154);

public sealed record CountryBattlePersonalScoreData(
    int CombatTime, int AttendTime, int Kills, int Deaths, int CountryKills, int CountryDeaths) : DeclaredData(0x155);

public sealed record FlagMessageData(int CharacterId, byte Message) : DeclaredData(0x156);

public sealed record CountryBattleCountData(int Attackers, int Defenders) : DeclaredData(0x158);

public sealed record StrongholdsData(IReadOnlyList<int> States) : DeclaredData(0x167);

public sealed record ChariotBattleEnteredData(int Role, int BattleId, int EndsAt) : DeclaredData(0x177);

public sealed record ChariotBattleScoreData(int Kills, int Deaths, int Score, int MultipleKills) : DeclaredData(0x178);

public sealed record ChariotData(int ChariotId, int Energy) : DeclaredData(0x179);

public sealed record ChariotsData(
    int OwnCount, int EnemyCount, [Sized("OwnCount")] IReadOnlyList<ChariotCount> Own,
    [Sized("EnemyCount")] IReadOnlyList<ChariotCount> Enemies) : DeclaredData(0x180);

public sealed record ChariotCount(int ChariotId, int Count);

public sealed record CountryBattleShowData(
    IReadOnlyList<LiveBattleFighter> Attackers, IReadOnlyList<LiveBattleDeath> AttackerDeaths, IReadOnlyList<LiveBattleFighter> Defenders,
    IReadOnlyList<LiveBattleDeath> DefenderDeaths) : DeclaredData(0x181);

public sealed record LiveBattleFighter(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6);

public sealed record LiveBattleDeath(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5);

public sealed record FactionPvpMaskData(int FactionId, byte Mask) : DeclaredData(0x183);

public sealed record LeaguePointsData(int AttackerPoints, int DefenderPoints) : DeclaredData(0x194);

public sealed record LeaguePlayersData(int Attackers, int Defenders) : DeclaredData(0x195);

public sealed record LeagueResultData(int Result) : DeclaredData(0x196);

public sealed record LeagueResourceTowersData(IReadOnlyList<LeagueTower> Towers) : DeclaredData(0x197);

public sealed record LeagueTower(int TowerId, int Unknown1, int State, int Time);

public sealed record LeagueSwitchTowersData(IReadOnlyList<LeagueTower> Towers) : DeclaredData(0x198);

public sealed record LeagueTeleportsData(IReadOnlyList<LeagueTower> Places) : DeclaredData(0x199);

public sealed record LeagueResourcePointData(int PointId, int State) : DeclaredData(0x19A);

public sealed record LeagueSideData(int AttackerId, int DefenderId) : DeclaredData(0x19B);

public sealed record LeagueStartTimeData(int Time) : DeclaredData(0x19C);

public sealed record LeagueKillsData(int Unknown1, int Unknown2) : DeclaredData(0x19D);

public sealed record LeagueClosingData(int Unknown1, int Unknown2) : DeclaredData(0x19E);

public sealed record LeaguePositionsData(IReadOnlyList<LeaguePosition> Players) : DeclaredData(0x19F);

public sealed record LeaguePosition(int CharacterId, Position Position);

public sealed record ArenaInvitationData(int CharacterId, int TeamType) : DeclaredData(0x1B9);

public sealed record ArenaSidesData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, ArenaSide First, ArenaSide Second) : DeclaredData(0x1BA);

public sealed record ArenaSide([Sized(9)] IReadOnlyList<int> Values);

public sealed record ArenaGroundData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int FirstCount, int SecondCount,
    [Sized("FirstCount")] IReadOnlyList<int> First, [Sized("SecondCount")] IReadOnlyList<int> Second) : DeclaredData(0x1BB);

public sealed record ArenaResultData(
    int Result, long Unknown1, long Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, int Unknown7, int Unknown8,
    int FirstCount, int SecondCount, ArenaSide First, ArenaSide Second, [Sized("FirstCount")] IReadOnlyList<ArenaFighter> FirstFighters,
    [Sized("SecondCount")] IReadOnlyList<ArenaFighter> SecondFighters) : DeclaredData(0x1BE);

public sealed record ArenaFighter(int CharacterId, [Sized(16)] IReadOnlyList<int> Values);

public sealed record ArenaPersonalMatchesData(IReadOnlyList<ArenaPersonalMatch> Matches) : DeclaredData(0x1C1);

public sealed record ArenaPersonalMatch(int Unknown1, int Unknown2, int Unknown3);

public sealed record FieldBattleMaskData(int CharacterId, int Mask) : DeclaredData(0x1D0);

public sealed record FactionTeamCountData(byte Unknown1, byte Unknown2, byte Unknown3) : DeclaredData(0x1D3);

public sealed record FactionStorageItemData(byte Unknown1, byte Slot, byte[] Content) : DeclaredData(0x1D5);

public sealed record FactionFarmData(int Unknown1, ushort Unknown2, IReadOnlyList<FactionFarmPlot> Plots) : DeclaredData(0x1DA);

public sealed record FactionFarmPlot(int Template, int Time);

public sealed record FactionPetData(int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1DB);

public sealed record FactionDropsData(
    int Unknown1, int Unknown2, [Sized(SizeFormat.Byte)] IReadOnlyList<FactionDrop> Items) : DeclaredData(0x1DE);

public sealed record FactionDrop(int Template, ushort Count);

public sealed record CrossBattleSidesData(int BattleId, CrossBattleSide First, CrossBattleSide Second) : DeclaredData(0x1DF);

public sealed record CrossBattleSide(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, byte[] Name,
    IReadOnlyList<CrossBattleFighter> Fighters);

public sealed record CrossBattleFighter(int Unknown1, int Unknown2, int Unknown3);

public sealed record FactionPetActionData(byte Action) : DeclaredData(0x1E1);

public sealed record FactionBaseKickData(ushort Seconds) : DeclaredData(0x1E2);

public sealed record FactionBaseEnterData(byte Result) : DeclaredData(0x1E4);

public sealed record CrossBattleEnteredData(
    int Unknown1, int Unknown2, byte[] FirstName, int Unknown3, int Unknown4, byte[] SecondName) : DeclaredData(0x1E5);

public sealed record TeamLeagueSidesData(
    int Unknown1, int Unknown2, long FirstTeamId, long SecondTeamId, [Sized(32)] byte[] FirstName,
    [Sized(32)] byte[] SecondName) : DeclaredData(0x1EB);

public sealed record TeamLeagueShoutData(int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x1EC);

public sealed record TeamLeagueGroundData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, long Unknown5, long Unknown6, int Unknown7, int FirstCount, int SecondCount,
    int TowerCount, [Sized("FirstCount")] IReadOnlyList<int> First, [Sized("SecondCount")] IReadOnlyList<int> Second,
    [Sized("TowerCount")] IReadOnlyList<TeamLeagueTower> Towers) : DeclaredData(0x1ED);

public sealed record TeamLeagueTower(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5);

public sealed record TeamLeagueResultData(int Result) : DeclaredData(0x1EE);

public sealed record TeamLeaguePositionsData(
    int Count, int Unknown1, [Sized("Count")] IReadOnlyList<LeaguePosition> Players) : DeclaredData(0x1EF);

public sealed record CampLevelUpData(byte Camp, byte Level) : DeclaredData(0x219);

public sealed record TeamLeagueNoticeData(int Unknown1, int Unknown2) : DeclaredData(0x22D);

public sealed record CrossMatchData(int Unknown1, int Unknown2, IReadOnlyList<int> Values) : DeclaredData(0x22F);

public sealed record CrossMatchReadyData(int Unknown1, int Unknown2) : DeclaredData(0x230);

public sealed record SurvivalPlacesData(IReadOnlyList<SurvivalPlace> Players) : DeclaredData(0x231);

public sealed record SurvivalPlace(int CharacterId, float X, float Z);

public sealed record SurvivalBattleData(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x232);

public sealed record SurvivalPoisonRingData([Sized(9)] IReadOnlyList<int> Values) : DeclaredData(0x233);

public sealed record SurvivalPartnerPositionData(int CharacterId, Position Position) : DeclaredData(0x234);

public sealed record SurvivalDisabledData(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x235);

public sealed record SurvivalRankingData(int Unknown1, int Unknown2, IReadOnlyList<SurvivalTeam> Teams) : DeclaredData(0x236);

public sealed record SurvivalTeam(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5);

public sealed record SurvivalEquipmentData(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6) : DeclaredData(0x237);

public sealed record FactionRecordsData(int Unknown1, int Unknown2, IReadOnlyList<FactionRecordEntry> Records) : DeclaredData(0x252);

public sealed record FactionRecordEntry(int Unknown1, int Unknown2, int Unknown3);

public sealed record SharedLeagueSidesData(int FirstTeamId, int SecondTeamId) : DeclaredData(0x253);

public sealed record BattleOperationData(int Operation, int Result, int Unknown1) : DeclaredData(0x260);

public sealed record ArenaKillsData(
    ushort Unknown1, ushort Unknown2, ushort Unknown3, ushort Unknown4, ushort FirstCount, ushort SecondCount,
    [Sized("FirstCount")] IReadOnlyList<long> First, [Sized("SecondCount")] IReadOnlyList<long> Second) : DeclaredData(0x261);

public sealed record PeakFightersData(
    long FirstTeamId, int Unknown1, int FirstCount, long SecondTeamId, int Unknown2, int SecondCount,
    [Sized("FirstCount")] IReadOnlyList<PeakFighter> First, [Sized("SecondCount")] IReadOnlyList<PeakFighter> Second) : DeclaredData(0x262);

public sealed record PeakFighter(int CharacterId, int Unknown1, int Unknown2, ushort Unknown3, ushort Unknown4, int Unknown5);

public sealed record TournamentStartData(int FirstId, int SecondId) : DeclaredData(0x275);

public sealed record TournamentRatioData(int Unknown1, ushort Unknown2) : DeclaredData(0x276);

public sealed record TournamentStateData(int State, int Unknown1) : DeclaredData(0x277);

public sealed record TournamentEndData(byte Result) : DeclaredData(0x278);
