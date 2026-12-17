using System;
using PrismConflict.Audio;
using PrismConflict.Core;
using PrismConflict.Effects;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// A flying bullet or shell. Each frame it sweeps the distance it travels, so fast projectiles cannot pass through walls.
    /// It disappears on the first solid hit or when its lifetime ends; shells with a splash radius explode in both cases.
    /// Allies are never hit because the sweep uses the shooter's layer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Projectile : MonoBehaviour
    {
        private static readonly RaycastHit2D[] _hits = new RaycastHit2D[8];

        private WeaponDefinition _weapon;
        private ShooterContext _shooter;
        private ContactFilter2D _filter;
        private Vector2 _direction;
        private float _angle;
        private float _damage;
        private float _expireTime;
        private bool _isFlying;
        private Action<Projectile> _release;
        private Vector3 _prefabScale;

        private void Awake()
        {
            _prefabScale = transform.localScale;

            if (TryGetComponent(out Rigidbody2D body))
                body.simulated = false;
        }

        /// <summary>
        /// Called once by the pool that owns this projectile.
        /// </summary>
        public void AttachToPool(Action<Projectile> release) => _release = release;

        public void Launch(WeaponDefinition weapon, in ShooterContext shooter, float angle, float damage)
        {
            _weapon = weapon;
            _shooter = shooter;
            _damage = damage;
            _angle = angle;
            _direction = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            _filter = CombatRules.CreateSolidFilter(shooter.Layer);
            _expireTime = Time.time + weapon.ProjectileLifetime;
            _isFlying = true;

            gameObject.layer = shooter.Layer;
            transform.rotation = SpriteFacing.Toward(angle);
            transform.localScale = _prefabScale * weapon.ProjectileScale;
        }

        private void Update()
        {
            if (!_isFlying)
                return;

            Vector2 position = transform.position;
            float distance = _weapon.ProjectileSpeed * Time.deltaTime;

            if (TryFindHit(position, distance, out RaycastHit2D hit))
            {
                Impact(hit);
                return;
            }

            transform.position = position + _direction * distance;

            if (Time.time < _expireTime)
                return;

            if (_weapon.SplashRadius > 0f)
                Explode(transform.position);
            else
                Release();
        }

        private bool TryFindHit(Vector2 position, float distance, out RaycastHit2D closest)
        {
            closest = default;
            int count = Physics2D.CircleCast(position, _weapon.ProjectileRadius, _direction, _filter, _hits, distance);

            if (count == 0)
                return false;

            closest = _hits[0];

            for (int i = 1; i < count; i++)
                if (_hits[i].distance < closest.distance)
                    closest = _hits[i];

            return true;
        }

        private void Impact(RaycastHit2D hit)
        {
            if (_weapon.SplashRadius > 0f)
            {
                Explode(hit.point);
                return;
            }

            if (CombatRules.CanDamage(_shooter, hit.collider, out IDamageable target))
                target.TakeDamage(new DamageInfo(_damage, _weapon.DamageType, _shooter.Instigator, hit.point - _direction));

            PlayImpactFeedback(hit.point);
            Release();
        }

        private void Explode(Vector2 point)
        {
            Explosion.Detonate(point, _weapon.SplashRadius, _damage, _shooter);
            PlayImpactFeedback(point);
            Release();
        }

        private void PlayImpactFeedback(Vector2 point)
        {
            SoundEffects.Play(_weapon.ImpactSound, point);
            VisualEffects.Spawn(_weapon.ImpactEffect, point, _angle);
        }

        private void Release()
        {
            _isFlying = false;

            if (_release != null)
                _release(this);
            else
                Destroy(gameObject);
        }
    }
}
