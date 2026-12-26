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
using System.Security.Cryptography;
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>One client connection, from the challenge to the character list.</summary>
internal sealed class ClientSession(Stream stream, ServerInfo serverInfo, AccountStore accounts, ILogger logger)
{
    private enum State
    {
        /// <summary>Waiting for the login. Nothing is encrypted.</summary>
        Login,

        /// <summary>Waiting for the client's key. Its packets are encrypted.</summary>
        KeyExchange,

        /// <summary>Logged in. The server's packets are compressed and encrypted.</summary>
        Online,

        Closed
    }

    private readonly PacketFramer _framer = new();
    private readonly MppcCompressor _compressor = new();
    private Rc4? _outputCipher;
    private State _state = State.Login;
    private Account? _account;
    private byte[] _passwordHash = [];

    public async Task RunAsync(CancellationToken cancellation)
    {
        await SendAsync(new Challenge(RandomNumberGenerator.GetBytes(8), serverInfo), cancellation);

        byte[] buffer = new byte[8192];
        while (_state != State.Closed)
        {
            int count = await stream.ReadAsync(buffer, cancellation);
            if (count == 0)
            {
                LogDisconnection();
                return;
            }
            _framer.Append(buffer.AsSpan(0, count));
            while (_state != State.Closed && _framer.TryRead(out RawPacket packet))
                await HandleAsync(packet, cancellation);
        }
    }

    private void LogDisconnection()
    {
        // Before the login completes, the data may have the password hash.
        ReadOnlySpan<byte> pending = _framer.Pending;
        bool hidden = _state == State.Login && !pending.IsEmpty && pending[0] == (byte)PacketId.Login;
        logger.LogDebug("The client closed the connection in state {State}, with {Size} bytes of an incomplete packet: {Data}",
            _state, pending.Length, hidden ? "(hidden)" : Convert.ToHexString(pending));
    }

    private Task HandleAsync(RawPacket packet, CancellationToken cancellation)
    {
        // The login has the password hash, so only its size is logged.
        logger.LogDebug("Received packet 0x{Id:X2} in state {State}, {Size} bytes: {Body}",
            (uint)packet.Id, _state, packet.Body.Length,
            packet.Id == PacketId.Login ? "(hidden)" : Convert.ToHexString(packet.Body));

        switch (_state, packet.Id)
        {
            case (State.Login, PacketId.Login):
                return LoginAsync(LoginRequest.Parse(packet.Body), cancellation);

            case (State.KeyExchange, PacketId.KeyExchange):
                return CompleteLoginAsync(ClientKeyExchange.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.RoleList):
                return SendRoleListAsync(cancellation);

            case (State.KeyExchange or State.Online, PacketId.KeepAlive):
                return Task.CompletedTask;

            default:
                logger.LogWarning("Unexpected packet 0x{Id:X2} in state {State}, disconnecting: {Body}",
                    (uint)packet.Id, _state, Convert.ToHexString(packet.Body));
                _state = State.Closed;
                return Task.CompletedTask;
        }
    }

    private async Task LoginAsync(LoginRequest request, CancellationToken cancellation)
    {
        _account = accounts.Authenticate(request.UserName, request.PasswordHash);
        if (_account == null)
        {
            // The client may try again on the same connection.
            logger.LogInformation("Login failed for user {User}", request.UserName);
            await SendAsync(new ErrorInfo(ErrorInfo.LoginFailed, "Login error"), cancellation);
            return;
        }

        _passwordHash = request.PasswordHash;
        byte[] key = RandomNumberGenerator.GetBytes(16);
        _framer.EnableEncryption(new Rc4(SessionKeys.Derive(_account.Name, _passwordHash, key)));
        _state = State.KeyExchange;
        await SendAsync(new ServerKeyExchange(key), cancellation);
    }

    private async Task CompleteLoginAsync(ClientKeyExchange request, CancellationToken cancellation)
    {
        _outputCipher = new Rc4(SessionKeys.Derive(_account!.Name, _passwordHash, request.Key));
        _state = State.Online;
        logger.LogInformation("User {User} logged in", _account.Name);
        await SendAsync(new OnlineAnnounce(_account.Id), cancellation);
    }

    // TODO: send LastLoginInfo and the user's characters, once they are stored.
    private Task SendRoleListAsync(CancellationToken cancellation)
    {
        return SendAsync(new RoleListEnd(_account!.Id), cancellation);
    }

    private async Task SendAsync(ServerPacket packet, CancellationToken cancellation)
    {
        byte[] data = packet.ToBytes();
        if (_outputCipher != null)
        {
            data = _compressor.Compress(data);
            _outputCipher.Transform(data);
        }
        await stream.WriteAsync(data, cancellation);
    }
}
