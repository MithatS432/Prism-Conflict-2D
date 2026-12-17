using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Recycles projectiles per prefab so rapid fire does not create and destroy objects every shot.
    /// </summary>
    public static class ProjectilePool
    {
        private static readonly Dictionary<GameObject, Stack<Projectile>> _pools = new Dictionary<GameObject, Stack<Projectile>>();
        private static Transform _root;

        public static Projectile Spawn(GameObject prefab, Vector2 position)
        {
            Stack<Projectile> pool = GetPool(prefab);
            Projectile projectile = null;

            while (projectile == null && pool.Count > 0)
                projectile = pool.Pop();

            if (projectile == null)
                projectile = Create(prefab, pool);

            projectile.transform.position = new Vector3(position.x, position.y, 0f);
            projectile.gameObject.SetActive(true);
            return projectile;
        }

        private static Stack<Projectile> GetPool(GameObject prefab)
        {
            if (!_pools.TryGetValue(prefab, out Stack<Projectile> pool))
            {
                pool = new Stack<Projectile>();
                _pools.Add(prefab, pool);
            }

            return pool;
        }

        private static Projectile Create(GameObject prefab, Stack<Projectile> pool)
        {
            if (_root == null)
                _root = new GameObject("Projectiles").transform;

            GameObject instance = Object.Instantiate(prefab, _root);

            if (!instance.TryGetComponent(out Projectile projectile))
                projectile = instance.AddComponent<Projectile>();

            projectile.AttachToPool(released =>
            {
                released.gameObject.SetActive(false);
                pool.Push(released);
            });

            return projectile;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _pools.Clear();
            _root = null;
        }
    }
}
