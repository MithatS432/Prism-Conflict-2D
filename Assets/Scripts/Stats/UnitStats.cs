using System;
using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Gives a unit a stat sheet. Legion traits, zone rewards and temporary boosts all add their modifiers here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitStats : MonoBehaviour, IUnitStats
    {
        private readonly StatSheet _sheet = new StatSheet();

        public event Action StatsChanged
        {
            add => _sheet.StatsChanged += value;
            remove => _sheet.StatsChanged -= value;
        }

        public float GetValue(StatType stat, float baseValue) => _sheet.GetValue(stat, baseValue);

        public void AddSource(object source, IReadOnlyList<StatModifier> modifiers) => _sheet.AddSource(source, modifiers);

        public bool RemoveSource(object source) => _sheet.RemoveSource(source);

        public bool HasSource(object source) => _sheet.HasSource(source);
    }
}
