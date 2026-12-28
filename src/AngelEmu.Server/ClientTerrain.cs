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
using System.IO.Compression;
using System.Runtime.InteropServices;
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>
/// The terrain of the main map, from the client's maps/world. Its files have 1024 m
/// each, in blocks of 64 m that are only read when someone is there. The floors of
/// some buildings and bridges are in other files, as a height above the terrain, and
/// others have the places where nothing blocks the way.
/// It can only be used by one thread at a time.
/// </summary>
public sealed class ClientTerrain : ITerrain
{
    private const float West = -4096;
    private const float North = 5632;
    private const int Columns = 8;
    private const int Rows = 11;
    private const int FileSize = 1024;

    private const uint BlockFileMark = 0x54424B42; // BKBT
    private const int BlocksPerSide = 16;
    private const int BlockSize = FileSize / BlocksPerSide;
    private const int BlockHeader = 36;
    private const int CellSize = 2;
    private const int PointsPerSide = BlockSize / CellSize + 1;

    private readonly string _folder;
    private readonly List<FloorMap> _floors;
    private readonly List<FreeMap> _free;
    private readonly Dictionary<(int File, int Block), float[]?> _blocks = [];

    private ClientTerrain(string folder, List<FloorMap> floors, List<FreeMap> free)
    {
        _folder = folder;
        _floors = floors;
        _free = free;
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    /// <exception cref="InvalidDataException">The files have another format.</exception>
    public static ClientTerrain Load(string clientPath)
    {
        string folder = Path.Combine(ClientSignatureReader.FindDataFolder(clientPath), "..", "maps", "world");
        List<FloorMap> floors = [.. Directory.GetFiles(Path.Combine(folder, "movemap"), "*.pdhmap").Select(FloorMap.Read)];
        List<FreeMap> free = [.. Directory.GetFiles(Path.Combine(folder, "movemap"), "*.prmap").Select(FreeMap.Read)];
        ClientTerrain terrain = new(folder, floors, free);
        terrain.ReadBlock(0, 0);
        return terrain;
    }

    public float? FindHeight(float x, float z, float highest)
    {
        if (FindTerrain(x, z) is not float terrain)
            return null;
        foreach (FloorMap map in _floors)
        {
            if (map.FindFloor(x, z) is float floor)
                return terrain + floor <= highest ? terrain + floor : terrain;
        }
        return terrain;
    }

    public bool IsFree(int x, int z)
    {
        foreach (FreeMap map in _free)
        {
            if (map.IsFree(x, z) is bool isFree)
                return isFree;
        }
        return true;
    }

    /// <param name="path">The name has the first and the last rows and columns of the map, in files of the terrain: r1_5-c4_5-l0.</param>
    /// <returns>The corner of one of the parts of the map where the client finds the way by itself.</returns>
    private static (int West, int South) FindCorner(string path)
    {
        string[] parts = Path.GetFileName(path).Split('r', '_', '-', 'c');
        if (parts.Length < 7 || !int.TryParse(parts[2], out int lastRow) || !int.TryParse(parts[4], out int firstColumn))
            throw new InvalidDataException($"{Path.GetFileName(path)} has another format.");
        return ((int)West + firstColumn * FileSize, (int)North - (lastRow + 1) * FileSize);
    }

    private float? FindTerrain(float x, float z)
    {
        float east = x - West, south = North - z;
        if (!(east >= 0 && east < Columns * FileSize && south >= 0 && south < Rows * FileSize))
            return null;
        int file = (int)south / FileSize * Columns + (int)east / FileSize;
        int block = (int)south % FileSize / BlockSize * BlocksPerSide + (int)east % FileSize / BlockSize;
        if (!_blocks.TryGetValue((file, block), out float[]? heights))
        {
            try
            {
                heights = ReadBlock(file, block);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                // Without it, the monsters there move as when there is no terrain.
            }
            _blocks[(file, block)] = heights;
        }
        if (heights == null)
            return null;

        float column = east % BlockSize / CellSize, row = south % BlockSize / CellSize;
        int first = (int)row * PointsPerSide + (int)column;
        return float.Lerp(
            float.Lerp(heights[first], heights[first + 1], column % 1),
            float.Lerp(heights[first + PointsPerSide], heights[first + PointsPerSide + 1], column % 1), row % 1);
    }

    /// <summary>
    /// A mark, the version, the number of blocks, something unknown and where each block
    /// starts. A block has a header and several compressed layers. The first is the heights.
    /// </summary>
    private float[] ReadBlock(int file, int block)
    {
        using FileStream stream = File.OpenRead(Path.Combine(_folder, $"world_{file + 1}.t2bk"));
        Span<byte> start = stackalloc byte[4];
        stream.ReadExactly(start);
        if (BinaryPrimitives.ReadUInt32LittleEndian(start) != BlockFileMark)
            throw new InvalidDataException("The terrain has another format.");
        stream.Position = 16 + block * 4;
        stream.ReadExactly(start);
        stream.Position = BinaryPrimitives.ReadUInt32LittleEndian(start) + BlockHeader;
        float[] heights = new float[PointsPerSide * PointsPerSide];
        using ZLibStream layer = new(stream, CompressionMode.Decompress);
        layer.ReadExactly(MemoryMarshal.AsBytes(heights.AsSpan()));
        return heights;
    }

    /// <summary>
    /// A height above the terrain for each meter, in blocks of 16 m, without the ones that
    /// are all zero.
    /// </summary>
    private sealed class FloorMap
    {
        private const int HeaderSize = 32;
        private const int Side = 16;
        private const int UnitsPerMeter = 64;

        private readonly int _west;
        private readonly int _south;
        private readonly int _columns;
        private readonly int _rows;
        private readonly byte[] _file;

        private FloorMap(string path)
        {
            _file = File.ReadAllBytes(path);
            (_west, _south) = FindCorner(path);
            if (_file.Length < HeaderSize)
                throw new InvalidDataException($"{Path.GetFileName(path)} has another format.");
            _columns = Read(8);
            _rows = Read(12);
            if (_columns <= 0 || _rows <= 0 || Read(16) != 4 || Read(20) != _columns * Side || Read(24) != _rows * Side
                || _file.Length < HeaderSize + (long)_columns * _rows * 4 + 4)
                throw new InvalidDataException($"{Path.GetFileName(path)} has another format.");
        }

        public static FloorMap Read(string path) => new(path);

        /// <returns>The height above the terrain, or null outside of this part.</returns>
        public float? FindFloor(float x, float z)
        {
            int column = (int)MathF.Floor(x - _west), row = (int)MathF.Floor(z - _south);
            if (column < 0 || row < 0 || column >= _columns * Side || row >= _rows * Side)
                return null;
            int block = Read(HeaderSize + (row / Side * _columns + column / Side) * 4);
            if (block < 0)
                return 0;
            int position = HeaderSize + _columns * _rows * 4 + 4 + (block * Side * Side + row % Side * Side + column % Side) * 2;
            return position + 2 > _file.Length ? 0 : BinaryPrimitives.ReadInt16LittleEndian(_file.AsSpan(position)) / (float)UnitsPerMeter;
        }

        private int Read(int position) => BinaryPrimitives.ReadInt32LittleEndian(_file.AsSpan(position));
    }

    /// <summary>A bit for each meter, which is set when nothing blocks the way there.</summary>
    private sealed class FreeMap
    {
        private const int HeaderSize = 28;

        private readonly int _west;
        private readonly int _south;
        private readonly int _columns;
        private readonly int _rows;
        private readonly byte[] _file;

        private FreeMap(string path)
        {
            _file = File.ReadAllBytes(path);
            (_west, _south) = FindCorner(path);
            // A version, the size, the bytes in each row, the rows, the size in meters and the size of each one.
            if (_file.Length < HeaderSize || Read(0) != 1 || BinaryPrimitives.ReadSingleLittleEndian(_file.AsSpan(24)) != 1
                || (_columns = Read(16)) <= 0 || (_rows = Read(20)) <= 0 || Read(8) * 8L != _columns || Read(12) != _rows
                || _file.Length != HeaderSize + _columns / 8L * _rows)
                throw new InvalidDataException($"{Path.GetFileName(path)} has another format.");
        }

        public static FreeMap Read(string path) => new(path);

        /// <returns>Null outside of this part.</returns>
        public bool? IsFree(int x, int z)
        {
            int column = x - _west, row = z - _south;
            if (column < 0 || row < 0 || column >= _columns || row >= _rows)
                return null;
            return (_file[HeaderSize + row * (_columns / 8) + column / 8] >> (column % 8) & 1) != 0;
        }

        private int Read(int position) => BinaryPrimitives.ReadInt32LittleEndian(_file.AsSpan(position));
    }
}
