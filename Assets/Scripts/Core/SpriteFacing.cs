using UnityEngine;

namespace PrismConflict.Core
{
    /// <summary>
    /// The game's sprites are drawn facing up while angles are measured from the right, so every aimed sprite turns by the same offset.
    /// </summary>
    public static class SpriteFacing
    {
        public const float ForwardOffset = -90f;

        /// <summary>
        /// Rotation that points an upward-drawn sprite along the given angle in degrees.
        /// </summary>
        public static Quaternion Toward(float angle) => Quaternion.Euler(0f, 0f, angle + ForwardOffset);

        /// <summary>
        /// Rotation that points an upward-drawn sprite along the given direction.
        /// </summary>
        public static Quaternion Toward(Vector2 direction) => Toward(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }
}
