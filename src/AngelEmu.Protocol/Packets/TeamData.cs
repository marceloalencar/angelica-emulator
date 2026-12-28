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

/// <summary>Who gets what a team picks up.</summary>
public enum PickUpMode : ushort
{
    /// <summary>Someone of the team who is near.</summary>
    Random = 0,

    /// <summary>Whoever picks it up.</summary>
    Free = 1
}

public enum TeamLeaveReason : ushort
{
    Left = 0,
    Kicked = 1,
    Disbanded = 2
}

/// <summary>Someone invited the player to a team.</summary>
/// <param name="Number">The client gives it back in the answer.</param>
public sealed record TeamInvitationData(int LeaderId, int Number, PickUpMode Mode) : GameData(0x39)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(LeaderId);
        writer.WriteInt32LittleEndian(Number);
        writer.WriteUInt16LittleEndian((ushort)Mode);
    }
}

public sealed record TeamInvitationRefusedData(int CharacterId) : NumbersData(0x3A, CharacterId);

/// <summary>The player is now in the team. Also for the leader, when the first member joins.</summary>
public sealed record TeamJoinedData(int LeaderId, PickUpMode Mode) : GameData(0x3B)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(LeaderId);
        writer.WriteUInt16LittleEndian((ushort)Mode);
    }
}

/// <summary>Someone else left the player's team.</summary>
public sealed record TeamMemberLeftData(int LeaderId, int MemberId, TeamLeaveReason Reason) : GameData(0x3C)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(LeaderId);
        writer.WriteInt32LittleEndian(MemberId);
        writer.WriteUInt16LittleEndian((ushort)Reason);
    }
}

/// <summary>The player is no longer in the team.</summary>
public sealed record TeamLeftData(int LeaderId, TeamLeaveReason Reason) : GameData(0x3D)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(LeaderId);
        writer.WriteUInt16LittleEndian((ushort)Reason);
    }
}

/// <summary>Someone else joined the player's team.</summary>
public sealed record TeamMemberJoinedData(int MemberId) : NumbersData(0x3E, MemberId);

public readonly record struct TeamMember(
    int CharacterId, ushort Level, bool InCombat, byte Cultivation, long Health, int Mana, long MaxHealth, int MaxMana);

/// <summary>The state of everyone in the player's team, including the player.</summary>
public sealed record TeamMembersData(int LeaderId, IReadOnlyList<TeamMember> Members) : GameData(0x40)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte((byte)Members.Count);  // In the team
        writer.WriteByte((byte)Members.Count);  // In this message
        writer.WriteInt32LittleEndian(LeaderId);
        foreach (TeamMember member in Members)
        {
            writer.WriteInt32LittleEndian(member.CharacterId);
            writer.WriteUInt16LittleEndian(member.Level);
            writer.WriteByte(member.InCombat ? (byte)1 : (byte)0);
            writer.WriteByte(member.Cultivation);
            writer.WriteByte(0);                // Rebirths?
            writer.WriteByte(0);                // Unknown
            writer.WriteInt64LittleEndian(member.Health);
            writer.WriteInt32LittleEndian(member.Mana);
            writer.WriteInt64LittleEndian(member.MaxHealth);
            writer.WriteInt32LittleEndian(member.MaxMana);
            writer.WriteInt32LittleEndian(0);   // Force
            writer.WriteInt32LittleEndian(2);   // The time for gains, see ProfitTimeData. 0 is none, and 1 less than an hour
        }
    }
}

/// <summary>Where someone of the team is, to show it in the map. Answers <see cref="GameDataRequest.TeamPositions"/>.</summary>
/// <param name="IsInSameMap">False for who is in another map, or in another copy of the same one.</param>
public sealed record TeamMemberPositionData(int MemberId, Position Position, int Map = 1, bool IsInSameMap = true) : GameData(0x41)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(MemberId);
        writer.WritePosition(Position);
        writer.WriteInt32LittleEndian(Map);
        writer.WriteByte(IsInSameMap ? (byte)1 : (byte)0);
    }
}

/// <summary>Someone of the team picked up an item.</summary>
public sealed record TeamItemPickedUpData(int MemberId, int Template, int Count) : NumbersData(0x45, MemberId, Template, Count);

/// <summary>Someone wants to join the player's team.</summary>
public sealed record TeamJoinRequestData(int CharacterId) : NumbersData(0x94, CharacterId);

public sealed record TeamLeaderChangedData(int OldLeaderId, int LeaderId) : NumbersData(0xC7, OldLeaderId, LeaderId);

/// <summary>The leader wants to change who gets the items. Everyone else has a minute to answer.</summary>
public sealed record PickUpModeVoteData(PickUpMode Mode, PickUpMode OldMode, int LeaderId) : NumbersData(0x27D, (int)Mode, (int)OldMode, LeaderId);

/// <summary>Ends what <see cref="PickUpModeVoteData"/> started.</summary>
public sealed record PickUpModeResultData(PickUpMode Mode, bool IsAccepted) : NumbersData(0x27E, (int)Mode, IsAccepted ? 0 : 1);

/// <summary>The place of each one in the team's window, from 0 to 9.</summary>
public sealed record TeamOrderData(IReadOnlyCollection<(int MemberId, int Place)> Places) : GameData(0x27F)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Places.Count);
        foreach ((int member, int place) in Places)
        {
            writer.WriteInt32LittleEndian(member);
            writer.WriteInt32LittleEndian(place);
        }
    }
}
