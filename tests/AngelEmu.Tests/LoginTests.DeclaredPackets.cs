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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

public sealed partial class LoginTests
{
    [Fact]
    public async Task ListsOfMissingFeaturesAreEmpty()
    {
        using TestClient client = await EnterWorldAsync("test", "First", 1);

        await client.SendAsync(client.Encrypt(new GetRanking(1, 3).ToBytes()));
        await FindAsync(client, "=" + Convert.ToHexString(new GetRankingReply(0, 1, 3, []).ToBytes()));

        // The same inside a game message, as the client sends some of them.
        byte[] packet = new GetArenaTeamRanking(1, 2, 6).ToBytes();
        PacketReader reader = new(packet);
        reader.ReadCompactUInt();
        ArenaOperationRequest carrier = new((int)PacketId.GetArenaTeamRanking, reader.ReadOctets().ToArray());
        await AskAsync(client, carrier.Id, Convert.ToHexString(carrier.ToRequest().Data));
        await FindAsync(client, "=" + Convert.ToHexString(new GetArenaTeamRankingReply(0, 1, 0, 6, []).ToBytes()));

        // Recorded from the 1.8.7 client, which asks for both when the character has a faction.
        await AskAsync(client, 0xD1, "9F160000" + "08000000" + "00000003" + "00000001");
        Assert.Equal("=96A017" + "00000000" + "00000003" + "00000001" + "00" + "00" + NoNumber + NoNumber + "00", await FindAsync(client, "=96A0"));
        await AskAsync(client, 0xD9, "43170000" + "0C000000" + "00000003" + "00000003" + "00000001");
        Assert.Equal("=97442D" + "00000001" + "00000003" + NoNumber + "00000001" + "00000003" + "00" + NoNumber + "00" + NoNumber
            + "00" + "00" + NoNumber + NoNumber + NoNumber + "00", await FindAsync(client, "=9744"));

        // What doesn't fit the format, has no answer or is unknown does not close the connection.
        PacketWriter damaged = new();
        damaged.WriteCompactUInt((uint)PacketId.GetRanking);
        damaged.WriteOctets([0]);
        await client.SendAsync(client.Encrypt(damaged.Written.ToArray()));
        await client.SendAsync(client.Encrypt(new SetCashPassword(1, [1, 2], 0).ToBytes()));
        await AskAsync(client, 0xDF, "FFFFFF7F");
        await AskAsync(client, 0xDF, "0100000005000000");
        await AskAsync(client, 0x2FFF, "00");
        await WaitUntilStoredAsync(client);
    }
}
