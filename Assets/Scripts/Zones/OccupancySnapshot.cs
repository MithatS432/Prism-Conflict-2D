using PrismConflict.Legions;

namespace PrismConflict.Zones
{
    /// <summary>
    /// Who is inside a zone on this frame. The legion with the most units leads; its advantage over the runner-up
    /// decides how fast it captures. Equal counts at the top mean the zone is contested and nothing changes.
    /// </summary>
    public readonly struct OccupancySnapshot
    {
        public OccupancySnapshot(LegionDefinition leadingLegion, int leaderCount, int runnerUpCount, int totalCount, float bestCaptureSpeed)
        {
            LeadingLegion = leadingLegion;
            LeaderCount = leaderCount;
            RunnerUpCount = runnerUpCount;
            TotalCount = totalCount;
            BestCaptureSpeed = bestCaptureSpeed;
        }

        public LegionDefinition LeadingLegion { get; }
        public int LeaderCount { get; }
        public int RunnerUpCount { get; }
        public int TotalCount { get; }
        public float BestCaptureSpeed { get; }

        public bool IsEmpty => TotalCount == 0;
        public bool IsContested => TotalCount > 0 && LeadingLegion == null;

        /// <summary>
        /// Share of the leader's advantage: (leader - runner-up) / everyone inside. 5 / 3 / 2 gives 0.2, a lone legion gives 1.
        /// </summary>
        public float Dominance => TotalCount > 0 && LeadingLegion != null ? (float)(LeaderCount - RunnerUpCount) / TotalCount : 0f;
    }
}
