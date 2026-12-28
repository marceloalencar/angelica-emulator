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
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>What game masters do to the world.</summary>
internal sealed partial class World
{
    private const float CreatedMonstersDistance = 4;

    public int CountCharacters()
    {
        lock (_lock)
            return _characters.Count;
    }

    public void CallTo(int characterId, Position position)
    {
        lock (_lock)
            _characters.GetValueOrDefault(characterId)?.Session.Summon(characterId, position);
    }

    public void Kick(int characterId)
    {
        lock (_lock)
            _characters.GetValueOrDefault(characterId)?.Session.Kick();
    }

    public void Kick(Predicate<ClientSession> which)
    {
        lock (_lock)
        {
            foreach (Presence player in _characters.Values.Where(p => which(p.Session)))
                player.Session.Kick();
        }
    }

    /// <returns>True when it is invisible from now on.</returns>
    public bool ToggleInvisibility(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return false;
            if (!player.IsInvisible)
            {
                GameDataPacket gone = new(new CharacterDisappearedData(player.Id));
                foreach (Presence other in player.Viewers)
                    other.Session.Post(gone);
            }
            player.Fighter.IsInvisible = !player.IsInvisible;
            foreach (Presence other in player.Viewers)
            {
                other.Session.Post(new GameDataPacket(new CharacterAppearedData(player.Describe())));
                ShowEffects(player, other);
            }
            return player.IsInvisible;
        }
    }

    /// <param name="lasts">Zero to keep them until someone kills them. They don't come back after that.</param>
    public void AddMonsters(int template, MonsterInfo info, int count, Position center, TimeSpan lasts)
    {
        lock (_lock)
        {
            for (int i = 0; i < count; i++)
            {
                (float sin, float cos) = MathF.SinCos(MathF.Tau * i / count);
                Position position = new(center.X + CreatedMonstersDistance * cos, center.Height, center.Z + CreatedMonstersDistance * sin);
                position = position with { Height = _catalog.Terrain?.FindHeight(position.X, position.Z, center.Height + 3) ?? center.Height };
                NpcSpawn spawn = new(template, position.X, position.Height, position.Z, Health: info.Health, Experience: info.Experience, Spirit: info.Spirit);
                _npcs.Add(new Npc(_nextNpcId++, spawn, info) { IsTemporary = true, LeavesAt = lasts > TimeSpan.Zero ? Environment.TickCount64 + (long)lasts.TotalMilliseconds : null });
            }
            foreach (Presence player in _characters.Values)
                UpdateVisibleNpcs(player);
        }
    }

    private void RemoveOldMonsters(long now)
    {
        foreach (Npc npc in _npcs.Where(n => now >= n.LeavesAt).ToList())
        {
            _npcs.Remove(npc);
            npc.IsPresent = false;
            foreach (Presence player in _characters.Values)
            {
                if (player.VisibleNpcs.Remove(npc))
                    player.Session.Post(new GameDataPacket(new CharacterDisappearedData(npc.Id)));
                if (player.TargetId == npc.Id)
                    player.TargetId = null;
            }
        }
    }
}
