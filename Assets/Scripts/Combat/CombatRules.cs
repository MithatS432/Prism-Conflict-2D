using PrismConflict.Legions;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Friend or foe rules. Units of the same legion never hurt each other; the physics layers already let allies
    /// and their bullets pass through each other.
    /// </summary>
    public static class CombatRules
    {
        public static bool AreEnemies(LegionDefinition first, LegionDefinition second) => first != null && second != null && first != second;

        /// <summary>
        /// Finds a living target behind the collider that the shooter is allowed to hurt.
        /// Objects without a legion can be hurt by anyone.
        /// </summary>
        public static bool CanDamage(in ShooterContext shooter, Collider2D collider, out IDamageable target)
        {
            target = collider.GetComponentInParent<IDamageable>();

            if (target == null || target.IsDead)
                return false;

            ILegionMember member = collider.GetComponentInParent<ILegionMember>();
            return member == null || member.Legion == null || shooter.Legion == null || member.Legion != shooter.Legion;
        }

        /// <summary>
        /// Filter for solid colliders that a body on the given layer can touch. Allies on the same layer and all triggers are skipped.
        /// </summary>
        public static ContactFilter2D CreateSolidFilter(int layer)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(layer));
            filter.useTriggers = false;
            return filter;
        }

        /// <summary>
        /// Filter for solid colliders on the given layers.
        /// </summary>
        public static ContactFilter2D CreateSolidFilter(LayerMask layers)
        {
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(layers);
            filter.useTriggers = false;
            return filter;
        }
    }
}
