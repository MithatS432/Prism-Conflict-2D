using PrismConflict.Legions;
using PrismConflict.Zones;
using UnityEngine;

namespace PrismConflict.Audio
{
    /// <summary>
    /// Plays a jingle when the player's legion captures a zone and another when it loses one.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZoneAnnouncer : MonoBehaviour
    {
        [Header("Audio")]
        [Tooltip("Played when the player's legion captures a zone.")]
        [SerializeField] private SoundCue _capturedSound = new SoundCue();

        [Tooltip("Played when the player's legion loses a zone.")]
        [SerializeField] private SoundCue _lostSound = new SoundCue();

        private void OnEnable() => CaptureZone.AnyOwnerChanged += HandleOwnerChanged;

        private void OnDisable() => CaptureZone.AnyOwnerChanged -= HandleOwnerChanged;

        private static LegionDefinition PlayerLegion()
        {
            LegionData selected = ChooseLegion.SelectedLegion;

            if (selected == null || selected.playerPrefab == null || !selected.playerPrefab.TryGetComponent(out LegionMember member))
                return null;

            return member.Legion;
        }

        private void HandleOwnerChanged(CaptureZone zone, LegionDefinition previous, LegionDefinition current)
        {
            LegionDefinition playerLegion = PlayerLegion();

            if (playerLegion == null)
                return;

            if (current == playerLegion)
                SoundEffects.PlayInterface(_capturedSound);
            else if (previous == playerLegion)
                SoundEffects.PlayInterface(_lostSound);
        }
    }
}
