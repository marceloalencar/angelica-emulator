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

namespace AngelEmu.Server;

/// <summary>
/// Computes the signature the client checks during the challenge, from the
/// version stamps in the headers of its data files.
/// </summary>
public static class ClientSignatureReader
{
    /// <param name="clientPath">The client folder, its "element" folder or its "element/data" folder.</param>
    public static byte[] Read(string clientPath)
    {
        string data = FindDataFolder(clientPath);
        string stamps =
            Read("elements.data", 0, 4) +
            Read("tasks.data", 4, 1) +
            Read("gshop.data", 0, 4) +
            Read("gshop1.data", 0, 4) +
            Read("gshop2.data", 0, 4);
        return Encoding.ASCII.GetBytes(stamps + "x"); // Suffix seen in 1.8.7, meaning unknown

        // Stamps are little endian in the files and big endian in the signature.
        string Read(string name, int offset, int length)
        {
            byte[] stamp = ReadStamp(data, name, offset, length);
            Array.Reverse(stamp);
            return Convert.ToHexStringLower(stamp);
        }
    }

    internal static string FindDataFolder(string clientPath)
    {
        if (!Directory.Exists(clientPath))
            throw new DirectoryNotFoundException($"Client folder not found: {clientPath}");

        string element = FindEntry(clientPath, "element") ?? clientPath;
        string data = FindEntry(element, "data") ?? element;
        if (FindEntry(data, "elements.data") == null)
            throw new FileNotFoundException($"elements.data not found in client folder: {clientPath}");
        return data;
    }

    // The client comes from Windows, so its file names may have any casing.
    internal static string? FindEntry(string folder, string name)
    {
        return Directory.EnumerateFileSystemEntries(folder)
            .FirstOrDefault(e => Path.GetFileName(e).Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    internal static byte[] ReadStamp(string folder, string name, int offset, int length)
    {
        string path = FindEntry(folder, name)
            ?? throw new FileNotFoundException($"{name} not found in {folder}");
        byte[] stamp = new byte[length];
        using FileStream file = File.OpenRead(path);
        file.Seek(offset, SeekOrigin.Begin);
        file.ReadExactly(stamp);
        return stamp;
    }
}
