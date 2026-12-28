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
/// A message from the world that is only the list of its fields, as
/// <see cref="DeclaredPacket"/> is for the packets. The client refuses the ones
/// whose size is wrong, and its own code for that accepts these formats. The
/// names of the fields are what they seem to be.
/// </summary>
public abstract record DeclaredData(ushort Id) : GameData(Id)
{
    private static readonly Lazy<FrozenDictionary<ushort, Type>> Types =
        new(() => FieldCodec.FindTypes<DeclaredData>().ToFrozenDictionary(type => ((DeclaredData)FieldCodec.CreateBlank(type)).Id));

    public static IReadOnlyCollection<Type> AllTypes => Types.Value.Values;

    /// <param name="data">What comes after the id.</param>
    /// <returns>Null when the message is not a declared one.</returns>
    /// <exception cref="InvalidDataException">The data is not in the declared format.</exception>
    public static DeclaredData? Parse(ushort id, ReadOnlySpan<byte> data) =>
        Types.Value.TryGetValue(id, out Type? type) ? (DeclaredData)FieldCodec.Read(type, data, FieldOrder.LittleEndian) : null;

    protected sealed override void WriteBody(PacketWriter writer) => FieldCodec.Write(this, writer, FieldOrder.LittleEndian);

    public sealed override string ToString() => FieldCodec.Describe(this);
}

/// <summary>
/// The same for the messages that the client sends inside <see cref="GameDataRequest"/>.
/// Their formats are the ones that the client's code writes.
/// </summary>
public abstract record DeclaredRequest(ushort Id)
{
    private static readonly Lazy<FrozenDictionary<ushort, Type>> Types =
        new(() => FieldCodec.FindTypes<DeclaredRequest>().ToFrozenDictionary(type => ((DeclaredRequest)FieldCodec.CreateBlank(type)).Id));

    public static IReadOnlyCollection<Type> AllTypes => Types.Value.Values;

    /// <returns>Null when the message is not a declared one.</returns>
    /// <exception cref="InvalidDataException">The data is not in the declared format.</exception>
    public static DeclaredRequest? Parse(GameDataRequest request) =>
        Types.Value.TryGetValue(request.Id, out Type? type) ? (DeclaredRequest)FieldCodec.Read(type, request.Data, FieldOrder.LittleEndian) : null;

    /// <summary>Whether the message has something that must not be in the log.</summary>
    public static bool HasSecrets(ushort id) => Types.Value.TryGetValue(id, out Type? type) && FieldCodec.HasSecrets(type);

    public GameDataRequest ToRequest()
    {
        PacketWriter writer = new();
        FieldCodec.Write(this, writer, FieldOrder.LittleEndian);
        return new GameDataRequest(Id, writer.Written.ToArray());
    }

    public sealed override string ToString() => FieldCodec.Describe(this);
}

/// <summary>A game message that has a whole packet inside, without the length that comes before its body.</summary>
public interface IPacketCarrier
{
    int PacketId { get; }

    byte[] Body { get; }
}
