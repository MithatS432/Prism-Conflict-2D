using PrismConflict.Combat;
using PrismConflict.Units;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Shows the player's current weapon icon with "magazine/reserve" and the selected throwable icon with how many are left.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponHudView : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Weapon")]
        [Tooltip("Image that shows the current weapon's icon.")]
        [SerializeField] private Image _weaponImage;

        [Tooltip("Text that shows the loaded and spare rounds.")]
        [SerializeField] private TMP_Text _ammoText;

        [Tooltip("Text shown instead of the ammo while reloading.")]
        [SerializeField] private string _reloadingLabel = "Reloading...";

        [Header("Throwable")]
        [Tooltip("Image that shows the selected throwable's icon.")]
        [SerializeField] private Image _throwableImage;

        [Tooltip("Text that shows how many of the selected throwable are left.")]
        [SerializeField] private TMP_Text _throwableCountText;

        private PlayerCombat _combat;
        private GrenadeController _grenades;

        private void OnEnable()
        {
            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "the weapon and ammo display never updates");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            Unbind();
        }

        private void Bind(BasePlayer player)
        {
            Unbind();

            if (player.TryGetComponent(out _combat))
            {
                _combat.WeaponChanged += ShowWeapon;
                _combat.AmmoChanged += ShowAmmo;
                ShowWeapon(_combat.CurrentState);
            }

            if (player.TryGetComponent(out _grenades))
            {
                _grenades.SelectionChanged += ShowThrowable;
                ShowThrowable(_grenades.Selected, _grenades.SelectedCount);
            }
        }

        private void Unbind()
        {
            if (_combat != null)
            {
                _combat.WeaponChanged -= ShowWeapon;
                _combat.AmmoChanged -= ShowAmmo;
                _combat = null;
            }

            if (_grenades != null)
            {
                _grenades.SelectionChanged -= ShowThrowable;
                _grenades = null;
            }
        }

        private void ShowWeapon(WeaponState state)
        {
            if (state != null && _weaponImage != null && state.Definition.Icon != null)
                _weaponImage.sprite = state.Definition.Icon;

            ShowAmmo(state);
        }

        private void ShowAmmo(WeaponState state)
        {
            if (_ammoText == null || state == null)
                return;

            if (state.IsReloading)
                _ammoText.text = _reloadingLabel;
            else if (!state.UsesMagazine)
                _ammoText.text = "∞";
            else if (state.HasInfiniteReserve)
                _ammoText.text = $"{state.Magazine}/∞";
            else
                _ammoText.text = $"{state.Magazine}/{state.Reserve}";
        }

        private void ShowThrowable(ThrowableDefinition throwable, int count)
        {
            if (throwable != null && _throwableImage != null && throwable.Icon != null)
                _throwableImage.sprite = throwable.Icon;

            if (_throwableCountText != null)
                _throwableCountText.text = count.ToString();
        }
    }
}
