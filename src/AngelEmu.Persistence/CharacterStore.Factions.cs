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
using SQLite;

namespace AngelEmu.Persistence;

/// <summary>Factions. More than one player changes them at the same time, so each change checks what it depends on.</summary>
public sealed partial class CharacterStore
{
    private readonly Lock _factionLock = new();

    public Faction? FindFaction(int id) => _connection.Find<Faction>(id);

    /// <returns>Null when the character is in no faction.</returns>
    public FactionMember? FindMember(int characterId) => FindFormerMember(characterId) is { FactionId: not 0 } member ? member : null;

    /// <summary>Also finds one that left its faction.</summary>
    public FactionMember? FindFormerMember(int characterId) => _connection.Find<FactionMember>(characterId);

    /// <summary>The ones with the highest positions first.</summary>
    public List<FactionMember> ListMembers(int factionId) =>
        [.. _connection.Table<FactionMember>().Where(m => m.FactionId == factionId).ToList().OrderBy(m => m.Role).ThenBy(m => m.CharacterId)];

    /// <returns>Null when the name is already taken, or the character is in a faction.</returns>
    public Faction? TryCreateFaction(string name, int masterId)
    {
        lock (_factionLock)
        {
            if (FindMember(masterId) != null || _connection.Table<Faction>().FirstOrDefault(f => f.Name == name) != null)
                return null;
            Faction faction = new() { Name = name, CreatedAt = DateTime.UtcNow };
            _connection.RunInTransaction(() =>
            {
                _connection.Insert(faction);
                Join(faction.Id, masterId, FactionMember.Master);
            });
            return faction;
        }
    }

    /// <returns>False when it is full, does not exist, or the character is in one.</returns>
    public bool TryJoinFaction(int factionId, int characterId, int limit)
    {
        lock (_factionLock)
        {
            if (FindFaction(factionId) == null || FindMember(characterId) != null || ListMembers(factionId).Count >= limit)
                return false;
            Join(factionId, characterId, FactionMember.Member);
            return true;
        }
    }

    /// <returns>False when it is not in the faction, or is its master.</returns>
    public bool TryLeaveFaction(int factionId, int characterId)
    {
        lock (_factionLock)
        {
            if (FindMember(characterId) is not FactionMember member || member.FactionId != factionId || member.Role == FactionMember.Master)
                return false;
            Leave(member);
            return true;
        }
    }

    /// <param name="change">Receives who does it and who it is done to, and says if it is possible.</param>
    public bool TryChangeMembers(int characterId, int otherId, Func<FactionMember, FactionMember, bool> change)
    {
        lock (_factionLock)
        {
            if (FindMember(characterId) is not FactionMember member || FindMember(otherId) is not FactionMember other
                || other.FactionId != member.FactionId || !change(member, characterId == otherId ? member : other))
                return false;
            _connection.UpdateAll(characterId == otherId ? [member] : new[] { member, other });
            return true;
        }
    }

    /// <param name="change">Says if it is possible.</param>
    public bool TryChangeFaction(int factionId, Func<Faction, bool> change)
    {
        lock (_factionLock)
            return FindFaction(factionId) is Faction faction && change(faction) && _connection.Update(faction) > 0;
    }

    public void DeleteFaction(int factionId)
    {
        lock (_factionLock)
        {
            _connection.RunInTransaction(() =>
            {
                foreach (FactionMember member in ListMembers(factionId))
                    Leave(member);
                _connection.Delete<Faction>(factionId);
            });
        }
    }

    private void Join(int factionId, int characterId, byte role)
    {
        _connection.InsertOrReplace(new FactionMember { CharacterId = characterId, FactionId = factionId, Role = role });
    }

    private void Leave(FactionMember member)
    {
        (member.FactionId, member.Role, member.Title, member.LeftAt) = (0, 0, "", DateTime.UtcNow);
        _connection.Update(member);
    }
}
