namespace PrismConflict.Units
{
    /// <summary>
    /// Broad class of a unit. Decides kill rewards and which stats affect it.
    /// </summary>
    public enum UnitKind
    {
        Player = 0,
        Infantry = 1,
        Vehicle = 2
    }

    /// <summary>
    /// Anything that can report its unit class.
    /// </summary>
    public interface IUnitKindSource
    {
        UnitKind Kind { get; }
    }
}
