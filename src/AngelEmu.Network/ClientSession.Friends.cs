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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>The list of friends, and what they write.</summary>
internal sealed partial class ClientSession
{
    private const int MaxSavedMessages = 100;

    private FriendList? _friends;

    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleFriends(RawPacket packet)
    {
        int id = _character!.Id;
        switch (packet.Id)
        {
            case PacketId.GetFriends:
                lock (_stateLock)
                    ShowFriends();
                return true;

            case PacketId.GetSavedMessages:
                ShowSavedMessages();
                return true;

            case PacketId.AddFriend:
                AskFriend(FriendRequest.Parse(packet.Id, packet.Body));
                return true;

            case PacketId.FriendQuestion:
                FriendAnswer answer = FriendAnswer.Parse(packet.Body);
                // Not with the lock of this session, since it uses the one of the other.
                if (world.TakeFriendAnswer(id, this, answer.Number) is ClientSession asking)
                    asking.AddFriend(answer.Number, id, answer.Result == 0);
                return true;

            case PacketId.SetGroupName or PacketId.SetFriendGroup or PacketId.DeleteFriend or PacketId.SetFriendNote:
                lock (_stateLock)
                    ChangeFriends(packet.Id, FriendRequest.Parse(packet.Id, packet.Body));
                return true;

            default:
                return false;
        }
    }

    private void ShowFriends()
    {
        List<Friend> friends = [];
        foreach (FriendList.Entry entry in _friends!.Friends)
        {
            // It may have been deleted.
            if (characters.Find(entry.CharacterId) is not Character friend)
                continue;
            friends.Add(DescribeFriend(friend, entry.Group));
        }
        Post(new FriendsReply(_character!.Id, _friends.Groups, friends));
        ShowFriendDetails();
    }

    /// <summary>The client keeps the ones of the enemies apart, but forgets all of them each time. It must already know both lists.</summary>
    private void ShowFriendDetails()
    {
        List<FriendDetails> details = [];
        foreach ((int id, string note) in _friends!.Friends.Select(f => (f.CharacterId, f.Note)).Concat(_enemies.Select(e => (e.CharacterId, ""))))
        {
            if (characters.Find(id) is Character other)
                details.Add(new FriendDetails(other.AccountId, id, other.Level, other.LastSeenAt ?? other.CreatedAt, DateTimeOffset.UtcNow, note));
        }
        Post(new FriendDetailsReply(_character!.Id, details, []));
    }

    private Friend DescribeFriend(Character friend, byte group)
    {
        return new Friend(friend.Id, new CharacterInfo(friend.Info).Class, group, friend.Name, world.IsIn(friend.Id));
    }

    private void AskFriend(FriendRequest request)
    {
        Character character = _character!;
        Character? target = request.FriendId != 0 ? characters.Find(request.FriendId) : characters.Find(request.Text);
        AddFriendResult? problem;
        lock (_stateLock)
        {
            problem = target == null || target.Id == character.Id ? AddFriendResult.NotOnline
                : _friends!.Has(target.Id) ? AddFriendResult.AlreadyFriend
                : _friends.Friends.Count >= FriendList.MaxFriends ? AddFriendResult.ListIsFull : null;
        }
        if (problem == null && !world.AskToBeFriend(character.Id, this, target!.Id, character.Name))
            problem = AddFriendResult.NotOnline;
        if (problem is AddFriendResult result)
            Post(new AddFriendReply(result, null));
    }

    /// <summary>The other one answered. It only enters this list, and not the opposite.</summary>
    private void AddFriend(int characterId, int friendId, bool accepted)
    {
        lock (_stateLock)
        {
            if (!_inWorld || _character?.Id != characterId || characters.Find(friendId) is not Character friend)
                return;
            if (!accepted || _friends!.Has(friendId))
            {
                Post(new AddFriendReply(accepted ? AddFriendResult.AlreadyFriend : AddFriendResult.Refused, null));
                return;
            }
            _friends.Add(friendId);
            StoreFriends();
            Post(new AddFriendReply(AddFriendResult.Success, DescribeFriend(friend, 0)));
        }
    }

    private void ChangeFriends(PacketId what, FriendRequest request)
    {
        int id = _character!.Id;
        FriendList friends = _friends!;
        ServerPacket? reply = what switch
        {
            PacketId.SetGroupName => friends.TryNameGroup(request.Group, request.Text) ? new SetGroupNameReply(id, request.Group, request.Text) : null,
            PacketId.SetFriendGroup => friends.TryMove(request.FriendId, request.Group) ? new SetFriendGroupReply(id, request.FriendId, request.Group) : null,
            PacketId.DeleteFriend => friends.Remove(request.FriendId) ? new DeleteFriendReply(id, request.FriendId) : null,
            _ => friends.TryWriteNote(request.FriendId, request.Text) ? new SetFriendNoteReply(id, request.FriendId, request.Text) : null
        };
        if (reply == null)
            return;
        StoreFriends();
        Post(reply);
    }

    private void StoreFriends()
    {
        characters.Update(_character!);
        world.Follow(_character!.Id, this, _friends!.Friends.Select(f => f.CharacterId));
    }

    /// <summary>For someone who is not in the world now.</summary>
    /// <returns>False when it does not exist or has too many already.</returns>
    private bool TrySave(PrivateChat message)
    {
        if (message.Channel != PrivateChat.Friend || characters.CountMessages(message.ToId) >= MaxSavedMessages)
            return false;
        characters.Save(new SavedMessage { From = message.FromId, To = message.ToId, FromName = message.From, Text = message.Text, SentAt = DateTime.UtcNow });
        return true;
    }

    private void ShowSavedMessages()
    {
        Character character = _character!;
        List<SavedMessage> messages = characters.TakeMessages(character.Id);
        if (messages.Count > 0)
            logger.LogInformation("Character {Name} received {Count} saved messages", character.Name, messages.Count);
        Post(new SavedMessagesReply(character.Id, [.. messages.Select(m => new PrivateChat(
            PrivateChat.Friend, 0, m.FromName, m.From, character.Name, character.Id, m.Text, [], 0, 0))]));
    }
}
