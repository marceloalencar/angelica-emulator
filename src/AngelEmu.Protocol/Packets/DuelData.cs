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
namespace AngelEmu.Protocol.Packets;

/// <summary>Another player wants to fight the player, without anyone dying.</summary>
public sealed record DuelRequestData(int CharacterId) : NumbersData(0xD6, CharacterId);

/// <param name="Reason">The client says that the other refused with <see cref="Refused"/>, and that something failed with the others.</param>
public sealed record DuelRefusedData(int CharacterId, int Reason) : NumbersData(0xD7, CharacterId, Reason)
{
    public const int Failed = 1;
    public const int Refused = 2;
}

/// <summary>The duel starts soon. The client counts the time.</summary>
public sealed record DuelPreparedData(int RivalId, TimeSpan Delay) : NumbersData(0xD8, RivalId, (int)Delay.TotalSeconds);

/// <summary>The duel will not start after all. The client ignores it, and only stops waiting with <see cref="DuelEndedData"/>.</summary>
public sealed record DuelCancelledData(int RivalId) : NumbersData(0xD9, RivalId);

public sealed record DuelStartedData(int RivalId) : NumbersData(0xDA, RivalId);

/// <summary>For everyone near, once for each of the two. The client only ends the duel of the character it says.</summary>
public sealed record DuelEndedData(int CharacterId) : NumbersData(0xDB, CharacterId);

/// <summary>For everyone near.</summary>
/// <param name="HasWinner">The first one won. If not, nobody did.</param>
public sealed record DuelResultData(int WinnerId, int LoserId, bool HasWinner) : GameData(0xDC)
{
    protected override void WriteBody(PacketWriter writer)
    {
        writer.WriteInt32LittleEndian(WinnerId);
        writer.WriteInt32LittleEndian(LoserId);
        writer.WriteByte(HasWinner ? (byte)1 : (byte)0);
    }
}

/// <summary>For those who see someone who starts a duel, once for each of the two.</summary>
public sealed record DuelSeenData(int CharacterId) : NumbersData(0xE5, CharacterId);
