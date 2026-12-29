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
using System.Buffers.Binary;
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>
/// The client's gshop.data, with what the cash shop sells, or gshop1.data, for the page of
/// the events. They have the time when they were made, the number of items and one record
/// for each. Numbers are little endian.
/// </summary>
public static class ClientCashShop
{
    public const string MainFile = "gshop.data";
    public const string EventFile = "gshop1.data";

    private const int HeaderSize = 8;
    private const int RecordSize = 1477;
    private const int FirstOption = 148;
    private const int OptionSize = 36;
    private const int Options = 4;

    /// <returns>In the order of the client, or nothing when the client does not have it.</returns>
    /// <exception cref="InvalidDataException">The file has another format.</exception>
    public static CashShopOffer[] Load(string clientPath, string file = MainFile)
    {
        string? path = ClientSignatureReader.FindEntry(ClientSignatureReader.FindDataFolder(clientPath), file);
        return path == null ? [] : Read(File.ReadAllBytes(path));
    }

    public static CashShopOffer[] Read(ReadOnlySpan<byte> file)
    {
        int count = file.Length < HeaderSize ? -1 : BinaryPrimitives.ReadInt32LittleEndian(file[4..]);
        if (count < 0 || HeaderSize + (long)count * RecordSize > file.Length)
            throw new InvalidDataException("The cash shop has another format");

        CashShopOffer[] offers = new CashShopOffer[count];
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> record = file.Slice(HeaderSize + i * RecordSize, RecordSize);
            CashShopOption[] options = new CashShopOption[Options];
            for (int option = 0; option < Options; option++)
            {
                ReadOnlySpan<byte> values = record.Slice(FirstOption + option * OptionSize, OptionSize);
                options[option] = new CashShopOption(BinaryPrimitives.ReadInt32LittleEndian(values),
                    TimeSpan.FromSeconds(BinaryPrimitives.ReadUInt32LittleEndian(values[8..])));
            }
            offers[i] = new CashShopOffer(BinaryPrimitives.ReadInt32LittleEndian(record), BinaryPrimitives.ReadInt32LittleEndian(record[140..]),
                BinaryPrimitives.ReadInt32LittleEndian(record[144..]), options);
        }
        return offers;
    }
}
