using System.Collections.Generic;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Blinds players and soldiers in the radius. A blinded player sees a white screen; blinded soldiers lose their target,
    /// move slowly and fire wildly or not at all until the effect wears off. Vehicles are not affected.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Throwables/Flash Grenade", fileName = "FlashGrenade")]
    public sealed class FlashGrenadeDefinition : ThrowableDefinition
    {
        [Header("Flash")]
        [Tooltip("Seconds units at the center stay blinded. Units at the edge are blinded for half as long.")]
        [SerializeField, Min(0f)] private float _blindDuration = 3.5f;

        [Tooltip("Also blinds the thrower and its allies when they are inside the radius, like a real flash bang.")]
        [SerializeField] private bool _blindsAllies = true;

        private static readonly List<ILegionMember> _targets = new List<ILegionMember>(32);

        protected override void ApplyEffect(Vector2 position, in ShooterContext thrower)
        {
            float radius = ResolveRadius(thrower.Stats);
            AreaConditionTargets.Collect(position, radius, _targets);

            for (int i = 0; i < _targets.Count; i++)
            {
                ILegionMember member = _targets[i];

                if (!_blindsAllies && !CombatRules.AreEnemies(thrower.Legion, member.Legion))
                    continue;

                float closeness = 1f - Mathf.Clamp01(Vector2.Distance(position, member.Position) / radius);
                member.Conditions.Blind(_blindDuration * Mathf.Lerp(0.5f, 1f, closeness));
            }

            _targets.Clear();
        }
    }
}
