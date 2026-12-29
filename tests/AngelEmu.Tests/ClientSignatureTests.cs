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
using AngelEmu.Protocol.Packets;
using AngelEmu.Server;

namespace AngelEmu.Tests;

public sealed class ClientSignatureTests : IDisposable
{
    private readonly TempFolder _client = new();

    public void Dispose() => _client.Dispose();

    [Theory]
    [InlineData("")]
    [InlineData("Element")]
    [InlineData("Element/Data")]
    public void IsReadFromAnyOfTheClientFolders(string folder)
    {
        string data = _client.File("Element/Data");
        Directory.CreateDirectory(data);
        File.WriteAllBytes(Path.Combine(data, "Elements.data"), [0x01, 0x00, 0x00, 0x30, 0xFF]);
        File.WriteAllBytes(Path.Combine(data, "tasks.data"), [0xFF, 0xFF, 0xFF, 0xFF, 0x89, 0xFF]);
        File.WriteAllBytes(Path.Combine(data, "gshop.data"), [0x04, 0x03, 0x02, 0xA1]);
        File.WriteAllBytes(Path.Combine(data, "GSHOP1.data"), [0x14, 0x13, 0x12, 0x11]);
        File.WriteAllBytes(Path.Combine(data, "gshop2.data"), [0x24, 0x23, 0x22, 0x21]);

        byte[] signature = ClientSignatureReader.Read(_client.File(folder));

        Assert.Equal("30000001" + "89" + "a1020304" + "11121314" + "21222324" + "x", Encoding.ASCII.GetString(signature));
    }

    [Fact]
    public void MapFilesAreReadFromTheClient()
    {
        string data = _client.File("element/data"), map = _client.File("element/maps/world");
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(map);
        File.WriteAllBytes(Path.Combine(data, "elements.data"), []);
        File.WriteAllBytes(Path.Combine(data, "gshop.data"), [3, 0, 0, 0, 9]);
        File.WriteAllBytes(Path.Combine(data, "gshop1.data"), [4, 0, 0, 0, 9]);
        File.WriteAllBytes(Path.Combine(data, "gshop2.data"), [5, 0, 0, 0, 9]);
        File.WriteAllText(Path.Combine(map, "region.clt"), "//  Some text\n\nversion  7\n1740624854\n\n[trans]\n", Encoding.Unicode);
        File.WriteAllText(Path.Combine(map, "precinct.clt"), "//  Some text\n\nversion  7\n1740624855\n", Encoding.Unicode);
        Assert.Equal(new MapFilesData(1, 1740624854, 1740624855, 3, 4, 5).ToString(), ClientMapFiles.Read(_client.File("")).ToString());

        // Only the first one is safe.
        const string Corners = "0\n0 5 0\n10 5 0\n10 5 10\n0 5 10\n";
        File.WriteAllText(Path.Combine(map, "region.clt"), $"version  7\n1\n\n[region]\n\"City\"\n1  4\n{Corners}\n[region]\n\"Other\"\n2  4\n{Corners}", Encoding.Unicode);
        AngelEmu.Network.SafeZone zone = Assert.Single(ClientMapFiles.ReadSafeZones(_client.File("")));
        Assert.True(zone.Contains(new(5, 0, 5)));
        Assert.False(zone.Contains(new(15, 0, 5)));

        File.WriteAllText(Path.Combine(map, "region.clt"), "version  8\nother", Encoding.Unicode);
        Assert.Throws<InvalidDataException>(() => ClientMapFiles.Read(_client.File("")));
    }

    [Fact]
    public void FolderWithoutAClientIsRejected()
    {
        Assert.Throws<FileNotFoundException>(() => ClientSignatureReader.Read(_client.Path));
        Assert.Throws<DirectoryNotFoundException>(() => ClientSignatureReader.Read(_client.File("missing")));
    }
}
