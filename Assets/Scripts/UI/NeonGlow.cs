using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Makes a glow image breathe like a neon tube in its own Image color. With a fill source it lights only as far as that image is filled.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class NeonGlow : MonoBehaviour
    {
        [Header("Pulse")]
        [Tooltip("Dimmest point of the pulse, as a fraction of full brightness.")]
        [SerializeField, Range(0f, 1f)] private float _minBrightness = 0.55f;

        [Tooltip("Pulses per second.")]
        [SerializeField, Min(0f)] private float _pulseRate = 0.6f;

        [Header("Boost")]
        [Tooltip("Dimmest point of the pulse while boosted, for example when the super power is ready.")]
        [SerializeField, Range(0f, 1f)] private float _boostedMinBrightness = 0.75f;

        [Tooltip("Pulses per second while boosted.")]
        [SerializeField, Min(0f)] private float _boostedPulseRate = 2.2f;

        [Header("Fill")]
        [Tooltip("Image whose fill the glow follows. Leave empty for a glow that is always whole.")]
        [SerializeField] private Image _fillSource;

        [Tooltip("Glow fill that lines up with an empty (x) and a full (y) source, for glow images padded wider than the source.")]
        [SerializeField] private Vector2 _fillRange = new Vector2(0f, 1f);

        [Tooltip("How far past the source's fill the light spills, as a fraction of the image.")]
        [SerializeField, Range(0f, 0.2f)] private float _fillSpill = 0.04f;

        private Image _image;
        private float _phase;

        public bool Boosted { get; set; }

        private void Awake() => _image = GetComponent<Image>();

        private void LateUpdate()
        {
            _phase = Mathf.Repeat(_phase + Time.unscaledDeltaTime * (Boosted ? _boostedPulseRate : _pulseRate), 1f);
            float wave = 0.5f + 0.5f * Mathf.Sin(_phase * 2f * Mathf.PI);
            _image.canvasRenderer.SetAlpha(Mathf.Lerp(Boosted ? _boostedMinBrightness : _minBrightness, 1f, wave));

            if (_fillSource != null)
                _image.fillAmount = _fillSource.fillAmount > 0f ? Mathf.Min(1f, Mathf.LerpUnclamped(_fillRange.x, _fillRange.y, _fillSource.fillAmount) + _fillSpill) : 0f;
        }
    }
}
