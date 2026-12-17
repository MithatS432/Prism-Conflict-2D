using System;
using PrismConflict.Effects;
using PrismConflict.Legions;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Gives the user, and optionally nearby allies, timed stat bonuses. Used again it refreshes the timer.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Super Powers/Stat Boost", fileName = "StatBoost")]
    public class StatBoostPower : SuperPowerDefinition
    {
        [Header("Boost")]
        [Tooltip("Bonuses granted while the power lasts.")]
        [SerializeField] private StatModifier[] _modifiers = Array.Empty<StatModifier>();

        [Tooltip("Seconds the bonuses last.")]
        [SerializeField, Min(0.1f)] private float _duration = 8f;

        [Header("Allies")]
        [Tooltip("Also boosts allies within the radius.")]
        [SerializeField] private bool _includeAllies;

        [Tooltip("Radius around the user in which allies are boosted.")]
        [SerializeField, Min(0f)] private float _allyRadius = 6f;

        [Tooltip("Effect spawned on every boosted ally. Respects the visual effects option.")]
        [SerializeField] private GameObject _allyEffect;

        protected float Duration => _duration;

        protected override void Execute(in SuperPowerContext context)
        {
            Boost(context.User, context);

            if (!_includeAllies)
                return;

            float radiusSquared = _allyRadius * _allyRadius;

            foreach (ILegionMember member in LegionRoster.GetMembers(context.Legion))
            {
                GameObject ally = member.Transform.gameObject;

                if (ally == context.User || !member.IsAlive || (member.Position - context.Origin).sqrMagnitude > radiusSquared)
                    continue;

                Boost(ally, context);
                VisualEffects.Spawn(_allyEffect, member.Position);
            }
        }

        protected virtual void Boost(GameObject unit, in SuperPowerContext context)
        {
            TemporaryModifiers.Apply(unit, this, _modifiers, _duration);
        }
    }
}
