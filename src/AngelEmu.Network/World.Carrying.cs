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

/// <summary>Characters that carry others, and what two of them do together.</summary>
internal sealed partial class World
{
    private const float TouchDistance = 10;

    /// <param name="carries">If it is the player who will carry the other, and not the opposite.</param>
    public void AskToCarry(int characterId, ClientSession session, CarryKind kind, int targetId, bool carries)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            if (!Enum.IsDefined(kind) || player.Visible.FirstOrDefault(c => c.Id == targetId) is not Presence target
                || !CanCarry(kind, carries ? player : target, carries ? target : player))
                Refuse(player, RefusalReason.CannotInteract);
            else if (!TryAsk(carries ? AskedFor.BeingCarried : AskedFor.Carrying, player, target, (int)kind))
                Refuse(player, RefusalReason.AlreadyInvited);
            else
                target.Session.Post(new GameDataPacket(carries ? new CarryInvitationData(kind, characterId) : new CarryRequestData(kind, characterId)));
        }
    }

    /// <param name="carries">If the player was asked to carry the other.</param>
    public void AnswerCarry(int characterId, ClientSession session, CarryKind kind, int otherId, bool carries, bool accepts)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player
                || !TryTakeAnswer(carries ? AskedFor.Carrying : AskedFor.BeingCarried, otherId, characterId, out int asked) || asked != (int)kind
                || !_characters.TryGetValue(otherId, out Presence? other))
                return;
            Presence carrier = carries ? player : other;
            Presence carried = carries ? other : player;
            if (!accepts || !player.Visible.Contains(other) || !CanCarry(kind, carrier, carried))
            {
                other.Session.Post(new GameDataPacket(carries
                    ? new CarryRequestRefusedData(kind, characterId) : new CarryInvitationRefusedData(kind, characterId)));
                return;
            }
            carrier.Carried.Add(carried);
            carrier.CarryKind = kind;
            carried.CarriedBy = carrier;
            carried.Pose = carrier.Pose = null;
            MoveCarried(carrier);
            ShowToAll(carrier, DescribeCarried(carrier));
        }
    }

    private static bool CanCarry(CarryKind kind, Presence carrier, Presence carried)
    {
        return carrier.Fighter is { IsDead: false } && carried.Fighter is { IsDead: false, IsFlying: false, Mount: null }
            && carrier.CarriedBy == null && carried.CarriedBy == null && carried.Carried.Count == 0
            && (kind == CarryKind.SharedMount ? carrier.Fighter.Mount != null : carrier.Fighter.Mount == null)
            && (carrier.Carried.Count == 0 || kind == CarryKind.SharedMount && carrier.CarryKind == kind && carrier.Carried.Count < CarryStartedData.MaxCarried)
            && carrier.Position.DistanceTo(carried.Position) <= TouchDistance;
    }

    public void StopCarrying(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                StopCarrying(player);
        }
    }

    /// <summary>For who carries and for who is carried. Nothing happens to the others.</summary>
    private void StopCarrying(Presence player)
    {
        if (player.CarriedBy is Presence carrier)
        {
            // The others stay on the mount.
            player.CarriedBy = null;
            carrier.Carried.Remove(player);
            ShowToAll(player, new CarryEndedData(player.Id));
            if (carrier.Carried.Count == 0)
                ShowToAll(carrier, new CarryEndedData(carrier.Id));
            return;
        }
        if (player.Carried.Count == 0)
            return;
        foreach (Presence carried in player.Carried)
        {
            carried.CarriedBy = null;
            ShowToAll(carried, new CarryEndedData(carried.Id));
        }
        player.Carried.Clear();
        ShowToAll(player, new CarryEndedData(player.Id));
    }

    /// <summary>The clients move who is carried by themselves.</summary>
    private void MoveCarried(Presence carrier)
    {
        foreach (Presence carried in carrier.Carried.ToList())
        {
            carried.Session.TakeTo(carrier.Position);
            Move(carried, carrier.Position, null, null);
        }
    }

    private static CarryStartedData DescribeCarried(Presence carrier) => new(carrier.CarryKind, carrier.Id, [.. carrier.Carried.Select(c => c.Id)]);

    /// <summary>The character stays in a pose until it does something else.</summary>
    public void Pose(int characterId, ClientSession session, ushort emote)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false, CarriedBy: null } player)
                return;
            player.Pose = emote;
            ShowToAll(player, new EmoteData(characterId, emote));
        }
    }

    /// <summary>The client has no way to ask the other one, so it is not asked.</summary>
    public void ShareEmote(int characterId, ClientSession session, int otherId, ushort emote)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } player
                || player.Visible.FirstOrDefault(c => c.Id == otherId) is not { Fighter: { IsDead: false, IsFighting: false } } other
                || player.Position.DistanceTo(other.Position) > TouchDistance)
            {
                session.Post(new GameDataPacket(new RefusedData(RefusalReason.CannotInteract)));
                return;
            }
            ShowToAll(player, new SharedEmoteData(characterId, otherId, emote));
        }
    }
}
