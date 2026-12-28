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
using System.Collections;
using System.Reflection;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Tests;

/// <summary>The packets whose formats come from the client's code, without a recorded session to compare with.</summary>
public class DeclaredPacketTests
{
    private delegate object? ParsePart(ReadOnlySpan<byte> data);

    [Fact]
    public void EveryDeclaredPacketIsReadAsItWasWritten()
    {
        Assert.Equal(488, DeclaredPacket.AllTypes.Count);
        foreach (Type type in DeclaredPacket.AllTypes)
        {
            DeclaredPacket packet = (DeclaredPacket)new SampleMaker().Create(type);
            PacketReader reader = new(packet.ToBytes());
            Assert.Equal((uint)packet.Id, reader.ReadCompactUInt());
            AssertRoundTrip(packet, reader.ReadOctets().ToArray(), body => DeclaredPacket.Parse(packet.Id, body));
        }
    }

    [Fact]
    public void EveryDeclaredGameMessageIsReadAsItWasWritten()
    {
        Assert.Equal(347, DeclaredData.AllTypes.Count);
        foreach (Type type in DeclaredData.AllTypes)
        {
            DeclaredData message = (DeclaredData)new SampleMaker().Create(type);
            AssertRoundTrip(message, GetContent(message, out ushort id), data => DeclaredData.Parse(message.Id, data));
            Assert.Equal(message.Id, id);
        }

        Assert.Equal(188, DeclaredRequest.AllTypes.Count);
        foreach (Type type in DeclaredRequest.AllTypes)
        {
            DeclaredRequest message = (DeclaredRequest)new SampleMaker().Create(type);
            AssertRoundTrip(message, message.ToRequest().Data, data => DeclaredRequest.Parse(new GameDataRequest(message.Id, data.ToArray())));
        }
    }

    [Fact]
    public void DamagedPacketsAreRefusedWithoutOtherErrors()
    {
        Random random = new(187);
        foreach (Type type in DeclaredPacket.AllTypes)
        {
            PacketId id = ((DeclaredPacket)new SampleMaker().Create(type)).Id;
            TryRandomData(random, data => DeclaredPacket.Parse(id, data));
        }
        foreach (Type type in DeclaredRequest.AllTypes)
        {
            ushort id = ((DeclaredRequest)new SampleMaker().Create(type)).Id;
            TryRandomData(random, data => DeclaredRequest.Parse(new GameDataRequest(id, data.ToArray())));
        }

        static void TryRandomData(Random random, ParsePart parse)
        {
            for (int i = 0; i < 50; i++)
            {
                byte[] data = new byte[random.Next(80)];
                random.NextBytes(data);
                // Small numbers, so that some of the lists have a size that fits.
                for (int k = 0; k < data.Length; k++)
                    data[k] = random.Next(3) == 0 ? data[k] : (byte)(data[k] % 4);
                try
                {
                    parse(data)?.ToString();
                }
                catch (InvalidDataException)
                {
                }
            }
        }
    }

    [Fact]
    public void SizesAreWrittenAsTheClientExpectsThem()
    {
        // Numbers of the packets are big endian, and the sizes of their lists are compact.
        Assert.Equal("92B4" + "0D" + "00000001" + "02" + "0000000500000006", Hex(new GetSharedServerSettings(1, [5, 6]).ToBytes()));
        // In the game messages they are little endian, and most of the sizes have 4 bytes.
        Assert.Equal("02000000" + "0700000008000000", Hex(new QuestStoryRequest([7, 8]).ToRequest().Data));
        Assert.Equal("05" + "02" + "01020304", Hex(new ExchangeItemsRequest(5, [new(1, 2), new(3, 4)]).ToRequest().Data));
        Assert.Equal("01000000" + "02000000" + "61" + "6263", Hex(new SafeLockPasswordRequest(1, 2, "a"u8.ToArray(), "bc"u8.ToArray()).ToRequest().Data));
        Assert.Throws<InvalidOperationException>(() => new BindRecallRequest([1, 2, 3], 0).ToRequest());
    }

    [Fact]
    public void PasswordsStayOutOfTheLog()
    {
        string text = new SafeLockPasswordRequest(6, 6, "before"u8.ToArray(), "secret"u8.ToArray()).ToString();
        Assert.Contains("NewPassword = (hidden)", text);
        Assert.DoesNotContain(Hex("secret"u8), text);
        Assert.True(DeclaredRequest.HasSecrets(0xE9));
        Assert.True(DeclaredPacket.HasSecrets(PacketId.SetCashPassword));
        Assert.False(DeclaredPacket.HasSecrets(PacketId.GetAuctions));
    }

    [Fact]
    public void PacketsAreGroupedOneAfterAnother()
    {
        KeepAlive packet = new(5);
        string one = Hex(packet.ToBytes());
        Assert.Equal("10" + (one.Length + 1).ToString("X2") + one.Length.ToString("X2") + one + one, Hex(new PacketGroup(packet, packet).ToBytes()));
        Assert.Equal("809B" + "08" + "00000005" + "00000000", Hex(new ResetPositionReply(5 | int.MinValue, 0).ToBytes()));
    }

    private static string Hex(ReadOnlySpan<byte> data) => Convert.ToHexString(data);

    private static byte[] GetContent(GameData message, out ushort id)
    {
        PacketReader packet = new(new GameDataPacket(message).ToBytes());
        packet.ReadCompactUInt();
        PacketReader container = new(packet.ReadOctets());
        Assert.Equal(0x22, container.ReadByte());
        PacketReader data = new(new PacketReader(container.ReadOctets()).ReadOctets());
        id = data.ReadUInt16LittleEndian();
        return data.ReadBytes((uint)data.Remaining).ToArray();
    }

    private static void AssertRoundTrip(object message, byte[] data, ParsePart parse)
    {
        // The records compare lists by reference, but the description has the values of all fields.
        object? read = parse(data);
        Assert.NotNull(read);
        Assert.Equal(message.GetType(), read.GetType());
        Assert.Equal(message.ToString(), read.ToString());

        ParameterInfo[] fields = message.GetType().GetConstructors().Single().GetParameters();
        bool endsOpen = fields.Any(field => field.GetCustomAttribute<SizedAttribute>()?.Format == SizeFormat.Rest);
        if (!endsOpen)
            Assert.Throws<InvalidDataException>(() => parse([.. data, 0]));
        if (!endsOpen && data.Length > 0)
            Assert.Throws<InvalidDataException>(() => parse(data.AsSpan(0, data.Length - 1)));
    }

    /// <summary>Makes messages in which each field has another value, so that none can be exchanged unnoticed.</summary>
    private sealed class SampleMaker
    {
        private int _last;

        public object Create(Type type)
        {
            ConstructorInfo constructor = type.GetConstructors().Single();
            ParameterInfo[] fields = constructor.GetParameters();
            HashSet<string> sizes = [.. fields.Select(field => field.GetCustomAttribute<SizedAttribute>()?.Field).OfType<string>()];
            return constructor.Invoke([.. fields.Select(field =>
            {
                if (sizes.Contains(field.Name!))
                    return Convert.ChangeType(2, field.ParameterType);
                SizedAttribute? size = field.GetCustomAttribute<SizedAttribute>();
                return CreateValue(field.ParameterType, size?.Format == SizeFormat.Fixed ? size.Length : 2);
            })]);
        }

        private object CreateValue(Type type, int count)
        {
            int value = ++_last % 100 + 1;
            if (type == typeof(bool))
                return true;
            if (type == typeof(string))
                return new string('a', count);
            if (type == typeof(byte[]))
                return Enumerable.Range(value, count).Select(i => (byte)i).ToArray();
            if (type == typeof(Position))
                return new Position(value, value + 0.5f, -value);
            if (type.IsPrimitive)
                return Convert.ChangeType(value, type);
            if (!type.IsGenericType)
                return Create(type);

            Type[] items = type.GetGenericArguments();
            if (items.Length == 2)
            {
                IDictionary dictionary = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(items))!;
                for (int i = 0; i < count; i++)
                    dictionary[CreateValue(items[0], 2)] = CreateValue(items[1], 2);
                return dictionary;
            }
            IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(items))!;
            for (int i = 0; i < count; i++)
                list.Add(CreateValue(items[0], 2));
            return list;
        }
    }
}
