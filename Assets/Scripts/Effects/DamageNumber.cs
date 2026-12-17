using PrismConflict.Units;
using TMPro;
using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// One floating damage number: it pops in, rises with a small sideways drift and fades out. Hits on the same unit that
    /// land right after it add to it. Driven by its spawner, which reuses it from a pool.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DamageNumber : MonoBehaviour
    {
        private const float _popShare = 0.15f;

        [Header("Parts")]
        [Tooltip("World text that shows the number.")]
        [SerializeField] private TMP_Text _text;

        [Header("Motion")]
        [Tooltip("Seconds the number stays on screen.")]
        [SerializeField, Min(0.1f)] private float _lifetime = 0.9f;

        [Tooltip("World units the number rises over its lifetime.")]
        [SerializeField, Min(0f)] private float _riseDistance = 1f;

        [Tooltip("Scale at the moment it appears, settling to 1 right after.")]
        [SerializeField, Min(1f)] private float _popScale = 1.5f;

        [Tooltip("Share of the lifetime, from the end, spent fading out.")]
        [SerializeField, Range(0.05f, 1f)] private float _fadeShare = 0.4f;

        private Health _target;
        private float _amount;
        private Vector3 _start;
        private float _drift;
        private float _age;

        public void Play(Health target, Vector3 position, float amount, Color color, float drift)
        {
            _target = target;
            _amount = amount;
            _start = position;
            _drift = drift;
            _age = 0f;
            _text.color = color;
            ShowAmount();
            Apply(0f);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Adds a hit on the same unit that lands within the window after this number appeared, and pops it again.
        /// </summary>
        public bool TryAdd(Health target, float amount, float window)
        {
            if (target != _target || _age > window)
                return false;

            _amount += amount;
            _age = 0f;
            ShowAmount();
            Apply(0f);
            return true;
        }

        /// <summary>
        /// Advances the animation. Returns false once the number has faded out.
        /// </summary>
        public bool Tick(float deltaTime)
        {
            _age += deltaTime;

            if (_age >= _lifetime)
                return false;

            Apply(_age / _lifetime);
            return true;
        }

        private void ShowAmount() => _text.SetText("-{0}", Mathf.Max(1, Mathf.RoundToInt(_amount)));

        private void Apply(float progress)
        {
            float rise = 1f - (1f - progress) * (1f - progress);
            transform.SetPositionAndRotation(_start + new Vector3(_drift * progress, _riseDistance * rise, 0f), Quaternion.identity);
            transform.localScale = Vector3.one * Mathf.Lerp(_popScale, 1f, Mathf.Clamp01(progress / _popShare));
            _text.alpha = Mathf.Clamp01((1f - progress) / _fadeShare);
        }
    }
}
