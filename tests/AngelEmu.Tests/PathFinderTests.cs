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
using AngelEmu.Network;
using AngelEmu.Protocol;

namespace AngelEmu.Tests;

public class PathFinderTests
{
    [Fact]
    public void GoesStraightWhenNothingIsInTheWay()
    {
        Drawing drawing = new(
            "S...",
            "..#.",
            "...E");
        Position end = drawing.Find('E');
        Assert.Equal([end], new PathFinder(drawing).FindWay(drawing.Find('S') with { Z = 0.1f }, end with { Z = 0.2f }, drawing.Find('S') with { Z = 0.1f }).Select(p => p with { Z = end.Z }));
        Assert.Equal([new Position(500, 3, 500)], new PathFinder(drawing).FindWay(new Position(400, 0, 400), new Position(500, 3, 500), new Position(400, 0, 400)));
    }

    [Fact]
    public void GoesAroundObstacles()
    {
        // The two squares that only touch by a corner do not let anyone pass.
        Drawing drawing = new(
            "#############",
            "#...#...#...#",
            "#.S.#.#.#.E.#",
            "#...#.#.#...#",
            "#...#.#..#..#",
            "#.....#.....#",
            "#############");
        PathFinder finder = new(drawing);
        Position start = drawing.Find('S'), end = drawing.Find('E');
        List<Position> way = finder.FindWay(start, end, start);

        Assert.Equal(end, way[^1]);
        Assert.InRange(way.Count, 4, 8);
        Assert.InRange(CheckWay(finder, start, way), 16, 22);
        CheckWay(finder, end, finder.FindWay(end, start, end));
    }

    [Fact]
    public void GoesToTheClosestPlaceWhenThereIsNoWay()
    {
        Drawing drawing = new(
            "########",
            "#...#..#",
            "#S..#E.#",
            "#...#..#",
            "########");
        PathFinder finder = new(drawing);
        Position start = drawing.Find('S');
        List<Position> way = finder.FindWay(start, drawing.Find('E'), start);
        Assert.Equal(1.5f, way[^1].DistanceTo(drawing.Find('E')) - 0.5f);
        CheckWay(finder, start, way);

        // It already is there.
        Assert.Empty(finder.FindWay(way[^1], drawing.Find('E'), way[^1]));
    }

    [Fact]
    public void AlwaysArrivesWhenFollowedStepByStep()
    {
        // The end is in a wall, and the closest free square to it is in another room.
        Drawing drawing = new(
            "###################",
            "#.................#",
            "#.###############.#",
            "#.#.............#.#",
            "#.#.###########.#.#",
            "#.#.#....S....#.#.#",
            "#.#.#.#########.#.#",
            "#.#.#.............#",
            "#.#.#############.#",
            "#.#...............#",
            "#.####E############",
            "#.................#",
            "###################");
        PathFinder finder = new(drawing);
        Position place = drawing.Find('S'), end = new(6.5f, 0, 8.4f);
        int steps = 0;
        while (place.DistanceTo(end) > 0.1f)
        {
            Assert.True(++steps < 60);
            List<Position> way = finder.FindWay(place, end, end);
            Position next = way.Count > 0 ? way[0] : end;
            float part = Math.Min(1, 2 / place.DistanceTo(next));
            place = new Position(float.Lerp(place.X, next.X, part), 0, float.Lerp(place.Z, next.Z, part));
        }
    }

    [Fact]
    public void LeavesAndReachesUnknownPlaces()
    {
        Drawing drawing = new(
            "##########",
            "####..####",
            "###...#..#",
            "#...#.#..#",
            "#...#...B#",
            "##########");
        PathFinder finder = new(drawing);
        Position end = drawing.Find('B');

        // Straight to the closest free square, and then the way from there.
        Position wall = new(4.5f, 0, 4.5f);
        List<Position> way = finder.FindWay(wall, end, wall);
        Assert.True(finder.IsFree(way[0], way[0]));
        Assert.True(wall.DistanceTo(way[0]) < 1.5f);
        Assert.Equal(end, way[^1]);
        CheckWay(finder, way[0], way.Skip(1));

        // The last one is the closest free square.
        way = finder.FindWay(end, wall, end);
        Assert.True(way[^1].DistanceTo(wall) < 1.5f);
        CheckWay(finder, end, way);

        // Straight when both are in the same unknown place, and when the way from there is not known.
        Position inside = new(6.5f, 0, 5.5f), other = new(8.5f, 0, 5.5f);
        Assert.Equal([other], finder.FindWay(inside, other, inside));
        Assert.Equal([end], finder.FindWay(new Position(1.2f, 0, 0.2f), end, new Position(1.2f, 0, 0.2f)));
        Drawing unknown = new([.. Enumerable.Repeat(new string('#', 100), 100)]);
        Assert.Equal([new Position(120, 0, 50)], new PathFinder(unknown).FindWay(new Position(50, 0, 50), new Position(120, 0, 50), new Position(50, 0, 50)));
    }

    /// <returns>The length.</returns>
    private static float CheckWay(PathFinder finder, Position start, IEnumerable<Position> way)
    {
        float length = 0;
        foreach (Position place in way)
        {
            Assert.True(finder.IsFree(start, place), $"From {start} to {place}");
            length += start.DistanceTo(place);
            start = place;
        }
        return length;
    }

    /// <summary>A terrain with 1 m for each letter, where # is an obstacle and everything around is free.</summary>
    private sealed class Drawing(params string[] rows) : ITerrain
    {
        public Position Find(char letter)
        {
            int row = Array.FindIndex(rows, r => r.Contains(letter));
            return new Position(rows[row].IndexOf(letter) + 0.5f, 0, row + 0.5f);
        }

        public float? FindHeight(float x, float z, float highest) => 0;
        public bool IsFree(int x, int z) => x < 0 || z < 0 || z >= rows.Length || x >= rows[z].Length || rows[z][x] != '#';
    }
}
