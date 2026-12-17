using System;
using PrismConflict.Audio;
using PrismConflict.Combat;
using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's guns. 1, 2 and 3 switch between the pistol, shotgun and SMG, the left mouse button fires toward the cursor
/// and R reloads. An empty magazine reloads by itself.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerAim), typeof(LegionMember), typeof(UnitStats))]
public class PlayerCombat : MonoBehaviour
{
    [Header("Loadout")]
    [Tooltip("Weapons in slot order: pistol, shotgun, SMG.")]
    [SerializeField] private WeaponDefinition[] _weapons = Array.Empty<WeaponDefinition>();

    [Header("Input")]
    [Tooltip("Key for each weapon slot, in the same order as the loadout.")]
    [SerializeField] private Key[] _slotKeys = { Key.Digit1, Key.Digit2, Key.Digit3 };

    [Tooltip("Key that reloads the current weapon.")]
    [SerializeField] private Key _reloadKey = Key.R;

    [Header("Muzzle")]
    [Tooltip("Distance from the player's center where projectiles appear.")]
    [SerializeField, Min(0f)] private float _muzzleDistance = 0.8f;

    [Header("Switching")]
    [Tooltip("Seconds before a newly drawn weapon can fire, before the Weapon Handling stat.")]
    [SerializeField, Min(0f)] private float _switchTime = 0.25f;

    [Tooltip("Played when switching weapons.")]
    [SerializeField] private SoundCue _switchSound = new SoundCue();

    [Header("Respawn")]
    [Tooltip("Refills every magazine and reserve when the player respawns.")]
    [SerializeField] private bool _refillOnRespawn = true;

    private WeaponState[] _states = Array.Empty<WeaponState>();
    private PlayerAim _aim;
    private LegionMember _member;
    private UnitStats _stats;
    private Health _health;
    private UnitLifecycle _lifecycle;
    private float _readyTime;

    public int WeaponCount => _states.Length;
    public int CurrentIndex { get; private set; }
    public WeaponState CurrentState => CurrentIndex < _states.Length ? _states[CurrentIndex] : null;
    public WeaponDefinition CurrentWeapon => CurrentState?.Definition;

    public event Action<WeaponState> WeaponChanged;
    public event Action<WeaponState> AmmoChanged;

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _member = GetComponent<LegionMember>();
        _stats = GetComponent<UnitStats>();
        TryGetComponent(out _health);
        TryGetComponent(out _lifecycle);

        _states = new WeaponState[_weapons.Length];

        for (int i = 0; i < _weapons.Length; i++)
            _states[i] = _weapons[i] != null ? new WeaponState(_weapons[i]) : null;
    }

    private void OnEnable()
    {
        foreach (WeaponState state in _states)
            if (state != null)
                state.Changed += HandleAmmoChanged;

        if (_lifecycle != null)
            _lifecycle.Respawned += HandleRespawned;
    }

    private void OnDisable()
    {
        foreach (WeaponState state in _states)
            if (state != null)
                state.Changed -= HandleAmmoChanged;

        if (_lifecycle != null)
            _lifecycle.Respawned -= HandleRespawned;
    }

    private void Update()
    {
        if (GamePause.IsPaused || (_health != null && _health.IsDead) || CurrentState == null)
            return;

        float now = Time.time;
        CurrentState.Tick(now);
        HandleSlotInput(now);
        HandleReloadInput(now);
        HandleFireInput(now);
    }

    /// <summary>
    /// Draws the weapon in the given slot.
    /// </summary>
    public void SelectSlot(int index)
    {
        if (index == CurrentIndex || index < 0 || index >= _states.Length || _states[index] == null)
            return;

        CurrentState?.CancelReload();
        CurrentIndex = index;
        _readyTime = Time.time + _switchTime / Mathf.Max(0.1f, _stats.Resolve(StatType.WeaponHandling, 1f));
        SoundEffects.Play(_switchSound, transform.position);
        WeaponChanged?.Invoke(CurrentState);
    }

    /// <summary>
    /// Fires the current weapon toward a world point if it is ready.
    /// </summary>
    public bool TryFire(Vector2 targetPoint)
    {
        WeaponState state = CurrentState;
        float now = Time.time;

        if (state == null || now < _readyTime)
            return false;

        if (!state.TryUse(now, state.Definition.ResolveFireRate(_stats)))
        {
            if (state.NeedsReload)
                TryReload();

            return false;
        }

        Vector2 center = transform.position;
        Vector2 direction = targetPoint - center;

        if (direction.sqrMagnitude < _muzzleDistance * _muzzleDistance)
            direction = _aim.AimDirection;

        direction.Normalize();
        ShooterContext shooter = new ShooterContext(gameObject, _member.Legion, _stats, gameObject.layer);
        WeaponFiring.Fire(state.Definition, shooter, center + direction * _muzzleDistance, direction);

        if (state.NeedsReload)
            TryReload();

        return true;
    }

    public bool TryReload()
    {
        WeaponState state = CurrentState;

        if (state == null || !state.TryReload(Time.time, state.Definition.ResolveReloadSpeed(_stats)))
            return false;

        SoundEffects.Play(state.Definition.ReloadSound, transform.position);
        return true;
    }

    public void RefillAll()
    {
        foreach (WeaponState state in _states)
            state?.Refill();
    }

    /// <summary>
    /// Adds spare rounds to the weapon in the given slot. Returns false for an empty slot or a weapon that cannot take them.
    /// </summary>
    public bool TryAddReserve(int slot, int rounds)
    {
        if (slot < 0 || slot >= _states.Length || _states[slot] == null)
            return false;

        return _states[slot].TryAddReserve(rounds);
    }

    private void HandleSlotInput(float now)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        for (int i = 0; i < _slotKeys.Length; i++)
            if (keyboard[_slotKeys[i]].wasPressedThisFrame)
                SelectSlot(i);
    }

    private void HandleReloadInput(float now)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard[_reloadKey].wasPressedThisFrame)
            TryReload();
    }

    private void HandleFireInput(float now)
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
            return;

        bool wantsToFire = CurrentWeapon.IsAutomatic ? mouse.leftButton.isPressed : mouse.leftButton.wasPressedThisFrame;

        if (wantsToFire)
            TryFire(_aim.AimPoint);
    }

    private void HandleAmmoChanged() => AmmoChanged?.Invoke(CurrentState);

    private void HandleRespawned()
    {
        if (_refillOnRespawn)
            RefillAll();
    }
}
