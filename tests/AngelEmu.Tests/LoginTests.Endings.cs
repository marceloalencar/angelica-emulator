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
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>Items that only last for some time.</summary>
public sealed partial class LoginTests
{
    private const int End = 2_000_000_000;
    private const string EndNumber = "00943577"; // As in the messages of the game

    [Fact]
    public async Task ItemsDisappearWhenTheirTimeEnds()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character => character.Items = $$"""
            [{"Slot":0,"Template":1,"Count":2,"Expires":1000},{"Slot":1,"Template":1,"Count":3,"Expires":{{End}}},{"Slot":2,"Template":1,"Count":4},
            {"Bag":3,"Slot":0,"Template":1,"Count":5,"Expires":1000}]
            """);

        // The server looks every 5 seconds.
        for (int i = 0; i < 10 && !client.Pending.Any(m => m.StartsWith("2E00", StringComparison.Ordinal)); i++)
        {
            await Task.Delay(1000);
            await WaitUntilStoredAsync(client);
        }
        Assert.Equal("2E00" + "00" + "00" + "02000000" + "01000000" + "0D", await FindAsync(client, "2E00"));
        await WaitUntilStoredAsync(client);
        // Also the one of the storage, but the client did not open it.
        Assert.DoesNotContain(client.Pending, m => m.StartsWith("2E00", StringComparison.Ordinal));
        Inventory stored = new(_characters.Find(1)!, ServiceCatalog);
        Assert.Equal([(1, 3, End), (2, 4, 0)], stored[Bag.Inventory].Select(i => (i.Slot, i.Count, i.Expires)));
        Assert.Empty(stored[(Bag)3]);
    }

    [Fact]
    public async Task ItemsKeepTheirEndOnTheGround()
    {
        await using RunningListener server = new(ListenWithServices());
        using TestClient client = await EnterWorldAsync("test", "First", 1, port: server.Port, prepare: character =>
            character.Items = $$"""[{"Slot":0,"Template":1,"Count":2,"Expires":{{End}}},{"Slot":1,"Template":1,"Count":3}]""");

        await AskAsync(client, GameDataRequest.DropItem, "00" + "02000000");
        string item = (await FindAsync(client, "1200"))[4..12];
        await AskAsync(client, GameDataRequest.PickUpAll, "01000000" + item + "01000000");
        // Not with the ones that never end.
        Assert.Equal("1F00" + "01000000" + EndNumber + "00000000" + "02000000" + "02000000" + "00" + "00", await FindAsync(client, "1F00"));
    }
}
