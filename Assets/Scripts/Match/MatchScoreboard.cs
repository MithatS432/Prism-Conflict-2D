using System.Collections.Generic;
using PrismConflict.Combat;
using PrismConflict.Legions;
using PrismConflict.Units;
using PrismConflict.Zones;

namespace PrismConflict.Match
{
    /// <summary>
    /// Counts the enemy soldiers and tanks each legion destroys while the match runs and, at the end, the zones each one holds.
    /// A kill is O(1). The final standings are built once in O(m + l * z + l log l) for m roster members, l legions and z zones.
    /// </summary>
    public sealed class MatchScoreboard
    {
        private static readonly IComparer<LegionResult> _byStanding = Comparer<LegionResult>.Create(CompareStanding);

        private readonly Dictionary<LegionDefinition, LegionResult> _results = new Dictionary<LegionDefinition, LegionResult>();

        public void StartCounting()
        {
            _results.Clear();
            Health.AnyDied -= HandleAnyDied;
            Health.AnyDied += HandleAnyDied;
        }

        public void StopCounting() => Health.AnyDied -= HandleAnyDied;

        /// <summary>
        /// Writes every legion in the match, best first: most zones, then most kills, then most tanks destroyed.
        /// </summary>
        public void FillStandings(List<LegionResult> standings)
        {
            standings.Clear();
            IReadOnlyList<ILegionMember> members = LegionRoster.AllMembers;

            for (int i = 0; i < members.Count; i++)
                if (members[i].Legion != null)
                    ResultOf(members[i].Legion);

            foreach (LegionResult result in _results.Values)
            {
                result.SetZonesCaptured(CountZones(result.Legion));
                standings.Add(result);
            }

            standings.Sort(_byStanding);
        }

        private void HandleAnyDied(Health victim, DamageInfo damage)
        {
            if (damage.Source == null
                || !damage.Source.TryGetComponent(out ILegionMember killer)
                || !victim.TryGetComponent(out ILegionMember fallen)
                || !CombatRules.AreEnemies(killer.Legion, fallen.Legion))
                return;

            bool isTank = victim.TryGetComponent(out IUnitKindSource kind) && kind.Kind == UnitKind.Vehicle;
            ResultOf(killer.Legion).AddKill(isTank);
        }

        private LegionResult ResultOf(LegionDefinition legion)
        {
            if (!_results.TryGetValue(legion, out LegionResult result))
            {
                result = new LegionResult(legion);
                _results.Add(legion, result);
            }

            return result;
        }

        private static int CountZones(LegionDefinition legion)
        {
            int count = 0;
            IReadOnlyList<CaptureZone> zones = CaptureZone.ActiveZones;

            for (int i = 0; i < zones.Count; i++)
                if (zones[i].Owner == legion)
                    count++;

            return count;
        }

        private static int CompareStanding(LegionResult first, LegionResult second)
        {
            int byZones = second.ZonesCaptured.CompareTo(first.ZonesCaptured);

            if (byZones != 0)
                return byZones;

            int byKills = second.TotalKills.CompareTo(first.TotalKills);
            return byKills != 0 ? byKills : second.TanksKilled.CompareTo(first.TanksKilled);
        }
    }
}
