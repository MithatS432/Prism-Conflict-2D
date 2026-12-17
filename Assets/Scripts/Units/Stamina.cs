using System;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// Stamina spent by sprinting and abilities. Running out locks sprinting until stamina recovers past a threshold.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Stamina : MonoBehaviour, IResourcePool
    {
        [Header("Stamina")]
        [Tooltip("Maximum stamina before stat modifiers.")]
        [SerializeField, Min(1f)] private float _baseMaxStamina = 100f;

        [Tooltip("Stamina restored per second before stat modifiers.")]
        [SerializeField, Min(0f)] private float _baseRegenerationPerSecond = 20f;

        [Tooltip("Seconds after spending stamina before regeneration starts.")]
        [SerializeField, Min(0f)] private float _regenerationDelay = 1f;

        [Header("Sprint")]
        [Tooltip("Stamina spent per second of sprinting before stat modifiers.")]
        [SerializeField, Min(0f)] private float _baseSprintCostPerSecond = 25f;

        [Tooltip("After running out, sprinting unlocks again once stamina reaches this fraction of the maximum.")]
        [SerializeField, Range(0f, 1f)] private float _exhaustionRecoveryThreshold = 0.25f;

        private IStatProvider _stats;
        private float _current;
        private float _max;
        private float _lastSpendTime = float.NegativeInfinity;
        private bool _isInitialized;

        public float Current => _current;
        public float Max => _max;
        public bool IsExhausted { get; private set; }

        public event Action<float, float> Changed;

        private void Awake()
        {
            TryGetComponent(out _stats);
            _max = CalculateMax();
        }

        private void OnEnable()
        {
            if (_stats != null)
                _stats.StatsChanged += HandleStatsChanged;
        }

        private void OnDisable()
        {
            if (_stats != null)
                _stats.StatsChanged -= HandleStatsChanged;
        }

        private void Start()
        {
            _max = CalculateMax();
            _current = _max;
            _isInitialized = true;
            NotifyChanged();
        }

        private void Update()
        {
            if (_current >= _max || Time.time - _lastSpendTime < _regenerationDelay)
                return;

            float regeneration = _stats.Resolve(StatType.StaminaRegeneration, _baseRegenerationPerSecond);
            _current = Mathf.Min(_max, _current + regeneration * Time.deltaTime);

            if (IsExhausted && _current >= _max * _exhaustionRecoveryThreshold)
                IsExhausted = false;

            NotifyChanged();
        }

        /// <summary>
        /// Spends stamina for one sprint step. Returns false when the unit is too tired to sprint.
        /// </summary>
        public bool TryConsumeForSprint(float deltaTime)
        {
            if (IsExhausted)
                return false;

            float durationMultiplier = Mathf.Max(0.01f, _stats.Resolve(StatType.SprintDuration, 1f));
            Spend(GetCost(_baseSprintCostPerSecond * deltaTime) / durationMultiplier);
            return true;
        }

        /// <summary>
        /// Spends a fixed amount, for example for an ability. Spends nothing and returns false when there is not enough.
        /// </summary>
        public bool TryConsume(float amount)
        {
            float cost = GetCost(amount);

            if (IsExhausted || cost > _current)
                return false;

            Spend(cost);
            return true;
        }

        /// <summary>
        /// Fills stamina to the maximum and clears exhaustion, for example after a respawn.
        /// </summary>
        public void RestoreFull()
        {
            _max = CalculateMax();
            _current = _max;
            IsExhausted = false;
            NotifyChanged();
        }

        private float GetCost(float amount) => Mathf.Max(0f, amount * _stats.Resolve(StatType.StaminaConsumption, 1f));

        private void Spend(float cost)
        {
            if (cost <= 0f)
                return;

            _current = Mathf.Max(0f, _current - cost);
            _lastSpendTime = Time.time;

            if (_current <= 0f)
                IsExhausted = true;

            NotifyChanged();
        }

        private float CalculateMax() => Mathf.Max(1f, _stats.Resolve(StatType.MaxStamina, _baseMaxStamina));

        private void HandleStatsChanged()
        {
            float previousMax = _max;
            _max = CalculateMax();

            if (!_isInitialized)
                return;

            if (_max > previousMax)
                _current += _max - previousMax;

            _current = Mathf.Min(_current, _max);
            NotifyChanged();
        }

        private void NotifyChanged() => Changed?.Invoke(_current, _max);
    }
}
