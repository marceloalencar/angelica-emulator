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
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>The characters that stay in a place to sell and buy items.</summary>
internal sealed partial class World
{
    private int _lastStallId;

    /// <returns>False when it cannot have a stall now.</returns>
    public bool CanOpenStall(int characterId, ClientSession session)
    {
        lock (_lock)
            return CanOpenStall(Find(characterId, session));
    }

    private static bool CanOpenStall(Presence? player)
    {
        return player is { Fighter: { IsDead: false, IsFlying: false, Mount: null }, Trade: null, Stall: null, CarriedBy: null, Carried.Count: 0 };
    }

    public bool OpenStall(int characterId, ClientSession session, string name, IReadOnlyList<StallItem> items)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !CanOpenStall(player))
                return false;
            player.Stall = new Stall(++_lastStallId, characterId, session, name, [.. items]);
            session.Post(new GameDataPacket(new OwnStallOpenedData(items)));
            ShowToOthers(characterId, session, new StallOpenedData(characterId, player.Stall.Version, name));
            return true;
        }
    }

    public void CloseStall(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                CloseStall(player);
        }
    }

    private static void CloseStall(Presence player)
    {
        if (player.Stall == null)
            return;
        player.Stall = null;
        GameDataPacket packet = new(new StallClosedData(player.Id));
        player.Session.Post(packet);
        foreach (Presence other in player.Viewers)
            other.Session.Post(packet);
    }

    /// <summary>The names of the ones that the player sees.</summary>
    public void ShowStallNames(int characterId, ClientSession session, IReadOnlyCollection<int> owners)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            foreach (Presence owner in player.Visible.Where(p => p.Stall != null && owners.Contains(p.Id)))
                session.Post(new GameDataPacket(new StallNameData(owner.Id, owner.Stall!.Version, owner.Stall.Name)));
        }
    }

    /// <summary>What there is in the one that the player greeted.</summary>
    public void ShowStall(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (FindVisitedStall(Find(characterId, session)) is Stall stall)
                session.Post(new GameDataPacket(new StallContentData(stall.OwnerId, stall.Id, [.. stall.Items])));
        }
    }

    /// <returns>The one that the player greeted, when it is still there and near.</returns>
    public Stall? FindVisitedStall(int characterId, ClientSession session, int stallId)
    {
        lock (_lock)
            return FindVisitedStall(Find(characterId, session)) is Stall stall && stall.Id == stallId ? stall : null;
    }

    private static Stall? FindVisitedStall(Presence? player)
    {
        return player is { Fighter.IsDead: false, StallOwner: { Stall: not null } owner } && player.Visible.Contains(owner)
            && player.Position.DistanceTo(owner.Position) <= TalkDistance ? owner.Stall : null;
    }

    /// <summary>After some of its items were sold or bought.</summary>
    public void ChangeStall(int visitorId, ClientSession session, Stall stall, IEnumerable<StallDeal> deals)
    {
        lock (_lock)
        {
            foreach (StallDeal deal in deals)
                stall.Items[deal.Position] = stall.Items[deal.Position] with { Count = stall.Items[deal.Position].Count - deal.Count };
            if (Find(stall.OwnerId, stall.Session) is not Presence owner)
                return;
            GameDataPacket packet = new(new StallChangedData(owner.Id));
            foreach (Presence visitor in owner.Visible.Where(p => p.StallOwner == owner))
                visitor.Session.Post(packet);
        }
    }

    public sealed record Stall(int Id, int OwnerId, ClientSession Session, string Name, List<StallItem> Items)
    {
        /// <summary>The client asks for the name again when it changes.</summary>
        public byte Version => (byte)Id;
    }
}
