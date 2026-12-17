using PrismConflict.Core;
using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// Turns the player's minimap arrow toward where the player aims. Put it on a child sprite on a layer that only the
    /// minimap camera renders; the sprite should point up.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinimapMarker : MonoBehaviour
    {
        private PlayerAim _aim;

        private void Awake()
        {
            _aim = GetComponentInParent<PlayerAim>();

            if (_aim != null)
                return;

            Debug.LogWarning($"{name} is not under a player with PlayerAim, so the minimap arrow will not turn.", this);
            enabled = false;
        }

        private void LateUpdate() => transform.rotation = SpriteFacing.Toward(_aim.AimAngle);
    }
}
