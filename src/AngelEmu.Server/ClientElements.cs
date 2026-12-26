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
using System.Globalization;
using System.Text;
using AngelEmu.Network;
using AngelEmu.Protocol;

namespace AngelEmu.Server;

/// <summary>
/// The client's elements.data, where most of the game's numbers are. Since 1.8.7
/// it is a sequence of tables, each with the number of records, their ids and
/// compressed sizes, the total size and the records. Numbers are little endian.
/// </summary>
public sealed class ClientElements
{
    private const int MaxRecords = 60_000;
    private const int PlayerCurveId = 202;

    // The tables have no names, and their order may change. They are found by the size of
    // their records, once decompressed, and one of the ids, which is the same in every version.
    private static readonly TableType Monsters = new(1852, 13641);
    private static readonly TableType Classes = new(208, 2);
    private static readonly TableType Curves = new(668, PlayerCurveId);

    private readonly byte[] _file;
    private readonly List<Table> _tables = [];

    /// <exception cref="InvalidDataException">The file has another format.</exception>
    private ClientElements(byte[] file)
    {
        _file = file;

        // The start of the file is not understood yet, so this looks for the tables.
        for (int position = 0; position < file.Length - 14;)
        {
            if (ReadTable(file, position) is Table table)
            {
                _tables.Add(table);
                position = table.End;
            }
            else
            {
                position++;
            }
        }
        if (_tables.Count == 0)
            throw new InvalidDataException("elements.data has no tables that this version understands.");
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    public static ClientElements Load(string clientPath)
    {
        string folder = ClientSignatureReader.FindDataFolder(clientPath);
        return new ClientElements(File.ReadAllBytes(ClientSignatureReader.FindEntry(folder, "elements.data")!));
    }

    /// <summary>Everything that the server uses, for the NPCs that it has.</summary>
    /// <param name="clientPath">Also has the places of the towns.</param>
    /// <param name="templates">The NPCs and monsters to look for. The ones that don't exist are left out.</param>
    public GameCatalog ReadCatalog(string clientPath, IReadOnlySet<int> templates)
    {
        Dictionary<int, Place> places = ReadPlaces(clientPath);
        return new GameCatalog(
            ReadRules(), ReadMonsters(templates),
            [.. places.Values.Where(p => p.Map == 1).Select(p => p.Position)]);
    }

    public Dictionary<int, MonsterInfo> ReadMonsters(IReadOnlySet<int> ids)
    {
        return ReadRecords(Monsters, ids.Contains).ToDictionary(r => ReadInt32(r, 0), r => new MonsterInfo(
            Level: ReadInt32(r, 544),
            Health: ReadInt32(r, 556),
            Experience: ReadInt32(r, 592),
            Spirit: ReadInt32(r, 596))
        {
            Defense = ReadInt32(r, 564),
            SightRange = ReadInt32(r, 612),
            Damage = ReadInt32(r, 624),
            MaxDamage = ReadInt32(r, 628),
            AttackRange = ReadSingle(r, 672),
            AttackInterval = ReadSingle(r, 676),
            RunSpeed = ReadSingle(r, 736),
            IsAggressive = ReadInt32(r, 772) == 1
        });
    }

    /// <summary>One in each line: id, "name", map, "position" and others, separated by tabs.</summary>
    private static Dictionary<int, Place> ReadPlaces(string clientPath)
    {
        string path = Path.Combine(ClientSignatureReader.FindDataFolder(clientPath), "..", "maps", "world", "world_targets.txt");
        Dictionary<int, Place> places = [];
        if (!File.Exists(path))
            return places;
        foreach (string line in File.ReadLines(path, Encoding.Unicode))
        {
            string[] fields = [.. line.Split('\t').Select(f => f.Trim(' ', '"', '\r'))];
            if (fields.Length < 4 || !int.TryParse(fields[0], out int id) || !int.TryParse(fields[2], out int map))
                continue;
            float[] position = [.. fields[3].Split(',').Select(p => float.TryParse(p, CultureInfo.InvariantCulture, out float n) ? n : float.NaN)];
            if (position.Length == 3 && position.All(float.IsFinite))
                places[id] = new Place(map, new Position(position[0], position[1], position[2]));
        }
        return places;
    }

    /// <summary>Checked with a recorded level 101 character, whose health and mana come out exact.</summary>
    public CharacterRules ReadRules()
    {
        Dictionary<byte, CharacterClass> classes = ReadRecords(Classes).ToDictionary(r => (byte)ReadInt32(r, 68), r => new CharacterClass(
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

        byte[] curve = ReadRecords(Curves, id => id == PlayerCurveId).Single();
        int[] experience = [.. Enumerable.Range(0, (curve.Length - 68) / 4).Select(i => ReadInt32(curve, 68 + 4 * i)).TakeWhile(e => e > 0)];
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

    /// <exception cref="InvalidDataException">It is not in the file.</exception>
    private IEnumerable<byte[]> ReadRecords(TableType type, Func<int, bool>? filter = null)
    {
        Table table = _tables.Find(t => IsOfType(t, type))
            ?? throw new InvalidDataException($"elements.data has no table with {type.KnownId} and records of {type.RecordSize} bytes.");
        int position = table.Records;
        for (int i = 0; i < table.Count; i++)
        {
            int id = ReadId(_file, table.Start, i);
            int size = ReadSize(_file, table.Start, i);
            if (filter == null || filter(id))
            {
                byte[] record = Decompress(_file, position, size);
                if (record.Length != type.RecordSize || ReadInt32(record, 0) != id)
                    throw new InvalidDataException($"Record {id} in elements.data is damaged.");
                yield return record;
            }
            position += size;
        }
    }

    private bool IsOfType(Table table, TableType type)
    {
        int position = table.Records;
        for (int i = 0; i < table.Count; i++)
        {
            int size = ReadSize(_file, table.Start, i);
            if (ReadId(_file, table.Start, i) == type.KnownId)
            {
                try
                {
                    return Decompress(_file, position, size).Length == type.RecordSize;
                }
                catch (InvalidDataException)
                {
                    return false;
                }
            }
            position += size;
        }
        return false;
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

    private readonly record struct TableType(int RecordSize, int KnownId);

    private sealed record Place(int Map, Position Position);

    private sealed record Table(int Start, int Count, int Records, int End);
}
