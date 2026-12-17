using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Navigation
{
    public enum PathStatus
    {
        Complete = 0,
        Partial = 1,
        Failed = 2
    }

    /// <summary>
    /// A* over the navigation grid with 8 directions, octile distance and no corner cutting.
    /// Arrays are reused between searches through a generation stamp, so a search allocates nothing.
    /// When the node budget runs out or the goal cannot be reached, the path leads to the closest cell found.
    /// The final cell path is shortened by keeping only the corners that a straight line cannot skip.
    /// </summary>
    public sealed class GridPathfinder
    {
        private const float _straightCost = 1f;
        private const float _diagonalCost = 1.41421356f;
        private const int _startSearchRadius = 8;
        private const int _goalSearchRadius = 16;
        private const int _initialHeapCapacity = 16384;

        private static readonly int[] _offsetX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        private static readonly int[] _offsetY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        private readonly NavigationGrid _grid;
        private readonly float[] _costSoFar;
        private readonly int[] _cameFrom;
        private readonly int[] _openStamp;
        private readonly int[] _closedStamp;
        private readonly BinaryHeap _open;
        private readonly List<int> _cellPath = new List<int>(256);
        private int _generation;

        /// <summary>
        /// Cells the last search expanded, so callers can spread work over frames.
        /// </summary>
        public int LastExpandedCount { get; private set; }

        public GridPathfinder(NavigationGrid grid)
        {
            _grid = grid;
            int cellCount = grid.CellCount;
            _costSoFar = new float[cellCount];
            _cameFrom = new int[cellCount];
            _openStamp = new int[cellCount];
            _closedStamp = new int[cellCount];
            _open = new BinaryHeap(_initialHeapCapacity);
        }

        /// <summary>
        /// Fills the waypoints from start to goal for a unit that needs the given clearance.
        /// </summary>
        public PathStatus FindPath(Vector2 start, Vector2 goal, int clearance, int nodeBudget, List<Vector2> waypoints)
        {
            waypoints.Clear();
            LastExpandedCount = 0;

            if (!_grid.TryFindNearestWalkable(start, clearance, _startSearchRadius, out Vector2Int startCell)
                || !_grid.TryFindNearestWalkable(goal, clearance, _goalSearchRadius, out Vector2Int goalCell))
                return PathStatus.Failed;

            bool isGoalExact = _grid.WorldToCell(goal) == goalCell;
            Vector2 goalPoint = isGoalExact ? goal : _grid.CellToWorld(goalCell);

            if (_grid.IsClearLine(startCell, goalCell, clearance))
            {
                waypoints.Add(goalPoint);
                return PathStatus.Complete;
            }

            int reached = Search(_grid.Index(startCell.x, startCell.y), _grid.Index(goalCell.x, goalCell.y), goalCell, clearance, nodeBudget);
            bool isComplete = reached == _grid.Index(goalCell.x, goalCell.y);

            BuildCellPath(reached);
            Simplify(clearance, waypoints);

            if (isComplete)
                waypoints[waypoints.Count - 1] = goalPoint;

            return isComplete ? PathStatus.Complete : PathStatus.Partial;
        }

        /// <summary>
        /// O(n log n) for n expanded cells, at most the node budget; each expansion tests 8 neighbours. Allocates nothing once the heap has grown.
        /// </summary>
        private int Search(int start, int goal, Vector2Int goalCell, int clearance, int nodeBudget)
        {
            NextGeneration();
            _open.Clear();

            _costSoFar[start] = 0f;
            _cameFrom[start] = -1;
            _openStamp[start] = _generation;
            _open.Push(start, Heuristic(start, goalCell));

            int closest = start;
            float closestDistance = Heuristic(start, goalCell);
            int expanded = 0;

            while (_open.Count > 0 && expanded < nodeBudget)
            {
                int current = _open.Pop();

                if (_closedStamp[current] == _generation)
                    continue;

                _closedStamp[current] = _generation;
                expanded++;
                LastExpandedCount = expanded;

                if (current == goal)
                    return goal;

                float distance = Heuristic(current, goalCell);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = current;
                }

                ExpandNeighbors(current, goalCell, clearance);
            }

            return closest;
        }

        private void ExpandNeighbors(int current, Vector2Int goalCell, int clearance)
        {
            Vector2Int cell = _grid.CellOf(current);

            for (int direction = 0; direction < 8; direction++)
            {
                int x = cell.x + _offsetX[direction];
                int y = cell.y + _offsetY[direction];

                if (!_grid.IsWalkable(x, y, clearance))
                    continue;

                bool isDiagonal = direction >= 4;

                if (isDiagonal && (!_grid.IsWalkable(x, cell.y, clearance) || !_grid.IsWalkable(cell.x, y, clearance)))
                    continue;

                int neighbor = _grid.Index(x, y);

                if (_closedStamp[neighbor] == _generation)
                    continue;

                float cost = _costSoFar[current] + (isDiagonal ? _diagonalCost : _straightCost);

                if (_openStamp[neighbor] == _generation && cost >= _costSoFar[neighbor])
                    continue;

                _openStamp[neighbor] = _generation;
                _costSoFar[neighbor] = cost;
                _cameFrom[neighbor] = current;
                _open.Push(neighbor, cost + Heuristic(neighbor, goalCell) * 1.001f);
            }
        }

        private float Heuristic(int index, Vector2Int goalCell)
        {
            Vector2Int cell = _grid.CellOf(index);
            int deltaX = Mathf.Abs(cell.x - goalCell.x);
            int deltaY = Mathf.Abs(cell.y - goalCell.y);
            return _straightCost * (deltaX + deltaY) + (_diagonalCost - 2f * _straightCost) * Mathf.Min(deltaX, deltaY);
        }

        private void BuildCellPath(int end)
        {
            _cellPath.Clear();

            for (int index = end; index >= 0; index = _cameFrom[index])
                _cellPath.Add(index);

            _cellPath.Reverse();
        }

        /// <summary>
        /// Keeps only the corners a straight line cannot skip. O(c * l) for c cells on the path and l cells per line test.
        /// </summary>
        private void Simplify(int clearance, List<Vector2> waypoints)
        {
            int anchor = 0;
            int last = _cellPath.Count - 1;

            while (anchor < last)
            {
                int next = anchor + 1;

                while (next < last && _grid.IsClearLine(_grid.CellOf(_cellPath[anchor]), _grid.CellOf(_cellPath[next + 1]), clearance))
                    next++;

                waypoints.Add(_grid.CellToWorld(_grid.CellOf(_cellPath[next])));
                anchor = next;
            }

            if (waypoints.Count == 0)
                waypoints.Add(_grid.CellToWorld(_grid.CellOf(_cellPath[last])));
        }

        private void NextGeneration()
        {
            if (_generation < int.MaxValue)
            {
                _generation++;
                return;
            }

            System.Array.Clear(_openStamp, 0, _openStamp.Length);
            System.Array.Clear(_closedStamp, 0, _closedStamp.Length);
            _generation = 1;
        }
    }
}
