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

// The homes of the players: building, factories, resources, visits, and battles between homes.

public sealed record GetHome(int CharacterId, int OwnerId, int RequestId) : DeclaredPacket(PacketId.GetHome);

public sealed record HomeAnnounceSummary(
    int Result, int OwnerId, HomeSummary Home, HomeProperty Property,
    IReadOnlyList<HomeCrop> Crops) : DeclaredPacket(PacketId.HomeAnnounceSummary);

public sealed record HomeSummary(
    string OwnerName, byte Class, byte Gender, byte Level, byte Unknown1, int OwnerId, long Unknown2, int Unknown3, int Unknown4,
    string Name, byte Unknown5, short Unknown6);

public sealed record HomeProperty(
    int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6, IReadOnlyList<HomeEquipment> Equipment,
    IReadOnlyList<int> Unknown7, IReadOnlyList<HomeRecipeAmount> Recipes, int Unknown8, int Unknown9, int Unknown10, int Unknown11,
    int Unknown12, int Unknown13, int Unknown14, int Unknown15);

public sealed record HomeEquipment(short Item);

public sealed record HomeRecipeAmount(int RecipeId, int Count);

public sealed record HomeAnnounceDetail(
    int Result, int OwnerId, HomeSummary Home, HomeProperty Property, IReadOnlyList<HomeCrop> Crops,
    IReadOnlyList<PlacedHomeItem> Items) : DeclaredPacket(PacketId.HomeAnnounceDetail);

public sealed record EquipHomeItem(int CharacterId, int RequestId, short Item) : DeclaredPacket(PacketId.EquipHomeItem);

public sealed record EndHomeEdit(
    int CharacterId, int RequestId, IReadOnlyList<HomeModule> Modules, IReadOnlyDictionary<int, byte[]> Added,
    IReadOnlyDictionary<int, byte[]> Changed, int Unknown1, IReadOnlyList<int> Removed) : DeclaredPacket(PacketId.EndHomeEdit);

public sealed record HomeModule(short Template, byte Kind, short X, short Z, short Unknown1);

public sealed record StartHomeFactory(
    int CharacterId, int RequestId, int FactoryId, int ProductId, int Count, int Unknown1) : DeclaredPacket(PacketId.StartHomeFactory);

public sealed record HomeSceneItems(
    int Result, int CharacterId, int OwnerId, int Unknown1, byte Unknown2, int Unknown3, string OwnerName,
    IReadOnlyDictionary<int, byte[]> Outside, IReadOnlyDictionary<int, byte[]> Inside) : DeclaredPacket(PacketId.HomeSceneItems);

public sealed record HomeAnnounce(
    int Result, int CharacterId, int OwnerId, HomeState Home, byte[] Data) : DeclaredPacket(PacketId.HomeAnnounce);

public sealed record HomeState(HomeContent Content, int Version);

public sealed record HomeContent(
    int OwnerId, int Level, string OwnerName, string Name, IReadOnlyList<HomeCrop> Crops, IReadOnlyList<PlacedHomeItem> Items,
    IReadOnlyList<HomeModule> Modules, IReadOnlyDictionary<int, byte[]> Outside, IReadOnlyDictionary<int, byte[]> Inside);

public sealed record HomeCrop(int Id, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5, int Unknown6);

public sealed record PlacedHomeItem(short Template, short Level, short Unknown1, short Count);

public sealed record UpgradeHomeFactory(
    int CharacterId, short Factory, int Unknown1, byte Unknown2, byte Unknown3) : DeclaredPacket(PacketId.UpgradeHomeFactory);

public sealed record ChooseHomeFactoryKind(int CharacterId, int FactoryId, byte Kind) : DeclaredPacket(PacketId.ChooseHomeFactoryKind);

public sealed record PublishHomeRecipe(
    int CharacterId, int RequestId, int RecipeId, int Price, int Unknown1) : DeclaredPacket(PacketId.PublishHomeRecipe);

public sealed record HomeRecipes(
    int Result, int CharacterId, byte Unknown1, int Unknown2,
    IReadOnlyList<HomeRecipeOwner> Recipes) : DeclaredPacket(PacketId.HomeRecipes);

public sealed record HomeRecipeOwner(int CharacterId, string Name, int Unknown1, IReadOnlyList<HomeRecipe> Recipes);

public sealed record HomeRecipe(int RecipeId, int Price, int Unknown1, int Unknown2);

public sealed record RemoveHomeRecipe(int CharacterId, int RequestId, int RecipeId) : DeclaredPacket(PacketId.RemoveHomeRecipe);

public sealed record TakeHomeRecipeMoney(int CharacterId, int RequestId, int RecipeId) : DeclaredPacket(PacketId.TakeHomeRecipeMoney);

public sealed record BuyHomeUpgrade(int CharacterId, int RequestId, byte Kind) : DeclaredPacket(PacketId.BuyHomeUpgrade);

public sealed record BuyHomeProduction(
    int CharacterId, int RequestId, int FactoryId, int Unknown1) : DeclaredPacket(PacketId.BuyHomeProduction);

public sealed record ProduceWithHomeRecipe(
    int CharacterId, int RequestId, int OwnerId, int RecipeId, int Count, int Unknown1) : DeclaredPacket(PacketId.ProduceWithHomeRecipe);

public sealed record FindHomeRecipes(int CharacterId, int RequestId, byte Kind, int Page) : DeclaredPacket(PacketId.FindHomeRecipes);

public sealed record RenameHome(int CharacterId, int RequestId, int Unknown1, string Name) : DeclaredPacket(PacketId.RenameHome);

public sealed record SetHomePrivilege(
    int CharacterId, int RequestId, int Privilege, bool IsAllowed) : DeclaredPacket(PacketId.SetHomePrivilege);

public sealed record CleanHome(
    int CharacterId, int RequestId, int OwnerId, int Unknown1, float Amount) : DeclaredPacket(PacketId.CleanHome);

public sealed record GetHomeVisitors(int CharacterId, int RequestId) : DeclaredPacket(PacketId.GetHomeVisitors);

public sealed record HomeVisitors(
    int Result, int CharacterId, int Unknown1, IReadOnlyList<HomeVisitor> Visitors) : DeclaredPacket(PacketId.HomeVisitors);

public sealed record HomeVisitor(int CharacterId, byte[] Data);

public sealed record StoreHomeResources(
    int CharacterId, int RequestId, int FactoryId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.StoreHomeResources);

public sealed record UpgradeHomeResourceFactory(
    int CharacterId, int RequestId, int FactoryId, int Unknown1) : DeclaredPacket(PacketId.UpgradeHomeResourceFactory);

public sealed record ProduceHomeResource(
    int CharacterId, int RequestId, int FactoryId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.ProduceHomeResource);

public sealed record CancelHomeResource(
    int CharacterId, int RequestId, int FactoryId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.CancelHomeResource);

public sealed record GetHomeResource(
    int CharacterId, int RequestId, int FactoryId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.GetHomeResource);

public sealed record HarvestHomeResource(
    int CharacterId, int RequestId, int FactoryId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.HarvestHomeResource);

public sealed record UpgradeHome(int CharacterId, int RequestId) : DeclaredPacket(PacketId.UpgradeHome);

public sealed record UnlockHomeMap(int CharacterId, int RequestId, int MapId) : DeclaredPacket(PacketId.UnlockHomeMap);

public sealed record EditHomeResource(
    int CharacterId, int RequestId, int Unknown1, int Unknown2, int Unknown3) : DeclaredPacket(PacketId.EditHomeResource);

public sealed record UnequipHomeItem(int CharacterId, int RequestId, short Item) : DeclaredPacket(PacketId.UnequipHomeItem);

public sealed record PraiseHome(int CharacterId, int OwnerId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.PraiseHome);

public sealed record HomeBattleMatchStarted(int Result, int CharacterId, int Unknown1) : DeclaredPacket(PacketId.HomeBattleMatchStarted);

public sealed record HomeLadderAnnounce(
    int Result, int CharacterId, int Unknown1, int Unknown2, int Unknown3, byte[] Data) : DeclaredPacket(PacketId.HomeLadderAnnounce);

public sealed record HomeBattleStarted(
    int Result, int CharacterId, int OpponentId, IReadOnlyList<int> Guards, int Unknown1) : DeclaredPacket(PacketId.HomeBattleStarted);

public sealed record HomeBattleEnded(int Result, int CharacterId, int OpponentId, long RecordId) : DeclaredPacket(PacketId.HomeBattleEnded);

public sealed record HatchHomeGuard(int CharacterId, int RequestId, int GuardId, int Unknown1) : DeclaredPacket(PacketId.HatchHomeGuard);

public sealed record ShuffleHomeGuardAttributes(
    int CharacterId, int RequestId, int GuardId, int Unknown1) : DeclaredPacket(PacketId.ShuffleHomeGuardAttributes);

public sealed record AddHomeGuardEnergy(
    int CharacterId, int RequestId, int GuardId, int Unknown1, int Unknown2, int Unknown3) : DeclaredPacket(PacketId.AddHomeGuardEnergy);

public sealed record UpgradeHomeGuard(
    int CharacterId, int RequestId, int GuardId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.UpgradeHomeGuard);

public sealed record ShowHomeGuard(int CharacterId, int RequestId, int GuardId, int Place) : DeclaredPacket(PacketId.ShowHomeGuard);

public sealed record HideHomeGuard(int CharacterId, int RequestId, int GuardId, int Place) : DeclaredPacket(PacketId.HideHomeGuard);

public sealed record AddHomeBattleTries(
    int CharacterId, int RequestId, int Count, int Unknown1) : DeclaredPacket(PacketId.AddHomeBattleTries);

public sealed record AppointHomeGuard(
    int CharacterId, int RequestId, int GuardId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.AppointHomeGuard);

public sealed record TakeHomeBattleReward(int CharacterId, int RequestId, int Unknown1) : DeclaredPacket(PacketId.TakeHomeBattleReward);

public sealed record TakeHomeScoreReward(
    int CharacterId, int RequestId, int Score, int Unknown1) : DeclaredPacket(PacketId.TakeHomeScoreReward);

public sealed record GetHomeLadder(int CharacterId, int RequestId, int Unknown1) : DeclaredPacket(PacketId.GetHomeLadder);

public sealed record HomeBattleRecords(
    int Result, int CharacterId, int Unknown1, HomeBattleHistory History) : DeclaredPacket(PacketId.HomeBattleRecords);

public sealed record HomeBattleHistory(int CharacterId, IReadOnlyList<HomeBattleRecord> Battles);

public sealed record HomeBattleRecord(
    long RecordId, int OpponentId, int Result, int Time, IReadOnlyList<HomeBattleGuard> OwnGuards,
    IReadOnlyList<HomeBattleGuard> OpponentGuards);

public sealed record HomeBattleGuard(
    byte Unknown1, byte Unknown2, int Unknown3, byte Unknown4, IReadOnlyList<HomeGuardAttribute> Attributes);

public sealed record HomeGuardAttribute(byte Kind, float Value);

public sealed record ChooseHomeBattleGuards(
    int CharacterId, int RequestId, int Unknown1, int Unknown2) : DeclaredPacket(PacketId.ChooseHomeBattleGuards);

public sealed record HomeBattleState(int Result, int CharacterId, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.HomeBattleState);

public sealed record HomeCopyOperation(
    int CharacterId, int RequestId, int Operation, int Unknown1, long Unknown2, byte[] Data) : DeclaredPacket(PacketId.HomeCopyOperation);

public sealed record HomeCopyAnnounce(
    int Result, int CharacterId, int Operation, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.HomeCopyAnnounce);

public sealed record HomeSkinChanged(int CharacterId, int RequestId, int SkinId, int Unknown1) : DeclaredPacket(PacketId.HomeSkinChanged);

public sealed record ConvertHomeResource(
    int CharacterId, int RequestId, int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredPacket(PacketId.ConvertHomeResource);

public sealed record TakeFromHomeStorage(
    int CharacterId, int RequestId, int ItemId, int Count) : DeclaredPacket(PacketId.TakeFromHomeStorage);

public sealed record GetHomeBattleRanking(int CharacterId) : DeclaredPacket(PacketId.GetHomeBattleRanking);

public sealed record GetHomeBattleRankingReply(
    int Result, int CharacterId, IReadOnlyDictionary<int, int> Scores) : DeclaredPacket(PacketId.GetHomeBattleRankingReply);
