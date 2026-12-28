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

    private const int MaxCharactersPerRequest = 100;

    private readonly HashSet<ushort> _unsupported = [];
    private bool _inWorld;

    // In seconds, for slow connections.
    private const float MaxMoveDelay = 5;
    private float _reach;
    private long _lastMove;

    /// <summary>Sends a packet that another session caused, without waiting for it.</summary>
    public async void Post(ServerPacket packet)
    {
        try
        {
            await SendAsync(packet, CancellationToken.None);
        }
        catch (Exception e)
        {
            // The session's own loop notices the lost connection and ends it.
            logger.LogDebug("Could not send packet 0x{Id:X2}: {Message}", (uint)packet.Id, e.Message);
        }
    }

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
        _inventory = new Inventory(_character, catalog);
        _shownEquipment = _inventory.DescribeEquipment();
        _skills = ReadSkills(_character);
        _quests = new QuestLog(_character, catalog);
        _pets = new PetList(_character);
        _friends = new FriendList(_character);
        LoadVip();
        _fighter = new Fighter(
            catalog.Rules.GetStats(_character, _inventory.Equipment), _character.Level, _character.Health, _character.Mana)
        {
            Cultivation = (byte)_character.Cultivation,
            EquipmentChecksum = _inventory.EquipmentChecksum,
            Genie = DescribeGenie()
        };
        _fighter.Resume(Buff.Read(_character.Buffs, Environment.TickCount64), _character.Health, _character.Mana);
        (_reach, _lastMove) = (MaxReach, Environment.TickCount64);
        await SendAsync(DescribeOwnFaction(), cancellation);
        await SendAsync(new GameDataPacket([
            new OwnPlaceData(position),
            StatusOf(_character, _fighter),
            new OwnCharacterData(_character.Id, position, _character.Direction ?? 0,
                _character.Experience, _character.Spirit, _fighter.EquipmentChecksum, (byte)_character.Cultivation, IsGameMaster),
            .. DescribeArrival(_character.Id)]), cancellation);

        // After the client knows its own character.
        _fighter.WornArmor = _inventory!.WornArmor;
        world.Enter(_character.Id, this, position, _character.Direction ?? 0, _fighter, _character.WearsFashion);
        if (_character.WearsFashion)
            Post(new GameDataPacket(new FashionModeData(_character.Id, true)));
        world.Follow(_character.Id, this, _friends.Friends.Select(f => f.CharacterId));
        ShowOwnFaction();
    }

    private async Task LeaveWorldAsync(int reason, CancellationToken cancellation)
    {
        int id = _character!.Id;
        LeaveWorld();
        await SendAsync(new GameDataPacket(new SafeZoneLeftData(id)), cancellation);
        await SendAsync(new PlayerLogout(reason, id), cancellation);
    }

    /// <summary>Also for when the connection is lost.</summary>
    private void LeaveWorld()
    {
        if (!_inWorld)
            return;
        lock (_stateLock)
        {
            StopFlyingFaster();
            _inWorld = false;
            _isStorageOpen = false;
            // TODO: keep the times that are still running, for CooldownsData. Without it the client thinks that there are none.
            _nextResurrection = long.MinValue;
            _nextPotion.Clear();
            StopAttack();
            ApplyTakenPlace();
            world.Leave(_character!.Id, this);
            _character.Health = _fighter!.Health;
            _character.Mana = _fighter.Mana;
            _character.Buffs = Buff.Store(_fighter.Buffs, Environment.TickCount64);
            _character.LastSeenAt = DateTime.UtcNow;
            characters.Update(_character);
            logger.LogInformation("Character {Name} left the world", _character.Name);
            _character = null;
        }
    }

    private Task HandleInWorldAsync(RawPacket packet, CancellationToken cancellation)
    {
        // Only the character in the world counts, not the one in the requests.
        Character character = _character!;
        if (TryHandleTrade(packet) || TryHandleFriends(packet) || TryHandleMail(packet) || TryHandleFactions(packet) || TryHandleChatRooms(packet)
            || TryHandleGameMaster(packet))
            return Task.CompletedTask;
        switch (packet.Id)
        {
            case PacketId.GameDataRequest:
                return HandleGameDataAsync(GameDataRequest.Parse(packet.Body, _account!.Id), cancellation);

            case PacketId.PublicChat:
                Say(PublicChatRequest.Parse(packet.Body));
                return Task.CompletedTask;

            case PacketId.PrivateChat:
                Whisper(PrivateChat.Parse(packet.Body));
                return Task.CompletedTask;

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

            case PacketId.BattleGetMap:
                return SendAsync(new NoTerritoriesReply(), cancellation);

            case PacketId.FactionBattleGetMap:
                return SendAsync(new NoFactionBattleReply(), cancellation);

            case PacketId.ArenaQuery:
                return SendAsync(new NoArenaReply(character.Id), cancellation);

            case PacketId.CrossMatchCount:
                return SendAsync(new NoCrossMatchesReply(character.Id), cancellation);

            case PacketId.GetProfile:
                return SendAsync(new NoProfileReply(), cancellation);

            case PacketId.HomeQuery:
                // TODO: homes. This does not depend on them, but the official server sends it at this moment.
                return SendAsync(new NoCollectionReply(HomeRequest.Parse(packet.Body).OwnerId), cancellation);

            // It has the state of the player's computer, and AngelEmu has no use for it.
            case PacketId.AntiCheatReport:

            case PacketId.GetEnemyList:
                lock (_stateLock)
                    ShowEnemies();
                return Task.CompletedTask;

            // The official server did not answer these in the recorded sessions.
            case PacketId.FactionSignalRequest:
            case PacketId.PeakClientRequest:
            case PacketId.SpouseQuery:
                return Task.CompletedTask;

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
                await SendAsync(DescribeAll(), cancellation);
                world.ShowOwnBuffs(_character!.Id, this);
                logger.LogInformation("Sent the data of character {Name}, level {Level}", _character.Name, _character.Level);
                break;

            case GameDataRequest.AllDataReceived:
                await SendAsync(new GameDataPacket(new AllDataConfirmed()), cancellation);
                break;

            case GameDataRequest.Move:
                MoveRequest move = MoveRequest.Parse(request.Data);
                StopAttack();
                if (TryMoveTo(move.Next, move.Stamp))
                    world.Move(_character!.Id, this, move.Next, null, new CharacterMovedData(_character.Id, move));
                break;

            case GameDataRequest.StopMoving:
                StopMovingRequest stop = StopMovingRequest.Parse(request.Data);
                if (!TryMoveTo(stop.Position, stop.Stamp))
                    break;
                _character!.Direction = stop.Direction;
                world.Move(_character.Id, this, stop.Position, stop.Direction, new CharacterStoppedData(_character.Id, stop));
                break;

            case GameDataRequest.SitDown:
                world.Sit(_character!.Id, this, true);
                break;

            case GameDataRequest.StandUp:
                world.Sit(_character!.Id, this, false);
                break;

            case GameDataRequest.Emote:
                ushort emote = new PacketReader(request.Data).ReadUInt16LittleEndian();
                world.Show(_character!.Id, this, new EmoteData(_character.Id, emote));
                break;

            case GameDataRequest.SelectTarget:
                world.Select(_character!.Id, this, new PacketReader(request.Data).ReadInt32LittleEndian());
                break;

            case GameDataRequest.ClearTarget:
                StopAttack();
                world.ClearTarget(_character!.Id, this);
                break;

            case GameDataRequest.Attack:
                StartAttack();
                break;

            case GameDataRequest.Characters:
            case GameDataRequest.Npcs:
                world.ShowAgain(_character!.Id, this, GameDataRequest.ParseShortList(request.Data));
                break;

            case GameDataRequest.CancelAction:
                StopAttack();
                CloseStorage();
                break;

            case GameDataRequest.Greet:
                world.Greet(_character!.Id, this, new PacketReader(request.Data).ReadInt32LittleEndian());
                // The day or the level may have changed since the last time.
                if (world.FindServices(_character.Id, this)?.Pool != null)
                {
                    lock (_stateLock)
                        ShowPools();
                }
                break;

            case GameDataRequest.OwnProperties:
                await SendAsync(new GameDataPacket(
                    new OwnPropertiesData(_fighter!.Stats, _fighter.Health, _fighter.BaseStats), new ExtraSkillLevelsData()), cancellation);
                break;

            case GameDataRequest.AddAttributes:
                await AddAttributesAsync(AddAttributesRequest.Parse(request.Data), cancellation);
                break;

            case GameDataRequest.Equipment:
                foreach (int id in ParseIds(request.Data))
                {
                    if (characters.Find(id) is Character wearer)
                        await SendAsync(new GameDataPacket(DescribeEquipment(id, new Inventory(wearer, catalog))), cancellation);
                }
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
                if (TryHandleStall(request) || TryHandleItems(request) || TryHandleTeam(request) || TryHandleInteraction(request))
                    break;
                if (AnswerMissingFeature(request) is ServerPacket[] answer)
                {
                    foreach (ServerPacket packet in answer)
                        await SendAsync(packet, cancellation);
                    break;
                }
                // The client repeats some of them every second.
                if (_unsupported.Add(request.Id))
                    logger.LogWarning("Game message 0x{Id:X2} is not supported yet, ignoring: {Data}",
                        request.Id, Convert.ToHexString(request.Data));
                break;
        }
    }

    private GameDataPacket DescribeAll()
    {
        lock (_stateLock)
        {
            UpdateReadyQuests();
            return new GameDataPacket([
                new OwnPropertiesData(_fighter!.Stats, _fighter.Health, _fighter.BaseStats),
                new ExtraSkillLevelsData(),
                _inventory!.Describe(Bag.Inventory),
                _inventory.Describe(Bag.Equipment),
                _inventory.DescribeContent(Bag.Quest),
                new MoneyData(_character!.Money),
                new ReputationData(_character.Reputation),
                new PetCapacityData(PetList.Capacity),
                _pets!.Describe(),
                new SkillsData(_skills),
                // TODO: the official server gives them with quests.
                new TeleportPointsData(catalog.TeleportPoints),
                new ServerTimeData(DateTimeOffset.Now),
                new WorldValuesData((WorldValuesData.Version, WorldValuesData.CurrentVersion)),
                _quests!.Describe(),
                .. DescribeMissingFeatures(_character),
                new AllDataSent(),
                // The official server only sends it when the client asks, but the client can't enter the world without it.
                new StoragePasswordAcceptedData()]);
        }
    }

    // How far the character can still go, which grows with the time.
    private float MaxReach => MaxSpeed * MaxMoveDelay + 5;

    // The client decides how it moves, such as falling or jumping, so this only refuses what is clearly too far.
    private float MaxSpeed => 2 * Math.Max(_fighter!.Stats.RunSpeed, Math.Max(_fighter.Stats.SwimSpeed, _fighter.Stats.FlySpeed));

    /// <summary>When the character can't get there in that time, puts it back where it was.</summary>
    private bool TryMoveTo(Position position, ushort stamp)
    {
        ApplyTakenPlace();
        long now = Environment.TickCount64;
        _reach = Math.Min(MaxReach, _reach + MaxSpeed * (now - _lastMove) / 1000);
        _lastMove = now;
        Position last = PositionOf(_character!);
        float distance = last.DistanceTo(position);
        if (distance > _reach)
        {
            logger.LogInformation("Character {Name} moved {Distance:F0} m too fast and was put back", _character!.Name, distance);
            Post(new GameDataPacket(new PositionCorrectedData(last, stamp)));
            return false;
        }
        MoveTo(position);
        _reach -= distance;
        return true;
    }

    /// <summary>Stored in the database only when leaving the world.</summary>
    private void MoveTo(Position position)
    {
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

    private void Say(PublicChatRequest message)
    {
        if (IsSilenced())
            return;
        switch (message.Channel)
        {
            case PublicChatRequest.Local:
                // TODO: only to who is near.
                world.Broadcast(new ChatMessage(_character!.Id, _character.Level, message));
                break;

            case PublicChatRequest.World:
                world.Broadcast(new WorldChat(_character!.Id, _character.Name, message));
                break;

            case PublicChatRequest.Team:
                world.SayToTeam(_character!.Id, this, new ChatMessage(_character.Id, _character.Level, message));
                break;

            case PublicChatRequest.System when IsGameMaster:
                world.Broadcast(new ChatMessage(_character!.Id, _character.Level, message));
                break;

            default:
                logger.LogWarning("Chat channel {Channel} is not supported yet", message.Channel);
                break;
        }
    }

    private void Whisper(PrivateChat message)
    {
        if (message.Channel != PrivateChat.FriendDetails && IsSilenced())
            return;
        // The client says who sent it, but it could lie.
        message = message with { From = _character!.Name, FromId = _character.Id };
        message = message.Channel switch
        {
            PrivateChat.FirstNormal => message with { Channel = PrivateChat.Normal },
            PrivateChat.FirstFriend => message with { Channel = PrivateChat.Friend },
            _ => message
        };
        if ((message.To.Length > 0 ? characters.Find(message.To) : characters.Find(message.ToId)) is not Character target
            || !world.TrySend(target.Id, message = message with { To = target.Name, ToId = target.Id }) && !TrySave(message))
            logger.LogInformation("Character {From} wrote to {To}, who is not in the world", message.From, message.To);
        else if (target.Id != _character.Id)
            Post(message);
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

    /// <summary>Characters or NPCs, after how many there are.</summary>
    private static int[] ParseIds(ReadOnlySpan<byte> data)
    {
        PacketReader reader = new(data);
        int[] ids = new int[Math.Min(reader.ReadUInt16LittleEndian(), (ushort)MaxCharactersPerRequest)];
        for (int i = 0; i < ids.Length; i++)
            ids[i] = reader.ReadInt32LittleEndian();
        return ids;
    }

    /// <summary>The client shows the reason to the player.</summary>
    private void Refuse(RefusalReason reason) => Post(new GameDataPacket(new RefusedData(reason)));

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
