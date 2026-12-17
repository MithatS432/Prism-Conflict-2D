using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Walkability grid of the arena, baked from static obstacle colliders. Each cell also stores its clearance,
    /// the distance in cells to the nearest obstacle, so big units such as tanks only path where they fit.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-300)]
    public sealed class NavigationGrid : MonoBehaviour
    {
        private const int _maxClearance = 250;

        [Header("Area")]
        [Tooltip("World center of the navigable area.")]
        [SerializeField] private Vector2 _center = Vector2.zero;

        [Tooltip("World size of the navigable area. Everything outside counts as blocked.")]
        [SerializeField] private Vector2 _size = new Vector2(66f, 62f);

        [Tooltip("Size of one grid cell. Smaller cells follow obstacles more closely but cost more.")]
        [SerializeField, Min(0.1f)] private float _cellSize = 0.5f;

        [Header("Obstacles")]
        [Tooltip("Layers of static obstacles such as walls, trees and houses. Trigger colliders are ignored.")]
        [SerializeField] private LayerMask _obstacleLayers = 1;

        [Tooltip("Fraction of a cell tested for obstacles. Lower values let units squeeze closer to walls.")]
        [SerializeField, Range(0.1f, 1f)] private float _cellProbeScale = 0.9f;

        [Header("Debug")]
        [Tooltip("Draws blocked cells in the Scene view.")]
        [SerializeField] private bool _drawGizmos;

        private static readonly Collider2D[] _probeResults = new Collider2D[4];

        private byte[] _clearance;
        private Vector2 _origin;

        public static NavigationGrid Active { get; private set; }

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int CellCount => Width * Height;
        public float CellSize => _cellSize;
        public bool IsBaked => _clearance != null;

        private void Awake()
        {
            Active = this;
            Bake();
        }

        private void OnDestroy()
        {
            if (Active == this)
                Active = null;
        }

        /// <summary>
        /// Reads every obstacle collider into the grid and computes the clearance of each cell.
        /// </summary>
        public void Bake()
        {
            _origin = _center - _size * 0.5f;
            Width = Mathf.Max(1, Mathf.CeilToInt(_size.x / _cellSize));
            Height = Mathf.Max(1, Mathf.CeilToInt(_size.y / _cellSize));
            _clearance = new byte[CellCount];

            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(_obstacleLayers);
            Vector2 probeSize = Vector2.one * (_cellSize * _cellProbeScale);
            Queue<int> frontier = new Queue<int>(CellCount / 4);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int index = Index(x, y);
                    bool isBlocked = Physics2D.OverlapBox(CellToWorld(x, y), probeSize, 0f, filter, _probeResults) > 0;
                    _clearance[index] = isBlocked ? (byte)0 : byte.MaxValue;

                    if (isBlocked)
                        frontier.Enqueue(index);
                    else if (x == 0 || y == 0 || x == Width - 1 || y == Height - 1)
                    {
                        _clearance[index] = 1;
                        frontier.Enqueue(index);
                    }
                }
            }

            SpreadClearance(frontier);
        }

        public int Index(int x, int y) => y * Width + x;

        public Vector2Int CellOf(int index) => new Vector2Int(index % Width, index / Width);

        public bool IsInside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public Vector2 CellToWorld(int x, int y) => _origin + new Vector2((x + 0.5f) * _cellSize, (y + 0.5f) * _cellSize);

        public Vector2 CellToWorld(Vector2Int cell) => CellToWorld(cell.x, cell.y);

        public Vector2Int WorldToCell(Vector2 world)
        {
            Vector2 local = (world - _origin) / _cellSize;
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(local.x), 0, Width - 1), Mathf.Clamp(Mathf.FloorToInt(local.y), 0, Height - 1));
        }

        public int GetClearance(int x, int y) => IsInside(x, y) ? _clearance[Index(x, y)] : 0;

        public bool IsWalkable(int x, int y, int clearance) => IsInside(x, y) && _clearance[Index(x, y)] >= clearance;

        public bool IsWalkable(Vector2Int cell, int clearance) => IsWalkable(cell.x, cell.y, clearance);

        /// <summary>
        /// Clearance in cells that a unit of the given radius needs to fit.
        /// </summary>
        public int RequiredClearance(float radius) => Mathf.Clamp(Mathf.CeilToInt(radius / _cellSize + 0.5f), 1, _maxClearance);

        /// <summary>
        /// Finds the walkable cell closest to a world point by searching square rings around it.
        /// O(r^2) cell tests for a search radius of r cells (at most 16); allocates nothing.
        /// </summary>
        public bool TryFindNearestWalkable(Vector2 world, int clearance, int maxRadius, out Vector2Int result)
        {
            Vector2Int center = WorldToCell(world);
            result = center;

            if (IsWalkable(center, clearance))
                return true;

            for (int radius = 1; radius <= maxRadius; radius++)
            {
                float bestDistance = float.MaxValue;
                bool found = false;

                for (int dy = -radius; dy <= radius; dy++)
                {
                    int step = dy == -radius || dy == radius ? 1 : radius * 2;

                    for (int dx = -radius; dx <= radius; dx += step)
                    {
                        int x = center.x + dx;
                        int y = center.y + dy;

                        if (!IsWalkable(x, y, clearance))
                            continue;

                        float distance = (CellToWorld(x, y) - world).sqrMagnitude;

                        if (distance >= bestDistance)
                            continue;

                        bestDistance = distance;
                        result = new Vector2Int(x, y);
                        found = true;
                    }
                }

                if (found)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Whether a unit with the given clearance can walk straight from one cell to another.
        /// Walks every cell the line touches, including both cells at a diagonal corner. O(l) for l cells on the line; allocates nothing.
        /// </summary>
        public bool IsClearLine(Vector2Int from, Vector2Int to, int clearance)
        {
            if (from == to)
                return IsWalkable(from, clearance);

            int x = from.x;
            int y = from.y;
            int deltaX = Mathf.Abs(to.x - from.x);
            int deltaY = Mathf.Abs(to.y - from.y);
            int stepX = to.x > from.x ? 1 : -1;
            int stepY = to.y > from.y ? 1 : -1;
            int error = deltaX - deltaY;
            deltaX *= 2;
            deltaY *= 2;

            for (int remaining = (deltaX + deltaY) / 2; remaining >= 0; remaining--)
            {
                if (!IsWalkable(x, y, clearance))
                    return false;

                if (error > 0)
                {
                    x += stepX;
                    error -= deltaY;
                }
                else if (error < 0)
                {
                    y += stepY;
                    error += deltaX;
                }
                else
                {
                    if (!IsWalkable(x + stepX, y, clearance) || !IsWalkable(x, y + stepY, clearance))
                        return false;

                    x += stepX;
                    y += stepY;
                    error += deltaX - deltaY;
                    remaining--;
                }
            }

            return true;
        }

        public bool IsClearLine(Vector2 from, Vector2 to, int clearance) => IsClearLine(WorldToCell(from), WorldToCell(to), clearance);

        private void SpreadClearance(Queue<int> frontier)
        {
            while (frontier.Count > 0)
            {
                int index = frontier.Dequeue();
                int nextClearance = Mathf.Min(_clearance[index] + 1, _maxClearance);
                Vector2Int cell = CellOf(index);

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = cell.x + dx;
                        int y = cell.y + dy;

                        if ((dx == 0 && dy == 0) || !IsInside(x, y))
                            continue;

                        int neighbor = Index(x, y);

                        if (_clearance[neighbor] <= nextClearance)
                            continue;

                        _clearance[neighbor] = (byte)nextClearance;
                        frontier.Enqueue(neighbor);
                    }
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(_center, _size);

            if (!_drawGizmos || _clearance == null)
                return;

            Vector3 cellSize = Vector3.one * (_cellSize * 0.9f);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int clearance = _clearance[Index(x, y)];

                    if (clearance > 1)
                        continue;

                    Gizmos.color = clearance == 0 ? new Color(1f, 0.2f, 0.2f, 0.45f) : new Color(1f, 0.8f, 0.2f, 0.25f);
                    Gizmos.DrawCube(CellToWorld(x, y), cellSize);
                }
            }
        }
    }
}
