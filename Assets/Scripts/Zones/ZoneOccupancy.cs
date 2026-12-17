using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Stats;

namespace PrismConflict.Zones
{
    /// <summary>
    /// Tracks the legion members standing inside a zone and counts them per legion.
    /// Counts colliders per member so units with several colliders are handled.
    /// </summary>
    public sealed class ZoneOccupancy
    {
        private readonly Dictionary<ILegionMember, int> _colliderCounts = new Dictionary<ILegionMember, int>();
        private readonly Dictionary<LegionDefinition, LegionTally> _tallies = new Dictionary<LegionDefinition, LegionTally>();
        private readonly List<ILegionMember> _staleMembers = new List<ILegionMember>();

        public void Enter(ILegionMember member)
        {
            _colliderCounts.TryGetValue(member, out int count);
            _colliderCounts[member] = count + 1;
        }

        public void Exit(ILegionMember member)
        {
            if (!_colliderCounts.TryGetValue(member, out int count))
                return;

            if (count <= 1)
                _colliderCounts.Remove(member);
            else
                _colliderCounts[member] = count - 1;
        }

        /// <summary>
        /// Counts the members that can capture right now per legion, finds the leader and the runner-up, and forgets destroyed members.
        /// O(m + l) for m members inside the zone and l legions present (at most 6); allocates nothing.
        /// </summary>
        public OccupancySnapshot Evaluate()
        {
            _tallies.Clear();
            int totalCount = 0;

            foreach (ILegionMember member in _colliderCounts.Keys)
            {
                if (IsDestroyed(member))
                {
                    _staleMembers.Add(member);
                    continue;
                }

                if (!member.CanCapture || member.Legion == null)
                    continue;

                _tallies.TryGetValue(member.Legion, out LegionTally tally);
                _tallies[member.Legion] = tally.Add(member.Stats.GetValue(StatType.CaptureSpeed, 1f));
                totalCount++;
            }

            RemoveStaleMembers();
            return Summarize(totalCount);
        }

        private OccupancySnapshot Summarize(int totalCount)
        {
            LegionDefinition leader = null;
            LegionTally leaderTally = default;
            int runnerUpCount = 0;
            bool isTied = false;

            foreach (KeyValuePair<LegionDefinition, LegionTally> entry in _tallies)
            {
                int count = entry.Value.Count;

                if (count > leaderTally.Count)
                {
                    runnerUpCount = leaderTally.Count;
                    leader = entry.Key;
                    leaderTally = entry.Value;
                    isTied = false;
                }
                else if (count == leaderTally.Count)
                {
                    runnerUpCount = count;
                    isTied = true;
                }
                else if (count > runnerUpCount)
                {
                    runnerUpCount = count;
                }
            }

            return isTied
                ? new OccupancySnapshot(null, leaderTally.Count, runnerUpCount, totalCount, 0f)
                : new OccupancySnapshot(leader, leaderTally.Count, runnerUpCount, totalCount, leaderTally.BestCaptureSpeed);
        }

        private void RemoveStaleMembers()
        {
            foreach (ILegionMember member in _staleMembers)
                _colliderCounts.Remove(member);

            _staleMembers.Clear();
        }

        private static bool IsDestroyed(ILegionMember member) => member is UnityEngine.Object unityObject && unityObject == null;

        private readonly struct LegionTally
        {
            private LegionTally(int count, float bestCaptureSpeed)
            {
                Count = count;
                BestCaptureSpeed = bestCaptureSpeed;
            }

            public int Count { get; }
            public float BestCaptureSpeed { get; }

            public LegionTally Add(float captureSpeed) => new LegionTally(Count + 1, captureSpeed > BestCaptureSpeed ? captureSpeed : BestCaptureSpeed);
        }
    }
}
