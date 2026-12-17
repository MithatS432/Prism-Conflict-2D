using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Zones;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Strategy of one legion. It scores every capture zone, splits its living units between the best zones in proportion
    /// to their scores (largest remainder), then sends the closest units to each zone. Units already heading to a zone
    /// that still needs them keep their order, so the plan does not flicker.
    /// </summary>
    public sealed class LegionCommander
    {
        private static readonly IComparer<ZonePlan> _byScoreDescending = Comparer<ZonePlan>.Create((first, second) => second.Score.CompareTo(first.Score));
        private static readonly IComparer<Assignment> _byDistance = Comparer<Assignment>.Create((first, second) => first.DistanceSquared.CompareTo(second.DistanceSquared));

        private readonly List<UnitBrain> _units = new List<UnitBrain>();
        private readonly List<UnitBrain> _alive = new List<UnitBrain>();
        private readonly List<ZonePlan> _plans = new List<ZonePlan>();
        private readonly List<Assignment> _assignments = new List<Assignment>();
        private readonly HashSet<UnitBrain> _assigned = new HashSet<UnitBrain>();
        private readonly CommanderSettings _settings;

        public LegionCommander(LegionDefinition legion, CommanderSettings settings)
        {
            Legion = legion;
            _settings = settings;
        }

        public LegionDefinition Legion { get; }
        public int UnitCount => _units.Count;

        public void Register(UnitBrain unit)
        {
            if (!_units.Contains(unit))
                _units.Add(unit);
        }

        public void Unregister(UnitBrain unit) => _units.Remove(unit);

        /// <summary>
        /// Re-plans which units go to which zone. O(u * z log(u * z)) for u living units (about 18) and z zones (5); allocates nothing.
        /// </summary>
        public void Plan(IReadOnlyList<CaptureZone> zones)
        {
            CollectAlive(out Vector2 centroid);

            if (_alive.Count == 0 || zones.Count == 0)
                return;

            ScoreZones(zones, centroid);
            AllocateQuotas(_alive.Count);
            KeepCurrentOrders();
            AssignClosest();
        }

        private void CollectAlive(out Vector2 centroid)
        {
            _alive.Clear();
            centroid = Vector2.zero;

            foreach (UnitBrain unit in _units)
            {
                if (unit == null || !unit.IsAlive)
                    continue;

                _alive.Add(unit);
                centroid += unit.Position;
            }

            if (_alive.Count > 0)
                centroid /= _alive.Count;
        }

        private void ScoreZones(IReadOnlyList<CaptureZone> zones, Vector2 centroid)
        {
            _plans.Clear();

            for (int i = 0; i < zones.Count; i++)
            {
                CaptureZone zone = zones[i];

                if (zone == null || zone.Area == null)
                    continue;

                OccupancySnapshot occupancy = zone.Occupancy;
                bool isOurs = zone.Owner == Legion;
                bool isThreatened = isOurs && occupancy.LeadingLegion != null && occupancy.LeadingLegion != Legion;
                bool isOurProgress = !isOurs && zone.ProgressLegion == Legion && zone.Progress > 0f;

                float score = isOurs ? _settings.HoldValue : _settings.CaptureValue;

                if (isThreatened)
                    score += _settings.DefendBonus;

                if (isOurProgress)
                    score += _settings.FinishBonus;

                Vector2 center = zone.Area.bounds.center;
                score /= 1f + Vector2.Distance(centroid, center) / _settings.DistanceFalloff;
                _plans.Add(new ZonePlan(zone, center, score));
            }

            _plans.Sort(_byScoreDescending);

            if (_plans.Count > _settings.MaxObjectives)
                _plans.RemoveRange(_settings.MaxObjectives, _plans.Count - _settings.MaxObjectives);
        }

        private void AllocateQuotas(int unitCount)
        {
            float totalScore = 0f;

            foreach (ZonePlan plan in _plans)
                totalScore += plan.Score;

            if (totalScore <= 0f)
                return;

            int allocated = 0;

            for (int i = 0; i < _plans.Count; i++)
            {
                float exact = unitCount * _plans[i].Score / totalScore;
                int quota = Mathf.FloorToInt(exact);
                _plans[i] = _plans[i].WithQuota(quota, exact - quota);
                allocated += quota;
            }

            while (allocated < unitCount)
            {
                int best = 0;

                for (int i = 1; i < _plans.Count; i++)
                    if (_plans[i].Remainder > _plans[best].Remainder)
                        best = i;

                _plans[best] = _plans[best].WithQuota(_plans[best].Quota + 1, -1f);
                allocated++;
            }
        }

        private void KeepCurrentOrders()
        {
            _assigned.Clear();

            foreach (UnitBrain unit in _alive)
            {
                int planIndex = IndexOf(unit.ObjectiveZone);

                if (planIndex < 0 || _plans[planIndex].Quota <= 0)
                    continue;

                _plans[planIndex] = _plans[planIndex].WithQuota(_plans[planIndex].Quota - 1, _plans[planIndex].Remainder);
                _assigned.Add(unit);
            }
        }

        private void AssignClosest()
        {
            _assignments.Clear();

            foreach (UnitBrain unit in _alive)
            {
                if (_assigned.Contains(unit))
                    continue;

                for (int i = 0; i < _plans.Count; i++)
                    if (_plans[i].Quota > 0)
                        _assignments.Add(new Assignment(unit, i, (unit.Position - _plans[i].Center).sqrMagnitude));
            }

            _assignments.Sort(_byDistance);

            foreach (Assignment assignment in _assignments)
            {
                ZonePlan plan = _plans[assignment.PlanIndex];

                if (plan.Quota <= 0 || !_assigned.Add(assignment.Unit))
                    continue;

                _plans[assignment.PlanIndex] = plan.WithQuota(plan.Quota - 1, plan.Remainder);
                assignment.Unit.AssignObjective(plan.Zone);
            }
        }

        private int IndexOf(CaptureZone zone)
        {
            for (int i = 0; i < _plans.Count; i++)
                if (_plans[i].Zone == zone)
                    return i;

            return -1;
        }

        private readonly struct ZonePlan
        {
            public ZonePlan(CaptureZone zone, Vector2 center, float score, int quota = 0, float remainder = 0f)
            {
                Zone = zone;
                Center = center;
                Score = score;
                Quota = quota;
                Remainder = remainder;
            }

            public CaptureZone Zone { get; }
            public Vector2 Center { get; }
            public float Score { get; }
            public int Quota { get; }
            public float Remainder { get; }

            public ZonePlan WithQuota(int quota, float remainder) => new ZonePlan(Zone, Center, Score, quota, remainder);
        }

        private readonly struct Assignment
        {
            public Assignment(UnitBrain unit, int planIndex, float distanceSquared)
            {
                Unit = unit;
                PlanIndex = planIndex;
                DistanceSquared = distanceSquared;
            }

            public UnitBrain Unit { get; }
            public int PlanIndex { get; }
            public float DistanceSquared { get; }
        }
    }
}
