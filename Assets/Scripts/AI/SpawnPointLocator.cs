using PrismConflict.Navigation;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Respawns a unit at the free spot closest to its legion's spawn point.
    /// </summary>
    public sealed class SpawnPointLocator : IRespawnLocator
    {
        private readonly SpawnPlacer _placer;
        private readonly Transform _spawnPoint;
        private readonly float _radius;
        private readonly float _gap;

        public SpawnPointLocator(SpawnPlacer placer, Transform spawnPoint, float radius, float gap)
        {
            _placer = placer;
            _spawnPoint = spawnPoint;
            _radius = radius;
            _gap = gap;
        }

        public Vector2 FindRespawnPosition(GameObject unit)
        {
            Vector2 origin = _spawnPoint.position;

            if (_placer != null && _placer.TryFindSpot(origin, _radius, _gap, null, out Vector2 spot))
                return spot;

            return origin;
        }
    }
}
