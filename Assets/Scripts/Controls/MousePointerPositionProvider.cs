using UnityEngine;
using UnityEngine.InputSystem;

namespace PrismConflict.Controls
{
    /// <summary>
    /// Reads the mouse position through the Input System.
    /// </summary>
    public sealed class MousePointerPositionProvider : IPointerPositionProvider
    {
        public bool TryGetScreenPosition(out Vector2 screenPosition)
        {
            Mouse mouse = Mouse.current;

            if (mouse == null)
            {
                screenPosition = default;
                return false;
            }

            screenPosition = mouse.position.ReadValue();
            return true;
        }
    }
}
