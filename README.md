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
| Chat: local, world and private | Works |
| Interface settings | Works |
| Other players: appearing, walking, sitting, emotes, leaving | Works |
| NPCs and monsters: appearing, selecting, greeting | Works |
| Attacking monsters, experience and spirit | Works |
| Attribute points | Works |
| Levels, and health and mana by class | Works |
| Bag, equipment, potions | Works |
| Loot | Works |
| Monsters fighting back, dying, reviving in a town | Works |
| Monsters going around walls and other obstacles | Works. They still go straight to who stands on a floor that the map of obstacles does not have |
| Monsters using their attack skills | Works, but their damage is an approximation |
| NPCs: teleporting, teaching skills, buying, selling | Works |
| NPCs: healing | Not confirmed. In the game, the NPCs that heal only serve the faction that owns the territory, and there are no territories yet |
| NPCs: storage, repairing | Works. The storage has no password, and the one of the whole account does not exist yet |
| Making and taking apart items, stones in equipment | Works |
| Gathering plants and ores, and opening chests | Works. The ones that are part of quests only give their items |
| Attack skills | Works, but only some of them were tried. The damage follows the client's data for the main ones up to level 59, and is an approximation for the others |
| Wings and flying | Works, but the faster flight is not confirmed. How the monsters react to who flies is an approximation |
| Pets: hatching, riding, turning into an egg | Works, but only the ones to ride |
| Pets: letting go | Not confirmed. The client can ask for it, but its windows have no button for that |
| Genies: experience, levels and energy | Works. Their attributes are not confirmed, and they have no skills yet |
| Reputation | Works |
| Items that start quests | Works |
| Healing and strengthening skills | Works, but only the main ones up to level 59 |
| Keeping the effects of skills after leaving the world | Works |
| Inspecting other players | Works |
| Reviving other players, scrolls that revive or go back to a town | Works |
| Teams, duels, carrying others | Works, but changing the leader, removing members and the ways to share the loot are not confirmed |
| Fights between players, except in the safe zones of the main map | Works. How long the name stays pink or red is a guess |
| Trading, shops of the players | Works |
| Friends, rivals, mail, chat rooms | Works, but the groups and notes of friends, and deleting or keeping mail, are not confirmed |
| Factions | Creating, inviting and leaving work. The rest is not confirmed. Without alliances, wars and bases |
| Clothes, wear of the equipment, arrows and bullets | Works, but bullets were not tried |
| Cash shop, and the services for who has VIP points | Works |
| Items that only last for some time, and charms | Works, but losing the items when their time ends is not confirmed |
| Commands of the game masters | Works, but only the ones about items, monsters, players and punishments. The items that call monsters do nothing when used |
| Refusing moves that are too fast | Normal moves are not refused. The rest is not confirmed |
| Quests: accepting, killing, collecting, handing in, giving up, and drawing the ones of the day | Works, but only part of the quests, see below |
| Quests: reaching places | Not confirmed |
| Other skills, other items, refining | Not started |

The target client is version 1.8.7. The real client creates
and selects characters, and enters the world. A new character starts
without items or skills. "Not confirmed" means that it follows the client's
code or a recorded session, but was not tried with the real client.

[docs/PACKETS.md](docs/PACKETS.md) lists every packet type of the client and which
ones are implemented. AngelEmu knows the format of all of them except four, so the
log shows the name and the fields of what the client sends even when the feature
does not exist yet. The formats without a feature come from the client's code and
were not confirmed with a recorded session.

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
| `NpcsPath` | `npcs.json` | Where the NPCs and monsters are, see below |
| `LogPackets` | `false` | Logs every packet received, for debugging |
| `ClientPath` | empty | Game client folder, see below |
| `ClientSignature` | a sample value | Signature in hex, used when `ClientPath` is empty |
| `IsPvP` | `false` | Shown to the client only. With `true`, the client does not let the players choose to fight each other |
| `MoneyBonus`, `DropBonus`, `SpiritBonus` | `true` | Shown to the client only |
| `ExpMultiplier` | `1.5` | Shown to the client only, from 0 to 25.5 |

Setting `ClientPath` is recommended. The server reads from there the signature,
which must match the data files of the client that connects, and the numbers of
the classes, levels, items, monsters, shops and quests. It also reads the
terrain and its obstacles, for the monsters to follow, the safe zones, and the
dates of the cash shop, which only opens when they match. Without it, every class has the same
health, nobody levels up, and there are no items or quests.

The numbers of the skills are only in the client's `elementskill_64.dll`, so the
server loads that library to ask for them. This needs 64-bit Windows, and without
it there are no skills. In `angelemu.json`, write Windows paths with `/` or
`\\`.

### NPCs and monsters

The client does not say where they are, so the world is empty until you write
`npcs.json`, in the folder where the server runs:

```json
[
  { "Template": 13641, "X": 1292, "Height": 219.6, "Z": 1130 },
  { "Template": 13641, "X": 1276, "Height": 219.6, "Z": 1134, "Direction": 64, "Health": 50, "RespawnSeconds": 15 }
]
```

| Field | Default | Description |
|---|---|---|
| `Template` | required | Number of the NPC or monster in the client |
| `X`, `Height`, `Z` | `0` | Place. The client shows it as 400 + X / 10, 550 + Z / 10 and Height / 10 |
| `Direction` | `0` | Where it looks at, from 0 to 255 |
| `Health`, `Experience`, `Spirit` | from the client | Without `ClientPath`, a monster with no `Health` can't be attacked |
| `RespawnSeconds` | `60` | Time to appear again after dying |
| `IdleAnimation` | none | Name, in the client, of an animation to repeat from time to time |

Plants, ores and chests go in the same file, with their own numbers. The client's data
says what each one needs and gives.

### Cash, VIP points and game masters

Only the database gives them. With the server stopped, change these columns of the table `User`.
A database of an older version gets them when the server starts:

| Column | Description |
|---|---|
| `Cash` | For the cash shop, in hundredths: `1000` shows as 10 |
| `EventCash` | The same for its page of the events, which has its own currency |
| `VipPoints` | The client's data says how many each level needs. The first one needs 24000. Some are lost every day |
| `IsGameMaster` | `1` to let the account use the client's console: going to players and calling them, being invisible or invincible, creating items and monsters, and silencing or banning |

For example, with the [SQLite tool](https://sqlite.org/cli.html):

```
sqlite3 AngelEmu.db "UPDATE User SET Cash = 100000, IsGameMaster = 1 WHERE Name = 'myaccount'"
```

### Quests

An NPC offers the quests that the client lists for it. The server refuses, with a
message in the log, the ones that need something it does not have yet, such as
a faction, a time of the day, or one of several parts chosen at random. Rewards
of an unknown kind are skipped, also with a message in the log.

In some quests, such as most of the ones that present the game, only the client
knows when they are done. The server trusts it when the quest can only be done once.

Some NPCs, such as the ones of the "Contrato Divino", offer a few quests that the
server draws for each character every day, among the ones that it can start. Drawing
again and accepting may cost an item or money, as the client's data says.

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
