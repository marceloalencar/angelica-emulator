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
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

/// <summary>Factions, which the client also calls guilds or clans.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersHaveFactions()
    {
        await using RunningListener server = new(ListenWithServices());
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: server.Port, prepare: character =>
        {
            character.Level = 20;
            character.Money = 5_000_000;
        });
        using TestClient _ = first, __ = second;

        await AskAsync(first, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(first, GameDataRequest.NpcService, "12000000" + "12000000" + "01000000" + Octets("Heroes") + "00");
        Assert.StartsWith("=9196" + "1E" + "00000000" + Octets("Heroes") + "00000001" + FirstId, await FindAsync(first, "=9196"));
        // Everyone sees it.
        Assert.Equal("9900" + "01000000" + "01000000" + "02" + "0000000000000000", await FindAsync(first, "9900"));
        Assert.Equal("9900" + "01000000" + "01000000" + "02" + "0000000000000000", await FindAsync(second, "9900"));
        Assert.Equal(4_900_000, _characters.Find(1)!.Money);
        await SendPacketAsync(second, "92CE", SecondId + NoNumber + NoNumber + "01" + "00000001");
        Assert.Contains(SecondId + NoNumber + NoNumber + "00000001" + Octets("Heroes") + "00" + "0001", await FindAsync(second, "=92CF"));

        // Refuses, and then accepts.
        await SendPacketAsync(first, "92CC", FirstId + NoNumber + "00000001" + SecondId);
        Assert.EndsWith("80000001" + FirstId + NoNumber + "00000001" + Octets("Heroes") + Octets("First"), await FindAsync(second, "=92CD"));
        await SendPacketAsync(second, "92CD", FirstId + "00000070");
        Assert.Contains("00000070" + FirstId + NoNumber + SecondId, await FindAsync(first, "=9199"));
        await SendPacketAsync(second, "92CD", FirstId + "00000000");
        await SendPacketAsync(first, "92CC", FirstId + NoNumber + "00000001" + SecondId);
        await FindAsync(second, "=92CD");
        await SendPacketAsync(second, "92CD", FirstId + "00000000");
        Assert.Contains(NoNumber + FirstId + NoNumber + SecondId + FirstId + "00000001" + "00000014", await FindAsync(first, "=9199"));
        Assert.Contains(NoNumber + SecondId + NoNumber + SecondId + FirstId + "00000001" + "00000014", await FindAsync(second, "=9199"));
        Assert.Equal(FactionMember.Member, _characters.FindMember(2)!.Role);

        await SendPacketAsync(second, "92C3", "03" + "00" + NoNumber + Octets("Hi") + "00" + NoNumber);
        Assert.Equal("=92C310" + "03" + "00" + SecondId + Octets("Hi") + "00" + "00000014", await FindAsync(first, "=92C3"));

        // A member can't do much, and the master gives it a place.
        await AskFactionAsync(second, 2, Octets("Mine"));
        Assert.Contains("0000006B", await FindAsync(second, "=92C5"));
        await AskFactionAsync(second, 4, FirstId);
        Assert.Contains("0000006B", await FindAsync(second, "=92C5"));
        await AskFactionAsync(first, 5, SecondId + "03");
        Assert.EndsWith(NoNumber + SecondId + NoNumber + SecondId + "03" + FirstId, await FindAsync(second, "=919E"));
        Assert.Equal("9900" + "02000000" + "01000000" + "03" + "0000000000000000", await FindAsync(first, "9900" + "02000000" + "01000000" + "03"));
        await AskFactionAsync(second, 2, Octets("Welcome"));
        Assert.EndsWith(SecondId + Octets("Welcome"), await FindAsync(first, "=919C"));
        await AskFactionAsync(first, 14, SecondId + Octets("Friend"));
        Assert.EndsWith(SecondId + Octets("Friend") + FirstId, await FindAsync(second, "=91A4"));

        await AskFactionAsync(first, 13, NoNumber);
        string list = await FindAsync(first, "=9197");
        Assert.Contains(NoNumber + FirstId + NoNumber + Octets("Welcome") + "02" + FirstId + "14", list);
        Assert.Contains(Octets("Second") + Octets("Friend"), list);
        Assert.EndsWith("02" + FirstId + SecondId, list);

        await AskFactionAsync(second, 7, NoNumber);
        Assert.EndsWith(SecondId + "03", await FindAsync(first, "=919F"));
        await AskFactionAsync(first, 6, SecondId);
        Assert.EndsWith(SecondId, await FindAsync(second, "=919D"));
        // The master does not leave.
        await AskFactionAsync(second, 8, "00");
        Assert.Contains("0000006B", await FindAsync(second, "=92C5"));
        await AskFactionAsync(first, 8, "00");
        Assert.EndsWith(FirstId + "06", await FindAsync(second, "=91A0"));
        Assert.Equal("9900" + "01000000" + "00000000" + "00" + "0000000000000000", await FindAsync(second, "9900" + "01000000" + "00000000"));

        // It has to wait before entering another one.
        await SendPacketAsync(second, "92CC", SecondId + NoNumber + "00000001" + FirstId);
        Assert.Contains("000000A2", await FindAsync(second, "=92C5"));

        await AskAsync(second, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(second, GameDataRequest.NpcService, "12000000" + "08000000" + "0A000000" + "00000000");
        Assert.EndsWith(NoNumber + SecondId + NoNumber, await FindAsync(second, "=91A3"));
        Assert.Null(_characters.FindFaction(1));
        Assert.Null(_characters.FindMember(2));
    }

    [Fact]
    public async Task FactionsGrowAndNeedConditions()
    {
        await using RunningListener server = new(ListenWithServices());
        (TestClient client, TestClient other) = await EnterTogetherAsync(port: server.Port, prepare: character =>
        {
            character.Level = 19;
            character.Money = 2_100_000;
        });
        using TestClient _ = other;
        string create = "12000000" + "0B000000" + "01000000" + Octets("One");
        await AskAsync(client, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(client, GameDataRequest.NpcService, create);
        Assert.Contains("00000074", await FindAsync(client, "=9196"));
        Assert.Null(_characters.FindFaction(1));

        Assert.NotNull(_characters.TryCreateFaction("One", 1));
        Assert.Null(_characters.TryCreateFaction("ONE", 9));
        await AskAsync(client, GameDataRequest.NpcService, "12000000" + "08000000" + "0B000000" + "00000000");
        await FindAsync(client, "=91A1");
        Assert.Equal((1, 100_000), (_characters.FindFaction(1)!.Level, _characters.Find(1)!.Money));
        // Without money for the next level, and it can't end anymore.
        await AskAsync(client, GameDataRequest.NpcService, "12000000" + "08000000" + "0B000000" + "00000000");
        Assert.Contains("00000074", await FindAsync(client, "=92C5"));
        await AskAsync(client, GameDataRequest.NpcService, "12000000" + "08000000" + "0A000000" + "00000000");
        Assert.Contains("0000006B", await FindAsync(client, "=92C5"));
        client.Dispose();

        // The client knows its faction when it comes back.
        using TestClient again = await EnterAgainAsync("test", 1, server.Port);
        Assert.Equal("9900" + "01000000" + "01000000" + "02" + "0000000000000000", await FindAsync(again, "9900"));
    }

    private static Task AskFactionAsync(TestClient client, int operation, string content) =>
        SendPacketAsync(client, "92C4", operation.ToString("X8") + NoNumber + (content.Length / 2).ToString("X2") + content);
}
