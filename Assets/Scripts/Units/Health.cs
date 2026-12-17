using System;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// Hit points with armor, explosive resistance and regeneration, all driven by the unit's stats.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable, IResourcePool
    {
        [Header("Health")]
        [Tooltip("Maximum health before stat modifiers.")]
        [SerializeField, Min(1f)] private float _baseMaxHealth = 100f;

        [Tooltip("Health restored per second before stat modifiers.")]
        [SerializeField, Min(0f)] private float _baseRegenerationPerSecond = 2f;

        [Tooltip("Seconds without taking damage before regeneration starts.")]
        [SerializeField, Min(0f)] private float _regenerationDelay = 4f;

        [Header("Defense")]
        [Tooltip("Armor before stat modifiers. Incoming damage is multiplied by 100 / (100 + armor).")]
        [SerializeField, Min(0f)] private float _baseArmor = 20f;

        [Header("Extra Scaling")]
        [Tooltip("Additional stats that multiply maximum health, for example Vehicle Durability on tanks.")]
        [SerializeField] private StatType[] _bonusMaxHealthStats = Array.Empty<StatType>();

        [Tooltip("Additional stats that multiply regeneration, for example Vehicle Repair Speed on tanks.")]
        [SerializeField] private StatType[] _bonusRegenerationStats = Array.Empty<StatType>();

        private IStatProvider _stats;
        private float _current;
        private float _max;
        private float _lastDamageTime = float.NegativeInfinity;
        private bool _isInitialized;

        public float Current => _current;
        public float Max => _max;
        public bool IsDead { get; private set; }

        public event Action<float, float> Changed;
        public event Action<DamageInfo, float> Damaged;
        public event Action Died;
        public event Action<DamageInfo> Killed;
        public event Action Revived;

        /// <summary>
        /// Raised whenever any unit dies, with the hit that killed it. Used for kill rewards such as the super power charge.
        /// </summary>
        public static event Action<Health, DamageInfo> AnyDied;

        /// <summary>
        /// Raised whenever any unit loses health, with the hit and the amount actually lost. Used for floating damage numbers.
        /// </summary>
        public static event Action<Health, DamageInfo, float> AnyDamaged;

        private void Awake()
        {
            TryGetComponent(out _stats);
            _max = CalculateMax();
            _current = _max;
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
            if (IsDead || _current >= _max || Time.time - _lastDamageTime < _regenerationDelay)
                return;

            Heal(ResolveRegeneration() * Time.deltaTime);
        }

        /// <summary>
        /// Applies armor and resistances, then removes health. Raises Damaged with the amount actually lost.
        /// </summary>
        public void TakeDamage(DamageInfo damage)
        {
            if (IsDead || damage.Amount <= 0f)
                return;

            float applied = Mathf.Min(_current, Mitigate(damage));
            _current -= applied;
            _lastDamageTime = Time.time;

            Damaged?.Invoke(damage, applied);
            AnyDamaged?.Invoke(this, damage, applied);
            NotifyChanged();

            if (_current <= 0f)
                Die(damage);
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f || _current >= _max)
                return;

            _current = Mathf.Min(_max, _current + amount);
            NotifyChanged();
        }

        private float Mitigate(DamageInfo damage)
        {
            float armor = Mathf.Max(0f, _stats.Resolve(StatType.Armor, _baseArmor));
            float amount = damage.Amount * 100f / (100f + armor);

            if (damage.Type == DamageType.Explosive)
                amount *= Mathf.Max(0f, _stats.Resolve(StatType.ExplosiveDamageTaken, 1f));

            return amount;
        }

        /// <summary>
        /// Brings a dead unit back with full health.
        /// </summary>
        public void Revive()
        {
            _max = CalculateMax();
            _current = _max;
            _lastDamageTime = float.NegativeInfinity;
            IsDead = false;
            NotifyChanged();
            Revived?.Invoke();
        }

        private float CalculateMax() => Mathf.Max(1f, ApplyBonusStats(_stats.Resolve(StatType.MaxHealth, _baseMaxHealth), _bonusMaxHealthStats));

        private float ResolveRegeneration() => ApplyBonusStats(_stats.Resolve(StatType.HealthRegeneration, _baseRegenerationPerSecond), _bonusRegenerationStats);

        private float ApplyBonusStats(float value, StatType[] bonusStats)
        {
            if (bonusStats == null)
                return value;

            foreach (StatType stat in bonusStats)
                value = _stats.Resolve(stat, value);

            return value;
        }

        private void HandleStatsChanged()
        {
            float previousMax = _max;
            _max = CalculateMax();

            if (!_isInitialized)
                return;

            if (_max > previousMax && !IsDead)
                _current += _max - previousMax;

            _current = Mathf.Min(_current, _max);
            NotifyChanged();
        }

        private void Die(DamageInfo damage)
        {
            IsDead = true;
            Died?.Invoke();
            Killed?.Invoke(damage);
            AnyDied?.Invoke(this, damage);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticEvents()
        {
            AnyDied = null;
            AnyDamaged = null;
        }

        private void NotifyChanged() => Changed?.Invoke(_current, _max);
    }
}
