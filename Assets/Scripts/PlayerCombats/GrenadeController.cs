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
/// The player's throwables. Z, X and C select the grenade, flash grenade and smoke bomb;
/// the right mouse button (or G) throws the selected one toward the cursor.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerAim), typeof(LegionMember), typeof(UnitStats))]
public class GrenadeController : MonoBehaviour
{
    [Header("Loadout")]
    [Tooltip("Throwables in slot order: grenade, flash grenade, smoke bomb.")]
    [SerializeField] private ThrowableDefinition[] _throwables = Array.Empty<ThrowableDefinition>();

    [Header("Input")]
    [Tooltip("Key that selects each throwable, in the same order as the loadout.")]
    [SerializeField] private Key[] _selectKeys = { Key.Z, Key.X, Key.C };

    [Tooltip("Keyboard key that throws the selected throwable.")]
    [SerializeField] private Key _throwKey = Key.G;

    [Tooltip("Also throw with the right mouse button.")]
    [SerializeField] private bool _throwWithRightMouse = true;

    [Header("Throw")]
    [Tooltip("Distance from the player's center where the throwable is released.")]
    [SerializeField, Min(0f)] private float _releaseDistance = 0.6f;

    [Tooltip("Played when selecting another throwable.")]
    [SerializeField] private SoundCue _selectSound = new SoundCue();

    [Header("Respawn")]
    [Tooltip("Refills every throwable when the player respawns.")]
    [SerializeField] private bool _refillOnRespawn = true;

    private int[] _counts = Array.Empty<int>();
    private PlayerAim _aim;
    private LegionMember _member;
    private UnitStats _stats;
    private Health _health;
    private UnitLifecycle _lifecycle;
    private float _nextThrowTime;

    public int ThrowableCount => _throwables.Length;
    public int SelectedIndex { get; private set; }
    public ThrowableDefinition Selected => SelectedIndex < _throwables.Length ? _throwables[SelectedIndex] : null;
    public int SelectedCount => SelectedIndex < _counts.Length ? _counts[SelectedIndex] : 0;

    /// <summary>
    /// Raised when the selection or the remaining count changes: selected throwable and how many are left.
    /// </summary>
    public event Action<ThrowableDefinition, int> SelectionChanged;

    private void Awake()
    {
        _aim = GetComponent<PlayerAim>();
        _member = GetComponent<LegionMember>();
        _stats = GetComponent<UnitStats>();
        TryGetComponent(out _health);
        TryGetComponent(out _lifecycle);
        _counts = new int[_throwables.Length];
        RefillAll();
    }

    private void OnEnable()
    {
        if (_lifecycle != null)
            _lifecycle.Respawned += HandleRespawned;
    }

    private void OnDisable()
    {
        if (_lifecycle != null)
            _lifecycle.Respawned -= HandleRespawned;
    }

    private void Update()
    {
        if (GamePause.IsPaused || (_health != null && _health.IsDead))
            return;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null)
            for (int i = 0; i < _selectKeys.Length; i++)
                if (keyboard[_selectKeys[i]].wasPressedThisFrame)
                    Select(i);

        bool wantsToThrow = (keyboard != null && keyboard[_throwKey].wasPressedThisFrame)
                            || (_throwWithRightMouse && mouse != null && mouse.rightButton.wasPressedThisFrame);

        if (wantsToThrow)
            TryThrow(_aim.AimPoint);
    }

    public void Select(int index)
    {
        if (index == SelectedIndex || index < 0 || index >= _throwables.Length || _throwables[index] == null)
            return;

        SelectedIndex = index;
        SoundEffects.Play(_selectSound, transform.position);
        NotifySelection();
    }

    /// <summary>
    /// Throws the selected throwable toward a world point if any are left and the cooldown has passed.
    /// </summary>
    public bool TryThrow(Vector2 targetPoint)
    {
        ThrowableDefinition throwable = Selected;

        if (throwable == null || SelectedCount <= 0 || Time.time < _nextThrowTime)
            return false;

        float throwSpeed = Mathf.Max(0.1f, _stats.Resolve(StatType.GrenadeThrowSpeed, 1f));
        Vector2 center = transform.position;
        Vector2 direction = targetPoint - center;
        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : _aim.AimDirection;

        ShooterContext thrower = new ShooterContext(gameObject, _member.Legion, _stats, gameObject.layer);
        ThrownExplosive.Throw(throwable, thrower, center + direction * _releaseDistance, targetPoint, throwSpeed);
        SoundEffects.Play(throwable.ThrowSound, center);

        _counts[SelectedIndex]--;
        _nextThrowTime = Time.time + throwable.Cooldown / throwSpeed;
        NotifySelection();
        return true;
    }

    public void RefillAll()
    {
        for (int i = 0; i < _throwables.Length; i++)
            _counts[i] = _throwables[i] != null ? _throwables[i].StartingCount : 0;

        NotifySelection();
    }

    /// <summary>
    /// Adds throwables to the given slot. Returns false for an empty slot or an amount that is not positive.
    /// </summary>
    public bool TryAddThrowables(int index, int amount)
    {
        if (amount <= 0 || index < 0 || index >= _throwables.Length || _throwables[index] == null)
            return false;

        _counts[index] += amount;

        if (index == SelectedIndex)
            NotifySelection();

        return true;
    }

    private void NotifySelection() => SelectionChanged?.Invoke(Selected, SelectedCount);

    private void HandleRespawned()
    {
        if (_refillOnRespawn)
            RefillAll();
    }
}
