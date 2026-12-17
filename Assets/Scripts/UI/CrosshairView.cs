using PrismConflict.Controls;
using PrismConflict.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PrismConflict.UI
{
    /// <summary>
    /// Moves a UI crosshair to the mouse position. Works with every canvas render mode.
    /// While the game is paused the crosshair hides and the normal cursor comes back for the menus.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class CrosshairView : MonoBehaviour
    {
        [Header("Cursor")]
        [Tooltip("Hides the operating system cursor while the crosshair is visible.")]
        [SerializeField] private bool _hideSystemCursor = true;

        private readonly IPointerPositionProvider _pointer = new MousePointerPositionProvider();
        private RectTransform _rectTransform;
        private RectTransform _parentRect;
        private Canvas _canvas;
        private Graphic _graphic;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _parentRect = transform.parent as RectTransform;
            TryGetComponent(out _graphic);

            Canvas canvas = GetComponentInParent<Canvas>(true);
            _canvas = canvas != null ? canvas.rootCanvas : null;
        }

        private void OnEnable()
        {
            GamePause.Changed += HandlePauseChanged;
            HandlePauseChanged(GamePause.IsPaused);
        }

        private void OnDisable()
        {
            GamePause.Changed -= HandlePauseChanged;

            if (_hideSystemCursor)
                Cursor.visible = true;
        }

        private void HandlePauseChanged(bool isPaused)
        {
            if (_graphic != null)
                _graphic.enabled = !isPaused;

            if (_hideSystemCursor)
                Cursor.visible = isPaused;
        }

        private void LateUpdate()
        {
            if (_parentRect == null || !_pointer.TryGetScreenPosition(out Vector2 screenPosition))
                return;

            Camera eventCamera = _canvas == null || _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(_parentRect, screenPosition, eventCamera, out Vector3 worldPosition))
                _rectTransform.position = worldPosition;
        }
    }
}
