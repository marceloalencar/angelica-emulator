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
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using AngelEmu.Network;
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>Drives a real listener over TCP, as the game client would.</summary>
public sealed class LoginTests : IAsyncLifetime
{
    private static readonly ServerInfo Server = new([1, 2, 3], false, true, true, true, 1.5);

    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly AccountStore _accounts;
    private readonly ClientListener _listener;
    private Task _running = Task.CompletedTask;

    public LoginTests()
    {
        _accounts = new AccountStore(_folder.File("test.db"));
        _listener = new ClientListener(0, Server, _accounts, NullLoggerFactory.Instance);
    }

    public Task InitializeAsync()
    {
        Assert.True(_accounts.TryCreate("test", Hash("secret")));
        _listener.Start();
        _running = _listener.RunAsync(_stop.Token);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _stop.Cancel();
        await _running;
        _accounts.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task ReachesAnEmptyCharacterList()
    {
        using TestClient client = await ConnectAsync();
        byte[] keyExchange = await client.LoginAsync("test", "secret");

        await client.SendAsync(keyExchange);
        Assert.Equal(new OnlineAnnounce(1).ToBytes(), await client.ReceiveAsync());
        await client.SendAsync(client.Encrypt(RoleListRequest));
        Assert.Equal(new RoleListEnd(1).ToBytes(), await client.ReceiveAsync());
    }

    [Fact]
    public async Task AnswersPacketsThatArriveTogether()
    {
        using TestClient client = await ConnectAsync();
        byte[] keyExchange = await client.LoginAsync("test", "secret");

        await client.SendAsync([.. keyExchange, .. client.Encrypt(RoleListRequest)]);
        int expected = new OnlineAnnounce(1).ToBytes().Length + new RoleListEnd(1).ToBytes().Length;
        List<byte> received = [];
        while (received.Count < expected)
            received.AddRange(await client.ReceiveAsync());
        Assert.Equal([.. new OnlineAnnounce(1).ToBytes(), .. new RoleListEnd(1).ToBytes()], received);
    }

    [Theory]
    [InlineData("test", "wrong")]
    [InlineData("nobody", "secret")]
    public async Task WrongCredentialsAreRejectedAndMayBeRetried(string user, string password)
    {
        using TestClient client = await ConnectAsync();
        await client.SendLoginAsync(user, password);
        Assert.Equal(new ErrorInfo(ErrorInfo.LoginFailed, "Login error").ToBytes(), await client.ReceiveAsync());

        await client.LoginAsync("test", "secret");
    }

    [Fact]
    public async Task AnIdleClientDoesNotBlockOthers()
    {
        using TestClient idle = await ConnectAsync();
        using TestClient client = await ConnectAsync();
        await client.LoginAsync("test", "secret");
    }

    [Fact]
    public async Task UnexpectedPacketsCloseTheConnection()
    {
        using TestClient client = await ConnectAsync();
        await client.SendAsync([0x54, 0x00]);
        Assert.Empty(await client.ReceiveAsync());
    }

    [Fact]
    public void AccountNamesAreUnique()
    {
        Assert.False(_accounts.TryCreate("test", Hash("other")));
        Assert.NotNull(_accounts.Authenticate("test", Hash("secret")));
    }

    private static byte[] RoleListRequest => Convert.FromHexString("520C0000000100000000FFFFFFFF");

    private static byte[] Hash(string password) => SHA256.HashData(Encoding.ASCII.GetBytes(password));

    private async Task<TestClient> ConnectAsync()
    {
        TestClient client = new();
        await client.ConnectAsync(_listener.Port);
        byte[] challenge = await client.ReceiveAsync();
        Assert.Equal((byte)PacketId.Challenge, challenge[0]);
        return client;
    }

    private sealed class TestClient : IDisposable
    {
        private static readonly byte[] Key = [.. Enumerable.Range(0, 16).Select(i => (byte)i)];

        private readonly TcpClient _tcp = new() { NoDelay = true };
        private readonly MppcDecompressor _decompressor = new();
        private Rc4? _output;
        private Rc4? _input;

        public Task ConnectAsync(int port) => _tcp.ConnectAsync(IPAddress.Loopback, port);

        public Task SendLoginAsync(string user, string password)
        {
            PacketWriter body = new();
            body.WriteOctets(Encoding.ASCII.GetBytes(user));
            body.WriteOctets(Hash(password));
            return SendAsync([(byte)PacketId.Login, (byte)body.Written.Length, .. body.Written]);
        }

        /// <returns>The encrypted packet that completes the login, not sent yet.</returns>
        public async Task<byte[]> LoginAsync(string user, string password)
        {
            await SendLoginAsync(user, password);
            byte[] reply = await ReceiveAsync();
            Assert.Equal("021210", Convert.ToHexString(reply[..3]));
            _output = new Rc4(SessionKeys.Derive(user, Hash(password), reply.AsSpan(3, 16)));
            _input = new Rc4(SessionKeys.Derive(user, Hash(password), Key));
            return Encrypt([0x02, 0x12, 0x10, .. Key, 0x00]);
        }

        public byte[] Encrypt(byte[] packet)
        {
            _output!.Transform(packet);
            return packet;
        }

        public Task SendAsync(byte[] data) => _tcp.GetStream().WriteAsync(data).AsTask();

        /// <returns>What arrived, decoded. Empty when the server disconnected.</returns>
        public async Task<byte[]> ReceiveAsync()
        {
            byte[] buffer = new byte[1024];
            int count = await _tcp.GetStream().ReadAsync(buffer).AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            byte[] data = buffer[..count];
            if (_input == null)
                return data;
            _input.Transform(data);
            return _decompressor.Decompress(data);
        }

        public void Dispose() => _tcp.Dispose();
    }
}
