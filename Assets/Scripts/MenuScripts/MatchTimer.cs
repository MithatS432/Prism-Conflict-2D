using System;
using UnityEngine;
using TMPro;

/// <summary>
/// Counts the match down and raises MatchEnded when the time runs out.
/// </summary>
public class MatchTimer : MonoBehaviour
{
    public static MatchTimer Instance { get; private set; }

    [Header("Match Settings")]
    [Tooltip("Text that shows the remaining time as mm:ss.")]
    [SerializeField] private TextMeshProUGUI timerText;
    [Tooltip("Match length in seconds.")]
    [SerializeField] private float matchDuration = 1200f;
    private float currentTime;
    private bool isMatchActive = false;
    private int _shownSeconds = -1;
    public float GetCurrentTime() => currentTime;
    public bool IsMatchActive() => isMatchActive;

    public event Action MatchEnded;


    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
        currentTime = matchDuration;
        UpdateTimerUI();
    }

    private void Update()
    {
        if (!isMatchActive) return;

        if (currentTime > 0)
        {
            currentTime -= Time.deltaTime;
            currentTime = Mathf.Max(0, currentTime);
            UpdateTimerUI();

            if (currentTime <= 0)
            {
                EndMatch();
            }
        }
    }
    /// <summary>
    /// Rewrites the text only when the shown second changes, so the per-frame countdown builds no strings.
    /// </summary>
    private void UpdateTimerUI()
    {
        int wholeSeconds = Mathf.FloorToInt(currentTime);

        if (timerText == null || wholeSeconds == _shownSeconds)
            return;

        _shownSeconds = wholeSeconds;
        timerText.text = FormatTime(currentTime);
    }

    private string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60f);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60f);
        return $"{minutes:00}:{seconds:00}";
    }




    #region Match Control Methods
    public void StartMatch()
    {
        isMatchActive = true;
        currentTime = matchDuration;
        UpdateTimerUI();
    }

    public void PauseMatch()
    {
        isMatchActive = false;
    }

    public void ResumeMatch()
    {
        isMatchActive = true;
    }

    private void EndMatch()
    {
        isMatchActive = false;
        MatchEnded?.Invoke();
    }
    #endregion
}