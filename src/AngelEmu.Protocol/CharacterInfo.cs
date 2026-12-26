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
using System.Buffers.Binary;
using System.Text;

namespace AngelEmu.Protocol;

/// <summary>
/// A character as the client describes it when creating one, and as it expects
/// it in the character list. Not every field is known, so the original bytes
/// are kept and only the known ones are changed.
/// </summary>
public sealed class CharacterInfo
{
    private const int LevelOffset = 7; // After the id, gender, race and class

    private readonly byte[] _data;
    private readonly int _statusOffset;

    public CharacterInfo(ReadOnlySpan<byte> data)
    {
        _data = data.ToArray();

        PacketReader reader = new(data);
        reader.ReadInt32();     // Id
        Gender = reader.ReadByte();
        Race = reader.ReadByte();
        Class = reader.ReadByte();
        reader.ReadInt32();     // Level
        reader.ReadInt32();     // Second level
        Name = Encoding.Unicode.GetString(reader.ReadOctets());
        Appearance = reader.ReadOctets().ToArray();
        for (uint items = reader.ReadCompactUInt(); items > 0; items--)
        {
            reader.ReadBytes(16);   // Id, position, count and maximum count
            reader.ReadOctets();    // Item data
            reader.ReadBytes(20);   // Unknown
        }
        _statusOffset = data.Length - reader.Remaining;
        reader.ReadBytes(29);   // Status, three times, position and map
    }

    public string Name { get; }
    public byte Gender { get; }
    public byte Race { get; }
    public byte Class { get; }

    /// <summary>Face, hair and body, in the client's own format.</summary>
    public byte[] Appearance { get; }

    public ReadOnlySpan<byte> Data => _data;

    /// <summary>A copy with the fields that the server decides for a new character.</summary>
    /// <param name="level">The one that it has now.</param>
    /// <param name="deletedAt">When the player asked to delete it, if they did.</param>
    public CharacterInfo AsCreated(int id, DateTimeOffset createdAt, Position position, int level = 1, DateTimeOffset? deletedAt = null)
    {
        CharacterInfo result = new(_data);
        Span<byte> data = result._data;
        BinaryPrimitives.WriteInt32BigEndian(data, id);
        BinaryPrimitives.WriteInt32BigEndian(data[LevelOffset..], level);
        BinaryPrimitives.WriteInt32BigEndian(data[(LevelOffset + 4)..], 0);

        Span<byte> status = data[_statusOffset..];
        // 1 is a normal character, and 2 one being deleted.
        status[0] = (byte)(deletedAt == null ? 1 : 2);
        BinaryPrimitives.WriteInt32BigEndian(status[1..], (int)(deletedAt?.ToUnixTimeSeconds() ?? 0));
        BinaryPrimitives.WriteInt32BigEndian(status[5..], (int)createdAt.ToUnixTimeSeconds());
        BinaryPrimitives.WriteInt32BigEndian(status[9..], 0);   // Last login
        BinaryPrimitives.WriteSingleBigEndian(status[13..], position.X);
        BinaryPrimitives.WriteSingleBigEndian(status[17..], position.Height);
        BinaryPrimitives.WriteSingleBigEndian(status[21..], position.Z);
        BinaryPrimitives.WriteInt32BigEndian(status[25..], 1);  // Map
        return result;
    }
}
