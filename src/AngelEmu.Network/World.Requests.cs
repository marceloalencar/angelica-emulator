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

/// <summary>What a character asked another one, while it does not answer.</summary>
internal sealed partial class World
{
    // The client says 30 seconds when it is repeated.
    private const long AnswerTime = 30_000;

    private readonly Dictionary<(AskedFor What, int From, int To), (int Detail, long End)> _questions = [];

    private enum AskedFor
    {
        /// <summary>To join the team of who asks.</summary>
        TeamMember,

        /// <summary>To be in the team of the other.</summary>
        Team,
        Duel,
        Trade,
        Friend,
        Faction,
        ChatRoom,

        /// <summary>To carry who asks.</summary>
        Carrying,

        /// <summary>To let who asks carry the other.</summary>
        BeingCarried
    }

    /// <returns>False when the other one is not in the world.</returns>
    public bool AskToBeFriend(int characterId, ClientSession session, int friendId, string name)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !_characters.TryGetValue(friendId, out Presence? friend))
                return false;
            // Who asks is the number of the question, since there is only one at a time for the same player.
            if (TryAsk(AskedFor.Friend, player, friend))
                friend.Session.Post(new FriendQuestion(characterId, characterId, name));
            return true;
        }
    }

    /// <returns>Who asked, or null when it is gone or did not ask.</returns>
    public ClientSession? TakeFriendAnswer(int characterId, ClientSession session, int askingId)
    {
        lock (_lock)
        {
            return Find(characterId, session) != null && TryTakeAnswer(AskedFor.Friend, askingId, characterId, out _)
                ? _characters.GetValueOrDefault(askingId)?.Session : null;
        }
    }

    /// <summary>The character will know when these enter and leave.</summary>
    public void Follow(int characterId, ClientSession session, IEnumerable<int> friends)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                player.Friends = [.. friends];
        }
    }

    private void TellFriends(Presence player, bool isOnline)
    {
        FriendStatus status = new(player.Id, isOnline);
        foreach (Presence other in _characters.Values.Where(c => c.Friends.Contains(player.Id)))
            other.Session.Post(status);
    }

    /// <param name="detail">Given back with the answer.</param>
    /// <returns>False when the same question is still waiting.</returns>
    private bool TryAsk(AskedFor what, Presence from, Presence to, int detail = 0)
    {
        long now = Environment.TickCount64;
        if (_questions.TryGetValue((what, from.Id, to.Id), out (int Detail, long End) last) && now < last.End)
            return false;
        _questions[(what, from.Id, to.Id)] = (detail, now + AnswerTime);
        return true;
    }

    /// <returns>False when it was not asked, or was too long ago.</returns>
    private bool TryTakeAnswer(AskedFor what, int from, int to, out int detail)
    {
        bool found = _questions.Remove((what, from, to), out (int Detail, long End) question);
        detail = question.Detail;
        return found && Environment.TickCount64 < question.End;
    }

    private void ForgetQuestions(int characterId)
    {
        foreach ((AskedFor, int From, int To) question in _questions.Keys.Where(q => q.From == characterId || q.To == characterId).ToList())
            _questions.Remove(question);
    }

    private static void Refuse(Presence player, RefusalReason reason)
    {
        player.Session.Post(new GameDataPacket(new RefusedData(reason)));
    }
}
