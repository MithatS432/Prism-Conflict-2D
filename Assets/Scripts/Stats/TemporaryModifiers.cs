using System.Collections.Generic;
using UnityEngine;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Holds timed stat modifiers on a unit, for example from a super power. Applying the same source again refreshes its timer
    /// instead of stacking it. The component is added on demand and removes each source when its time is up.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TemporaryModifiers : MonoBehaviour
    {
        private readonly Dictionary<object, float> _endTimes = new Dictionary<object, float>();
        private readonly List<object> _expired = new List<object>();
        private IStatModifiable _target;

        /// <summary>
        /// Applies modifiers from a source to a unit for the given number of seconds.
        /// </summary>
        public static void Apply(GameObject unit, object source, IReadOnlyList<StatModifier> modifiers, float duration)
        {
            if (unit == null || source == null || modifiers == null || duration <= 0f)
                return;

            if (!unit.TryGetComponent(out TemporaryModifiers holder))
                holder = unit.AddComponent<TemporaryModifiers>();

            holder.Add(source, modifiers, duration);
        }

        private void Awake() => TryGetComponent(out _target);

        private void OnDisable() => ClearAll();

        private void Update()
        {
            float now = Time.time;

            foreach (KeyValuePair<object, float> entry in _endTimes)
                if (now >= entry.Value)
                    _expired.Add(entry.Key);

            foreach (object source in _expired)
            {
                _target.RemoveSource(source);
                _endTimes.Remove(source);
            }

            _expired.Clear();
        }

        private void Add(object source, IReadOnlyList<StatModifier> modifiers, float duration)
        {
            if (_target == null)
                return;

            if (!_endTimes.ContainsKey(source))
                _target.AddSource(source, modifiers);

            _endTimes[source] = Time.time + duration;
        }

        /// <summary>
        /// Removes every timed modifier now, for example when the unit dies and respawns.
        /// </summary>
        public void ClearAll()
        {
            foreach (object source in _endTimes.Keys)
                _target.RemoveSource(source);

            _endTimes.Clear();
        }
    }
}
