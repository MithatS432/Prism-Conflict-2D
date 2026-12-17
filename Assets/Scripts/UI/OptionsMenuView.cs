using PrismConflict.Audio;
using PrismConflict.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Connects the options panel to the saved settings: master volume, sound effect volume and visual effects.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OptionsMenuView : MonoBehaviour
    {
        [Header("Controls")]
        [Tooltip("Slider for the master volume (the audio listener). Range 0 to 1.")]
        [SerializeField] private Slider _masterVolumeSlider;

        [Tooltip("Slider for gunshots, explosions and other sound effects. Range 0 to 1.")]
        [SerializeField] private Slider _sfxVolumeSlider;

        [Tooltip("Turns explosion, blood and other visual effects on or off.")]
        [SerializeField] private Toggle _visualEffectsToggle;

        [Header("Feedback")]
        [Tooltip("Played when the SFX slider is released so the new volume can be heard.")]
        [SerializeField] private SoundCue _sfxPreviewSound = new SoundCue();

        private void OnEnable()
        {
            if (_masterVolumeSlider != null)
            {
                _masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
                _masterVolumeSlider.onValueChanged.AddListener(GameSettings.SetMasterVolume);
            }

            if (_sfxVolumeSlider != null)
            {
                _sfxVolumeSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
                _sfxVolumeSlider.onValueChanged.AddListener(HandleSfxVolumeChanged);
            }

            if (_visualEffectsToggle != null)
            {
                _visualEffectsToggle.SetIsOnWithoutNotify(GameSettings.VisualEffectsEnabled);
                _visualEffectsToggle.onValueChanged.AddListener(GameSettings.SetVisualEffectsEnabled);
            }
        }

        private void OnDisable()
        {
            if (_masterVolumeSlider != null)
                _masterVolumeSlider.onValueChanged.RemoveListener(GameSettings.SetMasterVolume);

            if (_sfxVolumeSlider != null)
                _sfxVolumeSlider.onValueChanged.RemoveListener(HandleSfxVolumeChanged);

            if (_visualEffectsToggle != null)
                _visualEffectsToggle.onValueChanged.RemoveListener(GameSettings.SetVisualEffectsEnabled);
        }

        private void HandleSfxVolumeChanged(float volume)
        {
            GameSettings.SetSfxVolume(volume);
            SoundEffects.PlayInterface(_sfxPreviewSound);
        }
    }
}
