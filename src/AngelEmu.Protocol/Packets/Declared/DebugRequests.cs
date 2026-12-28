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

// Commands of the game masters and of the developers of the game.

public sealed record DeliveryDebugRequest(ushort Command, [Sized(SizeFormat.Rest)] byte[] Argument) : DeclaredRequest(0x68);

public sealed record WorldDebugRequest([Sized(SizeFormat.Rest)] byte[] Content) : DeclaredRequest(0x69);

public sealed record FactionDebugRequest(ushort Command, [Sized(SizeFormat.Rest)] byte[] Argument) : DeclaredRequest(0xD3);

public sealed record ToggleSpawnerRequest(bool IsOn, int SpawnerId) : DeclaredRequest(0x2717);

public sealed record GetCommonValueRequest(int ValueId) : DeclaredRequest(0x2721);

public sealed record FindSpecialItemRequest(int CharacterId, int Template) : DeclaredRequest(0x2722);

public sealed record RemoveSpecialItemRequest(int CharacterId, int Template, byte Bag, byte Slot, int Count) : DeclaredRequest(0x2723);

public sealed record ToggleActivityRequest(int ActivityId, bool IsOn) : DeclaredRequest(0x2724);

public sealed record GoToServerRequest(int ServerId) : DeclaredRequest(0x2725);

public sealed record GetUniqueValueRequest(int ValueId) : DeclaredRequest(0x2726);

public sealed record DeleteDriftBottleAnswerRequest(int BottleId, int AnswerId) : DeclaredRequest(0x2727);

public sealed record EnterOnlineBattleRequest(int BattleId) : DeclaredRequest(0x2728);

public sealed record PersonalValueRequest(int Operation, int CharacterId, int ValueId, int Value) : DeclaredRequest(0x2729);

public sealed record ChangeTradeTimeRequest(int Unknown1, int Unknown2, int Unknown3) : DeclaredRequest(0x272B);
