using UnityEngine;
using System.Collections;

/// <summary>
/// Plays the background music playlist in order and loops it.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    private AudioSource audioSource;

    [Tooltip("Music tracks played one after another.")]
    [SerializeField] private AudioClip[] audioClips;

    [Tooltip("Keeps the music playing while the game is paused.")]
    [SerializeField] private bool _playWhilePaused = true;

    private int currentClipIndex;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.ignoreListenerPause = _playWhilePaused;
    }

    private void Start()
    {
        StartCoroutine(PlayPlaylist());
    }

    private IEnumerator PlayPlaylist()
    {
        while (true)
        {
            audioSource.clip = audioClips[currentClipIndex];
            audioSource.Play();

            yield return new WaitForSecondsRealtime(audioSource.clip.length);

            currentClipIndex++;

            if (currentClipIndex >= audioClips.Length)
                currentClipIndex = 0;
        }
    }
}
