using System;
using UnityEngine;

namespace PrismConflict.Units
{
    /// <summary>
    /// The one way a component follows the local player: it hears every spawn from the GameStarter and is bound at once
    /// when the player already exists. A missing GameStarter is reported instead of leaving the feature silently dead.
    /// </summary>
    public static class LocalPlayerBinding
    {
        public static void Subscribe(GameStarter starter, Action<BasePlayer> bind, Component owner, string lostFeature)
        {
            if (starter == null)
            {
                Debug.LogWarning($"{owner.name} has no GameStarter, so {lostFeature}.", owner);
                return;
            }

            starter.PlayerSpawned += bind;

            if (starter.SpawnedPlayer != null)
                bind(starter.SpawnedPlayer);
        }

        public static void Unsubscribe(GameStarter starter, Action<BasePlayer> bind)
        {
            if (starter != null)
                starter.PlayerSpawned -= bind;
        }
    }
}
