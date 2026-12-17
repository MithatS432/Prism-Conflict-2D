using System;
using System.Collections.Generic;
using PrismConflict.Powers;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Legions
{
    /// <summary>
    /// Data of one legion: name, symbol color and the passive traits every unit of the legion receives, plus the super power of its player.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Legion Definition", fileName = "Legion")]
    public sealed class LegionDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name used in announcements and UI.")]
        [SerializeField] private string _displayName = "Legion";

        [Tooltip("Motto shown under the legion name.")]
        [SerializeField] private string _motto = string.Empty;

        [Tooltip("Color of the legion symbol. Used for captured zones and trophy texts.")]
        [SerializeField] private Color _themeColor = Color.white;

        [Header("Passive Traits")]
        [Tooltip("Bonuses and drawbacks every unit of this legion receives: the player, soldiers and tanks.")]
        [SerializeField] private StatModifier[] _passiveModifiers = Array.Empty<StatModifier>();

        [Header("Super Power")]
        [Tooltip("Power the player of this legion charges by killing enemy soldiers and tanks.")]
        [SerializeField] private SuperPowerDefinition _superPower;

        public string DisplayName => _displayName;
        public string Motto => _motto;
        public Color ThemeColor => _themeColor;
        public IReadOnlyList<StatModifier> PassiveModifiers => _passiveModifiers;
        public SuperPowerDefinition SuperPower => _superPower;
    }
}
