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
        AssertPacket("02121000000000000000000000000000000000" + "00", new ServerKeyExchange(new byte[16]));
        AssertPacket("0511000000020B4C6F67696E206572726F722E", new ErrorInfo(ErrorInfo.LoginFailed, "Login error"));
        AssertPacket("041D0000000100000000000000000300000000FFFFFFFF0000000000000000", new OnlineAnnounce(1));
        AssertPacket("531100000000FFFFFFFF000000010000000000", RoleListReply.End(1));
    }

    // Recorded from a 1.8.7 server, except for two values that are ours: the
    // server load (0 instead of 0x0B) and the authentication method (1 instead of 0).
    [Fact]
    public void ChallengeMatchesVersion187()
    {
        byte[] key = Convert.FromHexString("6EC94163459FE622");
        ServerInfo server = new(Encoding.ASCII.GetBytes("3000025aed6b209f9e6b06a9246aa253b6x"), true, true, true, true, 5);

        AssertPacket("013C10" + "00" + "0000" + "DE" + "00000000" + "6EC94163459FE622" + "00010807" + "01" +
            "233330303030323561656436623230396639653662303661393234366161323533623678" + "32" + "00",
            new Challenge(key, server));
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

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(1024)]
    public void CompressedStreamCanArriveInParts(int size)
    {
        Random random = new(2);
        MppcCompressor compressor = new();
        MppcDecompressor decompressor = new();
        for (int i = 0; i < 20; i++)
        {
            byte[] data = new byte[random.Next(6000)];
            int values = random.Next(1, 257);
            for (int j = 0; j < data.Length; j++)
                data[j] = (byte)(random.Next(values) + 256 - values);

            List<byte> received = [];
            foreach (byte[] part in compressor.Compress(data).Chunk(size))
                received.AddRange(decompressor.DecompressPart(part));
            Assert.Equal(data, received);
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

    [Fact]
    public void QuestsAreWrittenAsTheClientReadsThem()
    {
        DateTimeOffset time = DateTimeOffset.FromUnixTimeSeconds(0x01020304);
        QuestsData quests = new(
            [
                new ActiveQuest(0x100, time, Weight: 3)
                {
                    Parts = [new ActiveQuest(0x101, time) { Progress = [7, 8] }, new ActiveQuest(0x102, time)],
                },
                new ActiveQuest(0x200, time, IsHidden: true),
            ],
            [new FinishedQuest(0x301, Failed: true), new FinishedQuest(0x300, Times: 2)],
            [new QuestTime(0x400, time)]);

        string end = "02" + "04030201" + "0000" + "0000000000000000";
        string noProgress = "00000000000000000000" + "00";
        string body = "6900" +
            "88000000" + "04" + "04" + "0100" + "01" + "00" + "01" + "00" +
                "0001" + "FFFFFF01" + end + noProgress +
                "0101" + "00FF02FF" + end + "07000800000000000000" + "00" +
                "0201" + "0001FFFF" + end + noProgress +
                "0002" + "FFFFFFFF" + end + noProgress +
            "0C000000" + "0200" + "0100" + "00030002" + "01030100" +
            "08000000" + "0100" + "0004" + "04030201" +
            "02000000" + "0000" +
            "00000000";
        Assert.EndsWith(body, Convert.ToHexString(new GameDataPacket(quests).ToBytes()));
    }

    // As recorded, with other characters, names and times. LoginTests has the sizes of the ones that only have constants.
    [Fact]
    public void GameMessagesKeepTheRecordedLayout()
    {
        DateTimeOffset time = DateTimeOffset.FromUnixTimeSeconds(0x01020304);
        const string one = "01000000", two = "02000000", at = "04030201", zeros = "00000000";

        AssertMessage("1500" + "010000C0", new GroundItemGoneData(unchecked((int)0xC0000001)));
        AssertMessage("1900" + "10000000", new RefusedData(RefusalReason.NotEnoughMoney));
        AssertMessage("2A00" + "02" + "03" + "14000000" + "FFFFFFFF" + two + zeros + "05000000" + "FFFFFFFF",
            new BagContentData(Bag.Quest, 3, [new BagItem(1, 2, 5, [])]));
        AssertMessage("2A00" + "02" + "03" + "14000000" + "FFFFFFFF" + two + at + "05000000" + "FFFFFFFF",
            new BagContentData(Bag.Quest, 3, [new BagItem(1, 2, 5, []) { Expires = 0x01020304 }]));
        AssertMessage("4300" + "3412" + one + "1000000000000000" + "2000000000000000" + two + "0000",
            new EquipmentChangedData(1, 0x1234, new Dictionary<int, WornItem> { [4] = new(2) }, [5]));
        AssertMessage("A000" + one + two, new QuestCultivationData(1, 2));
        AssertMessage("AB00" + one + "61" + "04" + "41004200", new StallNameData(1, 0x61, "AB"));
        AssertMessage("BA00" + "0100" + "2000" + "00000000" + "30750000", new CooldownsData((32, TimeSpan.Zero, TimeSpan.FromSeconds(30))));
        AssertMessage("CE00" + one + two + "03000000" + "04000000" + "05000000" + "06000000", new MapFilesData(1, 2, 3, 4, 5, 6));
        AssertMessage("D000" + "03" + "10000000" + "01", new StorageSizeData(3, 16));
        AssertMessage("0501" + "02" + at + "3C000000" + "00", new SafeLockData(2, time, TimeSpan.FromMinutes(1)));
        AssertMessage("0D01" + one + two + "F703" + "0000" + "01", new GenieSkillCastData(1, 2, 1015, 1));
        AssertMessage("1F01" + new string('0', 26) + "0A000000", new MultipleExperienceStateData());
        AssertMessage("4101" + "EE030000" + one + "EE030000" + "581B0000" + "C4090000", new ForcesData(1006, new ForceStanding(1006, 7000, 2500)));
        AssertMessage("4B01" + "0100" + "80700000" + two, new ProfitTimeData(TimeSpan.FromHours(8)));
        AssertMessage("6B01" + one + two + zeros + "6E06" + "5D07", new TitlesData(1, [0x66E, 0x75D]));
        AssertMessage("6E01" + new string('0', 18) + at + "0000000100", new DailyGiftData(time));
        AssertMessage("6F01" + one + one + one + "0000003F", new ParallelWorldsData(1, 1, 1, 0.5f));
        AssertMessage("7101" + two + "00" + one + "66000000" + at + "05000000", new ReincarnationBookData(2, false, new Reincarnation(102, time, 5)));
        AssertMessage("8601" + one + two + "01001084", new ServiceNpcsData([(2, unchecked((int)0x84100001))]));
        AssertMessage("F801" + "08000000" + "0000010000010000" + "04000000" + zeros, new SecondQuestsData([], []));
        AssertMessage("F801" + "28000000" + "0101010000010100" + "3100" + "FFFFFFFF02" + at + new string('0', 42) + "0C000000" + "02000000" + "01000000" + "09000100",
            new SecondQuestsData([new ActiveQuest(49, time, IsHidden: true)], [new FinishedQuest(9, Failed: true), new FinishedQuest(1)]));
        AssertMessage("FB01" + one + new string('0', 96) + zeros + two + new string('0', 80), new SetItemsData(1, new Dictionary<int, int> { [1] = 2, [30] = 9 }));
        AssertMessage("1202" + new string('0', 42) + "F4010000" + new string('0', 16) + "F4010000" + new string('0', 16), new RedBookData());
        AssertMessage("1A02" + one + two + "00", new QuestRankingsData([2]));
        AssertMessage("2E02" + "00" + one + "17000000" + two, new CharacterValuesData(false, (23, 2)));
        AssertMessage("6302" + "00" + "12000000" + new string('0', 16), new WarTokenData());

        // The second item costs 1000.00, lasts 30 days and has the index and the option before its template.
        AssertMessage("0E01" + "0000" + "0A00" + "0100" + "0504" + "01" + two + "00" + "008D2700" + "A0860100" + "09000000" + "06000000" + one + at + zeros,
            new CashShopPricesData(0, 10, [new CashShopItem(0x405, 1, 2, 100000, 9, 6, time, Lasts: TimeSpan.FromDays(30))]));
        AssertMessage("1901" + "0000" + "0A00" + "0100" + "0504" + "01" + two + "00" + "008D2700" + "A0860100" + "09000000" + "06000000",
            new DividendShopPricesData(0, 10, [new CashShopItem(0x405, 1, 2, 100000, 9, 6, time, Lasts: TimeSpan.FromDays(30))]));

        static void AssertMessage(string expected, GameData message)
        {
            string packet = Convert.ToHexString(new GameDataPacket(message).ToBytes());
            Assert.EndsWith(expected, packet);
            // The length right before the message, which has one or two bytes.
            int length = expected.Length / 2;
            Assert.EndsWith((length < 0x80 ? length.ToString("X2") : (length | 0x8000).ToString("X4")) + expected, packet);
        }
    }

    // The same, except for the session id, which is always 0 here.
    [Fact]
    public void PacketsAboutFriendsTeamsAndFactionsKeepTheRecordedLayout()
    {
        DateTimeOffset time = DateTimeOffset.FromUnixTimeSeconds(0x01020304);
        const string one = "00000001", two = "00000002", at = "01020304", session = "00000000";

        AssertPacket("80E6" + "32" + one + "01" + "00000010" + two + "00000014" + at + at + new string('0', 24) + "01" + two + at + session,
            new FriendDetailsReply(1, [new FriendDetails(16, 2, 20, time, time)], [(2, time)]));
        AssertPacket("83C3" + "12" + one + "01" + "01" + "0000D137" + "00000000" + session, new AutoTeamGoalReply(1, 1, true, 53559));
        AssertPacket("83C8" + "09" + one + "02" + session, new AutoTeamLeft(1));
        AssertPacket("9100" + "05" + "00" + session, new NoSystemAuctionsReply());
        AssertPacket("9104" + "0D" + new string('0', 18) + session, new NoSystemAuctionAccountReply());
        AssertPacket("92CF" + "24" + one + session + "00000000" + two + "04" + "41004200" + "02" + "00A1" + "000008AD" + "00000001" + "00000000",
            new FactionInfoReply(1, 2, "AB", 2, 161, (2221, 1)));
        AssertPacket("9522" + "1A" + one + new string('0', 24) + "01" + "0032" + "0001" + two + "FF", new HomeReply(1, [new HomeItem(50, 1, 2)], [0xFF]));
        AssertPacket("9901" + "48" + one + session + new string('0', 34) + "10" + new string('0', 40) + "0C" + new string('0', 32) + "08" + new string('0', 16),
            new NoCollectionReply(1));

        FactionInfoRequest factions = FactionInfoRequest.Parse(Convert.FromHexString(one + new string('0', 16) + "02" + one + two));
        Assert.Equal((1, "1,2"), (factions.CharacterId, string.Join(',', factions.Factions)));
        FactionRequest faction = FactionRequest.Parse(Convert.FromHexString("00000032" + one + "04" + "00000003"));
        Assert.Equal((0x32, 1, "00000003"), (faction.Operation, faction.CharacterId, Convert.ToHexString(faction.Content)));
    }

    [Fact]
    public void GameMessagesAreHiddenWithTheAccount()
    {
        AssertRequest("057C02010100", 1);
        AssertRequest("057E02010100", 3);
        AssertRequest("057E02010100", 0x10003);

        static void AssertRequest(string body, uint accountId)
        {
            GameDataRequest request = GameDataRequest.Parse(Convert.FromHexString(body), accountId);
            Assert.Equal((GameDataRequest.AllData, "010100"), (request.Id, Convert.ToHexString(request.Data)));
        }
    }

    [Fact]
    public void RequestsWithListsDoNotTrustTheirCount()
    {
        Assert.Equal([9009, 9010], GameDataRequest.ParseList(Convert.FromHexString("02000000" + "31230000" + "32230000")));
        Assert.Throws<InvalidDataException>(() => GameDataRequest.ParseList(Convert.FromHexString("03000000" + "31230000" + "32230000")));
        Assert.Throws<InvalidDataException>(() => GameDataRequest.ParseList(Convert.FromHexString("FFFFFFFF")));
        Assert.Equal([2], QuestRankingsData.ParseRequest(Convert.FromHexString("01000000" + "02000000" + "07000000" + "01000000" + "01000000")));
        Assert.Empty(QuestRankingsData.ParseRequest(Convert.FromHexString("FFFFFF7F" + "02000000")));
        Assert.Equal(1015, CastGenieSkillRequest.Parse(Convert.FromHexString("F7030001F91B0080")).SkillId);
    }

    private static void AssertPacket(string expected, ServerPacket packet)
    {
        Assert.Equal(expected, Convert.ToHexString(packet.ToBytes()));
    }
}
