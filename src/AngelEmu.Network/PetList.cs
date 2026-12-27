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

/// <summary>What a character rides now.</summary>
/// <param name="Index">The place of the pet.</param>
internal sealed record Mount(int Index, int Template, float Speed);

/// <summary>The pets of a character. Every change is also written to the character.</summary>
internal sealed class PetList
{
    // TODO: a new character has only 1 in a recorded session, and some items give more places.
    public const int Capacity = 10;

    private readonly Character _character;
    private readonly SortedDictionary<int, StoredPet> _pets;

    public PetList(Character character)
    {
        _character = character;
        _pets = new SortedDictionary<int, StoredPet>(JsonSerializer.Deserialize<Dictionary<int, StoredPet>>(character.Pets ?? "{}") ?? []);
    }

    public PetsData Describe() => new([.. _pets.Select(p => Describe(p.Key, p.Value))]);

    public OwnPet? Find(int index) => _pets.TryGetValue(index, out StoredPet? pet) ? Describe(index, pet) : null;

    /// <returns>Null when there is no place for it.</returns>
    public OwnPet? TryAdd(int template, int egg)
    {
        int index = Enumerable.Range(0, Capacity).FirstOrDefault(i => !_pets.ContainsKey(i), -1);
        if (index < 0)
            return null;
        _pets[index] = new StoredPet(template, egg);
        Store();
        return Find(index);
    }

    public void Remove(int index)
    {
        _pets.Remove(index);
        Store();
    }

    private void Store() => _character.Pets = JsonSerializer.Serialize(_pets);

    private static OwnPet Describe(int index, StoredPet pet) => new(index, pet.Template, pet.Egg);

    private sealed record StoredPet(int Template, int Egg);
}
