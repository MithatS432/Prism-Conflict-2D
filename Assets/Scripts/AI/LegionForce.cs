using System;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Starting army of one legion: where it spawns and which units it brings.
    /// </summary>
    [Serializable]
    public sealed class LegionForce
    {
        [Tooltip("Legion these units fight for.")]
        [SerializeField] private LegionDefinition _legion;

        [Tooltip("Spawn point of the legion. Units appear on free spots around it.")]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Unit prefabs and how many of each, for example 5 assault, 5 shotgun, 5 SMG soldiers and one of each tank.")]
        [SerializeField] private UnitGroup[] _units = Array.Empty<UnitGroup>();

        public LegionDefinition Legion => _legion;
        public Transform SpawnPoint => _spawnPoint;
        public UnitGroup[] Units => _units;
    }

    /// <summary>
    /// A unit prefab and how many copies to spawn.
    /// </summary>
    [Serializable]
    public struct UnitGroup
    {
        [Tooltip("Unit prefab to spawn.")]
        [SerializeField] private GameObject _prefab;

        [Tooltip("How many to spawn.")]
        [SerializeField, Min(0)] private int _count;

        public GameObject Prefab => _prefab;
        public int Count => _count;
    }
}
