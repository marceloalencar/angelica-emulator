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
using System.Buffers.Binary;
using AngelEmu.Persistence;
using AngelEmu.Protocol;
using AngelEmu.Protocol.Packets;
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>From entering the world to leaving it.</summary>
internal sealed partial class ClientSession
{
    // West Archosaur, 528 663 in the client. The height is the one of the client's terrain.
    private static readonly Position StartPosition = new(1284, 219.6f, 1130);

    // TODO: these depend on the class and the level.
    private const int StartHealth = 100;
    private const int StartMana = 100;
    private const int StartLevel = 1;

    private const int MaxCharactersPerRequest = 100;

    private readonly HashSet<ushort> _unsupported = [];
    private bool _inWorld;

    private async Task EnterWorldAsync(EnterWorldRequest request, CancellationToken cancellation)
    {
        if (_character == null || _character.Id != request.CharacterId || _inWorld)
        {
            logger.LogWarning("User {User} tried to enter the world with character {Id}, which is not selected",
                _account!.Name, request.CharacterId);
            return;
        }

        logger.LogInformation("Character {Name} is entering the world", _character.Name);
        _inWorld = true;
        Position position = PositionOf(_character);
        await SendAsync(new PlayerFactionInfo(_character.Id, _character.Name), cancellation);
        await SendAsync(new GameDataPacket(
            new OwnPlaceData(position),
            new OwnStatusData(StartLevel, StartHealth, StartMana),
            new OwnCharacterData(_character.Id, position, _character.Direction ?? 0)), cancellation);
    }

    private async Task LeaveWorldAsync(int reason, CancellationToken cancellation)
    {
        int id = _character!.Id;
        LeaveWorld();
        await SendAsync(new GameDataPacket(new CharacterLeftData(id)), cancellation);
        await SendAsync(new PlayerLogout(reason, id), cancellation);
    }

    /// <summary>Also for when the connection is lost.</summary>
    private void LeaveWorld()
    {
        if (!_inWorld)
            return;
        _inWorld = false;
        characters.Update(_character!);
        logger.LogInformation("Character {Name} left the world", _character!.Name);
        _character = null;
    }

    private Task HandleInWorldAsync(RawPacket packet, CancellationToken cancellation)
    {
        // Only the character in the world counts, not the one in the requests.
        Character character = _character!;
        switch (packet.Id)
        {
            case PacketId.GameDataRequest:
                return HandleGameDataAsync(GameDataRequest.Parse(packet.Body), cancellation);

            case PacketId.SetUIConfig:
                character.UIConfig = StoreDataRequest.Parse(packet.Body).Data;
                characters.Update(character);
                return SendAsync(new CharacterResult(PacketId.SetUIConfigReply, 0, character.Id), cancellation);

            case PacketId.GetUIConfig:
                return SendAsync(new StoredDataReply(PacketId.GetUIConfigReply, character.Id, character.UIConfig ?? []), cancellation);

            case PacketId.SetHelpStates:
                character.HelpStates = StoreDataRequest.Parse(packet.Body).Data;
                characters.Update(character);
                return SendAsync(new CharacterResult(PacketId.SetHelpStatesReply, 0, character.Id), cancellation);

            case PacketId.GetHelpStates:
                return SendAsync(new StoredDataReply(PacketId.GetHelpStatesReply, character.Id, character.HelpStates ?? []), cancellation);

            case PacketId.SetCustomData:
                character.CustomData = StoreDataRequest.Parse(packet.Body).Data;
                characters.Update(character);
                return SendAsync(new SetCustomDataReply(character.Id), cancellation);

            case PacketId.GetCustomData:
                return SendCustomDataAsync(CustomDataRequest.Parse(packet.Body), cancellation);

            case PacketId.GetPlayerBaseInfo:
                return SendBaseInfoAsync(BaseInfoRequest.Parse(packet.Body), cancellation);

            case PacketId.GetPlayerBriefInfo:
                return SendBriefInfoAsync(BriefInfoRequest.Parse(packet.Body), cancellation);

            case PacketId.GetPlayerIdByName:
                IdByNameRequest request = IdByNameRequest.Parse(packet.Body);
                return SendAsync(new IdByNameReply(request, characters.Find(request.Name)?.Id), cancellation);

            case PacketId.GetFriends:
                return SendAsync(new NoFriendsReply(character.Id), cancellation);

            case PacketId.GetSavedMessages:
                return SendAsync(new NoSavedMessagesReply(character.Id), cancellation);

            case PacketId.GetMailList:
                return SendAsync(new NoMailReply(character.Id), cancellation);

            case PacketId.BattleGetMap:
                return SendAsync(new NoTerritoriesReply(), cancellation);

            case PacketId.FactionBattleGetMap:
                return SendAsync(new NoFactionBattleReply(), cancellation);

            case PacketId.ArenaQuery:
                return SendAsync(new NoArenaReply(character.Id), cancellation);

            case PacketId.CrossMatchCount:
                return SendAsync(new NoCrossMatchesReply(character.Id), cancellation);

            default:
                LogUnsupported(packet);
                return Task.CompletedTask;
        }
    }

    private async Task HandleGameDataAsync(GameDataRequest request, CancellationToken cancellation)
    {
        switch (request.Id)
        {
            case GameDataRequest.AllData:
                // TODO: store the items, money, skills and quests.
                await SendAsync(new GameDataPacket(
                    new OwnPropertiesData(StartHealth, StartMana),
                    new EmptyBagData(Bag.Inventory, 32),
                    new EmptyBagData(Bag.Equipment, 39),
                    new EmptyBagData(Bag.Quest, 64),
                    new MoneyData(0),
                    new NoSkillsData(),
                    new ServerTimeData(DateTimeOffset.Now),
                    new NoQuestsData(),
                    new AllDataSent()), cancellation);
                logger.LogInformation("Sent the data of character {Name}", _character!.Name);
                break;

            case GameDataRequest.AllDataReceived:
                await SendAsync(new GameDataPacket(new AllDataConfirmed()), cancellation);
                break;

            case GameDataRequest.Move:
                MoveTo(MoveRequest.Parse(request.Data).Next);
                break;

            case GameDataRequest.StopMoving:
                StopMovingRequest stop = StopMovingRequest.Parse(request.Data);
                MoveTo(stop.Position);
                _character!.Direction = stop.Direction;
                break;

            case GameDataRequest.Logout:
                // 1 goes back to the character list.
                int reason = BinaryPrimitives.ReadInt32LittleEndian(new PacketReader(request.Data).ReadBytes(4));
                await LeaveWorldAsync(reason, cancellation);
                break;

            case GameDataRequest.ServerTime:
                await SendAsync(new GameDataPacket(new ServerTimeData(DateTimeOffset.Now)), cancellation);
                break;

            case GameDataRequest.Ping:
                await SendAsync(new GameDataPacket(new PingData(new PacketReader(request.Data).ReadBytes(4).ToArray())), cancellation);
                break;

            default:
                // The client repeats some of them every second.
                if (_unsupported.Add(request.Id))
                    logger.LogWarning("Game message 0x{Id:X2} is not supported yet, ignoring: {Data}",
                        request.Id, Convert.ToHexString(request.Data));
                break;
        }
    }

    /// <summary>Stored in the database only when leaving the world.</summary>
    private void MoveTo(Position position)
    {
        // TODO: check that the character can get there in that time.
        if (!position.IsFinite)
            throw new InvalidDataException("Invalid position");
        _character!.X = position.X;
        _character.Height = position.Height;
        _character.Z = position.Z;
    }

    private static Position PositionOf(Character character)
    {
        return character is { X: float x, Height: float height, Z: float z } ? new Position(x, height, z) : StartPosition;
    }

    /// <summary>The client asks for the appearance again when it already knows a character that came back.</summary>
    private async Task SendCustomDataAsync(CustomDataRequest request, CancellationToken cancellation)
    {
        foreach (int id in request.Targets.Take(MaxCharactersPerRequest))
        {
            Character? target = characters.Find(id);
            if (target != null)
                await SendAsync(new CustomDataReply(_character!.Id, id, target.CustomData ?? new CharacterInfo(target.Info).Appearance), cancellation);
        }
    }

    private async Task SendBaseInfoAsync(BaseInfoRequest request, CancellationToken cancellation)
    {
        foreach (int id in request.Targets.Take(MaxCharactersPerRequest))
        {
            if (characters.Find(id) is Character target)
                await SendAsync(new BaseInfoReply(_character!.Id, id, new CharacterInfo(target.Info), target.CreatedAt), cancellation);
        }
    }

    private Task SendBriefInfoAsync(BriefInfoRequest request, CancellationToken cancellation)
    {
        List<BriefInfo> found = [];
        foreach (int id in request.Targets.Take(MaxCharactersPerRequest))
        {
            if (characters.Find(id) is not Character target)
                continue;
            CharacterInfo info = new(target.Info);
            found.Add(new BriefInfo(id, info.Class, target.Name, info.Gender));
        }
        return SendAsync(new BriefInfoReply(request with { CharacterId = _character!.Id }, found), cancellation);
    }
}
