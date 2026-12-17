using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Legions
{
    /// <summary>
    /// Any unit that fights for a legion: the player, soldiers or tanks.
    /// </summary>
    public interface ILegionMember
    {
        LegionDefinition Legion { get; }
        IUnitStats Stats { get; }
        bool CanCapture { get; }
        bool IsAlive { get; }
        Vector2 Position { get; }
        Vector2 Velocity { get; }
        Transform Transform { get; }
        IDamageable Damageable { get; }
        UnitConditions Conditions { get; }
    }
}
