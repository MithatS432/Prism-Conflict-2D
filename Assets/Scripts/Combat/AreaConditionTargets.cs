using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Finds the players and soldiers inside a circle for area conditions such as flash blindness and smoke dizziness.
    /// Vehicles are left out, and each unit is listed once even when it has several colliders.
    /// </summary>
    public static class AreaConditionTargets
    {
        private const int _maxColliders = 128;

        private static readonly Collider2D[] _overlaps = new Collider2D[_maxColliders];

        /// <summary>
        /// Replaces the contents of results with every living non-vehicle unit in the circle.
        /// O(c * k) for c colliders in the circle (at most 128) and k units found. Allocates nothing.
        /// </summary>
        public static void Collect(Vector2 center, float radius, List<ILegionMember> results)
        {
            results.Clear();
            ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(center, radius, filter, _overlaps);

            for (int i = 0; i < count; i++)
            {
                ILegionMember member = _overlaps[i].GetComponentInParent<ILegionMember>();

                if (member == null || member.Conditions == null || !member.IsAlive || IsVehicle(member) || results.Contains(member))
                    continue;

                results.Add(member);
            }
        }

        private static bool IsVehicle(ILegionMember member)
        {
            return member.Transform.TryGetComponent(out IUnitKindSource source) && source.Kind == UnitKind.Vehicle;
        }
    }
}
