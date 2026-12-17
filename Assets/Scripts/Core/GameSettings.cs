using System;
using UnityEngine;

namespace PrismConflict.Core
{
    /// <summary>
    /// Player options saved between sessions: master volume (the audio listener), sound effect volume and visual effects.
    /// </summary>
    public static class GameSettings
    {
        private const string _masterVolumeKey = "Settings.MasterVolume";
        private const string _sfxVolumeKey = "Settings.SfxVolume";
        private const string _visualEffectsKey = "Settings.VisualEffects";

        public static float MasterVolume { get; private set; } = 1f;
        public static float SfxVolume { get; private set; } = 1f;
        public static bool VisualEffectsEnabled { get; private set; } = true;

        public static event Action Changed;

        public static void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
            PlayerPrefs.SetFloat(_masterVolumeKey, MasterVolume);
            Changed?.Invoke();
        }

        public static void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(_sfxVolumeKey, SfxVolume);
            Changed?.Invoke();
        }

        public static void SetVisualEffectsEnabled(bool enabled)
        {
            VisualEffectsEnabled = enabled;
            PlayerPrefs.SetInt(_visualEffectsKey, enabled ? 1 : 0);
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            Changed = null;
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(_masterVolumeKey, 1f));
            SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(_sfxVolumeKey, 1f));
            VisualEffectsEnabled = PlayerPrefs.GetInt(_visualEffectsKey, 1) == 1;
            AudioListener.volume = MasterVolume;
        }
    }
}
