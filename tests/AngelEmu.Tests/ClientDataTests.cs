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
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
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
        GameCatalog catalog = LoadClient().ReadCatalog(_folder.File(""), new HashSet<int> { 20, 99 });
        Assert.Equal(expected, NpcFile.Complete(NpcFile.Read(path), catalog));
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
    public void CharactersGrowAsTheClientSays()
    {
        CharacterRules rules = LoadClient().ReadRules();
        Character character = CreateCharacter(1);
        CharacterStats start = rules.GetStats(character);
        Assert.Equal((75, 45, 0, 10, 16), (start.Health, start.Mana, start.FreePoints, start.Damage, start.AttackInterval));
        Assert.Equal((3, 2, 2f, 5f, 3f, 5f, 2.5f),
            (start.HealthRecovery, start.ManaRecovery, start.WalkSpeed, start.RunSpeed, start.SwimSpeed, start.FlySpeed, start.AttackRange));

        // 220 and 495 for the first two levels, the only ones in the file.
        Assert.Equal(0, rules.AddExperience(character, 219));
        Assert.Equal(2, rules.AddExperience(character, 500));
        Assert.Equal((3, 4), (character.Level, character.Experience));
        Assert.Equal(0, rules.AddExperience(character, int.MaxValue));
        Assert.Equal((3, int.MaxValue), (character.Level, character.Experience));

        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(0, 11, 0, 0)));
        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(20, -15, 0, 0)));
        Assert.False(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(int.MaxValue, int.MaxValue, 0, 0)));
        Assert.True(CharacterRules.TryAddAttributes(character, new AddAttributesRequest(4, 3, 2, 1)));
        CharacterStats grown = rules.GetStats(character);
        Assert.Equal((9 * 15 + 2 * 30, 8 * 9 + 2 * 18, 0, 12), (grown.Health, grown.Mana, grown.FreePoints, grown.Damage));
        Assert.Equal((9, 8, 7, 6), (grown.Vitality, grown.Magic, grown.Strength, grown.Dexterity));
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
        Dictionary<int, MonsterInfo> monsters = elements.ReadMonsters(new HashSet<int> { 13641, 9189, 35659 });
        MonsterInfo snowman = monsters[13641], bear = monsters[9189];
        Assert.Equal((150, 1, 10, 2), (snowman.Level, snowman.Health, snowman.Experience, snowman.Spirit));
        Assert.Equal((20, 2014, 102, 23), (bear.Level, bear.Health, bear.Experience, bear.Spirit));
        Assert.Equal((417, 111, 135, 4.6f, 2.5f, 4f, true), (bear.Defense, bear.Damage, bear.MaxDamage, bear.AttackRange, bear.AttackInterval, bear.RunSpeed, bear.IsAggressive));
        Assert.Equal(2, monsters.Count);

        // A recorded character of the first class: 62 of vitality and 3 of magic.
        CharacterRules rules = elements.ReadRules();
        Character character = CreateCharacter(101);
        character.AddedVitality = 57;
        character.AddedMagic = -2;
        CharacterStats stats = rules.GetStats(character);
        Assert.Equal((3930, 1827, 3, 2), (stats.Health, stats.Mana, stats.HealthRecovery, stats.ManaRecovery));

        Character beginner = CreateCharacter(1);
        Assert.Equal(1, rules.AddExperience(beginner, 55));
        Assert.Equal(1, rules.AddExperience(beginner, 220));
        Assert.Equal(1, rules.AddExperience(beginner, 495));
    }

    /// <summary>Of the class 0.</summary>
    private static Character CreateCharacter(int level)
    {
        // Everything is empty: the name, the appearance and the equipment too.
        return new Character { Level = level, Info = new byte[50] };
    }

    private string Write(string content)
    {
        string path = _folder.File("npcs.json");
        File.WriteAllText(path, content);
        return path;
    }

    // A header, a table of something else and the ones that the server uses.
    private ClientElements LoadClient()
    {
        byte[] monster = Record(1852, (0, 20), (544, 30), (556, 2000), (592, 300), (596, 40));
        byte[] first = Record(1852, (0, 13641));
        byte[] other = [5, 0, 0, 0, .. Encoding.Unicode.GetBytes("Other")];
        File.WriteAllBytes(_folder.File("elements.data"), [0x5A, 0x02, 0x00, 0x30, 9, 9, 9, .. Table(other), .. Table(first, monster),
            .. Table(Class(0), Class(1)), .. Table(Record(668, (0, 202), (68, 220), (72, 495)))]);
        return ClientElements.Load(_folder.File(""));
    }

    private static byte[] Class(int number)
    {
        return Record(208, (0, number + 2), (68, number), (80, 0.8f), (84, 2.5f), (88, 3), (92, 2), (96, 2f), (100, 5f), (104, 3f), (108, 5f),
            (116, 15), (120, 9), (124, 10), (128, 10), (132, 30), (136, 18), (140, 1f));
    }

    private static byte[] Record(int size, params (int Offset, object Value)[] fields)
    {
        byte[] record = new byte[size];
        foreach ((int offset, object value) in fields)
            (value is float number ? BitConverter.GetBytes(number) : BitConverter.GetBytes((int)value)).CopyTo(record, offset);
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
