using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Finds free spots around a spawn point. It floods outward over walkable cells only, so it never picks a spot
    /// behind a wall, and it keeps a minimum gap to other spots and to units already standing there.
    /// </summary>
    public sealed class SpawnPlacer
    {
        private const int _maxVisitedCells = 6000;

        private static readonly Collider2D[] _overlaps = new Collider2D[4];

        private readonly NavigationGrid _grid;
        private readonly int[] _visitStamp;
        private readonly Queue<int> _frontier = new Queue<int>(512);
        private readonly LayerMask _occupantLayers;
        private int _generation;

        public SpawnPlacer(NavigationGrid grid, LayerMask occupantLayers)
        {
            _grid = grid;
            _occupantLayers = occupantLayers;
            _visitStamp = new int[grid.CellCount];
        }

        /// <summary>
        /// Finds the free spot closest to the origin, by walking distance, for a unit of the given radius.
        /// </summary>
        public bool TryFindSpot(Vector2 origin, float radius, float gap, IReadOnlyList<SpawnReservation> reserved, out Vector2 spot)
        {
            spot = origin;
            int clearance = _grid.RequiredClearance(radius);

            if (!_grid.TryFindNearestWalkable(origin, clearance, 24, out Vector2Int startCell))
                return false;

            _generation++;
            _frontier.Clear();
            int start = _grid.Index(startCell.x, startCell.y);
            _visitStamp[start] = _generation;
            _frontier.Enqueue(start);
            int visited = 0;

            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(_occupantLayers);

            while (_frontier.Count > 0 && visited++ < _maxVisitedCells)
            {
                Vector2Int cell = _grid.CellOf(_frontier.Dequeue());
                Vector2 candidate = _grid.CellToWorld(cell);

                if (IsFarFromReserved(candidate, radius, gap, reserved) && Physics2D.OverlapCircle(candidate, radius, filter, _overlaps) == 0)
                {
                    spot = candidate;
                    return true;
                }

                EnqueueNeighbors(cell, clearance);
            }

            return false;
        }

        private void EnqueueNeighbors(Vector2Int cell, int clearance)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = cell.x + dx;
                    int y = cell.y + dy;

                    if ((dx == 0 && dy == 0) || !_grid.IsWalkable(x, y, clearance))
                        continue;

                    int index = _grid.Index(x, y);

                    if (_visitStamp[index] == _generation)
                        continue;

                    _visitStamp[index] = _generation;
                    _frontier.Enqueue(index);
                }
            }
        }

        private static bool IsFarFromReserved(Vector2 candidate, float radius, float gap, IReadOnlyList<SpawnReservation> reserved)
        {
            if (reserved == null)
                return true;

            for (int i = 0; i < reserved.Count; i++)
            {
                float minimum = radius + reserved[i].Radius + gap;

                if ((reserved[i].Position - candidate).sqrMagnitude < minimum * minimum)
                    return false;
            }

            return true;
        }
    }
}
