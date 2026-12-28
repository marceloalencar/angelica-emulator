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
using System.Security.Cryptography;
using SQLite;

namespace AngelEmu.Persistence;

public sealed class AccountStore : IDisposable
{
    private readonly SQLiteConnection _connection;

    public AccountStore(string databasePath)
    {
        _connection = new SQLiteConnection(databasePath);
        _connection.CreateTable<Account>();
    }

    /// <returns>False when the name is already taken.</returns>
    public bool TryCreate(string name, ReadOnlySpan<byte> passwordHash)
    {
        try
        {
            _connection.Insert(new Account { Name = name, PasswordHash = Convert.ToHexString(passwordHash) });
            return true;
        }
        catch (SQLiteException e) when (e.Result == SQLite3.Result.Constraint)
        {
            return false;
        }
    }

    /// <returns>Null when the account does not exist or the password is wrong.</returns>
    public Account? Authenticate(string name, ReadOnlySpan<byte> passwordHash)
    {
        Account? account = _connection.Table<Account>().FirstOrDefault(a => a.Name == name);
        if (account == null)
            return null;
        byte[] expected = Convert.FromHexString(account.PasswordHash);
        return CryptographicOperations.FixedTimeEquals(expected, passwordHash) ? account : null;
    }

    public void RecordLogin(Account account)
    {
        // Only this, since the cash may have changed.
        account.LastLoginAt = DateTime.UtcNow;
        _connection.Execute($"UPDATE {Account.TableName} SET {nameof(Account.LastLoginAt)} = ? WHERE ID = ?", account.LastLoginAt, account.Id);
    }

    public int GetCash(uint accountId) => _connection.Find<Account>(accountId)?.Cash ?? 0;

    /// <returns>False when there is not enough.</returns>
    public bool TryPayWithCash(uint accountId, int price)
    {
        return _connection.Execute($"UPDATE {Account.TableName} SET {nameof(Account.Cash)} = {nameof(Account.Cash)} - ? WHERE ID = ? AND {nameof(Account.Cash)} >= ?",
            price, accountId, price) > 0;
    }

    public void Dispose() => _connection.Dispose();
}
