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
using AngelEmu.Network;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Server;

/// <summary>Reads when the client's files about the cash shop and the main map were made, and the safe zones of that map.</summary>
public static class ClientMapFiles
{
    private const int MainMap = 1;
    private const int SafeRegion = 1;

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    /// <exception cref="InvalidDataException">The files have another format.</exception>
    public static MapFilesData Read(string clientPath)
    {
        string data = ClientSignatureReader.FindDataFolder(clientPath);
        string map = Path.Combine(data, "..", "maps", "world");
        return new MapFilesData(
            MainMap, ReadMapStamp(Path.Combine(map, "region.clt")), ReadMapStamp(Path.Combine(map, "precinct.clt")),
            ReadShopStamp("gshop.data"), ReadShopStamp("gshop1.data"), ReadShopStamp("gshop2.data"));

        int ReadShopStamp(string name) => BinaryPrimitives.ReadInt32LittleEndian(ClientSignatureReader.ReadStamp(data, name, 0, 4));
    }

    /// <param name="clientPath">The same as for <see cref="ClientSignatureReader"/>.</param>
    /// <exception cref="InvalidDataException">The file has another format.</exception>
    public static IReadOnlyList<SafeZone> ReadSafeZones(string clientPath)
    {
        // Each region has its name, the kind and how many corners, when it exists, and then the corners.
        string[] lines = File.ReadAllLines(Path.Combine(ClientSignatureReader.FindDataFolder(clientPath), "..", "maps", "world", "region.clt"));
        List<SafeZone> zones = [];
        for (int start = 0; start < lines.Length; start++)
        {
            if (lines[start].Trim() != "[region]")
                continue;
            if (start + 3 >= lines.Length || ReadNumbers(lines[start + 2]) is not [float kind, float count] || count < 0 || start + 4 + (long)count > lines.Length)
                throw new InvalidDataException("region.clt has another format");
            Position[] corners = [.. lines.Skip(start + 4).Take((int)count).Select(l => ReadNumbers(l) is [float x, float height, float z]
                ? new Position(x, height, z) : throw new InvalidDataException("region.clt has another format"))];
            // TODO: the ones that only exist during an event, which have its number instead of 0.
            if (kind == SafeRegion && lines[start + 3].Trim() == "0")
                zones.Add(new SafeZone(corners));
        }
        return zones;
    }

    private static float[] ReadNumbers(string line)
    {
        return [.. line.Split((char[])[' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Select(n => float.TryParse(n, CultureInfo.InvariantCulture, out float number) ? number : float.NaN)];
    }

    /// <summary>These files are text. The time is in the line after the version.</summary>
    private static int ReadMapStamp(string path)
    {
        string? line = File.ReadLines(path).SkipWhile(l => !l.StartsWith("version")).Skip(1).FirstOrDefault();
        return int.TryParse(line, CultureInfo.InvariantCulture, out int stamp)
            ? stamp : throw new InvalidDataException($"{Path.GetFileName(path)} has another format");
    }
}
