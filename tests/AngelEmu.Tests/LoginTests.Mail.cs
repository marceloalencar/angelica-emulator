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

/// <summary>Letters between characters.</summary>
public sealed partial class LoginTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PlayersSendMail(bool atMailbox)
    {
        await using RunningListener server = new(new ClientListener(
            0, Server, _accounts, _characters, [new(20, 1285, 219.6f, 1130)], TradeCatalog, NullLoggerFactory.Instance));
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: server.Port, prepare: character =>
        {
            character.Money = character.Id == 1 ? 1000 : 0;
            if (character.Id == 1)
                character.Items = $$"""[{"Bag":0,"Slot":0,"Template":3,"Count":1,"Data":"AQI=","Expires":{{End}}},{"Bag":0,"Slot":1,"Template":2,"Count":1}]""";
        });
        using TestClient _ = first, __ = second;
        await AskAsync(first, GameDataRequest.Greet, ServiceNpc);
        await AskAsync(second, GameDataRequest.Greet, ServiceNpc);

        // To itself, more money than there is with the postage, and an item that cannot be traded.
        Assert.StartsWith("=90751C" + "000000D6", await SendLetterAsync(FirstId, 0, 0, 0));
        Assert.StartsWith("=90751C" + "00000001", await SendLetterAsync(SecondId, 0, 0, 501));
        Assert.StartsWith("=90751C" + "000000D5", await SendLetterAsync(SecondId, 2, 1, 0));
        Assert.Equal("=90751C" + NoNumber + FirstId + NoNumber + "00000003" + "00000001" + NoNumber + "00000064", await SendLetterAsync(SecondId, 3, 0, 100));
        Assert.Equal("2E00" + "00" + "00" + "01000000" + "03000000" + "01", await FindAsync(first, "2E00"));
        Assert.Equal("=90690D" + SecondId + NoNumber + NoNumber + "00", await FindAsync(second, "=9069"));
        Assert.Equal(400, _characters.Find(1)!.Money);

        await SendMailPacketAsync(second, "906A", SecondId + NoNumber);
        string list = await FindAsync(second, "=906B");
        Assert.Contains(NoNumber + SecondId + NoNumber + "01" + "00" + FirstId + "00" + SecondId + Octets("Title"), list);
        Assert.EndsWith("07" + Octets("First"), list);
        await SendMailPacketAsync(second, "906C", SecondId + NoNumber + "00");
        string mail = await FindAsync(second, "=906D");
        Assert.EndsWith(Octets("First") + Octets("Hello") + "00000003" + NoNumber + "00000001" + "00000001" + "020102" + NoNumber + End.ToString("X8") + new string('0', 24) + "00000064", mail);

        // It keeps its attributes and its end, and the money comes later.
        await SendMailPacketAsync(second, "906E", SecondId + NoNumber + "00" + "02" + "00");
        Assert.Equal("=906F11" + NoNumber + "00" + "00000064" + NoNumber + NoNumber, await FindAsync(second, "=906F"));
        Assert.Contains($"\"Template\":3,\"Count\":1,\"Data\":\"AQI=\",\"Expires\":{End}", _characters.Find(2)!.Items);
        await SendMailPacketAsync(second, "906E", SecondId + NoNumber + "00" + "06" + "00");
        Assert.Equal("=906F11" + NoNumber + "00" + NoNumber + NoNumber + NoNumber, await FindAsync(second, "=906F"));
        Assert.Equal(100, _characters.Find(2)!.Money);
        await SendMailPacketAsync(second, "9072", SecondId + NoNumber + "00" + "01");
        Assert.Equal("=90730E" + NoNumber + SecondId + NoNumber + "00" + "01", await FindAsync(second, "=9073"));
        Mail stored = Assert.Single(_characters.ListMail(2));
        Assert.True(stored is { IsRead: true, IsKept: true, Money: 0, ItemTemplate: 0 });
        await SendMailPacketAsync(second, "9070", SecondId + NoNumber + "00");
        Assert.Equal("=90710D" + NoNumber + SecondId + NoNumber + "00", await FindAsync(second, "=9071"));
        Assert.Empty(_characters.ListMail(2));

        async Task<string> SendLetterAsync(string to, int template, int slot, int money)
        {
            await SendMailPacketAsync(first, "9074", FirstId + NoNumber + to + Octets("Title") + Octets("Hello") + template.ToString("X8")
                + (template == 0 ? 0 : 1).ToString("X8") + slot.ToString("X8") + money.ToString("X8") + "00" + "00" + "00");
            return await FindAsync(first, "=9075");
        }

        Task SendMailPacketAsync(TestClient client, string id, string body)
        {
            // There the number of the packet has four bytes, without the bit about its size.
            return !atMailbox ? SendPacketAsync(client, id, body) : AskAsync(client, GameDataRequest.NpcService, "19000000"
                + Convert.ToHexString(BitConverter.GetBytes(4 + body.Length / 2)) + id[2..] + "100000" + body);
        }
    }
}
