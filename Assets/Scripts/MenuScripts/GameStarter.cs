using System;
using UnityEngine;

/// <summary>
/// Spawns the selected legion's player, points the camera at it and starts the match timer.
/// </summary>
public class GameStarter : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Camera that follows the spawned player.")]
    [SerializeField] private Camera playerCamera;
    [Tooltip("Timer started when the player spawns.")]
    [SerializeField] private MatchTimer matchTimer;

    public event Action<BasePlayer> PlayerSpawned;

    public BasePlayer SpawnedPlayer { get; private set; }

    public void StartGame()
    {
        if (ChooseLegion.SelectedLegion == null)
        {
            Debug.LogError("No Legion Selected!");
            return;
        }

        SpawnPlayer();
    }

    private void SpawnPlayer()
    {
        LegionData selectedLegion = ChooseLegion.SelectedLegion;

        if (selectedLegion.spawnPoint == null)
        {
            Debug.LogError("Selected Legion has no spawn point!");
            return;
        }

        if (selectedLegion.playerPrefab == null)
        {
            Debug.LogError("Selected Legion has no player prefab!");
            return;
        }

        GameObject player = Instantiate(
            selectedLegion.playerPrefab,
            selectedLegion.spawnPoint.position,
            selectedLegion.spawnPoint.rotation
        );

        SpawnedPlayer = player.GetComponent<BasePlayer>();

        if (SpawnedPlayer != null)
            PlayerSpawned?.Invoke(SpawnedPlayer);

        CameraFollow cameraFollow = playerCamera.GetComponent<CameraFollow>();

        if (cameraFollow != null)
        {
            cameraFollow.SetTarget(player.transform);
        }
        else
        {
            Debug.LogError("CameraFollow component is missing from Main Camera!");
        }

        ChooseLegion.isGameStarted = true;

        if (matchTimer != null)
        {
            matchTimer.StartMatch();
        }
        else
        {
            Debug.LogWarning("MatchTimer is not assigned! Please assign it in the Inspector.");
        }
    }
}