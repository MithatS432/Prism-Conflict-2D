using PrismConflict.Audio;
using PrismConflict.Effects;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Turns one trigger pull into projectiles. Multi pellet weapons spread their pellets evenly across the cone;
    /// single shots deviate randomly inside it.
    /// </summary>
    public static class WeaponFiring
    {
        public static void Fire(WeaponDefinition weapon, in ShooterContext shooter, Vector2 origin, Vector2 direction)
        {
            if (weapon == null || direction.sqrMagnitude < 0.0001f)
                return;

            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            float spread = weapon.ResolveSpread(shooter.Stats);
            int pellets = Mathf.Max(1, weapon.PelletCount);
            GameObject prefab = weapon.GetProjectilePrefab(shooter.Legion);

            for (int i = 0; i < pellets; i++)
            {
                float angle = baseAngle + PelletOffset(i, pellets, spread);

                if (prefab != null)
                    ProjectilePool.Spawn(prefab, origin).Launch(weapon, shooter, angle, weapon.RollDamage(shooter.Stats));
            }

            SoundEffects.Play(weapon.FireSound, origin);
            VisualEffects.Spawn(weapon.MuzzleEffect, origin, baseAngle);
        }

        private static float PelletOffset(int index, int pellets, float spread)
        {
            float halfSpread = spread * 0.5f;

            if (pellets == 1)
                return Random.Range(-halfSpread, halfSpread);

            float evenOffset = Mathf.Lerp(-halfSpread, halfSpread, index / (pellets - 1f));
            float jitter = spread / pellets * 0.25f;
            return evenOffset + Random.Range(-jitter, jitter);
        }
    }
}
