namespace PrismConflict.Stats
{
    /// <summary>
    /// Helpers that let components work with or without a stat provider.
    /// </summary>
    public static class StatProviderExtensions
    {
        /// <summary>
        /// Returns the modified value, or the base value when the unit has no stat provider.
        /// </summary>
        public static float Resolve(this IStatProvider provider, StatType stat, float baseValue)
        {
            return provider == null ? baseValue : provider.GetValue(stat, baseValue);
        }
    }
}
