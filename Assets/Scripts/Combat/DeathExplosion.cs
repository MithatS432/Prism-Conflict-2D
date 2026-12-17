using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Blows up where this unit is destroyed, for example a tank. The blast belongs to whoever destroyed it, so it hurts
    /// that attacker's enemies around the wreck and they get the kill credit. It goes off a moment later, which lets
    /// wrecks set each other off one after another instead of inside the same damage call.
    /// It only updates while a blast is pending.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public sealed class DeathExplosion : MonoBehaviour
    {
        [Header("Blast")]
        [Tooltip("Radius of the blast around the wreck.")]
        [SerializeField, Min(0.1f)] private float _radius = 3f;

        [Tooltip("Damage at the center before the attacker's Explosive Damage stat. It falls off toward the edge.")]
        [SerializeField, Min(0f)] private float _damage = 120f;

        [Tooltip("Share of the damage that still reaches the edge of the blast.")]
        [SerializeField, Range(0f, 1f)] private float _edgeDamageFraction = 0.35f;

        [Tooltip("Seconds between the unit being destroyed and the blast.")]
        [SerializeField, Min(0f)] private float _delay = 0.1f;

        [Tooltip("Blast center in the unit's local space, for units whose pivot is not the middle of the hull, such as a tank pivoting on its barrel.")]
        [SerializeField] private Vector2 _centerOffset;

        private Health _health;
        private GameObject _attacker;
        private Vector2 _blastCenter;
        private float _blastTime;
        private bool _isArmed;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _health.Killed += HandleKilled;
            enabled = false;
        }

        private void OnDestroy() => _health.Killed -= HandleKilled;

        private void Update()
        {
            if (_isArmed && Time.time < _blastTime)
                return;

            enabled = false;

            if (!_isArmed)
                return;

            _isArmed = false;
            GameObject owner = _attacker != null ? _attacker : gameObject;
            Explosion.Detonate(_blastCenter, _radius, _damage, ShooterContext.From(owner), _edgeDamageFraction);
        }

        private void HandleKilled(DamageInfo damage)
        {
            _attacker = damage.Source != gameObject ? damage.Source : null;
            _blastCenter = transform.TransformPoint(_centerOffset);
            _blastTime = Time.time + _delay;
            _isArmed = true;
            enabled = true;
        }
    }
}
