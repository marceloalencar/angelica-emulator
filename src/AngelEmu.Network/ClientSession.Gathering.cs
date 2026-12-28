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
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Plants, ores and chests.</summary>
internal sealed partial class ClientSession
{
    /// <summary>Works in the background. Something else that the player does stops it.</summary>
    private void Gather(GatherRequest request)
    {
        Character character = _character!;
        if (world.FindPlant(character.Id, this, request.PlantId) is not PlantInfo plant)
        {
            Refuse(RefusalReason.TooFar);
            return;
        }
        if (character.Level < plant.Level || FindTool(plant, request) == null || plant.Quest > 0 && _quests!.Find(plant.Quest) == null)
        {
            logger.LogInformation("Character {Name} lacks something to gather {Plant}", character.Name, request.PlantId);
            Refuse(RefusalReason.CannotPickUp);
            return;
        }
        StopAttack();
        Recall();
        _attack = new CancellationTokenSource();
        _ = GatherAsync(character, plant, request, _attack.Token);
    }

    // TODO: the hits of the monsters should also stop it, except for some plants, and some should attack who gathers them.
    private async Task GatherAsync(Character character, PlantInfo plant, GatherRequest request, CancellationToken cancellation)
    {
        try
        {
            int seconds = Random.Shared.Next(plant.MinSeconds, Math.Max(plant.MinSeconds, plant.MaxSeconds) + 1);
            world.Show(character.Id, this, new GatheringStartedData(character.Id, request.PlantId, (byte)Math.Clamp(seconds, 0, byte.MaxValue)));
            await Task.Delay(TimeSpan.FromSeconds(seconds), cancellation);
            lock (_stateLock)
            {
                if (_inWorld && _character == character && !cancellation.IsCancellationRequested)
                    FinishGathering(plant, request);
            }
        }
        catch (OperationCanceledException)
        {
            // The client also has to know that it ended.
        }
        catch (Exception e)
        {
            logger.LogError(e, "The gathering of {Name} failed", character.Name);
        }
        world.Show(character.Id, this, new GatheringStoppedData(character.Id));
    }

    private void FinishGathering(PlantInfo plant, GatherRequest request)
    {
        Character character = _character!;
        if (FindTool(plant, request) is not int slot)
            return;
        (int Template, int Count)? result = plant.Roll(Random.Shared);
        // TODO: some of the items only last for some time.
        if (result is (int template, int count) && catalog.FindItem(template) != null && !_inventory!.HasRoomFor([new QuestItem(template, count, true)]))
        {
            Refuse(RefusalReason.BagIsFull);
            return;
        }
        if (!world.TakePlant(character.Id, this, request.PlantId))
            return;

        if (plant is { Tool: > 0, SpendsTool: true } && _inventory!.TryRemove(request.Bag, slot, 1) != null)
            Post(new GameDataPacket(new ItemLostData(request.Bag, (byte)slot, 1, plant.Tool, ItemLostReason.Used)));
        if (result is (int given, int amount) && catalog.FindItem(given) != null && Keep(given, amount) is GameDataPacket received)
            Post(received);
        Gain(plant.Experience, plant.Spirit);
        characters.Update(character);
    }

    /// <returns>The slot, any number when it does not need a tool, or null when the tool is not there.</returns>
    private int? FindTool(PlantInfo plant, GatherRequest request)
    {
        if (plant.Tool == 0)
            return 0;
        return request.Bag is Bag.Inventory or Bag.Quest && _inventory!.Find(request.Bag, request.Slot)?.Template == plant.Tool ? request.Slot : null;
    }
}
