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

/// <summary>Factions, which the client also calls guilds or clans.</summary>
internal sealed partial class ClientSession
{
    // The client checks and shows these before asking.
    private const int FactionLevel = 20;
    private const int FactionPrice = 100_000;
    private static readonly int[] FactionUpgradePrices = [2_000_000, 10_000_000];

    // How many members fit in each level. The client does not say it.
    private static readonly int[] FactionLimits = [50, 100, 200];

    private const int MaxFactionNotice = 256;
    private const int MaxFactionTitle = 16;

    // The client's texts say 30 minutes.
    private static readonly TimeSpan FactionRest = TimeSpan.FromMinutes(30);

    /// <returns>False when it is not one of these packets.</returns>
    private bool TryHandleFactions(RawPacket packet)
    {
        int id = _character!.Id;
        switch (packet.Id)
        {
            case PacketId.FactionRequest:
                ChangeFaction(FactionRequest.Parse(packet.Body));
                return true;

            case PacketId.InviteToFaction:
                InviteToFaction(FactionInvitation.Parse(packet.Body));
                return true;

            case PacketId.FactionQuestion:
                TradeAnswer answer = TradeAnswer.Parse(packet.Body);
                if (world.TakeFactionAnswer(id, this, answer.Number) is int factionId)
                    AnswerFaction(answer.Number, factionId, answer.Result == 0);
                return true;

            case PacketId.FactionChat:
                FactionChat chat = FactionChat.Parse(packet.Body) with { CharacterId = id, Level = _character.Level };
                if (characters.FindMember(id) is FactionMember member && !IsSilenced())
                    PostToFaction(member.FactionId, _ => chat);
                return true;

            case PacketId.GetPlayerFaction:
                Post(DescribeOwnFaction());
                return true;

            case PacketId.GetFactionOnline:
                if (characters.FindMember(id) is FactionMember asking)
                    Post(new FactionOnlineReply([.. characters.ListMembers(asking.FactionId).Select(m => m.CharacterId).Where(world.IsIn)]));
                return true;

            case PacketId.GetFactionInfo:
                foreach (int wanted in FactionInfoRequest.Parse(packet.Body).Factions.Distinct().Take(100))
                {
                    if (characters.FindFaction(wanted) is Faction faction)
                        Post(new FactionInfoReply(id, faction.Id, faction.Name, faction.Level, (ushort)characters.ListMembers(faction.Id).Count));
                }
                return true;

            default:
                return false;
        }
    }

    private PlayerFactionInfo DescribeOwnFaction()
    {
        FactionMember? member = characters.FindMember(_character!.Id);
        return new PlayerFactionInfo(_character.Id, _character.Name, member?.FactionId ?? 0,
            new CharacterInfo(_character.Info).Class, member?.Role ?? 0, member?.Title ?? "");
    }

    private void ShowOwnFaction()
    {
        FactionMember? member = characters.FindFormerMember(_character!.Id);
        if (member?.FactionId > 0)
            world.SetFaction(_character.Id, member.FactionId, member.Role);
        else if (member?.LeftAt is DateTime time)
            Post(new GameDataPacket(new FactionLeftData(time)));
    }

    /// <summary>What is asked at an NPC.</summary>
    private void ChangeFactionAtNpc(int operation, byte[] content)
    {
        Character character = _character!;
        switch (operation)
        {
            case FactionOperation.Create:
                string name = new PacketReader(content).ReadText();
                FactionResult result = CreateFaction(character, name, out Faction? faction);
                Post(new FactionCreatedReply(result, character.Id, faction?.Id ?? 0, name));
                if (faction != null)
                {
                    logger.LogInformation("Character {Name} created the faction {Faction}", character.Name, name);
                    world.SetFaction(character.Id, faction.Id, FactionMember.Master);
                }
                break;

            case FactionOperation.Dismiss:
                if (characters.FindMember(character.Id) is not { Role: FactionMember.Master } master || characters.FindFaction(master.FactionId) is not { Level: 0 })
                {
                    Post(new FactionErrorReply(FactionResult.NotAllowed, character.Id));
                    break;
                }
                List<FactionMember> members = characters.ListMembers(master.FactionId);
                characters.DeleteFaction(master.FactionId);
                foreach (FactionMember member in members)
                {
                    world.TrySend(member.CharacterId, new FactionDismissedReply(member.CharacterId));
                    world.SetFaction(member.CharacterId, 0, 0);
                }
                logger.LogInformation("Character {Name} ended the faction {Faction}", character.Name, master.FactionId);
                break;

            case FactionOperation.Upgrade:
                if (characters.FindMember(character.Id) is not { Role: FactionMember.Master } owner
                    || !characters.TryChangeFaction(owner.FactionId, f =>
                    {
                        if (f.Level >= FactionUpgradePrices.Length || !TryPay(FactionUpgradePrices[f.Level]))
                            return false;
                        f.Level++;
                        return true;
                    }))
                {
                    Post(new FactionErrorReply(FactionResult.ConditionsNotMet, character.Id));
                    break;
                }
                characters.Update(character);
                PostToFaction(owner.FactionId, id => new FactionUpgradedReply(id));
                break;

            default:
                logger.LogWarning("Faction operation {Operation} at an NPC is not supported yet", operation);
                Post(new FactionErrorReply(FactionResult.NotAllowed, character.Id));
                break;
        }
    }

    private FactionResult CreateFaction(Character character, string name, out Faction? faction)
    {
        faction = null;
        if (name.Length is 0 or > MaxNameLength || name.Any(char.IsControl) || name != name.Trim())
            return FactionResult.InvalidName;
        if (characters.FindMember(character.Id) != null)
            return FactionResult.AlreadyMember;
        if (character.Level < FactionLevel || character.Money < FactionPrice)
            return FactionResult.ConditionsNotMet;
        faction = characters.TryCreateFaction(name, character.Id);
        if (faction == null)
            return FactionResult.NameTaken;
        TryPay(FactionPrice);
        characters.Update(character);
        return FactionResult.Success;
    }

    /// <summary>What is asked in the faction's window.</summary>
    private void ChangeFaction(FactionRequest request)
    {
        int id = _character!.Id;
        PacketReader reader = new(request.Content);
        // The client asks for some of these even without a faction, and the official server does not answer.
        if (characters.FindMember(id) is not FactionMember member)
            return;
        switch (request.Operation)
        {
            // TODO: alliances and wars between factions.
            case FactionOperation.Relations:
                Post(new NoFactionRelationsReply());
                break;

            case FactionOperation.Members:
                bool isOnlineOnly = reader.ReadInt32() == (int)FactionResult.OnlineOnly;
                Post(new FactionMembersReply(isOnlineOnly ? FactionResult.OnlineOnly : FactionResult.Success, id,
                    characters.FindFaction(member.FactionId)?.Notice ?? "", DescribeMembers(member.FactionId)));
                break;

            case FactionOperation.SetNotice:
                string notice = reader.ReadText();
                if (member.Role > FactionMember.ViceMaster || notice.Length > MaxFactionNotice
                    || !characters.TryChangeFaction(member.FactionId, f => (f.Notice = notice) != null))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                    PostToFaction(member.FactionId, to => new FactionNoticeReply(to, id, notice));
                break;

            case FactionOperation.Expel:
                int expelled = reader.ReadInt32();
                // Its members include the one that leaves, since it must know too.
                List<FactionMember> members = characters.ListMembers(member.FactionId);
                if (members.Find(m => m.CharacterId == expelled) is not FactionMember target)
                    Post(new FactionErrorReply(FactionResult.NotMember, id));
                else if (member.Role >= FactionMember.Member || member.Role >= target.Role || !characters.TryLeaveFaction(member.FactionId, expelled))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                {
                    Post(members, to => new FactionExpelledReply(to, expelled, id));
                    world.SetFaction(expelled, 0, 0);
                }
                break;

            case FactionOperation.Appoint:
                int appointed = reader.ReadInt32();
                byte role = reader.ReadByte();
                // Nobody gives a place as high as its own.
                if (appointed == id || role is <= FactionMember.Master or > FactionMember.Member
                    || !characters.TryChangeMembers(id, appointed, (who, other) =>
                    {
                        bool isAllowed = who.Role <= FactionMember.ViceMaster && who.Role < other.Role && who.Role < role;
                        if (isAllowed)
                            other.Role = role;
                        return isAllowed;
                    }))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                {
                    PostToFaction(member.FactionId, to => new FactionAppointedReply(to, appointed, role, id));
                    world.SetFaction(appointed, member.FactionId, role);
                }
                break;

            case FactionOperation.PassLeadership:
                int successor = reader.ReadInt32();
                if (successor == id || !characters.TryChangeMembers(id, successor, (who, other) =>
                    {
                        if (who.Role != FactionMember.Master)
                            return false;
                        (who.Role, other.Role) = (FactionMember.Member, FactionMember.Master);
                        return true;
                    }))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                {
                    PostToFaction(member.FactionId, to => new FactionMasterReply(to, successor));
                    world.SetFaction(id, member.FactionId, FactionMember.Member);
                    world.SetFaction(successor, member.FactionId, FactionMember.Master);
                }
                break;

            case FactionOperation.Resign:
                byte left = 0;
                if (!characters.TryChangeMembers(id, id, (who, _) =>
                    {
                        left = who.Role;
                        who.Role = FactionMember.Member;
                        return left is > FactionMember.Master and < FactionMember.Member;
                    }))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                {
                    PostToFaction(member.FactionId, to => new FactionResignedReply(to, id, left));
                    world.SetFaction(id, member.FactionId, FactionMember.Member);
                }
                break;

            case FactionOperation.Leave:
                List<FactionMember> remaining = characters.ListMembers(member.FactionId);
                if (!characters.TryLeaveFaction(member.FactionId, id))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                {
                    Post(remaining, to => new FactionLeftReply(to, id, member.Role));
                    world.SetFaction(id, 0, 0);
                }
                break;

            case FactionOperation.SetTitle:
                int titled = reader.ReadInt32();
                string title = reader.ReadText();
                if (title.Length > MaxFactionTitle || !characters.TryChangeMembers(id, titled, (who, other) =>
                    {
                        if (who.Role > FactionMember.ViceMaster || (who != other && who.Role >= other.Role))
                            return false;
                        other.Title = title;
                        return true;
                    }))
                    Post(new FactionErrorReply(FactionResult.NotAllowed, id));
                else
                    PostToFaction(member.FactionId, to => new FactionTitleReply(to, titled, title, id));
                break;

            default:
                // TODO: alliances and wars between factions.
                logger.LogDebug("Faction operation {Operation} is not supported yet", request.Operation);
                break;
        }
    }

    private void InviteToFaction(FactionInvitation invitation)
    {
        Character character = _character!;
        FactionResult result = FactionResult.Success;
        if (characters.FindMember(character.Id) is not { Role: < FactionMember.Member } member || characters.FindFaction(member.FactionId) is not Faction faction)
            result = FactionResult.NotAllowed;
        else if (characters.ListMembers(faction.Id).Count >= FactionLimits[faction.Level])
            result = FactionResult.Full;
        else if (CheckNewMember(invitation.CharacterId) is not FactionResult.Success and FactionResult problem)
            result = problem;
        else if (!world.AskToJoinFaction(character.Id, this, invitation.CharacterId, character.Name, faction.Id, faction.Name))
            result = FactionResult.NotOnline;
        if (result != FactionResult.Success)
            Post(new FactionErrorReply(result, character.Id));
    }

    private FactionResult CheckNewMember(int characterId)
    {
        return characters.FindFormerMember(characterId) switch
        {
            { FactionId: not 0 } => FactionResult.OtherIsMember,
            { LeftAt: DateTime time } when DateTime.UtcNow - time < FactionRest => FactionResult.LeftRecently,
            _ => FactionResult.Success
        };
    }

    private void AnswerFaction(int askingId, int factionId, bool isAccepted)
    {
        Character character = _character!;
        FactionMemberInfo info = DescribeMember(new FactionMember { CharacterId = character.Id, Role = FactionMember.Member }, character);
        if (!isAccepted)
            world.TrySend(askingId, new FactionJoinedReply(FactionResult.Refused, askingId, info, 0, factionId));
        else if (CheckNewMember(character.Id) != FactionResult.Success || characters.FindFaction(factionId) is not Faction faction
            || !characters.TryJoinFaction(factionId, character.Id, FactionLimits[faction.Level]))
            Post(new FactionErrorReply(FactionResult.ConditionsNotMet, character.Id));
        else
        {
            world.SetFaction(character.Id, factionId, FactionMember.Member);
            PostToFaction(factionId, to => new FactionJoinedReply(FactionResult.Success, to, info, askingId, factionId));
        }
    }

    private List<FactionMemberInfo> DescribeMembers(int factionId)
    {
        List<FactionMemberInfo> members = [];
        foreach (FactionMember member in characters.ListMembers(factionId))
        {
            if (characters.Find(member.CharacterId) is Character character)
                members.Add(DescribeMember(member, character));
        }
        return members;
    }

    private FactionMemberInfo DescribeMember(FactionMember member, Character character)
    {
        CharacterInfo info = new(character.Info);
        return new FactionMemberInfo(character.Id, character.Name, (byte)Math.Min(character.Level, byte.MaxValue), info.Class, member.Role, info.Gender,
            member.Title, character.Reputation, character.LastSeenAt, world.IsIn(character.Id));
    }

    /// <param name="describe">Receives the member that it is sent to.</param>
    private void PostToFaction(int factionId, Func<int, ServerPacket> describe) => Post(characters.ListMembers(factionId), describe);

    private void Post(IEnumerable<FactionMember> members, Func<int, ServerPacket> describe)
    {
        foreach (FactionMember member in members)
            world.TrySend(member.CharacterId, describe(member.CharacterId));
    }
}
