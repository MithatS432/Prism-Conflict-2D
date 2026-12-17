using PrismConflict.Units;
using UnityEngine;

namespace PrismConflict.Powers
{
    /// <summary>
    /// Fades a unit's sprites while it is cloaked and restores them afterwards.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnitConditions))]
    public sealed class CloakVisual : MonoBehaviour
    {
        private SpriteRenderer[] _renderers = System.Array.Empty<SpriteRenderer>();
        private float[] _originalAlpha = System.Array.Empty<float>();
        private UnitConditions _conditions;
        private float _cloakedAlpha = 0.35f;

        public void SetCloakedAlpha(float alpha) => _cloakedAlpha = alpha;

        private void Awake()
        {
            _conditions = GetComponent<UnitConditions>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalAlpha = new float[_renderers.Length];

            for (int i = 0; i < _renderers.Length; i++)
                _originalAlpha[i] = _renderers[i].color.a;
        }

        private void OnEnable()
        {
            _conditions.CloakChanged += Apply;
            Apply(_conditions.IsCloaked);
        }

        private void OnDisable()
        {
            _conditions.CloakChanged -= Apply;
            Apply(false);
        }

        private void Apply(bool isCloaked)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null)
                    continue;

                Color color = _renderers[i].color;
                color.a = isCloaked ? _originalAlpha[i] * _cloakedAlpha : _originalAlpha[i];
                _renderers[i].color = color;
            }
        }
    }
}
