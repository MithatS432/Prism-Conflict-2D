using System.Collections.Generic;
using PrismConflict.Legions;
using PrismConflict.Match;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// End-of-match screen. When the time is up it fades in over the frozen game with one row per legion, best first,
    /// and its button starts a new match from the legion selection. Runs on unscaled time because the game is paused.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchEndView : MonoBehaviour
    {
        [Header("Sources")]
        [Tooltip("Match flow that reports the final standings and restarts the game.")]
        [SerializeField] private MatchFlow _matchFlow;

        [Tooltip("Spawner of the local player, used to highlight the player's legion.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Panel")]
        [Tooltip("Group faded in when the match ends. Its object stays hidden until then.")]
        [SerializeField] private CanvasGroup _panelGroup;

        [Tooltip("Seconds the panel takes to fade in.")]
        [SerializeField, Min(0.01f)] private float _fadeTime = 1.2f;

        [Tooltip("Text that names the winning legion.")]
        [SerializeField] private TMP_Text _winnerText;

        [Tooltip("Winner line. {0} is replaced with the legion name.")]
        [SerializeField] private string _winnerFormat = "{0} wins the battle";

        [Header("Rows")]
        [Tooltip("Row copied once per legion. Kept inactive as a template.")]
        [SerializeField] private MatchEndRow _rowTemplate;

        [Tooltip("Button that starts a new match from the legion selection.")]
        [SerializeField] private Button _playAgainButton;

        private readonly List<MatchEndRow> _rows = new List<MatchEndRow>(8);
        private float _fadeProgress;
        private bool _isShowing;

        private void Awake()
        {
            _rowTemplate.gameObject.SetActive(false);
            _panelGroup.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_matchFlow == null)
            {
                Debug.LogWarning($"{name} has no MatchFlow, so the end-of-match screen never shows.", this);
                return;
            }

            _matchFlow.Finished += Show;
            _playAgainButton.onClick.AddListener(HandlePlayAgain);
        }

        private void OnDisable()
        {
            if (_matchFlow != null)
                _matchFlow.Finished -= Show;

            _playAgainButton.onClick.RemoveListener(HandlePlayAgain);
        }

        private void Update()
        {
            if (!_isShowing || _fadeProgress >= 1f)
                return;

            _fadeProgress = Mathf.MoveTowards(_fadeProgress, 1f, Time.unscaledDeltaTime / _fadeTime);
            _panelGroup.alpha = Mathf.SmoothStep(0f, 1f, _fadeProgress);
            _panelGroup.interactable = _fadeProgress >= 1f;
        }

        private void Show(IReadOnlyList<LegionResult> standings)
        {
            LegionDefinition localLegion = LocalLegion();

            for (int i = 0; i < standings.Count; i++)
                RowAt(i).Show(standings[i], standings[i].Legion == localLegion);

            for (int i = standings.Count; i < _rows.Count; i++)
                _rows[i].gameObject.SetActive(false);

            if (_winnerText != null && standings.Count > 0)
            {
                _winnerText.text = string.Format(_winnerFormat, standings[0].Legion.DisplayName);
                _winnerText.color = standings[0].Legion.ThemeColor;
            }

            _fadeProgress = 0f;
            _panelGroup.alpha = 0f;
            _panelGroup.interactable = false;
            _panelGroup.blocksRaycasts = true;
            _panelGroup.gameObject.SetActive(true);
            _playAgainButton.interactable = true;
            _isShowing = true;
        }

        private MatchEndRow RowAt(int index)
        {
            while (_rows.Count <= index)
                _rows.Add(Instantiate(_rowTemplate, _rowTemplate.transform.parent));

            MatchEndRow row = _rows[index];
            row.gameObject.SetActive(true);
            return row;
        }

        private LegionDefinition LocalLegion()
        {
            if (_gameStarter == null || _gameStarter.SpawnedPlayer == null)
                return null;

            return _gameStarter.SpawnedPlayer.TryGetComponent(out ILegionMember member) ? member.Legion : null;
        }

        private void HandlePlayAgain()
        {
            _playAgainButton.interactable = false;
            _matchFlow.Restart();
        }
    }
}
