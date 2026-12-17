using PrismConflict.Legions;

namespace PrismConflict.Match
{
    /// <summary>
    /// One legion's line on the end-of-match board.
    /// </summary>
    public sealed class LegionResult
    {
        public LegionResult(LegionDefinition legion) => Legion = legion;

        public LegionDefinition Legion { get; }
        public int ZonesCaptured { get; private set; }
        public int SoldiersKilled { get; private set; }
        public int TanksKilled { get; private set; }
        public int TotalKills => SoldiersKilled + TanksKilled;

        public void AddKill(bool isTank)
        {
            if (isTank)
                TanksKilled++;
            else
                SoldiersKilled++;
        }

        public void SetZonesCaptured(int count) => ZonesCaptured = count;
    }
}
