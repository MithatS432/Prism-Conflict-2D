using System;
using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Stats;
using PrismConflict.Zones;
using TMPro;
using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// The reward texts of one zone on the trophies panel. Texts take the owning legion's color.
    /// </summary>
    [Serializable]
    public sealed class TrophyBoardEntry
    {
        [Tooltip("Zone whose rewards these texts describe.")]
        [SerializeField] private CaptureZone _zone;

        [Tooltip("One text per reward, in the same order as the rewards in the zone definition.")]
        [SerializeField] private TMP_Text[] _rewardTexts = new TMP_Text[0];

        private Color _unclaimedColor;
        private bool _syncTexts;

        public void Bind(Color unclaimedColor, bool syncTexts)
        {
            _unclaimedColor = unclaimedColor;
            _syncTexts = syncTexts;

            if (_zone == null)
                return;

            _zone.OwnerChanged += HandleOwnerChanged;
            Refresh();
        }

        public void Unbind()
        {
            if (_zone != null)
                _zone.OwnerChanged -= HandleOwnerChanged;
        }

        private void HandleOwnerChanged(CaptureZone zone, LegionDefinition previous, LegionDefinition current) => Refresh();

        private void Refresh()
        {
            Color color = _zone.Owner != null ? _zone.Owner.ThemeColor : _unclaimedColor;
            IReadOnlyList<StatModifier> rewards = _zone.Definition != null ? _zone.Definition.Rewards : Array.Empty<StatModifier>();

            for (int i = 0; i < _rewardTexts.Length; i++)
            {
                TMP_Text rewardText = _rewardTexts[i];

                if (rewardText == null)
                    continue;

                rewardText.color = color;

                if (_syncTexts && i < rewards.Count)
                    rewardText.text = rewards[i].ToDisplayString();
            }
        }
    }
}
