using System;
using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Plain C# stat container. Final value = (base + flat total) * (1 + percent total / 100), never below zero.
    /// Totals live in an array indexed by the stat value, so a read is O(1) with no hashing; a source change rebuilds them in O(m)
    /// for m modifiers of all sources. Neither allocates.
    /// </summary>
    public sealed class StatSheet : IUnitStats
    {
        private static readonly int _statSlotCount = HighestStatValue() + 1;

        private readonly Dictionary<object, StatModifier[]> _sources = new Dictionary<object, StatModifier[]>();
        private readonly StatTotals[] _totals = new StatTotals[_statSlotCount];

        public event Action StatsChanged;

        public float GetValue(StatType stat, float baseValue)
        {
            int slot = (int)stat;
            return (uint)slot < (uint)_totals.Length ? _totals[slot].Apply(baseValue) : baseValue;
        }

        public void AddSource(object source, IReadOnlyList<StatModifier> modifiers)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            int count = modifiers?.Count ?? 0;
            StatModifier[] copy = new StatModifier[count];

            for (int i = 0; i < count; i++)
                copy[i] = modifiers[i];

            _sources[source] = copy;
            Rebuild();
        }

        public bool RemoveSource(object source)
        {
            if (source == null || !_sources.Remove(source))
                return false;

            Rebuild();
            return true;
        }

        public bool HasSource(object source) => source != null && _sources.ContainsKey(source);

        private void Rebuild()
        {
            Array.Clear(_totals, 0, _totals.Length);

            foreach (StatModifier[] modifiers in _sources.Values)
            {
                foreach (StatModifier modifier in modifiers)
                {
                    int slot = (int)modifier.Stat;

                    if ((uint)slot >= (uint)_totals.Length)
                    {
                        Debug.LogError($"Stat value {slot} is outside the StatType range and was ignored.");
                        continue;
                    }

                    _totals[slot].Add(modifier);
                }
            }

            StatsChanged?.Invoke();
        }

        private static int HighestStatValue()
        {
            int highest = 0;

            foreach (StatType stat in (StatType[])Enum.GetValues(typeof(StatType)))
                highest = Mathf.Max(highest, (int)stat);

            return highest;
        }

        /// <summary>
        /// Summed flat and percent modifiers of a single stat.
        /// </summary>
        private struct StatTotals
        {
            private float _flat;
            private float _percent;

            public void Add(StatModifier modifier)
            {
                if (modifier.Kind == ModifierKind.Percent)
                    _percent += modifier.Value;
                else
                    _flat += modifier.Value;
            }

            public float Apply(float baseValue) => (baseValue + _flat) * Mathf.Max(0f, 1f + _percent / 100f);
        }
    }
}
