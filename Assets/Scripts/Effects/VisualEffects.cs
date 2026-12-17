using System.Collections.Generic;
using PrismConflict.Core;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Plays visual effects such as explosions, blood and muzzle flashes. Cosmetic effects respect the visual effects option
    /// and are recycled from a pool, so rapid hits do not create and destroy objects every frame.
    /// </summary>
    public static class VisualEffects
    {
        private const float _fallbackLifetime = 3f;
        private const float _maxLifetime = 15f;
        private const int _maxCopiesPerEffect = 64;

        private static readonly Dictionary<GameObject, EffectPool> _pools = new Dictionary<GameObject, EffectPool>();
        private static Transform _root;

        /// <summary>
        /// Plays a cosmetic effect. Does nothing when the prefab is empty or visual effects are turned off.
        /// The effect's local X axis points along the given angle.
        /// </summary>
        public static void Spawn(GameObject prefab, Vector2 position, float angle = 0f)
        {
            if (prefab == null || !GameSettings.VisualEffectsEnabled)
                return;

            if (_root == null)
                _root = new GameObject("Visual Effects").transform;

            GetPool(prefab).Play(_root, new Vector3(position.x, position.y, 0f), Quaternion.Euler(0f, 0f, angle));
        }

        /// <summary>
        /// Spawns an effect that carries gameplay information, such as a smoke screen. It shows even when visual effects are off
        /// and lives until its owner destroys it.
        /// </summary>
        public static GameObject SpawnEssential(GameObject prefab, Transform parent)
        {
            return prefab == null ? null : Object.Instantiate(prefab, parent, false);
        }

        private static EffectPool GetPool(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out EffectPool pool))
            {
                pool = new EffectPool(prefab, EstimateLifetime(prefab), _maxCopiesPerEffect);
                _pools.Add(prefab, pool);
            }

            return pool;
        }

        private static float EstimateLifetime(GameObject prefab)
        {
            ParticleSystem[] systems = prefab.GetComponentsInChildren<ParticleSystem>(true);

            if (systems.Length == 0)
                return _fallbackLifetime;

            float lifetime = 0f;

            foreach (ParticleSystem system in systems)
            {
                ParticleSystem.MainModule main = system.main;

                if (main.loop)
                    return _fallbackLifetime;

                lifetime = Mathf.Max(lifetime, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
            }

            return Mathf.Clamp(lifetime, 0.1f, _maxLifetime);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _pools.Clear();
            _root = null;
        }
    }
}
