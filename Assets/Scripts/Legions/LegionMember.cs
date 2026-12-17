using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Legions
{
    /// <summary>
    /// Marks a unit as part of a legion. Applies the legion's passive traits and registers the unit so legion wide rewards reach it.
    /// Put it on players, soldiers and tanks.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnitStats))]
    public sealed class LegionMember : MonoBehaviour, ILegionMember
    {
        [Header("Identity")]
        [Tooltip("Legion this unit fights for. Its passive traits are applied while the unit is active.")]
        [SerializeField] private LegionDefinition _legion;

        private UnitStats _stats;
        private IDamageable _damageable;
        private UnitConditions _conditions;
        private Rigidbody2D _body;
        private bool _isJoined;

        public LegionDefinition Legion => _legion;
        public IUnitStats Stats => _stats;
        public bool CanCapture => IsAlive;
        public bool IsAlive => this != null && isActiveAndEnabled && (_damageable == null || !_damageable.IsDead);
        public Vector2 Position => transform.position;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public Transform Transform => transform;
        public IDamageable Damageable => _damageable;
        public UnitConditions Conditions => _conditions;

        private void Awake()
        {
            _stats = GetComponent<UnitStats>();
            TryGetComponent(out _damageable);
            TryGetComponent(out _conditions);
            TryGetComponent(out _body);
        }

        private void OnEnable() => Join();

        private void OnDisable() => Leave();

        /// <summary>
        /// Moves the unit to another legion at runtime, for example when a spawner decides its side.
        /// </summary>
        public void AssignLegion(LegionDefinition legion)
        {
            if (_legion == legion)
                return;

            Leave();
            _legion = legion;

            if (isActiveAndEnabled)
                Join();
        }

        private void Join()
        {
            if (_isJoined)
                return;

            if (_legion == null)
            {
                Debug.LogWarning($"{name} has no legion assigned, so it gets no legion traits or zone rewards.", this);
                return;
            }

            _stats.AddSource(_legion, _legion.PassiveModifiers);
            LegionRoster.Register(this);
            _isJoined = true;
        }

        private void Leave()
        {
            if (!_isJoined)
                return;

            LegionRoster.Unregister(this);
            _stats.RemoveSource(_legion);
            _isJoined = false;
        }
    }
}
