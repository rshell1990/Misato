using UnityEditor.Build;
using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    public PlayerState currentState;

    public PlayerIdleState idleState;
    public PlayerJumpState jumpState;
    public PlayerMoveState moveState;
    public PlayerAttackState attackState;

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

    public int facingDirection = 1;

    //Inputs
    public Vector2 moveInput;
    public bool runPressed;
    public bool jumpPressed;
    public bool jumpReleased;
    public bool attackPressed;


    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius;
    public LayerMask groundLayer;
    public bool isGrounded;

    [Header("Slide Settings")]
    public float slideDuration = .6f;
    public float slideSpeed = 12;
    public float slideStopDuration = .15f;

    public float slideHeight;
    public Vector2 slideOffset;
    public float normalHeight;
    public Vector2 normalOffset;

    private bool isSliding;
    private bool slideInputLocked; 
    private float slideTimer;
    private float slideStopTimer;


    private void Awake()
    {
        idleState = new PlayerIdleState(this);
        jumpState = new PlayerJumpState(this);
        moveState = new PlayerMoveState(this);
        attackState = new PlayerAttackState(this);
    }




    private void Start()
    {
        rb.gravityScale = normalGravity;

        ChangeState(idleState); 
    }
    void Update()
    {
        currentState.Update();
        if(!isSliding )
            Flip();
        HandleAnimations();
        HandleSlide();
    }

    void FixedUpdate()
    {
        currentState.FixedUpdate();
        CheckGrounded();

        
    }
    public void ChangeState(PlayerState newState)
    {
        if(currentState != null)
            currentState.Exit();
        currentState = newState;
        currentState.Enter();
    }


    private void HandleSlide()
    {


        if (isSliding)
        {
            slideTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(slideSpeed * facingDirection, rb.linearVelocity.y);
            if(slideTimer <= 0)
            {
                isSliding = false;
                slideStopTimer = slideStopDuration;
            }
        }

        if(slideStopTimer > 0)
        {
            slideStopTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        }

        if (isGrounded && runPressed && moveInput.y < -.1f && !isSliding && !slideInputLocked)
        {
            isSliding = true;
            slideInputLocked = true;
            slideTimer = slideDuration;
        }

        if(slideStopTimer < 0 && moveInput.y >= -.1f)
        {
            slideInputLocked = false;

        }
    }

    public void ApplyVariableGravity()
    {
        if (rb.linearVelocity.y < -0.1f) //falling
        {
            rb.gravityScale = fallGravity;
        }
        else if (rb.linearVelocity.y > 0.1f) //rising
        {
            rb.gravityScale = jumpGravity;
        }
        else
        {
            rb.gravityScale = normalGravity;
        }
    }

    void CheckGrounded()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }


    void HandleAnimations()
    {


        anim.SetBool("isGrounded", isGrounded);
        anim.SetBool("isSliding", isSliding);

        anim.SetFloat("yVelocity", rb.linearVelocity.y);

    }





    void Flip()
    {
        if(moveInput.x > 0.1f)
        {
            facingDirection = 1;
        }
        else if (moveInput.x < -0.1f)
        {
            facingDirection = -1;
        }


        transform.localScale = new Vector3(facingDirection, 1,1);

    }

    public void AttackAnimationFinished()
    {
        currentState.AttackAnimationFinished();
    }


    public void OnMove(InputValue value)
    {

        moveInput = value.Get<Vector2>();
    }

    public  void OnRun (InputValue value)
    {
        runPressed = value.isPressed;
    }



    public void OnAttack(InputValue value)
    {
        attackPressed = value.isPressed;

    }


    public void OnJump(InputValue value)
    {
        if(value.isPressed)
        {
            jumpPressed = true;
            jumpReleased = false;
        }
        else //Button Released
        {
            jumpReleased = true;
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
