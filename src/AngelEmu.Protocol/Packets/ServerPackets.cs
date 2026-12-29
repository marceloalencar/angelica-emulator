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

public abstract record ServerPacket(PacketId Id)
{
    /// <summary>The whole packet, with its id and length.</summary>
    public byte[] ToBytes()
    {
        PacketWriter body = new();
        WriteBody(body);

        PacketWriter packet = new();
        packet.WriteCompactUInt((uint)Id);
        packet.WriteOctets(body.Written);
        return packet.Written.ToArray();
    }

    protected abstract void WriteBody(PacketWriter writer);
}

/// <summary>What the server announces about itself in the challenge.</summary>
/// <param name="ClientSignature">Must match the client's data files.</param>
public sealed record ServerInfo(
    byte[] ClientSignature,
    bool IsPvP,
    bool MoneyBonus,
    bool DropBonus,
    bool SpiritBonus,
    double ExpMultiplier);

/// <summary>
/// First packet of a connection, in the format of version 1.8.7. The client also
/// reads it to show the server's state in the server list.
/// </summary>
/// <param name="Key">8 random bytes.</param>
public sealed record Challenge(byte[] Key, ServerInfo Server) : ServerPacket(PacketId.Challenge)
{
    private static readonly byte[] GameVersion = [0, 1, 8, 7];

    protected override void WriteBody(PacketWriter writer)
    {
        int flags = 0x50;
        if (Server.IsPvP)
            flags |= 0x80;
        if (Server.SpiritBonus)
            flags |= 0x08;
        if (Server.DropBonus)
            flags |= 0x04;
        if (Server.MoneyBonus)
            flags |= 0x02;

        writer.WriteByte(16);           // Size of the fields up to the key
        writer.WriteByte(0);            // Server load, 0 to 255
        writer.WriteUInt16(0);          // Unknown
        writer.WriteByte((byte)flags);
        writer.WriteUInt32(0);          // Unknown
        writer.WriteBytes(Key);
        writer.WriteBytes(GameVersion);
        writer.WriteByte(1);            // Authentication method: SHA-256
        writer.WriteOctets(Server.ClientSignature);
        writer.WriteByte((byte)(Server.ExpMultiplier * 10));
        writer.WriteByte(0);            // Unknown, not present in 1.5.9
    }
}

/// <param name="Key">Key for the client to server direction.</param>
public sealed record ServerKeyExchange(byte[] Key) : ServerPacket(PacketId.KeyExchange)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteOctets(Key);
        writer.WriteByte(0);            // Unknown
    }
}

/// <param name="Code">Message number in the client's configs/servererror.txt.</param>
public sealed record ErrorInfo(int Code, string Message) : ServerPacket(PacketId.ErrorInfo)
{
    public const int LoginFailed = 2;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Code);
        writer.WriteOctets(Encoding.ASCII.GetBytes(Message));
        writer.WriteByte(0x2E);         // Unknown
    }
}

/// <summary>Login completed.</summary>
public sealed record OnlineAnnounce(uint UserId) : ServerPacket(PacketId.OnlineAnnounce)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32(UserId);
        writer.WriteUInt32(0);          // Session id?
        writer.WriteInt32(0);           // Unknown from here on
        writer.WriteByte(3);
        writer.WriteInt32(0);
        writer.WriteInt32(-1);
        writer.WriteBytes(new byte[8]);
    }
}

public sealed record LastLoginInfo(uint UserId, DateTimeOffset LastLogin) : ServerPacket(PacketId.LastLoginInfo)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32(UserId);
        writer.WriteUInt32(0);          // Session id?
        writer.WriteUInt32((uint)LastLogin.ToUnixTimeSeconds());
        writer.WriteUInt32(0);          // Last login IP address
        writer.WriteUInt32(0);          // Current IP address, in reverse order
    }
}

/// <summary>Sent back as it came, or the client thinks that the connection was lost.</summary>
public sealed record KeepAlive(byte Code) : ServerPacket(PacketId.KeepAlive)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteByte(Code);
}

/// <summary>One character of the list, or its end.</summary>
public sealed record RoleListReply(uint UserId, int Slot, CharacterInfo? Character) : ServerPacket(PacketId.RoleListReply)
{
    /// <summary>Sent as the first reply, it means there are no characters.</summary>
    public static RoleListReply End(uint userId) => new(userId, -1, null);

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(0);           // Result: success
        writer.WriteInt32(Slot);
        writer.WriteUInt32(UserId);
        writer.WriteUInt32(0);          // Session id?
        writer.WriteCompactUInt(Character == null ? 0u : 1u);
        if (Character != null)
            writer.WriteBytes(Character.Data);
    }
}

/// <summary>
/// Answers a character creation. The layout was guessed from the other packets.
/// The 1.8.7 client accepts it.
/// </summary>
/// <param name="Character">Null when the creation failed.</param>
public sealed record CreateRoleReply(int Result, int CharacterId, CharacterInfo? Character) : ServerPacket(PacketId.CreateRoleReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Result);
        writer.WriteInt32(CharacterId);
        writer.WriteUInt32(0);          // Session id?
        if (Character != null)
            writer.WriteBytes(Character.Data);
        writer.WriteInt32(0);           // Unknown
    }
}

/// <summary>
/// Answers a character selection. The layout was guessed. The 1.8.7 client accepts it.
/// </summary>
/// <param name="Rights">Of a game master. The client only offers the commands that they allow, besides the ones that every game master has.</param>
public sealed record SelectRoleReply(int Result, IReadOnlyList<GameMasterRight>? Rights = null) : ServerPacket(PacketId.SelectRoleReply)
{
    // The client has a message for each of these.
    public const int AccountBanned = 24;
    public const int CharacterBanned = 38;

    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32(Result);
        writer.WriteOctets([.. (Rights ?? []).Select(r => (byte)r)]);
    }
}
