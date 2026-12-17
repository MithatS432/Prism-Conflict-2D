using System;
using System.Collections.Generic;
using PrismConflict.AI;
using PrismConflict.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PrismConflict.Match
{
    /// <summary>
    /// Runs the match from start to end. It starts once every army stands on the field, so the player cannot move before
    /// the soldiers can. When the time is up it freezes the game, hands the final standings to the end screen and later
    /// reloads the scene straight into the legion selection.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MatchFlow : MonoBehaviour
    {
        [Header("Sources")]
        [Tooltip("Spawner whose finished armies start the match.")]
        [SerializeField] private LegionForceSpawner _forceSpawner;

        [Tooltip("Timer whose end finishes the match.")]
        [SerializeField] private MatchTimer _matchTimer;

        private readonly MatchScoreboard _scoreboard = new MatchScoreboard();
        private readonly List<LegionResult> _standings = new List<LegionResult>(8);

        /// <summary>
        /// Raised when the time is up, with every legion in final order.
        /// </summary>
        public event Action<IReadOnlyList<LegionResult>> Finished;

        private void OnEnable()
        {
            if (_forceSpawner == null || _matchTimer == null)
            {
                Debug.LogError($"{name} needs both the LegionForceSpawner and the MatchTimer, otherwise the match never starts or ends.", this);
                return;
            }

            _forceSpawner.ForcesSpawned += HandleForcesSpawned;
            _matchTimer.MatchEnded += HandleMatchEnded;
        }

        private void OnDisable()
        {
            if (_forceSpawner != null)
                _forceSpawner.ForcesSpawned -= HandleForcesSpawned;

            if (_matchTimer != null)
                _matchTimer.MatchEnded -= HandleMatchEnded;

            _scoreboard.StopCounting();
        }

        /// <summary>
        /// Starts a new match from the legion selection by reloading the scene.
        /// </summary>
        public void Restart()
        {
            MatchState.PrepareRestart();
            ChooseLegion.SelectedLegion = null;
            ChooseLegion.isGameStarted = false;
            GamePause.Resume();
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void HandleForcesSpawned()
        {
            _scoreboard.StartCounting();
            MatchState.Begin();
        }

        private void HandleMatchEnded()
        {
            MatchState.End();
            _scoreboard.StopCounting();
            _scoreboard.FillStandings(_standings);
            GamePause.Pause();
            Finished?.Invoke(_standings);
        }
    }
}
