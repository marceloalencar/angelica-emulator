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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>Plants, ores and chests. For the client they are like the items on the ground.</summary>
internal sealed partial class World
{
    // The items on the ground have higher ones.
    private const int FirstPlantId = unchecked((int)0xC4000001);

    private readonly List<Plant> _plants;

    /// <returns>Null when it is not there anymore, or the character can't reach it.</returns>
    public PlantInfo? FindPlant(int characterId, ClientSession session, int plantId)
    {
        lock (_lock)
            return FindPlant(Find(characterId, session), plantId)?.Info;
    }

    /// <summary>It goes away, and grows again later.</summary>
    /// <returns>False when someone else took it before.</returns>
    public bool TakePlant(int characterId, ClientSession session, int plantId)
    {
        lock (_lock)
        {
            if (FindPlant(Find(characterId, session), plantId) is not Plant plant)
                return false;
            plant.IsPresent = false;
            GameDataPacket gone = new(new GroundItemGoneData(plantId));
            foreach (Presence player in _characters.Values)
            {
                if (player.VisiblePlants.Remove(plant))
                    player.Session.Post(gone);
            }
            _ = GrowAsync(plant);
            return true;
        }
    }

    private static Plant? FindPlant(Presence? player, int plantId)
    {
        return player is { Fighter.IsDead: false }
            ? player.VisiblePlants.FirstOrDefault(p => p.Item.Id == plantId && player.Position.DistanceTo(p.Item.Position) <= PickUpDistance) : null;
    }

    private async Task GrowAsync(Plant plant)
    {
        await Task.Delay(TimeSpan.FromSeconds(plant.RespawnSeconds));
        lock (_lock)
        {
            plant.IsPresent = true;
            foreach (Presence player in _characters.Values)
                UpdateVisiblePlants(player);
        }
    }

    private void UpdateVisiblePlants(Presence player)
    {
        int[] gone = [.. player.VisiblePlants.Where(p => player.Position.DistanceTo(p.Item.Position) > DisappearDistance).Select(p => p.Item.Id)];
        player.VisiblePlants.RemoveWhere(p => gone.Contains(p.Item.Id));
        if (gone.Length > 0)
        {
            player.Session.Post(new GameDataPacket(
                gone.Length == 1 ? new CharacterDisappearedData(gone[0]) : new ManyDisappearedData(gone)));
        }

        GroundItem[] appeared = [.. _plants
            .Where(p => p.IsPresent && player.Position.DistanceTo(p.Item.Position) <= AppearDistance && player.VisiblePlants.Add(p)).Select(p => p.Item)];
        foreach (GroundItem[] group in appeared.Chunk(MaxItemsPerMessage))
        {
            player.Session.Post(new GameDataPacket(
                group.Length == 1 ? new ItemAppearedData(group[0]) : new ItemsNearbyData(group)));
        }
    }

    private sealed class Plant(int id, NpcSpawn spawn, PlantInfo info)
    {
        public GroundItem Item { get; } = new(id, spawn.Template, spawn.Position, spawn.Direction, IsPlant: true);
        public PlantInfo Info => info;
        public int RespawnSeconds => spawn.RespawnSeconds;
        public bool IsPresent { get; set; } = true;
    }
}
