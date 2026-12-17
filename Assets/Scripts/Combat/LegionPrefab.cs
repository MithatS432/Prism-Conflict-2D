using System;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// A prefab variant for one legion, for example the red bullet for the Crimson Legion.
    /// </summary>
    [Serializable]
    public struct LegionPrefab
    {
        [Tooltip("Legion that uses this prefab.")]
        [SerializeField] private LegionDefinition _legion;

        [Tooltip("Prefab used by that legion.")]
        [SerializeField] private GameObject _prefab;

        public LegionDefinition Legion => _legion;
        public GameObject Prefab => _prefab;
    }
}
