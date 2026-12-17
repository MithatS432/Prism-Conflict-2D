using System;
using UnityEngine;

namespace PrismConflict.Core
{
    /// <summary>
    /// Pauses and resumes the match: freezes time and pauses every audio source that does not ignore listener pause.
    /// </summary>
    public static class GamePause
    {
        private static float _resumeTimeScale = 1f;

        public static bool IsPaused { get; private set; }

        public static event Action<bool> Changed;

        public static void Pause()
        {
            if (IsPaused)
                return;

            _resumeTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            IsPaused = true;
            Changed?.Invoke(true);
        }

        public static void Resume()
        {
            if (!IsPaused)
                return;

            Time.timeScale = _resumeTimeScale;
            AudioListener.pause = false;
            IsPaused = false;
            Changed?.Invoke(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            IsPaused = false;
            Changed = null;
            _resumeTimeScale = 1f;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
