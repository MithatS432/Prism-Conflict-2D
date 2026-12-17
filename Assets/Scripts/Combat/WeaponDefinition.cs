using System;
using PrismConflict.Audio;
using PrismConflict.Legions;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// Everything about one gun: projectiles per legion, damage, fire rate, spread, ammo, sounds and effect slots.
    /// Used by the player, soldiers, tanks, drones and turrets.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Weapon Definition", fileName = "Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name shown in the UI.")]
        [SerializeField] private string _displayName = "Weapon";

        [Tooltip("Icon shown in the weapon HUD.")]
        [SerializeField] private Sprite _icon;

        [Header("Projectile")]
        [Tooltip("Projectile prefab for each legion. The first entry is used for legions without their own.")]
        [SerializeField] private LegionPrefab[] _projectiles = Array.Empty<LegionPrefab>();

        [Tooltip("Projectile speed in units per second.")]
        [SerializeField, Min(0.1f)] private float _projectileSpeed = 24f;

        [Tooltip("Seconds a projectile flies before it disappears.")]
        [SerializeField, Min(0.05f)] private float _projectileLifetime = 0.6f;

        [Tooltip("Thickness used when checking what the projectile hits.")]
        [SerializeField, Min(0.01f)] private float _projectileRadius = 0.08f;

        [Tooltip("Size of the projectile compared to its prefab. 1 keeps the prefab's size, 0.5 halves it.")]
        [SerializeField, Min(0.01f)] private float _projectileScale = 1f;

        [Header("Damage")]
        [Tooltip("Damage of one projectile before stat modifiers.")]
        [SerializeField, Min(0f)] private float _damage = 15f;

        [Tooltip("Kind of damage, Explosive is reduced by explosive resistance.")]
        [SerializeField] private DamageType _damageType = DamageType.Bullet;

        [Tooltip("Stats that multiply the damage, for example Weapon Damage, or Heavy Weapon Damage for tank guns.")]
        [SerializeField] private StatType[] _damageStats = { StatType.WeaponDamage };

        [Tooltip("Chance that a projectile is a critical hit.")]
        [SerializeField, Range(0f, 1f)] private float _criticalChance = 0.1f;

        [Tooltip("Damage multiplier of a critical hit before the Critical Damage stat.")]
        [SerializeField, Min(1f)] private float _criticalMultiplier = 1.5f;

        [Tooltip("When above 0 the projectile explodes on impact and damages enemies in this radius.")]
        [SerializeField, Min(0f)] private float _splashRadius;

        [Header("Firing")]
        [Tooltip("Seconds between shots before stat modifiers.")]
        [SerializeField, Min(0.01f)] private float _fireInterval = 0.3f;

        [Tooltip("Keeps firing while the button is held. Otherwise every click fires once.")]
        [SerializeField] private bool _isAutomatic;

        [Tooltip("Projectiles per shot. The shotgun fires 5 pellets spread across the spread angle.")]
        [SerializeField, Min(1)] private int _pelletCount = 1;

        [Tooltip("Total spread cone in degrees. Higher Weapon Accuracy makes it narrower.")]
        [SerializeField, Range(0f, 90f)] private float _spreadAngle = 4f;

        [Tooltip("Stats that speed up firing, for example Turret Performance on tank guns.")]
        [SerializeField] private StatType[] _fireRateStats = Array.Empty<StatType>();

        [Header("Ammo")]
        [Tooltip("Rounds per magazine. 0 means the weapon never reloads.")]
        [SerializeField, Min(0)] private int _magazineSize = 15;

        [Tooltip("Spare rounds carried besides the loaded magazine.")]
        [SerializeField, Min(0)] private int _reserveAmmo = 60;

        [Tooltip("Seconds to reload before the Reload Speed stat.")]
        [SerializeField, Min(0f)] private float _reloadTime = 1.2f;

        [Header("Audio")]
        [Tooltip("Played on every shot.")]
        [SerializeField] private SoundCue _fireSound = new SoundCue();

        [Tooltip("Played when a reload starts.")]
        [SerializeField] private SoundCue _reloadSound = new SoundCue();

        [Tooltip("Played where a projectile hits something.")]
        [SerializeField] private SoundCue _impactSound = new SoundCue();

        [Header("Effects")]
        [Tooltip("Effect at the muzzle on every shot, such as a flash. Respects the visual effects option.")]
        [SerializeField] private GameObject _muzzleEffect;

        [Tooltip("Effect where a projectile hits, such as sparks or an explosion. Respects the visual effects option.")]
        [SerializeField] private GameObject _impactEffect;

        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileLifetime => _projectileLifetime;
        public float ProjectileRadius => _projectileRadius;
        public float ProjectileScale => _projectileScale;
        public float Range => _projectileSpeed * _projectileLifetime;
        public DamageType DamageType => _damageType;
        public float SplashRadius => _splashRadius;
        public float FireInterval => _fireInterval;
        public bool IsAutomatic => _isAutomatic;
        public int PelletCount => _pelletCount;
        public float SpreadAngle => _spreadAngle;
        public int MagazineSize => _magazineSize;
        public int ReserveAmmo => _reserveAmmo;
        public float ReloadTime => _reloadTime;
        public SoundCue FireSound => _fireSound;
        public SoundCue ReloadSound => _reloadSound;
        public SoundCue ImpactSound => _impactSound;
        public GameObject MuzzleEffect => _muzzleEffect;
        public GameObject ImpactEffect => _impactEffect;

        public GameObject GetProjectilePrefab(LegionDefinition legion)
        {
            GameObject fallback = null;

            foreach (LegionPrefab entry in _projectiles)
            {
                if (entry.Prefab == null)
                    continue;

                if (entry.Legion == legion)
                    return entry.Prefab;

                if (fallback == null)
                    fallback = entry.Prefab;
            }

            return fallback;
        }

        /// <summary>
        /// Damage of one projectile with the shooter's stats, including a random critical hit.
        /// </summary>
        public float RollDamage(IStatProvider stats)
        {
            float damage = _damage;

            foreach (StatType stat in _damageStats)
                damage = stats.Resolve(stat, damage);

            if (UnityEngine.Random.value < _criticalChance)
                damage *= stats.Resolve(StatType.CriticalDamage, _criticalMultiplier);

            return damage;
        }

        /// <summary>
        /// Fire rate multiplier from the shooter's stats. 1.2 means 20% faster.
        /// </summary>
        public float ResolveFireRate(IStatProvider stats)
        {
            float rate = 1f;

            foreach (StatType stat in _fireRateStats)
                rate = stats.Resolve(stat, rate);

            return Mathf.Max(0.05f, rate);
        }

        public float ResolveReloadSpeed(IStatProvider stats) => Mathf.Max(0.05f, stats.Resolve(StatType.ReloadSpeed, 1f));

        public float ResolveSpread(IStatProvider stats) => _spreadAngle / Mathf.Max(0.1f, stats.Resolve(StatType.WeaponAccuracy, 1f));
    }
}
