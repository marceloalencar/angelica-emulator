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
using System.Text;

namespace AngelEmu.Protocol.Packets;

/// <summary>What the client shows when something about a faction does not work.</summary>
public enum FactionResult
{
    Success = 0,

    /// <summary>The members on line, in the answer with the members.</summary>
    OnlineOnly = 1,
    AlreadyMember = 104,
    NameTaken = 105,
    NotAllowed = 107,
    InvalidName = 108,
    Full = 109,
    OtherIsMember = 110,
    Refused = 112,
    NotMember = 115,
    ConditionsNotMet = 116,
    NotOnline = 118,

    /// <summary>It left another one a short time ago.</summary>
    LeftRecently = 162
}

/// <summary>The operations of <see cref="FactionRequest"/> and of the NPCs.</summary>
public static class FactionOperation
{
    public const int Create = 1;
    public const int SetNotice = 2;
    public const int Expel = 4;
    public const int Appoint = 5;
    public const int PassLeadership = 6;
    public const int Resign = 7;
    public const int Leave = 8;
    public const int Dismiss = 10;
    public const int Upgrade = 11;
    public const int Members = 13;
    public const int SetTitle = 14;
    public const int Relations = 21;
}

/// <summary>Something that happened in a faction. Every member receives it.</summary>
/// <param name="CharacterId">Who receives it.</param>
public abstract record FactionReply(PacketId Id, FactionResult Result, int CharacterId) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        WriteContent(writer);
    }

    protected virtual void WriteContent(PacketWriter writer)
    {
    }
}

/// <summary>Shows an error.</summary>
public sealed record FactionErrorReply(FactionResult Result, int CharacterId) : ServerPacket(PacketId.FactionReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteInt32(0);           // Not used by the client
        writer.WriteInt32(CharacterId);
        writer.WriteInt32(0);
        writer.WriteUInt32(0);          // Session id
    }
}

public sealed record FactionCreatedReply(FactionResult Result, int CharacterId, int FactionId, string Name) : ServerPacket(PacketId.FactionCreated)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteInt32(FactionId);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteByte(0);            // Force
    }
}

/// <param name="LastSeen">Null when it is not known.</param>
public sealed record FactionMemberInfo(
    int CharacterId, string Name, byte Level, byte Class, byte Role, byte Gender, string Title, int Reputation, DateTimeOffset? LastSeen, bool IsOnline)
{
    internal void Write(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Level);
        writer.WriteByte(Class);
        writer.WriteByte(Role);
        writer.WriteUInt16((ushort)((LastSeen?.ToUnixTimeSeconds() ?? 0) / 86400));
        writer.WriteByte(IsOnline ? (byte)1 : (byte)0);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteOctets(Encoding.Unicode.GetBytes(Title));
        writer.WriteInt32(0);           // Contribution
        writer.WriteByte(0);            // Will be expelled
        writer.WriteInt32(0);           // How long until then
        writer.WriteInt32(Reputation);
        writer.WriteByte(0);            // Times that it was born again
        writer.WriteByte(Gender);
        writer.WriteInt32(0);           // Unknown
        writer.WriteInt32(0);           // Unknown
    }
}

/// <summary>Answers <see cref="FactionOperation.Members"/>.</summary>
/// <param name="Result">With <see cref="FactionResult.OnlineOnly"/> the client only looks at who is on line.</param>
public sealed record FactionMembersReply(FactionResult Result, int CharacterId, string Notice, IReadOnlyCollection<FactionMemberInfo> Members)
    : FactionReply(PacketId.FactionMembers, Result, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteOctets(Encoding.Unicode.GetBytes(Notice));
        writer.WriteCompactUInt(Result == FactionResult.Success ? (uint)Members.Count : 0);
        if (Result == FactionResult.Success)
        {
            foreach (FactionMemberInfo member in Members)
                member.Write(writer);
        }
        writer.WriteCompactUInt((uint)Members.Count(m => m.IsOnline));
        foreach (FactionMemberInfo member in Members.Where(m => m.IsOnline))
            writer.WriteInt32(member.CharacterId);
    }
}

/// <summary>Answers a request for the members on line.</summary>
public sealed record FactionOnlineReply(IReadOnlyCollection<int> Members) : ServerPacket(PacketId.FactionOnline)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteCompactUInt((uint)Members.Count);
        foreach (int member in Members)
            writer.WriteInt32(member);
        writer.WriteUInt32(0);          // Session id
    }
}

/// <param name="InvitedBy">0 when the invitation was refused.</param>
public sealed record FactionJoinedReply(FactionResult Result, int CharacterId, FactionMemberInfo Member, int InvitedBy, int FactionId)
    : FactionReply(PacketId.FactionJoined, Result, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(Member.CharacterId);
        writer.WriteInt32(InvitedBy);
        writer.WriteInt32(FactionId);
        writer.WriteInt32(Member.Level);
        writer.WriteByte(Member.Class);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Member.Name));
        writer.WriteInt32(Member.Reputation);
        writer.WriteByte(0);            // Times that it was born again
        writer.WriteByte(Member.Gender);
        writer.WriteByte(0);            // Unknown
    }
}

public sealed record FactionExpelledReply(int CharacterId, int MemberId, int ExpelledBy) : FactionReply(PacketId.FactionExpelled, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(MemberId);
        writer.WriteInt32(ExpelledBy);
    }
}

public sealed record FactionNoticeReply(int CharacterId, int ChangedBy, string Notice) : FactionReply(PacketId.FactionNotice, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(ChangedBy);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Notice));
    }
}

public sealed record FactionMasterReply(int CharacterId, int NewMaster) : FactionReply(PacketId.FactionMaster, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer) => writer.WriteInt32(NewMaster);
}

public sealed record FactionAppointedReply(int CharacterId, int MemberId, byte Role, int AppointedBy) : FactionReply(PacketId.FactionAppointed, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(MemberId);
        writer.WriteByte(Role);
        writer.WriteInt32(AppointedBy);
    }
}

/// <param name="Role">The one that it had.</param>
public sealed record FactionResignedReply(int CharacterId, int MemberId, byte Role) : FactionReply(PacketId.FactionResigned, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(MemberId);
        writer.WriteByte(Role);
    }
}

public sealed record FactionLeftReply(int CharacterId, int MemberId, byte Role) : FactionReply(PacketId.FactionLeft, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(MemberId);
        writer.WriteByte(Role);
    }
}

public sealed record FactionUpgradedReply(int CharacterId) : FactionReply(PacketId.FactionUpgraded, 0, CharacterId);

public sealed record FactionDismissedReply(int CharacterId) : FactionReply(PacketId.FactionDismissed, 0, CharacterId);

public sealed record FactionTitleReply(int CharacterId, int MemberId, string Title, int ChangedBy) : FactionReply(PacketId.FactionTitle, 0, CharacterId)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(MemberId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Title));
        writer.WriteInt32(ChangedBy);
    }
}

/// <summary>Friends and enemies of the faction.</summary>
public sealed record NoFactionRelationsReply() : ServerPacket(PacketId.FactionRelations)
{
    protected override void WriteBody(PacketWriter writer)
    {
        // TODO: alliances. How long they last is not in the client.
        writer.WriteInt32(0);           // Result
        writer.WriteCompactUInt(0);   // Friends
        writer.WriteCompactUInt(0);   // Enemies
        writer.WriteCompactUInt(0);   // Requests
        writer.WriteUInt32(0);          // Session id
    }
}

/// <summary>The player wants another one in its faction.</summary>
public sealed record FactionInvitation(int FactionId, int CharacterId)
{
    public static FactionInvitation Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadInt32();             // Who invites
        reader.ReadInt32();             // Always 0
        return new FactionInvitation(reader.ReadInt32(), reader.ReadInt32());
    }
}

public sealed record FactionQuestion(int Number, int AskingId, string AskingName, int FactionId, string FactionName) : Question(PacketId.FactionQuestion, Number)
{
    protected override void WriteContent(PacketWriter writer)
    {
        writer.WriteInt32(AskingId);
        writer.WriteInt32(0);           // Not used by the client
        writer.WriteInt32(FactionId);
        writer.WriteOctets(Encoding.Unicode.GetBytes(FactionName));
        writer.WriteOctets(Encoding.Unicode.GetBytes(AskingName));
    }
}

/// <summary>Something said to the faction. It is the same in both directions.</summary>
public sealed record FactionChat(byte Channel, byte Emotion, int CharacterId, byte[] Text, byte[] Data, int Level) : ServerPacket(PacketId.FactionChat)
{
    public static FactionChat Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        return new FactionChat(reader.ReadByte(), reader.ReadByte(), reader.ReadInt32(), reader.ReadOctets().ToArray(), reader.ReadOctets().ToArray(), reader.ReadInt32());
    }

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(Channel);
        writer.WriteByte(Emotion);
        writer.WriteInt32(CharacterId);
        writer.WriteOctets(Text);
        writer.WriteOctets(Data);
        writer.WriteInt32(Level);
    }
}

/// <summary>The faction of a character, for who sees it.</summary>
/// <param name="FactionId">0 for none.</param>
public sealed record CharacterFactionData(int CharacterId, int FactionId, byte Role) : GameData(0x99)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(FactionId);
        writer.WriteByte(Role);
        writer.WriteBytes(new byte[8]); // Unknown
    }
}
