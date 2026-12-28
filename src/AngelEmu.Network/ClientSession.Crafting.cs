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

/// <summary>What the craftsmen among the NPCs do: items from materials, materials from items, and the stones in the sockets.</summary>
internal sealed partial class ClientSession
{
    private const int MaxCrafted = 999;

    /// <summary>Makes some items in the background. Something else that the player does stops it.</summary>
    private void Craft(NpcServices services, CraftRequest request)
    {
        if (!services.Recipes.Contains(request.Recipe) || catalog.FindRecipe(request.Recipe) is not Recipe recipe || request.Count is <= 0 or > MaxCrafted
            || recipe.Skill > 0 && _skills.GetValueOrDefault(recipe.Skill) < recipe.SkillLevel)
        {
            logger.LogInformation("Character {Name} cannot use recipe {Recipe} here", _character!.Name, request.Recipe);
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        StopAttack();
        Recall();
        _attack = new CancellationTokenSource();
        _ = CraftAsync(_character!, recipe, request.Count, _attack.Token);
    }

    private async Task CraftAsync(Character character, Recipe recipe, int count, CancellationToken cancellation)
    {
        try
        {
            PostInWorld(character, new GameDataPacket(new CraftingStartedData(recipe.Duration, (ushort)count, recipe.Id)));
            for (int i = 0; i < count; i++)
            {
                await Task.Delay(recipe.Duration, cancellation);
                lock (_stateLock)
                {
                    if (!_inWorld || _character != character || cancellation.IsCancellationRequested || !TryCraft(recipe))
                        break;
                    characters.Update(character);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The client also has to know that it ended.
        }
        catch (Exception e)
        {
            logger.LogError(e, "The work of {Name} failed", character.Name);
        }
        PostInWorld(character, new GameDataPacket(new CraftingFinishedData()));
    }

    /// <returns>False when something is missing, or when there is no room.</returns>
    private bool TryCraft(Recipe recipe)
    {
        Inventory inventory = _inventory!;
        int template = recipe.Choose(Random.Shared.NextDouble());
        if (recipe.Materials.Any(m => inventory.Count(Bag.Inventory, m.Template) < m.Count)
            || !inventory.HasRoomFor([new QuestItem(template, recipe.Count, true)]) || !TryPay(recipe.Price))
            return false;

        List<GameData> changes = [];
        foreach (Material material in recipe.Materials)
        {
            changes.AddRange(inventory.RemoveAll(Bag.Inventory, material.Template, material.Count)
                .Select(r => new ItemLostData(Bag.Inventory, (byte)r.Slot, r.Count, r.Template, ItemLostReason.Used)));
        }
        if (recipe.Price > 0)
            changes.Add(new MoneyData(_character!.Money));
        if (Random.Shared.NextDouble() < recipe.FailureChance || inventory.TryAdd(template, recipe.Count, made: true) is not List<ItemReceivedData> made)
        {
            changes.Add(new CraftingFailedData(recipe.Id));
        }
        else
        {
            changes.AddRange(made.Select(i => new ItemCraftedData(i.Template, i.Count, i.SlotCount, i.Bag, i.Slot)));
        }
        Post(new GameDataPacket([.. changes]));
        Gain(recipe.Experience, recipe.Spirit);
        return true;
    }

    private void Gain(int experience, int spirit)
    {
        if (experience <= 0 && spirit <= 0)
            return;
        Character character = _character!;
        int levels = catalog.Rules.AddExperience(character, Math.Max(experience, 0));
        character.Spirit = (int)Math.Min(int.MaxValue, (long)character.Spirit + Math.Max(spirit, 0));
        Post(new GameDataPacket(new QuestExperienceData(experience, spirit)));
        if (levels > 0)
            ShowLevelUp(character);
        PostStatus();
        TeachGenie(experience);
    }

    /// <summary>Turns an item into materials, after some time.</summary>
    // TODO: the level of the skill that each item needs. For now only the client checks it.
    private void Decompose(NpcServices services, DecomposeRequest request)
    {
        if (services.DecomposingSkill is not int skill || skill > 0 && !_skills.ContainsKey(skill)
            || _inventory!.Find(Bag.Inventory, request.Slot) is not BagItem item || item.Template != request.Template
            || catalog.FindItem(item.Template)?.Remains is not Remains remains)
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        if (_character!.Money < remains.Price)
        {
            Refuse(RefusalReason.NotEnoughMoney);
            return;
        }
        StopAttack();
        Recall();
        _attack = new CancellationTokenSource();
        _ = DecomposeAsync(_character, item, remains, _attack.Token);
    }

    private async Task DecomposeAsync(Character character, BagItem item, Remains remains, CancellationToken cancellation)
    {
        try
        {
            PostInWorld(character, new GameDataPacket(new DecomposingStartedData(remains.Duration, item.Template)));
            await Task.Delay(remains.Duration, cancellation);
            lock (_stateLock)
            {
                // The item may have changed while it waited.
                if (_inWorld && _character == character && !cancellation.IsCancellationRequested && _inventory!.Find(Bag.Inventory, item.Slot) is BagItem current
                    && current.Template == item.Template && _inventory.HasRoomFor([new QuestItem(remains.Template, remains.Count, true)]) && TryPay(remains.Price))
                {
                    _inventory.TryRemove(Bag.Inventory, item.Slot, 1);
                    Post(new GameDataPacket([
                        new ItemLostData(Bag.Inventory, (byte)item.Slot, 1, item.Template, ItemLostReason.Used),
                        .. _inventory.TryAdd(remains.Template, remains.Count) ?? [], new MoneyData(character.Money)]));
                    characters.Update(character);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The client also has to know that it ended.
        }
        catch (Exception e)
        {
            logger.LogError(e, "The work of {Name} failed", character.Name);
        }
        PostInWorld(character, new GameDataPacket(new DecomposingFinishedData()));
    }

    private void PlaceStone(SocketRequest request)
    {
        Inventory inventory = _inventory!;
        if (inventory.Find(Bag.Inventory, request.StoneSlot) is not BagItem stone || stone.Template != request.Stone
            || inventory.Find(Bag.Inventory, request.Slot) is not BagItem item || item.Template != request.Template
            || catalog.FindItem(stone.Template)?.Stone is not Stone info || !inventory.HasEmptySocket(item))
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        if (!TryPay(info.Price))
        {
            Refuse(RefusalReason.NotEnoughMoney);
            return;
        }
        inventory.TryRemove(Bag.Inventory, stone.Slot, 1);
        item = inventory.PlaceStone(item, stone.Template);
        Post(new GameDataPacket(new StonePlacedData((byte)stone.Slot, (byte)item.Slot),
            new ItemDetailsData(Bag.Inventory, item), new MoneyData(_character!.Money)));
    }

    private void RemoveStones(int slot, int template)
    {
        Inventory inventory = _inventory!;
        if (inventory.Find(Bag.Inventory, slot) is not BagItem item || item.Template != template
            || inventory.GetStones(item).Where(s => s != 0).ToList() is not { Count: > 0 } stones)
        {
            Refuse(RefusalReason.ServiceNotAvailable);
            return;
        }
        int cost = stones.Sum(s => catalog.FindItem(s)?.Stone?.RemovalPrice ?? 0);
        if (!TryPay(cost))
        {
            Refuse(RefusalReason.NotEnoughMoney);
            return;
        }
        item = inventory.RemoveStones(item);
        Post(new GameDataPacket(new StonesRemovedData((ushort)slot, cost), new ItemDetailsData(Bag.Inventory, item), new MoneyData(_character!.Money)));
    }
}
