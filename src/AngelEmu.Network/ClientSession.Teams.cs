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

/// <summary>What the player asks about teams.</summary>
internal sealed partial class ClientSession
{
    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleTeam(GameDataRequest request)
    {
        PacketReader reader = new(request.Data);
        int id = _character!.Id;
        switch (request.Id)
        {
            case GameDataRequest.InviteToTeam:
                world.InviteToTeam(id, this, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.AcceptTeamInvitation:
                int leader = reader.ReadInt32LittleEndian();
                world.AnswerTeamInvitation(id, this, leader, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.RefuseTeamInvitation:
                world.AnswerTeamInvitation(id, this, reader.ReadInt32LittleEndian(), null);
                break;

            case GameDataRequest.LeaveTeam:
                world.LeaveTeam(id, this);
                break;

            case GameDataRequest.KickFromTeam:
                world.KickFromTeam(id, this, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.TeamPositions:
                world.ShowTeamPositions(id, this, ParseIds(request.Data));
                break;

            case GameDataRequest.ShowPositionToTeam:
                world.ShowPositionToTeam(id, this);
                break;

            case GameDataRequest.AskToJoinTeam:
                world.AskToJoinTeam(id, this, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.AnswerTeamJoinRequest:
                int asking = reader.ReadInt32LittleEndian();
                world.AnswerTeamJoinRequest(id, this, asking, reader.ReadByte() != 0);
                break;

            case GameDataRequest.ChangeTeamLeader:
                world.ChangeTeamLeader(id, this, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.MoveInTeam:
                int place = reader.ReadInt32LittleEndian();
                world.MoveInTeam(id, this, place, reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.SetPickUpMode:
                world.ChangePickUpMode(id, this, (PickUpMode)reader.ReadUInt16LittleEndian());
                break;

            case GameDataRequest.ChangePickUpMode:
                world.ChangePickUpMode(id, this, (PickUpMode)reader.ReadInt32LittleEndian());
                break;

            case GameDataRequest.VoteOnPickUpMode:
                world.VoteOnPickUpMode(id, this, reader.ReadByte() != 0);
                break;

            case GameDataRequest.SelectTargetOf:
                if (world.FindTargetOf(id, this, reader.ReadInt32LittleEndian()) is int target)
                    world.Select(id, this, target);
                break;

            default:
                return false;
        }
        return true;
    }
}
