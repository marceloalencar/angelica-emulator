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
using AngelEmu.Network;
using AngelEmu.Protocol;

namespace AngelEmu.Server;

/// <param name="Experience">Before any bonus, like the spirit.</param>
public sealed record Monster(int Level, int Health, int Experience, int Spirit);

/// <summary>
/// The client's elements.data, where most of the game's numbers are. Since 1.8.7
/// it is a sequence of tables, each with the number of records, their ids and
/// compressed sizes, the total size and the records. Numbers are little endian.
/// </summary>
public sealed class ClientElements
{
    private const int MaxRecords = 60_000;

    // The tables have no names. These are the sizes of their records, once decompressed.
    private const int MonsterSize = 1852;
    private const int ClassSize = 208;
    private const int CurveSize = 668;

    private const int PlayerCurveId = 202;
    private const int MaxClasses = 64;

    private readonly byte[] _file;
    private readonly Table _monsters;
    private readonly Table _classes;
    private readonly Table _curves;

    /// <exception cref="InvalidDataException">The file has another format.</exception>
    private ClientElements(byte[] file)
    {
        _file = file;
        Table? monsters = null, classes = null, curves = null;

        // The start of the file is not understood yet, so this looks for the tables.
        for (int position = 0; position < file.Length - 14 && (monsters is null || classes is null || curves is null);)
        {
            if (ReadTable(file, position) is not Table table)
            {
                position++;
                continue;
            }
            position = table.End;
            if (TryReadFirst(table) is not byte[] first)
                continue;
            if (first.Length == MonsterSize)
                monsters ??= table;
            else if (first.Length == ClassSize && table.Count <= MaxClasses && HasEveryClass(table))
                classes ??= table;
            else if (first.Length == CurveSize && ReadInt32(first, 0) == PlayerCurveId)
                curves ??= table;
        }

        _monsters = monsters ?? throw new InvalidDataException("elements.data has no monsters that this version understands.");
        _classes = classes ?? throw new InvalidDataException("elements.data has no classes that this version understands.");
        _curves = curves ?? throw new InvalidDataException("elements.data has no levels that this version understands.");
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    public static ClientElements Load(string clientPath)
    {
        string folder = ClientSignatureReader.FindDataFolder(clientPath);
        return new ClientElements(File.ReadAllBytes(ClientSignatureReader.FindEntry(folder, "elements.data")!));
    }

    /// <param name="ids">The monsters to look for. The ones that don't exist are left out.</param>
    public Dictionary<int, Monster> ReadMonsters(IReadOnlySet<int> ids)
    {
        return ReadRecords(_monsters, MonsterSize, ids.Contains).ToDictionary(r => ReadInt32(r, 0), r => new Monster(
            Level: ReadInt32(r, 544),
            Health: ReadInt32(r, 556),
            Experience: ReadInt32(r, 592),
            Spirit: ReadInt32(r, 596)));
    }

    /// <summary>Checked with a recorded level 101 character, whose health and mana come out exact.</summary>
    public CharacterRules ReadRules()
    {
        Dictionary<byte, CharacterClass> classes = ReadRecords(_classes, ClassSize).ToDictionary(r => (byte)ReadInt32(r, 68), r => new CharacterClass(
            HealthRecovery: ReadInt32(r, 88),
            ManaRecovery: ReadInt32(r, 92),
            WalkSpeed: ReadSingle(r, 96),
            RunSpeed: ReadSingle(r, 100),
            SwimSpeed: ReadSingle(r, 104),
            FlySpeed: ReadSingle(r, 108),
            HealthPerVitality: ReadInt32(r, 116),
            ManaPerMagic: ReadInt32(r, 120),
            AccuracyPerDexterity: ReadInt32(r, 124),
            EvasionPerDexterity: ReadInt32(r, 128),
            HealthPerLevel: ReadInt32(r, 132),
            ManaPerLevel: ReadInt32(r, 136),
            DamagePerLevel: ReadSingle(r, 140),
            AttackInterval: ReadSingle(r, 80),
            AttackRange: ReadSingle(r, 84)));

        byte[] curve = ReadRecords(_curves, CurveSize, id => id == PlayerCurveId).Single();
        int[] experience = [.. Enumerable.Range(0, (CurveSize - 68) / 4).Select(i => ReadInt32(curve, 68 + 4 * i)).TakeWhile(e => e > 0)];
        return new CharacterRules(classes, experience);
    }

    /// <summary>Accepts only a table whose sizes add up.</summary>
    private static Table? ReadTable(byte[] file, int position)
    {
        int count = ReadInt32(file, position);
        if (count is <= 0 or > MaxRecords || position + 8L + 6L * count > file.Length)
            return null;
        int records = position + 8 + 6 * count;
        int total = ReadInt32(file, records - 4);
        if (total <= 0 || total > file.Length - records)
            return null;

        long sum = 0;
        for (int i = 0; i < count; i++)
        {
            int size = ReadSize(file, position, i);
            sum += size;
            if (size == 0 || sum > total)
                return null;
        }
        return sum == total ? new Table(position, count, records, records + total) : null;
    }

    /// <returns>Null when it is not a real table.</returns>
    private byte[]? TryReadFirst(Table table)
    {
        try
        {
            byte[] first = Decompress(_file, table.Records, ReadSize(_file, table.Start, 0));
            return first.Length >= 4 && ReadInt32(first, 0) == ReadId(_file, table.Start, 0) ? first : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Another table has records of the same size, but not numbered as the classes are.</summary>
    private bool HasEveryClass(Table table)
    {
        return ReadRecords(table, ClassSize).Select(r => ReadInt32(r, 68)).Order().SequenceEqual(Enumerable.Range(0, table.Count));
    }

    private IEnumerable<byte[]> ReadRecords(Table table, int recordSize, Func<int, bool>? filter = null)
    {
        int position = table.Records;
        for (int i = 0; i < table.Count; i++)
        {
            int id = ReadId(_file, table.Start, i);
            int size = ReadSize(_file, table.Start, i);
            if (filter == null || filter(id))
            {
                byte[] record = Decompress(_file, position, size);
                if (record.Length != recordSize || ReadInt32(record, 0) != id)
                    throw new InvalidDataException($"Record {id} in elements.data is damaged.");
                yield return record;
            }
            position += size;
        }
    }

    private static byte[] Decompress(byte[] file, int position, int size)
    {
        return new MppcDecompressor().Decompress(file[position..(position + size)]);
    }

    private static int ReadId(byte[] file, int table, int index) => ReadInt32(file, table + 4 + 6 * index);

    private static int ReadSize(byte[] file, int table, int index)
    {
        return BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(table + 8 + 6 * index));
    }

    private static int ReadInt32(byte[] data, int position) => BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(position));

    private static float ReadSingle(byte[] data, int position) => BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(position));

    private sealed record Table(int Start, int Count, int Records, int End);
}
