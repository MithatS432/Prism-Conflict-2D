using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Creates a smoke screen that blocks sight: enemies cannot target units inside it or through it.
    /// Players and soldiers get dizzy while they stand in it. Smoke Effectiveness makes it bigger and last longer.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Throwables/Smoke Grenade", fileName = "SmokeGrenade")]
    public sealed class SmokeGrenadeDefinition : ThrowableDefinition
    {
        [Header("Smoke")]
        [Tooltip("Seconds the smoke lasts before the Smoke Effectiveness stat.")]
        [SerializeField, Min(0.1f)] private float _duration = 9f;

        [Tooltip("Looping smoke effect shown for the whole duration. Always shown, because the smoke matters for gameplay.")]
        [SerializeField] private GameObject _cloudEffect;

        [Tooltip("Radius the cloud effect covers at scale 1. The effect is scaled so it covers exactly the real smoke radius.")]
        [SerializeField, Min(0.01f)] private float _cloudEffectRadius = 1f;

        [Tooltip("Sprite drawn as the smoke when no smoke effect is assigned.")]
        [SerializeField] private Sprite _fallbackSprite;

        [Tooltip("Color of the fallback smoke sprite.")]
        [SerializeField] private Color _fallbackColor = new Color(0.75f, 0.75f, 0.75f, 0.6f);

        public GameObject CloudEffect => _cloudEffect;
        public float CloudEffectRadius => _cloudEffectRadius;
        public Sprite FallbackSprite => _fallbackSprite;
        public Color FallbackColor => _fallbackColor;

        protected override void ApplyEffect(Vector2 position, in ShooterContext thrower)
        {
            float effectiveness = Mathf.Max(0.1f, thrower.Stats.Resolve(StatType.SmokeEffectiveness, 1f));
            float radius = ResolveRadius(thrower.Stats) * effectiveness;
            SmokeCloud.Create(position, radius, _duration * effectiveness, this);
        }
    }
}
