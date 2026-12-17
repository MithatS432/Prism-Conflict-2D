using System.Collections.Generic;
using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Navigation;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.AI
{
    /// <summary>
    /// Moves a computer controlled unit along grid paths. It asks the path service for a route, follows the waypoints,
    /// keeps a little distance from allies, and asks again when the target moves or the unit gets stuck.
    /// Turning units such as tanks rotate toward where they drive and only drive forward when roughly aligned.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class UnitMotor : MonoBehaviour
    {
        private const int _separationRefreshSteps = 6;

        [Header("Path Following")]
        [Tooltip("Distance at which a waypoint counts as reached.")]
        [SerializeField, Min(0.05f)] private float _waypointTolerance = 0.4f;

        [Tooltip("A new path is requested when the destination moves further than this.")]
        [SerializeField, Min(0.1f)] private float _repathDistance = 1.5f;

        [Header("Stuck Detection")]
        [Tooltip("Seconds between progress checks.")]
        [SerializeField, Min(0.2f)] private float _stuckCheckInterval = 1f;

        [Tooltip("Units moved less than this during one check while trying to move counts as stuck.")]
        [SerializeField, Min(0f)] private float _stuckDistance = 0.3f;

        [Header("Separation")]
        [Tooltip("Allies closer than this push each other apart a little.")]
        [SerializeField, Min(0f)] private float _separationRadius = 1.1f;

        [Tooltip("Strength of the push between allies.")]
        [SerializeField, Min(0f)] private float _separationWeight = 0.7f;

        [Header("Conditions")]
        [Tooltip("Speed multiplier while blinded by a flash grenade.")]
        [SerializeField, Range(0f, 1f)] private float _blindedSpeedMultiplier = 0.45f;

        [Tooltip("Speed multiplier while dizzy from smoke.")]
        [SerializeField, Range(0f, 1f)] private float _dizzySpeedMultiplier = 0.75f;

        [Tooltip("Largest angle in degrees that a dizzy unit staggers away from its path.")]
        [SerializeField, Range(0f, 90f)] private float _dizzySwayAngle = 55f;

        [Tooltip("Stagger cycles per second of a dizzy unit.")]
        [SerializeField, Min(0f)] private float _dizzySwayFrequency = 0.8f;

        private static readonly List<ILegionMember> _neighbors = new List<ILegionMember>(32);

        private readonly List<Vector2> _path = new List<Vector2>(32);
        private readonly List<Vector2> _incomingPath = new List<Vector2>(32);
        private Rigidbody2D _body;
        private IStatProvider _stats;
        private ILegionMember _member;
        private UnitConditions _conditions;
        private float _baseSpeed = 3.5f;
        private float _turnSpeed;
        private int _clearance = 1;
        private int _waypoint;
        private Vector2 _destination;
        private Vector2 _requestedDestination;
        private bool _hasDestination;
        private bool _hasFacingOverride;
        private Vector2 _facingOverride;
        private Vector2 _lastCheckPosition;
        private float _nextStuckCheck;
        private Vector2 _separation;
        private int _separationCountdown;
        private float _swayPhase;
        private System.Action<PathStatus> _onPathFound;

        public bool HasDestination => _hasDestination;
        public bool IsMoving => _hasDestination && _waypoint < _path.Count;
        public bool HasArrived => _hasDestination && _waypoint >= _path.Count && !IsPathPending;
        public Vector2 Destination => _destination;
        public Vector2 Forward => transform.up;
        private bool IsPathPending => PathService.Active != null && PathService.Active.IsPending(this);

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            TryGetComponent(out _stats);
            TryGetComponent(out _member);
            TryGetComponent(out _conditions);
            _separationCountdown = Random.Range(0, _separationRefreshSteps);
            _swayPhase = Random.Range(0f, Mathf.PI * 2f);
            _onPathFound = HandlePathFound;
        }

        private void OnDisable()
        {
            Stop();

            if (_body != null)
                _body.linearVelocity = Vector2.zero;
        }

        /// <summary>
        /// Sets the base speed, turn speed and the room the unit needs on the grid.
        /// </summary>
        public void Configure(float baseSpeed, float turnSpeed, float radius)
        {
            _baseSpeed = baseSpeed;
            _turnSpeed = turnSpeed;
            NavigationGrid grid = NavigationGrid.Active;
            _clearance = grid != null ? grid.RequiredClearance(radius) : 1;
        }

        public void MoveTo(Vector2 destination)
        {
            bool isNewDestination = !_hasDestination || (destination - _requestedDestination).sqrMagnitude > _repathDistance * _repathDistance;
            _destination = destination;
            _hasDestination = true;

            if (isNewDestination)
                RequestPath();
        }

        public void Stop()
        {
            _hasDestination = false;
            _path.Clear();
            _waypoint = 0;

            if (PathService.Active != null)
                PathService.Active.Cancel(this);
        }

        /// <summary>
        /// Makes a turning unit face a direction this frame, for example its target, regardless of where it drives.
        /// </summary>
        public void FaceTowards(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return;

            _hasFacingOverride = true;
            _facingOverride = direction.normalized;
        }

        private void FixedUpdate()
        {
            Vector2 position = _body.position;
            Vector2 desired = DesiredDirection(position);
            float speed = ResolveSpeed();

            if (_conditions != null && _conditions.IsDizzy)
                desired = Stagger(desired);

            if (_turnSpeed > 0f)
                DriveTurning(desired, speed);
            else
                _body.linearVelocity = desired * speed;

            _hasFacingOverride = false;
            CheckStuck(position, desired);
        }

        private Vector2 DesiredDirection(Vector2 position)
        {
            Vector2 direction = Vector2.zero;

            while (_hasDestination && _waypoint < _path.Count)
            {
                Vector2 toWaypoint = _path[_waypoint] - position;
                bool isLast = _waypoint == _path.Count - 1;

                if (toWaypoint.sqrMagnitude > _waypointTolerance * _waypointTolerance)
                {
                    direction = toWaypoint.normalized;
                    break;
                }

                _waypoint++;

                if (isLast)
                    break;
            }

            if (_turnSpeed > 0f && direction == Vector2.zero)
                return Vector2.zero;

            Vector2 separation = Separation(position);
            Vector2 combined = direction + separation;
            return combined.sqrMagnitude > 1f ? combined.normalized : combined;
        }

        private void DriveTurning(Vector2 desired, float speed)
        {
            Vector2 facingTarget = _hasFacingOverride ? _facingOverride : desired;

            if (facingTarget.sqrMagnitude > 0.0001f)
            {
                float targetAngle = Mathf.Atan2(facingTarget.y, facingTarget.x) * Mathf.Rad2Deg + SpriteFacing.ForwardOffset;
                float angle = Mathf.MoveTowardsAngle(_body.rotation, targetAngle, _turnSpeed * Time.fixedDeltaTime);
                _body.SetRotation(angle);
            }

            if (desired.sqrMagnitude < 0.0001f)
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 forward = Forward;
            float alignment = Vector2.Dot(forward, desired.normalized);
            float throttle = _hasFacingOverride ? desired.magnitude : Mathf.Clamp01((alignment - 0.2f) / 0.8f) * desired.magnitude;
            Vector2 heading = _hasFacingOverride ? desired.normalized : forward;
            _body.linearVelocity = heading * (speed * throttle);
        }

        /// <summary>
        /// Push away from nearby allies, refreshed every few physics steps and reused in between, with the refresh staggered per unit.
        /// O(b + k) for b spatial buckets around the unit (1 to 4) and k units in them; allocates nothing.
        /// </summary>
        private Vector2 Separation(Vector2 position)
        {
            UnitSpatialIndex index = UnitSpatialIndexUpdater.Index;

            if (index == null || _member == null || _separationWeight <= 0f)
                return Vector2.zero;

            if (--_separationCountdown > 0)
                return _separation;

            _separationCountdown = _separationRefreshSteps;
            _separation = Vector2.zero;
            index.Query(position, _separationRadius, _neighbors);

            for (int i = 0; i < _neighbors.Count; i++)
            {
                ILegionMember neighbor = _neighbors[i];

                if (ReferenceEquals(neighbor, _member) || neighbor.Legion != _member.Legion)
                    continue;

                Vector2 away = position - neighbor.Position;
                float distance = away.magnitude;

                if (distance < 0.001f)
                    away = Random.insideUnitCircle;

                _separation += away.normalized * (1f - Mathf.Clamp01(distance / _separationRadius));
            }

            _separation *= _separationWeight;
            return _separation;
        }

        private float ResolveSpeed()
        {
            float speed = _stats.Resolve(StatType.MovementSpeed, _baseSpeed);

            if (_conditions == null)
                return speed;

            if (_conditions.IsBlinded)
                speed *= _blindedSpeedMultiplier;

            if (_conditions.IsDizzy)
                speed *= _dizzySpeedMultiplier;

            return speed;
        }

        /// <summary>
        /// Swings the walking direction from side to side, so a dizzy unit weaves like a drunk.
        /// </summary>
        private Vector2 Stagger(Vector2 desired)
        {
            float angle = Mathf.Sin(Time.time * _dizzySwayFrequency * Mathf.PI * 2f + _swayPhase) * _dizzySwayAngle;
            return Quaternion.Euler(0f, 0f, angle) * desired;
        }

        private void CheckStuck(Vector2 position, Vector2 desired)
        {
            if (Time.time < _nextStuckCheck)
                return;

            bool isTryingToMove = IsMoving && desired.sqrMagnitude > 0.01f;
            bool isStuck = isTryingToMove && (position - _lastCheckPosition).sqrMagnitude < _stuckDistance * _stuckDistance;
            _lastCheckPosition = position;
            _nextStuckCheck = Time.time + _stuckCheckInterval * Random.Range(0.9f, 1.1f);

            if (isStuck)
                RequestPath();
        }

        private void RequestPath()
        {
            _requestedDestination = _destination;
            PathService service = PathService.Active;

            if (service == null)
            {
                _path.Clear();
                _path.Add(_destination);
                _waypoint = 0;
                return;
            }

            service.Request(this, _body.position, _destination, _clearance, _incomingPath, _onPathFound);
        }

        private void HandlePathFound(PathStatus status)
        {
            if (!_hasDestination)
                return;

            _path.Clear();

            if (status != PathStatus.Failed)
                for (int i = 0; i < _incomingPath.Count; i++)
                    _path.Add(_incomingPath[i]);

            _waypoint = 0;
        }
    }
}
