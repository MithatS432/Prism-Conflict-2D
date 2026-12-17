using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Explodes and damages every enemy in the radius, strongest at the center.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Throwables/Frag Grenade", fileName = "FragGrenade")]
    public sealed class FragGrenadeDefinition : ThrowableDefinition
    {
        [Header("Explosion")]
        [Tooltip("Damage at the center before the Explosive Damage stat.")]
        [SerializeField, Min(0f)] private float _damage = 110f;

        [Tooltip("Fraction of the damage dealt at the edge of the radius.")]
        [SerializeField, Range(0f, 1f)] private float _edgeDamageFraction = 0.3f;

        protected override void ApplyEffect(Vector2 position, in ShooterContext thrower)
        {
            Explosion.Detonate(position, ResolveRadius(thrower.Stats), _damage, thrower, _edgeDamageFraction);
        }
    }
}
