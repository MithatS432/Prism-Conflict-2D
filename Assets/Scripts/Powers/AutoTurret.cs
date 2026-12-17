using System.Collections.Generic;
using PrismConflict.Combat;
using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Navigation;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// A temporary gun that shoots the closest visible enemy for its owner, such as a combat drone that follows the player
    /// or a turret placed on the ground. Kills count for the owner.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AutoTurret : MonoBehaviour
    {
        private const float _scanInterval = 0.2f;
        private const float _followSmoothing = 6f;

        private static readonly List<ILegionMember> _candidates = new List<ILegionMember>(32);
        private static readonly RaycastHit2D[] _sightHits = new RaycastHit2D[1];

        private ShooterContext _owner;
        private WeaponState _weapon;
        private ContactFilter2D _sightFilter;
        private Transform _follow;
        private Vector2 _followOffset;
        private float _range;
        private float _fireRateMultiplier = 1f;
        private float _expireTime;
        private float _nextScanTime;
        private ILegionMember _target;

        /// <summary>
        /// Starts the turret. With a follow target it hovers next to it; otherwise it stays where it was placed.
        /// </summary>
        public void Initialize(ShooterContext owner, WeaponDefinition weapon, float range, float lifetime, float fireRateMultiplier,
            LayerMask sightBlockers, Transform follow = null, Vector2 followOffset = default)
        {
            _owner = owner;
            _weapon = weapon != null ? new WeaponState(weapon, true) : null;
            _range = range;
            _fireRateMultiplier = fireRateMultiplier;
            _expireTime = Time.time + lifetime;
            _sightFilter = CombatRules.CreateSolidFilter(sightBlockers);
            _follow = follow;
            _followOffset = followOffset;
        }

        private void Update()
        {
            float now = Time.time;

            if (now >= _expireTime || (_follow == null && _followOffset != Vector2.zero))
            {
                Destroy(gameObject);
                return;
            }

            FollowOwner();

            if (now >= _nextScanTime)
            {
                _nextScanTime = now + _scanInterval;
                _target = FindTarget();
            }

            if (_target != null && _target.IsAlive && _weapon != null)
                Shoot(now);
        }

        private void FollowOwner()
        {
            if (_follow == null)
                return;

            Vector2 goal = (Vector2)_follow.position + _followOffset;
            transform.position = Vector2.Lerp(transform.position, goal, 1f - Mathf.Exp(-_followSmoothing * Time.deltaTime));
        }

        private ILegionMember FindTarget()
        {
            UnitSpatialIndex index = UnitSpatialIndexUpdater.Index;

            if (index == null)
                return null;

            Vector2 position = transform.position;
            index.Query(position, _range, _candidates);
            ILegionMember best = null;
            float bestDistance = float.MaxValue;

            foreach (ILegionMember candidate in _candidates)
            {
                if (!candidate.IsAlive || !CombatRules.AreEnemies(_owner.Legion, candidate.Legion))
                    continue;

                if (candidate.Conditions != null && candidate.Conditions.IsCloaked)
                    continue;

                float distance = (candidate.Position - position).sqrMagnitude;

                if (distance >= bestDistance || Physics2D.Linecast(position, candidate.Position, _sightFilter, _sightHits) > 0
                    || SmokeCloud.BlocksSight(position, candidate.Position))
                    continue;

                best = candidate;
                bestDistance = distance;
            }

            _candidates.Clear();
            return best;
        }

        private void Shoot(float now)
        {
            WeaponDefinition weapon = _weapon.Definition;
            Vector2 position = transform.position;
            float distance = Vector2.Distance(position, _target.Position);
            Vector2 aimPoint = _target.Position + _target.Velocity * (distance / weapon.ProjectileSpeed);
            Vector2 direction = (aimPoint - position).normalized;
            transform.rotation = SpriteFacing.Toward(direction);

            _weapon.Tick(now);

            if (distance > weapon.Range || !_weapon.TryUse(now, weapon.ResolveFireRate(_owner.Stats) * _fireRateMultiplier))
            {
                _weapon.TryReload(now, 1f);
                return;
            }

            WeaponFiring.Fire(weapon, _owner, position + direction * 0.5f, direction);
        }
    }
}
