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

// Travels, instances and the state of the world.

public sealed record TravelStartedData(int CharacterId, byte Vehicle) : DeclaredData(0xAC);

public sealed record OwnTravelStartedData(byte Vehicle, [Sized(5)] IReadOnlyList<int> Values) : DeclaredData(0xAD);

public sealed record TravelEndedData(int CharacterId, byte Vehicle) : DeclaredData(0xAE);

public sealed record TeleportPointActivatedData(ushort Place) : DeclaredData(0xB3);

public sealed record InstanceLeftData(int InstanceId, byte Reason, int Seconds) : DeclaredData(0xC8);

public sealed record BindStartedData([Sized(11)] IReadOnlyList<int> Values) : DeclaredData(0xE1);

public sealed record BoundData(int CharacterId, ushort Unknown1) : DeclaredData(0xFE);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record CommonValueChangedData([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x10A);

public sealed record PublicQuestData(
    int QuestId, int StageId, int StageStart, int OwnContribution, int WorldContribution) : DeclaredData(0x11C);

/// <summary>The client accepts any size, and how the content is divided was not found.</summary>
public sealed record PublicQuestRankingData([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredData(0x11D);

public sealed record OnlineRewardToggledData(int Kind, bool IsOn) : DeclaredData(0x14A);

public sealed record ProfitTimeStateData(bool IsOn) : DeclaredData(0x159);

public sealed record PlantGatheredData(int CharacterId, int ObjectId, int Template) : DeclaredData(0x17E);

/// <summary>There are width times height rooms.</summary>
public sealed record RandomMapData(
    int MapId, int Width, int Height, [Sized(SizeFormat.Rest)] IReadOnlyList<int> Rooms) : DeclaredData(0x185);

public sealed record NpcLookData(int NpcId, int Template) : DeclaredData(0x187);

public sealed record ScreenEffectData(int Kind, int State, int Unknown1) : DeclaredData(0x188);

public sealed record InstanceReturnData(int InstanceId, int Seconds) : DeclaredData(0x18B);

public sealed record PrayDistanceData(float Distance) : DeclaredData(0x18C);

public sealed record LoadStatusData(byte Status, ushort Unknown1, byte Unknown2) : DeclaredData(0x1D2);

public sealed record InstanceStageData(
    int InstanceId, byte Stage, [Sized(SizeFormat.Byte)] IReadOnlyList<InstanceGoal> Goals) : DeclaredData(0x1D4);

public sealed record InstanceGoal(byte Unknown1, byte Unknown2, int Unknown3);

public sealed record ParkRankingData(int Kind, IReadOnlyList<RankedFour> Entries) : DeclaredData(0x1D6);

public sealed record RankedFour(int CharacterId, int Unknown1, int Unknown2, int Unknown3);

public sealed record PartyData(int Unknown1, int Unknown2, int Unknown3, int Unknown4, IReadOnlyList<int> Values) : DeclaredData(0x1D7);

public sealed record RoundRankingData(int Kind, IReadOnlyList<RankedRound> Entries) : DeclaredData(0x1D9);

public sealed record RankedRound(int CharacterId, int Unknown1, int Unknown2, int Unknown3);

public sealed record RegionAnnounceData(int Kind, int Value) : DeclaredData(0x1E8);

public sealed record QuizData(int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5) : DeclaredData(0x203);

public sealed record DartFilterData(int Unknown1, int Unknown2, int Unknown3, int Unknown4) : DeclaredData(0x20F);

public sealed record DartMinePositionData(int MineId, Position Position) : DeclaredData(0x210);

public sealed record DartMineGoneData(
    [Sized(9)] IReadOnlyList<int> Values, byte Unknown1, int FirstCount, int SecondCount, [Sized("FirstCount")] IReadOnlyList<int> First,
    [Sized("SecondCount")] IReadOnlyList<int> Second) : DeclaredData(0x211);

public sealed record RedBookChestData(int Unknown1, int Unknown2, int Unknown3) : DeclaredData(0x214);

public sealed record RecallData([Sized(4)] IReadOnlyList<int> Values) : DeclaredData(0x216);

public sealed record NorthWorldData(bool IsOn) : DeclaredData(0x218);

public sealed record CommonValuesChangedData(int ValueId, int Value, int Unknown1) : DeclaredData(0x249);

public sealed record LanternEventData(int EventId, byte State) : DeclaredData(0x251);
