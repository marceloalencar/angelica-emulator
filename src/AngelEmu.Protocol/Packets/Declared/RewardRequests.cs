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

// Daily gifts, lotteries, events and other rewards.

public sealed record RechargeOnlineRewardRequest(int Kind, IReadOnlyList<OnlineRewardItem> Items) : DeclaredRequest(0x85);

public sealed record OnlineRewardItem(int Unknown1, int Unknown2, int Unknown3);

public sealed record ToggleOnlineRewardRequest(int Kind, bool IsOn) : DeclaredRequest(0x86);

public sealed record SignInTodayRequest() : DeclaredRequest(0x9C);

public sealed record SignInLateRequest(byte Kind, int Time) : DeclaredRequest(0x9D);

public sealed record TakeSignInRewardRequest() : DeclaredRequest(0x9E);

public sealed record SoloTowerRequest(int Operation, [Sized(SizeFormat.Rest)] IReadOnlyList<int> Arguments) : DeclaredRequest(0xB5);

public sealed record LotteryRequest(int Operation, [Sized(SizeFormat.Rest)] byte[] Arguments) : DeclaredRequest(0xC5);

public sealed record DriftBottleRequest(int Operation, byte Unknown1, int Unknown2, byte[] Text) : DeclaredRequest(0xD4);

public sealed record QuestStoryRequest(IReadOnlyList<int> Quests) : DeclaredRequest(0xDF);

public sealed record TakeFirstPaymentGiftRequest(int Kind) : DeclaredRequest(0xE5);

public sealed record SecondLotteryRequest(int Operation, byte Unknown1) : DeclaredRequest(0xEC);

public sealed record RedBookRequest(int Operation, int Unknown1, int Unknown2) : DeclaredRequest(0xEE);

public sealed record TakeSignInPrizeRequest(int Unknown1, int Unknown2) : DeclaredRequest(0x10D);

public sealed record NewPlayerActivityRequest(int Operation, int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0x10E);

public sealed record TakeActivityRewardRequest(int Kind, IReadOnlyList<int> Arguments) : DeclaredRequest(0x111);

public sealed record ReturningPlayerRequest(int Operation, int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0x115);

public sealed record CancelTreasureBlessingRequest(int Unknown1) : DeclaredRequest(0x11C);

public sealed record TakeWarTokenRewardRequest(int Level, byte Kind) : DeclaredRequest(0x120);

public sealed record BuyWarTokenItemRequest(byte Kind, int Index) : DeclaredRequest(0x121);

public sealed record TakeWeekActivityRewardRequest() : DeclaredRequest(0x122);

public sealed record TakeQuestItemRequest(int QuestId, int Unknown1) : DeclaredRequest(0x133);

public sealed record SendQuestionnaireRequest(
    int Unknown1, int Unknown2, int Unknown3, IReadOnlyList<int> Answers) : DeclaredRequest(0x140);

public sealed record TowerChallengeRequest(int Operation, byte Unknown1) : DeclaredRequest(0x144);
