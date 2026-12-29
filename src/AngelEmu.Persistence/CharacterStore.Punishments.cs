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
namespace AngelEmu.Persistence;

/// <summary>They are not with the characters and the accounts, which may be changing at the same time.</summary>
public sealed partial class CharacterStore
{
    public void BanCharacter(int id, DateTime until) => Change(Punishment.OfCharacter(id), p => p.BannedUntil = until);
    public void BanAccount(uint id, DateTime until) => Change(Punishment.OfAccount(id), p => p.BannedUntil = until);
    public void SilenceCharacter(int id, DateTime until) => Change(Punishment.OfCharacter(id), p => p.SilencedUntil = until);
    public void SilenceAccount(uint id, DateTime until) => Change(Punishment.OfAccount(id), p => p.SilencedUntil = until);

    public bool IsBanned(int characterId, uint accountId) => Has(characterId, accountId, p => p.BannedUntil > DateTime.UtcNow);
    public bool IsAccountBanned(uint id) => _connection.Find<Punishment>(Punishment.OfAccount(id))?.BannedUntil > DateTime.UtcNow;
    public bool IsSilenced(int characterId, uint accountId) => Has(characterId, accountId, p => p.SilencedUntil > DateTime.UtcNow);

    private bool Has(int characterId, uint accountId, Predicate<Punishment> which)
    {
        return _connection.Find<Punishment>(Punishment.OfCharacter(characterId)) is Punishment ofCharacter && which(ofCharacter)
            || _connection.Find<Punishment>(Punishment.OfAccount(accountId)) is Punishment ofAccount && which(ofAccount);
    }

    private void Change(string id, Action<Punishment> change)
    {
        Punishment punishment = _connection.Find<Punishment>(id) ?? new Punishment { Id = id };
        change(punishment);
        _connection.InsertOrReplace(punishment);
    }
}
