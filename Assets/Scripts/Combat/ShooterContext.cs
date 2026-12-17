using PrismConflict.Legions;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Who fires a shot or throws a grenade: the unit that gets the kill credit, its legion, its stats and its physics layer.
    /// </summary>
    public readonly struct ShooterContext
    {
        public ShooterContext(GameObject instigator, LegionDefinition legion, IStatProvider stats, int layer)
        {
            Instigator = instigator;
            Legion = legion;
            Stats = stats;
            Layer = layer;
        }

        public GameObject Instigator { get; }
        public LegionDefinition Legion { get; }
        public IStatProvider Stats { get; }
        public int Layer { get; }

        /// <summary>
        /// Builds the context from a unit's legion member and stats.
        /// </summary>
        public static ShooterContext From(GameObject unit)
        {
            LegionDefinition legion = unit.TryGetComponent(out ILegionMember member) ? member.Legion : null;
            unit.TryGetComponent(out IStatProvider stats);
            return new ShooterContext(unit, legion, stats, unit.layer);
        }
    }
}
