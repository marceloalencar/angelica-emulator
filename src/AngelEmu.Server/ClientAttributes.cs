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
using System.Text;
using System.Text.RegularExpressions;
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>
/// The client's item_ext_prop.txt, which tells what each extra attribute of the items changes.
/// It has blocks as "type: 35 { 498, 499 }", with the numbers of the attributes.
/// </summary>
public static partial class ClientAttributes
{
    /// <returns>The type of each attribute, or nothing when the client does not have the file.</returns>
    public static Dictionary<int, int> Load(string clientPath)
    {
        return ClientPackage.Read(clientPath, "configs.pck", @"configs\item_ext_prop.txt") is byte[] file ? Parse(Encoding.Latin1.GetString(file)) : [];
    }

    public static Dictionary<int, int> Parse(string text)
    {
        Dictionary<int, int> types = [];
        foreach (Match block in Blocks().Matches(Comments().Replace(text, "")))
        {
            foreach (Match number in Numbers().Matches(block.Groups[2].Value))
                types[int.Parse(number.Value)] = int.Parse(block.Groups[1].Value);
        }
        return types;
    }

    /// <returns>Null for the ones that the server does not use yet.</returns>
    public static ItemBonus? Describe(int type, int value)
    {
        // TODO: the ones in percentages, critical hits, speed, attributes and others.
        return type switch
        {
            0 => new ItemBonus { Damage = value, MaxDamage = value },
            1 => new ItemBonus { MaxDamage = value },
            3 => new ItemBonus { MagicDamage = value, MaxMagicDamage = value },
            4 => new ItemBonus { MaxMagicDamage = value },
            12 => new ItemBonus { Defense = value },
            14 => new ItemBonus { MagicDefense = value },
            35 => new ItemBonus { Health = value },
            36 => new ItemBonus { Mana = value },
            50 => new ItemBonus { Evasion = value },
            _ => null
        };
    }

    [GeneratedRegex(@"/\*.*?\*/|//[^\n]*", RegexOptions.Singleline)]
    private static partial Regex Comments();

    [GeneratedRegex(@"type:\s*(\d+)\s*\{([^}]*)\}")]
    private static partial Regex Blocks();

    [GeneratedRegex(@"\d+")]
    private static partial Regex Numbers();
}
