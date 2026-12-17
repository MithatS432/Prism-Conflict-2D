using PrismConflict.Core;
using PrismConflict.Legions;
using PrismConflict.Stats;
using PrismConflict.Units;
using UnityEngine;

/// <summary>
/// Shared player behavior: input, movement and sprint. Speed comes from the unit stats, so legion traits and zone rewards change it.
/// Legion specific players derive from this class.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(UnitStats), typeof(LegionMember))]
[RequireComponent(typeof(Health), typeof(Stamina))]
public class BasePlayer : MonoBehaviour
{

    [Header("Component References")]
    protected Rigidbody2D playerRigidbody;
    protected SpriteRenderer playerSpriteRenderer;
    protected UnitStats _stats;
    protected Health _health;
    protected Stamina _stamina;


    [Header("Movement Settings")]
    [Tooltip("Walking speed before stat modifiers.")]
    [SerializeField] protected float moveSpeed = 5f;
    [Tooltip("Sprinting speed before stat modifiers. Sprinting spends stamina.")]
    [SerializeField] protected float sprintSpeed = 8f;
    [Tooltip("Degrees per second the body turns to face the walking direction.")]
    [SerializeField, Min(0f)] private float _turnSpeed = 720f;


    [Header("Input Settings")]
    protected float horizontalInput;
    protected float verticalInput;
    protected Vector2 moveDirection;
    protected bool isSprinting;

    protected virtual void Awake()
    {
        playerRigidbody = GetComponent<Rigidbody2D>();
        playerSpriteRenderer = GetComponent<SpriteRenderer>();
        _stats = GetComponent<UnitStats>();
        _health = GetComponent<Health>();
        _stamina = GetComponent<Stamina>();

        if (playerRigidbody == null)
        {
            Debug.LogError("Rigidbody2D is missing. Rigidbody2D is required for BasePlayer.");
            return;
        }

        playerRigidbody.gravityScale = 0f;
        playerRigidbody.freezeRotation = true;
    }

    protected virtual void OnEnable()
    {
    }

    protected virtual void OnDisable()
    {
    }

    protected virtual void Update()
    {
        HandleInput();
    }

    protected virtual void FixedUpdate()
    {
        HandleMovement();
    }

    protected virtual void HandleInput()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");

        isSprinting = Input.GetKey(KeyCode.LeftShift);
    }

    protected virtual void HandleMovement()
    {
        if (!CanMove())
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            return;
        }

        moveDirection = new Vector2(horizontalInput, verticalInput).normalized;

        bool isSprintActive = isSprinting && moveDirection != Vector2.zero && TrySprint(Time.fixedDeltaTime);

        float currentSpeed = isSprintActive ? sprintSpeed : moveSpeed;
        currentSpeed = _stats.Resolve(StatType.MovementSpeed, currentSpeed);

        if (isSprintActive)
            currentSpeed = _stats.Resolve(StatType.SprintSpeed, currentSpeed);

        playerRigidbody.linearVelocity = moveDirection * currentSpeed;

        if (moveDirection != Vector2.zero)
            FaceTowards(moveDirection);
    }

    /// <summary>
    /// Turns the body toward the walking direction: W faces 0 degrees, A 90, S 180 and D -90, diagonals in between.
    /// </summary>
    protected virtual void FaceTowards(Vector2 direction)
    {
        float target = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + SpriteFacing.ForwardOffset;
        playerRigidbody.MoveRotation(Mathf.MoveTowardsAngle(playerRigidbody.rotation, target, _turnSpeed * Time.fixedDeltaTime));
    }

    /// <summary>
    /// Whether the player may move this physics step. Nobody moves before the match has fully started, and dead players stand still.
    /// </summary>
    protected virtual bool CanMove() => MatchState.IsRunning && (_health == null || !_health.IsDead);

    /// <summary>
    /// Pays the stamina cost of one sprint step. Returns false when the player is too tired to sprint.
    /// </summary>
    protected virtual bool TrySprint(float deltaTime) => _stamina == null || _stamina.TryConsumeForSprint(deltaTime);
}
