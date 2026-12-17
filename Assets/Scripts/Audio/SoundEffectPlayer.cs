using System.Collections.Generic;
using PrismConflict.Core;
using UnityEngine;

namespace PrismConflict.Audio
{
    /// <summary>
    /// Plays gameplay sounds through a fixed pool of audio voices. When every voice is busy the oldest one is reused,
    /// and the same clip cannot restart within a short interval, so large battles stay readable.
    /// Volume follows the SFX option; the master option is applied by the audio listener.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoundEffectPlayer : MonoBehaviour
    {
        [Header("Voices")]
        [Tooltip("How many world sounds can play at the same time.")]
        [SerializeField, Min(1)] private int _voiceCount = 24;

        [Tooltip("Seconds before the same clip may start again. Prevents dozens of identical shots from stacking.")]
        [SerializeField, Min(0f)] private float _sameClipInterval = 0.04f;

        [Header("Distance Falloff")]
        [Tooltip("Distance from the camera within which world sounds play at full volume.")]
        [SerializeField, Min(0f)] private float _minDistance = 12f;

        [Tooltip("Distance from the camera beyond which world sounds are silent.")]
        [SerializeField, Min(0f)] private float _maxDistance = 40f;

        private readonly Dictionary<AudioClip, float> _lastPlayTimes = new Dictionary<AudioClip, float>();
        private AudioSource[] _voices;
        private float[] _startTimes;
        private AudioSource _interfaceVoice;
        private Transform _listener;

        private float AudibleDistance => Mathf.Max(_minDistance + 1f, _maxDistance);

        private static SoundEffectPlayer _instance;

        public static SoundEffectPlayer Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindAnyObjectByType<SoundEffectPlayer>();

                if (_instance == null)
                    _instance = new GameObject("Sound Effect Player").AddComponent<SoundEffectPlayer>();

                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }

            _instance = this;
            CreateVoices();
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        /// <summary>
        /// Plays a sound at a world position. Distant sounds are quieter, and sounds beyond the falloff distance are skipped
        /// so they never take a voice from one the player can hear. O(v) for v voices; allocates nothing.
        /// </summary>
        public void Play(SoundCue cue, Vector2 position)
        {
            Vector3 worldPosition = new Vector3(position.x, position.y, 0f);

            if (!IsAudible(worldPosition) || !TryPrepare(cue, out AudioClip clip))
                return;

            int index = PickVoice();
            AudioSource voice = _voices[index];
            voice.transform.position = worldPosition;
            StartVoice(voice, clip, cue);
            _startTimes[index] = Time.unscaledTime;
        }

        /// <summary>
        /// Plays a sound without position, for menus and announcements. Keeps playing while the game is paused.
        /// </summary>
        public void PlayInterface(SoundCue cue)
        {
            if (TryPrepare(cue, out AudioClip clip))
                _interfaceVoice.PlayOneShot(clip, cue.Volume * GameSettings.SfxVolume);
        }

        private bool IsAudible(Vector3 position)
        {
            if (_listener == null)
            {
                AudioListener listener = FindAnyObjectByType<AudioListener>();

                if (listener == null)
                    return true;

                _listener = listener.transform;
            }

            float audibleDistance = AudibleDistance;
            return (_listener.position - position).sqrMagnitude < audibleDistance * audibleDistance;
        }

        private bool TryPrepare(SoundCue cue, out AudioClip clip)
        {
            clip = null;

            if (cue == null || !cue.HasClip || GameSettings.SfxVolume <= 0f)
                return false;

            clip = cue.PickClip();

            if (clip == null)
                return false;

            float now = Time.unscaledTime;

            if (_lastPlayTimes.TryGetValue(clip, out float lastTime) && now - lastTime < _sameClipInterval)
                return false;

            _lastPlayTimes[clip] = now;
            return true;
        }

        private static void StartVoice(AudioSource voice, AudioClip clip, SoundCue cue)
        {
            voice.clip = clip;
            voice.pitch = cue.PickPitch();
            voice.volume = cue.Volume * GameSettings.SfxVolume;
            voice.Play();
        }

        /// <summary>
        /// Returns a free voice, or the one that started longest ago when all are busy. O(v) for v voices (24); allocates nothing.
        /// </summary>
        private int PickVoice()
        {
            int oldest = 0;

            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying)
                    return i;

                if (_startTimes[i] < _startTimes[oldest])
                    oldest = i;
            }

            return oldest;
        }

        private void CreateVoices()
        {
            _voices = new AudioSource[_voiceCount];
            _startTimes = new float[_voiceCount];

            for (int i = 0; i < _voiceCount; i++)
            {
                AudioSource voice = new GameObject($"Voice {i}").AddComponent<AudioSource>();
                voice.transform.SetParent(transform, false);
                voice.playOnAwake = false;
                voice.spatialBlend = 1f;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = _minDistance;
                voice.maxDistance = AudibleDistance;
                voice.dopplerLevel = 0f;
                _voices[i] = voice;
            }

            _interfaceVoice = gameObject.AddComponent<AudioSource>();
            _interfaceVoice.playOnAwake = false;
            _interfaceVoice.spatialBlend = 0f;
            _interfaceVoice.ignoreListenerPause = true;
        }
    }
}
