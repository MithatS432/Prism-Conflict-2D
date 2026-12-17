using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// One hit: how much damage, what kind, who caused it and, when known, the world point it came from.
    /// </summary>
    public readonly struct DamageInfo
    {
        public DamageInfo(float amount, DamageType type = DamageType.Generic, GameObject source = null)
            : this(amount, type, source, Vector2.zero, false)
        {
        }

        /// <summary>
        /// A hit that came from a known point, such as a blast center or the path of a bullet, so hit effects point away from it.
        /// </summary>
        public DamageInfo(float amount, DamageType type, GameObject source, Vector2 origin)
            : this(amount, type, source, origin, true)
        {
        }

        private DamageInfo(float amount, DamageType type, GameObject source, Vector2 origin, bool hasOrigin)
        {
            Amount = amount;
            Type = type;
            Source = source;
            Origin = origin;
            HasOrigin = hasOrigin;
        }

        public float Amount { get; }
        public DamageType Type { get; }
        public GameObject Source { get; }
        public Vector2 Origin { get; }
        public bool HasOrigin { get; }
    }
}
