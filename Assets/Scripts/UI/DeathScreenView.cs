using PrismConflict.Units;
using TMPro;
using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// Fades the death panel in while the player waits to respawn, counts down the seconds left and fades it out on respawn.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeathScreenView : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Display")]
        [Tooltip("Panel shown while the player is dead. A Canvas Group is added to it for fading when it has none.")]
        [SerializeField] private GameObject _panel;

        [Tooltip("Text that shows the countdown.")]
        [SerializeField] private TMP_Text _countdownText;

        [Tooltip("Countdown text. {0} is replaced with the seconds left.")]
        [SerializeField] private string _countdownFormat = "Respawning in {0} seconds";

        [Header("Fade")]
        [Tooltip("Seconds the panel takes to go from invisible to fully visible after the player dies.")]
        [SerializeField, Min(0f)] private float _fadeInDuration = 1f;

        [Tooltip("Seconds the panel takes to disappear after the player respawns.")]
        [SerializeField, Min(0f)] private float _fadeOutDuration = 0.35f;

        private UnitLifecycle _lifecycle;
        private CanvasGroup _panelGroup;
        private float _targetAlpha;
        private float _fadeProgress;
        private int _shownSeconds = -1;

        private void Awake()
        {
            if (_panel != null && !_panel.TryGetComponent(out _panelGroup))
                _panelGroup = _panel.AddComponent<CanvasGroup>();
        }

        private void OnEnable()
        {
            HideImmediately();

            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "the death screen never shows");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            Unbind();
        }

        private void Update()
        {
            UpdateFade(Time.deltaTime);

            if (_lifecycle == null || !_lifecycle.IsAwaitingRespawn)
                return;

            int seconds = Mathf.Max(1, Mathf.CeilToInt(_lifecycle.RespawnRemaining));

            if (seconds == _shownSeconds || _countdownText == null)
                return;

            _shownSeconds = seconds;
            _countdownText.text = string.Format(_countdownFormat, seconds);
        }

        private void Bind(BasePlayer player)
        {
            Unbind();

            if (!player.TryGetComponent(out _lifecycle))
                return;

            _lifecycle.DeathStarted += HandleDeath;
            _lifecycle.Respawned += HandleRespawn;
        }

        private void Unbind()
        {
            if (_lifecycle == null)
                return;

            _lifecycle.DeathStarted -= HandleDeath;
            _lifecycle.Respawned -= HandleRespawn;
            _lifecycle = null;
        }

        private void HandleDeath(DamageInfo damage)
        {
            _shownSeconds = -1;

            if (_panel == null)
                return;

            if (!_panel.activeSelf)
            {
                _fadeProgress = 0f;
                _panelGroup.alpha = 0f;
                _panel.SetActive(true);
            }

            _targetAlpha = 1f;
        }

        private void HandleRespawn() => _targetAlpha = 0f;

        /// <summary>
        /// Moves the fade evenly in time and eases it at both ends, so the panel reaches exactly full opacity without a hard stop.
        /// </summary>
        private void UpdateFade(float deltaTime)
        {
            if (_panelGroup == null || !_panel.activeSelf)
                return;

            float duration = _targetAlpha > _fadeProgress ? _fadeInDuration : _fadeOutDuration;
            _fadeProgress = duration > 0f ? Mathf.MoveTowards(_fadeProgress, _targetAlpha, deltaTime / duration) : _targetAlpha;
            _panelGroup.alpha = Mathf.SmoothStep(0f, 1f, _fadeProgress);

            if (_targetAlpha <= 0f && _fadeProgress <= 0f)
                _panel.SetActive(false);
        }

        private void HideImmediately()
        {
            _targetAlpha = 0f;
            _fadeProgress = 0f;

            if (_panel == null)
                return;

            _panelGroup.alpha = 0f;
            _panel.SetActive(false);
        }
    }
}
