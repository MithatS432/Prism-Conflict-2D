using System;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Reads final stat values after every active modifier is applied.
    /// </summary>
    public interface IStatProvider
    {
        event Action StatsChanged;

        float GetValue(StatType stat, float baseValue);
    }
}
