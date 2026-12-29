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

/// <summary>Fights between characters: duels, where nobody dies, and the ones of who accepts to be attacked by anyone.</summary>
internal sealed partial class World
{
    // None of these come from the official server, where they are not known.
    private static readonly TimeSpan DuelDelay = TimeSpan.FromSeconds(3);
    private const long MaxDuelTime = 600_000;
    private const float MaxDuelDistance = 60;
    private static readonly TimeSpan InvaderTime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MurdererTime = TimeSpan.FromHours(1);

    private readonly List<Duel> _duels = [];

    public void AskToDuel(int characterId, ClientSession session, int targetId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            if (player.Visible.FirstOrDefault(c => c.Id == targetId) is not Presence target || !CanDuel(player, target))
                session.Post(new GameDataPacket(new DuelRefusedData(targetId, DuelRefusedData.Failed)));
            else if (!TryAsk(AskedFor.Duel, player, target))
                Refuse(player, RefusalReason.DuelAlreadyAsked);
            else
                target.Session.Post(new GameDataPacket(new DuelRequestData(characterId)));
        }
    }

    public void AnswerDuel(int characterId, ClientSession session, int rivalId, bool accepts)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !TryTakeAnswer(AskedFor.Duel, rivalId, characterId, out _)
                || !_characters.TryGetValue(rivalId, out Presence? rival))
                return;
            if (!accepts || !CanDuel(player, rival))
            {
                rival.Session.Post(new GameDataPacket(
                    new DuelRefusedData(characterId, accepts ? DuelRefusedData.Failed : DuelRefusedData.Refused)));
                return;
            }
            _duels.Add(new Duel(rival, player, Environment.TickCount64 + (long)DuelDelay.TotalMilliseconds));
            player.Session.Post(new GameDataPacket(new DuelPreparedData(rivalId, DuelDelay)));
            rival.Session.Post(new GameDataPacket(new DuelPreparedData(characterId, DuelDelay)));
        }
    }

    private bool CanDuel(Presence player, Presence rival)
    {
        return player is { Fighter.IsDead: false } && rival is { Fighter.IsDead: false } && player.Visible.Contains(rival)
            && player.Position.DistanceTo(rival.Position) <= MaxDuelDistance && !_duels.Any(d => d.Has(player) || d.Has(rival));
    }

    private void AdvanceDuels(long now)
    {
        foreach (Duel duel in _duels.ToList())
        {
            if (now >= duel.Start + MaxDuelTime || duel.First.Position.DistanceTo(duel.Second.Position) > MaxDuelDistance)
                EndDuel(duel, null);
            else if (!duel.HasStarted && now >= duel.Start)
            {
                duel.HasStarted = true;
                foreach ((Presence player, Presence rival) in new[] { (duel.First, duel.Second), (duel.Second, duel.First) })
                {
                    player.Session.Post(new GameDataPacket(new DuelStartedData(rival.Id)));
                    GameDataPacket seen = new(new DuelSeenData(player.Id));
                    foreach (Presence other in player.Viewers)
                        other.Session.Post(seen);
                }
            }
        }
    }

    /// <param name="winner">Null when nobody won.</param>
    private void EndDuel(Duel duel, Presence? winner)
    {
        _duels.Remove(duel);
        Presence loser = winner == duel.First ? duel.Second : duel.First;
        Presence other = duel.Other(loser);
        if (!duel.HasStarted)
        {
            loser.Session.Post(new GameDataPacket(new DuelCancelledData(other.Id)));
            other.Session.Post(new GameDataPacket(new DuelCancelledData(loser.Id)));
        }
        ShowToAll(loser, new DuelEndedData(loser.Id));
        ShowToAll(other, new DuelEndedData(other.Id));
        if (!duel.HasStarted)
            return;
        GameDataPacket result = new(new DuelResultData(other.Id, loser.Id, winner != null));
        foreach (Presence near in loser.Viewers.Union(other.Viewers).Union([loser, other]))
            near.Session.Post(result);
    }

    /// <summary>For who leaves, or dies because of something else. The other one wins.</summary>
    private void GiveUpDuel(Presence player)
    {
        if (_duels.Find(d => d.Has(player)) is Duel duel)
            EndDuel(duel, duel.Other(player));
    }

    /// <summary>If the player can attack others, who can then attack it too.</summary>
    /// <returns>False while it fights or is guilty, since it can't leave then.</returns>
    public bool SetPvp(int characterId, ClientSession session, bool isEnabled)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player || !isEnabled && (player.Fighter.IsFighting || player.Fighter.IsGuilty))
                return false;
            player.IsInPvp = isEnabled;
            ShowToAll(player, isEnabled ? new PvpEnabledData(characterId) : new PvpDisabledData(characterId));
            return true;
        }
    }

    /// <summary>Another character that the player can attack.</summary>
    private Presence? FindRival(Presence? player, int? targetId, float distance)
    {
        return player is { Fighter.IsDead: false }
            && player.Visible.FirstOrDefault(c => c.Id == targetId) is { Fighter.IsDead: false } rival
            && (player.IsInPvp && rival.IsInPvp && (player.Team == null || player.Team != rival.Team)
                    && !_catalog.IsSafe(player.Position) && !_catalog.IsSafe(rival.Position)
                || IsDuel(player, rival))
            && MeasureCombat(player, rival.Position) <= distance ? rival : null;
    }

    private bool IsDuel(Presence player, Presence rival) => _duels.Any(d => d.HasStarted && d.Has(player) && d.Other(player) == rival);

    /// <summary>When the client says that it is there. The official server also waits for it.</summary>
    public void EnterSafeZone(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is Presence player)
                EnterSafeZone(player);
        }
    }

    private void EnterSafeZone(Presence player)
    {
        if (player.IsInSafeZone || !_catalog.IsSafe(player.Position))
            return;
        player.IsInSafeZone = true;
        player.Session.Post(new GameDataPacket(new SafeZoneEnteredData(player.Id)));
    }

    private void LeaveSafeZone(Presence player)
    {
        if (!player.IsInSafeZone || _catalog.IsSafe(player.Position))
            return;
        player.IsInSafeZone = false;
        player.Session.Post(new GameDataPacket(new SafeZoneLeftData(player.Id)));
    }

    /// <summary>The color of the name comes from it: red for who killed, even if it also attacked. Null for nothing.</summary>
    private static GameData? DescribeGuilt(Presence player)
    {
        // The client has three tones of red.
        return player.Fighter.Murders > 0 ? new MurdererData(player.Id, (byte)Math.Min(player.Fighter.Murders - 1, 2))
            : player.Fighter.InvaderUntil != null ? new InvaderData(player.Id) : null;
    }

    /// <summary>For who comes back before it was forgiven.</summary>
    private static void ShowOwnGuilt(Presence player)
    {
        if (DescribeGuilt(player) is GameData guilt)
            player.Session.Post(new GameDataPacket(new PvpEnabledData(player.Id), guilt, DescribeMurdererTime(player.Fighter)));
    }

    private static MurdererTimeData DescribeMurdererTime(Fighter fighter)
    {
        return new MurdererTimeData((int)Math.Clamp((fighter.MurdererUntil - DateTime.UtcNow).TotalSeconds, 0, int.MaxValue));
    }

    /// <summary>After it attacked a player who is not guilty.</summary>
    private static void Accuse(Presence attacker, bool killed)
    {
        Fighter fighter = attacker.Fighter;
        if (killed)
        {
            fighter.Murders++;
            fighter.MurdererUntil = (fighter.MurdererUntil > DateTime.UtcNow ? fighter.MurdererUntil : DateTime.UtcNow) + MurdererTime;
            ShowToAll(attacker, DescribeGuilt(attacker)!);
            attacker.Session.Post(new GameDataPacket(DescribeMurdererTime(fighter)));
            return;
        }
        bool wasGuilty = fighter.IsGuilty;
        fighter.InvaderUntil = Environment.TickCount64 + (long)InvaderTime.TotalMilliseconds;
        if (!wasGuilty)
            ShowToAll(attacker, DescribeGuilt(attacker)!);
    }

    private static void Forgive(Presence player, long now)
    {
        Fighter fighter = player.Fighter;
        if (!fighter.IsGuilty)
            return;
        if (now >= fighter.InvaderUntil)
            fighter.InvaderUntil = null;
        if (DateTime.UtcNow >= fighter.MurdererUntil)
            fighter.Murders = 0;
        if (!fighter.IsGuilty)
            ShowToAll(player, new InvaderEndedData(player.Id));
    }

    /// <param name="describe">Tells the attacker about the hit, from what remained of the damage.</param>
    private void HitRival(Presence attacker, Presence rival, int damage, bool isMagic, Func<int, GameDataPacket> describe,
        Func<int, GameData> describeToRival, Func<int, GameData> describeToOthers)
    {
        attacker.Fighter.StartFight();
        damage = Reduce(damage, isMagic ? rival.Fighter.Stats.MagicDefense : rival.Fighter.Stats.Defense, attacker.Fighter.Level);
        attacker.Session.Post(describe(damage));
        bool isInnocent = !rival.Fighter.IsGuilty && !IsDuel(attacker, rival);
        if (isInnocent)
            Accuse(attacker, false);
        Hurt(attacker.Id, rival, damage, Environment.TickCount64, describeToRival, describeToOthers, attacker);
        if (isInnocent && rival.Fighter.IsDead)
            Accuse(attacker, true);
        if (attacker.TargetId == rival.Id)
            attacker.Session.Post(new GameDataPacket(DescribeStatus(rival, rival.TargetId ?? -1)));
    }

    /// <param name="start">As in <see cref="Environment.TickCount64"/>.</param>
    private sealed class Duel(Presence first, Presence second, long start)
    {
        public Presence First => first;
        public Presence Second => second;
        public long Start => start;
        public bool HasStarted { get; set; }

        public bool Has(Presence player) => player == first || player == second;
        public Presence Other(Presence player) => player == first ? second : first;
    }
}
