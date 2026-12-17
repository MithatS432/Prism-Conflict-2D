using System;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Runtime state of one carried weapon: loaded rounds, spare rounds, fire cooldown and reload timer.
    /// </summary>
    public sealed class WeaponState
    {
        private readonly bool _infiniteReserve;
        private float _nextFireTime;
        private float _reloadEndTime;

        public WeaponState(WeaponDefinition definition, bool infiniteReserve = false)
        {
            Definition = definition;
            _infiniteReserve = infiniteReserve;
            Refill();
        }

        public WeaponDefinition Definition { get; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool IsReloading { get; private set; }
        public bool HasInfiniteReserve => _infiniteReserve;
        public bool UsesMagazine => Definition.MagazineSize > 0;
        public bool NeedsReload => UsesMagazine && Magazine <= 0;

        public event Action Changed;

        /// <summary>
        /// Uses one shot if the cooldown has passed and a round is loaded. Returns false otherwise.
        /// </summary>
        public bool TryUse(float now, float fireRateMultiplier)
        {
            Tick(now);

            if (IsReloading || now < _nextFireTime || NeedsReload)
                return false;

            if (UsesMagazine)
                Magazine--;

            _nextFireTime = now + Definition.FireInterval / Mathf.Max(0.05f, fireRateMultiplier);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Starts a reload if the magazine is not full and spare rounds remain.
        /// </summary>
        public bool TryReload(float now, float reloadSpeedMultiplier)
        {
            if (!UsesMagazine || IsReloading || Magazine >= Definition.MagazineSize || (!_infiniteReserve && Reserve <= 0))
                return false;

            IsReloading = true;
            _reloadEndTime = now + Definition.ReloadTime / Mathf.Max(0.05f, reloadSpeedMultiplier);
            Changed?.Invoke();
            return true;
        }

        public void Tick(float now)
        {
            if (IsReloading && now >= _reloadEndTime)
                CompleteReload();
        }

        public void CancelReload()
        {
            if (!IsReloading)
                return;

            IsReloading = false;
            Changed?.Invoke();
        }

        /// <summary>
        /// Adds spare rounds. Returns false when the amount is not positive or the weapon never runs out of spare rounds.
        /// </summary>
        public bool TryAddReserve(int rounds)
        {
            if (rounds <= 0 || _infiniteReserve || !UsesMagazine)
                return false;

            Reserve += rounds;
            Changed?.Invoke();
            return true;
        }

        public void Refill()
        {
            Magazine = Definition.MagazineSize;
            Reserve = Definition.ReserveAmmo;
            IsReloading = false;
            _nextFireTime = 0f;
            Changed?.Invoke();
        }

        private void CompleteReload()
        {
            int needed = Definition.MagazineSize - Magazine;
            int loaded = _infiniteReserve ? needed : Mathf.Min(needed, Reserve);
            Magazine += loaded;

            if (!_infiniteReserve)
                Reserve -= loaded;

            IsReloading = false;
            Changed?.Invoke();
        }
    }
}
