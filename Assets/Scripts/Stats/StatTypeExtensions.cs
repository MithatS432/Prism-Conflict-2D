namespace PrismConflict.Stats
{
    /// <summary>
    /// Human readable stat names used by UI texts and announcements.
    /// </summary>
    public static class StatTypeExtensions
    {
        public static string ToDisplayName(this StatType stat) => stat switch
        {
            StatType.MovementSpeed => "Movement Speed",
            StatType.SprintSpeed => "Sprint Speed",
            StatType.MaxHealth => "Maximum Health",
            StatType.HealthRegeneration => "Health Regeneration Speed",
            StatType.Armor => "Armor",
            StatType.ExplosiveDamageTaken => "Explosive Damage Taken",
            StatType.MaxStamina => "Maximum Stamina",
            StatType.StaminaRegeneration => "Stamina Regeneration Speed",
            StatType.StaminaConsumption => "Stamina Consumption",
            StatType.SprintDuration => "Sprint Duration",
            StatType.WeaponDamage => "Weapon Damage",
            StatType.WeaponAccuracy => "Weapon Accuracy",
            StatType.ReloadSpeed => "Reload Speed",
            StatType.WeaponHandling => "Weapon Handling",
            StatType.CriticalDamage => "Critical Damage",
            StatType.HeavyWeaponDamage => "Heavy Weapon Damage",
            StatType.ExplosiveDamage => "Explosive Damage",
            StatType.GrenadeThrowSpeed => "Grenade Throw Speed",
            StatType.SmokeEffectiveness => "Smoke Grenade Effectiveness",
            StatType.AbilityCooldown => "Ability Cooldown",
            StatType.DroneEfficiency => "Drone Efficiency",
            StatType.EquipmentPerformance => "Equipment Performance",
            StatType.DetectionRange => "Detection Range",
            StatType.StealthMovement => "Stealth Movement",
            StatType.CaptureSpeed => "Capture Speed",
            StatType.VehicleDurability => "Vehicle Durability",
            StatType.VehicleRepairSpeed => "Vehicle Repair Speed",
            StatType.TurretPerformance => "Turret Performance",
            _ => stat.ToString()
        };
    }
}
