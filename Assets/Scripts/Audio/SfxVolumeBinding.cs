using PrismConflict.Core;
using UnityEngine;

namespace PrismConflict.Audio
{
    /// <summary>
    /// Scales an existing audio source by the SFX volume option. The volume set in the inspector is the maximum.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxVolumeBinding : MonoBehaviour
    {
        private AudioSource _source;
        private float _baseVolume;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            _baseVolume = _source.volume;
        }

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply() => _source.volume = _baseVolume * GameSettings.SfxVolume;
    }
}
