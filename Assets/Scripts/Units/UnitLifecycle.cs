using System;
using System.Collections.Generic;
using PrismConflict.Audio;
using PrismConflict.Effects;
using PrismConflict.Stats;
using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// Death and respawn of a unit. On death the unit disappears (renderers, colliders and the listed behaviours turn off),
    /// waits for the respawn delay, then comes back at the spot its respawn locator picks with full health and stamina.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Health))]
    public sealed class UnitLifecycle : MonoBehaviour
    {
        [Header("Respawn")]
        [Tooltip("Whether the unit comes back after dying.")]
        [SerializeField] private bool _respawns = true;

        [Tooltip("Seconds between death and respawn.")]
        [SerializeField, Min(0f)] private float _respawnDelay = 3f;

        [Header("While Dead")]
        [Tooltip("Behaviours switched off while the unit is dead, such as weapons, input or AI.")]
        [SerializeField] private Behaviour[] _disabledWhileDead = Array.Empty<Behaviour>();

        [Header("Feedback")]
        [Tooltip("Played where the unit dies.")]
        [SerializeField] private SoundCue _deathSound = new SoundCue();

        [Tooltip("Effect spawned where the unit dies, such as blood or an explosion. Respects the visual effects option.")]
        [SerializeField] private GameObject _deathEffect;

        [Tooltip("Effect spawned where the unit respawns. Respects the visual effects option.")]
        [SerializeField] private GameObject _respawnEffect;

        private static readonly List<Renderer> _rendererBuffer = new List<Renderer>(16);
        private static readonly List<Collider2D> _colliderBuffer = new List<Collider2D>(8);

        private readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
        private readonly List<Collider2D> _disabledColliders = new List<Collider2D>();
        private Health _health;
        private Stamina _stamina;
        private UnitConditions _conditions;
        private Rigidbody2D _body;
        private IRespawnLocator _locator;
        private float _respawnTime;

        public bool IsAwaitingRespawn { get; private set; }
        public float RespawnDelay => _respawnDelay;
        public float RespawnRemaining => IsAwaitingRespawn ? Mathf.Max(0f, _respawnTime - Time.time) : 0f;

        public event Action<DamageInfo> DeathStarted;
        public event Action Respawned;

        private void Awake()
        {
            _health = GetComponent<Health>();
            TryGetComponent(out _stamina);
            TryGetComponent(out _conditions);
            TryGetComponent(out _body);
        }

        private void OnEnable() => _health.Killed += HandleKilled;

        private void OnDisable() => _health.Killed -= HandleKilled;

        private void Update()
        {
            if (IsAwaitingRespawn && Time.time >= _respawnTime)
                Respawn();
        }

        public void SetRespawnLocator(IRespawnLocator locator) => _locator = locator;

        public void SetRespawnDelay(float delay) => _respawnDelay = Mathf.Max(0f, delay);

        /// <summary>
        /// Brings the unit back now at the position chosen by its respawn locator.
        /// </summary>
        public void Respawn()
        {
            Vector2 position = _locator != null ? _locator.FindRespawnPosition(gameObject) : (Vector2)transform.position;

            if (_body != null)
            {
                _body.position = position;
                _body.linearVelocity = Vector2.zero;
            }

            transform.position = new Vector3(position.x, position.y, transform.position.z);

            _health.Revive();

            if (_stamina != null)
                _stamina.RestoreFull();

            if (_conditions != null)
                _conditions.ClearAll();

            if (TryGetComponent(out TemporaryModifiers modifiers))
                modifiers.ClearAll();

            SetPresent(true);
            IsAwaitingRespawn = false;
            VisualEffects.Spawn(_respawnEffect, position);
            Respawned?.Invoke();
        }

        private void HandleKilled(DamageInfo damage)
        {
            Vector2 position = transform.position;
            SoundEffects.Play(_deathSound, position);
            VisualEffects.Spawn(_deathEffect, position);

            if (_body != null)
                _body.linearVelocity = Vector2.zero;

            SetPresent(false);

            if (_respawns)
            {
                IsAwaitingRespawn = true;
                _respawnTime = Time.time + _respawnDelay;
            }

            DeathStarted?.Invoke(damage);
        }

        private void SetPresent(bool isPresent)
        {
            if (isPresent)
            {
                foreach (Renderer hidden in _hiddenRenderers)
                    if (hidden != null)
                        hidden.enabled = true;

                foreach (Collider2D disabled in _disabledColliders)
                    if (disabled != null)
                        disabled.enabled = true;

                _hiddenRenderers.Clear();
                _disabledColliders.Clear();
            }
            else
            {
                GetComponentsInChildren(_rendererBuffer);

                foreach (Renderer visible in _rendererBuffer)
                {
                    if (!visible.enabled)
                        continue;

                    visible.enabled = false;
                    _hiddenRenderers.Add(visible);
                }

                GetComponentsInChildren(_colliderBuffer);

                foreach (Collider2D active in _colliderBuffer)
                {
                    if (!active.enabled)
                        continue;

                    active.enabled = false;
                    _disabledColliders.Add(active);
                }

                _rendererBuffer.Clear();
                _colliderBuffer.Clear();
            }

            foreach (Behaviour behaviour in _disabledWhileDead)
                if (behaviour != null)
                    behaviour.enabled = isPresent;
        }
    }
}
