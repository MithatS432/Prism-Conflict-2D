using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Plays a cosmetic effect, such as a blood spray, whenever this unit takes damage. The effect points away from the attacker.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public sealed class HitEffectEmitter : MonoBehaviour
    {
        private const float _minAttackerDistanceSqr = 0.0001f;

        [Header("Effect")]
        [Tooltip("Effect played on every hit. Its local X axis points away from the attacker.")]
        [SerializeField] private GameObject _hitEffect;

        [Tooltip("Shortest time in seconds between two effects on this unit, so automatic fire does not flood the screen.")]
        [SerializeField, Min(0f)] private float _minInterval = 0.12f;

        private Health _health;
        private float _nextPlayTime;

        private void Awake() => _health = GetComponent<Health>();

        private void OnEnable() => _health.Damaged += HandleDamaged;

        private void OnDisable() => _health.Damaged -= HandleDamaged;

        private void HandleDamaged(DamageInfo damage, float applied)
        {
            float now = Time.time;

            if (applied <= 0f || now < _nextPlayTime)
                return;

            _nextPlayTime = now + _minInterval;
            Vector2 position = transform.position;
            VisualEffects.Spawn(_hitEffect, position, AngleAwayFrom(damage, position));
        }

        /// <summary>
        /// Points the effect away from where the hit came from: the blast center or bullet path when known, otherwise the attacker.
        /// </summary>
        private static float AngleAwayFrom(DamageInfo damage, Vector2 position)
        {
            Vector2 origin;

            if (damage.HasOrigin)
                origin = damage.Origin;
            else if (damage.Source != null)
                origin = damage.Source.transform.position;
            else
                return Random.Range(0f, 360f);

            Vector2 away = position - origin;

            if (away.sqrMagnitude < _minAttackerDistanceSqr)
                return Random.Range(0f, 360f);

            return Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg;
        }
    }
}
