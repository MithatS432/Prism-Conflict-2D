using System.Collections;
using PrismConflict.Audio;
using PrismConflict.Combat;
using PrismConflict.Effects;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Calls a barrage of shells on the aimed area. After a short warning the shells land one by one at random spots
    /// inside the strike circle. Heavy Weapon Damage makes each shell hit harder.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Super Powers/Artillery Strike", fileName = "ArtilleryStrike")]
    public sealed class ArtilleryStrikePower : SuperPowerDefinition
    {
        [Header("Targeting")]
        [Tooltip("Furthest distance from the user the strike can be called.")]
        [SerializeField, Min(1f)] private float _maxDistance = 18f;

        [Tooltip("Radius of the area the shells fall into.")]
        [SerializeField, Min(0.5f)] private float _strikeRadius = 4.5f;

        [Header("Barrage")]
        [Tooltip("Number of shells.")]
        [SerializeField, Min(1)] private int _shellCount = 8;

        [Tooltip("Seconds between the call and the first shell.")]
        [SerializeField, Min(0f)] private float _warningTime = 1f;

        [Tooltip("Seconds between two shells.")]
        [SerializeField, Min(0f)] private float _shellInterval = 0.15f;

        [Header("Damage")]
        [Tooltip("Damage of one shell at its center before stat modifiers.")]
        [SerializeField, Min(0f)] private float _shellDamage = 90f;

        [Tooltip("Blast radius of one shell.")]
        [SerializeField, Min(0.1f)] private float _blastRadius = 2.2f;

        [Header("Feedback")]
        [Tooltip("Effect shown on the target area during the warning. Respects the visual effects option.")]
        [SerializeField] private GameObject _warningEffect;

        [Tooltip("Played where each shell lands.")]
        [SerializeField] private SoundCue _impactSound = new SoundCue();

        [Tooltip("Effect where each shell lands. Respects the visual effects option.")]
        [SerializeField] private GameObject _impactEffect;

        protected override void Execute(in SuperPowerContext context)
        {
            Vector2 center = context.ClampedAim(_maxDistance);
            VisualEffects.Spawn(_warningEffect, center);
            context.Runner.StartCoroutine(Barrage(center, context.Shooter));
        }

        private IEnumerator Barrage(Vector2 center, ShooterContext shooter)
        {
            yield return new WaitForSeconds(_warningTime);

            float damage = shooter.Stats.Resolve(StatType.HeavyWeaponDamage, _shellDamage);

            for (int i = 0; i < _shellCount; i++)
            {
                Vector2 impact = center + Random.insideUnitCircle * _strikeRadius;
                Explosion.Detonate(impact, _blastRadius, damage, shooter);
                SoundEffects.Play(_impactSound, impact);
                VisualEffects.Spawn(_impactEffect, impact);
                yield return new WaitForSeconds(_shellInterval);
            }
        }
    }
}
