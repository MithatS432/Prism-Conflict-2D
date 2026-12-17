using System;
using PrismConflict.Audio;
using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Powers;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's super power. Every enemy soldier or tank the player kills fills the charge; when it is full, Q unleashes
/// the legion's power. Ability Cooldown speeds up or slows down charging, for example -20% charges 25% faster.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerAim), typeof(LegionMember), typeof(UnitStats))]
[RequireComponent(typeof(KillTracker))]
public class AbilityController : MonoBehaviour
{
    [Header("Power")]
    [Tooltip("Power used instead of the legion's own. Leave empty to use the legion's power.")]
    [SerializeField] private SuperPowerDefinition _powerOverride;

    [Header("Charge Per Kill")]
    [Tooltip("Charge gained for killing an enemy soldier. 0.1 means ten kills fill the bar.")]
    [SerializeField, Range(0f, 1f)] private float _infantryKillCharge = 0.1f;

    [Tooltip("Charge gained for destroying an enemy tank.")]
    [SerializeField, Range(0f, 1f)] private float _vehicleKillCharge = 0.25f;

    [Tooltip("Charge gained for killing an enemy player.")]
    [SerializeField, Range(0f, 1f)] private float _playerKillCharge = 0.2f;

    [Header("Input")]
    [Tooltip("Key that unleashes the power when it is charged.")]
    [SerializeField] private Key _activateKey = Key.Q;

    [Header("Audio")]
    [Tooltip("Played when the power becomes ready.")]
    [SerializeField] private SoundCue _readySound = new SoundCue();

    private PlayerAim _aim;
    private LegionMember _member;
    private UnitStats _stats;
    private Health _health;
    private KillTracker _kills;

    public float Charge { get; private set; }
    public bool IsReady => Charge >= 1f;
    public SuperPowerDefinition Power => _powerOverride != null ? _powerOverride : _member.Legion != null ? _member.Legion.SuperPower : null;

    public event Action<float> ChargeChanged;
    public event Action BecameReady;
    public event Action<SuperPowerDefinition> Activated;

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _member = GetComponent<LegionMember>();
        _stats = GetComponent<UnitStats>();
        TryGetComponent(out _health);
        _kills = GetComponent<KillTracker>();
    }

    private void OnEnable() => _kills.EnemyKilled += HandleEnemyKilled;

    private void OnDisable() => _kills.EnemyKilled -= HandleEnemyKilled;

    private void Update()
    {
        if (GamePause.IsPaused || (_health != null && _health.IsDead))
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard[_activateKey].wasPressedThisFrame)
            TryActivate();
    }

    /// <summary>
    /// Adds charge, for example from a kill. A full bar raises BecameReady once.
    /// </summary>
    public void AddCharge(float amount)
    {
        if (amount <= 0f || IsReady)
            return;

        float cooldown = Mathf.Max(0.1f, _stats.Resolve(StatType.AbilityCooldown, 1f));
        Charge = Mathf.Min(1f, Charge + amount / cooldown);
        ChargeChanged?.Invoke(Charge);

        if (!IsReady)
            return;

        SoundEffects.PlayInterface(_readySound);
        BecameReady?.Invoke();
    }

    public bool TryActivate()
    {
        SuperPowerDefinition power = Power;

        if (!IsReady || power == null)
            return false;

        Charge = 0f;
        ChargeChanged?.Invoke(Charge);
        SuperPowerContext context = new SuperPowerContext(gameObject, _member.Legion, _stats, transform.position, _aim.AimPoint, this);
        power.Activate(context);
        Activated?.Invoke(power);
        return true;
    }

    private void HandleEnemyKilled(Health victim, UnitKind kind) => AddCharge(ChargeFor(kind));

    private float ChargeFor(UnitKind kind)
    {
        switch (kind)
        {
            case UnitKind.Vehicle:
                return _vehicleKillCharge;
            case UnitKind.Player:
                return _playerKillCharge;
            default:
                return _infantryKillCharge;
        }
    }
}
