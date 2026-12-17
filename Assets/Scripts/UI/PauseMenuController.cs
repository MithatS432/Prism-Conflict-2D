using PrismConflict.Audio;
using PrismConflict.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Esc opens the pause menu and freezes the match. Loadout opens the trophies panel and Options opens the options panel.
    /// Esc or a close button goes back one panel; closing the pause menu resumes the match.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [Tooltip("Main pause menu.")]
        [SerializeField] private GameObject _pausePanel;

        [Tooltip("Panel opened by the loadout button.")]
        [SerializeField] private GameObject _trophiesPanel;

        [Tooltip("Panel opened by the options button.")]
        [SerializeField] private GameObject _optionsPanel;

        [Header("Buttons")]
        [Tooltip("Closes the menu and resumes the match.")]
        [SerializeField] private Button _resumeButton;

        [Tooltip("Opens the trophies panel.")]
        [SerializeField] private Button _trophiesButton;

        [Tooltip("Opens the options panel.")]
        [SerializeField] private Button _optionsButton;

        [Tooltip("Quits the game.")]
        [SerializeField] private Button _quitButton;

        [Tooltip("Close (X) buttons of the sub panels. Each goes back one panel.")]
        [SerializeField] private Button[] _closeButtons = new Button[0];

        [Header("Behaviour")]
        [Tooltip("Key that opens the menu and goes back one panel.")]
        [SerializeField] private Key _backKey = Key.Escape;

        [Tooltip("Hides the pause menu while one of its sub panels is open.")]
        [SerializeField] private bool _hideCoveredPanels = true;

        [Tooltip("The menu can only open after a legion was chosen and the match started.")]
        [SerializeField] private bool _requireMatchStarted = true;

        [Header("Audio")]
        [Tooltip("Played when a menu panel opens or closes.")]
        [SerializeField] private SoundCue _clickSound = new SoundCue();

        private MenuPanelStack _panels;

        public bool IsOpen => _panels != null && _panels.Count > 0;

        private void Awake()
        {
            _panels = new MenuPanelStack(_hideCoveredPanels);
        }

        private void OnEnable()
        {
            AddListener(_resumeButton, CloseAll);
            AddListener(_trophiesButton, OpenTrophies);
            AddListener(_optionsButton, OpenOptions);
            AddListener(_quitButton, QuitGame);

            foreach (Button closeButton in _closeButtons)
                AddListener(closeButton, GoBack);
        }

        private void OnDisable()
        {
            RemoveListener(_resumeButton, CloseAll);
            RemoveListener(_trophiesButton, OpenTrophies);
            RemoveListener(_optionsButton, OpenOptions);
            RemoveListener(_quitButton, QuitGame);

            foreach (Button closeButton in _closeButtons)
                RemoveListener(closeButton, GoBack);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null || !keyboard[_backKey].wasPressedThisFrame)
                return;

            if (IsOpen)
                GoBack();
            else if (CanOpen())
                Open();
        }

        public void Open()
        {
            GamePause.Pause();
            _panels.Push(_pausePanel);
            SoundEffects.PlayInterface(_clickSound);
        }

        public void GoBack()
        {
            _panels.Pop();
            SoundEffects.PlayInterface(_clickSound);

            if (_panels.Count == 0)
                GamePause.Resume();
        }

        public void CloseAll()
        {
            _panels.Clear();
            GamePause.Resume();
            SoundEffects.PlayInterface(_clickSound);
        }

        private void OpenTrophies() => OpenSubPanel(_trophiesPanel);

        private void OpenOptions() => OpenSubPanel(_optionsPanel);

        private void OpenSubPanel(GameObject panel)
        {
            _panels.Push(panel);
            SoundEffects.PlayInterface(_clickSound);
        }

        private bool CanOpen() => !MatchState.HasEnded && (!_requireMatchStarted || ChooseLegion.isGameStarted);

        private static void QuitGame()
        {
            GamePause.Resume();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.AddListener(action);
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
                button.onClick.RemoveListener(action);
        }
    }
}
