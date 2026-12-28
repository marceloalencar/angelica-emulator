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
using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace AngelEmu.Protocol.Packets;

/// <summary>The order of the bytes of the numbers: the packets have the highest first, and the game messages the lowest.</summary>
internal enum FieldOrder
{
    BigEndian,
    LittleEndian
}

/// <summary>How the size of a list, text or block of bytes is sent before it.</summary>
public enum SizeFormat
{
    /// <summary>See <see cref="CompactUInt"/>. The packets always use it.</summary>
    Compact,

    /// <summary>What most of the game messages use.</summary>
    Int32,
    Int16,
    Byte,

    /// <summary>It is not sent, because it is always the same.</summary>
    Fixed,

    /// <summary>An earlier field has it.</summary>
    Field,

    /// <summary>It is not sent: the content goes until the end of the message.</summary>
    Rest
}

/// <summary>For the lists, texts and blocks of bytes whose size is not in the usual format.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class SizedAttribute : Attribute
{
    public SizedAttribute(SizeFormat format) => Format = format;

    public SizedAttribute(int length) => (Format, Length) = (SizeFormat.Fixed, length);

    /// <param name="field">The name of the earlier field that has the size.</param>
    public SizedAttribute(string field) => (Format, Field) = (SizeFormat.Field, field);

    public SizeFormat Format { get; }

    public int Length { get; }

    public string? Field { get; }
}

/// <summary>For the passwords and others that must not be in the log.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class SecretAttribute : Attribute;

/// <summary>
/// Reads and writes the records whose fields are sent in the same order as the
/// parameters of their constructors: numbers, bytes, text, positions, other
/// records, and lists and dictionaries of them.
/// </summary>
internal static class FieldCodec
{
    private static readonly ConcurrentDictionary<Type, Layout> Layouts = new();

    /// <summary>The types of this project that are not abstract and derive from another.</summary>
    public static IEnumerable<Type> FindTypes<T>() =>
        typeof(FieldCodec).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(T)));

    /// <summary>One with all fields zeroed, for what doesn't depend on them.</summary>
    public static object CreateBlank(Type type)
    {
        Layout layout = GetLayout(type);
        return layout.Constructor.Invoke([.. layout.Fields.Select(field => field.Type.IsValueType ? Activator.CreateInstance(field.Type) : null)]);
    }

    /// <exception cref="InvalidDataException">There are too few or too many bytes.</exception>
    public static object Read(Type type, ReadOnlySpan<byte> data, FieldOrder order)
    {
        PacketReader reader = new(data);
        object result = ReadRecord(type, ref reader, order);
        return reader.Remaining == 0 ? result : throw new InvalidDataException($"{type.Name} left {reader.Remaining} bytes unread");
    }

    public static void Write(object value, PacketWriter writer, FieldOrder order)
    {
        Field[] fields = GetLayout(value.GetType()).Fields;
        foreach (Field field in fields)
        {
            ListSize size = GetSize(field, order, name => fields.Single(f => f.Property.Name == name).Property.GetValue(value));
            WriteValue(field.Property.GetValue(value), field.Type, size, writer, order);
        }
    }

    public static bool HasSecrets(Type type) => GetLayout(type).Fields.Any(field => field.IsSecret);

    /// <summary>The names and values of all fields, for the log.</summary>
    public static string Describe(object value)
    {
        IEnumerable<string> fields = GetLayout(value.GetType()).Fields
            .Select(field => $"{field.Property.Name} = {(field.IsSecret ? "(hidden)" : DescribeValue(field.Property.GetValue(value)))}");
        return $"{value.GetType().Name} {{ {string.Join(", ", fields)} }}";
    }

    private static object ReadRecord(Type type, ref PacketReader reader, FieldOrder order)
    {
        Layout layout = GetLayout(type);
        object?[] values = new object?[layout.Fields.Length];
        for (int i = 0; i < values.Length; i++)
        {
            ListSize size = GetSize(layout.Fields[i], order, name => values[Array.FindIndex(layout.Fields, f => f.Property.Name == name)]);
            values[i] = ReadValue(layout.Fields[i].Type, size, ref reader, order);
        }
        return layout.Constructor.Invoke(values);
    }

    private static ListSize GetSize(Field field, FieldOrder order, Func<string, object?> getValue) => field.Size switch
    {
        null => new ListSize(order == FieldOrder.LittleEndian ? SizeFormat.Int32 : SizeFormat.Compact, 0),
        { Field: string name } => new ListSize(SizeFormat.Fixed, Convert.ToInt32(getValue(name), CultureInfo.InvariantCulture)),
        SizedAttribute size => new ListSize(size.Format, size.Length)
    };

    private static object ReadValue(Type type, ListSize size, ref PacketReader reader, FieldOrder order)
    {
        bool isLittle = order == FieldOrder.LittleEndian;
        if (type == typeof(int))
            return isLittle ? reader.ReadInt32LittleEndian() : reader.ReadInt32();
        if (type == typeof(uint))
            return isLittle ? (uint)reader.ReadInt32LittleEndian() : reader.ReadUInt32();
        if (type == typeof(short))
            return (short)(isLittle ? reader.ReadUInt16LittleEndian() : reader.ReadUInt16());
        if (type == typeof(ushort))
            return isLittle ? reader.ReadUInt16LittleEndian() : reader.ReadUInt16();
        if (type == typeof(byte))
            return reader.ReadByte();
        if (type == typeof(bool))
            return reader.ReadByte() != 0;
        if (type == typeof(long))
            return isLittle ? reader.ReadInt64LittleEndian() : reader.ReadInt64();
        if (type == typeof(float))
            return isLittle ? reader.ReadSingleLittleEndian() : reader.ReadSingle();
        if (type == typeof(Position))
            return isLittle ? reader.ReadPosition() : new Position(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        if (type == typeof(byte[]))
            return ReadBytes(size, ref reader).ToArray();
        if (type == typeof(string))
            return Encoding.Unicode.GetString(ReadBytes(size, ref reader));

        if (IsDictionary(type))
        {
            Type[] types = type.GetGenericArguments();
            IDictionary dictionary = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(types))!;
            for (int left = ReadCount(size, ref reader); left > 0; left--)
            {
                object key = ReadValue(types[0], default, ref reader, order);
                dictionary[key] = ReadValue(types[1], default, ref reader, order);
            }
            return dictionary;
        }

        if (IsList(type))
        {
            Type itemType = type.GetGenericArguments()[0];
            IList list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;
            if (size.Format == SizeFormat.Rest)
            {
                while (reader.Remaining > 0)
                    list.Add(ReadItem(itemType, ref reader, order));
            }
            else
            {
                for (int left = ReadCount(size, ref reader); left > 0; left--)
                    list.Add(ReadItem(itemType, ref reader, order));
            }
            return list;
        }

        return ReadRecord(type, ref reader, order);
    }

    private static object ReadItem(Type type, ref PacketReader reader, FieldOrder order)
    {
        int before = reader.Remaining;
        object item = ReadValue(type, default, ref reader, order);
        // An item without content would make a big count from the network run for a long time.
        return reader.Remaining < before ? item : throw new InvalidDataException($"{type.Name} is empty in a list");
    }

    private static ReadOnlySpan<byte> ReadBytes(ListSize size, ref PacketReader reader) =>
        reader.ReadBytes(size.Format == SizeFormat.Rest ? (uint)reader.Remaining : (uint)ReadCount(size, ref reader));

    private static int ReadCount(ListSize size, ref PacketReader reader)
    {
        uint count = size.Format switch
        {
            SizeFormat.Compact => reader.ReadCompactUInt(),
            SizeFormat.Byte => reader.ReadByte(),
            SizeFormat.Int16 => reader.ReadUInt16LittleEndian(),
            SizeFormat.Int32 => (uint)reader.ReadInt32LittleEndian(),
            _ => (uint)size.Length
        };
        // Checked before reading, since the count may come from the client.
        return count <= reader.Remaining ? (int)count : throw new InvalidDataException($"{count} items in {reader.Remaining} bytes");
    }

    private static void WriteValue(object? value, Type type, ListSize size, PacketWriter writer, FieldOrder order)
    {
        bool isLittle = order == FieldOrder.LittleEndian;
        switch (value)
        {
            case int or uint:
                int number = value is int signed ? signed : (int)(uint)value;
                if (isLittle)
                    writer.WriteInt32LittleEndian(number);
                else
                    writer.WriteInt32(number);
                break;

            case short or ushort:
                ushort small = value is short signedSmall ? (ushort)signedSmall : (ushort)value;
                if (isLittle)
                    writer.WriteUInt16LittleEndian(small);
                else
                    writer.WriteUInt16(small);
                break;

            case byte or bool:
                writer.WriteByte(value is byte single ? single : (bool)value ? (byte)1 : (byte)0);
                break;

            case long big:
                if (isLittle)
                    writer.WriteInt64LittleEndian(big);
                else
                    writer.WriteInt64(big);
                break;

            case float real:
                if (isLittle)
                    writer.WriteSingleLittleEndian(real);
                else
                    writer.WriteSingle(real);
                break;

            case Position position when isLittle:
                writer.WritePosition(position);
                break;

            case Position position:
                writer.WriteSingle(position.X);
                writer.WriteSingle(position.Height);
                writer.WriteSingle(position.Z);
                break;

            case byte[] bytes:
                WriteCount(bytes.Length, size, writer);
                writer.WriteBytes(bytes);
                break;

            case string text:
                WriteValue(Encoding.Unicode.GetBytes(text), typeof(byte[]), size, writer, order);
                break;

            case null:
                throw new InvalidOperationException($"A field of type {type.Name} has no value.");

            case IEnumerable when IsDictionary(type):
                // The client's dictionaries are in the order of their keys.
                IDictionary dictionary = (IDictionary)value;
                WriteCount(dictionary.Count, size, writer);
                foreach (object key in dictionary.Keys.Cast<object>().Order())
                {
                    WriteValue(key, key.GetType(), default, writer, order);
                    WriteValue(dictionary[key], type.GetGenericArguments()[1], default, writer, order);
                }
                break;

            case IEnumerable when IsList(type):
                object?[] items = [.. ((IEnumerable)value).Cast<object?>()];
                WriteCount(items.Length, size, writer);
                foreach (object? item in items)
                    WriteValue(item, type.GetGenericArguments()[0], default, writer, order);
                break;

            default:
                Write(value, writer, order);
                break;
        }
    }

    private static void WriteCount(int count, ListSize size, PacketWriter writer)
    {
        switch (size.Format)
        {
            case SizeFormat.Compact:
                writer.WriteCompactUInt((uint)count);
                break;

            case SizeFormat.Byte:
                writer.WriteByte(checked((byte)count));
                break;

            case SizeFormat.Int16:
                writer.WriteUInt16LittleEndian(checked((ushort)count));
                break;

            case SizeFormat.Int32:
                writer.WriteInt32LittleEndian(count);
                break;

            case SizeFormat.Fixed when count != size.Length:
                throw new InvalidOperationException($"The list has {count} items instead of {size.Length}.");
        }
    }

    private static string DescribeValue(object? value) => value switch
    {
        byte[] bytes => Convert.ToHexString(bytes),
        // It comes from the player, and a line break would look like another line of the log.
        string text => $"\"{string.Concat(text.Select(c => char.IsControl(c) ? '?' : c))}\"",
        IDictionary dictionary => $"[{string.Join(", ", dictionary.Keys.Cast<object>().Select(key => $"{key}: {DescribeValue(dictionary[key])}"))}]",
        IEnumerable list => $"[{string.Join(", ", list.Cast<object?>().Select(DescribeValue))}]",
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        null => "nothing",
        _ when value.GetType().Namespace == typeof(FieldCodec).Namespace => Describe(value),
        _ => value.ToString()!
    };

    private static bool IsList(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>);

    private static bool IsDictionary(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyDictionary<,>);

    private static Layout GetLayout(Type type) => Layouts.GetOrAdd(type, static type =>
    {
        // Records also have a constructor that copies them, but it is not public.
        ConstructorInfo constructor = type.GetConstructors().Single();
        return new Layout(constructor, [.. constructor.GetParameters().Select(parameter => new Field(
            type.GetProperty(parameter.Name!)!, parameter.ParameterType, parameter.GetCustomAttribute<SizedAttribute>(),
            parameter.GetCustomAttribute<SecretAttribute>() != null))]);
    });

    /// <param name="Length">Only for <see cref="SizeFormat.Fixed"/>.</param>
    private readonly record struct ListSize(SizeFormat Format, int Length);

    private sealed record Field(PropertyInfo Property, Type Type, SizedAttribute? Size, bool IsSecret);

    private sealed record Layout(ConstructorInfo Constructor, Field[] Fields);
}
