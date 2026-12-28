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

namespace AngelEmu.Network;

/// <summary>Finds how to go around the obstacles of a terrain. It can only be used by one thread at a time.</summary>
public sealed class PathFinder(ITerrain terrain)
{
    // Of the area where it looks.
    private const int Side = 128;

    // How far the free squares may be from a place that the terrain does not know.
    private const int MaxUnknown = 20;

    private static readonly float Diagonal = MathF.Sqrt(2);

    // Null until it looks at the square.
    private readonly bool?[] _free = new bool?[Side * Side];
    private readonly float[] _costs = new float[Side * Side];
    private readonly int[] _previous = new int[Side * Side];
    private readonly PriorityQueue<int, float> _next = new();

    /// <param name="center">
    /// Of the area where it looks. It has to be the same until the end: when it follows who walks, a
    /// way may leave the area after some steps, and they would come and go forever.
    /// </param>
    /// <returns>
    /// Where to turn, until the end or the closest place that can be reached. The heights are the one
    /// of the end. It goes straight where the terrain does not know the places.
    /// </returns>
    public List<Position> FindWay(Position start, Position end, Position center)
    {
        if (IsFree(start, end))
            return [end];

        (int, int) from = FindSquare(start), to = FindSquare(end);
        bool startsFree = terrain.IsFree(from.Item1, from.Item2), endsFree = terrain.IsFree(to.Item1, to.Item2);
        if (!startsFree)
        {
            if (FindFree(from) is not (int, int) exit)
                return [end];
            from = exit;
        }
        if (!endsFree)
            to = FindFree(to) ?? to;

        Position first = FindMiddle(from, end.Height), last = FindMiddle(to, end.Height);
        if (!startsFree && !endsFree && start.DistanceTo(end) <= start.DistanceTo(first) + last.DistanceTo(end))
            return [end];

        List<(int, int)> squares = Search(from, to, end, FindSquare(center));
        bool arrives = squares.Count > 0 && squares[^1] == to;
        if (squares.Count == 0 || (!startsFree && !arrives))
            return [end];

        List<Position> places = [.. squares.Select(s => FindMiddle(s, end.Height))];
        if (arrives && endsFree)
            places[^1] = end;

        // Each time, to the farthest one that it can go straight to.
        List<Position> way = [];
        Position place = start;
        int next = 1;
        if (!startsFree)
        {
            place = places[0];
            way.Add(place);
        }
        while (next < places.Count)
        {
            while (next + 1 < places.Count && IsFree(place, places[next + 1]))
                next++;
            place = places[next++];
            way.Add(place);
        }
        return way;
    }

    /// <summary>Whether nothing is in the straight line between two places.</summary>
    public bool IsFree(Position from, Position to)
    {
        (int x, int z) = FindSquare(from);
        (int lastX, int lastZ) = FindSquare(to);
        float width = to.X - from.X, depth = to.Z - from.Z;
        int stepX = Math.Sign(width), stepZ = Math.Sign(depth);

        // The parts of the line where it goes to the next column and row.
        float nextX = stepX == 0 ? float.PositiveInfinity : ((stepX > 0 ? x + 1 : x) - from.X) / width;
        float nextZ = stepZ == 0 ? float.PositiveInfinity : ((stepZ > 0 ? z + 1 : z) - from.Z) / depth;
        while (terrain.IsFree(x, z))
        {
            if (x == lastX && z == lastZ)
                return true;
            if (z == lastZ || (x != lastX && nextX < nextZ))
            {
                x += stepX;
                nextX += stepX / width;
            }
            else
            {
                z += stepZ;
                nextZ += stepZ / depth;
            }
        }
        return false;
    }

    /// <summary>The A* algorithm.</summary>
    /// <returns>The squares from the start to the goal, or to the closest one to the end that can be reached. None outside of the area.</returns>
    private List<(int X, int Z)> Search((int X, int Z) start, (int X, int Z) goal, Position end, (int X, int Z) center)
    {
        int west = center.X - Side / 2, south = center.Z - Side / 2;
        if (start.X < west || start.X >= west + Side || start.Z < south || start.Z >= south + Side)
            return [];
        Array.Clear(_free);
        Array.Fill(_costs, float.PositiveInfinity);
        _next.Clear();

        int first = (start.Z - south) * Side + start.X - west, closest = first;
        float closestDistance = float.PositiveInfinity;
        _costs[first] = 0;
        _previous[first] = first;
        _next.Enqueue(first, Measure(first));
        while (_next.TryDequeue(out int square, out float total))
        {
            float left = Measure(square);
            if (total > _costs[square] + left)
                continue; // A shorter way there was found later.
            if (left == 0)
            {
                closest = square;
                break;
            }
            int column = square % Side, row = square / Side;
            float distance = FindMiddle((west + column, south + row), 0).DistanceTo(end);
            if (distance < closestDistance)
                (closest, closestDistance) = (square, distance);

            for (int z = Math.Max(0, row - 1); z <= Math.Min(Side - 1, row + 1); z++)
            {
                for (int x = Math.Max(0, column - 1); x <= Math.Min(Side - 1, column + 1); x++)
                {
                    // It does not pass between two corners, nor through one.
                    if (!Look(x, z) || !Look(x, row) || !Look(column, z))
                        continue;
                    float cost = _costs[square] + (x != column && z != row ? Diagonal : 1);
                    if (cost >= _costs[z * Side + x])
                        continue;
                    _costs[z * Side + x] = cost;
                    _previous[z * Side + x] = square;
                    _next.Enqueue(z * Side + x, cost + Measure(z * Side + x));
                }
            }
        }

        List<(int, int)> squares = [];
        for (int square = closest; ; square = _previous[square])
        {
            squares.Add((west + square % Side, south + square / Side));
            if (square == first)
                break;
        }
        squares.Reverse();
        return squares;

        bool Look(int column, int row) => _free[row * Side + column] ??= terrain.IsFree(west + column, south + row);

        float Measure(int square)
        {
            float x = west + square % Side - goal.X, z = south + square / Side - goal.Z;
            return MathF.Sqrt(x * x + z * z);
        }
    }

    /// <returns>The closest free square, or null when it is too far.</returns>
    private (int, int)? FindFree((int X, int Z) square)
    {
        (int, int)? closest = null;
        int least = MaxUnknown * MaxUnknown + 1;
        for (int z = -MaxUnknown; z <= MaxUnknown; z++)
        {
            for (int x = -MaxUnknown; x <= MaxUnknown; x++)
            {
                if (x * x + z * z < least && terrain.IsFree(square.X + x, square.Z + z))
                {
                    least = x * x + z * z;
                    closest = (square.X + x, square.Z + z);
                }
            }
        }
        return closest;
    }

    private static (int X, int Z) FindSquare(Position position) => ((int)MathF.Floor(position.X), (int)MathF.Floor(position.Z));

    private static Position FindMiddle((int X, int Z) square, float height) => new(square.X + 0.5f, height, square.Z + 0.5f);
}
