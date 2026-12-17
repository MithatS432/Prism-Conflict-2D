using PrismConflict.Combat;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Tuning of one computer controlled unit type: movement, sight and weapon.
    /// </summary>
    [CreateAssetMenu(menuName = "Prism Conflict/Unit Definition", fileName = "Unit")]
    public sealed class UnitDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name used in logs and debugging.")]
        [SerializeField] private string _displayName = "Soldier";

        [Tooltip("Infantry or vehicle. Decides the kill reward and how the unit turns.")]
        [SerializeField] private UnitKind _kind = UnitKind.Infantry;

        [Header("Movement")]
        [Tooltip("Speed in units per second before the Movement Speed stat.")]
        [SerializeField, Min(0.1f)] private float _moveSpeed = 3.5f;

        [Tooltip("Degrees per second the body turns. 0 keeps the body upright, which suits round soldiers.")]
        [SerializeField, Min(0f)] private float _turnSpeed;

        [Header("Senses")]
        [Tooltip("How far the unit sees enemies before the Detection Range stat.")]
        [SerializeField, Min(1f)] private float _visionRange = 12f;

        [Tooltip("Seconds between target searches. Units are spread over frames automatically.")]
        [SerializeField, Min(0.05f)] private float _scanInterval = 0.25f;

        [Tooltip("Seconds between spotting a new target and the first shot.")]
        [SerializeField, Min(0f)] private float _reactionTime = 0.35f;

        [Header("Combat")]
        [Tooltip("Weapon the unit fires. Computer controlled units never run out of spare ammo.")]
        [SerializeField] private WeaponDefinition _weapon;

        [Tooltip("Fraction of the weapon's range at which the unit stops to shoot.")]
        [SerializeField, Range(0.2f, 1f)] private float _engageRangeFraction = 0.85f;

        [Tooltip("Extra random aim error in degrees, so computer units are not perfect shots.")]
        [SerializeField, Range(0f, 30f)] private float _aimError = 5f;

        [Tooltip("Largest angle between facing and target at which a turning unit, such as a tank, may fire.")]
        [SerializeField, Range(1f, 180f)] private float _fireAngleTolerance = 12f;

        public string DisplayName => _displayName;
        public UnitKind Kind => _kind;
        public float MoveSpeed => _moveSpeed;
        public float TurnSpeed => _turnSpeed;
        public bool TurnsBody => _turnSpeed > 0f;
        public float VisionRange => _visionRange;
        public float ScanInterval => _scanInterval;
        public float ReactionTime => _reactionTime;
        public WeaponDefinition Weapon => _weapon;
        public float EngageRange => _weapon != null ? _weapon.Range * _engageRangeFraction : _visionRange * 0.6f;
        public float AimError => _aimError;
        public float FireAngleTolerance => _fireAngleTolerance;
    }
}
