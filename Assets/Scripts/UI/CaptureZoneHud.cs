using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// HUD row that shows the capture progress of every zone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaptureZoneHud : MonoBehaviour
    {
        [Header("Indicators")]
        [Tooltip("One entry per zone.")]
        [SerializeField] private CaptureZoneIndicator[] _indicators = new CaptureZoneIndicator[0];

        [Header("Style")]
        [Tooltip("Fill color while no legion is filling a zone.")]
        [SerializeField] private Color _neutralColor = Color.white;

        [Tooltip("Hides a zone indicator until some legion starts capturing that zone.")]
        [SerializeField] private bool _hideNeutralIndicators = true;

        private void OnEnable()
        {
            foreach (CaptureZoneIndicator indicator in _indicators)
                indicator.Bind(_neutralColor, _hideNeutralIndicators);
        }

        private void OnDisable()
        {
            foreach (CaptureZoneIndicator indicator in _indicators)
                indicator.Unbind();
        }
    }
}
