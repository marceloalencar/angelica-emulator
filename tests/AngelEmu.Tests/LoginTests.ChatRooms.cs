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
namespace AngelEmu.Tests;

/// <summary>Rooms that players create to talk.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersTalkInRooms()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first, __ = second;

        await SendPacketAsync(first, "80DB", FirstId + "00" + "001E" + "00" + NoNumber);
        Assert.StartsWith("=80DC0C" + "0098", await FindAsync(first, "=80DC"));
        await SendPacketAsync(first, "80DB", FirstId + Octets("Party") + "001E" + Octets("abc") + NoNumber);
        Assert.Equal("=80DC16" + "0000" + "0001" + Octets("Party") + "001E" + "01" + NoNumber, await FindAsync(first, "=80DC"));
        await SendPacketAsync(second, "80E4", "0000" + "00" + NoNumber);
        Assert.EndsWith("0000" + "01" + "0001" + Octets("Party") + Octets("First") + "0001" + "001E" + "01" + "00" + NoNumber, await FindAsync(second, "=80E5"));

        // It has a password. The one of the invitation is right.
        await SendPacketAsync(second, "80DF", "0001" + NoNumber + "00" + SecondId + "00" + NoNumber);
        Assert.Contains("009C" + "0001" + SecondId, await FindAsync(second, "=80E0"));
        await SendPacketAsync(first, "80DD", "0001" + NoNumber + FirstId + Octets("Second") + "00" + "0000" + "0000" + "00" + NoNumber);
        Assert.EndsWith("0001" + SecondId + FirstId + Octets("First") + Octets("Party") + "0001" + "001E" + Octets("abc") + NoNumber, await FindAsync(second, "=80DD"));
        await SendPacketAsync(second, "80DE", "0001" + SecondId + FirstId + "009B" + NoNumber);
        Assert.Equal("=80DE10" + "0001" + SecondId + FirstId + "009B" + NoNumber, await FindAsync(first, "=80DE"));
        await SendPacketAsync(second, "80DF", "0000" + NoNumber + Octets("first") + SecondId + Octets("abc") + NoNumber);
        Assert.EndsWith("0000" + "0001" + SecondId + Octets("Second") + "0001" + Octets("Party") + Octets("First") + "001E" + "01" + "01" + FirstId + Octets("First") + NoNumber,
            await FindAsync(second, "=80E0"));
        await FindAsync(first, "=80E0");

        // To everyone, and a secret.
        await SendPacketAsync(second, "80E3", "0001" + "00" + Octets("Hi") + SecondId + NoNumber + NoNumber);
        Assert.EndsWith(Octets("Hi") + SecondId + NoNumber + NoNumber, await FindAsync(first, "=80E3"));
        Assert.EndsWith(Octets("Hi") + SecondId + NoNumber + NoNumber, await FindAsync(second, "=80E3"));
        await SendPacketAsync(first, "80E3", "0001" + "00" + Octets("Psst") + FirstId + SecondId + NoNumber);
        Assert.EndsWith(Octets("Psst") + FirstId + SecondId + NoNumber, await FindAsync(second, "=80E3"));

        // Only the owner expels.
        await SendPacketAsync(second, "80E2", "0001" + FirstId + SecondId + NoNumber);
        await SendPacketAsync(first, "80E2", "0001" + SecondId + FirstId + NoNumber);
        Assert.Equal("=80E20E" + "0001" + SecondId + FirstId + NoNumber, await FindAsync(second, "=80E2"));
        Assert.Equal("=80E20E" + "0001" + SecondId + FirstId + NoNumber, await FindAsync(first, "=80E2"));

        // The room ends when the owner leaves, and the owner's client only closes it after the answer.
        await SendPacketAsync(second, "80DF", "0001" + NoNumber + "00" + SecondId + Octets("abc") + NoNumber);
        await FindAsync(second, "=80E0");
        await SendPacketAsync(first, "80E1", "0001" + FirstId + NoNumber);
        Assert.Equal("=80E10A" + "0001" + NoNumber + NoNumber, await FindAsync(first, "=80E1"));
        Assert.Equal("=80E10A" + "0001" + NoNumber + NoNumber, await FindAsync(second, "=80E1"));

        // The same when it leaves the game. Who entered with an invitation can receive another one at once.
        for (int i = 0; i < 2; i++)
        {
            await SendPacketAsync(first, "80DB", FirstId + Octets("Again") + "001E" + "00" + NoNumber);
            string room = (await FindAsync(first, "=80DC"))[11..15];
            await SendPacketAsync(first, "80DD", room + NoNumber + FirstId + Octets("Second") + "00" + "0000" + "0000" + "00" + NoNumber);
            await FindAsync(second, "=80DD");
            await SendPacketAsync(second, "80DF", room + NoNumber + "00" + SecondId + "00" + NoNumber);
            await FindAsync(second, "=80E0");
            if (i == 0)
                await SendPacketAsync(first, "80E1", room + FirstId + NoNumber);
            else
                first.Dispose();
            Assert.Equal("=80E10A" + room + NoNumber + NoNumber, await FindAsync(second, "=80E1"));
        }
        await SendPacketAsync(second, "80E4", "0000" + "00" + NoNumber);
        Assert.Equal("=80E508" + "0000" + "00" + "00" + NoNumber, await FindAsync(second, "=80E5"));
    }
}
