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
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>What the client's console offers to the accounts of game masters.</summary>
internal sealed partial class ClientSession
{
    private const int MaxCreatedMonsters = 20;

    private readonly CancellationTokenSource _kicked = new();

    public uint AccountId => _account?.Id ?? 0;

    public bool IsGameMaster => _account?.IsGameMaster == true;

    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleGameMaster(RawPacket packet)
    {
        if (packet.Id is not (PacketId.GetOnlineCount or PacketId.KickAccount or PacketId.KickCharacter or PacketId.SilenceAccount or PacketId.SilenceCharacter
            or PacketId.BanCharacter or PacketId.GetSpendings))
            return false;
        if (!CheckGameMaster(packet.Id.ToString()))
            return true;
        int id = _character!.Id;
        if (packet.Id == PacketId.GetOnlineCount)
        {
            int count = world.CountCharacters();
            Post(new OnlineCountReply(id, count, count));
            return true;
        }

        switch (DeclaredPacket.Parse(packet.Id, packet.Body))
        {
            case GetSpendings asked:
                // Only the levels are known.
                Post(new GetSpendingsReply(0, id, asked.RequestId,
                    [.. asked.CharacterIds.Select(characters.Find).OfType<Character>().Select(c => new Spending(c.Id, c.Level, 0, 0, 0, 0))], asked.Unknown1));
                return true;

            case BanCharacter ban:
                Ban(ban);
                return true;
        }

        PunishmentRequest request = PunishmentRequest.Parse(packet.Body);
        // The client asks for the character, even to punish the account.
        if (characters.Find(request.TargetId) is not Character target)
        {
            logger.LogWarning("Character {Id} does not exist", request.TargetId);
            return true;
        }
        DateTime until = DateTime.UtcNow.AddSeconds(Math.Max(0, request.Seconds));
        logger.LogInformation("Game master {Name}: {Command} {Id} for {Seconds} s: {Reason}", _character.Name, packet.Id, request.TargetId, request.Seconds, request.Reason);
        switch (packet.Id)
        {
            case PacketId.KickAccount:
                characters.BanAccount(target.AccountId, until);
                world.Kick(s => s.AccountId == target.AccountId);
                Post(new KickedReply(PacketId.KickAccountReply, id, request.TargetId));
                break;

            case PacketId.KickCharacter:
                characters.BanCharacter(request.TargetId, until);
                world.Kick(request.TargetId);
                Post(new KickedReply(PacketId.KickCharacterReply, id, request.TargetId));
                break;

            case PacketId.SilenceAccount:
                characters.SilenceAccount(target.AccountId, until);
                Post(new SilencedReply(PacketId.SilenceAccountReply, request.TargetId, request.Seconds));
                break;

            case PacketId.SilenceCharacter:
                characters.SilenceCharacter(request.TargetId, until);
                Post(new SilencedReply(PacketId.SilenceCharacterReply, request.TargetId, request.Seconds));
                break;
        }
        return true;
    }

    /// <summary>The client's console does everything with this packet, instead of having one for each punishment.</summary>
    private void Ban(BanCharacter ban)
    {
        DateTime until = DateTime.UtcNow.AddSeconds(Math.Max(0, ban.Seconds));
        logger.LogInformation("Game master {Name}: {Kind} is forbidden to {Id} for {Seconds} s: {Reason}",
            _character!.Name, (BanKind)ban.Kind, ban.TargetId, ban.Seconds, ban.Reason);
        switch ((BanKind)ban.Kind)
        {
            case BanKind.Play:
                characters.BanCharacter(ban.TargetId, until);
                if (ban.Seconds > 0)
                    world.Kick(ban.TargetId);
                break;

            case BanKind.Talk:
                characters.SilenceCharacter(ban.TargetId, until);
                break;

            default:
                logger.LogWarning("Forbidding to {Kind} is not supported yet", (BanKind)ban.Kind);
                return;
        }
        Post(new BanCharacterReply(0, ban.Kind, _character.Id, ban.TargetId));
    }

    /// <returns>False when it is not one of these requests.</returns>
    private bool TryHandleGameMaster(GameDataRequest request)
    {
        PacketReader reader = new(request.Data);
        Character character = _character!;
        switch (request.Id)
        {
            case GameDataRequest.GoToPlace when CheckGameMaster("go to a place"):
                (float x, _, float z) = (reader.ReadSingleLittleEndian(), reader.ReadSingleLittleEndian(), reader.ReadSingleLittleEndian());
                // The client does not know the height.
                if (catalog.Terrain?.FindHeight(x, z, float.MaxValue) is float height)
                    Teleport(new Position(x, height, z));
                return true;

            case GameDataRequest.GoToPlayer when CheckGameMaster("go to a player"):
                if (world.FindPlace(reader.ReadInt32LittleEndian()) is Position place)
                    Teleport(place);
                return true;

            case GameDataRequest.CallPlayer when CheckGameMaster("call a player"):
                world.CallTo(reader.ReadInt32LittleEndian(), PositionOf(character));
                return true;

            case GameDataRequest.ToggleInvisibility when CheckGameMaster("be invisible"):
                Post(new GameDataPacket(new InvisibilityData(world.ToggleInvisibility(character.Id, this))));
                return true;

            case GameDataRequest.ToggleInvincibility when CheckGameMaster("be invincible"):
                _fighter!.IsInvincible = !_fighter.IsInvincible;
                Post(new GameDataPacket(new InvincibilityData(_fighter.IsInvincible)));
                return true;

            case GameDataRequest.CreateItem when CheckGameMaster("create an item"):
                int template = reader.ReadInt32LittleEndian();
                if (catalog.FindItem(template) == null || _inventory!.TryAdd(template, 1) is not List<ItemReceivedData> received)
                {
                    logger.LogInformation("Item {Template} does not exist, or the bag is full", template);
                    return true;
                }
                characters.Update(character);
                Post(new GameDataPacket([.. received]));
                return true;

            case GameDataRequest.CreateMonsters when CheckGameMaster("create monsters"):
                CreateMonsters(CreateMonstersRequest.Parse(request.Data));
                return true;

            default:
                return request.Id is GameDataRequest.GoToPlace or GameDataRequest.GoToPlayer or GameDataRequest.CallPlayer or GameDataRequest.ToggleInvisibility
                    or GameDataRequest.ToggleInvincibility or GameDataRequest.CreateItem or GameDataRequest.CreateMonsters;
        }
    }

    private bool CheckGameMaster(string what)
    {
        if (IsGameMaster)
            logger.LogInformation("Game master {Name}: {What}", _character!.Name, what);
        else
            logger.LogWarning("Character {Name} is not a game master: {What}", _character!.Name, what);
        return IsGameMaster;
    }

    private void CreateMonsters(CreateMonstersRequest request)
    {
        // Finding one that is not in the world takes some time.
        Position position = PositionOf(_character!);
        _ = Task.Run(() =>
        {
            if ((catalog.FindMonster(request.Template) ?? catalog.FindOtherMonster?.Invoke(request.Template)) is not MonsterInfo info)
                logger.LogInformation("Monster {Template} does not exist", request.Template);
            else
                world.AddMonsters(request.Template, info, Math.Clamp(request.Count, 1, MaxCreatedMonsters), position, request.Lasts);
        });
    }

    /// <summary>Another session may call it, with the world locked.</summary>
    public void Summon(int characterId, Position position)
    {
        _ = Task.Run(() =>
        {
            lock (_stateLock)
            {
                if (_inWorld && _character?.Id == characterId)
                    Teleport(position);
            }
        });
    }

    /// <summary>Closes the connection.</summary>
    public void Kick() => _kicked.Cancel();

    /// <summary>A game master may do it at any moment.</summary>
    private bool IsSilenced()
    {
        if (!characters.IsSilenced(_character!.Id, _account!.Id))
            return false;
        logger.LogInformation("Character {Name} is silenced", _character.Name);
        return true;
    }
}
