# AngelEmu

An open source server emulator for Perfect World, written in C# on .NET 10. It
runs on Windows, Linux and Docker.

## Status

The game is **not playable yet**. The server handles the login and the
characters, and starts entering the world.

| Feature | Status |
|---|---|
| Challenge, login, key exchange | Works |
| Encryption (RC4) and compression (MPPC) | Works |
| Accounts | Works |
| Characters: create, list, select, delete and restore | Works |
| Entering the world | Works |
| Movement of the own character | Works |
| Returning to the stored position | Works |
| Chat: local | Works, with one player |
| Chat: world and private | Not confirmed |
| Interface settings | Works |
| Other players: appearing, walking, sitting, emotes, leaving | Not confirmed |
| NPCs, combat, items, quests | Not started |

The target client is version 1.8.7. The real client creates
and selects characters, and enters an empty world. The character has no items,
skills or quests there yet. "Not confirmed" means that it follows the client's
code or a recorded session, but was not tried with the real client.

## Running

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
Run the commands from the repository folder: the settings and the database are
created in the current folder.

Create an account. The password is asked for in the terminal:

```
dotnet run --project src/AngelEmu.Server -- create-account <name>
```

Start the server:

```
dotnet run --project src/AngelEmu.Server
```

In VS Code, install the recommended extension and press F5.

### Windows executable

To build an `.exe` that does not need .NET installed:

```
dotnet publish src/AngelEmu.Server -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

### Docker

```
docker build -t angelemu .
docker run -d --name angelemu -p 29000:29000 -v angelemu-data:/data -v "/path/to/client:/client:ro" -e ANGELEMU_CLIENTPATH=/client angelemu
docker exec -it angelemu dotnet /app/AngelEmu.Server.dll create-account <name>
```

## Settings

The first run creates `angelemu.json`. Environment variables override it: the
prefix `ANGELEMU_` followed by the setting's name, such as `ANGELEMU_PORT`.

| Setting | Default | Description |
|---|---|---|
| `Port` | `29000` | Port the game client connects to |
| `DatabasePath` | `AngelEmu.db` | SQLite database |
| `LogPackets` | `false` | Logs every packet received, for debugging |
| `ClientPath` | empty | Game client folder, used to compute the client signature |
| `ClientSignature` | a sample value | Signature in hex, used when `ClientPath` is empty |
| `IsPvP` | `false` | Shown to the client only |
| `MoneyBonus`, `DropBonus`, `SpiritBonus` | `true` | Shown to the client only |
| `ExpMultiplier` | `1.5` | Shown to the client only, from 0 to 25.5 |

The signature must match the data files of the client that connects, so setting
`ClientPath` is recommended. In `angelemu.json`, write Windows paths with `/` or
`\\`.

## Code

| Project | Contents |
|---|---|
| `src/AngelEmu.Protocol` | Packets, encryption and compression |
| `src/AngelEmu.Network` | Connections and the login sequence |
| `src/AngelEmu.Persistence` | Accounts and characters, in SQLite |
| `src/AngelEmu.Server` | Executable, settings and commands |
| `tests/AngelEmu.Tests` | Automated tests, run with `dotnet test` |

## License

GNU General Public License, version 3 only. See [COPYING](COPYING).

The game client is not included. This project is not affiliated with the
developer or the publishers of Perfect World.
