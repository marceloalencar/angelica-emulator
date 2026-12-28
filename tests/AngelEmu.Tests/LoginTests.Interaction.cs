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
using AngelEmu.Protocol.Packets;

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
        await AskAsync(first, GameDataRequest.DisablePvp, "");
        Assert.Equal("1900" + "2F000000", await FindAsync(first, "1900")); // Not right after a fight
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
