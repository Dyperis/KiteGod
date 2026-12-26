using System;
using System.Collections.Generic;

namespace KiteGod.Core;

/// <summary>
/// A* on the tile grid: 8 directions, no corner cutting, rivers cost double.
/// It checks the mover's whole footprint, so a big box won't be sent through a
/// gap it can't fit.
/// </summary>
public static class Pathfinder
{
    private static readonly double Sqrt2 = Math.Sqrt(2);
    private static readonly int[] RowSteps = { -1, -1, -1, 0, 0, 1, 1, 1 };
    private static readonly int[] ColSteps = { -1, 0, 1, -1, 1, -1, 0, 1 };

    public static double TileCost(TileType tile)
    {
        return tile switch
        {
            TileType.Ground or TileType.Bush => 1,
            TileType.River => 2,
            _ => double.PositiveInfinity
        };
    }

    /// <summary>Tile route for a one-tile mover, start and goal included. Empty if unreachable.</summary>
    public static List<(int Row, int Col)> FindPath(GameMap map, int startRow, int startCol,
        int goalRow, int goalCol)
    {
        return FindTilePath(map, startRow, startCol, goalRow, goalCol, 1, 1);
    }

    /// <summary>
    /// Pixel route for a box, from its current center to the exact goal point.
    /// Empty if the goal can't be reached or the box doesn't fit there.
    /// </summary>
    public static List<Point> FindPath(GameMap map, Hitbox actor, double goalX, double goalY)
    {
        List<Point> points = new();
        Hitbox goal = new(goalX, goalY, actor.Width, actor.Height);
        if (!FitsOnMap(map, actor) || !FitsOnMap(map, goal))
        {
            return points;
        }

        const int size = GameMap.TileSize;
        int rowsTall = (int)Math.Ceiling(actor.Height / size);
        int colsWide = (int)Math.Ceiling(actor.Width / size);
        List<(int Row, int Col)> tiles = FindTilePath(map,
            NearestAnchor(actor.CenterY, rowsTall), NearestAnchor(actor.CenterX, colsWide),
            NearestAnchor(goalY, rowsTall), NearestAnchor(goalX, colsWide),
            rowsTall, colsWide);
        if (tiles.Count == 0)
        {
            return points;
        }

        points.Add(new Point(actor.CenterX, actor.CenterY));
        if (tiles.Count > 1 || !ClearBetweenBoxes(map, actor, goal))
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                AddWaypoint(points, new Point(
                    (tiles[i].Col + colsWide / 2.0) * size,
                    (tiles[i].Row + rowsTall / 2.0) * size));
            }
        }
        AddWaypoint(points, new Point(goalX, goalY));
        return points;
    }

    // Nearest top/left tile of the footprint for a box centered here. Halves
    // round up (Math.Round would round them to even).
    private static int NearestAnchor(double center, int span)
    {
        return (int)Math.Floor(center / GameMap.TileSize - span / 2.0 + 0.5);
    }

    private static void AddWaypoint(List<Point> points, Point next)
    {
        if (points[points.Count - 1] != next)
        {
            points.Add(next);
        }
    }

    private static bool FitsOnMap(GameMap map, Hitbox box)
    {
        return box.Left >= 0 && box.Top >= 0 && box.Right <= map.Width && box.Bottom <= map.Height
            && ClearBetweenBoxes(map, box, box);
    }

    // True when the rectangle around both boxes has no wall, so the straight
    // line between them is safe.
    private static bool ClearBetweenBoxes(GameMap map, Hitbox a, Hitbox b)
    {
        const int size = GameMap.TileSize;
        return ClearTiles(map,
            Math.Min(a.FirstRow(size), b.FirstRow(size)),
            Math.Min(a.FirstCol(size), b.FirstCol(size)),
            Math.Max(a.LastRow(size), b.LastRow(size)),
            Math.Max(a.LastCol(size), b.LastCol(size)));
    }

    private static bool ClearTiles(GameMap map, int top, int left, int bottom, int right)
    {
        if (!map.InBounds(top, left) || !map.InBounds(bottom, right))
        {
            return false;
        }
        for (int r = top; r <= bottom; r++)
        {
            for (int c = left; c <= right; c++)
            {
                if (map.GetTile(r, c) == TileType.Wall)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static bool CanStandAt(GameMap map, int row, int col, int rowsTall, int colsWide)
    {
        return ClearTiles(map, row, col, row + rowsTall - 1, col + colsWide - 1);
    }

    // Each search node is the top-left tile of the mover's footprint.
    private static List<(int Row, int Col)> FindTilePath(GameMap map, int startRow, int startCol,
        int goalRow, int goalCol, int rowsTall, int colsWide)
    {
        List<(int Row, int Col)> path = new();
        if (!CanStandAt(map, startRow, startCol, rowsTall, colsWide)
            || !CanStandAt(map, goalRow, goalCol, rowsTall, colsWide))
        {
            return path;
        }

        double[,] cost = new double[map.Rows, map.Cols];
        for (int r = 0; r < map.Rows; r++)
        {
            for (int c = 0; c < map.Cols; c++)
            {
                cost[r, c] = double.PositiveInfinity;
            }
        }
        bool[,] closed = new bool[map.Rows, map.Cols];
        (int Row, int Col)[,] cameFrom = new (int, int)[map.Rows, map.Cols];
        NodeHeap open = new();

        cost[startRow, startCol] = 0;
        open.Push(new Node(startRow, startCol, 0, Heuristic(startRow, startCol, goalRow, goalCol)));
        while (open.Count > 0)
        {
            Node current = open.Pop();
            if (closed[current.Row, current.Col])
            {
                continue;
            }
            closed[current.Row, current.Col] = true;
            if (current.Row == goalRow && current.Col == goalCol)
            {
                break;
            }
            for (int d = 0; d < RowSteps.Length; d++)
            {
                int row = current.Row + RowSteps[d];
                int col = current.Col + ColSteps[d];
                if (!CanStandAt(map, row, col, rowsTall, colsWide) || closed[row, col])
                {
                    continue;
                }
                // A diagonal step needs both side tiles open, so corners aren't cut.
                bool diagonal = RowSteps[d] != 0 && ColSteps[d] != 0;
                if (diagonal && (!CanStandAt(map, current.Row, col, rowsTall, colsWide)
                    || !CanStandAt(map, row, current.Col, rowsTall, colsWide)))
                {
                    continue;
                }
                // Terrain cost comes from the tile under the footprint's center.
                TileType terrain = map.GetTile(row + rowsTall / 2, col + colsWide / 2);
                double newCost = current.Cost
                    + (diagonal ? Sqrt2 : 1) * TileCost(terrain);
                if (newCost < cost[row, col])
                {
                    cost[row, col] = newCost;
                    cameFrom[row, col] = (current.Row, current.Col);
                    open.Push(new Node(row, col, newCost,
                        newCost + Heuristic(row, col, goalRow, goalCol)));
                }
            }
        }
        if (double.IsInfinity(cost[goalRow, goalCol]))
        {
            return path;
        }

        (int Row, int Col) step = (goalRow, goalCol);
        while (step != (startRow, startCol))
        {
            path.Add(step);
            step = cameFrom[step.Row, step.Col];
        }
        path.Add(step);
        path.Reverse();
        return path;
    }

    // Octile distance: the exact cost on open ground.
    private static double Heuristic(int row, int col, int goalRow, int goalCol)
    {
        double dRow = Math.Abs(row - goalRow);
        double dCol = Math.Abs(col - goalCol);
        return dRow + dCol + (Sqrt2 - 2) * Math.Min(dRow, dCol);
    }

    private readonly record struct Node(int Row, int Col, double Cost, double Score);

    // A binary min-heap with the same tie order as Java's PriorityQueue. .NET's
    // PriorityQueue breaks ties differently, which would send movers along
    // different equal-length routes than the original game.
    private sealed class NodeHeap
    {
        private readonly List<Node> _items = new();

        public int Count => _items.Count;

        public void Push(Node node)
        {
            _items.Add(node);
            int i = _items.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (node.Score >= _items[parent].Score)
                {
                    break;
                }
                _items[i] = _items[parent];
                i = parent;
            }
            _items[i] = node;
        }

        public Node Pop()
        {
            Node top = _items[0];
            int count = _items.Count - 1;
            Node last = _items[count];
            _items.RemoveAt(count);
            if (count == 0)
            {
                return top;
            }
            int i = 0;
            while (i < count / 2)
            {
                int child = 2 * i + 1;
                if (child + 1 < count && _items[child].Score > _items[child + 1].Score)
                {
                    child++;
                }
                if (last.Score <= _items[child].Score)
                {
                    break;
                }
                _items[i] = _items[child];
                i = child;
            }
            _items[i] = last;
            return top;
        }
    }
}
