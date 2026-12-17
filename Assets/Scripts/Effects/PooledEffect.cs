using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// One reusable copy of a cosmetic effect. It hides itself when its lifetime ends so the pool can play it again.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class PooledEffect : MonoBehaviour
    {
        private float _releaseTime;

        public bool IsPlaying => gameObject.activeSelf;

        /// <summary>
        /// Restarts the effect at a new place. Turning the object off and on replays its particle systems from the start.
        /// </summary>
        internal void Play(Vector3 position, Quaternion rotation, float releaseTime)
        {
            GameObject effect = gameObject;

            if (effect.activeSelf)
                effect.SetActive(false);

            transform.SetPositionAndRotation(position, rotation);
            _releaseTime = releaseTime;
            effect.SetActive(true);
        }

        private void Update()
        {
            if (Time.time >= _releaseTime)
                gameObject.SetActive(false);
        }
    }
}
