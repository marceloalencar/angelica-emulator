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
using AngelEmu.Protocol.Packets;

namespace AngelEmu.Network;

/// <summary>What others see about the factions, and the invitations.</summary>
internal sealed partial class World
{
    /// <summary>Also shows it to who sees the character.</summary>
    /// <param name="factionId">0 for none.</param>
    public void SetFaction(int characterId, int factionId, byte role)
    {
        lock (_lock)
        {
            if (!_characters.TryGetValue(characterId, out Presence? player))
                return;
            player.Faction = (factionId, role);
            GameDataPacket packet = new(new CharacterFactionData(characterId, factionId, role));
            player.Session.Post(packet);
            foreach (Presence other in player.Visible)
                other.Session.Post(packet);
        }
    }

    /// <returns>False when the other one is not in the world.</returns>
    public bool AskToJoinFaction(int characterId, ClientSession session, int otherId, string name, int factionId, string factionName)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !_characters.TryGetValue(otherId, out Presence? other))
                return false;
            if (TryAsk(AskedFor.Faction, player, other, factionId))
                other.Session.Post(new FactionQuestion(characterId, characterId, name, factionId, factionName));
            return true;
        }
    }

    /// <returns>The faction, or null when nobody asked.</returns>
    public int? TakeFactionAnswer(int characterId, ClientSession session, int askingId)
    {
        lock (_lock)
            return Find(characterId, session) != null && TryTakeAnswer(AskedFor.Faction, askingId, characterId, out int faction) ? faction : null;
    }
}
