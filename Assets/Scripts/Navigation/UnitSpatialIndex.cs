using System;
using System.Collections.Generic;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Uniform bucket grid of living units, rebuilt once per frame in compressed rows: one array of bucket starts
    /// and one packed array of units. Radius queries only touch the buckets that overlap the circle.
    /// </summary>
    public sealed class UnitSpatialIndex
    {
        private readonly Vector2 _origin;
        private readonly float _bucketSize;
        private readonly int _columns;
        private readonly int _rows;
        private readonly int[] _bucketStart;
        private readonly int[] _bucketFill;
        private ILegionMember[] _units = Array.Empty<ILegionMember>();
        private Vector2[] _positions = Array.Empty<Vector2>();
        private ILegionMember[] _stagedUnits = Array.Empty<ILegionMember>();
        private Vector2[] _stagedPositions = Array.Empty<Vector2>();
        private int[] _bucketOf = Array.Empty<int>();

        public UnitSpatialIndex(Vector2 center, Vector2 size, float bucketSize)
        {
            _bucketSize = Mathf.Max(0.5f, bucketSize);
            _origin = center - size * 0.5f;
            _columns = Mathf.Max(1, Mathf.CeilToInt(size.x / _bucketSize));
            _rows = Mathf.Max(1, Mathf.CeilToInt(size.y / _bucketSize));
            _bucketStart = new int[_columns * _rows + 1];
            _bucketFill = new int[_columns * _rows];
        }

        public int Count { get; private set; }

        /// <summary>
        /// Rebuilds the index from every living member with a counting sort into buckets.
        /// O(n + b) for n members (about 115) and b buckets (17 x 16); allocates nothing once the arrays have grown.
        /// </summary>
        public void Rebuild(IReadOnlyList<ILegionMember> members)
        {
            EnsureCapacity(members.Count);
            Array.Clear(_bucketStart, 0, _bucketStart.Length);
            int count = 0;

            for (int i = 0; i < members.Count; i++)
            {
                ILegionMember member = members[i];

                if (!member.IsAlive)
                    continue;

                Vector2 position = member.Position;
                int bucket = BucketOf(position);
                _stagedPositions[count] = position;
                _bucketOf[count] = bucket;
                _stagedUnits[count] = member;
                _bucketStart[bucket + 1]++;
                count++;
            }

            for (int bucket = 1; bucket < _bucketStart.Length; bucket++)
                _bucketStart[bucket] += _bucketStart[bucket - 1];

            Array.Copy(_bucketStart, _bucketFill, _bucketFill.Length);

            for (int i = 0; i < count; i++)
            {
                int slot = _bucketFill[_bucketOf[i]]++;
                _units[slot] = _stagedUnits[i];
                _positions[slot] = _stagedPositions[i];
                _stagedUnits[i] = null;
            }

            for (int slot = count; slot < Count; slot++)
                _units[slot] = null;

            Count = count;
        }

        /// <summary>
        /// Adds every unit within the radius to the results list, after clearing it.
        /// O(b + k) for b buckets overlapping the circle and k units in them; allocates nothing.
        /// </summary>
        public void Query(Vector2 center, float radius, List<ILegionMember> results)
        {
            results.Clear();
            float radiusSquared = radius * radius;
            GetBucketRange(center, radius, out int minX, out int minY, out int maxX, out int maxY);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    int bucket = y * _columns + x;

                    for (int slot = _bucketStart[bucket]; slot < _bucketStart[bucket + 1]; slot++)
                        if ((_positions[slot] - center).sqrMagnitude <= radiusSquared)
                            results.Add(_units[slot]);
                }
            }
        }

        /// <summary>
        /// Counts units of one legion within the radius.
        /// </summary>
        public int CountLegion(Vector2 center, float radius, LegionDefinition legion)
        {
            float radiusSquared = radius * radius;
            GetBucketRange(center, radius, out int minX, out int minY, out int maxX, out int maxY);
            int count = 0;

            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int bucket = y * _columns + x;

                    for (int slot = _bucketStart[bucket]; slot < _bucketStart[bucket + 1]; slot++)
                        if (_units[slot].Legion == legion && (_positions[slot] - center).sqrMagnitude <= radiusSquared)
                            count++;
                }

            return count;
        }

        private void GetBucketRange(Vector2 center, float radius, out int minX, out int minY, out int maxX, out int maxY)
        {
            Vector2 min = (center - Vector2.one * radius - _origin) / _bucketSize;
            Vector2 max = (center + Vector2.one * radius - _origin) / _bucketSize;
            minX = Mathf.Clamp(Mathf.FloorToInt(min.x), 0, _columns - 1);
            minY = Mathf.Clamp(Mathf.FloorToInt(min.y), 0, _rows - 1);
            maxX = Mathf.Clamp(Mathf.FloorToInt(max.x), 0, _columns - 1);
            maxY = Mathf.Clamp(Mathf.FloorToInt(max.y), 0, _rows - 1);
        }

        private int BucketOf(Vector2 position)
        {
            Vector2 local = (position - _origin) / _bucketSize;
            int x = Mathf.Clamp(Mathf.FloorToInt(local.x), 0, _columns - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(local.y), 0, _rows - 1);
            return y * _columns + x;
        }

        private void EnsureCapacity(int capacity)
        {
            if (_units.Length >= capacity)
                return;

            int size = Mathf.NextPowerOfTwo(Mathf.Max(16, capacity));
            _units = new ILegionMember[size];
            _positions = new Vector2[size];
            _stagedUnits = new ILegionMember[size];
            _stagedPositions = new Vector2[size];
            _bucketOf = new int[size];
        }
    }
}
