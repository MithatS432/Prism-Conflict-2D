using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Rolls the camera back and forth like a drunk view while the player is dizzy from smoke.
    /// The sway eases in when the dizziness starts and quickly settles back to level when it ends. Put it on the main camera.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DizzyCameraSway : MonoBehaviour
    {
        private const float _secondaryFrequencyRatio = 2.3f;
        private const float _secondaryWeight = 0.35f;

        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Sway")]
        [Tooltip("Largest roll of the camera in degrees.")]
        [SerializeField, Range(0f, 45f)] private float _maxAngle = 14f;

        [Tooltip("Roll cycles per second.")]
        [SerializeField, Min(0.01f)] private float _frequency = 0.35f;

        [Tooltip("Seconds to reach the full sway after getting dizzy.")]
        [SerializeField, Min(0.01f)] private float _easeTime = 0.6f;

        [Tooltip("Seconds to settle back to level after the dizziness ends, for example when the player steps out of the smoke.")]
        [SerializeField, Min(0.01f)] private float _settleTime = 0.2f;

        private UnitConditions _conditions;
        private Quaternion _levelRotation;
        private float _strength;
        private float _phase;

        private void Awake() => _levelRotation = transform.rotation;

        private void OnEnable()
        {
            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "smoke never sways the camera");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            _conditions = null;
            _strength = 0f;
            transform.rotation = _levelRotation;
        }

        private void LateUpdate()
        {
            float target = _conditions != null && _conditions.IsDizzy ? 1f : 0f;

            if (_strength <= 0f && target <= 0f)
                return;

            float deltaTime = Time.deltaTime;
            _strength = Mathf.MoveTowards(_strength, target, deltaTime / (target > _strength ? _easeTime : _settleTime));
            _phase += deltaTime * _frequency * Mathf.PI * 2f;

            float wave = (Mathf.Sin(_phase) + _secondaryWeight * Mathf.Sin(_phase * _secondaryFrequencyRatio)) / (1f + _secondaryWeight);
            transform.rotation = _levelRotation * Quaternion.Euler(0f, 0f, wave * _maxAngle * _strength);
        }

        private void Bind(BasePlayer player)
        {
            if (!player.TryGetComponent(out _conditions))
                Debug.LogWarning($"{player.name} has no UnitConditions, so smoke cannot make it dizzy.", player);
        }
    }
}
