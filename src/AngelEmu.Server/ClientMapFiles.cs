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
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Server;

/// <summary>Reads when the client's files about the cash shop and the main map were made.</summary>
public static class ClientMapFiles
{
    private const int MainMap = 1;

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

    /// <summary>These files are text. The time is in the line after the version.</summary>
    private static int ReadMapStamp(string path)
    {
        string? line = File.ReadLines(path).SkipWhile(l => !l.StartsWith("version")).Skip(1).FirstOrDefault();
        return int.TryParse(line, CultureInfo.InvariantCulture, out int stamp)
            ? stamp : throw new InvalidDataException($"{Path.GetFileName(path)} has another format");
    }
}
