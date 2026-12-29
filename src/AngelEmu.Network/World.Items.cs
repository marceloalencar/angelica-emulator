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

/// <summary>Items on the ground.</summary>
internal sealed partial class World
{
    // The client knows by the first bits that it is an item.
    private const int FirstItemId = unchecked((int)0xC4100001);
    private const int MaxItemId = unchecked((int)0xC41FFFFF);

    private const float PickUpDistance = 10;
    private const float DropDistance = 2;
    private const long GroundTime = 120_000;
    private const int MaxItemsPerMessage = 50;

    private readonly List<Ground> _items = [];
    private int _nextItemId = FirstItemId;

    /// <summary>Leaves an item near the character, for anyone to take.</summary>
    /// <param name="data">Its attributes, or null for a new one.</param>
    /// <param name="expires">See <see cref="BagItem.Expires"/>.</param>
    public void Drop(int characterId, ClientSession session, int template, int count, byte[]? data = null, int expires = 0)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                AddItems(player.Position, [(template, count, data, expires)]);
        }
    }

    /// <summary>Takes an item from the ground, for the character or for someone else of its team.</summary>
    /// <param name="keep">Puts the item in the bag, from its template, count, attributes and end. Null when it does not fit.</param>
    public void PickUp(int characterId, ClientSession session, int itemId, Func<int, int, byte[]?, int, GameDataPacket?> keep)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } player
                || player.VisibleItems.FirstOrDefault(i => i.Item.Id == itemId) is not Ground ground
                || player.Position.DistanceTo(ground.Item.Position) > PickUpDistance)
                return;

            Presence[] team = player.Team?.Mode == PickUpMode.Random ? FindTeamNear(player) : [player];
            Presence receiver = team[Random.Shared.Next(team.Length)];
            GameDataPacket? received = receiver == player ? keep(ground.Item.Template, ground.Count, ground.Data, ground.ItemExpires) : null;
            if (receiver == player && received == null)
            {
                Refuse(player, RefusalReason.BagIsFull);
                return;
            }
            GameDataPacket taken = new(new ItemTakenData(itemId, characterId));
            _items.Remove(ground);
            foreach (Presence other in _characters.Values)
            {
                if (other.VisibleItems.Remove(ground))
                    other.Session.Post(taken);
            }
            if (received != null)
                session.Post(received);     // After it left the ground, as recorded
            else
                receiver.Session.Receive(receiver.Id, ground.Item.Template, ground.Count, ground.Data, ground.ItemExpires);
            foreach (Presence member in player.Team?.Members.Where(m => m != receiver) ?? [])
                member.Session.Post(new GameDataPacket(new TeamItemPickedUpData(receiver.Id, ground.Item.Template, ground.Count)));
        }
    }

    private static int RollMoney(MonsterInfo? info)
    {
        return info == null ? 0 : Math.Max(0, info.Money + Random.Shared.Next(-info.MoneyVariation, info.MoneyVariation + 1));
    }

    private void DropItems(Npc npc)
    {
        if (npc.Info is MonsterInfo info)
            AddItems(npc.Position, info.RollDrops(Random.Shared).Where(t => _catalog.FindItem(t) != null).Select(t => (t, 1, (byte[]?)null, 0)));
    }

    private void AddItems(Position center, IEnumerable<(int Template, int Count, byte[]? Data, int Expires)> items)
    {
        long gone = Environment.TickCount64 + GroundTime;
        foreach ((int template, int count, byte[]? data, int expires) in items)
        {
            float x = center.X + (Random.Shared.NextSingle() * 2 - 1) * DropDistance;
            float z = center.Z + (Random.Shared.NextSingle() * 2 - 1) * DropDistance;
            GroundItem item = new(_nextItemId, template, new Position(x, center.Height, z), (byte)Random.Shared.Next(256));
            _nextItemId = _nextItemId == MaxItemId ? FirstItemId : _nextItemId + 1;
            _items.Add(new Ground(item, count, data, expires, gone));
        }
        foreach (Presence player in _characters.Values)
            UpdateVisibleItems(player);
    }

    private void RemoveOldItems(long now)
    {
        if (_items.RemoveAll(i => i.Gone <= now) == 0)
            return;
        foreach (Presence player in _characters.Values)
            UpdateVisibleItems(player);
    }

    private void UpdateVisibleItems(Presence player)
    {
        if (_items.Count == 0 && player.VisibleItems.Count == 0)
            return;

        GameData[] expired = [.. player.VisibleItems.Where(i => !_items.Contains(i)).Select(i => new GroundItemGoneData(i.Item.Id))];
        if (expired.Length > 0)
        {
            player.VisibleItems.RemoveWhere(i => !_items.Contains(i));
            player.Session.Post(new GameDataPacket(expired));
        }

        int[] gone = [.. player.VisibleItems
            .Where(i => player.Position.DistanceTo(i.Item.Position) > DisappearDistance).Select(i => i.Item.Id)];
        player.VisibleItems.RemoveWhere(i => gone.Contains(i.Item.Id));
        if (gone.Length > 0)
        {
            player.Session.Post(new GameDataPacket(
                gone.Length == 1 ? new CharacterDisappearedData(gone[0]) : new ManyDisappearedData(gone)));
        }

        GroundItem[] appeared = [.. _items
            .Where(i => player.Position.DistanceTo(i.Item.Position) <= AppearDistance && player.VisibleItems.Add(i)).Select(i => i.Item)];
        foreach (GroundItem[] group in appeared.Chunk(MaxItemsPerMessage))
        {
            player.Session.Post(new GameDataPacket(
                group.Length == 1 ? new ItemAppearedData(group[0]) : new ItemsNearbyData(group)));
        }
    }

    /// <param name="ItemExpires">See <see cref="BagItem.Expires"/>. An item that nobody took leaves the ground much before.</param>
    /// <param name="Gone">When it leaves the ground, as in <see cref="Environment.TickCount64"/>.</param>
    private sealed record Ground(GroundItem Item, int Count, byte[]? Data, int ItemExpires, long Gone);
}
