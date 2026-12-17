using UnityEngine;

namespace PrismConflict.Controls
{
    /// <summary>
    /// Source of a pointer position in screen pixels, such as the mouse or a virtual cursor.
    /// </summary>
    public interface IPointerPositionProvider
    {
        bool TryGetScreenPosition(out Vector2 screenPosition);
    }
}
