using System;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Zones
{
    /// <summary>
    /// Capture state machine of a zone. The ring shows one legion's progress from 0 to 1. The legion with the most units inside advances it.
    /// A different legion first drains that ring to 0, which removes the old owner, then fills it with its own color.
    /// </summary>
    public sealed class CaptureProgress
    {
        public LegionDefinition Owner { get; private set; }
        public LegionDefinition ProgressLegion { get; private set; }
        public float Progress { get; private set; }

        public event Action ProgressChanged;
        public event Action<LegionDefinition, LegionDefinition> OwnerChanged;

        public void Tick(OccupancySnapshot occupancy, float captureRate, float idleRate, float deltaTime)
        {
            if (occupancy.IsContested)
                return;

            if (occupancy.LeadingLegion != null)
                Advance(occupancy.LeadingLegion, captureRate * deltaTime);
            else if (occupancy.IsEmpty)
                Idle(idleRate * deltaTime);
        }

        private void Advance(LegionDefinition legion, float amount)
        {
            if (amount <= 0f)
                return;

            if (ProgressLegion == null || ProgressLegion == legion)
            {
                if (Progress >= 1f)
                    return;

                SetProgress(legion, Progress + amount);

                if (Progress >= 1f && Owner != legion)
                    SetOwner(legion);

                return;
            }

            float remaining = Progress - amount;

            if (remaining > 0f)
            {
                SetProgress(ProgressLegion, remaining);
                return;
            }

            if (Owner != null)
                SetOwner(null);

            SetProgress(legion, -remaining);
        }

        private void Idle(float amount)
        {
            if (amount <= 0f || ProgressLegion == null)
                return;

            if (ProgressLegion == Owner)
            {
                if (Progress < 1f)
                    SetProgress(Owner, Progress + amount);

                return;
            }

            float remaining = Progress - amount;
            SetProgress(remaining > 0f ? ProgressLegion : null, remaining);
        }

        private void SetProgress(LegionDefinition legion, float progress)
        {
            ProgressLegion = legion;
            Progress = legion == null ? 0f : Mathf.Clamp01(progress);
            ProgressChanged?.Invoke();
        }

        private void SetOwner(LegionDefinition owner)
        {
            LegionDefinition previous = Owner;
            Owner = owner;
            OwnerChanged?.Invoke(previous, owner);
        }
    }
}
