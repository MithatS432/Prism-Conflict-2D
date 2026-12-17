using System;
using System.Collections;
using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Navigation;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// When the match starts, spawns every legion's starting army on free spots around its spawn point, a few units per frame.
    /// Large units are placed first so soldiers fill the gaps around the tanks. It also gives every unit, the player included,
    /// a respawn spot near its own base.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LegionForceSpawner : MonoBehaviour
    {
        [Header("Sources")]
        [Tooltip("Spawner of the local player. The armies appear when the player spawns.")]
        [SerializeField] private GameStarter _gameStarter;

        [Tooltip("Grid used to find free, reachable spots.")]
        [SerializeField] private NavigationGrid _grid;

        [Header("Armies")]
        [Tooltip("Starting army of each legion.")]
        [SerializeField] private LegionForce[] _forces = Array.Empty<LegionForce>();

        [Header("Placement")]
        [Tooltip("Units spawned per frame, so the start of the match stays smooth.")]
        [SerializeField, Min(1)] private int _unitsPerFrame = 6;

        [Tooltip("Free space kept between neighbouring units when they spawn.")]
        [SerializeField, Min(0f)] private float _spawnGap = 0.35f;

        [Tooltip("Layers checked for units already standing on a spot.")]
        [SerializeField] private LayerMask _occupantLayers = ~0;

        [Tooltip("Parent of every spawned unit, to keep the hierarchy tidy. Created when empty.")]
        [SerializeField] private Transform _unitParent;

        private readonly List<SpawnReservation> _reservations = new List<SpawnReservation>(32);
        private readonly List<PendingUnit> _pending = new List<PendingUnit>(32);
        private SpawnPlacer _placer;
        private bool _hasStarted;

        public event Action ForcesSpawned;

        private void OnEnable()
        {
            LocalPlayerBinding.Subscribe(_gameStarter, HandlePlayerSpawned, this, "no legion armies spawn and the player has no respawn spot");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, HandlePlayerSpawned);
        }

        private void HandlePlayerSpawned(BasePlayer player)
        {
            EnsurePlacer();
            ConfigurePlayerRespawn(player);

            if (_hasStarted)
                return;

            _hasStarted = true;
            StartCoroutine(SpawnForces());
        }

        private void ConfigurePlayerRespawn(BasePlayer player)
        {
            LegionData selected = ChooseLegion.SelectedLegion;

            if (selected == null || selected.spawnPoint == null || !player.TryGetComponent(out UnitLifecycle lifecycle))
                return;

            float radius = UnitFootprint.MeasureRadius(player.gameObject);
            lifecycle.SetRespawnLocator(new SpawnPointLocator(_placer, selected.spawnPoint, radius, _spawnGap));
        }

        private IEnumerator SpawnForces()
        {
            if (_unitParent == null)
                _unitParent = new GameObject("Legion Forces").transform;

            int spawnedThisFrame = 0;

            foreach (LegionForce force in _forces)
            {
                if (force.Legion == null || force.SpawnPoint == null)
                    continue;

                CollectPending(force);
                _reservations.Clear();

                foreach (PendingUnit unit in _pending)
                {
                    Spawn(force, unit);

                    if (++spawnedThisFrame < _unitsPerFrame)
                        continue;

                    spawnedThisFrame = 0;
                    yield return null;
                }
            }

            _pending.Clear();
            _reservations.Clear();
            ForcesSpawned?.Invoke();
        }

        private void CollectPending(LegionForce force)
        {
            _pending.Clear();

            foreach (UnitGroup group in force.Units)
            {
                if (group.Prefab == null)
                    continue;

                float radius = UnitFootprint.MeasureRadius(group.Prefab);

                for (int i = 0; i < group.Count; i++)
                    _pending.Add(new PendingUnit(group.Prefab, radius));
            }

            _pending.Sort((first, second) => second.Radius.CompareTo(first.Radius));
        }

        private void Spawn(LegionForce force, PendingUnit unit)
        {
            Vector2 origin = force.SpawnPoint.position;

            if (_placer == null || !_placer.TryFindSpot(origin, unit.Radius, _spawnGap, _reservations, out Vector2 spot))
                spot = origin;

            _reservations.Add(new SpawnReservation(spot, unit.Radius));
            GameObject instance = Instantiate(unit.Prefab, new Vector3(spot.x, spot.y, 0f), Quaternion.identity, _unitParent);

            if (instance.TryGetComponent(out LegionMember member) && member.Legion != force.Legion)
                member.AssignLegion(force.Legion);

            if (instance.TryGetComponent(out UnitLifecycle lifecycle))
                lifecycle.SetRespawnLocator(new SpawnPointLocator(_placer, force.SpawnPoint, unit.Radius, _spawnGap));
        }

        private void EnsurePlacer()
        {
            if (_placer == null && _grid != null && _grid.IsBaked)
                _placer = new SpawnPlacer(_grid, _occupantLayers);
        }

        private readonly struct PendingUnit
        {
            public PendingUnit(GameObject prefab, float radius)
            {
                Prefab = prefab;
                Radius = radius;
            }

            public GameObject Prefab { get; }
            public float Radius { get; }
        }
    }
}
