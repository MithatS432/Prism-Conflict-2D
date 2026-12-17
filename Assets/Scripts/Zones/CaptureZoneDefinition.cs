using System;
using System.Collections.Generic;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Zones
{
    /// <summary>
    /// Rewards and capture rules of one zone. The owning legion's player, soldiers and tanks all receive the rewards.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Capture Zone Definition", fileName = "CaptureZone")]
    public sealed class CaptureZoneDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name used in announcements, for example Zone A.")]
        [SerializeField] private string _displayName = "Zone";

        [Header("Rewards")]
        [Tooltip("Bonuses every unit of the owning legion receives while it holds the zone.")]
        [SerializeField] private StatModifier[] _rewards = Array.Empty<StatModifier>();

        [Header("Capture Rules")]
        [Tooltip("Seconds a single unit needs to fill the zone from empty to full.")]
        [SerializeField, Min(0.1f)] private float _captureDuration = 8f;

        [Tooltip("Extra capture speed for each additional unit of the same legion inside the zone. 0.25 means +25% per unit.")]
        [SerializeField, Min(0f)] private float _additionalUnitBonus = 0.25f;

        [Tooltip("Fill per second while the zone is empty: the owner's ring refills and an unfinished capture fades away. 0 freezes progress.")]
        [SerializeField, Min(0f)] private float _idleRecoveryRate = 0.1f;

        public string DisplayName => _displayName;
        public IReadOnlyList<StatModifier> Rewards => _rewards;
        public float CaptureDuration => _captureDuration;
        public float AdditionalUnitBonus => _additionalUnitBonus;
        public float IdleRecoveryRate => _idleRecoveryRate;
    }
}
