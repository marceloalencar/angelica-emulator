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

// More commands of the game masters, and what the players send to them.

public sealed record ListOnlinePlayers(
    int GameMasterId, int RequestId, int Start, byte[] Filter) : DeclaredPacket(PacketId.ListOnlinePlayers);

public sealed record ListOnlinePlayersReply(
    int Result, int GameMasterId, int RequestId, int Next,
    IReadOnlyList<OnlinePlayer> Players) : DeclaredPacket(PacketId.ListOnlinePlayersReply);

public sealed record OnlinePlayer(int AccountId, int CharacterId, int ServerId, int Unknown1, int Status, byte Gender, string Name);

public sealed record RestartServer(int GameMasterId, int RequestId, int ServerId, int Seconds) : DeclaredPacket(PacketId.RestartServer);

public sealed record RestartServerReply(
    int Result, int GameMasterId, int RequestId, int ServerId) : DeclaredPacket(PacketId.RestartServerReply);

public sealed record TurnOffChat(int GameMasterId, int RequestId, bool IsOff) : DeclaredPacket(PacketId.TurnOffChat);

public sealed record TurnOffChatReply(int Result, int GameMasterId, int RequestId, bool IsOff) : DeclaredPacket(PacketId.TurnOffChatReply);

/// <param name="Kind">One of <see cref="BanKind"/>.</param>
public sealed record BanCharacter(
    byte Kind, int GameMasterId, int RequestId, int TargetId, int Seconds, string Reason) : DeclaredPacket(PacketId.BanCharacter);

public sealed record BanCharacterReply(int Result, byte Kind, int GameMasterId, int TargetId) : DeclaredPacket(PacketId.BanCharacterReply);

public sealed record ReportToGameMaster(
    int CharacterId, int RequestId, string Name, int MapId, string MapName, float X, float Height, float Z, byte[] Unknown1, int Unknown2,
    byte[] Unknown3, int Unknown4, byte[] Unknown5) : DeclaredPacket(PacketId.ReportToGameMaster);

public sealed record ReportToGameMasterReply(int Result, int CharacterId, int RequestId) : DeclaredPacket(PacketId.ReportToGameMasterReply);

public sealed record ComplainToGameMaster(
    int CharacterId, int RequestId, string Name, string TargetName, int MapId, string MapName, float X, float Height, float Z,
    byte[] Unknown1) : DeclaredPacket(PacketId.ComplainToGameMaster);

public sealed record ComplainToGameMasterReply(
    int Result, int CharacterId, int RequestId) : DeclaredPacket(PacketId.ComplainToGameMasterReply);

/// <summary>About the players in the client's window to ban who spends little.</summary>
public sealed record GetSpendings(
    int GameMasterId, int RequestId, IReadOnlyList<int> CharacterIds, byte Unknown1) : DeclaredPacket(PacketId.GetSpendings);

public sealed record GetSpendingsReply(
    int Result, int GameMasterId, int RequestId, IReadOnlyList<Spending> Spendings,
    byte Unknown1) : DeclaredPacket(PacketId.GetSpendingsReply);

/// <param name="CashAdded">In hundredths, like the other one.</param>
public sealed record Spending(int CharacterId, int Level, int Address, int CashAdded, int CashSpent, int AverageTimeOnline);

public sealed record SetFreeAutoLock(int GameMasterId, int RequestId, int TargetId, bool IsOn) : DeclaredPacket(PacketId.SetFreeAutoLock);

public sealed record SetFreeAutoLockReply(int Result, int GameMasterId, int RequestId) : DeclaredPacket(PacketId.SetFreeAutoLockReply);
