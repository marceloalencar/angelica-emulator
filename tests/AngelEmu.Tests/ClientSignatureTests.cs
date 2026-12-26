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
    public void FolderWithoutAClientIsRejected()
    {
        Assert.Throws<FileNotFoundException>(() => ClientSignatureReader.Read(_client.Path));
        Assert.Throws<DirectoryNotFoundException>(() => ClientSignatureReader.Read(_client.File("missing")));
    }
}
