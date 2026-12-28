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

/// <summary>Rooms that players create to talk. They exist while who created them is there.</summary>
internal sealed partial class World
{
    // The client always asks for 30.
    private const ushort MaxChatRoomCapacity = 30;
    private const int MaxChatRoomSubject = 32;
    private const int MaxChatRoomPassword = 16;
    private const int ChatRoomsPerPage = 20;

    private readonly SortedDictionary<ushort, ChatRoom> _chatRooms = [];

    public void CreateChatRoom(int characterId, ClientSession session, string name, CreateChatRoomRequest request)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            ChatRoomResult result = ChatRoomResult.Success;
            ushort id = 1;
            while (_chatRooms.ContainsKey(id) && id < ushort.MaxValue - 1)
                id++;
            if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Length > MaxChatRoomSubject || request.Subject.Any(char.IsControl))
                result = ChatRoomResult.InvalidName;
            else if (player.ChatRoom != null || _chatRooms.ContainsKey(id) || request.Password.Length > MaxChatRoomPassword)
                result = ChatRoomResult.CreationFailed;
            if (result != ChatRoomResult.Success)
            {
                session.Post(new ChatRoomCreatedReply(result, 0, request.Subject, 0, false));
                return;
            }
            ChatRoom room = new(id, request.Subject, request.Password, Math.Clamp(request.Capacity, (ushort)2, MaxChatRoomCapacity));
            room.Members.Add((player, name));
            _chatRooms[id] = player.ChatRoom = room;
            session.Post(new ChatRoomCreatedReply(result, id, room.Subject, room.Capacity, room.Password != ""));
        }
    }

    public void JoinChatRoom(int characterId, ClientSession session, string name, JoinChatRoomRequest request)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            ChatRoom? room = request.RoomId != 0 ? _chatRooms.GetValueOrDefault(request.RoomId)
                : _chatRooms.Values.FirstOrDefault(r => r.Members[0].Name.Equals(request.OwnerName, StringComparison.OrdinalIgnoreCase));
            ChatRoomResult result =
                room == null ? ChatRoomResult.NotFound :
                player.ChatRoom != null ? ChatRoomResult.Refused :
                room.Password != request.Password ? (request.Password == "" ? ChatRoomResult.NeedsPassword : ChatRoomResult.Refused) :
                room.Members.Count >= room.Capacity ? ChatRoomResult.Full : ChatRoomResult.Success;
            if (room == null || result != ChatRoomResult.Success)
            {
                session.Post(new ChatRoomJoinedReply(result, room?.Id ?? request.RoomId, characterId));
                return;
            }
            ChatRoomJoinedReply reply = new(result, room.Id, characterId, name, room.Subject, room.Members[0].Name, room.Capacity, room.Password != "",
                [.. room.Members.Select(m => (m.Player.Id, m.Name))]);
            // Any of them may invite again later.
            foreach ((Presence member, _) in room.Members)
                TryTakeAnswer(AskedFor.ChatRoom, member.Id, characterId, out _);
            room.Members.Add((player, name));
            player.ChatRoom = room;
            room.Post(reply);
        }
    }

    /// <param name="invitedId">Null when it was not found.</param>
    public void InviteToChatRoom(int characterId, ClientSession session, int? invitedId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { ChatRoom: ChatRoom room } player || invitedId is not int id
                || !_characters.TryGetValue(id, out Presence? invited) || invited.ChatRoom == room)
                return;
            if (TryAsk(AskedFor.ChatRoom, player, invited, room.Id))
            {
                invited.Session.Post(new ChatRoomInvitation(room.Id, invited.Id, characterId, room.Members.First(m => m.Player == player).Name,
                    room.Subject, (ushort)room.Members.Count, room.Capacity, room.Password));
            }
        }
    }

    public void RefuseChatRoom(int characterId, ClientSession session, int invitedBy)
    {
        lock (_lock)
        {
            if (Find(characterId, session) != null && TryTakeAnswer(AskedFor.ChatRoom, invitedBy, characterId, out int room))
                _characters.GetValueOrDefault(invitedBy)?.Session.Post(new ChatRoomInvitationReply((ushort)room, characterId, invitedBy, ChatRoomResult.InvitationRefused));
        }
    }

    public void LeaveChatRoom(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { ChatRoom: ChatRoom room } player)
                return;
            // The client of who created it only closes the window when the server says that the room ended.
            if (room.Members[0].Player == player)
                session.Post(new ChatRoomLeft(room.Id, 0));
            LeaveChatRoom(player);
        }
    }

    public void ExpelFromChatRoom(int characterId, ClientSession session, int expelledId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { ChatRoom: ChatRoom room } player || room.Members[0].Player != player || expelledId == characterId
                || room.Members.FindIndex(m => m.Player.Id == expelledId) is not (> 0 and int index))
                return;
            room.Post(new ExpelledFromChatRoom(room.Id, expelledId, characterId));
            room.Members[index].Player.ChatRoom = null;
            room.Members.RemoveAt(index);
        }
    }

    public void SayInChatRoom(int characterId, ClientSession session, ChatRoomMessage message)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { ChatRoom: ChatRoom room })
                return;
            message = message with { RoomId = room.Id, From = characterId };
            // The client already shows its own secrets.
            if (message.To == 0)
                room.Post(message);
            else
                room.Members.Find(m => m.Player.Id == message.To).Player?.Session.Post(message);
        }
    }

    public ChatRoomsReply DescribeChatRooms(ChatRoomsRequest request)
    {
        lock (_lock)
        {
            IEnumerable<ChatRoom> rooms = request.IsBackwards
                ? _chatRooms.Values.Where(r => r.Id <= request.Start).TakeLast(ChatRoomsPerPage)
                : _chatRooms.Values.Where(r => r.Id > request.Start).Take(ChatRoomsPerPage);
            return new ChatRoomsReply([.. rooms.Select(r => new ChatRoomInfo(
                r.Id, r.Subject, r.Members[0].Name, (ushort)r.Members.Count, r.Capacity, r.Password != ""))], request.IsBackwards);
        }
    }

    private void LeaveChatRoom(Presence player)
    {
        if (player.ChatRoom is not ChatRoom room)
            return;
        bool isOwner = room.Members[0].Player == player;
        room.Members.RemoveAll(m => m.Player == player);
        player.ChatRoom = null;
        room.Post(new ChatRoomLeft(room.Id, isOwner ? 0 : player.Id));
        if (isOwner)
        {
            foreach ((Presence other, _) in room.Members)
                other.ChatRoom = null;
            _chatRooms.Remove(room.Id);
        }
    }

    private sealed record ChatRoom(ushort Id, string Subject, string Password, ushort Capacity)
    {
        /// <summary>The first one is who created it.</summary>
        public List<(Presence Player, string Name)> Members { get; } = [];

        public void Post(ServerPacket packet)
        {
            foreach ((Presence player, _) in Members)
                player.Session.Post(packet);
        }
    }
}
