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
    // Between casting a skill and the end of its animation. It depends on the skill, and this is the average of the recorded ones.
    private static readonly TimeSpan AnimationTime = TimeSpan.FromSeconds(0.8);

    // Not from the official server. Only for the skills whose damage is not known.
    private const float SkillDamage = 1.5f;
    private const float SkillDamagePerLevel = 0.1f;

    private readonly Dictionary<int, long> _nextCast = [];
    private Dictionary<int, int> _skills = [];
    private int _lastCast;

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
            Refuse(RefusalReason.CannotLearnSkill);
            return;
        }
        // TODO: some skills also need others, or a book.
        SkillLevel next = skill.Levels[level - 1];
        if (character.Level < next.RequiredLevel || character.Spirit < next.Spirit || !TryPay(next.Money))
        {
            logger.LogInformation("Character {Name} needs level {RequiredLevel}, {Spirit} of spirit and {Money} coins for level {Level} of skill {Skill}",
                character.Name, next.RequiredLevel, next.Spirit, next.Money, level, skillId);
            Refuse(character.Money < next.Money ? RefusalReason.NotEnoughMoney : RefusalReason.CannotLearnSkill);
            return;
        }
        character.Spirit -= next.Spirit;
        _skills[skillId] = level;
        character.Skills = JsonSerializer.Serialize(_skills);
        Post(new GameDataPacket(new SpiritSpentData(next.Spirit), new SkillLearnedData(skillId, level)));
        PostStatus();
    }

    /// <summary>Uses a skill in the background. Something else that the player does stops it.</summary>
    private void Cast(CastSkillRequest request)
    {
        if (!_skills.TryGetValue(request.SkillId, out int level)
            || catalog.FindSkill(request.SkillId) is not SkillInfo skill || level > skill.Levels.Count)
            return;
        SkillLevel numbers = skill.Levels[level - 1];
        if (skill.Type != SkillType.Attack && numbers.Support == null)
        {
            logger.LogInformation("What skill {Skill} does is not supported yet. Its kind is {Type}", skill.Id, skill.Type);
            return;
        }
        if (Environment.TickCount64 < _nextCast.GetValueOrDefault(skill.Id) || _fighter!.Mana < numbers.Mana)
            return;

        int? selected = request.Targets is [int first, ..] ? first : null;
        if (numbers.Support is SupportEffect support)
            selected = world.FindSupportTarget(_character!.Id, this, selected, support.Scope);
        else if (selected is int enemy && !world.CanCast(_character!.Id, this, enemy))
            selected = null;
        if (selected is not int target)
            return;

        StopAttack();
        Recall();
        _lastCast++;
        _attack = new CancellationTokenSource();
        _ = CastAsync(_character!, skill, level, target, _attack.Token);
    }

    /// <param name="number">Another one means that the player already used another skill.</param>
    private async Task FinishCastAsync(Character character, int number)
    {
        await Task.Delay(AnimationTime);
        if (_lastCast == number)
            PostInWorld(character, new GameDataPacket(new OwnSkillFinishedData()));
    }

    private async Task CastAsync(Character character, SkillInfo skill, int level, int target, CancellationToken cancellation)
    {
        SkillLevel numbers = skill.Levels[level - 1];
        try
        {
            bool instant = numbers.CastTime <= TimeSpan.Zero;
            if (!instant)
            {
                world.Show(character.Id, this, new SkillCastData(
                    character.Id, target, skill.Id, (ushort)Math.Min(numbers.CastTime.TotalMilliseconds, ushort.MaxValue), (byte)level));
                await Task.Delay(numbers.CastTime, cancellation);
            }

            _nextCast[skill.Id] = Environment.TickCount64 + (long)numbers.Cooldown.TotalMilliseconds;
            PostInWorld(character, new GameDataPacket(new OwnSkillCompletedData(), new CooldownData(CooldownData.FirstSkill + skill.Id, numbers.Cooldown)));
            _ = FinishCastAsync(character, _lastCast);
            if (instant)
                world.Show(character.Id, this, new InstantSkillCastData(character.Id, target, skill.Id, (byte)level));
            if (numbers.Support is SupportEffect support)
                world.Support(character.Id, this, target, skill.Id, level, numbers.Mana, support);
            else if (world.CastAt(character.Id, this, target, skill.Id, numbers.Mana, numbers.Attack,
                SkillDamage + SkillDamagePerLevel * level) is World.Strike strike)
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
