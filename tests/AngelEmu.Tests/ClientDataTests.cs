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
using AngelEmu.Network;
using AngelEmu.Protocol;
using AngelEmu.Server;

namespace AngelEmu.Tests;

public sealed class ClientDataTests : IDisposable
{
    private readonly TempFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void WithoutTheFileThereAreNoNpcs()
    {
        Assert.Empty(NpcFile.Read(_folder.File("npcs.json")));
    }

    [Fact]
    public void MonstersAreCompletedFromTheClient()
    {
        WriteClient();
        string path = Write("""
            [
              // Comments are allowed.
              { "Template": 20, "X": 1.5, "Height": 2, "Z": -3, "Direction": 64 },
              { "Template": 20, "X": 1, "Height": 2, "Z": 3, "Health": 7, "RespawnSeconds": 5 },
              { "Template": 99, "X": 1, "Height": 2, "Z": 3 },
            ]
            """);
        NpcSpawn[] expected =
        [
            new(20, 1.5f, 2, -3, 64, 2000, 300, 40),
            new(20, 1, 2, 3, 0, 7, 300, 40, 5),
            new(99, 1, 2, 3)
        ];
        Assert.Equal(expected, NpcFile.Complete(NpcFile.Read(path), ClientElements.Load(_folder.File(""))));
        Assert.Null(NpcFile.Read(path)[0].Health);
    }

    [Theory]
    [InlineData("[")]
    [InlineData("[null]")]
    [InlineData("""[{ "X": 1 }]""")]
    [InlineData("""[{ "Template": 1, "RespawnSeconds": 0 }]""")]
    [InlineData("""[{ "Template": 1, "Health": -1 }]""")]
    public void InvalidFilesAreRejected(string content)
    {
        string path = Write(content);
        Assert.Throws<InvalidDataException>(() => NpcFile.Read(path));
    }

    [Fact]
    public void OtherFilesAreRejected()
    {
        File.WriteAllBytes(_folder.File("elements.data"), new byte[5000]);
        Assert.Throws<InvalidDataException>(() => ClientElements.Load(_folder.File("")));
    }

    [Fact]
    public void ReadsTheRealClient()
    {
        // Only where there is one, since the game can't be distributed.
        if (Environment.GetEnvironmentVariable("ANGELEMU_TEST_CLIENT") is not string client)
            return;
        ClientElements elements = ClientElements.Load(client);
        Dictionary<int, Monster> monsters = elements.ReadMonsters(new HashSet<int> { 13641, 9189, 35659 });
        Assert.Equal(new Monster(150, 1, 10, 2), monsters[13641]);
        Assert.Equal(new Monster(20, 2014, 102, 23), monsters[9189]);
        Assert.Equal(2, monsters.Count);
    }

    private string Write(string content)
    {
        string path = _folder.File("npcs.json");
        File.WriteAllText(path, content);
        return path;
    }

    // A header, a table of something else and the monsters.
    private void WriteClient()
    {
        byte[] monster = Record(1852, (0, 20), (544, 30), (556, 2000), (592, 300), (596, 40));
        byte[] first = Record(1852, (0, 10));
        byte[] other = [5, 0, 0, 0, .. Encoding.Unicode.GetBytes("Other")];
        File.WriteAllBytes(_folder.File("elements.data"), [0x5A, 0x02, 0x00, 0x30, 9, 9, 9, .. Table(other), .. Table(first, monster)]);
    }

    private static byte[] Record(int size, params (int Offset, int Value)[] fields)
    {
        byte[] record = new byte[size];
        foreach ((int offset, int value) in fields)
            BitConverter.GetBytes(value).CopyTo(record, offset);
        return record;
    }

    private static byte[] Table(params byte[][] records)
    {
        byte[][] compressed = [.. records.Select(r => new MppcCompressor().Compress(r).ToArray())];
        return
        [
            .. BitConverter.GetBytes(records.Length),
            .. records.SelectMany((r, i) => (byte[])[.. r[..4], .. BitConverter.GetBytes((ushort)compressed[i].Length)]),
            .. BitConverter.GetBytes(compressed.Sum(c => c.Length)),
            .. compressed.SelectMany(c => c)
        ];
    }
}
