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

// Messages in bottles, that other players find and answer.

public sealed record GetBottlesReply(
    int Result, IReadOnlyDictionary<int, DriftBottle> Bottles, int Unknown1, IReadOnlyList<int> Unknown2,
    int RequestId) : DeclaredPacket(PacketId.GetBottlesReply);

public sealed record DriftBottle(
    int OwnerId, string OwnerName, int Time, int Unknown1, int Unknown2, int Unknown3, string Text,
    IReadOnlyList<DriftBottleAnswer> Answers, byte[] Unknown4, byte Unknown5, short Unknown6);

public sealed record DriftBottleAnswer(string CharacterName, int CharacterId, string Text);

public sealed record BottleAnnounce(
    int Result, int CharacterId, int BottleId, int Unknown1, int Unknown2, byte[] Data,
    int RequestId) : DeclaredPacket(PacketId.BottleAnnounce);
