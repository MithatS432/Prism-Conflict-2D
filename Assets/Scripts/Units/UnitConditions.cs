using System;
using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// Temporary conditions on a unit: blinded by a flash grenade (cannot aim, moves slowly), dizzy from smoke
    /// (staggers and aims badly) or cloaked (enemies cannot see it).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnitConditions : MonoBehaviour
    {
        private float _blindEndTime;
        private float _dizzyEndTime;
        private float _cloakEndTime;
        private bool _wasCloaked;

        public bool IsBlinded => Time.time < _blindEndTime;
        public bool IsDizzy => Time.time < _dizzyEndTime;
        public bool IsCloaked => Time.time < _cloakEndTime;
        public float BlindRemaining => Mathf.Max(0f, _blindEndTime - Time.time);

        public event Action<bool> CloakChanged;

        public void Blind(float duration)
        {
            if (duration > 0f)
                _blindEndTime = Mathf.Max(_blindEndTime, Time.time + duration);
        }

        public void MakeDizzy(float duration)
        {
            if (duration > 0f)
                _dizzyEndTime = Mathf.Max(_dizzyEndTime, Time.time + duration);
        }

        public void Cloak(float duration)
        {
            if (duration <= 0f)
                return;

            _cloakEndTime = Mathf.Max(_cloakEndTime, Time.time + duration);
            RefreshCloak();
        }

        /// <summary>
        /// Removes every condition, for example when the unit respawns.
        /// </summary>
        public void ClearAll()
        {
            _blindEndTime = 0f;
            _dizzyEndTime = 0f;
            _cloakEndTime = 0f;
            RefreshCloak();
        }

        private void Update() => RefreshCloak();

        private void RefreshCloak()
        {
            bool isCloaked = IsCloaked;

            if (isCloaked == _wasCloaked)
                return;

            _wasCloaked = isCloaked;
            CloakChanged?.Invoke(isCloaked);
        }
    }
}
