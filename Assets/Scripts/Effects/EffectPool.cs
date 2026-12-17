using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Copies of one effect prefab, reused in the order they were played. Every copy has the same lifetime, so the oldest copy
    /// is always the first to finish. When all copies are busy and the pool is full, the oldest one is restarted early.
    /// </summary>
    internal sealed class EffectPool
    {
        private readonly GameObject _prefab;
        private readonly float _lifetime;
        private readonly int _capacity;
        private readonly Queue<PooledEffect> _copies;

        public EffectPool(GameObject prefab, float lifetime, int capacity)
        {
            _prefab = prefab;
            _lifetime = lifetime;
            _capacity = Mathf.Max(1, capacity);
            _copies = new Queue<PooledEffect>(_capacity);
        }

        /// <summary>
        /// O(1) amortized. Copies destroyed by a scene change are dropped once. Allocates only while the pool grows to its capacity.
        /// </summary>
        public void Play(Transform parent, Vector3 position, Quaternion rotation)
        {
            PooledEffect copy = TakeReusableCopy();

            if (copy == null)
                copy = CreateCopy(parent);

            copy.Play(position, rotation, Time.time + _lifetime);
            _copies.Enqueue(copy);
        }

        private PooledEffect TakeReusableCopy()
        {
            while (_copies.Count > 0)
            {
                PooledEffect oldest = _copies.Peek();

                if (oldest == null)
                {
                    _copies.Dequeue();
                    continue;
                }

                if (oldest.IsPlaying && _copies.Count < _capacity)
                    return null;

                return _copies.Dequeue();
            }

            return null;
        }

        private PooledEffect CreateCopy(Transform parent)
        {
            GameObject instance = Object.Instantiate(_prefab, parent);
            return instance.AddComponent<PooledEffect>();
        }
    }
}
