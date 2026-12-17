using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Zones
{
    /// <summary>
    /// Grants the zone rewards to every unit of the owning legion and takes them back when the zone is lost.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CaptureZone))]
    public sealed class CaptureZoneReward : MonoBehaviour
    {
        private CaptureZone _zone;

        private void Awake()
        {
            _zone = GetComponent<CaptureZone>();
        }

        private void OnEnable()
        {
            _zone.OwnerChanged += HandleOwnerChanged;
            Grant(_zone.Owner);
        }

        private void OnDisable()
        {
            _zone.OwnerChanged -= HandleOwnerChanged;
            LegionEffectBoard.Revoke(_zone.Owner, this);
        }

        private void HandleOwnerChanged(CaptureZone zone, LegionDefinition previous, LegionDefinition current)
        {
            LegionEffectBoard.Revoke(previous, this);
            Grant(current);
        }

        private void Grant(LegionDefinition legion)
        {
            if (legion == null || _zone.Definition == null)
                return;

            LegionEffectBoard.Apply(legion, this, _zone.Definition.Rewards);
        }
    }
}
