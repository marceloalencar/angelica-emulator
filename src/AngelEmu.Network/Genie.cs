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

namespace AngelEmu.Network;

/// <summary>
/// The changes in the data of a genie, which is an item. The places come from a
/// recorded one, see <see cref="ItemInfo.CreateData"/>.
/// </summary>
public static class Genie
{
    public const int Slot = 23;

    // A recorded genie gained between 4 % and 5 % of what its character did.
    private const double ExperiencePart = 0.045;

    private const int LevelPosition = 4;
    private const int AttributePointsPosition = 6;
    private const int AttributesPosition = 8;
    private const int VitalityPosition = 12;
    private const int EnergyPosition = 14;
    private const int AffinityPosition = 16;
    private const int AffinitiesPosition = 18;
    private const int LevelsForAffinity = 5;

    public static int GetShare(int experience) => Math.Max(1, (int)(experience * ExperiencePart));

    public static int GetExperience(byte[] data) => BinaryPrimitives.ReadInt32LittleEndian(data);

    public static int GetLevel(byte[] data) => BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(LevelPosition));

    /// <summary>The rule matches two recorded genies.</summary>
    /// <param name="info">Has the attributes that it started with, and the data has the ones added later.</param>
    public static GenieEnergy GetEnergy(ItemInfo info, byte[] data)
    {
        // TODO: what the genie wears may also add to them.
        int vitality = info.GenieVitality + BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(VitalityPosition));
        int energy = info.GenieEnergy + BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(EnergyPosition));
        return new GenieEnergy(info.Id, 100 + vitality, 100 + 2 * energy);
    }

    /// <param name="points">For strength, dexterity, vitality and energy.</param>
    /// <returns>False when it does not have that many points.</returns>
    public static bool TryAddAttributes(byte[] data, ushort[] points) => TrySpend(data, AttributePointsPosition, AttributesPosition, points);

    /// <param name="points">For each of the five elements.</param>
    public static bool TryAddAffinities(byte[] data, ushort[] points) => TrySpend(data, AffinityPosition, AffinitiesPosition, points);

    private static bool TrySpend(byte[] data, int pointsPosition, int position, ushort[] points)
    {
        int available = BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(pointsPosition)), total = points.Sum(p => p);
        if (total == 0 || total > available)
            return false;
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(pointsPosition), (short)(available - total));
        for (int i = 0; i < points.Length; i++)
        {
            Span<byte> place = data.AsSpan(position + 2 * i);
            BinaryPrimitives.WriteInt16LittleEndian(place, (short)(BinaryPrimitives.ReadInt16LittleEndian(place) + points[i]));
        }
        return true;
    }

    /// <param name="factor">Compares what the genie needs with what a character does.</param>
    /// <returns>The points for attributes and the affinity that it gained. Both are 0 when it stays in the same level.</returns>
    public static (int Attributes, int Affinity) AddExperience(byte[] data, int amount, float factor, CharacterRules rules)
    {
        int level = GetLevel(data), attributes = 0, affinity = 0;
        long total = (long)GetExperience(data) + amount;
        while (rules.GetExperience(level) is int needed && (int)(needed * factor) is > 0 and int next && total >= next)
        {
            total -= next;
            level++;
            attributes++;
            // TODO: how much it is depends on the genie. This is what was recorded, once.
            if (level % LevelsForAffinity == 0)
                affinity++;
        }
        BinaryPrimitives.WriteInt32LittleEndian(data, (int)Math.Min(total, int.MaxValue));
        BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(LevelPosition), (short)level);
        Add(AttributePointsPosition, attributes);
        Add(AffinityPosition, affinity);
        return (attributes, affinity);

        void Add(int position, int points)
        {
            Span<byte> place = data.AsSpan(position);
            BinaryPrimitives.WriteInt16LittleEndian(place, (short)(BinaryPrimitives.ReadInt16LittleEndian(place) + points));
        }
    }
}

/// <param name="Recovery">Every second, in hundredths.</param>
public sealed record GenieEnergy(int Template, int Maximum, int Recovery);
