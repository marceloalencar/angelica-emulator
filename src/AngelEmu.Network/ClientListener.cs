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
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Accepts game clients and runs a session for each one.</summary>
public sealed class ClientListener(int port, ServerInfo serverInfo, AccountStore accounts, CharacterStore characters,
    IReadOnlyList<NpcSpawn> npcs, GameCatalog catalog, ILoggerFactory loggerFactory)
{
    private readonly TcpListener _listener = new(IPAddress.Any, port);
    private readonly World _world = new(npcs, catalog, loggerFactory.CreateLogger<World>());
    private readonly ILogger _logger = loggerFactory.CreateLogger<ClientListener>();

    /// <summary>The port in use, once started. Differs from the one asked for when that is 0.</summary>
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Start()
    {
        _listener.Start();
        _logger.LogInformation("Listening for clients on port {Port}", Port);
    }

    /// <summary>Runs until cancelled, then closes every connection.</summary>
    public async Task RunAsync(CancellationToken cancellation)
    {
        Task world = _world.RunAsync(cancellation);
        List<Task> sessions = [];
        try
        {
            while (true)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(cancellation);
                sessions.RemoveAll(s => s.IsCompleted);
                sessions.Add(RunSessionAsync(client, cancellation));
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _listener.Stop();
        }
        // They still have to store where their characters are.
        await Task.WhenAll(sessions);
        await world;
    }

    private async Task RunSessionAsync(TcpClient client, CancellationToken cancellation)
    {
        using (client)
        {
            EndPoint? address = client.Client.RemoteEndPoint;
            _logger.LogInformation("Client {Address} connected", address);
            try
            {
                client.NoDelay = true;
                ClientSession session = new(client.GetStream(), serverInfo, accounts, characters, _world, catalog, loggerFactory.CreateLogger<ClientSession>());
                await session.RunAsync(cancellation);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }
            catch (Exception e) when (e is IOException or InvalidDataException)
            {
                // Connection lost or malformed packet.
                _logger.LogWarning("Client {Address}: {Message}", address, e.Message);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Client {Address}: session failed", address);
            }
            _logger.LogInformation("Client {Address} disconnected", address);
        }
    }
}
