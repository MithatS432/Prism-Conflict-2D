using System;
using PrismConflict.Legions;
using PrismConflict.Zones;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Shows one zone's capture progress as a 360 degree fill in the color of the legion that is filling it.
    /// </summary>
    [Serializable]
    public sealed class CaptureZoneIndicator
    {
        [Tooltip("Zone shown by this indicator.")]
        [SerializeField] private CaptureZone _zone;

        [Tooltip("Image with Image Type Filled and Fill Method Radial 360.")]
        [SerializeField] private Image _fillImage;

        private Color _neutralColor;
        private bool _hideWhileNeutral;

        public void Bind(Color neutralColor, bool hideWhileNeutral)
        {
            _neutralColor = neutralColor;
            _hideWhileNeutral = hideWhileNeutral;

            if (_zone == null || _fillImage == null)
                return;

            _zone.ProgressChanged += HandleProgressChanged;
            _zone.OwnerChanged += HandleOwnerChanged;
            Refresh();
        }

        public void Unbind()
        {
            if (_zone == null)
                return;

            _zone.ProgressChanged -= HandleProgressChanged;
            _zone.OwnerChanged -= HandleOwnerChanged;
        }

        private void HandleProgressChanged(CaptureZone zone) => Refresh();

        private void HandleOwnerChanged(CaptureZone zone, LegionDefinition previous, LegionDefinition current) => Refresh();

        private void Refresh()
        {
            LegionDefinition legion = _zone.ProgressLegion;

            _fillImage.fillAmount = _zone.Progress;
            _fillImage.color = legion != null ? legion.ThemeColor : _neutralColor;

            if (_hideWhileNeutral)
                _fillImage.gameObject.SetActive(_zone.Progress > 0f || _zone.Owner != null);
        }
    }
}
