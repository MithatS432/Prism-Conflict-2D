using PrismConflict.Navigation;
using PrismConflict.Zones;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Picks random standing spots inside a capture zone that a unit of a given size can reach.
    /// </summary>
    public static class ZonePointSampler
    {
        private const int _attempts = 12;

        public static Vector2 Sample(CaptureZone zone, float radius)
        {
            Collider2D area = zone.Area;
            Bounds bounds = area.bounds;
            NavigationGrid grid = NavigationGrid.Active;
            int clearance = grid != null ? grid.RequiredClearance(radius) : 1;

            for (int attempt = 0; attempt < _attempts; attempt++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(bounds.min.x + radius, bounds.max.x - radius),
                    Random.Range(bounds.min.y + radius, bounds.max.y - radius));

                if (!area.OverlapPoint(candidate))
                    continue;

                if (grid == null)
                    return candidate;

                Vector2Int cell = grid.WorldToCell(candidate);

                if (grid.IsWalkable(cell, clearance))
                    return candidate;
            }

            Vector2 center = bounds.center;

            if (grid != null && grid.TryFindNearestWalkable(center, clearance, 16, out Vector2Int nearest))
                return grid.CellToWorld(nearest);

            return center;
        }
    }
}
