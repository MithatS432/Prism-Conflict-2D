using PrismConflict.Units;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Fills the round super power orb with the player's charge, briefly shows the "ready" text when it is full and makes the orb glow pulse harder while it stays ready.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SuperPowerView : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Display")]
        [Tooltip("Radial filled image that shows the charge.")]
        [SerializeField] private Image _fillImage;

        [Tooltip("Text object shown for a moment when the power is ready.")]
        [SerializeField] private GameObject _readyText;

        [Tooltip("Seconds the ready text stays on screen.")]
        [SerializeField, Min(0.1f)] private float _readyTextDuration = 2.5f;

        [Tooltip("Seconds the fill takes to catch up with the charge.")]
        [SerializeField, Min(0f)] private float _fillSmoothTime = 0.2f;

        [Header("Glow")]
        [Tooltip("Neon glow around the orb. It pulses harder while the power is ready.")]
        [SerializeField] private NeonGlow _orbGlow;

        private AbilityController _ability;
        private float _targetFill;
        private float _fillVelocity;
        private float _hideReadyTextTime;

        private void OnEnable()
        {
            if (_readyText != null)
                _readyText.SetActive(false);

            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "the super power bar never fills");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            Unbind();
        }

        private void Update()
        {
            if (_fillImage != null)
                _fillImage.fillAmount = Mathf.SmoothDamp(_fillImage.fillAmount, _targetFill, ref _fillVelocity, _fillSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            if (_readyText != null && _readyText.activeSelf && Time.unscaledTime >= _hideReadyTextTime)
                _readyText.SetActive(false);
        }

        private void Bind(BasePlayer player)
        {
            Unbind();

            if (!player.TryGetComponent(out _ability))
                return;

            _ability.ChargeChanged += ShowCharge;
            _ability.BecameReady += ShowReady;
            _ability.Activated += HideReady;
            ShowCharge(_ability.Charge);
        }

        private void Unbind()
        {
            if (_ability == null)
                return;

            _ability.ChargeChanged -= ShowCharge;
            _ability.BecameReady -= ShowReady;
            _ability.Activated -= HideReady;
            _ability = null;
        }

        private void ShowCharge(float charge)
        {
            _targetFill = charge;

            if (_orbGlow != null)
                _orbGlow.Boosted = _ability.IsReady;
        }

        private void ShowReady()
        {
            if (_readyText == null)
                return;

            _readyText.SetActive(true);
            _hideReadyTextTime = Time.unscaledTime + _readyTextDuration;
        }

        private void HideReady(PrismConflict.Powers.SuperPowerDefinition power)
        {
            if (_readyText != null)
                _readyText.SetActive(false);
        }
    }
}
