using System.Collections.Generic;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Area damage from grenades, tank shells, artillery and destroyed tanks. Damage falls off from the center to the edge,
    /// allies are spared and each target is hit once even when it has several colliders.
    /// </summary>
    public static class Explosion
    {
        private static readonly Collider2D[] _overlaps = new Collider2D[64];
        private static readonly HashSet<IDamageable> _damaged = new HashSet<IDamageable>();
        private static bool _isDetonating;

        /// <summary>
        /// Damages enemies of the shooter inside the radius. The shooter's Explosive Damage stat scales the damage.
        /// Returns how many targets were hit. O(c) for c colliders in the circle (at most 64); allocates nothing.
        /// The buffers are shared, so a blast started from inside a damage callback is refused and logged.
        /// </summary>
        public static int Detonate(Vector2 center, float radius, float damage, in ShooterContext shooter, float edgeDamageFraction = 0.35f)
        {
            if (radius <= 0f || damage <= 0f)
                return 0;

            if (_isDetonating)
            {
                Debug.LogError("Explosion.Detonate was called from inside another blast; start the second blast on a later frame.");
                return 0;
            }

            _isDetonating = true;

            try
            {
                ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
                int count = Physics2D.OverlapCircle(center, radius, filter, _overlaps);
                float scaledDamage = shooter.Stats.Resolve(StatType.ExplosiveDamage, damage);
                int hits = 0;

                for (int i = 0; i < count; i++)
                {
                    Collider2D collider = _overlaps[i];

                    if (!CombatRules.CanDamage(shooter, collider, out IDamageable target) || !_damaged.Add(target))
                        continue;

                    float distance = Vector2.Distance(center, collider.ClosestPoint(center));
                    float falloff = Mathf.Lerp(1f, edgeDamageFraction, Mathf.Clamp01(distance / radius));
                    target.TakeDamage(new DamageInfo(scaledDamage * falloff, DamageType.Explosive, shooter.Instigator, center));
                    hits++;
                }

                return hits;
            }
            finally
            {
                _damaged.Clear();
                _isDetonating = false;
            }
        }
    }
}
