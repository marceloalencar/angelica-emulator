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
using System.Text;

namespace AngelEmu.Server;

/// <summary>
/// One of the client's .pck files, which have many files inside. The list of files is at the
/// end, before a header that says where it starts. The numbers of the list are hidden with two keys.
/// </summary>
public static class ClientPackage
{
    private const uint Key = 0xA8937462;
    private const uint OtherKey = 0xF1A43653;
    private const int HeaderSize = 280;
    private const int NameSize = 260;
    private const int EntrySize = 288;
    private const int MaxFileSize = 64 * 1024 * 1024;

    /// <param name="name">With its folder, separated by "\".</param>
    /// <returns>Null when the client does not have it.</returns>
    /// <exception cref="InvalidDataException">The package has another format.</exception>
    public static byte[]? Read(string clientPath, string package, string name)
    {
        string element = Path.GetDirectoryName(ClientSignatureReader.FindDataFolder(clientPath))!;
        if (ClientSignatureReader.FindEntry(element, package) is not string path)
            return null;
        // The game keeps it open for writing while it runs.
        using FileStream file = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Read(file, name);
    }

    public static byte[]? Read(Stream file, string name)
    {
        if (file.Length < HeaderSize)
            throw new InvalidDataException("The package is too small");
        byte[] header = ReadAt(file, file.Length - HeaderSize, HeaderSize);
        long position = BinaryPrimitives.ReadUInt32LittleEndian(header) ^ Key;
        int count = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(HeaderSize - 8));
        for (int i = 0; i < count; i++)
        {
            byte[] sizes = ReadAt(file, position, 8);
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(sizes) ^ Key;
            if (size != (BinaryPrimitives.ReadUInt32LittleEndian(sizes.AsSpan(4)) ^ OtherKey) || size > EntrySize)
                throw new InvalidDataException("The package has another format");
            byte[] entry = ReadAt(file, position + 8, (int)size);
            if (size < EntrySize)
                entry = Decompress(entry, EntrySize);
            position += 8 + size;

            // The names may have Chinese letters, but not the ones that matter here.
            ReadOnlySpan<byte> entryName = entry.AsSpan(0, NameSize);
            if (!Encoding.Latin1.GetString(entryName[..entryName.IndexOf((byte)0)]).Equals(name, StringComparison.OrdinalIgnoreCase))
                continue;
            int length = BinaryPrimitives.ReadInt32LittleEndian(entry.AsSpan(NameSize + 12));
            int compressed = BinaryPrimitives.ReadInt32LittleEndian(entry.AsSpan(NameSize + 16));
            if (length is < 0 or > MaxFileSize || compressed is < 0 or > MaxFileSize)
                throw new InvalidDataException("A file of the package has a wrong size");
            byte[] data = ReadAt(file, BinaryPrimitives.ReadInt64LittleEndian(entry.AsSpan(NameSize + 4)), compressed);
            return compressed < length ? Decompress(data, length) : data;
        }
        return null;
    }

    private static byte[] ReadAt(Stream file, long position, int size)
    {
        if (position < 0 || position + size > file.Length)
            throw new InvalidDataException("The package has another format");
        byte[] data = new byte[size];
        file.Seek(position, SeekOrigin.Begin);
        file.ReadExactly(data);
        return data;
    }

    private static byte[] Decompress(byte[] data, int size)
    {
        using ZLibStream stream = new(new MemoryStream(data), CompressionMode.Decompress);
        byte[] result = new byte[size];
        stream.ReadExactly(result);
        return result;
    }
}
