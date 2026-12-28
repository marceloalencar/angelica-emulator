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

namespace AngelEmu.Tests;

/// <summary>The list of friends, and what they write.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersMakeFriends()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first;

        await SendPacketAsync(first, "80CA", FirstId + NoNumber + Octets("Nobody") + NoNumber);
        Assert.StartsWith("=80CB0C" + "01", await FindAsync(first, "=80CB"));
        await SendPacketAsync(first, "80CA", FirstId + NoNumber + Octets("Second") + NoNumber);
        Assert.Equal("=80CC17" + "80000001" + FirstId + Octets("First") + NoNumber, await FindAsync(second, "=80CC"));
        await SendPacketAsync(second, "80CC", FirstId + "01");
        Assert.StartsWith("=80CB0C" + "02", await FindAsync(first, "=80CB"));
        await SendPacketAsync(first, "80CA", FirstId + SecondId + Octets("Second") + NoNumber);
        await FindAsync(second, "=80CC");
        await SendPacketAsync(second, "80CC", FirstId + "00");
        string added = await FindAsync(first, "=80CB");
        Assert.StartsWith("=80CB18" + "00" + SecondId, added);
        Assert.EndsWith("00" + Octets("Second") + NoNumber, added);

        // The other one can ask back right after it accepts, and the client does not send the name then.
        await SendPacketAsync(second, "80CA", SecondId + FirstId + "00" + NoNumber);
        Assert.Equal("=80CC19" + "80000002" + SecondId + Octets("Second") + NoNumber, await FindAsync(first, "=80CC"));
        await SendPacketAsync(first, "80CC", SecondId + "00");
        Assert.StartsWith("=80CB16" + "00" + FirstId, await FindAsync(second, "=80CB"));
        await SendPacketAsync(first, "80CA", FirstId + SecondId + Octets("Second") + NoNumber);
        Assert.StartsWith("=80CB0C" + "07", await FindAsync(first, "=80CB"));

        // The clients ask each other about the friends, and answer without the name.
        await SendPacketAsync(second, "60", "04" + "2B" + Octets("Second") + SecondId + Octets("First") + FirstId + Octets("R") + "00" + "00000004" + NoNumber);
        Assert.Contains(Octets("R"), await FindAsync(first, "=60"));
        await FindAsync(second, "=60");
        await SendPacketAsync(first, "60", "04" + "00" + Octets("First") + FirstId + "00" + SecondId + Octets("L30") + "00" + "00000001" + NoNumber);
        Assert.EndsWith("04" + "00" + Octets("First") + FirstId + Octets("Second") + SecondId + Octets("L30") + "00" + "00000001" + NoNumber,
            await FindAsync(second, "=60"));
        await FindAsync(first, "=60");

        // A group, which it enters, and a note.
        await SendPacketAsync(first, "80D0", FirstId + "05" + Octets("Guild") + NoNumber);
        Assert.Equal("=80D115" + "00" + FirstId + "05" + Octets("Guild") + NoNumber, await FindAsync(first, "=80D1"));
        await SendPacketAsync(first, "80D2", "05" + FirstId + SecondId + NoNumber);
        Assert.Equal("=80D30E" + "00" + "05" + FirstId + SecondId + NoNumber, await FindAsync(first, "=80D3"));
        await SendPacketAsync(first, "80EC", FirstId + SecondId + Octets("Note") + NoNumber);
        Assert.Equal("=80ED16" + "00" + FirstId + SecondId + Octets("Note") + NoNumber, await FindAsync(first, "=80ED"));

        // The first one of the list is online, and there is nothing about who is not.
        await SendPacketAsync(first, "80CE", FirstId + NoNumber);
        Assert.EndsWith("05" + Octets("Second") + "02" + "0001" + NoNumber, await FindAsync(first, "=80CF"));
        second.Dispose();
        Assert.Equal("=80D609" + SecondId + "00" + NoNumber, await FindAsync(first, "=80D6"));
        await SendPacketAsync(first, "80CE", FirstId + NoNumber);
        string list = await FindAsync(first, "=80CF");
        Assert.Contains(FirstId + "01" + "05" + Octets("Guild") + "01" + SecondId, list);
        Assert.EndsWith("05" + Octets("Second") + "00" + NoNumber, list);
        Assert.Contains(Octets("Note"), await FindAsync(first, "=80E6"));

        // What it writes now waits for the other one.
        await SendPacketAsync(first, "60", "08" + "00" + Octets("First") + FirstId + Octets("Second") + SecondId + Octets("Hello") + "00" + "00000001" + NoNumber);
        Assert.Contains(Octets("Hello"), await FindAsync(first, "=60"));
        using TestClient again = await EnterAgainAsync("other", 2);
        Assert.Equal("=80D609" + SecondId + "01" + NoNumber, await FindAsync(first, "=80D6"));
        await SendPacketAsync(again, "80D9", SecondId + NoNumber);
        Assert.EndsWith("00" + "01" + "02" + Octets("First") + FirstId + Octets("Second") + SecondId + Octets("Hello") + SecondId + NoNumber, await FindAsync(again, "=80DA"));
        await SendPacketAsync(again, "80D9", SecondId + NoNumber);
        Assert.EndsWith("00" + "00" + SecondId + NoNumber, await FindAsync(again, "=80DA"));

        await SendPacketAsync(first, "80D0", FirstId + "05" + "00" + NoNumber);
        Assert.Equal("=80D10B" + "00" + FirstId + "05" + "00" + NoNumber, await FindAsync(first, "=80D1"));
        await SendPacketAsync(first, "80D4", FirstId + SecondId + NoNumber);
        Assert.Equal("=80D50D" + "00" + FirstId + SecondId + NoNumber, await FindAsync(first, "=80D5"));
        await SendPacketAsync(first, "80CE", FirstId + NoNumber);
        Assert.EndsWith(FirstId + "00" + "00" + "00" + NoNumber, await FindAsync(first, "=80CF"));
    }

    private static string Octets(string text) => (text.Length * 2).ToString("X2") + Convert.ToHexString(Encoding.Unicode.GetBytes(text));

    /// <summary>With a character that already exists, near another. The message about who is near remains to be found.</summary>
    private async Task<TestClient> EnterAgainAsync(string user, int id, int? port = null)
    {
        TestClient client = await ConnectAsync(port: port);
        await client.SendAsync(await client.LoginAsync(user, "secret"));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(Convert.FromHexString("4605" + id.ToString("X8") + "00")));
        await client.ReceiveAsync();
        await client.SendAsync(client.Encrypt(EnterWorld(id)));
        client.Pending.Enqueue(await FindAsync(client, "0400"));
        return client;
    }
}
