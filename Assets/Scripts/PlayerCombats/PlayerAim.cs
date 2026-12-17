using PrismConflict.Controls;
using UnityEngine;

/// <summary>
/// Turns the mouse position into the player's aim direction. Optionally orbits a world space pivot, such as a weapon holder, toward the mouse.
/// The on screen crosshair is handled separately by CrosshairView.
/// </summary>
[DisallowMultipleComponent]
public class PlayerAim : MonoBehaviour
{
    [Header("Aim Pivot")]
    [Tooltip("Optional child of the player that orbits around it and points at the mouse. Leave empty if not needed.")]
    [SerializeField] private Transform aimTransform;

    [Tooltip("Distance between the player and the aim pivot.")]
    [SerializeField, Min(0f)] private float _orbitRadius = 1.5f;

    [Tooltip("Mouse positions closer than this to the player are ignored to avoid jitter.")]
    [SerializeField, Min(0f)] private float _deadZone = 0.1f;

    private Camera mainCamera;
    private IPointerPositionProvider _pointer = new MousePointerPositionProvider();

    public Vector2 AimDirection { get; private set; } = Vector2.right;
    public float AimAngle { get; private set; }
    public Vector2 AimPoint { get; private set; }

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    /// <summary>
    /// Replaces the pointer source, for example with a gamepad driven virtual cursor.
    /// </summary>
    public void SetPointerProvider(IPointerPositionProvider pointer)
    {
        if (pointer != null)
            _pointer = pointer;
    }

    private void Update()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null || !_pointer.TryGetScreenPosition(out Vector2 screenPosition))
            return;

        AimPoint = ScreenToWorld(screenPosition);

        Vector2 direction = AimPoint - (Vector2)transform.position;

        if (direction.sqrMagnitude < _deadZone * _deadZone)
            return;

        AimDirection = direction.normalized;
        AimAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        UpdatePivot();
    }

    private Vector2 ScreenToWorld(Vector2 screenPosition)
    {
        float depth = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        return mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
    }

    private void UpdatePivot()
    {
        if (aimTransform == null)
            return;

        aimTransform.position = transform.position + (Vector3)(AimDirection * _orbitRadius);
        aimTransform.rotation = Quaternion.Euler(0f, 0f, AimAngle);
    }
}
