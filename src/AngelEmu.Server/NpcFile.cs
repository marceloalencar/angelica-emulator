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
using System.Text.Json;
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>Reads the places of the NPCs and monsters, a JSON list of <see cref="NpcSpawn"/>.</summary>
public static class NpcFile
{
    private static readonly JsonSerializerOptions Json = new()
    {
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        PropertyNameCaseInsensitive = true
    };

    /// <returns>Nothing when the file does not exist.</returns>
    /// <exception cref="InvalidDataException">The file has an invalid value.</exception>
    public static IReadOnlyList<NpcSpawn> Read(string path)
    {
        if (!File.Exists(path))
            return [];

        List<NpcSpawn> npcs;
        try
        {
            npcs = JsonSerializer.Deserialize<List<NpcSpawn>>(File.ReadAllText(path), Json) ?? [];
        }
        catch (JsonException e)
        {
            throw new InvalidDataException($"{path} is not valid. {e.Message}");
        }
        foreach (NpcSpawn? npc in npcs)
        {
            if (npc is not { Template: > 0, RespawnSeconds: >= 1 and <= 86400 } || npc.Health < 0 || npc.Experience < 0 || npc.Spirit < 0)
                throw new InvalidDataException($"{path} has an invalid NPC: {npc}");
        }

        return npcs;
    }

    /// <summary>Fills what the file does not say about the monsters.</summary>
    public static IReadOnlyList<NpcSpawn> Complete(IReadOnlyList<NpcSpawn> npcs, ClientElements elements)
    {
        Dictionary<int, Monster> monsters = elements.ReadMonsters(npcs.Select(n => n.Template).ToHashSet());
        return [.. npcs.Select(npc => monsters.TryGetValue(npc.Template, out Monster? monster) ? npc with
        {
            Health = npc.Health ?? monster.Health,
            Experience = npc.Experience ?? monster.Experience,
            Spirit = npc.Spirit ?? monster.Spirit
        } : npc)];
    }
}
