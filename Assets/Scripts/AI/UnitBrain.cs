using System.Collections.Generic;
using PrismConflict.Audio;
using PrismConflict.Combat;
using PrismConflict.Legions;
using PrismConflict.Navigation;
using PrismConflict.Stats;
using PrismConflict.Units;
using PrismConflict.Zones;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Decision making of a soldier or tank. It looks for the closest visible enemy, fights it when found,
    /// and otherwise walks to the capture zone its legion commander assigned and moves between spots inside it.
    /// Walls and smoke block its sight and cloaked enemies are only seen up close. A flash grenade blinds it, so it fires wildly
    /// or not at all, and smoke makes it dizzy, so its aim gets worse.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnitMotor), typeof(LegionMember), typeof(Health))]
    public sealed class UnitBrain : MonoBehaviour, IUnitKindSource
    {
        private const string _firePointPrefix = "FirePoint";
        private const float _attackerVisionMultiplier = 1.5f;
        private const float _engageResumeFactor = 1.05f;

        [Header("Definition")]
        [Tooltip("Movement, sight and weapon of this unit type.")]
        [SerializeField] private UnitDefinition _definition;

        [Header("Sight")]
        [Tooltip("Layers that block line of sight, such as walls, trees and houses.")]
        [SerializeField] private LayerMask _sightBlockers = 1;

        [Tooltip("Cloaked enemies are only noticed within this distance.")]
        [SerializeField, Min(0f)] private float _cloakRevealDistance = 2f;

        [Tooltip("Seconds an attacker stays easier to spot after it hits this unit.")]
        [SerializeField, Min(0f)] private float _attackerMemory = 4f;

        [Header("Firing")]
        [Tooltip("Distance from the center where projectiles appear when the unit has no fire points.")]
        [SerializeField, Min(0f)] private float _muzzleDistance = 0.75f;

        [Header("Objective")]
        [Tooltip("Seconds the unit waits at a spot inside its zone before moving to another, as a random range.")]
        [SerializeField] private Vector2 _dwellTime = new Vector2(3f, 7f);

        [Header("Conditions")]
        [Tooltip("Chance that a blinded unit sprays shots in a random direction during a burst instead of holding fire.")]
        [SerializeField, Range(0f, 1f)] private float _blindFireChance = 0.5f;

        [Tooltip("Seconds one blind burst or pause lasts, as a random range.")]
        [SerializeField] private Vector2 _blindBurstTime = new Vector2(0.5f, 1.2f);

        [Tooltip("Extra aim error in degrees while the unit is dizzy from smoke.")]
        [SerializeField, Range(0f, 60f)] private float _dizzyAimError = 20f;

        private static readonly List<ILegionMember> _candidates = new List<ILegionMember>(64);
        private static readonly RaycastHit2D[] _sightHits = new RaycastHit2D[1];

        private UnitMotor _motor;
        private LegionMember _member;
        private IStatProvider _stats;
        private Health _health;
        private UnitConditions _conditions;
        private Transform[] _firePoints = System.Array.Empty<Transform>();
        private WeaponState _weapon;
        private ContactFilter2D _sightFilter;
        private int _nextFirePoint;
        private float _radius;

        private ILegionMember _target;
        private float _targetAcquiredTime;
        private float _nextScanTime;
        private GameObject _lastAttacker;
        private float _lastAttackedTime;

        private CaptureZone _objectiveZone;
        private Vector2 _objectivePoint;
        private bool _hasObjective;
        private float _arrivedTime = -1f;
        private float _dwellDuration;

        private float _nextBlindBurstTime;
        private bool _isBlindFiring;
        private Vector2 _blindAim;

        public UnitDefinition Definition => _definition;
        public UnitKind Kind => _definition != null ? _definition.Kind : UnitKind.Infantry;
        public LegionDefinition Legion => _member.Legion;
        public bool IsAlive => _member.IsAlive;
        public Vector2 Position => transform.position;
        public float Radius => _radius;
        public CaptureZone ObjectiveZone => _objectiveZone;
        public ILegionMember Target => _target;

        private void Awake()
        {
            _motor = GetComponent<UnitMotor>();
            _member = GetComponent<LegionMember>();
            _health = GetComponent<Health>();
            TryGetComponent(out _stats);
            TryGetComponent(out _conditions);

            _radius = UnitFootprint.MeasureRadius(gameObject);
            _firePoints = FindFirePoints();
            _sightFilter = CombatRules.CreateSolidFilter(_sightBlockers);

            if (_definition == null)
            {
                Debug.LogWarning($"{name} has no unit definition and will stand still.", this);
                return;
            }

            if (_definition.Weapon != null)
                _weapon = new WeaponState(_definition.Weapon, true);

            _motor.Configure(_definition.MoveSpeed, _definition.TurnSpeed, _radius);
        }

        private void OnEnable()
        {
            _target = null;
            _hasObjective = false;
            _objectiveZone = null;
            _nextScanTime = Time.time + Random.Range(0f, _definition != null ? _definition.ScanInterval : 0.25f);
            _health.Damaged += HandleDamaged;
            _weapon?.Refill();
            BattleDirector.Register(this);
        }

        private void OnDisable()
        {
            _health.Damaged -= HandleDamaged;
            BattleDirector.Unregister(this);
        }

        private void Update()
        {
            if (_definition == null || _health.IsDead)
                return;

            float now = Time.time;
            _weapon?.Tick(now);

            if (now >= _nextScanTime)
            {
                _nextScanTime = now + _definition.ScanInterval;
                Scan(now);
            }

            if (IsTargetValid())
            {
                Engage(now);
                return;
            }

            Patrol(now);

            if (_conditions != null && _conditions.IsBlinded)
                FireBlindly(now);
        }

        /// <summary>
        /// Sends the unit to a capture zone. Assigning the same zone again keeps its current spot.
        /// </summary>
        public void AssignObjective(CaptureZone zone)
        {
            if (zone == null || (_hasObjective && zone == _objectiveZone))
                return;

            _objectiveZone = zone;
            _hasObjective = true;
            PickObjectivePoint();
        }

        private void Scan(float now)
        {
            ILegionMember previous = _target;
            _target = FindBestTarget(now);

            if (_target != null && !ReferenceEquals(_target, previous))
                _targetAcquiredTime = now;
        }

        /// <summary>
        /// Picks the closest visible enemy, preferring the current target and whoever attacked this unit last.
        /// O(b + k * s) for b spatial buckets in the vision radius (up to about 169), k candidates in them and s active smoke
        /// clouds per sight check; line of sight is only tested for candidates that would beat the current best. Allocates nothing.
        /// </summary>
        private ILegionMember FindBestTarget(float now)
        {
            UnitSpatialIndex index = UnitSpatialIndexUpdater.Index;

            if (index == null || (_conditions != null && _conditions.IsBlinded))
                return null;

            Vector2 position = transform.position;
            float vision = _stats.Resolve(StatType.DetectionRange, _definition.VisionRange);
            bool rememberAttacker = _lastAttacker != null && now - _lastAttackedTime <= _attackerMemory;
            index.Query(position, rememberAttacker ? vision * _attackerVisionMultiplier : vision, _candidates);

            ILegionMember best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < _candidates.Count; i++)
            {
                ILegionMember candidate = _candidates[i];

                if (!candidate.IsAlive || !CombatRules.AreEnemies(_member.Legion, candidate.Legion))
                    continue;

                bool isAttacker = rememberAttacker && candidate.Transform.gameObject == _lastAttacker;
                float distance = Vector2.Distance(position, candidate.Position);

                if (distance > SpottingRange(candidate, vision, isAttacker))
                    continue;

                float score = distance * (isAttacker ? 0.5f : 1f) * (ReferenceEquals(candidate, _target) ? 0.8f : 1f);

                if (score >= bestScore || !HasLineOfSight(position, candidate.Position))
                    continue;

                best = candidate;
                bestScore = score;
            }

            _candidates.Clear();
            return best;
        }

        private float SpottingRange(ILegionMember candidate, float vision, bool isAttacker)
        {
            if (candidate.Conditions != null && candidate.Conditions.IsCloaked)
                return _cloakRevealDistance;

            float range = isAttacker ? vision * _attackerVisionMultiplier : vision;

            if (candidate.Velocity.sqrMagnitude > 0.25f)
                range /= Mathf.Max(0.25f, candidate.Stats.Resolve(StatType.StealthMovement, 1f));

            return range;
        }

        private bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            return Physics2D.Linecast(from, to, _sightFilter, _sightHits) == 0 && !SmokeCloud.BlocksSight(from, to);
        }

        private bool IsTargetValid()
        {
            if (_target == null)
                return false;

            if (_target.IsAlive && (_conditions == null || !_conditions.IsBlinded))
                return true;

            _target = null;
            return false;
        }

        /// <summary>
        /// Closes in until the target is inside engage range and only chases again once it is a little further away,
        /// so a target moving along the edge of the range does not make the unit stop and ask for a new path every frame.
        /// </summary>
        private void Engage(float now)
        {
            Vector2 position = transform.position;
            Vector2 toTarget = _target.Position - position;
            float distance = toTarget.magnitude;
            float chaseRange = _motor.HasDestination ? _definition.EngageRange : _definition.EngageRange * _engageResumeFactor;

            if (distance > chaseRange)
                _motor.MoveTo(_target.Position);
            else if (_motor.HasDestination)
                _motor.Stop();

            _arrivedTime = -1f;
            TryFire(now, distance);
        }

        private void TryFire(float now, float distance)
        {
            if (_weapon == null || now < _targetAcquiredTime + _definition.ReactionTime)
                return;

            WeaponDefinition weapon = _weapon.Definition;
            Vector2 origin = NextMuzzle(out bool hasFirePoint);
            Vector2 aimPoint = _target.Position + _target.Velocity * (distance / weapon.ProjectileSpeed);
            Vector2 aim = aimPoint - origin;

            if (_definition.TurnsBody)
            {
                _motor.FaceTowards(aimPoint - (Vector2)transform.position);

                if (Vector2.Angle(_motor.Forward, aim) > _definition.FireAngleTolerance)
                    return;
            }

            if (distance > weapon.Range * 0.98f)
                return;

            Shoot(now, aim, hasFirePoint ? origin : (Vector2)transform.position + aim.normalized * _muzzleDistance);
        }

        /// <summary>
        /// While blinded the unit alternates between short bursts in a random direction and holding fire.
        /// </summary>
        private void FireBlindly(float now)
        {
            if (_weapon == null)
                return;

            if (now >= _nextBlindBurstTime)
            {
                _nextBlindBurstTime = now + Random.Range(_blindBurstTime.x, _blindBurstTime.y);
                _isBlindFiring = Random.value < _blindFireChance;
                float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                _blindAim = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }

            if (!_isBlindFiring)
                return;

            Vector2 origin = NextMuzzle(out bool hasFirePoint);
            Shoot(now, _blindAim, hasFirePoint ? origin : (Vector2)transform.position + _blindAim * _muzzleDistance);
        }

        private void Shoot(float now, Vector2 aim, Vector2 origin)
        {
            WeaponDefinition weapon = _weapon.Definition;

            if (!_weapon.TryUse(now, weapon.ResolveFireRate(_stats)))
            {
                TryReload(now);
                return;
            }

            float aimError = _definition.AimError + (_conditions != null && _conditions.IsDizzy ? _dizzyAimError : 0f);
            float error = Random.Range(-aimError, aimError);
            Vector2 direction = Quaternion.Euler(0f, 0f, error) * aim.normalized;
            ShooterContext shooter = new ShooterContext(gameObject, _member.Legion, _stats, gameObject.layer);
            WeaponFiring.Fire(weapon, shooter, origin, direction);
            _nextFirePoint++;
            TryReload(now);
        }

        private void TryReload(float now)
        {
            if (_weapon.NeedsReload && _weapon.TryReload(now, _weapon.Definition.ResolveReloadSpeed(_stats)))
                SoundEffects.Play(_weapon.Definition.ReloadSound, transform.position);
        }

        private Vector2 NextMuzzle(out bool hasFirePoint)
        {
            hasFirePoint = _firePoints.Length > 0;
            return hasFirePoint ? (Vector2)_firePoints[_nextFirePoint % _firePoints.Length].position : (Vector2)transform.position;
        }

        private void Patrol(float now)
        {
            if (!_hasObjective)
            {
                _motor.Stop();
                return;
            }

            if (_motor.HasArrived)
            {
                if (_arrivedTime < 0f)
                {
                    _arrivedTime = now;
                    _dwellDuration = Random.Range(_dwellTime.x, _dwellTime.y);
                }
                else if (now - _arrivedTime >= _dwellDuration)
                {
                    PickObjectivePoint();
                }
            }

            _motor.MoveTo(_objectivePoint);
        }

        private void PickObjectivePoint()
        {
            _objectivePoint = ZonePointSampler.Sample(_objectiveZone, _radius);
            _arrivedTime = -1f;
        }

        private void HandleDamaged(DamageInfo damage, float amount)
        {
            if (damage.Source == null || damage.Source == gameObject)
                return;

            _lastAttacker = damage.Source;
            _lastAttackedTime = Time.time;

            if (_target == null)
                _nextScanTime = Time.time;
        }

        private Transform[] FindFirePoints()
        {
            List<Transform> points = new List<Transform>();

            foreach (Transform child in GetComponentsInChildren<Transform>(true))
                if (child != transform && child.name.StartsWith(_firePointPrefix))
                    points.Add(child);

            return points.ToArray();
        }
    }
}
