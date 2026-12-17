namespace PrismConflict.Units
{
    /// <summary>
    /// Anything that can take damage and die.
    /// </summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        void TakeDamage(DamageInfo damage);
    }
}
