using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// A thrown grenade in flight. It slows down as it nears the aimed point, stops at the first solid obstacle or enemy,
    /// and goes off when its fuse ends.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThrownExplosive : MonoBehaviour
    {
        private const float _spinSpeed = 720f;
        private const float _landingGap = 0.25f;

        private static readonly RaycastHit2D[] _hits = new RaycastHit2D[4];

        private ThrowableDefinition _definition;
        private ShooterContext _thrower;
        private ContactFilter2D _filter;
        private Vector2 _start;
        private Vector2 _target;
        private float _travelTime;
        private float _elapsed;
        private float _detonateTime;
        private bool _hasLanded;

        /// <summary>
        /// Creates the thrown object and sends it toward the target point, limited by the throwable's maximum distance.
        /// </summary>
        public static ThrownExplosive Throw(ThrowableDefinition definition, in ShooterContext thrower, Vector2 origin, Vector2 target, float speedMultiplier)
        {
            GameObject instance = definition.Prefab != null
                ? Instantiate(definition.Prefab, new Vector3(origin.x, origin.y, 0f), Quaternion.identity)
                : new GameObject(definition.DisplayName);

            instance.transform.position = new Vector3(origin.x, origin.y, 0f);

            foreach (Rigidbody2D body in instance.GetComponentsInChildren<Rigidbody2D>())
                body.simulated = false;

            ThrownExplosive thrown = instance.AddComponent<ThrownExplosive>();
            thrown.Initialize(definition, thrower, origin, target, speedMultiplier);
            return thrown;
        }

        private void Initialize(ThrowableDefinition definition, in ShooterContext thrower, Vector2 origin, Vector2 target, float speedMultiplier)
        {
            _definition = definition;
            _thrower = thrower;
            _filter = CombatRules.CreateSolidFilter(thrower.Layer);
            _start = origin;
            _target = origin + Vector2.ClampMagnitude(target - origin, definition.MaxThrowDistance);
            _travelTime = Vector2.Distance(_start, _target) / Mathf.Max(0.1f, definition.ThrowSpeed * speedMultiplier);
            _detonateTime = Time.time + Mathf.Max(definition.FuseTime, _travelTime);
        }

        private void Update()
        {
            if (!_hasLanded)
                Fly(Time.deltaTime);

            if (Time.time >= _detonateTime)
                Detonate();
        }

        private void Fly(float deltaTime)
        {
            _elapsed += deltaTime;
            float progress = _travelTime > 0f ? Mathf.Clamp01(_elapsed / _travelTime) : 1f;
            float eased = 1f - (1f - progress) * (1f - progress);
            Vector2 current = transform.position;
            Vector2 next = Vector2.Lerp(_start, _target, eased);
            Vector2 step = next - current;
            float distance = step.magnitude;

            if (distance > 0f && Physics2D.Raycast(current, step / distance, _filter, _hits, distance) > 0)
            {
                next = _hits[0].point - step / distance * _landingGap;
                _hasLanded = true;
            }

            transform.position = new Vector3(next.x, next.y, 0f);
            transform.Rotate(0f, 0f, _spinSpeed * (1f - progress) * deltaTime);

            if (progress >= 1f)
                _hasLanded = true;
        }

        private void Detonate()
        {
            _definition.Detonate(transform.position, _thrower);
            Destroy(gameObject);
        }
    }
}
