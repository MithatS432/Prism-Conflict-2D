using PrismConflict.Combat;
using PrismConflict.Legions;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Everything a super power needs when it goes off: who used it, where they stand and where they aim.
    /// </summary>
    public readonly struct SuperPowerContext
    {
        public SuperPowerContext(GameObject user, LegionDefinition legion, IStatProvider stats, Vector2 origin, Vector2 aimPoint, MonoBehaviour runner)
        {
            User = user;
            Legion = legion;
            Stats = stats;
            Origin = origin;
            AimPoint = aimPoint;
            Runner = runner;
        }

        public GameObject User { get; }
        public LegionDefinition Legion { get; }
        public IStatProvider Stats { get; }
        public Vector2 Origin { get; }
        public Vector2 AimPoint { get; }

        /// <summary>
        /// Component that runs coroutines for powers that unfold over time.
        /// </summary>
        public MonoBehaviour Runner { get; }

        public ShooterContext Shooter => new ShooterContext(User, Legion, Stats, User.layer);

        /// <summary>
        /// Aim point limited to a maximum distance from the user.
        /// </summary>
        public Vector2 ClampedAim(float maxDistance) => Origin + Vector2.ClampMagnitude(AimPoint - Origin, maxDistance);
    }
}
