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
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>What one player does with another.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersDuelWithoutDying()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first, __ = second;

        await AskAsync(first, GameDataRequest.AskToDuel, "02000000");
        Assert.Equal("D600" + "01000000", await FindAsync(second, "D600"));
        await AskAsync(second, GameDataRequest.AnswerDuel, "01000000" + "02000000");
        Assert.Equal("D700" + "02000000" + "02000000", await FindAsync(first, "D700"));

        await AskAsync(first, GameDataRequest.AskToDuel, "02000000");
        await FindAsync(second, "D600");
        await AskAsync(second, GameDataRequest.AnswerDuel, "01000000" + "00000000");
        Assert.Equal("D800" + "02000000" + "03000000", await FindAsync(first, "D800"));
        Assert.Equal("D800" + "01000000" + "03000000", await FindAsync(second, "D800"));
        Assert.Equal("DA00" + "02000000", await FindAsync(first, "DA00"));
        Assert.Equal("DA00" + "01000000", await FindAsync(second, "DA00"));
        Assert.Equal("E500" + "01000000", await FindAsync(second, "E500"));

        // The loser stays with 1 of health.
        await AskAsync(first, GameDataRequest.SelectTarget, "02000000");
        await FindAsync(first, "3400");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.StartsWith("1800" + "02000000", await FindAsync(first, "1800"));
        Assert.StartsWith("1A00" + "01000000", await FindAsync(second, "1A00"));
        // Each one is told about its own end and about the other's.
        foreach (TestClient client in new[] { first, second })
        {
            await FindAsync(client, "DB00" + "01000000");
            await FindAsync(client, "DB00" + "02000000");
            Assert.Equal("DC00" + "01000000" + "02000000" + "01", await FindAsync(client, "DC00"));
        }
        Assert.DoesNotContain(second.Pending, m => m.StartsWith("1C00", StringComparison.Ordinal));

        // One of them leaves before the next one starts.
        await AskAsync(first, GameDataRequest.AskToDuel, "02000000");
        await FindAsync(second, "D600");
        await AskAsync(second, GameDataRequest.AnswerDuel, "01000000" + "00000000");
        await FindAsync(first, "D800");
        second.Dispose();
        Assert.Equal("D900" + "02000000", await FindAsync(first, "D900"));
        await FindAsync(first, "DB00" + "01000000");
        Assert.DoesNotContain(first.Pending, m => m.StartsWith("DC00", StringComparison.Ordinal));
    }

    [Fact]
    public async Task PlayersWhoAcceptItAttackEachOther()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first, __ = second;

        // Both must accept it.
        await AskAsync(first, GameDataRequest.EnablePvp, "");
        Assert.Equal("B700" + "01000000" + "01", await FindAsync(second, "B700"));
        await AskAsync(first, GameDataRequest.SelectTarget, "02000000");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.Equal("1700" + "00000000", await FindAsync(first, "1700"));

        await AskAsync(second, GameDataRequest.EnablePvp, "");
        await FindAsync(first, "B70002");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.StartsWith("1C00" + "01000000", await FindAsync(second, "1C00"));
        Assert.Equal("1B00" + "01000000" + "02000000", await FindAsync(first, "1B00"));
        Assert.Equal("7500" + "01000000", await FindAsync(second, "7500")); // The name of who attacks first changes
        await AskAsync(first, GameDataRequest.DisablePvp, "");
        Assert.Equal("1900" + "2F000000", await FindAsync(first, "1900")); // Not right after a fight
    }

    [Fact]
    public async Task PlayersAreProtectedInSafeZonesAndKillersAreMarked()
    {
        GameCatalog catalog = new(new CharacterRules(FastClass, []), new Dictionary<int, ItemInfo>(), new Dictionary<int, MonsterInfo>(), new Dictionary<int, NpcServices>(), [])
        {
            SafeZones = [new SafeZone([new(1275, 0, 1100), new(1290, 0, 1100), new(1290, 0, 1160), new(1275, 0, 1160)])]
        };
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters, [], catalog, NullLoggerFactory.Instance));
        (TestClient first, TestClient second) = await EnterTogetherAsync(port: server.Port, prepare: character => character.Health = 10);
        using TestClient _ = first, __ = second;

        Assert.Equal("A400" + "01000000", await FindAsync(first, "A400"));
        await FindAsync(second, "A400");
        await AskAsync(first, GameDataRequest.EnablePvp, "");
        await AskAsync(second, GameDataRequest.EnablePvp, "");
        await FindAsync(first, "B70002");
        await AskAsync(first, GameDataRequest.SelectTarget, "02000000");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.Equal("1700" + "00000000", await FindAsync(first, "1700"));

        // One outside is not enough. The client asks again when it comes back.
        await MoveAsync(first, 1295);
        Assert.Equal("A500" + "01000000", await FindAsync(first, "A500"));
        await AskAsync(first, GameDataRequest.EnterSafeZone, "01000000");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.Equal("1700" + "00000000", await FindAsync(first, "1700"));
        await MoveAsync(first, 1285);
        Assert.DoesNotContain(first.Pending, m => m.StartsWith("A400", StringComparison.Ordinal));
        await AskAsync(first, GameDataRequest.EnterSafeZone, "01000000");
        await FindAsync(first, "A400");

        await MoveAsync(first, 1295);
        await MoveAsync(second, 1295);
        await FindAsync(second, "A500");
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.Equal("7500" + "01000000", await FindAsync(second, "7500"));
        Assert.Equal("7600" + "01000000" + "00", await FindAsync(second, "7600"));
        await FindAsync(first, "7600");
        Assert.InRange(ReadTime(await FindAsync(first, "E600")), 3500, 3600);

        // It does not help to leave. The others also still see it.
        await LeaveWorldAsync(first);
        first.Dispose();
        Assert.Equal(1, _characters.Find(1)!.Murders);
        using TestClient again = await EnterAgainAsync("test", 1, server.Port);
        Assert.Equal("B700" + "01000000" + "01", await FindAsync(again, "B700"));
        Assert.Equal("7600" + "01000000" + "00", await FindAsync(again, "7600"));
        Assert.InRange(ReadTime(await FindAsync(again, "E600")), 3400, 3600);
        await FindAsync(second, "7600");
        await AskAsync(again, GameDataRequest.DisablePvp, "");
        Assert.Equal("1900" + "2F000000", await FindAsync(again, "1900"));

        static int ReadTime(string message) => BitConverter.ToInt32(Convert.FromHexString(message[4..]));

        static Task MoveAsync(TestClient client, float x)
        {
            string place = string.Concat(new[] { x, 219.6f, 1130 }.Select(v => Convert.ToHexString(BitConverter.GetBytes(v))));
            return AskAsync(client, GameDataRequest.Move, place + place + "00026807280200");
        }
    }

    [Fact]
    public async Task PlayersCarryOthers()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first, __ = second;

        await AskAsync(first, GameDataRequest.OfferToCarry, "00000000" + "02000000");
        Assert.Equal("DE00" + "00000000" + "01000000", await FindAsync(second, "DE00"));
        await AskAsync(second, GameDataRequest.AnswerCarryInvitation, "00000000" + "01000000" + "01000000");
        Assert.Equal("E000" + "00000000" + "02000000" + "01000000", await FindAsync(first, "E000"));

        await AskAsync(second, GameDataRequest.AskToBeCarried, "00000000" + "01000000");
        Assert.Equal("DD00" + "00000000" + "02000000", await FindAsync(first, "DD00"));
        await AskAsync(first, GameDataRequest.AnswerCarryRequest, "00000000" + "02000000" + "00000000");
        string carrying = "E100" + "00000000" + "01000000" + "02000000" + new string('0', 64);
        Assert.Equal(carrying, await FindAsync(first, "E100"));
        Assert.Equal(carrying, await FindAsync(second, "E100"));

        // Who is carried goes along, even too far to see where it was, and can walk from there.
        await first.SendAsync(first.Encrypt(GameMessage(StopAt(1384))));
        await first.SendAsync(first.Encrypt(GameMessage(StopAt(1434))));
        await AskAsync(first, GameDataRequest.StopCarrying, "");
        Assert.Equal("E200" + "02000000", await FindAsync(second, "E20002"));
        Assert.Equal("E200" + "01000000", await FindAsync(second, "E20001"));
        Assert.DoesNotContain(second.Pending, m => m.StartsWith("0D00", StringComparison.Ordinal));
        await second.SendAsync(second.Encrypt(GameMessage(StopAt(1440))));
        Assert.StartsWith("2300" + "02000000" + "0000B444", await FindAsync(first, "2300"));
    }

    [Fact]
    public async Task PlayersShareEmotes()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first;

        await AskAsync(first, GameDataRequest.ShareEmote, "1D00" + "02000000");
        Assert.Equal("9700" + "01000000" + "02000000" + "1D00", await FindAsync(first, "9700"));
        Assert.Equal("9700" + "01000000" + "02000000" + "1D00", await FindAsync(second, "9700"));

        // Who arrives later still sees the pose.
        await AskAsync(first, GameDataRequest.Pose, "0500");
        Assert.Equal("7100" + "01000000" + "0500", await FindAsync(second, "7100"));
        second.Dispose();
        await FindAsync(first, "0D00");
        Assert.True(_accounts.TryCreate("another", Hash("secret")));
        using TestClient third = await EnterWorldAsync("another", "Third", 3);
        Assert.Equal("9500" + "01000000" + "0500", await FindAsync(third, "9500"));
    }
}
