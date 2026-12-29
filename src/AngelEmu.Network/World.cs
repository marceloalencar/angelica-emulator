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
using Microsoft.Extensions.Logging;

namespace AngelEmu.Network;

/// <summary>The characters of every client and the NPCs that are in the world, and who sees whom.</summary>
internal sealed partial class World
{
    // Measured in a recorded session. The gap keeps a character at the limit from flickering.
    private const float AppearDistance = 100;
    private const float DisappearDistance = 120;

    private readonly Lock _lock = new();
    private readonly Dictionary<int, Presence> _characters = [];
    private readonly List<Npc> _npcs;
    private int _nextNpcId;
    private readonly GameCatalog _catalog;
    private readonly PathFinder? _pathFinder;
    private readonly ILogger _logger;

    public World(IReadOnlyList<NpcSpawn> npcs, GameCatalog catalog, ILogger logger)
    {
        _plants = [.. npcs.Where(s => catalog.FindPlant(s.Template) != null).Select((s, i) => new Plant(FirstPlantId + i, s, catalog.FindPlant(s.Template)!))];
        _npcs = [.. npcs.Where(s => catalog.FindPlant(s.Template) == null).Select((spawn, i) => new Npc(FirstNpcId + i, spawn, catalog.FindMonster(spawn.Template)))];
        _nextNpcId = FirstNpcId + _npcs.Count;
        _catalog = catalog;
        _pathFinder = catalog.Terrain is ITerrain terrain ? new PathFinder(terrain) : null;
        _logger = logger;
    }

    /// <summary>Moves the monsters and recovers the characters, until cancelled.</summary>
    public async Task RunAsync(CancellationToken cancellation)
    {
        using PeriodicTimer timer = new(TickTime);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellation))
            {
                try
                {
                    lock (_lock)
                        Tick(Environment.TickCount64);
                }
                catch (Exception e)
                {
                    _logger.LogError(e, "The world failed to advance");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public void Enter(int characterId, ClientSession session, Position position, byte direction, Fighter fighter, bool wearsFashion = false)
    {
        lock (_lock)
        {
            if (_characters.TryGetValue(characterId, out Presence? old))
                Remove(old);

            Presence entering = new(characterId, session, fighter)
            {
                Position = position, Direction = direction, WearsFashion = wearsFashion, IsInPvp = fighter.Murders > 0
            };
            _characters.Add(characterId, entering);
            EnterSafeZone(entering);
            ShowOwnGuilt(entering);
            Appear(entering, true);
            TellFriends(entering, true);
        }
    }

    public void SetFashionMode(int characterId, ClientSession session, bool isOn)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            player.WearsFashion = isOn;
            Show(characterId, session, new FashionModeData(characterId, isOn));
        }
    }

    /// <summary>Takes the character somewhere else at once. Its player must already know.</summary>
    public void Teleport(int characterId, ClientSession session, Position position)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence moving)
                return;
            StopCarrying(moving);
            BreakTrade(moving);
            CloseStall(moving);
            moving.Pose = null;
            foreach (Presence other in moving.Visible)
            {
                other.Visible.Remove(moving);
                other.Session.Post(new GameDataPacket(new CharacterDisappearedData(moving.Id)));
                session.Post(new GameDataPacket(new CharacterDisappearedData(other.Id)));
            }
            moving.Visible.Clear();
            moving.Position = position;
            LeaveSafeZone(moving);
            Appear(moving, false);
        }
    }

    /// <summary>Shows the character to those near it, and everything there to it.</summary>
    /// <param name="fromOutside">It was not in the world before.</param>
    private void Appear(Presence entering, bool fromOutside)
    {
        List<NearbyCharacter> nearby = [];
        foreach (Presence other in _characters.Values)
        {
            if (other == entering || entering.Position.DistanceTo(other.Position) > AppearDistance)
                continue;
            See(entering, other);
            if (!other.IsInvisible)
                nearby.Add(other.Describe());
            if (entering.IsInvisible)
                continue;
            other.Session.Post(new GameDataPacket(
                fromOutside ? new CharacterEnteredData(entering.Describe()) : new CharacterAppearedData(entering.Describe())));
        }
        if (nearby.Count > 0)
            entering.Session.Post(new GameDataPacket(new CharactersNearbyData(nearby)));
        foreach (Presence other in entering.Visible)
        {
            if (!other.IsInvisible)
                ShowEffects(other, entering);
            if (!entering.IsInvisible)
                ShowEffects(entering, other);
        }
        UpdateVisibleNpcs(entering);
        UpdateVisibleItems(entering);
        UpdateVisiblePlants(entering);
    }

    /// <summary>Does nothing when another session has the character by now.</summary>
    public void Leave(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence leaving)
                Remove(leaving);
        }
    }

    /// <param name="direction">Null to keep the last one.</param>
    /// <param name="movement">For those who already see the character.</param>
    public void Move(int characterId, ClientSession session, Position position, byte? direction, GameData movement)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { CarriedBy: null } moving)
                return;
            Move(moving, position, direction, new GameDataPacket(movement));
            MoveCarried(moving);
        }
    }

    /// <param name="movement">For those who already see the character. Null when they know it in another way.</param>
    private void Move(Presence moving, Position position, byte? direction, GameDataPacket? movement)
    {
        if (moving.Position != position)
        {
            moving.Fighter.IsSitting = false;
            moving.Pose = null;
        }
        moving.Position = position;
        moving.Direction = direction ?? moving.Direction;
        LeaveSafeZone(moving);

        foreach (Presence other in _characters.Values)
        {
            if (other == moving)
                continue;
            float distance = position.DistanceTo(other.Position);
            if (!moving.Visible.Contains(other))
            {
                if (distance > AppearDistance)
                    continue;
                See(moving, other);
                if (!other.IsInvisible)
                {
                    moving.Session.Post(new GameDataPacket(new CharacterAppearedData(other.Describe())));
                    ShowEffects(other, moving);
                }
                if (!moving.IsInvisible)
                {
                    other.Session.Post(new GameDataPacket(new CharacterAppearedData(moving.Describe())));
                    ShowEffects(moving, other);
                }
            }
            else if (distance > DisappearDistance)
            {
                moving.Visible.Remove(other);
                other.Visible.Remove(moving);
                moving.Session.Post(new GameDataPacket(new CharacterDisappearedData(other.Id)));
                other.Session.Post(new GameDataPacket(new CharacterDisappearedData(moving.Id)));
            }
            else if (movement != null && !moving.IsInvisible)
            {
                other.Session.Post(movement);
            }
        }
        UpdateVisibleNpcs(moving);
        UpdateVisibleItems(moving);
        UpdateVisiblePlants(moving);
    }

    public void Sit(int characterId, ClientSession session, bool sits)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } character)
                return;
            character.Fighter.IsSitting = sits;
            Show(characterId, session, sits ? new CharacterSatDownData(characterId) : new CharacterStoodUpData(characterId));
        }
    }

    /// <summary>Sends something that the character did to it and to those who see it.</summary>
    public void Show(int characterId, ClientSession session, GameData action)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Fighter.IsDead: false } character)
                return;
            GameDataPacket packet = new(action);
            session.Post(packet);
            foreach (Presence other in character.Viewers)
                other.Session.Post(packet);
        }
    }

    public void ShowToOthers(int characterId, ClientSession session, GameData action)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence character)
                return;
            GameDataPacket packet = new(action);
            foreach (Presence other in character.Viewers)
                other.Session.Post(packet);
        }
    }

    /// <summary>Sends to everyone, without waiting for slow clients.</summary>
    public void Broadcast(ServerPacket packet)
    {
        lock (_lock)
        {
            foreach (Presence character in _characters.Values)
                character.Session.Post(packet);
        }
    }

    public bool IsIn(int characterId)
    {
        lock (_lock)
            return _characters.ContainsKey(characterId);
    }

    /// <returns>Null when the character is not in the world.</returns>
    public Position? FindPlace(int characterId)
    {
        lock (_lock)
            return _characters.GetValueOrDefault(characterId)?.Position;
    }

    /// <returns>False when the character is not in the world.</returns>
    public bool TrySend(int characterId, ServerPacket packet)
    {
        lock (_lock)
        {
            if (!_characters.TryGetValue(characterId, out Presence? character))
                return false;
            character.Session.Post(packet);
            return true;
        }
    }

    /// <summary>For a client that forgot some of what it sees.</summary>
    public void ShowAgain(int characterId, ClientSession session, IReadOnlyCollection<int> ids)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            GameData[] messages = [
                .. player.Visible.Where(c => !c.IsInvisible && ids.Contains(c.Id)).Select(c => new CharacterAppearedData(c.Describe())),
                .. player.VisibleNpcs.Where(n => ids.Contains(n.Id)).Select(n => new NpcAppearedData(n.Describe()))];
            if (messages.Length > 0)
                session.Post(new GameDataPacket(messages));
        }
    }

    /// <returns>True for another character that is near.</returns>
    public bool CanSee(int characterId, ClientSession session, int otherId)
    {
        lock (_lock)
        {
            return Find(characterId, session)?.Visible.Any(c => c.Id == otherId) == true;
        }
    }

    private Presence? Find(int characterId, ClientSession session)
    {
        return _characters.TryGetValue(characterId, out Presence? found) && found.Session == session ? found : null;
    }

    private static void See(Presence one, Presence other)
    {
        one.Visible.Add(other);
        other.Visible.Add(one);
    }

    private void Remove(Presence leaving)
    {
        if (leaving.Team != null)
            RemoveFromTeam(leaving, TeamLeaveReason.Left);
        GiveUpDuel(leaving);
        StopCarrying(leaving);
        BreakTrade(leaving);
        CloseStall(leaving);
        LeaveChatRoom(leaving);
        ForgetQuestions(leaving.Id);
        _characters.Remove(leaving.Id);
        TellFriends(leaving, false);
        foreach (Presence other in leaving.Visible)
        {
            other.Visible.Remove(leaving);
            other.Session.Post(new GameDataPacket(new CharacterDisappearedData(leaving.Id)));
        }
    }

    private sealed class Presence(int id, ClientSession session, Fighter fighter)
    {
        public Fighter Fighter => fighter;
        public int Id => id;
        public ClientSession Session => session;
        public Position Position { get; set; }
        public byte Direction { get; set; }

        /// <summary>Always mutual, even for who is invisible.</summary>
        public HashSet<Presence> Visible { get; } = [];

        /// <summary>Who may know what it does.</summary>
        public IEnumerable<Presence> Viewers => IsInvisible ? [] : Visible;

        /// <summary>The parts of the health and of the mana that another player offers to who is dead, or null.</summary>
        public (int Health, int Mana)? Revival { get; set; }

        /// <summary>Only game masters are.</summary>
        public bool IsInvisible => Fighter.IsInvisible;

        public HashSet<Npc> VisibleNpcs { get; } = [];
        public HashSet<Ground> VisibleItems { get; } = [];
        public HashSet<Plant> VisiblePlants { get; } = [];

        /// <summary>What those who see it know about <see cref="Fighter.IsFighting"/>.</summary>
        public bool IsShownFighting { get; set; }

        /// <summary>The NPC that the player talks with, or null.</summary>
        public Npc? TalkingTo { get; set; }

        /// <summary>The character or NPC that the player selected, or null.</summary>
        public int? TargetId { get; set; }

        public Team? Team { get; set; }

        /// <summary>In the team's window.</summary>
        public int TeamPlace { get; set; }

        /// <summary>For the team that it may create.</summary>
        public PickUpMode PickUpMode { get; set; } = PickUpMode.Free;

        /// <summary>Shows the fashion clothes instead of the armor.</summary>
        public bool WearsFashion { get; set; }

        public ChatRoom? ChatRoom { get; set; }

        /// <summary>The number is 0 when it is in none.</summary>
        public (int Id, byte Role) Faction { get; set; }

        /// <summary>Accepts to be attacked by the others who do.</summary>
        public bool IsInPvp { get; set; }

        /// <summary>What its client knows.</summary>
        public bool IsInSafeZone { get; set; }

        public Trade? Trade { get; set; }

        /// <summary>Its own, while it is open.</summary>
        public Stall? Stall { get; set; }

        /// <summary>Whose stall it looks at, or null.</summary>
        public Presence? StallOwner { get; set; }

        /// <summary>Who the player wants to know about.</summary>
        public HashSet<int> Friends { get; set; } = [];

        /// <summary>The emote that it stays in, or null.</summary>
        public ushort? Pose { get; set; }

        /// <summary>Who takes it along, or null. It does not move by itself then.</summary>
        public Presence? CarriedBy { get; set; }
        public List<Presence> Carried { get; } = [];
        public CarryKind CarryKind { get; set; }

        public NearbyCharacter Describe() =>
            new(Id, Position, Direction, Fighter.EquipmentChecksum, Fighter.IsFlying, Fighter.Mount?.Template ?? 0, WearsFashion, Stall?.Version, Faction.Id, Faction.Role, Session.IsGameMaster);
    }
}
