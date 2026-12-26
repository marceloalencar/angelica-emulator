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
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Server;

/// <summary>
/// Settings, read from <see cref="FileName"/> in the working directory. An
/// environment variable such as ANGELEMU_CLIENTPATH overrides each of them.
/// </summary>
public sealed class ServerOptions
{
    public const string FileName = "angelemu.json";
    public const string EnvironmentPrefix = "ANGELEMU_";

    public int Port { get; set; } = 29000;

    public string DatabasePath { get; set; } = "AngelEmu.db";

    /// <summary>Where the NPCs and monsters are. Without the file there are none.</summary>
    public string NpcsPath { get; set; } = "npcs.json";

    /// <summary>Logs every packet received, to find out how a client behaves.</summary>
    public bool LogPackets { get; set; }

    /// <summary>Client folder. When set, the client signature is computed from it.</summary>
    public string ClientPath { get; set; } = "";

    /// <summary>Client signature in hex, used when ClientPath is not set.</summary>
    public string ClientSignature { get; set; } = "3330303030323561656436623230396639653662303661393234366161323533623678";

    public bool IsPvP { get; set; }
    public bool MoneyBonus { get; set; } = true;
    public bool DropBonus { get; set; } = true;
    public bool SpiritBonus { get; set; } = true;
    public double ExpMultiplier { get; set; } = 1.5;

    public static void CreateFileIfMissing()
    {
        if (!File.Exists(FileName))
            File.WriteAllText(FileName, JsonSerializer.Serialize(new ServerOptions(), new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>Reads the client's files when ClientPath is set.</summary>
    /// <exception cref="InvalidDataException">A setting has an invalid value.</exception>
    public ServerInfo ToServerInfo()
    {
        if (ExpMultiplier is not (>= 0 and <= 25.5))
            throw new InvalidDataException("ExpMultiplier must be between 0 and 25.5.");

        byte[] signature;
        try
        {
            signature = ClientPath == "" ? Convert.FromHexString(ClientSignature) : ClientSignatureReader.Read(ClientPath);
        }
        catch (FormatException)
        {
            throw new InvalidDataException("ClientSignature is not a valid hex value.");
        }
        return new ServerInfo(signature, IsPvP, MoneyBonus, DropBonus, SpiritBonus, ExpMultiplier);
    }
}
