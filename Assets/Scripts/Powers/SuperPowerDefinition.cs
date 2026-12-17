using PrismConflict.Audio;
using PrismConflict.Effects;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// A legion's super power. It charges with kills and goes off with one key press. Subclasses decide what it does.
    /// </summary>
    public abstract class SuperPowerDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Name shown in the UI.")]
        [SerializeField] private string _displayName = "Super Power";

        [Tooltip("Short explanation shown to the player.")]
        [SerializeField, TextArea(2, 4)] private string _description = string.Empty;

        [Tooltip("Icon of the power.")]
        [SerializeField] private Sprite _icon;

        [Header("Feedback")]
        [Tooltip("Played where the power is used.")]
        [SerializeField] private SoundCue _activationSound = new SoundCue();

        [Tooltip("Effect spawned on the user when the power is used. Respects the visual effects option.")]
        [SerializeField] private GameObject _activationEffect;

        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;

        public void Activate(in SuperPowerContext context)
        {
            SoundEffects.Play(_activationSound, context.Origin);
            VisualEffects.Spawn(_activationEffect, context.Origin);
            Execute(context);
        }

        protected abstract void Execute(in SuperPowerContext context);
    }
}
