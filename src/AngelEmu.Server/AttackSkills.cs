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
using AngelEmu.Network;

namespace AngelEmu.Server;

/// <summary>
/// The damage of the skills that attack. As in <see cref="SupportSkills"/>, the meaning of each number
/// comes from reading the descriptions in the client. Two of the skills were also compared with a recorded session.
/// </summary>
internal static class AttackSkills
{
    // TODO: only the selected target is hit. What the skills do besides the damage is also missing,
    // such as stopping or weakening the target, and the improved versions from level 89 on.
    private static readonly Dictionary<int, Func<SkillNumbers, AttackEffect>> Effects = new()
    {
        // Warrior
        [1] = n => new(false) { Extra = n.Fraction(2) },
        [2] = n => new(false) { Later = n.Fraction(2), Seconds = 15, Icon = 17 },
        [3] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [5] = n => new(false) { Extra = n.Fraction(3) },
        [54] = n => new(false) { Extra = n.Fraction(2) },
        [55] = n => new(false) { Extra = n.Fraction(2) },
        [56] = n => new(false) { Extra = n.Fraction(2) },
        [57] = n => new(false) { Extra = n.Fraction(2) },
        [60] = n => new(false) { Extra = n.Fraction(2) },
        [61] = n => new(false) { Extra = n.Fraction(2) },
        [62] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [63] = n => new(false) { Equipment = n[3], Extra = n.Fraction(4) },
        [64] = n => new(false) { Extra = n.Fraction(3) },
        [65] = n => new(false) { Equipment = n[3], Extra = n.Fraction(4) },
        [66] = n => new(false) { Extra = n.Fraction(3) },
        [67] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [68] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [69] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [70] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [71] = n => new(false) { Extra = n.Fraction(2) },
        [72] = n => new(false) { Extra = n.Fraction(2) },
        [73] = n => new(false) { Extra = n.Fraction(2) },
        [74] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [75] = _ => new(false) { Base = 300 },

        // Mage
        [7] = n => new(true) { Later = n.Fraction(3), Seconds = 15, Icon = 14 },
        [10] = n => new(true) { Extra = n.Fraction(3) },
        [81] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [84] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [85] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [87] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [88] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [92] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [93] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [97] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [98] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [99] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [182] = n => new(true) { Extra = n.Fraction(3) },

        // Psychic
        [1125] = n => new(true) { Base = 0, Equipment = n[3], Extra = n.Fraction(4) },
        [1126] = n => new(true) { Base = n[3], Extra = n.Fraction(4) },
        [1128] = n => new(true) { Equipment = n[2], Extra = n.Fraction(3) },
        [1129] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [1130] = n => new(true) { Equipment = n[2], Extra = n.Fraction(3) },
        [1132] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [1133] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [1134] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [1151] = n => new(true) { Base = 0, Equipment = n[3], Extra = n.Fraction(4), Later = n.Fraction(5), Seconds = 15, Icon = 14 },
        [1152] = n => new(false) { Extra = n.Fraction(2) },

        // Venomancer
        [299] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [300] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [301] = n => new(true) { Later = n.Fraction(3), Seconds = 30, Icon = 14 },
        [302] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4), Later = n.Fraction(6), Seconds = 9 },
        [303] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5), Later = n.Fraction(6), Seconds = 9, Icon = 13 },
        [304] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [305] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [313] = n => new(false) { Extra = n.Fraction(2) },
        [314] = n => new(false) { Extra = n.Fraction(2) },
        [315] = n => new(false) { Extra = n.Fraction(2) },
        [316] = n => new(false) { Extra = n.Fraction(2) },
        [318] = n => new(false) { Extra = n.Fraction(2) },

        // Barbarian
        [12] = n => new(false) { Extra = n.Fraction(2) },
        [102] = n => new(false) { Extra = n.Fraction(2) },
        [104] = n => new(false) { Extra = n.Fraction(2) },
        [105] = n => new(false) { Equipment = n[3] },
        [106] = n => new(false) { Extra = n.Fraction(2) },
        [107] = n => new(false) { Extra = n.Fraction(2) },
        [108] = n => new(false) { Equipment = n[4], Extra = n.Fraction(5) },
        [149] = n => new(false) { Extra = n.Fraction(3) },
        [150] = n => new(false) { Later = n.Fraction(2), Seconds = 15, Icon = 17 },
        [151] = n => new(false) { Extra = n.Fraction(2) },
        [152] = n => new(false) { Extra = n.Fraction(3) },
        [153] = n => new(false) { Equipment = n[2], Later = n.Fraction(3), Seconds = 30, Icon = 17 },
        [195] = n => new(false) { Later = n.Fraction(2), Seconds = 15, Icon = 17 },

        // Assassin
        [1077] = n => new(false) { Equipment = n[2] },
        [1083] = n => new(false) { Extra = n.Fraction(2) },
        [1111] = n => new(false) { Extra = n.Fraction(2) },
        [1112] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [1114] = n => new(false) { Equipment = n[2], Later = n.Fraction(3), Seconds = 9, Icon = 17 },
        [1115] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [1118] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [1119] = n => new(false) { Extra = n.Fraction(3) },
        [1121] = n => new(false) { Extra = n.Fraction(2) },
        [1122] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [1123] = n => new(false) { Extra = n.Fraction(2) },
        [1148] = n => new(false) { Extra = n.Fraction(2) },
        [1180] = n => new(false) { Extra = n.Fraction(2) },
        [1181] = n => new(true) { Equipment = n[2], Extra = n.Fraction(3) },

        // Archer
        [234] = n => new(false) { Equipment = n[3] },
        [235] = n => new(false) { Extra = n.Fraction(2) },
        [236] = n => new(false) { Extra = n.Fraction(2) },
        [237] = n => new(false) { Extra = n.Fraction(2) },
        [238] = n => new(false) { Extra = n.Fraction(2) },
        [239] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [240] = n => new(false) { Equipment = n[4], Extra = n.Fraction(5) },
        [241] = n => new(false) { Extra = n.Fraction(2) },
        [242] = n => new(false) { Extra = n.Fraction(2) },
        [243] = n => new(false) { Extra = n.Fraction(2) },
        [245] = n => new(false) { Extra = n.Fraction(2) },
        [246] = n => new(false) { Later = n.Fraction(2), Seconds = 15, Icon = 13 },
        [247] = n => new(false) { Later = n.Fraction(2), Seconds = 15, Icon = 17 },
        [248] = n => new(false) { Extra = n.Fraction(2) },
        [250] = n => new(false) { Extra = n.Fraction(2) },
        [251] = n => new(false) { Extra = n.Fraction(2) },
        [253] = n => new(false) { Later = n.Fraction(2), Seconds = 30 },

        // Priest
        [125] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        // The Portuguese description forgot the radius, which is the number 3, so the client shows the next ones in the wrong places.
        [126] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [127] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [128] = n => new(true) { Later = n.Fraction(3), Seconds = 15 },
        [129] = n => new(true) { Extra = n.Fraction(2) },
        [130] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [163] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },

        // Seeker
        [1350] = n => new(false) { Base = 110, Equipment = n[3], Extra = n.Fraction(4) },
        [1351] = n => new(false) { Base = 110, Equipment = n[3], Extra = n.Fraction(4) },
        [1352] = n => new(false) { Base = 110, Equipment = n[3], Extra = n.Fraction(4) },
        [1353] = n => new(false) { Equipment = n[4], Extra = n.Fraction(5) },
        [1354] = n => new(false) { Extra = n.Fraction(3) },
        [1355] = n => new(false) { Equipment = n[3], Extra = n.Fraction(4) },
        [1356] = n => new(false) { Base = 110, Equipment = n[3], Extra = n.Fraction(4) },
        [1357] = n => new(false) { Equipment = n[4], Extra = n.Fraction(5) },
        [1359] = n => new(false) { Equipment = n[4], Extra = n.Fraction(5) },

        // Mystic
        [1374] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },
        [1375] = n => new(true) { Extra = n.Fraction(3) },
        [1377] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [1378] = n => new(true) { Equipment = n[3], Extra = n.Fraction(4) },

        // Duskblade
        [2547] = n => new(false) { Extra = n.Fraction(2) },
        [2548] = n => new(false) { Extra = n.Fraction(2) },
        [2549] = n => new(false) { Extra = n.Fraction(2) },
        [2551] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },
        [2552] = n => new(false) { Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2554] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },
        [2557] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [2563] = n => new(false) { Extra = n.Fraction(2) },
        [2564] = n => new(false) { Extra = n.Fraction(2) },
        [2565] = n => new(false) { Extra = n.Fraction(4) },
        [2566] = n => new(false) { Extra = n.Fraction(2) },
        [2567] = n => new(false) { Extra = n.Fraction(2) },
        [2568] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [2569] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },

        // Stormbringer
        [2571] = n => new(true) { Base = 90, Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2572] = n => new(true) { Base = 90, Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2573] = n => new(true) { Equipment = n.Fraction(4), Extra = n.Fraction(5) },
        [2574] = n => new(true) { Equipment = n.Fraction(5), Extra = n.Fraction(6) },
        [2575] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [2576] = n => new(true) { Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2579] = n => new(true) { Base = 90, Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2580] = n => new(true) { Base = 90, Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2581] = n => new(true) { Equipment = n.Fraction(4), Extra = n.Fraction(5) },
        [2582] = n => new(true) { Equipment = n[5], Extra = n.Fraction(6) },
        [2583] = n => new(true) { Equipment = n.Fraction(4), Extra = n.Fraction(5) },
        [2584] = n => new(true) { Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2587] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [2588] = n => new(true) { Base = 80, Equipment = n.Fraction(3), Extra = n.Fraction(4), Later = n.Fraction(5), Seconds = 15, Icon = 14 },
        [2589] = n => new(true) { Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2591] = n => new(true) { Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2592] = n => new(true) { Base = 44, Equipment = n.Fraction(3), Extra = n.Fraction(4) },
        [2845] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },
        [2846] = n => new(true) { Equipment = n[4], Extra = n.Fraction(5) },

        // The two newest classes
        [4934] = n => new(false) { Extra = n.Fraction(2) },
        [4936] = n => new(false) { Extra = n.Fraction(2) },
        [4938] = n => new(false) { Extra = n.Fraction(2) },
        [4940] = n => new(false) { Equipment = 56, Extra = n.Fraction(2) },
        [4945] = n => new(false) { Extra = n.Fraction(2) },
        [4947] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },
        [5088] = n => new(false) { Extra = n.Fraction(2) },
        [5091] = n => new(false) { Extra = n.Fraction(2) },
        [5093] = n => new(false) { Extra = n.Fraction(2) },
        [5094] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },
        [5098] = n => new(false) { Equipment = n.Fraction(2), Extra = n.Fraction(3) },
        [5099] = n => new(false) { Equipment = n[2], Extra = n.Fraction(3) },
        [5103] = n => new(false) { Extra = n.Fraction(2) },
        [5105] = n => new(false) { Extra = n.Fraction(2) }
    };

    public static bool Contains(int skillId) => Effects.ContainsKey(skillId);

    public static AttackEffect Describe(int skillId, SkillNumbers numbers) => Effects[skillId](numbers);
}
