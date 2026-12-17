using System;
using UnityEngine;

namespace PrismConflict.Audio
{
    /// <summary>
    /// A sound to play: one of several clips picked at random, with its own volume and a random pitch range.
    /// </summary>
    [Serializable]
    public sealed class SoundCue
    {
        [Tooltip("Clips to choose from. One is picked at random each time.")]
        [SerializeField] private AudioClip[] _clips = Array.Empty<AudioClip>();

        [Tooltip("Volume of this sound before the SFX volume option.")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("Random pitch between x and y, so repeated sounds do not feel identical.")]
        [SerializeField] private Vector2 _pitchRange = new Vector2(0.95f, 1.05f);

        public SoundCue()
        {
        }

        public SoundCue(AudioClip clip, float volume = 1f)
        {
            _clips = clip != null ? new[] { clip } : Array.Empty<AudioClip>();
            _volume = volume;
        }

        public bool HasClip => _clips != null && _clips.Length > 0;
        public float Volume => _volume;

        public AudioClip PickClip()
        {
            if (!HasClip)
                return null;

            return _clips[UnityEngine.Random.Range(0, _clips.Length)];
        }

        public float PickPitch() => UnityEngine.Random.Range(Mathf.Min(_pitchRange.x, _pitchRange.y), Mathf.Max(_pitchRange.x, _pitchRange.y));
    }
}
