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
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>Reads how many points each VIP level needs from the client, which shows them.</summary>
public static class ClientVip
{
    /// <returns>Without levels when the client does not have them.</returns>
    public static VipRules Load(string clientPath)
    {
        return ClientPackage.Read(clientPath, "configs.pck", @"configs\vipconfig.ini") is byte[] file ? Parse(Encoding.Latin1.GetString(file)) : new VipRules();
    }

    public static VipRules Parse(string text)
    {
        Dictionary<string, List<int>> sections = [];
        List<int> values = [];
        int price = 0;
        foreach (string line in text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith('['))
            {
                sections[line.Trim('[', ']')] = values = [];
                continue;
            }
            string[] parts = line.Split('=', StringSplitOptions.TrimEntries);
            if (parts.Length != 2 || !int.TryParse(parts[1], out int value))
                continue;
            values.Add(value);
            if (parts[0] == "FirstCashReviveCost")
                price = value;
        }
        List<int> needed = sections.GetValueOrDefault("VipScoreNeed") ?? [];
        List<int> lost = sections.GetValueOrDefault("VipScoreReducePerDay") ?? [];
        return needed.Count == lost.Count ? new VipRules { Needed = needed, LostEachDay = lost, RevivalPrice = price } : new VipRules();
    }
}
