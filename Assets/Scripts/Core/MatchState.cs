using System;
using UnityEngine;

namespace PrismConflict.Core
{
    /// <summary>
    /// Where the match is: waiting for the armies, running, or over. Also carries the one request that survives a scene
    /// reload, to open the legion selection again instead of the intro.
    /// </summary>
    public static class MatchState
    {
        private static bool _isLegionSelectionRequested;

        public static bool IsRunning { get; private set; }
        public static bool HasEnded { get; private set; }

        public static event Action Started;

        public static void Begin()
        {
            if (IsRunning || HasEnded)
                return;

            IsRunning = true;
            Started?.Invoke();
        }

        public static void End()
        {
            if (!IsRunning)
                return;

            IsRunning = false;
            HasEnded = true;
        }

        /// <summary>
        /// Clears the finished match before the scene reloads and asks the next load to open the legion selection.
        /// </summary>
        public static void PrepareRestart()
        {
            IsRunning = false;
            HasEnded = false;
            _isLegionSelectionRequested = true;
        }

        /// <summary>
        /// True once after a restart, so the intro is skipped only for that load.
        /// </summary>
        public static bool ConsumeLegionSelectionRequest()
        {
            bool isRequested = _isLegionSelectionRequested;
            _isLegionSelectionRequested = false;
            return isRequested;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            IsRunning = false;
            HasEnded = false;
            _isLegionSelectionRequested = false;
            Started = null;
        }
    }
}
