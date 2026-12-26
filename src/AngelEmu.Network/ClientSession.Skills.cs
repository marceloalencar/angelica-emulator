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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>Learning and using skills.</summary>
internal sealed partial class ClientSession
{
    // TODO: find the damage of each skill. The client only has it inside the descriptions.
    private const float SkillDamage = 1.5f;
    private const float SkillDamagePerLevel = 0.1f;

    private readonly Dictionary<int, long> _nextCast = [];
    private Dictionary<int, int> _skills = [];

    private static Dictionary<int, int> ReadSkills(Character character)
    {
        return JsonSerializer.Deserialize<Dictionary<int, int>>(character.Skills ?? "{}") ?? [];
    }

    /// <param name="teacher">Null when it comes from the skills window, which only has the skills of the character's class.</param>
    private void Learn(NpcServices? teacher, int skillId)
    {
        Character character = _character!;
        int level = _skills.GetValueOrDefault(skillId) + 1;
        if (teacher?.Skills.Contains(skillId) == false || catalog.FindSkill(skillId) is not SkillInfo skill || level > skill.Levels.Count
            || skill.Class != new CharacterInfo(character.Info).Class && (teacher == null || skill.Class != SkillInfo.AnyClass))
        {
            logger.LogInformation("Character {Name} cannot learn level {Level} of skill {Skill} here", character.Name, level, skillId);
            return;
        }
        // TODO: some skills also need others, or a book.
        SkillLevel next = skill.Levels[level - 1];
        if (character.Level < next.RequiredLevel || character.Spirit < next.Spirit || !TryPay(next.Money))
        {
            logger.LogInformation("Character {Name} needs level {RequiredLevel}, {Spirit} of spirit and {Money} coins for level {Level} of skill {Skill}",
                character.Name, next.RequiredLevel, next.Spirit, next.Money, level, skillId);
            return;
        }
        character.Spirit -= next.Spirit;
        _skills[skillId] = level;
        character.Skills = JsonSerializer.Serialize(_skills);
        Post(new GameDataPacket(new SkillLearnedData(skillId, level)));
        PostStatus();
    }

    /// <summary>Uses a skill in the background. Something else that the player does stops it.</summary>
    private void Cast(CastSkillRequest request)
    {
        if (!_skills.TryGetValue(request.SkillId, out int level)
            || catalog.FindSkill(request.SkillId) is not SkillInfo skill || level > skill.Levels.Count)
            return;
        if (skill.Type != SkillType.Attack)
        {
            logger.LogInformation("Skill {Skill} is of a kind that is not supported yet: {Type}", skill.Id, skill.Type);
            return;
        }
        if (request.Targets is not [int target, ..] || Environment.TickCount64 < _nextCast.GetValueOrDefault(skill.Id)
            || _fighter!.Mana < skill.Levels[level - 1].Mana || !world.CanCast(_character!.Id, this, target))
            return;

        StopAttack();
        _attack = new CancellationTokenSource();
        _ = CastAsync(_character!, skill, level, target, _attack.Token);
    }

    private async Task CastAsync(Character character, SkillInfo skill, int level, int target, CancellationToken cancellation)
    {
        SkillLevel numbers = skill.Levels[level - 1];
        try
        {
            world.Show(character.Id, this, new SkillCastData(
                character.Id, target, skill.Id, (ushort)Math.Min(numbers.CastTime.TotalMilliseconds, ushort.MaxValue), (byte)level));
            await Task.Delay(numbers.CastTime, cancellation);

            _nextCast[skill.Id] = Environment.TickCount64 + (long)numbers.Cooldown.TotalMilliseconds;
            PostInWorld(character, new GameDataPacket(new OwnSkillCompletedData(), new CooldownData(CooldownData.FirstSkill + skill.Id, numbers.Cooldown)));
            if (world.CastAt(character.Id, this, target, skill.Id, numbers.Mana, SkillDamage + SkillDamagePerLevel * level) is World.Strike strike)
            {
                PostStatus();
                if (strike.Kill is World.Kill kill)
                    await ReceiveAsync(character, kill);
            }
        }
        catch (OperationCanceledException)
        {
            PostInWorld(character, new GameDataPacket(new OwnSkillInterruptedData()));
            world.ShowToOthers(character.Id, this, new SkillInterruptedData(character.Id));
        }
        catch (Exception e)
        {
            logger.LogError(e, "The skill of {Name} failed", character.Name);
        }
    }
}
