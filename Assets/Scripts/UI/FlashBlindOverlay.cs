using PrismConflict.Units;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Turns the screen white while the player is blinded by a flash grenade and fades it back as the blindness wears off.
    /// Put it on a full screen white image.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Image))]
    public sealed class FlashBlindOverlay : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Fade")]
        [Tooltip("Seconds at the end of the blindness during which the white fades away. Before that the screen stays fully white.")]
        [SerializeField, Min(0.01f)] private float _fadeOutDuration = 1.5f;

        [Tooltip("Opacity of the white at the strongest point.")]
        [SerializeField, Range(0f, 1f)] private float _maxOpacity = 1f;

        private Image _overlay;
        private UnitConditions _conditions;
        private float _shownOpacity = -1f;

        private void Awake()
        {
            _overlay = GetComponent<Image>();
            _overlay.raycastTarget = false;
        }

        private void OnEnable()
        {
            Show(0f);

            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "the flash blindness screen never shows");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            _conditions = null;
        }

        private void Update()
        {
            float opacity = _conditions != null ? Mathf.Clamp01(_conditions.BlindRemaining / _fadeOutDuration) * _maxOpacity : 0f;

            if (!Mathf.Approximately(opacity, _shownOpacity))
                Show(opacity);
        }

        private void Bind(BasePlayer player)
        {
            if (!player.TryGetComponent(out _conditions))
                Debug.LogWarning($"{player.name} has no UnitConditions, so flash grenades cannot blind it.", player);
        }

        private void Show(float opacity)
        {
            _shownOpacity = opacity;
            Color color = _overlay.color;
            color.a = opacity;
            _overlay.color = color;
            _overlay.enabled = opacity > 0f;
        }
    }
}
