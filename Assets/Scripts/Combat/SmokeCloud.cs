using System.Collections.Generic;
using PrismConflict.Effects;
using PrismConflict.Legions;
using UnityEngine;

namespace PrismConflict.Combat
{
    /// <summary>
    /// A smoke screen that blocks line of sight for a while and makes players and soldiers dizzy while they stand in it.
    /// The dizziness stops right after they step out. Sight checks ask whether a line crosses any active cloud.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SmokeCloud : MonoBehaviour
    {
        private const float _fadeDuration = 1f;
        private const float _dizzyCheckInterval = 0.1f;
        private const float _dizzyHoldTime = _dizzyCheckInterval * 1.5f;

        private static readonly List<SmokeCloud> _activeClouds = new List<SmokeCloud>();
        private static readonly List<ILegionMember> _unitsInside = new List<ILegionMember>(32);

        private Vector2 _center;
        private float _radius;
        private float _endTime;
        private float _nextDizzyCheckTime;
        private ParticleSystem _visual;
        private float _visualStopLead;
        private SpriteRenderer _fallbackRenderer;
        private Color _fallbackColor;

        public static SmokeCloud Create(Vector2 center, float radius, float duration, SmokeGrenadeDefinition definition)
        {
            SmokeCloud cloud = new GameObject("Smoke Cloud").AddComponent<SmokeCloud>();
            cloud.transform.position = new Vector3(center.x, center.y, 0f);
            cloud._center = center;
            cloud._radius = radius;
            cloud._endTime = Time.time + duration;

            GameObject visual = VisualEffects.SpawnEssential(definition.CloudEffect, cloud.transform);

            if (visual != null)
                cloud.FitVisual(visual, definition.CloudEffectRadius);
            else if (definition.FallbackSprite != null)
                cloud.CreateFallbackVisual(definition.FallbackSprite, definition.FallbackColor);

            return cloud;
        }

        /// <summary>
        /// Whether the straight line between two points passes through smoke. O(n) for n active clouds; allocates nothing.
        /// </summary>
        public static bool BlocksSight(Vector2 from, Vector2 to)
        {
            for (int i = 0; i < _activeClouds.Count; i++)
                if (_activeClouds[i].Intersects(from, to))
                    return true;

            return false;
        }

        private void OnEnable() => _activeClouds.Add(this);

        private void OnDisable() => _activeClouds.Remove(this);

        private void Update()
        {
            float now = Time.time;
            float remaining = _endTime - now;

            if (now >= _nextDizzyCheckTime)
            {
                _nextDizzyCheckTime = now + _dizzyCheckInterval;
                MakeUnitsInsideDizzy();
            }

            if (_visual != null && _visual.isEmitting && remaining <= _visualStopLead)
                _visual.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            if (_fallbackRenderer != null)
            {
                Color color = _fallbackColor;
                color.a *= Mathf.Clamp01(remaining / _fadeDuration);
                _fallbackRenderer.color = color;
            }

            if (remaining <= 0f)
                Destroy(gameObject);
        }

        /// <summary>
        /// Runs ten times a second and keeps everyone inside dizzy only until just after the next check, so stepping out
        /// ends it within a tenth of a second. O(c * k) for c colliders in the cloud (at most 128) and k units inside; allocates nothing.
        /// </summary>
        private void MakeUnitsInsideDizzy()
        {
            AreaConditionTargets.Collect(_center, _radius, _unitsInside);

            for (int i = 0; i < _unitsInside.Count; i++)
                _unitsInside[i].Conditions.MakeDizzy(_dizzyHoldTime);

            _unitsInside.Clear();
        }

        private bool Intersects(Vector2 from, Vector2 to)
        {
            Vector2 segment = to - from;
            float lengthSquared = segment.sqrMagnitude;
            float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(_center - from, segment) / lengthSquared) : 0f;
            Vector2 closest = from + segment * t;
            return (closest - _center).sqrMagnitude <= _radius * _radius;
        }

        /// <summary>
        /// Scales the smoke effect to the real radius, so what the player sees is exactly the area that blocks sight and
        /// makes them dizzy, and stops its emission early enough that the last puffs fade out as the cloud ends.
        /// </summary>
        private void FitVisual(GameObject visual, float builtForRadius)
        {
            visual.transform.localScale = Vector3.one * (_radius / builtForRadius);

            if (!visual.TryGetComponent(out _visual))
            {
                Debug.LogWarning($"{visual.name} has no Particle System on its root, so the smoke cannot fade out before it ends.", visual);
                return;
            }

            foreach (ParticleSystem system in visual.GetComponentsInChildren<ParticleSystem>())
                _visualStopLead = Mathf.Max(_visualStopLead, system.main.startLifetime.constantMax);
        }

        private void CreateFallbackVisual(Sprite sprite, Color color)
        {
            _fallbackRenderer = new GameObject("Smoke").AddComponent<SpriteRenderer>();
            _fallbackRenderer.transform.SetParent(transform, false);
            _fallbackRenderer.sprite = sprite;
            _fallbackRenderer.color = color;
            _fallbackRenderer.sortingOrder = 50;
            _fallbackColor = color;

            float spriteSize = Mathf.Max(0.01f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            _fallbackRenderer.transform.localScale = Vector3.one * (_radius * 2f / spriteSize);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => _activeClouds.Clear();
    }
}
