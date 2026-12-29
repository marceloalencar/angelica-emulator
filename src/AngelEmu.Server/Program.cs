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
using AngelEmu.Network;
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using AngelEmu.Server;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

if (args.Length > 0 && args[0] != CreateAccountCommand.Name)
{
    Console.Error.WriteLine(CreateAccountCommand.Usage);
    return 1;
}

ServerOptions options;
try
{
    ServerOptions.CreateFileIfMissing();
    options = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile(ServerOptions.FileName)
        .AddEnvironmentVariables(ServerOptions.EnvironmentPrefix)
        .Build()
        .Get<ServerOptions>() ?? new ServerOptions();
}
catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Could not read the settings. {e.Message}");
    return 1;
}

if (args.Length > 0)
    return CreateAccountCommand.Run(args[1..], options.DatabasePath);

Console.WriteLine("""
    AngelEmu - Perfect World Server Emulator
    Copyright (C) 2018  Marcelo Alencar

    This program comes with ABSOLUTELY NO WARRANTY. This is free software, and
    you are welcome to redistribute it under the terms of the GNU General Public
    License, version 3. See <https://www.gnu.org/licenses/>.

    """);

ServerInfo serverInfo;
IReadOnlyList<NpcSpawn> npcs;
try
{
    serverInfo = options.ToServerInfo();
    npcs = NpcFile.Read(options.NpcsPath);
}
catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Could not start the server. {e.Message}");
    return 1;
}
Console.WriteLine($"Client signature: {Encoding.ASCII.GetString(serverInfo.ClientSignature)}" +
    (options.ClientPath == "" ? " (from the settings, ClientPath is not set)" : ""));

GameCatalog catalog = GameCatalog.Empty;
if (options.ClientPath == "")
{
    Console.WriteLine("Classes, items and monsters: not available, ClientPath is not set");
}
else
{
    try
    {
        ClientElements elements = ClientElements.Load(options.ClientPath);
        ClientSkills? skills = null;
        try
        {
            skills = ClientSkills.Load(options.ClientPath);
        }
        catch (InvalidDataException e)
        {
            Console.Error.WriteLine($"Skills: {e.Message}");
        }
        Console.WriteLine(skills == null ? "Skills: not available" : "Skills: from the client");
        ClientQuests? quests = null;
        try
        {
            quests = ClientQuests.Load(options.ClientPath);
        }
        catch (InvalidDataException e)
        {
            Console.Error.WriteLine($"Quests: {e.Message}");
        }
        Console.WriteLine(quests == null ? "Quests: not available" : "Quests: from the client");
        ClientTerrain? terrain = null;
        try
        {
            terrain = ClientTerrain.Load(options.ClientPath);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Terrain: {e.Message}");
        }
        Console.WriteLine(terrain == null ? "Terrain: not available" : "Terrain: from the client");
        IReadOnlyList<SafeZone> safeZones = [];
        try
        {
            safeZones = ClientMapFiles.ReadSafeZones(options.ClientPath);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Safe zones: {e.Message}");
        }
        Console.WriteLine(safeZones.Count == 0 ? "Safe zones: not available" : "Safe zones: from the client");
        MapFilesData? mapFiles = null;
        CashShopOffer[] cashShop = [], eventShop = [];
        VipRules vip = new();
        try
        {
            mapFiles = ClientMapFiles.Read(options.ClientPath);
            cashShop = ClientCashShop.Load(options.ClientPath);
            eventShop = ClientCashShop.Load(options.ClientPath, ClientCashShop.EventFile);
            vip = ClientVip.Load(options.ClientPath);
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Cash shop: {e.Message}");
        }
        Console.WriteLine(mapFiles == null ? "Cash shop: not available" : "Cash shop: from the client");
        catalog = elements.ReadCatalog(options.ClientPath, npcs.Select(n => n.Template).ToHashSet(), skills == null ? null : skills.Find,
            quests == null ? null : quests.Find, terrain, mapFiles, cashShop, vip, eventShop, safeZones);
        npcs = NpcFile.Complete(npcs, catalog);
        Console.WriteLine("Classes, items and monsters: from the client");
    }
    catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
    {
        // Another version of the client. The rest still works.
        Console.Error.WriteLine($"Classes, items and monsters: not available. {e.Message}");
    }
}
Console.WriteLine($"NPCs and monsters in the world: {npcs.Count}");

HostApplicationBuilder builder = Host.CreateApplicationBuilder();
builder.Logging.AddSimpleConsole(console => console.SingleLine = true);
if (options.LogPackets)
    builder.Logging.AddFilter("AngelEmu", LogLevel.Debug);
builder.Services.AddSingleton(_ => new AccountStore(options.DatabasePath));
builder.Services.AddSingleton(_ => new CharacterStore(options.DatabasePath));
builder.Services.AddSingleton(services => new ClientListener(options.Port, serverInfo,
    services.GetRequiredService<AccountStore>(), services.GetRequiredService<CharacterStore>(), npcs, catalog, services.GetRequiredService<ILoggerFactory>()));
builder.Services.AddHostedService<ServerService>();
builder.Build().Run();
return Environment.ExitCode;
