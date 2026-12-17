using UnityEngine;

namespace PrismConflict.Audio
{
    /// <summary>
    /// Short entry point for playing sound cues from gameplay code.
    /// </summary>
    public static class SoundEffects
    {
        public static void Play(SoundCue cue, Vector2 position)
        {
            if (cue != null && cue.HasClip)
                SoundEffectPlayer.Instance.Play(cue, position);
        }

        public static void PlayInterface(SoundCue cue)
        {
            if (cue != null && cue.HasClip)
                SoundEffectPlayer.Instance.PlayInterface(cue);
        }
    }
}
