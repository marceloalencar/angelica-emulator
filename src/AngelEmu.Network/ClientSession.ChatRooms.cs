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

/// <summary>Rooms that players create to talk.</summary>
internal sealed partial class ClientSession
{
    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleChatRooms(RawPacket packet)
    {
        (int id, string name) = (_character!.Id, _character.Name);
        switch (packet.Id)
        {
            case PacketId.CreateChatRoom:
                world.CreateChatRoom(id, this, name, CreateChatRoomRequest.Parse(packet.Body));
                return true;

            case PacketId.JoinChatRoom:
                world.JoinChatRoom(id, this, name, JoinChatRoomRequest.Parse(packet.Body));
                return true;

            case PacketId.InviteToChatRoom:
                InviteToChatRoomRequest request = InviteToChatRoomRequest.Parse(packet.Body);
                world.InviteToChatRoom(id, this, request.InvitedId != 0 ? request.InvitedId : characters.Find(request.InvitedName)?.Id);
                return true;

            case PacketId.ChatRoomInvitationReply:
                ChatRoomInvitationReply reply = ChatRoomInvitationReply.Parse(packet.Body);
                world.RefuseChatRoom(id, this, reply.InvitedBy != id ? reply.InvitedBy : reply.InvitedId);
                return true;

            case PacketId.LeaveChatRoom:
                world.LeaveChatRoom(id, this);
                return true;

            case PacketId.ExpelFromChatRoom:
                world.ExpelFromChatRoom(id, this, ExpelledFromChatRoom.Parse(packet.Body).CharacterId);
                return true;

            case PacketId.ChatRoomMessage:
                if (!IsSilenced())
                    world.SayInChatRoom(id, this, ChatRoomMessage.Parse(packet.Body));
                return true;

            case PacketId.GetChatRooms:
                Post(world.DescribeChatRooms(ChatRoomsRequest.Parse(packet.Body)));
                return true;

            default:
                return false;
        }
    }
}
