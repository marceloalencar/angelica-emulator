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

/// <summary>What a game master can do, by the numbers that the client gives to it. There are others, for what is not supported yet.</summary>
public enum GameMasterRight : byte
{
    ShowIds = 0,
    GoToPlayer = 4,
    CallPlayer = 5,
    CountPlayers = 11,
    Kick = 100,
    Silence = 101,
    Broadcast = 104
}

/// <summary>What <see cref="BanCharacter"/> forbids.</summary>
public enum BanKind : byte
{
    Play = 100,
    Talk = 101,
    Trade = 102,
    Sell = 103
}

/// <summary>Asks for <see cref="OnlineCountReply"/>.</summary>
public sealed record OnlineCountReply(int GameMasterId, int Total, int Here) : ServerPacket(PacketId.OnlineCountReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(GameMasterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(Total);
        writer.WriteInt32(Here);
    }
}

/// <summary>To kick or silence a character or an account.</summary>
/// <param name="TargetId">The character or the account.</param>
/// <param name="Seconds">For how long.</param>
public sealed record PunishmentRequest(int TargetId, int Seconds, string Reason)
{
    public static PunishmentRequest Parse(ReadOnlySpan<byte> body)
    {
        PacketReader reader = new(body);
        reader.ReadInt32();             // Game master
        reader.ReadInt32();             // Session id
        return new PunishmentRequest(reader.ReadInt32(), reader.ReadInt32(), reader.ReadText());
    }
}

/// <param name="Id">For a character or for an account.</param>
public sealed record KickedReply(PacketId Id, int GameMasterId, int TargetId) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32(0);          // Result
        writer.WriteInt32(GameMasterId);
        writer.WriteUInt32(0);          // Session id
        writer.WriteInt32(TargetId);
    }
}

/// <param name="Id">For a character or for an account.</param>
public sealed record SilencedReply(PacketId Id, int TargetId, int Seconds) : ServerPacket(Id)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32(0);          // Result
        writer.WriteInt32(TargetId);
        writer.WriteInt32(Seconds);
    }
}

/// <summary>Nothing hurts the player's own character.</summary>
public sealed record InvincibilityData(bool IsOn) : GameData(0xAF)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(IsOn ? (byte)1 : (byte)0);
}

/// <summary>The others don't see the player's own character.</summary>
public sealed record InvisibilityData(bool IsOn) : GameData(0xB0)
{
    // It is the opposite of the other one.
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(IsOn ? (byte)0 : (byte)1);
}

/// <param name="Lasts">Zero when they stay until someone kills them.</param>
public sealed record CreateMonstersRequest(int Template, int Count, TimeSpan Lasts)
{
    public static CreateMonstersRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int template = reader.ReadInt32LittleEndian();
        // TODO: another appearance and another name.
        reader.ReadInt32LittleEndian();
        return new CreateMonstersRequest(template, reader.ReadUInt16LittleEndian(), TimeSpan.FromSeconds(reader.ReadUInt16LittleEndian()));
    }
}
