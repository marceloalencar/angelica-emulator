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

public sealed class CharacterStore : IDisposable
{
    private readonly SQLiteConnection _connection;

    public CharacterStore(string databasePath)
    {
        _connection = new SQLiteConnection(databasePath);
        _connection.CreateTable<Character>();
    }

    /// <returns>Null when the name is already taken.</returns>
    public Character? TryCreate(uint accountId, string name, ReadOnlySpan<byte> info)
    {
        Character character = new() { AccountId = accountId, Name = name, CreatedAt = DateTime.UtcNow, Info = info.ToArray() };
        try
        {
            _connection.Insert(character);
            return character;
        }
        catch (SQLiteException e) when (e.Result == SQLite3.Result.Constraint)
        {
            return null;
        }
    }

    /// <summary>The account's characters, oldest first.</summary>
    public List<Character> List(uint accountId)
    {
        return _connection.Table<Character>().Where(c => c.AccountId == accountId).OrderBy(c => c.Id).ToList();
    }

    /// <summary>Any account's character, or null.</summary>
    public Character? Find(int id) => _connection.Find<Character>(id);

    /// <summary>Upper and lower case letters are the same.</summary>
    public Character? Find(string name) => _connection.Table<Character>().FirstOrDefault(c => c.Name == name);

    public void Update(Character character) => _connection.Update(character);

    /// <summary>All of them or none, for what passes from one to the other.</summary>
    public void Update(params Character[] characters) => _connection.UpdateAll(characters);

    public void Dispose() => _connection.Dispose();
}
