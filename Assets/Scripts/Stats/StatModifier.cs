using System;
using System.Globalization;
using UnityEngine;

namespace PrismConflict.Stats
{
    /// <summary>
    /// One change to one stat, for example +15% Movement Speed or +25 Maximum Health.
    /// </summary>
    [Serializable]
    public struct StatModifier
    {
        [Tooltip("Stat affected by this modifier.")]
        [SerializeField] private StatType _stat;

        [Tooltip("Flat adds the value to the base. Percent scales the total by the value in percent.")]
        [SerializeField] private ModifierKind _kind;

        [Tooltip("Positive values increase the stat, negative values decrease it.")]
        [SerializeField] private float _value;

        public StatModifier(StatType stat, ModifierKind kind, float value)
        {
            _stat = stat;
            _kind = kind;
            _value = value;
        }

        public StatType Stat => _stat;
        public ModifierKind Kind => _kind;
        public float Value => _value;

        /// <summary>
        /// Text used by UI, for example "+20% Weapon Damage" or "-20% Stamina Consumption".
        /// </summary>
        public string ToDisplayString()
        {
            string sign = _value >= 0f ? "+" : "-";
            string amount = Mathf.Abs(_value).ToString("0.##", CultureInfo.InvariantCulture);
            string unit = _kind == ModifierKind.Percent ? "%" : string.Empty;
            return $"{sign}{amount}{unit} {_stat.ToDisplayName()}";
        }

        public override string ToString() => ToDisplayString();
    }
}
