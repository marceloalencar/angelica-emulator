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
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging.Abstractions;

namespace AngelEmu.Tests;

/// <summary>Players that bring others back to life.</summary>
public sealed partial class LoginTests
{
    [Fact]
    public async Task PlayersReviveOthers()
    {
        SkillInfo revival = new(1, 8, SkillType.Blessing, [new SkillLevel(1, 0, 0, 10, TimeSpan.Zero, TimeSpan.Zero)
        {
            Support = new SupportEffect(SupportScope.Target) { RevivalPercent = 50, ManaPercent = 50 }
        }]);
        GameCatalog catalog = new(CharacterRules.Default, new Dictionary<int, ItemInfo>(),
            new Dictionary<int, MonsterInfo> { [10] = new(10, 100_000, 1, 1) { Damage = 200, MaxDamage = 200, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 10 } },
            new Dictionary<int, NpcServices>(), [], id => id == 1 ? revival : null);
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters,
            [new NpcSpawn(10, 1284.5f, 219.6f, 1130, Health: 100_000)], catalog, NullLoggerFactory.Instance));
        Assert.True(_accounts.TryCreate("other", Hash("secret")));
        using TestClient healer = await EnterWorldAsync("test", "Healer", 1, port: server.Port);
        using TestClient patient = await EnterWorldAsync("other", "Patient", 2, port: server.Port);
        const string one = "01000000", two = "02000000";
        await AskAsync(healer, GameDataRequest.LearnSkill, one);
        await FindAsync(healer, "5F00");

        // Nobody offered it yet, and nobody needs it.
        await AskAsync(patient, GameDataRequest.AcceptRevival, "00000000");
        await AskAsync(healer, GameDataRequest.CastSkill, one + "00" + "01" + two);

        // Only fights back.
        await AskAsync(patient, GameDataRequest.SelectTarget, "01001084");
        await AskAsync(patient, GameDataRequest.Attack, "00");
        await FindAsync(patient, "1C00");
        Assert.DoesNotContain(patient.Pending, m => m.StartsWith("C500", StringComparison.Ordinal));

        await AskAsync(healer, GameDataRequest.CastSkill, one + "00" + "01" + two);
        Assert.Equal("C500" + "00000000", await FindAsync(patient, "C500"));
        await AskAsync(patient, GameDataRequest.AcceptRevival, "00000000");
        Assert.StartsWith("1D00" + two, await FindAsync(healer, "1D00"));
        // Half of 100.
        await FindAsync(patient, "2600" + "0100" + "0100" + "3200000000000000" + "6400000000000000");
    }

    [Fact]
    public async Task ScrollsRevive()
    {
        GameCatalog catalog = new(CharacterRules.Default,
            new Dictionary<int, ItemInfo> { [3043] = new(3043, ItemKind.Other, 100, 5, 10) { Cooldown = TimeSpan.FromMinutes(30) } },
            new Dictionary<int, MonsterInfo> { [10] = new(10, 100_000, 1, 1) { Damage = 200, MaxDamage = 200, AttackRange = 3, AttackInterval = 0.5f, RunSpeed = 10 } },
            new Dictionary<int, NpcServices>(), []);
        await using RunningListener server = new(new ClientListener(0, Server, _accounts, _characters,
            [new NpcSpawn(10, 1284.5f, 219.6f, 1130, Health: 100_000)], catalog, NullLoggerFactory.Instance));
        using TestClient client = await EnterWorldAsync("test", "Fighter", 1, port: server.Port,
            prepare: character => character.Items = """[{"Slot":0,"Template":3043,"Count":2}]""");
        const string monster = "01001084";

        // Only fights back.
        await AskAsync(client, GameDataRequest.SelectTarget, monster);
        await AskAsync(client, GameDataRequest.Attack, "00");
        await FindAsync(client, "1C00" + monster);
        await AskAsync(client, GameDataRequest.ReviveWithItem, "00000000");
        await FindAsync(client, "1D00" + "01000000");
        Assert.Equal("C600" + "0A000000" + "40771B00", await FindAsync(client, "C600" + "0A"));

        // Too early for the other one.
        await AskAsync(client, GameDataRequest.SelectTarget, monster);
        await AskAsync(client, GameDataRequest.Attack, "00");
        await FindAsync(client, "1C00" + monster);
        await AskAsync(client, GameDataRequest.ReviveWithItem, "00000000");
        await WaitUntilStoredAsync(client);
        Assert.DoesNotContain(client.Pending, m => m.StartsWith("1D00"));
        Assert.Equal(1, new Inventory(_characters.Find(1)!, catalog).Count(Bag.Inventory, 3043));
    }
}
