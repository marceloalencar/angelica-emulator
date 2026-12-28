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

/// <summary>Groups of characters that fight together.</summary>
internal sealed partial class World
{
    // The client has places from 0 to 9.
    private const int MaxTeamSize = 10;
    private const long VoteTime = 60_000;

    /// <summary>Asks another character to join the player's team, which may not exist yet.</summary>
    public void InviteToTeam(int characterId, ClientSession session, int targetId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            if (!_characters.TryGetValue(targetId, out Presence? target) || target == player || target.Team != null
                || player.Team != null && (player.Team.Leader != player || player.Team.Members.Count >= MaxTeamSize))
            {
                Refuse(player, RefusalReason.CannotInvite);
                return;
            }
            int number = Random.Shared.Next();
            if (!TryAsk(AskedFor.TeamMember, player, target, number))
            {
                Refuse(player, RefusalReason.AlreadyInvited);
                return;
            }
            target.Session.Post(new GameDataPacket(new TeamInvitationData(characterId, number, player.Team?.Mode ?? player.PickUpMode)));
        }
    }

    /// <param name="number">The one of the invitation, or null to refuse it.</param>
    public void AnswerTeamInvitation(int characterId, ClientSession session, int leaderId, int? number)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            bool wasAsked = TryTakeAnswer(AskedFor.TeamMember, leaderId, characterId, out int expected);
            Presence? leader = _characters.GetValueOrDefault(leaderId);
            if (number == null)
            {
                if (wasAsked)
                    leader?.Session.Post(new GameDataPacket(new TeamInvitationRefusedData(characterId)));
            }
            else if (!wasAsked || expected != number)
                Refuse(player, RefusalReason.InvitationExpired);
            else if (leader == null || !TryJoinTeam(leader, player))
                Refuse(player, RefusalReason.CannotJoin);
        }
    }

    /// <summary>The player asks someone who is in a team.</summary>
    public void AskToJoinTeam(int characterId, ClientSession session, int memberId)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not Presence player)
                return;
            Team? team = _characters.GetValueOrDefault(memberId)?.Team;
            if (team == null || player.Team != null || team.Members.Count >= MaxTeamSize)
                Refuse(player, RefusalReason.CannotJoin);
            else if (!TryAsk(AskedFor.Team, player, team.Leader))
                Refuse(player, RefusalReason.AlreadyInvited);
            else
                team.Leader.Session.Post(new GameDataPacket(new TeamJoinRequestData(characterId)));
        }
    }

    public void AnswerTeamJoinRequest(int leaderId, ClientSession session, int characterId, bool accepts)
    {
        lock (_lock)
        {
            if (Find(leaderId, session) is not Presence leader)
                return;
            if (!TryTakeAnswer(AskedFor.Team, characterId, leaderId, out _) || !_characters.TryGetValue(characterId, out Presence? player))
                Refuse(leader, RefusalReason.InvitationExpired);
            else if (!accepts)
                Refuse(player, RefusalReason.TeamRequestRefused);
            else if (leader.Team == null || !TryJoinTeam(leader, player))
                Refuse(leader, RefusalReason.CannotJoin);
        }
    }

    public void LeaveTeam(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is { Team: not null } player)
                RemoveFromTeam(player, TeamLeaveReason.Left);
        }
    }

    public void KickFromTeam(int leaderId, ClientSession session, int memberId)
    {
        lock (_lock)
        {
            if (Find(leaderId, session) is { Team: Team team } leader && team.Leader == leader
                && memberId != leaderId && team.Members.Find(m => m.Id == memberId) is Presence member)
                RemoveFromTeam(member, TeamLeaveReason.Kicked);
        }
    }

    public void ChangeTeamLeader(int leaderId, ClientSession session, int memberId)
    {
        lock (_lock)
        {
            if (Find(leaderId, session) is not { Team: Team team } leader || team.Leader != leader
                || memberId == leaderId || team.Members.Find(m => m.Id == memberId) is not Presence next)
                return;
            team.Leader = next;
            team.Vote = null;
            SendToTeam(team, new TeamLeaderChangedData(leaderId, memberId));
            ShowTeamState(leader);
            ShowTeamState(next);
            ShowTeam(team);
        }
    }

    /// <summary>With more than one member, the others must agree.</summary>
    public void ChangePickUpMode(int leaderId, ClientSession session, PickUpMode mode)
    {
        lock (_lock)
        {
            if (Find(leaderId, session) is not Presence leader || !Enum.IsDefined(mode))
                return;
            leader.PickUpMode = mode;
            if (leader.Team is not Team team || team.Leader != leader || mode == team.Mode)
                return;
            team.Vote = new PickUpVote(mode, Environment.TickCount64 + VoteTime, [.. team.Members.Where(m => m != leader).Select(m => m.Id)]);
            GameDataPacket question = new(new PickUpModeVoteData(mode, team.Mode, leaderId));
            foreach (Presence member in team.Members.Where(m => m != leader))
                member.Session.Post(question);
        }
    }

    public void VoteOnPickUpMode(int characterId, ClientSession session, bool agrees)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Team: { Vote: PickUpVote vote } team } || !vote.Missing.Remove(characterId))
                return;
            if (!agrees)
                EndVote(team, vote, false);
            else if (vote.Missing.Count == 0)
                EndVote(team, vote, true);
        }
    }

    private static void EndVote(Team team, PickUpVote vote, bool isAccepted)
    {
        team.Vote = null;
        if (isAccepted)
            team.Mode = vote.Mode;
        SendToTeam(team, new PickUpModeResultData(vote.Mode, isAccepted));
    }

    /// <summary>Two places of the team's window change. Any of them may be empty.</summary>
    public void MoveInTeam(int characterId, ClientSession session, int from, int to)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Team: Team team } player || team.Leader != player
                || from is < 0 or >= MaxTeamSize || to is < 0 or >= MaxTeamSize || from == to)
                return;
            Presence? moved = team.Members.Find(m => m.TeamPlace == from);
            Presence? other = team.Members.Find(m => m.TeamPlace == to);
            if (moved != null)
                moved.TeamPlace = to;
            if (other != null)
                other.TeamPlace = from;
            SendToTeam(team, DescribeOrder(team));
        }
    }

    /// <param name="members">Null for all of them.</param>
    public void ShowTeamPositions(int characterId, ClientSession session, IReadOnlyCollection<int>? members)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Team: Team team } player)
                return;
            GameData[] positions = [.. team.Members.Where(m => m != player && members?.Contains(m.Id) != false)
                .Select(m => new TeamMemberPositionData(m.Id, m.Position))];
            if (positions.Length > 0)
                session.Post(new GameDataPacket(positions));
        }
    }

    /// <summary>Tells the others of the team where the character is now, after it teleported.</summary>
    public void ShowPositionToTeam(int characterId, ClientSession session)
    {
        lock (_lock)
        {
            if (Find(characterId, session) is not { Team: Team team } player)
                return;
            foreach (Presence member in team.Members.Where(m => m != player))
                member.Session.Post(new GameDataPacket(new TeamMemberPositionData(player.Id, player.Position)));
        }
    }

    /// <summary>To everyone in the team, with who says it. Nobody receives it when there is no team.</summary>
    public void SayToTeam(int characterId, ClientSession session, ChatMessage message)
    {
        lock (_lock)
        {
            foreach (Presence member in Find(characterId, session)?.Team?.Members ?? [])
                member.Session.Post(message);
        }
    }

    /// <returns>What another member of the team has selected, or null.</returns>
    public int? FindTargetOf(int characterId, ClientSession session, int memberId)
    {
        lock (_lock)
        {
            return Find(characterId, session)?.Team?.Members.Find(m => m.Id == memberId)?.TargetId;
        }
    }

    private static bool TryJoinTeam(Presence leader, Presence player)
    {
        if (player.Team != null || leader.Team != null && (leader.Team.Leader != leader || leader.Team.Members.Count >= MaxTeamSize))
            return false;
        if (leader.Team is not Team team)
        {
            leader.Team = team = new Team(leader);
            leader.TeamPlace = 0;
            leader.Session.Post(new GameDataPacket(new TeamJoinedData(leader.Id, team.Mode)));
            ShowTeamState(leader);
        }
        SendToTeam(team, new TeamMemberJoinedData(player.Id));
        player.Team = team;
        player.TeamPlace = Enumerable.Range(0, MaxTeamSize).First(p => team.Members.All(m => m.TeamPlace != p));
        team.Members.Add(player);
        player.Session.Post(new GameDataPacket(new TeamJoinedData(leader.Id, team.Mode)));
        ShowTeamState(player);
        ShowTeam(team);
        return true;
    }

    /// <summary>The team ends without its leader, or with only one member.</summary>
    private static void RemoveFromTeam(Presence leaving, TeamLeaveReason reason)
    {
        Team team = leaving.Team!;
        if (leaving == team.Leader || team.Members.Count <= 2)
        {
            foreach (Presence member in team.Members)
            {
                member.Team = null;
                member.Session.Post(new GameDataPacket(
                    new TeamLeftData(team.Leader.Id, member == leaving ? reason : TeamLeaveReason.Disbanded)));
                ShowTeamState(member);
            }
            return;
        }

        team.Members.Remove(leaving);
        leaving.Team = null;
        leaving.Session.Post(new GameDataPacket(new TeamLeftData(team.Leader.Id, reason)));
        ShowTeamState(leaving);
        SendToTeam(team, new TeamMemberLeftData(team.Leader.Id, leaving.Id, reason));
        ShowTeam(team);
        if (team.Vote is PickUpVote vote && vote.Missing.Remove(leaving.Id) && vote.Missing.Count == 0)
            EndVote(team, vote, true);
    }

    private static void SendToTeam(Team team, params GameData[] items)
    {
        GameDataPacket packet = new(items);
        foreach (Presence member in team.Members)
            member.Session.Post(packet);
    }

    private static void ShowTeam(Team team)
    {
        team.Shown = Describe(team);
        SendToTeam(team, new TeamMembersData(team.Leader.Id, team.Shown), DescribeOrder(team));
    }

    private static TeamMember[] Describe(Team team)
    {
        return [.. team.Members.Select(m => new TeamMember(m.Id, (ushort)m.Fighter.Level, m.Fighter.IsFighting, m.Fighter.Cultivation,
            m.Fighter.Health, m.Fighter.Mana, m.Fighter.Stats.Health, m.Fighter.Stats.Mana))];
    }

    private static TeamOrderData DescribeOrder(Team team) => new([.. team.Members.Select(m => (m.Id, m.TeamPlace))]);

    /// <summary>For every second. Only sends what changed.</summary>
    private void UpdateTeams(long now)
    {
        foreach (Team team in _characters.Values.Select(p => p.Team).OfType<Team>().Distinct().ToList())
        {
            if (!Describe(team).AsSpan().SequenceEqual(team.Shown))
                ShowTeam(team);
            // Who did not answer does not agree.
            if (team.Vote is PickUpVote vote && now >= vote.End)
                EndVote(team, vote, false);
        }
    }

    /// <summary>To those who see the character.</summary>
    private static void ShowTeamState(Presence player)
    {
        GameDataPacket packet = new(DescribeTeamState(player));
        foreach (Presence other in player.Viewers)
            other.Session.Post(packet);
    }

    private static TeamStateData DescribeTeamState(Presence player)
    {
        return new TeamStateData(player.Id,
            player.Team == null ? TeamStateData.None : player.Team.Leader == player ? TeamStateData.Leader : TeamStateData.Member);
    }

    /// <summary>The living ones of the same team who are near, including the character itself.</summary>
    private static Presence[] FindTeamNear(Presence player)
    {
        return player.Team == null ? [player]
            : [.. player.Team.Members.Where(m => !m.Fighter.IsDead && m.Position.DistanceTo(player.Position) <= AppearDistance)];
    }

    private sealed class Team(Presence leader)
    {
        public Presence Leader { get; set; } = leader;
        public List<Presence> Members { get; } = [leader];
        public PickUpMode Mode { get; set; } = leader.PickUpMode;
        public PickUpVote? Vote { get; set; }

        /// <summary>What the members already know.</summary>
        public TeamMember[] Shown { get; set; } = [];
    }

    /// <param name="Missing">Who did not answer yet.</param>
    private sealed record PickUpVote(PickUpMode Mode, long End, HashSet<int> Missing);
}
