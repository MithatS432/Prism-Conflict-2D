using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.UI
{
    /// <summary>
    /// Connects the health and stamina bars to the player that the GameStarter spawns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerHud : MonoBehaviour
    {
        [Header("Source")]
        [Tooltip("Spawner that reports the local player.")]
        [SerializeField] private GameStarter _gameStarter;

        [Header("Bars")]
        [Tooltip("Bar that shows the player's health.")]
        [SerializeField] private ResourceBar _healthBar = new ResourceBar();

        [Tooltip("Bar that shows the player's stamina.")]
        [SerializeField] private ResourceBar _staminaBar = new ResourceBar();

        private void OnEnable()
        {
            LocalPlayerBinding.Subscribe(_gameStarter, Bind, this, "the health and stamina bars stay empty");
        }

        private void OnDisable()
        {
            LocalPlayerBinding.Unsubscribe(_gameStarter, Bind);

            _healthBar.Unbind();
            _staminaBar.Unbind();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _healthBar.Tick(deltaTime);
            _staminaBar.Tick(deltaTime);
        }

        private void Bind(BasePlayer player)
        {
            player.TryGetComponent(out Health health);
            player.TryGetComponent(out Stamina stamina);

            _healthBar.Bind(health);
            _staminaBar.Bind(stamina);
        }
    }
}
