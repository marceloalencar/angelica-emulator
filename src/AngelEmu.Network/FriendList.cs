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
using System.Text.Json;
using AngelEmu.Persistence;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>The friends of a character. Every change is also written to the character.</summary>
internal sealed class FriendList
{
    // The client has a limit too, but it was not found.
    public const int MaxFriends = 100;
    private const int MaxGroups = 20;
    private const int MaxTextLength = 32;

    private readonly Character _character;
    private readonly List<FriendGroup> _groups;
    private readonly List<Entry> _friends;

    public FriendList(Character character)
    {
        _character = character;
        Stored stored = JsonSerializer.Deserialize<Stored>(character.Friends ?? "{}")!;
        _groups = stored.Groups ?? [];
        _friends = stored.Friends ?? [];
    }

    public IReadOnlyList<FriendGroup> Groups => _groups;
    public IReadOnlyList<Entry> Friends => _friends;

    public bool Has(int characterId) => _friends.Exists(f => f.CharacterId == characterId);

    public void Add(int characterId)
    {
        _friends.Add(new Entry(characterId, 0, ""));
        Store();
    }

    public bool Remove(int characterId)
    {
        bool removed = _friends.RemoveAll(f => f.CharacterId == characterId) > 0;
        Store();
        return removed;
    }

    /// <param name="name">Empty to remove the group. Its friends stay without one.</param>
    public bool TryNameGroup(byte group, string name)
    {
        int index = _groups.FindIndex(g => g.Id == group);
        if (group == 0 || name.Length > MaxTextLength || index < 0 && (name.Length == 0 || _groups.Count >= MaxGroups))
            return false;
        if (index >= 0)
            _groups.RemoveAt(index);
        if (name.Length > 0)
            _groups.Insert(index < 0 ? _groups.Count : index, new FriendGroup(group, name));
        else
            _friends.ForEach(f => f.Group = f.Group == group ? (byte)0 : f.Group);
        Store();
        return true;
    }

    public bool TryMove(int characterId, byte group)
    {
        if (Find(characterId) is not Entry friend || group != 0 && !_groups.Exists(g => g.Id == group))
            return false;
        friend.Group = group;
        Store();
        return true;
    }

    public bool TryWriteNote(int characterId, string note)
    {
        if (note.Length > MaxTextLength || Find(characterId) is not Entry friend)
            return false;
        friend.Note = note;
        Store();
        return true;
    }

    private Entry? Find(int characterId) => _friends.Find(f => f.CharacterId == characterId);

    private void Store() => _character.Friends = JsonSerializer.Serialize(new Stored(_groups, _friends));

    public sealed class Entry(int characterId, byte group, string note)
    {
        public int CharacterId { get; } = characterId;
        public byte Group { get; set; } = group;
        public string Note { get; set; } = note;
    }

    private sealed record Stored(List<FriendGroup>? Groups = null, List<Entry>? Friends = null);
}
