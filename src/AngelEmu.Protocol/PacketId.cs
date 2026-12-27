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
namespace AngelEmu.Protocol;

public enum PacketId : uint
{
    GameData = 0x00,
    Challenge = 0x01,
    KeyExchange = 0x02,
    Login = 0x03,
    OnlineAnnounce = 0x04,
    ErrorInfo = 0x05,
    GameDataRequest = 0x22,
    PlayerLogout = 0x45,
    SelectRole = 0x46,
    SelectRoleReply = 0x47,
    EnterWorld = 0x48,
    PublicChat = 0x4F,
    ChatMessage = 0x50,
    RoleList = 0x52,
    RoleListReply = 0x53,
    CreateRole = 0x54,
    CreateRoleReply = 0x55,
    DeleteRole = 0x56,
    DeleteRoleReply = 0x57,
    UndoDeleteRole = 0x58,
    UndoDeleteRoleReply = 0x59,
    KeepAlive = 0x5A,
    PrivateChat = 0x60,
    SetCustomData = 0x64,
    SetCustomDataReply = 0x65,
    SetUIConfig = 0x66,
    SetUIConfigReply = 0x67,
    GetUIConfig = 0x68,
    GetUIConfigReply = 0x69,
    GetPlayerBaseInfo = 0x5B,
    GetPlayerBaseInfoReply = 0x5C,
    GetPlayerBriefInfo = 0x6B,
    GetPlayerBriefInfoReply = 0x6C,
    GetCustomData = 0x74,
    GetCustomDataReply = 0x75,
    GetPlayerIdByName = 0x76,
    GetPlayerIdByNameReply = 0x77,
    SetHelpStates = 0x80,
    SetHelpStatesReply = 0x81,
    GetHelpStates = 0x82,
    GetHelpStatesReply = 0x83,
    WorldChat = 0x85,
    LastLoginInfo = 0x8F,
    GetFriends = 0xCE,
    GetFriendsReply = 0xCF,
    GetSavedMessages = 0xD9,
    GetSavedMessagesReply = 0xDA,
    FriendDetails = 0xE6,
    GetEnemyList = 0xF0,
    BattleGetMap = 0x352,
    BattleGetMapReply = 0x353,
    GetProfile = 0x3B7,
    GetProfileReply = 0x3B8,
    AutoTeamGoalReply = 0x3C3,
    AutoTeamLeft = 0x3C8,
    CheckNewMail = 0x1068,
    GetMailList = 0x106A,
    GetMailListReply = 0x106B,
    SystemAuctionsReply = 0x1100,
    SystemAuctionAccountReply = 0x1104,
    FactionBattleGetMap = 0x1152,
    FactionBattleGetMapReply = 0x1153,
    FactionRequest = 0x12C4,
    GetFactionInfo = 0x12CE,
    GetFactionInfoReply = 0x12CF,
    PlayerFactionInfo = 0x12D1,
    AntiCheatReport = 0x1389,
    HomeQuery = 0x1517,
    HomeReply = 0x1522,
    ArenaQuery = 0x15F5,
    ArenaQueryReply = 0x15F6,
    FactionSignalRequest = 0x170A,
    SpouseQuery = 0x17DC,
    PeakClientRequest = 0x1832,
    CrossMatchCount = 0x1845,
    CrossMatchCountReply = 0x1846,
    CollectionReply = 0x1901
}
