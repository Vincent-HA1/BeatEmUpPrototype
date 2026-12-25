
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Transform leftFootPoint;
    [SerializeField] Transform rightFootPoint;
    [SerializeField] Vector2 footSize = new Vector2(0.25f, 0.12f);

    [Header("Components")]
    Rigidbody2D rigid;
    InputHandler inputHandler;
    Animator anim;
    SpriteRenderer spriteRenderer;

    [Header("Ground Detection")]
    [SerializeField] LayerMask groundLayer;
    [SerializeField] float verticalOffsetForCheck = -0.3f;

    [Header("Movement")]
    [SerializeField] bool streetsOfRageMovement = true;
    [SerializeField] float groundMoveSpeed = 6f;
    [SerializeField] float airMoveSpeed = 3f;
    [SerializeField] float maxAirAccelerationChangeRate = 5f;
    [SerializeField]
    AnimationCurve airAccelCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Jumping")]
    [SerializeField] float jumpForce = 8.5f;
    [SerializeField] float extraJumpForce = 0.38f;
    [SerializeField] float maxVerticalVelocity = 15f;
    [SerializeField] float jumpBufferTime = 0.15f;
    [SerializeField] float coyoteTime = 0.08f;

    [Header("Gravity")]
    [SerializeField] float gravityForce = -35f;
    [SerializeField] float terminalNegativeVelocity = -45f;

    // Movement
    Vector2 movementInput;
    float xMovement;
    float yMovement;
    float currentHorizontalDir;
    float horizontalVelocity;
    float verticalVelocity;

    // Jumping
    float jumpBuffer;
    float coyoteBuffer;
    float jumpYPosition;

    bool isJumping;
    bool jumpedWhileMoving = false;
    bool stoppedHoldingJump;
    bool canActivateCoyote;

    bool cannotMove;

    public bool onGround { get; private set; }

    void Awake()
    {
        rigid = GetComponent<Rigidbody2D>();
        inputHandler = GetComponent<InputHandler>();
        anim = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        anim.SetFloat("Horizontal", 1);
        onGround = true;
    }

    void Update()
    {
        CheckGround();
        CollisionDetection();

        UpdateCoyoteBuffer();
        UpdateJumpBuffer();

        ProcessMovementInput();
        UpdateHorizontalMovement();

        UpdateAnimations();
    }

    void FixedUpdate()
    {
        ApplyMovement();
    }

    void CollisionDetection()
    {
        cannotMove = Physics2D.Raycast(transform.position + new Vector3(0, verticalOffsetForCheck), movementInput, 0.3f, groundLayer);

    }

    // ----------------------------------------
    // Ground Detection
    // ----------------------------------------

    void CheckGround()
    {
        bool left = Physics2D.OverlapBox(
            leftFootPoint.position,
            footSize,
            0,
            groundLayer
        );

        bool right = Physics2D.OverlapBox(
            rightFootPoint.position,
            footSize,
            0,
            groundLayer
        );

        //onGround = (left || right) ? true : onGround;

        if (onGround)
        {
            canActivateCoyote = true;

            if (verticalVelocity <= 0)
            {
                stoppedHoldingJump = false;
            }
        }
    }

    // ----------------------------------------
    // Coyote Time
    // ----------------------------------------

    void UpdateCoyoteBuffer()
    {
        if (!onGround && !isJumping && canActivateCoyote)
        {
            coyoteBuffer = coyoteTime;
            canActivateCoyote = false;
        }

        coyoteBuffer -= Time.deltaTime;
    }

    // ----------------------------------------
    // Jump Buffer
    // ----------------------------------------

    void UpdateJumpBuffer()
    {
        if (isJumping && !inputHandler.jumpHeld)
        {
            stoppedHoldingJump = true;
        }

        if (inputHandler.jumpPressed)
        {
            jumpBuffer = jumpBufferTime;
        }

        jumpBuffer -= Time.deltaTime;
    }

    // ----------------------------------------
    // Movement Input & Jumping
    // ----------------------------------------

    void ProcessMovementInput()
    {
        movementInput = new Vector2(
            inputHandler.movement.x,
            inputHandler.movement.y
        );

        if (jumpBuffer > 0 &&
            ((onGround || coyoteBuffer > 0) && !isJumping))
        {
            PerformJump();
        }
        else if (onGround &&
                 (!inputHandler.jumpHeld || jumpBuffer > 0) &&
                 verticalVelocity <= 0)
        {
            isJumping = false;
        }

        if (onGround || movementInput.x == 0)
        {
            xMovement = movementInput.x;
        }
        yMovement = movementInput.y;
    }

    void PerformJump()
    {
        verticalVelocity = jumpForce;

        isJumping = true;
        onGround = false;
        //Store the direction of movement at jump
        jumpedWhileMoving = movementInput.x != 0;
        currentHorizontalDir = movementInput.x;
        jumpYPosition = transform.position.y;
        stoppedHoldingJump = false;
        yMovement = 0;
        jumpBuffer = 0;
        coyoteBuffer = 0;
    }

    // ----------------------------------------
    // Horizontal Movement
    // ----------------------------------------

    void UpdateHorizontalMovement()
    {
        if (isJumping)
        {
            //Check if they jumped with a direction
            if (jumpedWhileMoving && streetsOfRageMovement)
            {
                //Keep moving in that direction
                xMovement = currentHorizontalDir;
            }
            else
            {
                //jumped while static, so do air acceleration
                if (xMovement != movementInput.x)
                {
                    float speedRatio = Mathf.Clamp01(
                        Mathf.Abs(xMovement)
                    );

                    float curveValue = airAccelCurve.Evaluate(speedRatio);

                    float acceleration =
                        curveValue * maxAirAccelerationChangeRate;

                    xMovement += Mathf.Sign(movementInput.x) *
                                 acceleration * Time.deltaTime;

                    if (Mathf.Abs(xMovement) > 1f)
                    {
                        xMovement = movementInput.x;
                    }
                }
            }
        }
        //if (currentHorizontalDir != movementInput.x)
        //{
        //    xMovement = currentHorizontalDir;
        //}

        //////If turn around in air, just keep direction
        ////if (xMovement != movementInput.x)
        ////{
        ////    //float speedRatio = Mathf.Clamp01(
        ////    //    Mathf.Abs(xMovement)
        ////    //);

        ////    //float curveValue = airAccelCurve.Evaluate(speedRatio);

        ////    //float acceleration =
        ////    //    curveValue * maxAirAccelerationChangeRate;

        ////    //xMovement += Mathf.Sign(movementInput.x) *
        ////    //             acceleration * Time.deltaTime;

        ////    //if (Mathf.Abs(xMovement) > 1f)
        ////    //{
        ////    //    xMovement = movementInput.x;
        ////    //}
        ////    xMovement = xMovement;
        ////}

    }

    // ----------------------------------------
    // Animation Updates
    // ----------------------------------------

    void UpdateAnimations()
    {
        // Horizontal movement
        if (movementInput.x != 0)
        {
            anim.SetFloat("Horizontal", movementInput.x);
            spriteRenderer.flipX = movementInput.x < 0;
        }

        anim.SetFloat("Speed", Mathf.Clamp(Mathf.Abs(Mathf.RoundToInt(movementInput.x)) + Mathf.Abs(Mathf.RoundToInt(movementInput.y)), 0, 1));

        // Jumping and falling
        anim.SetBool(
            "Jumping",
            isJumping && verticalVelocity > 0
        );

        anim.SetBool(
            "Falling",
            verticalVelocity < 0 && !onGround
        );
    }

    // ----------------------------------------
    // Physics Movement
    // ----------------------------------------

    void ApplyMovement()
    {
        if (cannotMove) return;

        if (!isJumping)
        {
            horizontalVelocity = groundMoveSpeed * xMovement;
        }
        else
        {
            horizontalVelocity = airMoveSpeed * xMovement;
        }

        //// Variable jump height
        //if (inputHandler.jumpHeld &&
        //    verticalVelocity > 0 &&
        //    !stoppedHoldingJump &&
        //    verticalVelocity < maxVerticalVelocity)
        //{
        //    verticalVelocity += extraJumpForce;
        //}

        float dx = horizontalVelocity * Time.fixedDeltaTime;

        float dy;

        if (onGround)// && verticalVelocity <= 0)
        {
            //verticalVelocity = 0;
            //move with y
            dy = groundMoveSpeed * yMovement * Time.fixedDeltaTime;
        }
        else
        {
            float verticalMovement;
            //Move with jump
            dy = verticalVelocity * Time.fixedDeltaTime +
                 0.5f * gravityForce *
                 Time.fixedDeltaTime * Time.fixedDeltaTime;

            //move with y as well if not traditional
            if (!streetsOfRageMovement)
            {
                verticalMovement = groundMoveSpeed * yMovement * Time.fixedDeltaTime;
                dy += verticalMovement;
                jumpYPosition += verticalMovement; //update the jump position as well relatively, so the jump end is still being tracked
            }
            verticalVelocity = Mathf.Max(
                terminalNegativeVelocity,
                verticalVelocity + gravityForce * Time.fixedDeltaTime
            );
        }

        Vector2 finalMovement = new Vector2(dx, dy);
        Vector2 newPos = rigid.position + finalMovement;

        rigid.MovePosition(newPos);
        //Check if the jump should end
        if (isJumping)
        {
            if (newPos.y < jumpYPosition)
            {
                print("back on ground");
                rigid.position = new Vector2(transform.position.x, jumpYPosition);
                onGround = true;
                isJumping = false;
            }
        }
    }

    // ----------------------------------------
    // Debug Ground Detection
    // ----------------------------------------

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        if (leftFootPoint != null)
        {
            Gizmos.DrawWireCube(
                leftFootPoint.position,
                footSize
            );
        }

        if (rightFootPoint != null)
        {
            Gizmos.DrawWireCube(
                rightFootPoint.position,
                footSize
            );
        }
    }
}
