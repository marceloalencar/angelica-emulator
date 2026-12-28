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

/// <summary>How one character holds another.</summary>
public enum CarryKind
{
    Embrace = 0,
    Affection = 1,
    Adoration = 2,

    /// <summary>On a mount with place for more than one.</summary>
    SharedMount = 3,
    Dance = 4
}

/// <summary>Someone asks the player to carry it.</summary>
public sealed record CarryRequestData(CarryKind Kind, int CharacterId) : NumbersData(0xDD, (int)Kind, CharacterId);

/// <summary>Someone offers to carry the player.</summary>
public sealed record CarryInvitationData(CarryKind Kind, int CharacterId) : NumbersData(0xDE, (int)Kind, CharacterId);

/// <summary>Answers a <see cref="CarryRequestData"/> with no. The client does not look at the last number.</summary>
public sealed record CarryRequestRefusedData(CarryKind Kind, int CharacterId) : NumbersData(0xDF, (int)Kind, CharacterId, 1);

/// <summary>Answers a <see cref="CarryInvitationData"/> with no.</summary>
public sealed record CarryInvitationRefusedData(CarryKind Kind, int CharacterId) : NumbersData(0xE0, (int)Kind, CharacterId, 1);

/// <summary>For the two characters and those who see them.</summary>
public sealed record CarryStartedData(CarryKind Kind, int CarrierId, IReadOnlyList<int> Carried) : GameData(0xE1)
{
    /// <summary>Only <see cref="CarryKind.SharedMount"/> uses more than one.</summary>
    public const int MaxCarried = 9;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian((int)Kind);
        writer.WriteInt32LittleEndian(CarrierId);
        for (int i = 0; i < MaxCarried; i++)
            writer.WriteInt32LittleEndian(i < Carried.Count ? Carried[i] : 0);
    }
}

/// <summary>Once for each character that is not in it anymore.</summary>
public sealed record CarryEndedData(int CharacterId) : NumbersData(0xE2, CharacterId);

/// <summary>For who starts to see a character that stays in some pose. It started with <see cref="EmoteData"/>.</summary>
public sealed record PoseData(int CharacterId, ushort Emote) : GameData(0x95)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteUInt16LittleEndian(Emote);
    }
}

/// <summary>An emote that two characters do together, such as a kiss.</summary>
public sealed record SharedEmoteData(int CharacterId, int OtherId, ushort Emote) : GameData(0x97)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(OtherId);
        writer.WriteUInt16LittleEndian(Emote);
    }
}
