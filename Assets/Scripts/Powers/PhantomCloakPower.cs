using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Makes the user invisible to enemies that are not right next to it, on top of the stat bonuses.
    /// The user's sprites fade while the cloak lasts.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Super Powers/Phantom Cloak", fileName = "PhantomCloak")]
    public sealed class PhantomCloakPower : StatBoostPower
    {
        [Header("Cloak")]
        [Tooltip("Opacity of the user's sprites while cloaked.")]
        [SerializeField, Range(0f, 1f)] private float _cloakedAlpha = 0.35f;

        protected override void Boost(GameObject unit, in SuperPowerContext context)
        {
            base.Boost(unit, context);

            if (!unit.TryGetComponent(out UnitConditions conditions))
                conditions = unit.AddComponent<UnitConditions>();

            if (!unit.TryGetComponent(out CloakVisual visual))
                visual = unit.AddComponent<CloakVisual>();

            visual.SetCloakedAlpha(_cloakedAlpha);
            conditions.Cloak(Duration);
        }
    }
}
