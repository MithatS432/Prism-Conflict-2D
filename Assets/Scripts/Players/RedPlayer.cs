using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

/// <summary>
/// Crimson Legion player. Passive traits come from its LegionDefinition.
/// Signature: taking damage triggers an adrenaline rush that raises sprint speed for a short time.
/// </summary>
public class RedPlayer : BasePlayer
{
    [Header("Adrenaline Rush")]
    [Tooltip("Boost applied after taking damage. Getting hit again refreshes its duration.")]
    [SerializeField] private TimedStatBoost _adrenalineRush = new TimedStatBoost(3f, new StatModifier(StatType.SprintSpeed, ModifierKind.Percent, 25f));

    protected override void OnEnable()
    {
        base.OnEnable();

        if (_health != null)
            _health.Damaged += HandleDamaged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (_health != null)
            _health.Damaged -= HandleDamaged;

        _adrenalineRush.End();
    }

    protected override void Update()
    {
        base.Update();
        _adrenalineRush.Tick(Time.time);
    }

    private void HandleDamaged(DamageInfo damage, float appliedAmount)
    {
        if (appliedAmount > 0f)
            _adrenalineRush.Trigger(_stats, Time.time);
    }
}
