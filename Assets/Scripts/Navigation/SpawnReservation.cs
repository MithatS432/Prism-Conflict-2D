using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// A spot already handed out to a unit of the given radius.
    /// </summary>
    public readonly struct SpawnReservation
    {
        public SpawnReservation(Vector2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }

        public Vector2 Position { get; }
        public float Radius { get; }
    }
}
