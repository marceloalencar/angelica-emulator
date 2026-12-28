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
using AngelEmu.Network;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

/// <summary>Plants, ores and chests.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersGatherPlants()
    {
        await using RunningListener server = new(ListenWithServices(
            new NpcSpawn(500, 1285, 219.6f, 1130, RespawnSeconds: 1), new NpcSpawn(501, 1286, 219.6f, 1130), new NpcSpawn(10, 1285, 219.6f, 1131, Health: 1000)));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port,
            prepare: character => character.Items = """[{"Slot":3,"Template":6,"Count":5}]""");
        using TestClient other = await EnterWorldAsync("other", "Second", 2, port: server.Port);
        const string one = "01000000", plant = "010000C4", hard = "020000C4", tool = "06000000", noQuest = "00000000";

        // The same as the recorded ones, but the places.
        string place = "00A0A044" + "9A995B43" + "00408D44", standing = "C040000000";
        Assert.StartsWith("0A00" + "0200" + plant + "F4010000" + place + standing + hard + "F5010000", await FindAsync(client, "0A00"));

        // Without the tool, and with one that needs a higher level.
        await AskAsync(client, GameDataRequest.Gather, plant + "0000" + "0000" + tool + noQuest);
        Assert.Equal("1900" + "06000000", await FindAsync(client, "1900"));
        await AskAsync(client, GameDataRequest.Gather, hard + "0000" + "0000" + "00000000" + noQuest);
        Assert.Equal("1900" + "06000000", await FindAsync(client, "1900"));

        await AskAsync(client, GameDataRequest.Gather, plant + "0000" + "0300" + tool + noQuest);
        Assert.Equal("7E00" + one + plant + "01", await FindAsync(client, "7E00"));
        Assert.Equal("7E00" + one + plant + "01", await FindAsync(other, "7E00"));

        // It goes away for everyone, spends the tool, and gives two of the material.
        Assert.Equal("1500" + plant, await FindAsync(client, "1500"));
        Assert.StartsWith("2E00" + "00" + "03" + "01000000" + tool, await FindAsync(client, "2E00"));
        Assert.StartsWith("1F00" + "01000000" + "00000000" + "00000000" + "02000000", await FindAsync(client, "1F00"));
        Assert.Equal("7F00" + one, await FindAsync(client, "7F00"));
        Assert.Equal("1500" + plant, await FindAsync(other, "1500"));
        Assert.Equal("7F00" + one, await FindAsync(other, "7F00"));
        Inventory bag = new(_characters.Find(1)!, ServiceCatalog);
        Assert.Equal((2, 4), (bag.Count(Bag.Inventory, 1), bag.Count(Bag.Inventory, 6)));
        Assert.Equal((3, 4), (_characters.Find(1)!.Experience, _characters.Find(1)!.Spirit));

        // It grows again.
        Assert.StartsWith("1200" + plant + "F4010000", await FindAsync(client, "1200"));

        // Whoever moves gives up, and gets nothing.
        await AskAsync(client, GameDataRequest.Gather, plant + "0000" + "0300" + tool + noQuest);
        await FindAsync(client, "7E00");
        await AskAsync(client, GameDataRequest.Move, place + place + "0002" + "FF04" + "21" + "0000");
        Assert.Equal("7F00" + one, await FindAsync(client, "7F00"));
        Assert.Equal(4, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 6));
    }
}
