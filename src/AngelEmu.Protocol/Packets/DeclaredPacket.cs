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
using System.Collections.Frozen;

namespace AngelEmu.Protocol.Packets;

/// <summary>
/// A packet that is only the list of its fields, in the order they are sent.
/// <see cref="FieldCodec"/> reads and writes them all. Their formats come from
/// the client's code and were not confirmed with a recorded session yet. The
/// client's code has the type of each field but not its name, so the names are
/// what they seem to be, and the ones called Unknown have no known use.
/// </summary>
public abstract record DeclaredPacket(PacketId Id) : ServerPacket(Id)
{
    private static readonly Lazy<FrozenDictionary<PacketId, Type>> Types =
        new(() => FieldCodec.FindTypes<DeclaredPacket>().ToFrozenDictionary(type => ((DeclaredPacket)FieldCodec.CreateBlank(type)).Id));

    public static IReadOnlyCollection<Type> AllTypes => Types.Value.Values;

    /// <returns>Null when the packet is not a declared one.</returns>
    /// <exception cref="InvalidDataException">The body is not in the declared format.</exception>
    public static DeclaredPacket? Parse(PacketId id, ReadOnlySpan<byte> body) =>
        Types.Value.TryGetValue(id, out Type? type) ? (DeclaredPacket)FieldCodec.Read(type, body, FieldOrder.BigEndian) : null;

    /// <summary>Whether the packet has something that must not be in the log.</summary>
    public static bool HasSecrets(PacketId id) => Types.Value.TryGetValue(id, out Type? type) && FieldCodec.HasSecrets(type);

    protected sealed override void WriteBody(PacketWriter writer) => FieldCodec.Write(this, writer, FieldOrder.BigEndian);

    public sealed override string ToString() => FieldCodec.Describe(this);
}
