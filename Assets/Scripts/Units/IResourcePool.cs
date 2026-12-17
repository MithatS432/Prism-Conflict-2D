using System;

namespace PrismConflict.Units
{
    /// <summary>
    /// A value with a maximum that UI bars can show, such as health or stamina.
    /// </summary>
    public interface IResourcePool
    {
        float Current { get; }
        float Max { get; }

        event Action<float, float> Changed;
    }
}
