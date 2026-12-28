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

// Weddings, votes, masters, collections and other events of the life in the game.

public sealed record WeddingBookData(IReadOnlyList<BookedWedding> Weddings) : DeclaredData(0x121);

public sealed record BookedWedding(int StartsAt, int EndsAt, int GroomId, int BrideId, int SceneId, byte Status, bool IsSpecial);

public sealed record WeddingBookedData(int SceneId) : DeclaredData(0x122);

public sealed record GatheringCallData(byte Kind, int CallerId, int Seconds) : DeclaredData(0x131);

public sealed record GatheringCallRefusedData(byte Kind, int CharacterId) : DeclaredData(0x132);

public sealed record GatheringCallStartedData(byte Kind, int CharacterId, int Seconds) : DeclaredData(0x133);

public sealed record GatheringCallCanceledData(byte Kind, int CharacterId) : DeclaredData(0x134);

public sealed record WeddingSceneData(int GroomId, int BrideId) : DeclaredData(0x147);

public sealed record AstrolabeResultData(int Operation, int Result, [Sized(3)] IReadOnlyList<int> Arguments) : DeclaredData(0x18E);

public sealed record SoloTowerResultData(int Operation, int Result, int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x190);

public sealed record SoloTowerStateData(int Stage, bool IsOn) : DeclaredData(0x191);

public sealed record SoloTowerBuffsData(int Count, int Unknown1, [Sized("Count")] IReadOnlyList<SoloTowerBuff> Buffs) : DeclaredData(0x192);

public sealed record SoloTowerBuff(int BuffId, int Level);

public sealed record FightScoreData(int Unknown1, int Unknown2, int Unknown3, long Unknown4, long Unknown5) : DeclaredData(0x193);

public sealed record RedEnvelopeChangedData() : DeclaredData(0x1AE);

public sealed record RedEnvelopeErrorData(int Result) : DeclaredData(0x1AF);

public sealed record LotteryClosedData() : DeclaredData(0x1B3);

public sealed record HomeRecipesUnlockedData(
    int Unknown1, int Unknown2, long Unknown3, [Sized(8)] IReadOnlyList<int> Recipes, int Unknown4, int Unknown5, int Unknown6,
    int Unknown7, int Unknown8) : DeclaredData(0x1B5);

public sealed record VoteStartedData(int TargetId, int Seconds) : DeclaredData(0x1CE);

public sealed record VoteEndedData([Sized(34)] IReadOnlyList<int> Values) : DeclaredData(0x1CF);

public sealed record DriftBottleData(int Unknown1, int Unknown2, IReadOnlyList<BottleSummary> Bottles) : DeclaredData(0x1E3);

public sealed record BottleSummary(int BottleId, int Unknown1, int Unknown2);

public sealed record LiveGiftData(int Result, int Unknown1, int Unknown2) : DeclaredData(0x1E6);

public sealed record ApprenticeAskedData(int CharacterId) : DeclaredData(0x1F2);

public sealed record MasterAskedData(int CharacterId) : DeclaredData(0x1F3);

public sealed record MasterBoundData(int MasterId, int ApprenticeId) : DeclaredData(0x1F5);

public sealed record MasterEquipmentData(int Unknown1, int Unknown2) : DeclaredData(0x1F6);

public sealed record SpouseParadeBookedData(int ParadeId) : DeclaredData(0x207);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record SpouseParadesData([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x208);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record SpouseLoveTreesData([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x209);

public sealed record SecondLotteryScoreData(int Unknown1, int Unknown2, IReadOnlyList<int> Scores) : DeclaredData(0x20C);

public sealed record WardrobeCollectedData(int Result, int Template, int Unknown1) : DeclaredData(0x21F);

public sealed record WardrobeCoveredData(int Result, int Unknown1, int Unknown2) : DeclaredData(0x220);

public sealed record WardrobeDyedData(int Result, IReadOnlyList<WardrobeColor> Colors) : DeclaredData(0x221);

public sealed record WardrobeColor(int Template, int Color);

public sealed record WardrobeEquippedData([Sized(12)] IReadOnlyList<int> Values) : DeclaredData(0x222);

public sealed record IllustrationRewardData(int Result, int Unknown1, int Unknown2) : DeclaredData(0x223);

public sealed record AirportCollectedData(int Result, byte Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x224);

public sealed record AirportStrengthenedData(int Result, byte Unknown1, int Unknown2) : DeclaredData(0x225);

public sealed record IllustrationTotalRewardData(int Result, int Unknown1) : DeclaredData(0x22B);

public sealed record WardrobeEggsData(int Count, int Result, [Sized("Count")] IReadOnlyList<WardrobeEgg> Eggs) : DeclaredData(0x22C);

public sealed record WardrobeEgg(int Template, int Unknown1, int Unknown2);

/// <summary>The content, if there is one, has 7 numbers and then, after their count, records of 32 bytes.</summary>
public sealed record SavedFightData(int Slot, bool HasContent, [Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x258);

public sealed record SavedFightResultData(int Result) : DeclaredData(0x259);

public sealed record FashionEffectData(int CharacterId, int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x25D);

public sealed record PortraitAddedData(int PortraitId) : DeclaredData(0x25F);

public sealed record TeamListData(IReadOnlyList<TeamSummary> Teams) : DeclaredData(0x27F);

public sealed record TeamSummary(int LeaderId, int Unknown1);

public sealed record TowerChallengeResultData(int Result, int Unknown1) : DeclaredData(0x285);

public sealed record TowerChallengeAnswerData(int Result) : DeclaredData(0x286);

public sealed record RedBookRewardsData(int Result) : DeclaredData(0x289);
