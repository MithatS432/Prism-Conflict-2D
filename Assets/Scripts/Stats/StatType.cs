namespace PrismConflict.Stats
{
    /// <summary>
    /// Every stat a unit can expose. Values are explicit so serialized data stays valid when new stats are added.
    /// </summary>
    public enum StatType
    {
        MovementSpeed = 0,
        SprintSpeed = 1,

        MaxHealth = 10,
        HealthRegeneration = 11,
        Armor = 12,
        ExplosiveDamageTaken = 13,

        MaxStamina = 20,
        StaminaRegeneration = 21,
        StaminaConsumption = 22,
        SprintDuration = 23,

        WeaponDamage = 30,
        WeaponAccuracy = 31,
        ReloadSpeed = 32,
        WeaponHandling = 33,
        CriticalDamage = 34,
        HeavyWeaponDamage = 35,
        ExplosiveDamage = 36,

        GrenadeThrowSpeed = 40,
        SmokeEffectiveness = 41,
        AbilityCooldown = 42,
        DroneEfficiency = 43,
        EquipmentPerformance = 44,

        DetectionRange = 50,
        StealthMovement = 51,

        CaptureSpeed = 60,

        VehicleDurability = 70,
        VehicleRepairSpeed = 71,
        TurretPerformance = 72
    }
}
