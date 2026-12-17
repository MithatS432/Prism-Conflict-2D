using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// Trophies panel: colors each zone's reward texts with the color of the legion that owns the zone.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrophyBoardView : MonoBehaviour
    {
        [Header("Entries")]
        [Tooltip("One entry per zone.")]
        [SerializeField] private TrophyBoardEntry[] _entries = new TrophyBoardEntry[0];

        [Header("Style")]
        [Tooltip("Text color of zones that no legion owns.")]
        [SerializeField] private Color _unclaimedColor = Color.white;

        [Tooltip("Rewrites every text from the zone definition so the panel always matches the real rewards.")]
        [SerializeField] private bool _syncTextsWithRewards = true;

        private void OnEnable()
        {
            foreach (TrophyBoardEntry entry in _entries)
                entry.Bind(_unclaimedColor, _syncTextsWithRewards);
        }

        private void OnDisable()
        {
            foreach (TrophyBoardEntry entry in _entries)
                entry.Unbind();
        }
    }
}
