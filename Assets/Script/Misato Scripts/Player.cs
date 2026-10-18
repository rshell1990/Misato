using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player controller owning the state machine and its shared services
/// (input buffer, movement, slide, ground detection, gravity and visuals).
/// Each concern is delegated to a small subsystem so it can evolve
/// independently (Single Responsibility Principle).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Health))]
public sealed class Player : MonoBehaviour
{
    /// <summary>Minimum |value| considered non-zero for gravity, facing and input decisions.</summary>
    public const float InputDeadzone = 0.1f;

    public PlayerState currentState;

    public PlayerIdleState idleState;
    public PlayerJumpState jumpState;
    public PlayerMoveState moveState;
    public PlayerAttackState attackState;
    public PlayerGameOverState gameOverState;

    [Header("Core Components")]
    public Combat combat;

    [Header("Components")]
    public Rigidbody2D rb;
    public PlayerInput playerInput;
    public Animator anim;
    public CapsuleCollider2D playerCollider;

    [Header("Movement Variables")]
    public float walkSpeed;
    public float runSpeed = 8;
    public float jumpForce;
    public float jumpCutMultiplier = .5f;
    public float normalGravity;
    public float fallGravity;
    public float jumpGravity;

    [Tooltip("How quickly horizontal speed ramps up to the target. Higher = snappier, lower = heavier.")]
    public float acceleration = 60f;

    [Tooltip("How quickly horizontal speed bleeds off when there is no input or the direction changes.")]
    public float deceleration = 45f;

    [Tooltip("Fraction of ground acceleration applied while airborne, so air control feels lighter than running.")]
    [Range(0f, 1f)]
    public float airControl = 0.65f;

    // ------------------------- Runtime State -------------------------

    private readonly PlayerInputBuffer input = new PlayerInputBuffer();
    private PlayerSlideController slide;
    private PlayerVisuals visuals;
    private Transform cachedTransform;

    /// <summary>Current horizontal facing: 1 = right, -1 = left.</summary>
    public int facingDirection { get; private set; } = 1;

    public bool isGrounded { get; private set; }
    public bool IsSliding => slide != null && slide.IsSliding;

    // Input intents exposed for the state machine, backed by the input buffer.
    public bool jumpPressed { get => input.JumpPressed; set => input.JumpPressed = value; }
    public bool jumpReleased { get => input.JumpReleased; set => input.JumpReleased = value; }
    public bool runPressed => input.RunPressed;
    public bool attackPressed => input.AttackPressed;
    public Vector2 moveInput => input.Move;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius;
    public LayerMask groundLayer;

    [Header("Slide Settings")]
    public float slideDuration = .6f;
    public float slideSpeed = 12;
    public float slideStopDuration = .15f;

    public float slideHeight;
    public Vector2 slideOffset;
    public float normalHeight;
    public Vector2 normalOffset;

    private void Awake()
    {
        cachedTransform = transform;

        idleState = new PlayerIdleState(this);
        jumpState = new PlayerJumpState(this);
        moveState = new PlayerMoveState(this);
        attackState = new PlayerAttackState(this);
        gameOverState = new PlayerGameOverState(this);

        slide = new PlayerSlideController(this, input);
        visuals = new PlayerVisuals(this);
    }

    private void Start()
    {
        rb.gravityScale = normalGravity;
        ChangeState(idleState);
    }

    private void Update()
    {
        currentState.Update();
        visuals.Tick(); // updates facing first, then animation parameters
        slide.Tick(Time.deltaTime);
    }

    private void FixedUpdate()
    {
        currentState.FixedUpdate();
        CheckGrounded();
    }
    public void ChangeState(PlayerState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    /// <summary>Called by the attack animation event when the attack clip ends.</summary>
    public void AttackAnimationFinished() => currentState.AttackAnimationFinished();


    /// <summary>Sets gravity based on the current vertical velocity phase.</summary>
    public void ApplyVariableGravity()
    {
        rb.gravityScale = PlayerGravity.Resolve(rb.linearVelocity.y, jumpGravity, fallGravity, normalGravity);
    }

    private void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    /// <summary>Updates facing from horizontal input and mirrors the sprite. No-op without input.</summary>
    public void UpdateFacing()
    {
        if (!input.TryGetHorizontalFacing(out int direction))
            return;

        facingDirection = direction;
        cachedTransform.localScale = new Vector3(facingDirection, 1f, 1f);
    }

    /// <summary>
    /// Ramps the rigidbody's horizontal velocity toward <paramref name="targetSpeed"/> instead of
    /// snapping to it. This is what gives movement weight: speed builds up and bleeds off rather
    /// than starting and stopping instantly. Airborne acceleration is scaled by <see cref="airControl"/>.
    /// </summary>
    public void MoveHorizontally(float targetSpeed)
    {
        float rate = Mathf.Approximately(targetSpeed, 0f) || Mathf.Sign(targetSpeed) != Mathf.Sign(rb.linearVelocity.x)
            ? deceleration
            : acceleration;

        if (!isGrounded)
            rate *= airControl;

        float x = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(x, rb.linearVelocity.y);
    }

    public void OnMove(InputValue value) => input.SetMove(value.Get<Vector2>());
    public void OnRun(InputValue value) => input.RunPressed = value.isPressed;
    public void OnSprint(InputValue value) => OnRun(value);
    public void OnAttack(InputValue value) => input.AttackPressed = value.isPressed;

    /// <summary>Returns true if an attack press is pending and clears it.</summary>
    public bool ConsumeAttackPress() => input.ConsumeAttackPress();

    public void OnJump(InputValue value)
    {
        if (value.isPressed)
            input.PressJump();
        else //Button Released
            input.ReleaseJump();
    }

    private void OnDrawGizmos()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}

/// <summary>
/// Pure mapping from vertical velocity to a gravity scale. Static and
/// side-effect free so the phase rules can be tested without a Player.
/// </summary>
public static class PlayerGravity
{
    public static float Resolve(float verticalVelocity, float jumpGravity, float fallGravity, float normalGravity)
    {
        return verticalVelocity < -Player.InputDeadzone ? fallGravity   // falling
             : verticalVelocity > Player.InputDeadzone ? jumpGravity   // rising
             : normalGravity;                                          // apex / resting
    }
}

/// <summary>
/// Centralised input state. States read buffered intents from here instead
/// of touching raw input fields, keeping transitions declarative.
/// </summary>
public sealed class PlayerInputBuffer
{
    public Vector2 Move { get; private set; }
    public bool RunPressed { get; set; }
    public bool AttackPressed { get; set; }
    public bool JumpPressed { get; set; }
    public bool JumpReleased { get; set; }

    public void SetMove(Vector2 move) => Move = move;

    public void PressJump()
    {
        JumpPressed = true;
        JumpReleased = false;
    }

    public void ReleaseJump() => JumpReleased = true;

    /// <summary>Returns true if an attack press is pending and clears it (consume-on-read).</summary>
    public bool ConsumeAttackPress()
    {
        if (!AttackPressed)
            return false;

        AttackPressed = false;
        return true;
    }

    /// <summary>Returns true and outputs the facing direction when horizontal input passes the deadzone.</summary>
    public bool TryGetHorizontalFacing(out int direction)
    {
        float x = Move.x;
        direction = x > Player.InputDeadzone ? 1 : x < -Player.InputDeadzone ? -1 : 0;
        return direction != 0;
    }
}

/// <summary>
/// Owns the crouch/slide behaviour: slide motion, post-slide stop window
/// and the input lock that prevents immediate re-triggering.
/// </summary>
public sealed class PlayerSlideController
{
    private enum SlidePhase
    {
        Idle,
        Sliding,
        Stopping
    }

    private readonly Player player;
    private readonly PlayerInputBuffer input;
    private readonly CapsuleCollider2D collider;

    private SlidePhase phase;
    private bool inputLocked;
    private float phaseTimer;

    public PlayerSlideController(Player player, PlayerInputBuffer input)
    {
        this.player = player;
        this.input = input;
        this.collider = player.playerCollider;
    }

    public bool IsSliding => phase == SlidePhase.Sliding;

    public void Tick(float deltaTime)
    {
        bool wasSliding = IsSliding;

        UpdatePhase(deltaTime);
        TryStartSlide();
        TryUnlockInput();

        UpdateCollider(wasSliding);
    }

    private void UpdatePhase(float deltaTime)
    {
        if (phase == SlidePhase.Idle)
            return;

        phaseTimer -= deltaTime;
        if (phaseTimer > 0f)
            ApplyPhaseVelocity();
        else
            EnterPhase(phase == SlidePhase.Sliding ? SlidePhase.Stopping : SlidePhase.Idle);
    }

    private void EnterPhase(SlidePhase newPhase)
    {
        phase = newPhase;
        switch (newPhase)
        {
            case SlidePhase.Sliding:
                phaseTimer = player.slideDuration;
                inputLocked = true;
                ApplyPhaseVelocity();
                break;
            case SlidePhase.Stopping:
                phaseTimer = player.slideStopDuration;
                break;
            case SlidePhase.Idle:
                phaseTimer = 0f;
                break;
        }
    }

    private void ApplyPhaseVelocity()
    {
        Rigidbody2D rb = player.rb;
        switch (phase)
        {
            case SlidePhase.Sliding:
                rb.linearVelocity = new Vector2(player.slideSpeed * player.facingDirection, rb.linearVelocity.y);
                break;
            case SlidePhase.Stopping:
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                break;
        }
    }

    private void UpdateCollider(bool wasSliding)
    {
        if (wasSliding == IsSliding)
            return;

        if (collider == null)
            return;

        if (IsSliding)
        {
            collider.size = new Vector2(collider.size.x, player.slideHeight);
            collider.offset = player.slideOffset;
        }
        else
        {
            collider.size = new Vector2(collider.size.x, player.normalHeight);
            collider.offset = player.normalOffset;
        }
    }

    private void TryStartSlide()
    {
        if (phase != SlidePhase.Idle || inputLocked)
            return;
        if (!player.isGrounded || !input.RunPressed || input.Move.y >= -Player.InputDeadzone)
            return;

        EnterPhase(SlidePhase.Sliding);
    }

    private void TryUnlockInput()
    {
        // Unlock once the stop window is done and the crouch input is released,
        // so the player can immediately start a new slide afterwards.
        if (phase != SlidePhase.Sliding && inputLocked && phaseTimer <= 0f && input.Move.y >= -Player.InputDeadzone)
            inputLocked = false;
    }
}

/// <summary>
/// Animator parameter hashes. Shared so every animator-facing subsystem uses
/// identical, allocation-free lookups.
/// </summary>
public static class PlayerAnimParams
{
    public static readonly int IsGrounded = Animator.StringToHash("isGrounded");
    public static readonly int IsSliding = Animator.StringToHash("isSliding");
    public static readonly int YVelocity = Animator.StringToHash("yVelocity");
}

/// <summary>
/// Drives animation parameters and the sprite mirror each frame,
/// isolated from gameplay logic.
/// </summary>
public sealed class PlayerVisuals
{
    private readonly Player player;

    public PlayerVisuals(Player player) => this.player = player;

    public void Tick()
    {
        if (!player.IsSliding) // facing is locked while sliding
            player.UpdateFacing();

        Animator anim = player.anim;
        anim.SetBool(PlayerAnimParams.IsGrounded, player.isGrounded);
        anim.SetBool(PlayerAnimParams.IsSliding, player.IsSliding);
        anim.SetFloat(PlayerAnimParams.YVelocity, player.rb.linearVelocity.y);
    }
}
