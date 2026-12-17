using UnityEngine;

namespace PrismConflict.Effects
{
    /// <summary>
    /// Keeps a child such as a drop shadow at the same offset below its parent and unrotated while the parent turns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UprightChild : MonoBehaviour
    {
        private Transform _parent;
        private Vector3 _worldOffset;

        private void Awake()
        {
            _parent = transform.parent;

            if (_parent == null)
            {
                Debug.LogWarning($"{name} has no parent to stay upright under.", this);
                enabled = false;
                return;
            }

            _worldOffset = Vector3.Scale(transform.localPosition, _parent.lossyScale);
        }

        private void LateUpdate() => transform.SetPositionAndRotation(_parent.position + _worldOffset, Quaternion.identity);
    }
}
