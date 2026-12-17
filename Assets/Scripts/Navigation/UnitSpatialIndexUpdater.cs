using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Navigation
{
    /// <summary>
    /// Rebuilds the shared unit index once per frame before any unit thinks, so every brain reads the same snapshot.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-200)]
    public sealed class UnitSpatialIndexUpdater : MonoBehaviour
    {
        [Header("Area")]
        [Tooltip("World center of the indexed area.")]
        [SerializeField] private Vector2 _center = Vector2.zero;

        [Tooltip("World size of the indexed area. Units outside are stored in the edge buckets.")]
        [SerializeField] private Vector2 _size = new Vector2(66f, 62f);

        [Tooltip("Bucket size. About the typical query radius divided by two works well.")]
        [SerializeField, Min(0.5f)] private float _bucketSize = 4f;

        public static UnitSpatialIndex Index { get; private set; }

        private void Awake() => Index = new UnitSpatialIndex(_center, _size, _bucketSize);

        private void OnDestroy() => Index = null;

        private void Update() => Index.Rebuild(LegionRoster.AllMembers);
    }
}
