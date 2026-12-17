using System;
using PrismConflict.Combat;
using PrismConflict.Legions;
using PrismConflict.Units;
using UnityEngine;

/// <summary>
/// Reports every enemy this unit kills and what kind of unit it was. Kill rewards such as the super power charge and
/// supply drops listen here, so they all agree on what counts as a kill.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(LegionMember))]
public class KillTracker : MonoBehaviour
{
    private LegionMember _member;

    /// <summary>
    /// Raised once for each enemy this unit kills: the victim and its kind.
    /// </summary>
    public event Action<Health, UnitKind> EnemyKilled;

    private void Awake() => _member = GetComponent<LegionMember>();

    private void OnEnable() => Health.AnyDied += HandleAnyDied;

    private void OnDisable() => Health.AnyDied -= HandleAnyDied;

    private void HandleAnyDied(Health victim, DamageInfo damage)
    {
        if (damage.Source != gameObject || victim.gameObject == gameObject)
            return;

        if (!victim.TryGetComponent(out ILegionMember victimMember) || !CombatRules.AreEnemies(_member.Legion, victimMember.Legion))
            return;

        EnemyKilled?.Invoke(victim, KindOf(victim));
    }

    private static UnitKind KindOf(Health victim)
    {
        if (victim.TryGetComponent(out IUnitKindSource source))
            return source.Kind;

        return victim.TryGetComponent(out BasePlayer _) ? UnitKind.Player : UnitKind.Infantry;
    }
}
