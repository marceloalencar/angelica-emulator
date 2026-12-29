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

/// <summary>What game masters do with the client's console.</summary>
public sealed partial class LoginTests
{
    private void MakeGameMaster(string user)
    {
        using SQLite.SQLiteConnection database = new(_folder.File("test.db"));
        database.Execute("UPDATE User SET IsGameMaster = 1 WHERE name = ?", user);
    }

    [Fact]
    public async Task GameMastersCreateThings()
    {
        await using RunningListener server = new(ListenWithServices(new NpcSpawn(10, 1285, 219.6f, 1130, Health: 1000)));
        using (TestClient player = await EnterWorldAsync("test", "First", 1, port: server.Port))
        {
            // Only for them.
            await AskAsync(player, GameDataRequest.CreateItem, "01000000");
            await SendPacketAsync(player, "815E", FirstId + NoNumber);
            await AskAsync(player, GameDataRequest.DoubleExperience, "");
            await FindAsync(player, "D500");
            Assert.Equal(0, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 1));
        }

        MakeGameMaster("test");
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient second = await EnterWorldAsync("other", "Second", 2, port: server.Port);
        using TestClient first = await EnterAgainAsync("test", 1, server.Port);
        await AskAsync(first, GameDataRequest.CreateItem, "01000000");
        await SendPacketAsync(first, "815E", FirstId + NoNumber);
        Assert.Equal("=815F10" + FirstId + NoNumber + "00000002" + "00000002", await FindAsync(first, "=815F"));
        Assert.Equal(1, new Inventory(_characters.Find(1)!, ServiceCatalog).Count(Bag.Inventory, 1));

        // Two monsters that leave by themselves.
        await AskAsync(first, GameDataRequest.CreateMonsters, "0A000000" + "00000000" + "0200" + "0100" + "00000000");
        await FindAsync(second, "0900" + "02");
        await FindAsync(second, "0D00");
    }

    [Fact]
    public async Task GameMastersHideAndPunish()
    {
        await using RunningListener server = new(ListenWithServices());
        (await EnterWorldAsync("test", "First", 1, port: server.Port)).Dispose();
        MakeGameMaster("test");
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient second = await EnterWorldAsync("other", "Second", 2, port: server.Port);
        using TestClient first = await EnterAgainAsync("test", 1, server.Port);

        await AskAsync(first, GameDataRequest.ToggleInvincibility, "");
        Assert.Equal("AF00" + "01", await FindAsync(first, "AF00"));
        await AskAsync(first, GameDataRequest.ToggleInvisibility, "");
        Assert.Equal("B000" + "00", await FindAsync(first, "B000"));
        Assert.Equal("0D00" + "01000000", await FindAsync(second, "0D00"));
        await AskAsync(first, GameDataRequest.ToggleInvisibility, "");
        Assert.Equal("B000" + "01", await FindAsync(first, "B000"));
        Assert.StartsWith("0C00" + "01000000", await FindAsync(second, "0C00"));

        // Who is silenced says nothing.
        await AskAsync(first, GameDataRequest.CallPlayer, "02000000");
        await FindAsync(second, "0E00");
        await SendPacketAsync(first, "816A", FirstId + NoNumber + SecondId + "0000003C" + Octets("Spam"));
        Assert.Equal("=816B0C" + NoNumber + SecondId + "0000003C", await FindAsync(first, "=816B"));
        Assert.True(_characters.IsSilenced(2, 2));
        await SendPacketAsync(second, "4F", "00" + "00" + SecondId + NoNumber + Octets("Hidden") + "00");
        await SendPacketAsync(first, "4F", "09" + "00" + FirstId + NoNumber + Octets("Hello") + "00");
        string said = await FindAsync(second, "=50");
        Assert.Contains(Octets("Hello"), said);

        // Who is banned leaves, and does not come back.
        await SendPacketAsync(first, "8168", FirstId + NoNumber + SecondId + "0000003C" + Octets("Bye"));
        Assert.Equal("=816910" + NoNumber + FirstId + NoNumber + SecondId, await FindAsync(first, "=8169"));
        Assert.Equal("0D00" + "02000000", await FindAsync(first, "0D00"));
        Assert.True(_characters.IsBanned(2, 2));
        Assert.False(_characters.IsBanned(1, 1));
    }

    /// <summary>With the packets that the client's windows send.</summary>
    [Fact]
    public async Task GameMastersForbidThings()
    {
        await using RunningListener server = new(ListenWithServices());
        (await EnterWorldAsync("test", "First", 1, port: server.Port)).Dispose();
        MakeGameMaster("test");
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient second = await EnterWorldAsync("other", "Second", 2, port: server.Port);
        using TestClient first = await ConnectAsync(port: server.Port);
        await first.SendAsync(await first.LoginAsync("test", "secret"));
        await first.ReceiveAsync();

        // The client only offers the commands that it has the right to use.
        await first.SendAsync(first.Encrypt(Convert.FromHexString("46050000000100")));
        Assert.Equal("470C" + "00000000" + "07" + "0004050B646568", Convert.ToHexString(await first.ReceiveAsync()));
        await first.SendAsync(first.Encrypt(EnterWorld(1)));
        await FindAsync(first, "0400");

        // What was recorded, besides the characters.
        await SendPacketAsync(first, "817E", FirstId + NoNumber + "02" + SecondId + "00000009" + "29");
        Assert.Equal("=817F26" + NoNumber + FirstId + NoNumber + "01" + SecondId + "00000001" + new string('0', 32) + "29", await FindAsync(first, "=817F"));

        await SendPacketAsync(first, "816E", "65" + FirstId + NoNumber + SecondId + "0000003C" + Octets("Spam"));
        Assert.Equal("=816F0D" + NoNumber + "65" + FirstId + SecondId, await FindAsync(first, "=816F"));
        Assert.True(_characters.IsSilenced(2, 2));
        Assert.False(_characters.IsBanned(2, 2));

        // Without any time, it is forgiven.
        await SendPacketAsync(first, "816E", "65" + FirstId + NoNumber + SecondId + "00000000" + Octets("Sorry"));
        await FindAsync(first, "=816F");
        Assert.False(_characters.IsSilenced(2, 2));

        // It is not for the others.
        await SendPacketAsync(second, "816E", "64" + SecondId + NoNumber + FirstId + "0000003C" + Octets("Bye"));
        await AskAsync(second, GameDataRequest.DoubleExperience, "");
        await FindAsync(second, "D500");
        Assert.False(_characters.IsBanned(1, 1));

        await SendPacketAsync(first, "816E", "64" + FirstId + NoNumber + SecondId + "0000003C" + Octets("Bye"));
        Assert.Equal("=816F0D" + NoNumber + "64" + FirstId + SecondId, await FindAsync(first, "=816F"));
        Assert.Equal("0D00" + "02000000", await FindAsync(first, "0D00"));
        Assert.True(_characters.IsBanned(2, 2));
        Assert.Equal("4705" + "00000026" + "00", await SelectAgainAsync());

        // The client sends the character's number to punish the account too.
        const string ThirdId = "00000003";
        (await EnterWorldAsync("other", "Third", 3, port: server.Port)).Dispose();
        await SendPacketAsync(first, "8164", FirstId + NoNumber + ThirdId + "0000003C" + Octets("Spam"));
        await FindAsync(first, "=8165");
        Assert.True(_characters.IsSilenced(3, 2));
        Assert.False(_characters.IsSilenced(1, 1));
        Assert.False(_characters.IsAccountBanned(2));
        await SendPacketAsync(first, "8162", FirstId + NoNumber + ThirdId + "0000003C" + Octets("Bye"));
        await FindAsync(first, "=8163");
        Assert.True(_characters.IsAccountBanned(2));
        Assert.False(_characters.IsAccountBanned(3));
        Assert.Equal("4705" + "00000018" + "00", await SelectAgainAsync());

        async Task<string> SelectAgainAsync()
        {
            using TestClient again = await ConnectAsync(port: server.Port);
            await again.SendAsync(await again.LoginAsync("other", "secret"));
            await again.ReceiveAsync();
            await again.SendAsync(again.Encrypt(Convert.FromHexString("4605" + SecondId + "00")));
            return Convert.ToHexString(await again.ReceiveAsync());
        }
    }
}
