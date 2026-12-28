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

/// <summary>Flying and riding.</summary>
internal sealed partial class World
{
    /// <returns>False when nothing changed.</returns>
    public bool SetFlying(int characterId, ClientSession session, bool flies)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } player || player.Fighter.IsFlying == flies)
                return false;
            if (flies)
                Dismount(player);
            if (player.CarriedBy != null)
                StopCarrying(player);
            player.Fighter.IsSitting = false;
            player.Fighter.IsFlying = flies;
            ShowToAll(player, flies ? new FlightStartedData(characterId) : new FlightEndedData(characterId));
            return true;
        }
    }

    /// <summary>Puts the character on a mount.</summary>
    /// <returns>False when it can't be done now.</returns>
    public bool Ride(int characterId, ClientSession session, Mount mount)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter: { IsDead: false, IsFlying: false } } player)
                return false;
            Dismount(player);
            StopCarrying(player);
            player.Fighter.IsSitting = false;
            player.Fighter.Ride(mount);
            ShowToAll(player, new MountedData(characterId, mount.Template));
            session.Post(new GameDataPacket(new OwnSpeedData(characterId, player.Fighter.Stats),
                new PetSummonedData(mount.Index, mount.Template), new PetSkillsData(), new PetActionEndedData()));
            return true;
        }
    }

    /// <summary>Does nothing when it is not on a mount.</summary>
    public void Dismount(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                Dismount(player);
        }
    }

    private void Dismount(Presence player)
    {
        if (player.Fighter.Mount is not Mount mount)
            return;
        if (player.CarryKind == CarryKind.SharedMount)
            StopCarrying(player);
        player.Fighter.Ride(null);
        player.Session.Post(new GameDataPacket(new PetRecalledData(mount.Index, mount.Template)));
        ShowToAll(player, new MountedData(player.Id, 0));
        player.Session.Post(new GameDataPacket(new OwnSpeedData(player.Id, player.Fighter.Stats)));
    }

    private static void ShowToAll(Presence player, GameData action)
    {
        GameDataPacket packet = new(action);
        player.Session.Post(packet);
        foreach (Presence other in player.Viewers)
            other.Session.Post(packet);
    }
}
