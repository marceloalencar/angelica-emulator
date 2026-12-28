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

/// <summary>What the player does with another one: duels, carrying and shared emotes.</summary>
internal sealed partial class ClientSession
{
    private readonly Lock _placeLock = new();
    private Position? _takenTo;

    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleInteraction(GameDataRequest request)
    {
        PacketReader reader = new(request.Data);
        int id = _character!.Id;
        switch (request.Id)
        {
            case GameDataRequest.AskToDuel:
                world.AskToDuel(id, this, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.AnswerDuel:
                int rival = reader.ReadInt32LittleEndian();
                world.AnswerDuel(id, this, rival, reader.ReadInt32LittleEndian() == 0);
                break;

            case GameDataRequest.AskToBeCarried:
            case GameDataRequest.OfferToCarry:
                CarryKind kind = (CarryKind)reader.ReadInt32LittleEndian();
                world.AskToCarry(id, this, kind, reader.ReadInt32LittleEndian(), request.Id == GameDataRequest.OfferToCarry);
                break;

            case GameDataRequest.AnswerCarryRequest:
            case GameDataRequest.AnswerCarryInvitation:
                CarryKind asked = (CarryKind)reader.ReadInt32LittleEndian();
                int other = reader.ReadInt32LittleEndian();
                world.AnswerCarry(id, this, asked, other, request.Id == GameDataRequest.AnswerCarryRequest, reader.ReadInt32LittleEndian() == 0);
                break;

            case GameDataRequest.StopCarrying:
                world.StopCarrying(id, this);
                break;

            case GameDataRequest.Pose:
                world.Pose(id, this, reader.ReadUInt16LittleEndian());
                break;

            case GameDataRequest.ShareEmote:
                ushort emote = reader.ReadUInt16LittleEndian();
                world.ShareEmote(id, this, reader.ReadInt32LittleEndian(), emote);
                break;

            case GameDataRequest.EnablePvp:
            case GameDataRequest.DisablePvp:
                if (!world.SetPvp(id, this, request.Id == GameDataRequest.EnablePvp))
                    Refuse(RefusalReason.CannotLeavePvp);
                break;

            default:
                return false;
        }
        return true;
    }

    /// <summary>Another player took the character there. It is only applied later, when this session needs the position.</summary>
    public void TakeTo(Position position)
    {
        lock (_placeLock)
            _takenTo = position;
    }

    private void ApplyTakenPlace()
    {
        lock (_placeLock)
        {
            if (_takenTo is not Position position)
                return;
            _takenTo = null;
            _reach = MaxReach;
            MoveTo(position);
        }
    }
}
