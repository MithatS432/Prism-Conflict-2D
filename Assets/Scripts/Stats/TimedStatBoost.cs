using System;
using UnityEngine;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Modifiers that stay on a target for a limited time. Triggering again refreshes the timer.
    /// </summary>
    [Serializable]
    public sealed class TimedStatBoost
    {
        [Tooltip("Modifiers applied while the boost is active.")]
        [SerializeField] private StatModifier[] _modifiers;

        [Tooltip("Seconds the boost lasts after its latest trigger.")]
        [SerializeField, Min(0f)] private float _duration;

        private IStatModifiable _target;
        private float _endTime;

        public TimedStatBoost()
        {
        }

        public TimedStatBoost(float duration, params StatModifier[] modifiers)
        {
            _duration = duration;
            _modifiers = modifiers;
        }

        public bool IsActive => _target != null;

        public void Trigger(IStatModifiable target, float currentTime)
        {
            if (target == null)
                return;

            if (_target != null && _target != target)
                End();

            _target = target;
            _target.AddSource(this, _modifiers);
            _endTime = currentTime + _duration;
        }

        public void Tick(float currentTime)
        {
            if (_target != null && currentTime >= _endTime)
                End();
        }

        public void End()
        {
            if (_target == null)
                return;

            _target.RemoveSource(this);
            _target = null;
        }
    }
}
