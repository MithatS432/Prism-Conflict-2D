using System.Globalization;
using PrismConflict.Match;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// One line of the end-of-match board: the legion in its own color and its zones and kills.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchEndRow : MonoBehaviour
    {
        [Header("Cells")]
        [Tooltip("Legion name, drawn in the legion's color.")]
        [SerializeField] private TMP_Text _legionText;

        [Tooltip("Zones the legion holds when the time runs out.")]
        [SerializeField] private TMP_Text _zonesText;

        [Tooltip("Enemy soldiers, players included, the legion killed.")]
        [SerializeField] private TMP_Text _soldiersText;

        [Tooltip("Enemy tanks the legion destroyed.")]
        [SerializeField] private TMP_Text _tanksText;

        [Header("Highlight")]
        [Tooltip("Background shown only on the player's own legion.")]
        [SerializeField] private Image _highlight;

        [Tooltip("Text added after the name of the player's own legion.")]
        [SerializeField] private string _localSuffix = " (You)";

        public void Show(LegionResult result, bool isLocal)
        {
            _legionText.text = isLocal ? result.Legion.DisplayName + _localSuffix : result.Legion.DisplayName;
            _legionText.color = result.Legion.ThemeColor;
            _zonesText.text = result.ZonesCaptured.ToString(CultureInfo.InvariantCulture);
            _soldiersText.text = result.SoldiersKilled.ToString(CultureInfo.InvariantCulture);
            _tanksText.text = result.TanksKilled.ToString(CultureInfo.InvariantCulture);

            if (_highlight != null)
                _highlight.enabled = isLocal;
        }
    }
}
