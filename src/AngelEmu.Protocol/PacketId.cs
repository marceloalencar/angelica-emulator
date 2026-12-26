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
    Challenge = 0x01,
    KeyExchange = 0x02,
    Login = 0x03,
    OnlineAnnounce = 0x04,
    ErrorInfo = 0x05,
    SelectRole = 0x46,
    SelectRoleReply = 0x47,
    RoleList = 0x52,
    RoleListReply = 0x53,
    CreateRole = 0x54,
    CreateRoleReply = 0x55,
    KeepAlive = 0x5A,
    DeleteRole = 0x56,
    DeleteRoleReply = 0x57,
    UndoDeleteRole = 0x58,
    UndoDeleteRoleReply = 0x59,
    LastLoginInfo = 0x8F
}
