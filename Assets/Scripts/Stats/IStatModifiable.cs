using System.Collections.Generic;

namespace PrismConflict.Stats
{
    /// <summary>
    /// Accepts groups of modifiers keyed by the object that grants them, so a whole group can be removed in one call.
    /// Adding the same source again replaces its previous modifiers.
    /// </summary>
    public interface IStatModifiable
    {
        void AddSource(object source, IReadOnlyList<StatModifier> modifiers);

        bool RemoveSource(object source);
    }
}
