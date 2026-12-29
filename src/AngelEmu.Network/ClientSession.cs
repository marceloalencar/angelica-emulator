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

/// <summary>One client connection, from the challenge to entering the world.</summary>
internal sealed partial class ClientSession(
    Stream stream, ServerInfo serverInfo, AccountStore accounts, CharacterStore characters, World world, GameCatalog catalog, ILogger logger)
{
    private const int MaxCharacters = 16;
    private const int MaxNameLength = 16;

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
    private Character? _character;
    private byte[] _passwordHash = [];
    private bool _lastLoginSent;
    private readonly SemaphoreSlim _sending = new(1);

    public async Task RunAsync(CancellationToken cancellation)
    {
        using CancellationTokenSource either = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _kicked.Token);
        try
        {
            await RunUntilClosedAsync(either.Token);
        }
        catch (OperationCanceledException) when (_kicked.IsCancellationRequested)
        {
            logger.LogInformation("A game master closed the connection of {User}", _account?.Name);
        }
    }

    private async Task RunUntilClosedAsync(CancellationToken cancellation)
    {
        await SendAsync(new Challenge(RandomNumberGenerator.GetBytes(8), serverInfo), cancellation);

        try
        {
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
        finally
        {
            LeaveWorld();
        }
    }

    private void LogUnsupported(RawPacket packet)
    {
        // Most of the protocol is still missing, so this is expected.
        logger.LogWarning("Packet 0x{Id:X2} is not supported yet, ignoring: {Body}",
            (uint)packet.Id, Convert.ToHexString(packet.Body));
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
        if (packet.Id != PacketId.KeepAlive)
            logger.LogDebug("Received packet 0x{Id:X2} in state {State}, {Size} bytes: {Body}",
                (uint)packet.Id, _state, packet.Body.Length, DescribeBody(packet));

        switch (_state, packet.Id)
        {
            case (State.Login, PacketId.Login):
                return LoginAsync(LoginRequest.Parse(packet.Body), cancellation);

            case (State.KeyExchange, PacketId.KeyExchange):
                return CompleteLoginAsync(ClientKeyExchange.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.RoleList):
                return SendNextCharacterAsync(RoleListRequest.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.CreateRole):
                return CreateCharacterAsync(CreateRoleRequest.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.SelectRole):
                return SelectCharacterAsync(SelectRoleRequest.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.DeleteRole):
                return DeleteCharacterAsync(CharacterRequest.Parse(packet.Body), true, cancellation);

            case (State.Online, PacketId.UndoDeleteRole):
                return DeleteCharacterAsync(CharacterRequest.Parse(packet.Body), false, cancellation);

            case (State.Online, PacketId.EnterWorld):
                return EnterWorldAsync(EnterWorldRequest.Parse(packet.Body), cancellation);

            case (State.Online, PacketId.GameDataRequest) when !_inWorld:
                // The character may still walk a little before the client knows that it left.
                return Task.CompletedTask;

            case (State.Online, PacketId.GameDataRequest):
                return HandleGameDataAsync(GameDataRequest.Parse(packet.Body, _account!.Id), cancellation);

            case (State.KeyExchange, PacketId.KeepAlive):
                return Task.CompletedTask;

            case (State.Online, PacketId.KeepAlive):
                return SendAsync(new KeepAlive(new PacketReader(packet.Body).ReadByte()), cancellation);

            case (State.Online, _):
                if (_inWorld)
                    return HandleInWorldAsync(packet, cancellation);
                return HandleDeclaredAsync(packet, cancellation);

            default:
                logger.LogWarning("Unexpected packet 0x{Id:X2} in state {State}, disconnecting: {Body}",
                    (uint)packet.Id, _state, DescribeBody(packet));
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

    private async Task SendNextCharacterAsync(RoleListRequest request, CancellationToken cancellation)
    {
        // Only the session's own account counts, not the one in the request.
        uint accountId = _account!.Id;
        if (!_lastLoginSent)
        {
            // Not before the client asks for the list. While it is still completing
            // the login it refuses this packet and disconnects.
            _lastLoginSent = true;
            await SendAsync(new LastLoginInfo(accountId, _account.LastLoginAt ?? DateTime.UtcNow), cancellation);
            accounts.RecordLogin(_account);
        }

        List<Character> list = characters.List(accountId);
        long slot = (long)request.Slot + 1;
        if (slot < 0 || slot >= list.Count)
            await SendAsync(RoleListReply.End(accountId), cancellation);
        else
            await SendAsync(new RoleListReply(accountId, (int)slot, Describe(list[(int)slot])), cancellation);
    }

    private Task CreateCharacterAsync(CreateRoleRequest request, CancellationToken cancellation)
    {
        string name = request.Character.Name;
        uint accountId = _account!.Id;

        Character? character = null;
        if (name.Length is > 0 and <= MaxNameLength && characters.List(accountId).Count < MaxCharacters)
            character = characters.TryCreate(accountId, name, request.Character.Data);
        if (character == null)
        {
            // TODO: find out the code for each reason.
            logger.LogWarning("User {User} could not create character {Name}: invalid or taken name, or too many characters",
                _account.Name, name);
            return SendAsync(new CreateRoleReply(-1, -1, null), cancellation);
        }

        logger.LogInformation("User {User} created character {Name}, class {Class}", _account.Name, name, request.Character.Class);
        return SendAsync(new CreateRoleReply(0, character.Id, Describe(character)), cancellation);
    }

    private Task DeleteCharacterAsync(CharacterRequest request, bool delete, CancellationToken cancellation)
    {
        PacketId reply = delete ? PacketId.DeleteRoleReply : PacketId.UndoDeleteRoleReply;
        Character? character = characters.List(_account!.Id).Find(c => c.Id == request.CharacterId);
        if (character == null || _inWorld)
        {
            logger.LogWarning("User {User} cannot delete or restore character {Id} now", _account.Name, request.CharacterId);
            return SendAsync(new CharacterResult(reply, -1, request.CharacterId), cancellation);
        }

        // TODO: remove it for good some days later.
        character.DeletedAt = delete ? DateTime.UtcNow : null;
        characters.Update(character);
        logger.LogInformation("User {User} {Action} character {Name}",
            _account.Name, delete ? "marked for deletion" : "restored", character.Name);
        return SendAsync(new CharacterResult(reply, 0, character.Id), cancellation);
    }

    private Task SelectCharacterAsync(SelectRoleRequest request, CancellationToken cancellation)
    {
        if (_inWorld)
        {
            logger.LogWarning("User {User} selected a character while in the world", _account!.Name);
            return SendAsync(new SelectRoleReply(-1), cancellation);
        }

        _character = characters.List(_account!.Id).Find(c => c.Id == request.CharacterId && c.DeletedAt == null);
        if (_character == null)
        {
            logger.LogWarning("User {User} selected character {Id}, which is not theirs or is being deleted",
                _account.Name, request.CharacterId);
            return SendAsync(new SelectRoleReply(-1), cancellation);
        }

        if (characters.IsBanned(_character.Id, _account.Id))
        {
            logger.LogInformation("User {User} selected character {Name}, which is banned", _account.Name, _character.Name);
            _character = null;
            // TODO: PunishmentAnnounce, which also shows the reason and the time left.
            return SendAsync(new SelectRoleReply(characters.IsAccountBanned(_account.Id) ? SelectRoleReply.AccountBanned : SelectRoleReply.CharacterBanned), cancellation);
        }

        logger.LogInformation("User {User} selected character {Name}", _account.Name, _character.Name);
        return SendAsync(new SelectRoleReply(0, IsGameMaster ? Enum.GetValues<GameMasterRight>() : null), cancellation);
    }

    private static CharacterInfo Describe(Character character)
    {
        return new CharacterInfo(character.Info).AsCreated(
            character.Id, character.CreatedAt, PositionOf(character), character.Level, character.DeletedAt);
    }

    private async Task SendAsync(ServerPacket packet, CancellationToken cancellation)
    {
        byte[] data = packet.ToBytes();
        // Other sessions send too, and the client must receive in the order of the encryption.
        await _sending.WaitAsync(cancellation);
        try
        {
            if (_outputCipher != null)
            {
                data = _compressor.Compress(data);
                _outputCipher.Transform(data);
            }
            await stream.WriteAsync(data, cancellation);
        }
        finally
        {
            _sending.Release();
        }
    }
}
