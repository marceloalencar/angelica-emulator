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
using System.Buffers.Binary;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

/// <summary>What players do together.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersFormTeams()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync(withNpcs: true);
        using TestClient _ = first, __ = second;

        // Refused first, and then accepted.
        await AskAsync(first, GameDataRequest.InviteToTeam, "02000000");
        string invitation = await FindAsync(second, "3900");
        Assert.Equal("3900" + "01000000", invitation[..12]);
        Assert.EndsWith("0100", invitation);
        await AskAsync(second, GameDataRequest.RefuseTeamInvitation, "01000000");
        Assert.Equal("3A00" + "02000000", await FindAsync(first, "3A00"));
        await AskAsync(second, GameDataRequest.AcceptTeamInvitation, invitation[4..20]);
        Assert.Equal("1900" + "0D000000", await FindAsync(second, "1900")); // Not invited anymore

        await AskAsync(first, GameDataRequest.InviteToTeam, "02000000");
        invitation = await FindAsync(second, "3900");
        await AskAsync(first, GameDataRequest.InviteToTeam, "02000000");
        Assert.Equal("1900" + "0C000000", await FindAsync(first, "1900"));
        await AskAsync(second, GameDataRequest.AcceptTeamInvitation, invitation[4..20]);
        Assert.Equal("3B00" + "01000000" + "0100", await FindAsync(first, "3B00"));
        Assert.Equal("3E00" + "02000000", await FindAsync(first, "3E00"));
        Assert.Equal("3B00" + "01000000" + "0100", await FindAsync(second, "3B00"));
        Assert.Equal("9300" + "01000000" + "01", await FindAsync(second, "9300"));
        string team = await FindAsync(second, "4000");
        Assert.Equal("4000" + "0202" + "01000000" + "01000000" + "0100" + "00" + "00", team[..32]);
        Assert.Equal((2 + 6 + 2 * 42) * 2, team.Length);
        Assert.Equal("7F02" + "02000000" + "01000000" + "00000000" + "02000000" + "01000000", await FindAsync(second, "7F02"));

        await AskAsync(first, GameDataRequest.TeamPositions, "0100" + "02000000");
        Assert.Equal("4100" + "02000000" + "0080A044" + "9A995B43" + "00408D44" + "01000000" + "01", await FindAsync(first, "4100"));
        await AskAsync(second, GameDataRequest.ShowPositionToTeam, "");
        Assert.StartsWith("4100" + "02000000", await FindAsync(first, "4100"));
        await AskAsync(first, GameDataRequest.MoveInTeam, "00000000" + "05000000");
        Assert.Equal("7F02" + "02000000" + "01000000" + "05000000" + "02000000" + "01000000", await FindAsync(second, "7F02"));

        await AskAsync(first, GameDataRequest.ChangePickUpMode, "00000000");
        Assert.Equal("7D02" + "00000000" + "01000000" + "01000000", await FindAsync(second, "7D02"));
        await AskAsync(second, GameDataRequest.VoteOnPickUpMode, "01" + "00000000" + "01000000");
        Assert.Equal("7E02" + "00000000" + "00000000", await FindAsync(first, "7E02"));

        // The monster at 1287 gives 10 of experience and 2 of spirit, which they share.
        string monster = Convert.ToHexString(BitConverter.GetBytes(0x84100001));
        await AskAsync(first, GameDataRequest.SelectTarget, monster);
        await FindAsync(first, "3400");
        await AskAsync(second, GameDataRequest.SelectTargetOf, "01000000");
        Assert.Equal("3400" + monster, await FindAsync(second, "3400"));
        await AskAsync(first, GameDataRequest.Attack, "00");
        Assert.Equal("2400" + "05000000" + "01000000", await FindAsync(first, "2400"));
        Assert.Equal("2400" + "05000000" + "01000000", await FindAsync(second, "2400"));

        // What it says also comes back to who said it.
        await SendPacketAsync(second, "4F", "02" + "FF" + SecondId + NoNumber + Octets("Hello") + "00");
        string said = "=5016" + "02" + "FF" + SecondId + Octets("Hello") + "00" + "00000001";
        Assert.Equal(said, await FindAsync(first, "=50"));
        Assert.Equal(said, await FindAsync(second, "=50"));

        await AskAsync(first, GameDataRequest.ChangeTeamLeader, "02000000");
        Assert.Equal("C700" + "01000000" + "02000000", await FindAsync(first, "C700"));
        await AskAsync(second, GameDataRequest.KickFromTeam, "01000000");
        Assert.Equal("3D00" + "02000000" + "0100", await FindAsync(first, "3D00"));
        Assert.Equal("3D00" + "02000000" + "0200", await FindAsync(second, "3D00")); // Nobody else is there

        // Without a team, nobody receives the first one.
        await SendPacketAsync(second, "4F", "02" + "FF" + SecondId + NoNumber + Octets("Alone") + "00");
        await SendPacketAsync(second, "4F", "00" + "FF" + SecondId + NoNumber + Octets("Hello") + "00");
        Assert.StartsWith("=5016" + "00" + "FF" + SecondId + Octets("Hello"), await FindAsync(first, "=50"));
    }

    [Fact]
    public async Task PlayersAskToJoinTeams()
    {
        (TestClient first, TestClient second) = await EnterTogetherAsync();
        using TestClient _ = first, __ = second;
        Assert.True(_accounts.TryCreate("another", Hash("secret")));
        using TestClient third = await EnterWorldAsync("another", "Third", 3);

        await AskAsync(third, GameDataRequest.AskToJoinTeam, "01000000");
        Assert.Equal("1900" + "0B000000", await FindAsync(third, "1900")); // There is no team yet
        await AskAsync(first, GameDataRequest.InviteToTeam, "02000000");
        await AskAsync(second, GameDataRequest.AcceptTeamInvitation, (await FindAsync(second, "3900"))[4..20]);
        await FindAsync(first, "3E00");

        // The leader answers, even when someone else was asked.
        await AskAsync(third, GameDataRequest.AskToJoinTeam, "02000000");
        Assert.Equal("9400" + "03000000", await FindAsync(first, "9400"));
        await AskAsync(first, GameDataRequest.AnswerTeamJoinRequest, "03000000" + "00");
        Assert.Equal("1900" + "26000000", await FindAsync(third, "1900"));
        await AskAsync(third, GameDataRequest.AskToJoinTeam, "01000000");
        await FindAsync(first, "9400");
        await AskAsync(first, GameDataRequest.AnswerTeamJoinRequest, "03000000" + "01");
        Assert.Equal("3E00" + "03000000", await FindAsync(second, "3E00"));

        await AskAsync(second, GameDataRequest.LeaveTeam, "");
        Assert.Equal("3D00" + "01000000" + "0000", await FindAsync(second, "3D00"));
        Assert.Equal("3C00" + "01000000" + "02000000" + "0000", await FindAsync(third, "3C00"));

        // Without its leader, the team ends.
        first.Dispose();
        Assert.Equal("3D00" + "01000000" + "0200", await FindAsync(third, "3D00"));
    }

    /// <summary>Two characters, 1 and 2, in the same place.</summary>
    private async Task<(TestClient First, TestClient Second)> EnterTogetherAsync(
        bool withNpcs = false, int? port = null, Action<AngelEmu.Persistence.Character>? prepare = null)
    {
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        TestClient first = await EnterWorldAsync("test", "First", 1, withNpcs, port, prepare);
        TestClient second = await EnterWorldAsync("other", "Second", 2, withNpcs, port, prepare);
        await FindAsync(first, "1100");
        await FindAsync(second, "0400");
        return (first, second);
    }

    /// <summary>
    /// Waits for a message or packet that starts with this, and keeps the others for later. The packets that are not
    /// messages of the game start with =.
    /// </summary>
    private static async Task<string> FindAsync(TestClient client, string start)
    {
        while (true)
        {
            string? found = null;
            for (int i = client.Pending.Count; i > 0; i--)
            {
                string message = client.Pending.Dequeue();
                if (found == null && message.StartsWith(start, StringComparison.Ordinal))
                    found = message;
                else
                    client.Pending.Enqueue(message);
            }
            if (found != null)
                return found;

            byte[] packet = await client.ReceiveAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.NotEmpty(packet);
            if (packet[0] != 0)
            {
                client.Pending.Enqueue("=" + Convert.ToHexString(packet));
                continue;
            }
            PacketReader container = new(new PacketReader(packet.AsSpan(1)).ReadOctets());
            while (container.Remaining > 0)
            {
                Assert.Equal(0x22, container.ReadByte());
                client.Pending.Enqueue(Convert.ToHexString(new PacketReader(container.ReadOctets()).ReadOctets()));
            }
        }
    }

    private static Task AskAsync(TestClient client, ushort message, string content)
    {
        return client.SendAsync(client.Encrypt(GameMessage(BinaryPrimitives.ReverseEndianness((ushort)(message ^ 0x25B)).ToString("X4") + content)));
    }
}
