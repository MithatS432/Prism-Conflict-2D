using System.Collections.Generic;
using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Zones;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Keeps one commander per legion and lets them re-plan at a fixed interval, one legion per frame.
    /// When the match starts or any zone changes owner every legion re-plans in the next frame, so the armies move at once
    /// and nobody keeps marching to a zone that is already settled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleDirector : MonoBehaviour
    {
        [Header("Planning")]
        [Tooltip("Seconds between two plans of the same legion.")]
        [SerializeField, Min(0.2f)] private float _planInterval = 2f;

        [Tooltip("How commanders value the zones.")]
        [SerializeField] private CommanderSettings _settings = new CommanderSettings();

        private static readonly Dictionary<LegionDefinition, LegionCommander> _commanders = new Dictionary<LegionDefinition, LegionCommander>();
        private static readonly List<LegionCommander> _order = new List<LegionCommander>();
        private static CommanderSettings _activeSettings;

        private int _nextCommander;
        private float _nextPlanTime;
        private bool _isReplanRequested;

        private void Awake() => _activeSettings = _settings;

        private void OnDestroy() => ResetState();

        private void OnEnable()
        {
            CaptureZone.AnyOwnerChanged += HandleOwnerChanged;
            MatchState.Started += RequestReplan;
        }

        private void OnDisable()
        {
            CaptureZone.AnyOwnerChanged -= HandleOwnerChanged;
            MatchState.Started -= RequestReplan;
        }

        /// <summary>
        /// O(l * u * z log(u * z)) on a re-plan request for l legions (at most 6), otherwise one legion per interval; allocates nothing.
        /// </summary>
        private void Update()
        {
            if (_order.Count == 0)
                return;

            if (_isReplanRequested)
            {
                _isReplanRequested = false;

                for (int i = 0; i < _order.Count; i++)
                    _order[i].Plan(CaptureZone.ActiveZones);

                _nextPlanTime = Time.time + _planInterval / _order.Count;
                return;
            }

            if (Time.time < _nextPlanTime)
                return;

            _nextCommander %= _order.Count;
            _order[_nextCommander].Plan(CaptureZone.ActiveZones);
            _nextCommander++;
            _nextPlanTime = Time.time + _planInterval / _order.Count;
        }

        private void HandleOwnerChanged(CaptureZone zone, LegionDefinition previous, LegionDefinition current) => RequestReplan();

        private void RequestReplan() => _isReplanRequested = true;

        public static void Register(UnitBrain unit)
        {
            LegionDefinition legion = unit.Legion;

            if (legion == null)
                return;

            if (!_commanders.TryGetValue(legion, out LegionCommander commander))
            {
                commander = new LegionCommander(legion, _activeSettings ?? new CommanderSettings());
                _commanders.Add(legion, commander);
                _order.Add(commander);
            }

            commander.Register(unit);
        }

        public static void Unregister(UnitBrain unit)
        {
            LegionDefinition legion = unit.Legion;

            if (legion != null && _commanders.TryGetValue(legion, out LegionCommander commander))
                commander.Unregister(unit);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            _commanders.Clear();
            _order.Clear();
            _activeSettings = null;
        }
    }
}
