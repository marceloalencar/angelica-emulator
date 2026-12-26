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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

public class ProtocolTests
{
    // Expected bytes recorded from the 2020 version of the server.
    [Fact]
    public void ServerPacketsKeepTheirFormat()
    {
        byte[] key = Convert.FromHexString("0102030405060708");
        ServerInfo server = new(Encoding.ASCII.GetBytes("30000d8925e9554fd5ce777da5c2496f7a"), false, true, true, true, 1.5);

        AssertPacket("013A100000005E0000000001020304050607080001050901" +
            "2233303030306438393235653935353466643563653737376461356332343936663761" + "0F",
            new Challenge(key, server));
        AssertPacket("02121000000000000000000000000000000000" + "00", new ServerKeyExchange(new byte[16]));
        AssertPacket("0511000000020B4C6F67696E206572726F722E", new ErrorInfo(ErrorInfo.LoginFailed, "Login error"));
        AssertPacket("041D0000000100000000000000000300000000FFFFFFFF0000000000000000", new OnlineAnnounce(1));
        AssertPacket("531100000000FFFFFFFF000000010000000000", new RoleListEnd(1));
    }

    [Theory]
    [InlineData(0u, "00")]
    [InlineData(0x7Fu, "7F")]
    [InlineData(0x80u, "8080")]
    [InlineData(0x3FFFu, "BFFF")]
    [InlineData(0x4000u, "C0004000")]
    [InlineData(0x1FFFFFFFu, "DFFFFFFF")]
    [InlineData(0x20000000u, "E020000000")]
    public void CompactUIntRoundTrips(uint value, string expected)
    {
        PacketWriter writer = new();
        writer.WriteCompactUInt(value);
        Assert.Equal(expected, Convert.ToHexString(writer.Written));

        Assert.True(CompactUInt.TryRead(writer.Written, out uint read, out int size));
        Assert.Equal((value, writer.Written.Length), (read, size));
        Assert.False(CompactUInt.TryRead(writer.Written[..^1], out _, out _));
    }

    [Fact]
    public void Rc4MatchesKnownVector()
    {
        byte[] data = Encoding.ASCII.GetBytes("Plaintext");
        new Rc4(Encoding.ASCII.GetBytes("Key")).Transform(data);
        Assert.Equal("BBF316E8D940AF0AD3", Convert.ToHexString(data));
    }

    [Fact]
    public void CompressedStreamCanBeDecompressed()
    {
        Random random = new(1);
        MppcCompressor compressor = new();
        MppcDecompressor decompressor = new();
        for (int i = 0; i < 500; i++)
        {
            // Few distinct values give long matches, many give literals.
            byte[] data = new byte[random.Next(i % 50 == 0 ? 40000 : 600)];
            int values = random.Next(1, 257);
            for (int j = 0; j < data.Length; j++)
                data[j] = (byte)(random.Next(values) + 256 - values);

            Assert.Equal(data, decompressor.Decompress(compressor.Compress(data)));
        }
    }

    [Fact]
    public void RepeatedDataShrinks()
    {
        Assert.InRange(new MppcCompressor().Compress(new byte[1000]).Length, 1, 10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(1000)]
    public void FramerSplitsPacketsHoweverTheyArrive(int chunkSize)
    {
        byte[] stream = Convert.FromHexString("5A01AA" + "5202BBCC" + "8123" + "00" + "5A00");
        PacketFramer framer = new();
        List<string> packets = [];
        foreach (byte[] chunk in stream.Chunk(chunkSize))
        {
            framer.Append(chunk);
            while (framer.TryRead(out RawPacket packet))
                packets.Add($"{(uint)packet.Id:X}:{Convert.ToHexString(packet.Body)}");
        }
        Assert.Equal(["5A:AA", "52:BBCC", "123:", "5A:"], packets);
    }

    [Fact]
    public void FramerDecryptsWhatFollowsThePacketThatEnabledEncryption()
    {
        byte[] second = [0x5A, 0x01, 0x07];
        new Rc4([1, 2, 3]).Transform(second);

        PacketFramer framer = new();
        framer.Append([0x03, 0x00, .. second]);
        Assert.True(framer.TryRead(out _));
        framer.EnableEncryption(new Rc4([1, 2, 3]));
        Assert.True(framer.TryRead(out RawPacket packet));
        Assert.Equal((PacketId.KeepAlive, 0x07), (packet.Id, packet.Body[0]));
    }

    [Fact]
    public void FramerRejectsHugePackets()
    {
        PacketFramer framer = new();
        framer.Append([0x03, 0xDF, 0xFF, 0xFF, 0xFF]);
        Assert.Throws<InvalidDataException>(() => framer.TryRead(out _));
    }

    [Fact]
    public void TruncatedPacketIsRejected()
    {
        Assert.Throws<InvalidDataException>(() => LoginRequest.Parse([4, (byte)'t', (byte)'e']));
    }

    private static void AssertPacket(string expected, ServerPacket packet)
    {
        Assert.Equal(expected, Convert.ToHexString(packet.ToBytes()));
    }
}
