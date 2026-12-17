using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// Chooses where a dead unit comes back, for example a free spot near its legion base.
    /// </summary>
    public interface IRespawnLocator
    {
        Vector2 FindRespawnPosition(GameObject unit);
    }
}
