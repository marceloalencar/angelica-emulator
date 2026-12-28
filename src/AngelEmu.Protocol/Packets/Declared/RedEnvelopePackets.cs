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

// Red envelopes: money that a player gives and the others divide.

public sealed record SendRedEnvelope(
    int Result, int CharacterId, int Kind, int Money, int Count, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5,
    int Unknown6, string Text) : DeclaredPacket(PacketId.SendRedEnvelope);

public sealed record GetLatestRedEnvelope(
    int CharacterId, byte Kind, int TargetId, int RequestId) : DeclaredPacket(PacketId.GetLatestRedEnvelope);

public sealed record GetLatestRedEnvelopeReply(
    int Result, int CharacterId, int TargetId, byte Kind, RedEnvelope Envelope) : DeclaredPacket(PacketId.GetLatestRedEnvelopeReply);

public sealed record RedEnvelope(
    int EnvelopeId, int SenderId, int Kind, int Money, int Count, int Unknown1, int Unknown2, int Unknown3, int Unknown4, int Unknown5,
    int Unknown6, int Unknown7, int Unknown8, int Unknown9, int Unknown10, IReadOnlyList<RedEnvelopeShare> Shares, int Unknown11,
    int Unknown12);

public sealed record RedEnvelopeShare(int CharacterId, int Money, int Time, int Unknown1);

public sealed record RedEnvelopeError(
    int Result, int CharacterId, int EnvelopeId, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.RedEnvelopeError);

public sealed record SendRedEnvelopeReply(
    int Result, int CharacterId, RedEnvelope Envelope, int RequestId) : DeclaredPacket(PacketId.SendRedEnvelopeReply);

public sealed record GrabRedEnvelope(
    int CharacterId, int EnvelopeId, int Unknown1, string CharacterName) : DeclaredPacket(PacketId.GrabRedEnvelope);

public sealed record GrabRedEnvelopeReply(
    int Result, int CharacterId, RedEnvelope Envelope, int Money, int RequestId) : DeclaredPacket(PacketId.GrabRedEnvelopeReply);

public sealed record TakeRedEnvelopeRest(
    int CharacterId, int EnvelopeId, int Unknown1, byte[] Data) : DeclaredPacket(PacketId.TakeRedEnvelopeRest);

public sealed record CancelRedEnvelope(int CharacterId, int EnvelopeId, int RequestId) : DeclaredPacket(PacketId.CancelRedEnvelope);

public sealed record CancelRedEnvelopeReply(
    int Result, int CharacterId, RedEnvelope Envelope, int RequestId) : DeclaredPacket(PacketId.CancelRedEnvelopeReply);

public sealed record TakeRedEnvelopeRestReply(
    int Result, int CharacterId, RedEnvelope Envelope, int Money, int Unknown1,
    int RequestId) : DeclaredPacket(PacketId.TakeRedEnvelopeRestReply);

public sealed record RedEnvelopeUpdate(int Result, int CharacterId, RedEnvelope Envelope) : DeclaredPacket(PacketId.RedEnvelopeUpdate);
