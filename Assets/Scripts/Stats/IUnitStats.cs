namespace PrismConflict.Stats
{
    /// <summary>
    /// Full stat access for a unit: read values and add or remove modifier sources.
    /// </summary>
    public interface IUnitStats : IStatProvider, IStatModifiable
    {
    }
}
