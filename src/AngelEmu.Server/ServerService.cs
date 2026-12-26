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
using System.Net.Sockets;
using AngelEmu.Network;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Server;

internal sealed class ServerService(ClientListener listener, IHostApplicationLifetime lifetime, ILogger<ServerService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            listener.Start();
        }
        catch (SocketException e)
        {
            logger.LogCritical("Could not start listening: {Message}", e.Message);
            Environment.ExitCode = 1;
            lifetime.StopApplication();
            return;
        }
        await listener.RunAsync(stoppingToken);
    }
}
