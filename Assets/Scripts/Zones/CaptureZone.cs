using System;
using System.Collections.Generic;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Zones
{
    /// <summary>
    /// A capturable area. The legion with the most units inside fills the ring; when it is full the legion owns the zone.
    /// Fill speed scales with the leader's advantage: (leader - runner-up) / everyone inside.
    /// The zone id comes from the GameObject tag (A, B, C, D, E).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class CaptureZone : MonoBehaviour
    {
        [Header("Definition")]
        [Tooltip("Rewards and capture rules of this zone.")]
        [SerializeField] private CaptureZoneDefinition _definition;

        private static readonly List<CaptureZone> _activeZones = new List<CaptureZone>();

        private readonly ZoneOccupancy _occupancy = new ZoneOccupancy();
        private readonly CaptureProgress _progress = new CaptureProgress();
        private Collider2D _area;

        /// <summary>
        /// Every enabled zone in the scene.
        /// </summary>
        public static IReadOnlyList<CaptureZone> ActiveZones => _activeZones;

        /// <summary>
        /// Raised when any zone changes owner: zone, previous owner, new owner.
        /// </summary>
        public static event Action<CaptureZone, LegionDefinition, LegionDefinition> AnyOwnerChanged;

        public string ZoneId => CompareTag("Untagged") ? name : tag;
        public CaptureZoneDefinition Definition => _definition;
        public LegionDefinition Owner => _progress.Owner;
        public LegionDefinition ProgressLegion => _progress.ProgressLegion;
        public float Progress => _progress.Progress;
        public OccupancySnapshot Occupancy { get; private set; }
        public Collider2D Area => _area;

        public event Action<CaptureZone> ProgressChanged;
        public event Action<CaptureZone, LegionDefinition, LegionDefinition> OwnerChanged;

        private void Awake()
        {
            _area = GetComponent<Collider2D>();

            if (!_area.isTrigger)
                Debug.LogWarning($"Capture zone {ZoneId} needs a trigger collider to detect units.", this);

            if (_definition == null)
                Debug.LogWarning($"Capture zone {ZoneId} has no definition and cannot be captured.", this);

            _progress.ProgressChanged += HandleProgressChanged;
            _progress.OwnerChanged += HandleOwnerChanged;
        }

        private void OnEnable() => _activeZones.Add(this);

        private void OnDisable() => _activeZones.Remove(this);

        private void OnDestroy()
        {
            _progress.ProgressChanged -= HandleProgressChanged;
            _progress.OwnerChanged -= HandleOwnerChanged;
        }

        private void Update()
        {
            if (_definition == null)
                return;

            Occupancy = _occupancy.Evaluate();
            _progress.Tick(Occupancy, CalculateCaptureRate(Occupancy), _definition.IdleRecoveryRate, Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (TryGetMember(other, out ILegionMember member))
                _occupancy.Enter(member);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (TryGetMember(other, out ILegionMember member))
                _occupancy.Exit(member);
        }

        private float CalculateCaptureRate(OccupancySnapshot occupancy)
        {
            if (occupancy.LeadingLegion == null)
                return 0f;

            float crowdMultiplier = 1f + _definition.AdditionalUnitBonus * Mathf.Max(0, occupancy.LeaderCount - 1);
            return occupancy.BestCaptureSpeed * crowdMultiplier * occupancy.Dominance / _definition.CaptureDuration;
        }

        private void HandleProgressChanged() => ProgressChanged?.Invoke(this);

        private void HandleOwnerChanged(LegionDefinition previous, LegionDefinition current)
        {
            OwnerChanged?.Invoke(this, previous, current);
            AnyOwnerChanged?.Invoke(this, previous, current);
        }

        private string DisplayName => _definition != null ? _definition.DisplayName : ZoneId;

        private static bool TryGetMember(Collider2D other, out ILegionMember member)
        {
            member = other.GetComponentInParent<ILegionMember>();
            return member != null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeZones.Clear();
            AnyOwnerChanged = null;
        }
    }
}
