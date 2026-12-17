using PrismConflict.Audio;
using PrismConflict.Units;
using UnityEngine;

/// <summary>
/// Hands out supplies for every enemy the player kills: spare rounds for one random gun and, by chance, one random throwable.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(KillTracker), typeof(PlayerCombat), typeof(GrenadeController))]
public class KillSupplyReward : MonoBehaviour
{
    [Header("Ammo")]
    [Tooltip("Spare rounds given to one random gun per kill. X is the minimum and Y the maximum, both included.")]
    [SerializeField] private Vector2Int _roundsPerKill = new Vector2Int(20, 30);

    [Header("Throwables")]
    [Tooltip("Chance that a kill also gives one random throwable. 0.3 means 30%.")]
    [SerializeField, Range(0f, 1f)] private float _throwableChance = 0.3f;

    [Tooltip("How many of the chosen throwable a lucky kill gives.")]
    [SerializeField, Min(1)] private int _throwablesPerDrop = 1;

    [Header("Audio")]
    [Tooltip("Played when a kill hands out supplies.")]
    [SerializeField] private SoundCue _supplySound = new SoundCue();

    private KillTracker _kills;
    private PlayerCombat _combat;
    private GrenadeController _grenades;

    private void Awake()
    {
        _kills = GetComponent<KillTracker>();
        _combat = GetComponent<PlayerCombat>();
        _grenades = GetComponent<GrenadeController>();
    }

    private void OnEnable() => _kills.EnemyKilled += HandleEnemyKilled;

    private void OnDisable() => _kills.EnemyKilled -= HandleEnemyKilled;

    private void HandleEnemyKilled(Health victim, UnitKind kind)
    {
        int minRounds = Mathf.Max(0, Mathf.Min(_roundsPerKill.x, _roundsPerKill.y));
        int maxRounds = Mathf.Max(minRounds, Mathf.Max(_roundsPerKill.x, _roundsPerKill.y));
        bool gaveRounds = _combat.TryAddReserve(Random.Range(0, _combat.WeaponCount), Random.Range(minRounds, maxRounds + 1));

        bool gaveThrowable = Random.value < _throwableChance
                             && _grenades.TryAddThrowables(Random.Range(0, _grenades.ThrowableCount), _throwablesPerDrop);

        if (gaveRounds || gaveThrowable)
            SoundEffects.PlayInterface(_supplySound);
    }
}
