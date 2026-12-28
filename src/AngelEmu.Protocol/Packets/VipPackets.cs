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

/// <summary>A place that the character may go back to at any moment.</summary>
public sealed record Portal(int Id, string Name, Position Position)
{
    /// <summary>In UTF-16, with zeros after it.</summary>
    internal const int NameSize = 32;

    internal static void WriteName(PacketWriter writer, string name)
    {
        byte[] bytes = new byte[NameSize];
        Encoding.Unicode.GetBytes(name.AsSpan(0, Math.Min(name.Length, NameSize / 2)), bytes);
        writer.WriteBytes(bytes);
    }

    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Id);
        writer.WriteInt32LittleEndian(1); // Map
        writer.WritePosition(Position);
        WriteName(writer, Name);
    }
}

public enum PortalOperation
{
    /// <summary>Makes one where the character is.</summary>
    Add = 0,
    Remove = 1,
    Use = 2,
    Rename = 3
}

/// <param name="Id">0 when it is a new one.</param>
/// <param name="Name">Empty when it does not change.</param>
public sealed record PortalRequest(PortalOperation Operation, int Id, string Name)
{
    public static PortalRequest Parse(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        PortalOperation operation = (PortalOperation)reader.ReadInt32LittleEndian();
        int id = 0;
        if (operation == PortalOperation.Add)
            reader.ReadBytes(12);       // Position, which the server knows
        else
            id = reader.ReadInt32LittleEndian();
        string name = operation is PortalOperation.Add or PortalOperation.Rename
            ? Encoding.Unicode.GetString(reader.ReadBytes(Portal.NameSize)).Split('\0')[0] : "";
        return new PortalRequest(operation, id, name);
    }
}

public sealed record PortalAddedData(Portal Portal) : GameData(0x1A0)
{
    protected override void WriteBody(PacketWriter writer) => Portal.WriteTo(writer);
}

public sealed record PortalRemovedData(int PortalId) : NumbersData(0x1A1, PortalId);

public sealed record PortalRenamedData(int PortalId, string Name) : GameData(0x1A2)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(PortalId);
        Portal.WriteName(writer, Name);
    }
}

/// <summary>The points that the portals spend, one each time.</summary>
/// <param name="ShowsGain">The client says how many there are more than before.</param>
public sealed record SkyPointsData(int Points, bool ShowsGain = false) : GameData(0x1A3)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteByte(ShowsGain ? (byte)0 : (byte)1);
        writer.WriteInt32LittleEndian(Points);
    }
}

public sealed record PortalsData(IReadOnlyCollection<Portal> Portals) : GameData(0x1A4)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(Portals.Count);
        foreach (Portal portal in Portals)
            portal.WriteTo(writer);
    }
}

/// <summary>Makes the client offer to come back to life with cash.</summary>
/// <param name="Price">In hundredths, as <paramref name="Cash"/>.</param>
public sealed record CashRevivalData(int Price, int Cash) : NumbersData(0x1AA, Price, Cash);

/// <summary>Where an enemy is.</summary>
public sealed record EnemyPlaceData(int CharacterId, Position Position) : GameData(0x1A9)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(CharacterId);
        writer.WriteInt32LittleEndian(1); // Map
        writer.WritePosition(Position);
    }
}

/// <summary>Another player offers to revive the player's own character, which is dead.</summary>
/// <param name="LostExperience">Any number from zero lets the player accept it.</param>
public sealed record RevivalOfferData(float LostExperience) : GameData(0xC5)
{
    protected override void WriteBody(PacketWriter writer) => writer.WriteSingleLittleEndian(LostExperience);
}

/// <param name="IsLocked">It was already searched for. The client only removes the others by itself.</param>
/// <param name="AddedAt">In Unix time.</param>
public sealed record Enemy(int CharacterId, string Name, byte Class, bool IsLocked, int AddedAt)
{
    internal void WriteTo(PacketWriter writer)
    {
        writer.WriteInt32(CharacterId);
        writer.WriteByte(Class);
        writer.WriteByte(IsLocked ? (byte)1 : (byte)0);
        writer.WriteInt32(AddedAt);
        writer.WriteOctets(Encoding.Unicode.GetBytes(Name));
        writer.WriteBytes(new byte[16]); // Reserved
    }
}

public sealed record EnemiesReply(int CharacterId, IReadOnlyCollection<(Enemy Enemy, bool IsOnline)> Enemies) : ServerPacket(PacketId.GetEnemyListReply)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteUInt32(0);          // Result
        writer.WriteInt32(CharacterId);
        writer.WriteCompactUInt((uint)Enemies.Count);
        foreach ((Enemy enemy, _) in Enemies)
            enemy.WriteTo(writer);
        writer.WriteOctets([.. Enemies.Select(e => e.IsOnline ? (byte)1 : (byte)0)]);
        writer.WriteUInt32(0);          // Session id
    }
}

public enum EnemyResult
{
    Success = 0,
    IsFriend = 1,
    NotOnline = 2,

    /// <summary>All of them are locked.</summary>
    ListIsFull = 3,
    Failed = 4
}

public enum EnemyOperation : byte
{
    Add = 0,
    Remove = 1,
    Lock = 2
}

public sealed record EnemyChangedReply(EnemyResult Result, EnemyOperation Operation, int CharacterId, Enemy Enemy) : ServerPacket(PacketId.EnemyChanged)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32((int)Result);
        writer.WriteByte((byte)Operation);
        writer.WriteInt32(CharacterId);
        Enemy.WriteTo(writer);
        writer.WriteUInt32(0);          // Session id
    }
}
