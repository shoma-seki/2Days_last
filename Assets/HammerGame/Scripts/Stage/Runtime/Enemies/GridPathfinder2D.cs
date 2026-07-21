using System;
using System.Collections.Generic;
using UnityEngine;

namespace HammerGame.Stage.Enemies
{
    public static class GridPathfinder2D
    {
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down,
            new Vector2Int(1, 1), new Vector2Int(1, -1),
            new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        public static List<Vector2> FindPath(
            Vector2 start,
            Vector2 destination,
            float cellSize,
            int maxVisitedNodes,
            Func<Vector2, bool> isBlocked)
        {
            var safeCellSize = Mathf.Max(0.1f, cellSize);
            var startCell = WorldToCell(start, safeCellSize);
            var goalCell = WorldToCell(destination, safeCellSize);
            var open = new List<Vector2Int> { startCell };
            var closed = new HashSet<Vector2Int>();
            var parents = new Dictionary<Vector2Int, Vector2Int>();
            var costs = new Dictionary<Vector2Int, float> { [startCell] = 0f };
            var visited = 0;

            while (open.Count > 0 && visited++ < Mathf.Max(8, maxVisitedNodes))
            {
                var currentIndex = FindLowestScore(open, costs, goalCell);
                var current = open[currentIndex];
                open.RemoveAt(currentIndex);

                if (current == goalCell)
                {
                    return BuildPath(current, startCell, destination, parents, safeCellSize);
                }

                closed.Add(current);
                foreach (var direction in Directions)
                {
                    var next = current + direction;
                    if (closed.Contains(next))
                    {
                        continue;
                    }

                    var nextWorld = CellToWorld(next, safeCellSize);
                    if (next != goalCell && isBlocked != null && isBlocked(nextWorld))
                    {
                        continue;
                    }

                    if (direction.x != 0 && direction.y != 0 &&
                        IsCornerCutBlocked(current, direction, safeCellSize, isBlocked))
                    {
                        continue;
                    }

                    var tentativeCost = costs[current] + (direction.x != 0 && direction.y != 0 ? 1.414214f : 1f);
                    if (costs.TryGetValue(next, out var knownCost) && tentativeCost >= knownCost)
                    {
                        continue;
                    }

                    parents[next] = current;
                    costs[next] = tentativeCost;
                    if (!open.Contains(next))
                    {
                        open.Add(next);
                    }
                }
            }

            return new List<Vector2>();
        }

        private static bool IsCornerCutBlocked(
            Vector2Int current,
            Vector2Int diagonal,
            float cellSize,
            Func<Vector2, bool> isBlocked)
        {
            if (isBlocked == null)
            {
                return false;
            }

            var horizontal = CellToWorld(current + new Vector2Int(diagonal.x, 0), cellSize);
            var vertical = CellToWorld(current + new Vector2Int(0, diagonal.y), cellSize);
            return isBlocked(horizontal) || isBlocked(vertical);
        }

        private static int FindLowestScore(List<Vector2Int> open, Dictionary<Vector2Int, float> costs, Vector2Int goal)
        {
            var bestIndex = 0;
            var bestScore = float.PositiveInfinity;
            for (var i = 0; i < open.Count; i++)
            {
                var cell = open[i];
                var score = costs[cell] + Vector2Int.Distance(cell, goal);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static List<Vector2> BuildPath(
            Vector2Int current,
            Vector2Int start,
            Vector2 destination,
            Dictionary<Vector2Int, Vector2Int> parents,
            float cellSize)
        {
            var path = new List<Vector2> { destination };
            while (current != start && parents.TryGetValue(current, out var parent))
            {
                if (current != WorldToCell(destination, cellSize))
                {
                    path.Add(CellToWorld(current, cellSize));
                }

                current = parent;
            }

            path.Reverse();
            return path;
        }

        private static Vector2Int WorldToCell(Vector2 point, float cellSize)
        {
            return new Vector2Int(Mathf.RoundToInt(point.x / cellSize), Mathf.RoundToInt(point.y / cellSize));
        }

        private static Vector2 CellToWorld(Vector2Int cell, float cellSize)
        {
            return new Vector2(cell.x * cellSize, cell.y * cellSize);
        }
    }
}
