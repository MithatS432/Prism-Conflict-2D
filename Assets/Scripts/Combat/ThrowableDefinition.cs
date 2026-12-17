using PrismConflict.Audio;
using PrismConflict.Effects;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// A throwable such as a grenade, flash bang or smoke bomb. Subclasses decide what happens on detonation.
    /// Its radius grows with the Equipment Performance stat.
    /// </summary>
    public abstract class ThrowableDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name shown in the UI.")]
        [SerializeField] private string _displayName = "Throwable";

        [Tooltip("Icon shown in the HUD while this throwable is selected.")]
        [SerializeField] private Sprite _icon;

        [Header("Throw")]
        [Tooltip("Object that flies to the target. Its physics is turned off while it is thrown.")]
        [SerializeField] private GameObject _prefab;

        [Tooltip("How many the player carries after spawning.")]
        [SerializeField, Min(0)] private int _startingCount = 2;

        [Tooltip("Flight speed in units per second before the Grenade Throw Speed stat.")]
        [SerializeField, Min(0.1f)] private float _throwSpeed = 14f;

        [Tooltip("Furthest point it can be thrown to.")]
        [SerializeField, Min(0.5f)] private float _maxThrowDistance = 11f;

        [Tooltip("Seconds from the throw until it goes off. It never goes off before it lands.")]
        [SerializeField, Min(0f)] private float _fuseTime = 1.2f;

        [Tooltip("Seconds before the next throw before the Grenade Throw Speed stat.")]
        [SerializeField, Min(0f)] private float _cooldown = 0.8f;

        [Header("Effect Area")]
        [Tooltip("Radius of the effect before the Equipment Performance stat.")]
        [SerializeField, Min(0.1f)] private float _radius = 3.5f;

        [Header("Audio")]
        [Tooltip("Played when it is thrown.")]
        [SerializeField] private SoundCue _throwSound = new SoundCue();

        [Tooltip("Played when it goes off.")]
        [SerializeField] private SoundCue _detonationSound = new SoundCue();

        [Header("Effects")]
        [Tooltip("Effect where it goes off, such as an explosion or a flash. Respects the visual effects option.")]
        [SerializeField] private GameObject _detonationEffect;

        public string DisplayName => _displayName;
        public Sprite Icon => _icon;
        public GameObject Prefab => _prefab;
        public int StartingCount => _startingCount;
        public float ThrowSpeed => _throwSpeed;
        public float MaxThrowDistance => _maxThrowDistance;
        public float FuseTime => _fuseTime;
        public float Cooldown => _cooldown;
        public SoundCue ThrowSound => _throwSound;

        public float ResolveRadius(IStatProvider stats) => stats.Resolve(StatType.EquipmentPerformance, _radius);

        public void Detonate(Vector2 position, in ShooterContext thrower)
        {
            SoundEffects.Play(_detonationSound, position);
            VisualEffects.Spawn(_detonationEffect, position);
            ApplyEffect(position, thrower);
        }

        protected abstract void ApplyEffect(Vector2 position, in ShooterContext thrower);
    }
}
