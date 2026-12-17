using System;
using PrismConflict.Units;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Fills an image by current / maximum of a resource such as health or stamina. Only the part of the image between the
    /// fill range ends moves, so an icon or empty margin in the sprite stays as it is. An optional trail image behind the
    /// fill keeps showing what was just lost for a moment, then shrinks down to the fill.
    /// </summary>
    [Serializable]
    public sealed class ResourceBar
    {
        [Tooltip("Image with Image Type Filled.")]
        [SerializeField] private Image _fillImage;

        [Tooltip("Fill amounts of the image at an empty and at a full resource. Use them to skip an icon or the transparent margins of the sprite, for example 0.31 to 0.82.")]
        [SerializeField] private Vector2 _fillRange = new Vector2(0f, 1f);

        [Header("Loss Trail")]
        [Tooltip("Optional filled image drawn behind the fill. It holds the lost part for a moment, then shrinks to the fill. Leave empty for no trail.")]
        [SerializeField] private Image _trailImage;

        [Tooltip("Seconds the trail waits after the last loss before it starts to shrink.")]
        [SerializeField, Min(0f)] private float _trailDelay = 0.45f;

        [Tooltip("Share of the full bar the trail shrinks per second.")]
        [SerializeField, Min(0.01f)] private float _trailSpeed = 0.7f;

        private IResourcePool _source;
        private float _fraction;
        private float _trailFraction;
        private float _trailWaitUntil;

        public void Bind(IResourcePool source)
        {
            Unbind();
            _source = source;

            if (_source == null)
                return;

            _source.Changed += HandleChanged;
            HandleChanged(_source.Current, _source.Max);
            SetTrail(_fraction);
        }

        public void Unbind()
        {
            if (_source != null)
                _source.Changed -= HandleChanged;

            _source = null;
        }

        /// <summary>
        /// Shrinks the trail toward the fill once its delay has passed. Call every frame; O(1) and free when nothing is lost.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_trailImage == null || _trailFraction <= _fraction || Time.time < _trailWaitUntil)
                return;

            SetTrail(Mathf.MoveTowards(_trailFraction, _fraction, _trailSpeed * deltaTime));
        }

        private void HandleChanged(float current, float max)
        {
            _fraction = max > 0f ? current / max : 0f;

            if (_fillImage != null)
                _fillImage.fillAmount = ToFill(_fraction);

            if (_fraction >= _trailFraction)
                SetTrail(_fraction);
            else
                _trailWaitUntil = Time.time + _trailDelay;
        }

        private void SetTrail(float fraction)
        {
            _trailFraction = fraction;

            if (_trailImage != null)
                _trailImage.fillAmount = ToFill(fraction);
        }

        private float ToFill(float fraction) => Mathf.Lerp(_fillRange.x, _fillRange.y, fraction);
    }
}
