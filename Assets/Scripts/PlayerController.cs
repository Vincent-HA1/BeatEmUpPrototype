
//using UnityEngine;
//using System.Collections.Generic;

//public class PlayerController : MonoBehaviour
//{

//    [Header("References")]
//    [SerializeField] Transform leftFootPoint;
//    [SerializeField] Transform rightFootPoint;
//    [Tooltip("The Game object that holds the sprite renderer and animator of this cahracter")]
//    [SerializeField] Transform visual;


//    [Header("Collision")]
//    [SerializeField] BoxCollider2D movementCollider;
//    [SerializeField] LayerMask obstacleLayer;

//    [SerializeField] float collisionSkin = 0.02f;
//    [SerializeField] float heightTolerance = 0.05f;
//    [SerializeField] float platformDepthTolerance = 0.01f;
//    [Tooltip("Extra height tolerance for checking for platforms to land on")]
//    [SerializeField] float landingTolerance = 0.05f;
//    [SerializeField] Vector2 footSize = new Vector2(0.25f, 0.12f);

//    ContactFilter2D obstacleFilter;

//    readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>();


//    // Components

//    Rigidbody2D rigid;
//    InputHandler inputHandler;
//    Animator anim;
//    SpriteRenderer spriteRenderer;

//    // Movement

//    [Header("Movement")]
//    [SerializeField] bool streetsOfRageMovement = true;
//    [SerializeField] float groundMoveSpeed = 6f;
//    [SerializeField] float airMoveSpeed = 3f;
//    [SerializeField] float maxAirAccelerationChangeRate = 5f;
//    [SerializeField] AnimationCurve airAccelCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

//    Vector2 movementInput;

//    float xMovement;
//    float yMovement;

//    float currentHorizontalDir;
//    float horizontalVelocity;

//    bool jumpedWhileMoving;

//    // Jumping

//    [Header("Jumping")]
//    [SerializeField] float jumpForce = 8.5f;

//    [SerializeField] float jumpBufferTime = 0.15f;
//    [SerializeField] float coyoteTime = 0.08f;

//    [Header("Gravity")]
//    [SerializeField] float gravityForce = -35f;
//    [SerializeField] float terminalNegativeVelocity = -45f;

//    float verticalVelocity;

//    float jumpBuffer;
//    float coyoteBuffer;

//    bool isJumping;

//    public bool onGround { get; private set; }


//    // World Coordinates

//    [Header("Coordinates")]
//    [SerializeField] float startingHeight = 0f;

//    [Tooltip("Set to zero if you are not sorting using visual Z. Change the sign if your sorting direction is reversed.")]
//    [SerializeField] float visualDepthZScale = 0f;

//    float height;

//    WorldObject currentPlatform;

//    Vector3 visualStartPosition; //Initial offset to the visual from this transform

//    public float Height => height;

//    public float Depth => rigid != null
//        ? rigid.position.y
//        : transform.position.y;


//    void Awake()
//    {
//        RetrieveComponents();
//        IntialiseObstacleFilter();
//        // Make sure we are handling gravity manually.
//        rigid.gravityScale = 0f;
//        height = startingHeight;
//    }

//    void RetrieveComponents()
//    {
//        rigid = GetComponent<Rigidbody2D>();
//        inputHandler = GetComponent<InputHandler>();
//        if (visual != null)
//        {
//            visualStartPosition = visual.localPosition;
//            anim = visual.GetComponentInChildren<Animator>();
//            spriteRenderer = visual.GetComponentInChildren<SpriteRenderer>();
//        }

//        if (rigid == null ||
//            inputHandler == null ||
//            movementCollider == null ||
//            visual == null)
//        {
//            Debug.LogError(
//                "PlayerController is missing a required reference.",
//                this
//            );

//            enabled = false;
//            return;
//        }
//    }

//    void IntialiseObstacleFilter()
//    {
//        // Include triggers in obstacle casts.
//        obstacleFilter = new ContactFilter2D();

//        obstacleFilter.useLayerMask = true;
//        obstacleFilter.layerMask = obstacleLayer;
//        obstacleFilter.useTriggers = true;
//    }

//    void Start()
//    {
//        //Find something to stand on initially
//        currentPlatform = FindPlatformAtHeight(
//            height,
//            Vector2.zero
//        );

//        //Set initial on ground status
//        if (currentPlatform != null || Mathf.Approximately(height, 0f))
//        {
//            onGround = true;
//        }
//        else
//        {
//            onGround = false;
//            isJumping = true;
//        }
//    }


//    void Update()
//    {
//        UpdateJumpBuffer();
//        UpdateCoyoteBuffer();
//        ProcessMovementInput();
//        UpdateHorizontalMovement();
//        UpdateAnimations();
//    }


//    void LateUpdate()
//    {
//        UpdateVisualPosition();
//    }

//    void UpdateVisualPosition()
//    {
//        if (visual == null)
//            return;

//        Vector3 visualPosition = visualStartPosition;
//        // Elevation.
//        visualPosition.y += height;
//        // make sure the z sorting is through the depth (so further back things appear behind). Add height so things at the same depth (but taller height) appear in front 
//        visualPosition.z += rigid.position.y * visualDepthZScale - height;
//        visual.localPosition = visualPosition;
//    }

//    void FixedUpdate()
//    {
//        ApplyMovement();
//    }


//    // ========================================
//    // HEIGHT-BASED OBSTACLE COLLISION
//    // ========================================

//    bool IsBlockedByHeight(WorldObject obj)
//    {
//        // Objects without WorldObject always block.
//        if (obj == null)
//            return true;

//        // Objects taller than the player block them.
//        // Lower objects are ignored.

//        return obj.Height > height + heightTolerance;
//    }


//    float GetAllowedMovement(
//        Vector2 origin,
//        Vector2 size,
//        Vector2 direction,
//        float movement)
//    {
//        if (Mathf.Abs(movement) < 0.001f)
//            return movement;

//        // Convert axis direction to the actual movement direction.
//        direction *= Mathf.Sign(movement);

//        float requestedDistance = Mathf.Abs(movement);

//        // Cast slightly further to maintain collision skin.
//        float castDistance =
//            requestedDistance + collisionSkin;

//        obstacleHits.Clear();

//        Physics2D.BoxCast(
//            origin,
//            size,
//            0f,
//            direction,
//            obstacleFilter,
//            obstacleHits,
//            castDistance
//        );

//        float allowedDistance = requestedDistance;

//        Bounds playerBounds = new Bounds(origin, size);

//        foreach (RaycastHit2D hit in obstacleHits)
//        {
//            if (hit.collider == null)
//                continue;

//            if (hit.collider.attachedRigidbody == rigid)
//                continue;

//            WorldObject obj =
//                hit.collider.GetComponentInParent<WorldObject>();

//            // Ignore objects below the player's height.
//            if (!IsBlockedByHeight(obj))
//                continue;

//            float safeDistance = Mathf.Max(
//                0f,
//                hit.distance - collisionSkin
//            );

//            allowedDistance = Mathf.Min(
//                allowedDistance,
//                safeDistance
//            );

//        }


//        return Mathf.Sign(movement) * allowedDistance;
//    }


//    Vector2 ResolveMovement(Vector2 movement)
//    {
//        Bounds bounds = movementCollider.bounds;

//        // --------------------------------
//        // Horizontal movement
//        // --------------------------------

//        float allowedX = GetAllowedMovement(
//            bounds.center,
//            bounds.size,
//            Vector2.right,
//            movement.x
//        );

//        // --------------------------------
//        // Depth movement
//        // --------------------------------

//        // Start the second cast from the position
//        // reached after the horizontal movement.

//        Vector2 shiftedCenter =
//            (Vector2)bounds.center +
//            Vector2.right * allowedX;

//        float allowedY = GetAllowedMovement(
//            shiftedCenter,
//            bounds.size,
//            Vector2.up,
//            movement.y
//        );
//        return new Vector2(allowedX, allowedY);
//    }


//    // ========================================
//    // PLATFORM WIDTH AND DEPTH
//    // ========================================

//    bool FootOverlapsPlatformWidth(
//        WorldObject platform,
//        Vector2 footPosition)
//    {
//        if (platform == null)
//            return false;

//        Collider2D widthCollider =
//            platform.PlatformWidthCollider;

//        if (widthCollider == null)
//            return false;

//        Bounds bounds = widthCollider.bounds;

//        // Only check X.
//        // The collider's Y bounds are ignored.

//        float footMinX =
//            footPosition.x - footSize.x * 0.5f;

//        float footMaxX =
//            footPosition.x + footSize.x * 0.5f;

//        return footMaxX >= bounds.min.x &&
//               footMinX <= bounds.max.x;
//    }


//    //bool IsWithinPlatformDepth(
//    //    WorldObject platform,
//    //    float playerDepth)
//    //{
//    //    if (platform == null)
//    //        return false;

//    //    // Higher Y = further back.
//    //    // There is no back boundary.

//    //    return playerDepth >=
//    //           platform.PlatformDepth - platformDepthTolerance;
//    //}

//    bool IsWithinPlatformDepth(
//    WorldObject platform,
//    float playerDepth)
//    {
//        return playerDepth >= platform.MinDepth - platformDepthTolerance;
//    }


//    // ========================================
//    // FIND PLATFORM AT CURRENT HEIGHT
//    // ========================================

//    WorldObject FindPlatformAtHeight(
//        float targetHeight,
//        Vector2 groundMovement)
//    {
//        WorldObject bestPlatform = null;

//        float bestDifference = float.MaxValue;

//        // Predict foot positions after ground movement.

//        Vector2 leftPosition =
//            (Vector2)leftFootPoint.position + groundMovement;

//        Vector2 rightPosition =
//            (Vector2)rightFootPoint.position + groundMovement;

//        float playerDepth = Depth + groundMovement.y;

//        foreach (WorldObject obj in WorldObject.ActiveObjects)
//        {
//            if (obj == null || !obj.IsPlatform)
//                continue;

//            if (obj.PlatformWidthCollider == null)
//                continue;

//            float difference = Mathf.Abs(
//                obj.Height - targetHeight
//            );

//            if (difference > heightTolerance)
//                continue;

//            // Check width only.

//            bool left = FootOverlapsPlatformWidth(
//                obj,
//                leftPosition
//            );

//            bool right = FootOverlapsPlatformWidth(
//                obj,
//                rightPosition
//            );

//            if (!left && !right)
//                continue;

//            // Check depth separately.

//            if (!IsWithinPlatformDepth(obj, playerDepth))
//                continue;

//            // Choose the closest height match.

//            if (difference < bestDifference)
//            {
//                bestDifference = difference;
//                bestPlatform = obj;
//            }
//        }

//        return bestPlatform;
//    }


//    // ========================================
//    // LANDING DETECTION
//    // ========================================

//    WorldObject FindLandingSurface(
//        float previousHeight,
//        float nextHeight,
//        Vector2 groundMovement)
//    {
//        WorldObject bestPlatform = null;

//        Vector2 leftPosition =
//            (Vector2)leftFootPoint.position + groundMovement;

//        Vector2 rightPosition =
//            (Vector2)rightFootPoint.position + groundMovement;

//        float playerDepth = Depth + groundMovement.y;

//        foreach (WorldObject obj in WorldObject.ActiveObjects)
//        {
//            if (obj == null || !obj.IsPlatform)
//                continue;

//            if (obj.PlatformWidthCollider == null)
//                continue;

//            // Only land when descending through the platform height.

//            //bool crossedHeight =
//            //    previousHeight > obj.Height &&
//            //    nextHeight <= obj.Height;

//            bool crossedHeight =
//                previousHeight >= obj.Height - landingTolerance &&
//                nextHeight <= obj.Height;

//            print(obj.Height);
//            print(nextHeight);
//            if (!crossedHeight)
//                continue;

//            // Check width.

//            bool left = FootOverlapsPlatformWidth(
//                obj,
//                leftPosition
//            );

//            bool right = FootOverlapsPlatformWidth(
//                obj,
//                rightPosition
//            );

//            if (!left && !right)
//                continue;

//            // Check depth separately.

//            if (!IsWithinPlatformDepth(obj, playerDepth))
//                continue;

//            // Choose the highest valid surface.

//            if (bestPlatform == null ||
//                obj.Height > bestPlatform.Height)
//            {
//                bestPlatform = obj;
//            }
//            print(obj);
//        }

//        return bestPlatform;
//    }


//    void LandOnPlatform(WorldObject platform)
//    {
//        currentPlatform = platform;

//        height = platform.Height;

//        verticalVelocity = 0f;

//        isJumping = false;
//        onGround = true;

//        coyoteBuffer = 0f;

//        jumpedWhileMoving = false;
//    }


//    // ========================================
//    // WALKING OFF PLATFORMS
//    // ========================================

//    //Vector2 ResolvePlatformEdge(Vector2 movement)
//    //{
//    //    if (!onGround || currentPlatform == null)
//    //        return movement;

//    //    // Predict the positions after movement.

//    //    Vector2 predictedLeft =
//    //        (Vector2)leftFootPoint.position + movement;

//    //    Vector2 predictedRight =
//    //        (Vector2)rightFootPoint.position + movement;

//    //    float predictedDepth =
//    //        Depth + movement.y;

//    //    // Width support.

//    //    bool leftSupported = FootOverlapsPlatformWidth(
//    //        currentPlatform,
//    //        predictedLeft
//    //    );

//    //    bool rightSupported = FootOverlapsPlatformWidth(
//    //        currentPlatform,
//    //        predictedRight
//    //    );

//    //    bool widthSupported =
//    //        leftSupported || rightSupported;

//    //    // Depth support.

//    //    bool depthSupported = IsWithinPlatformDepth(
//    //        currentPlatform,
//    //        predictedDepth
//    //    );

//    //    // Still supported by the platform.

//    //    if (widthSupported && depthSupported)
//    //        return movement;

//    //    // The player wants to leave the platform.

//    //    if (currentPlatform.CanWalkOff)
//    //    {
//    //        StartFalling();

//    //        return movement;
//    //    }

//    //    // --------------------------------
//    //    // Walking off is not allowed.
//    //    // Restrict the movement.
//    //    // --------------------------------

//    //    Vector2 allowedMovement = movement;

//    //    // Prevent crossing the front depth boundary.

//    //    if (!depthSupported)
//    //    {
//    //        float movementToBoundary =
//    //            currentPlatform.PlatformDepth - Depth;

//    //        allowedMovement.y = Mathf.Max(
//    //            allowedMovement.y,
//    //            movementToBoundary
//    //        );
//    //    }

//    //    // Prevent leaving the platform width.

//    //    if (!widthSupported)
//    //    {
//    //        allowedMovement.x = 0f;
//    //    }

//    //    return allowedMovement;
//    //}

//    Vector2 ResolvePlatformEdge(Vector2 movement)
//    {
//        if (!onGround || currentPlatform == null)
//            return movement;

//        Vector2 allowedMovement = movement;

//        // --------------------------------
//        // MAX Walk DEPTH: Always block (when on the platform)
//        // --------------------------------

//        float predictedDepth = Depth + allowedMovement.y;

//        if (predictedDepth > currentPlatform.MaxWalkDepth)
//        {
//            allowedMovement.y =
//                currentPlatform.MaxWalkDepth - Depth;
//        }

//        // --------------------------------
//        // Check platform width
//        // --------------------------------

//        Vector2 predictedLeft =
//            (Vector2)leftFootPoint.position + allowedMovement;

//        Vector2 predictedRight =
//            (Vector2)rightFootPoint.position + allowedMovement;

//        bool leftSupported = FootOverlapsPlatformWidth(
//            currentPlatform,
//            predictedLeft
//        );

//        bool rightSupported = FootOverlapsPlatformWidth(
//            currentPlatform,
//            predictedRight
//        );

//        bool widthSupported = leftSupported || rightSupported;

//        // --------------------------------
//        // Check MIN depth
//        // --------------------------------

//        predictedDepth = Depth + allowedMovement.y;

//        bool minDepthSupported =
//            predictedDepth >= currentPlatform.MinDepth -
//            platformDepthTolerance;

//        // --------------------------------
//        // Still on platform?
//        // --------------------------------

//        if (widthSupported && minDepthSupported)
//            return allowedMovement;

//        // --------------------------------
//        // Can walk off?
//        // --------------------------------

//        if (currentPlatform.CanWalkOff)
//        {
//            StartFalling();
//            return allowedMovement;
//        }

//        // --------------------------------
//        // Cannot walk off: restrict movement
//        // --------------------------------

//        // Prevent crossing minimum depth.
//        if (!minDepthSupported)
//        {
//            allowedMovement.y = Mathf.Max(
//                allowedMovement.y,
//                currentPlatform.MinDepth - Depth
//            );
//        }

//        // Prevent leaving platform width.
//        if (!widthSupported)
//        {
//            allowedMovement.x = 0f;
//        }

//        return allowedMovement;
//    }


//    void StartFalling()
//    {
//        currentPlatform = null;

//        onGround = false;
//        isJumping = true;

//        verticalVelocity = 0f;

//        jumpedWhileMoving = false;

//        // Allow coyote time after leaving the platform.

//        coyoteBuffer = coyoteTime;
//    }


//    // ========================================
//    // JUMP HEIGHT / GRAVITY
//    // ========================================

//    void UpdateJumpHeight(
//        float dt,
//        Vector2 groundMovement)
//    {
//        if (!isJumping)
//            return;

//        print("updatejump height");
//        float previousHeight = height;

//        float nextHeight =
//            height +
//            verticalVelocity * dt +
//            0.5f * gravityForce * dt * dt;

//        float nextVelocity = Mathf.Max(
//            terminalNegativeVelocity,
//            verticalVelocity + gravityForce * dt
//        );

//        // Check for landing while descending.

//        if (nextVelocity < 0f &&
//            nextHeight < previousHeight)
//        {
//            print("check for platform");
//            WorldObject landingSurface = FindLandingSurface(
//                previousHeight,
//                nextHeight,
//                groundMovement
//            );

//            if (landingSurface != null)
//            {
//                LandOnPlatform(landingSurface);

//                return;
//            }
//        }

//        height = nextHeight;

//        verticalVelocity = nextVelocity;
//    }


//    // ========================================
//    // INPUT / JUMPING
//    // ========================================

//    void UpdateJumpBuffer()
//    {
//        if (inputHandler.jumpPressed)
//        {
//            jumpBuffer = jumpBufferTime;
//        }

//        jumpBuffer = Mathf.Max(
//            0f,
//            jumpBuffer - Time.deltaTime
//        );
//    }


//    void UpdateCoyoteBuffer()
//    {
//        coyoteBuffer = Mathf.Max(
//            0f,
//            coyoteBuffer - Time.deltaTime
//        );
//    }


//    void ProcessMovementInput()
//    {
//        movementInput = inputHandler.movement;

//        // Jump buffering and coyote time.

//        if (jumpBuffer > 0f &&
//            (onGround || coyoteBuffer > 0f))
//        {
//            PerformJump();
//        }

//        // Horizontal movement.

//        if (onGround || movementInput.x == 0)
//        {
//            xMovement = movementInput.x;
//        }

//        // Depth movement.

//        if (!isJumping || !streetsOfRageMovement)
//        {
//            yMovement = movementInput.y;
//        }
//        else
//        {
//            yMovement = 0f;
//        }
//    }


//    void PerformJump()
//    {
//        verticalVelocity = jumpForce;

//        isJumping = true;
//        onGround = false;

//        jumpedWhileMoving = movementInput.x != 0;

//        currentHorizontalDir = movementInput.x;

//        // Height starts at the current platform height.
//        // Jump physics increases it from here.

//        jumpBuffer = 0f;
//        coyoteBuffer = 0f;

//        // No longer standing on the previous platform.

//        currentPlatform = null;

//        if (streetsOfRageMovement)
//        {
//            yMovement = 0f;
//        }
//    }


//    // ========================================
//    // HORIZONTAL MOVEMENT
//    // ========================================

//    void UpdateHorizontalMovement()
//    {
//        if (!isJumping)
//            return;

//        // Streets of Rage movement:
//        // Maintain the direction jumped in.

//        if (jumpedWhileMoving && streetsOfRageMovement)
//        {
//            xMovement = currentHorizontalDir;
//        }
//        else
//        {
//            if (Mathf.Approximately(
//                xMovement,
//                movementInput.x))
//                return;

//            float speedRatio = Mathf.Clamp01(
//                Mathf.Abs(xMovement)
//            );

//            float curveValue = airAccelCurve.Evaluate(
//                speedRatio
//            );

//            float acceleration = Mathf.Max(
//                0.1f,
//                curveValue * maxAirAccelerationChangeRate
//            );

//            xMovement = Mathf.MoveTowards(
//                xMovement,
//                movementInput.x,
//                acceleration * Time.deltaTime
//            );
//        }
//    }


//    // ========================================
//    // ANIMATIONS
//    // ========================================

//    void UpdateAnimations()
//    {
//        if (anim == null)
//            return;

//        if (movementInput.x != 0)
//        {
//            anim.SetFloat("Horizontal", movementInput.x);

//            if (spriteRenderer != null)
//            {
//                spriteRenderer.flipX = movementInput.x < 0;
//            }
//        }

//        anim.SetFloat(
//            "Speed",
//            Mathf.Clamp(
//                Mathf.Abs(Mathf.RoundToInt(movementInput.x)) +
//                Mathf.Abs(Mathf.RoundToInt(movementInput.y)),
//                0,
//                1
//            )
//        );

//        anim.SetBool(
//            "Jumping",
//            isJumping && verticalVelocity > 0
//        );

//        anim.SetBool(
//            "Falling",
//            verticalVelocity < 0 && !onGround
//        );
//    }


//    // ========================================
//    // PHYSICS MOVEMENT
//    // ========================================

//    void ApplyMovement()
//    {
//        float dt = Time.fixedDeltaTime;

//        horizontalVelocity = isJumping
//            ? airMoveSpeed * xMovement
//            : groundMoveSpeed * xMovement;

//        float dx = horizontalVelocity * dt;

//        float depthMovement = 0f;

//        // Ground depth movement.
//        // Air depth movement is optional.

//        if (onGround || !streetsOfRageMovement)
//        {
//            depthMovement =
//                groundMoveSpeed * yMovement * dt;
//        }

//        Vector2 groundMovement = new Vector2(
//            dx,
//            depthMovement
//        );

//        // Resolve obstacle collisions.

//        Vector2 allowedMovement = ResolveMovement(
//            groundMovement
//        );

//        // Check platform boundaries.

//        allowedMovement = ResolvePlatformEdge(
//            allowedMovement
//        );

//        // Move Rigidbody in X and depth only.

//        rigid.MovePosition(
//            rigid.position + allowedMovement
//        );

//        // Jumping modifies height independently.

//        UpdateJumpHeight(
//            dt,
//            allowedMovement
//        );
//    }


//    // ========================================
//    // Debug Shapes
//    // ========================================

//    void OnDrawGizmosSelected()
//    {
//        Gizmos.color = Color.green;

//        if (leftFootPoint != null)
//        {
//            Gizmos.DrawWireCube(
//                leftFootPoint.position,
//                footSize
//            );
//        }

//        if (rightFootPoint != null)
//        {
//            Gizmos.DrawWireCube(
//                rightFootPoint.position,
//                footSize
//            );
//        }
//    }
//}


using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Handles player input, movement, jumping, platform support and
/// height-aware obstacle collision.
/// </summary>
public class PlayerController : MonoBehaviour
{

    [Header("References")]
    [SerializeField] Transform leftFootPoint;
    [SerializeField] Transform rightFootPoint;
    [Tooltip("The Game object that holds the sprite renderer and animator of this cahracter")]
    [SerializeField] Transform visual;

    [Header("Collision")]
    [SerializeField] BoxCollider2D movementCollider;
    [SerializeField] LayerMask obstacleLayer;

    [SerializeField] float collisionSkin = 0.02f;
    [SerializeField] float heightTolerance = 0.05f;
    [SerializeField] float platformDepthTolerance = 0.01f;
    [Tooltip("Extra height tolerance for checking for platforms to land on")]
    [SerializeField] float landingTolerance = 0.05f;
    [SerializeField] Vector2 footSize = new Vector2(0.25f, 0.12f);

    ContactFilter2D obstacleFilter;

    readonly List<RaycastHit2D> obstacleHits = new List<RaycastHit2D>();

    // Cached component references

    Rigidbody2D rigid;
    InputHandler inputHandler;
    Animator anim;
    SpriteRenderer spriteRenderer;

    // Movement state and settings

    [Header("Movement")]
    [SerializeField] bool streetsOfRageMovement = true;
    [SerializeField] float groundMoveSpeed = 6f;
    [SerializeField] float airMoveSpeed = 3f;
    [SerializeField] float maxAirAccelerationChangeRate = 5f;
    [SerializeField] AnimationCurve airAccelCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    Vector2 movementInput;

    float xMovement;
    float yMovement;

    float currentHorizontalDir;
    float horizontalVelocity;

    bool jumpedWhileMoving;

    // Jump and gravity state

    [Header("Jumping")]
    [SerializeField] float jumpForce = 8.5f;

    [SerializeField] float jumpBufferTime = 0.15f;
    [SerializeField] float coyoteTime = 0.08f;

    [Header("Gravity")]
    [SerializeField] float gravityForce = -35f;
    [SerializeField] float terminalNegativeVelocity = -45f;

    float verticalVelocity;

    float jumpBuffer;
    float coyoteBuffer;

    bool isJumping;

    public bool onGround { get; private set; }

    // World height and depth state

    [Header("Coordinates")]
    [SerializeField] float startingHeight = 0f;

    [Tooltip("Set to zero if you are not sorting using visual Z. Change the sign if your sorting direction is reversed.")]
    [SerializeField] float visualDepthZScale = 0f;

    float height;

    WorldObject currentPlatform;

    Vector3 visualStartPosition; //Initial offset to the visual from this transform

    public float Height => height;

    public float Depth => rigid != null
        ? rigid.position.y
        : transform.position.y;

    void Awake()
    {
        RetrieveComponents();
        IntialiseObstacleFilter();
        // Make sure we are handling gravity manually.
        rigid.gravityScale = 0f;
        height = startingHeight;
    }

    void RetrieveComponents()
    {
        rigid = GetComponent<Rigidbody2D>();
        inputHandler = GetComponent<InputHandler>();
        if (visual != null)
        {
            visualStartPosition = visual.localPosition;
            anim = visual.GetComponentInChildren<Animator>();
            spriteRenderer = visual.GetComponentInChildren<SpriteRenderer>();
        }

        if (rigid == null ||
            inputHandler == null ||
            movementCollider == null ||
            visual == null)
        {
            Debug.LogError(
                "PlayerController is missing a required reference.",
                this
            );

            enabled = false;
            return;
        }
    }

    void IntialiseObstacleFilter()
    {
        // Include triggers in obstacle casts.
        obstacleFilter = new ContactFilter2D();

        obstacleFilter.useLayerMask = true;
        obstacleFilter.layerMask = obstacleLayer;
        obstacleFilter.useTriggers = true;
    }

    void Start()
    {
        //Find something to stand on initially
        currentPlatform = FindPlatformAtHeight(height, Vector2.zero);

        //Set initial on ground status
        if (currentPlatform != null || Mathf.Approximately(height, 0f))
        {
            onGround = true;
        }
        else
        {
            onGround = false;
            isJumping = true;
        }
    }

    void Update()
    {
        UpdateJumpBuffer();
        UpdateCoyoteBuffer();
        ProcessMovementInput();
        UpdateHorizontalMovement();
        UpdateAnimations();
    }

    // Input and jump handling

    void UpdateJumpBuffer()
    {
        if (inputHandler.jumpPressed)
        {
            jumpBuffer = jumpBufferTime;
        }

        jumpBuffer = Mathf.Max(0f,jumpBuffer - Time.deltaTime);
    }

    void UpdateCoyoteBuffer()
    {
        coyoteBuffer = Mathf.Max(0f, coyoteBuffer - Time.deltaTime);
    }

    void ProcessMovementInput()
    {
        movementInput = inputHandler.movement;

        // Jump buffering and coyote time.

        if (jumpBuffer > 0f && (onGround || coyoteBuffer > 0f))
        {
            PerformJump();
        }

        // Horizontal movement.

        if (onGround || movementInput.x == 0)
        {
            xMovement = movementInput.x;
        }

        // Depth movement. Streets of rage style movement means no moving in depth when jumping

        if (!isJumping || !streetsOfRageMovement)
        {
            yMovement = movementInput.y;
        }
        else
        {
            yMovement = 0f;
        }
    }

    void PerformJump()
    {
        verticalVelocity = jumpForce;

        isJumping = true;
        onGround = false;

        jumpedWhileMoving = movementInput.x != 0;

        currentHorizontalDir = movementInput.x;

        jumpBuffer = 0f;
        coyoteBuffer = 0f;

        // A jump means we're longer standing on the previous platform.

        currentPlatform = null;

        if (streetsOfRageMovement)
        {
            yMovement = 0f;
        }
    }

    // Horizontal air control

    void UpdateHorizontalMovement()
    {
        if (!isJumping)
            return;

        // Streets of Rage movement:
        // Maintain the direction jumped in.

        if (jumpedWhileMoving && streetsOfRageMovement)
        {
            xMovement = currentHorizontalDir;
        }
        else
        {
            //Otherwise, accelerate based on the curve
            if (Mathf.Approximately(xMovement, movementInput.x)) return;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(xMovement));
            float curveValue = airAccelCurve.Evaluate(speedRatio);
            float acceleration = Mathf.Max(0.1f, curveValue * maxAirAccelerationChangeRate);

            xMovement = Mathf.MoveTowards(xMovement, movementInput.x, acceleration * Time.deltaTime);
        }
    }

    // Animation parameters

    void UpdateAnimations()
    {
        if (anim == null)
            return;

        if (movementInput.x != 0)
        {
            anim.SetFloat("Horizontal", movementInput.x);

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = movementInput.x < 0;
            }
        }
        anim.SetFloat("Speed", movementInput.magnitude);

        anim.SetBool("Jumping", isJumping && verticalVelocity > 0d);

        anim.SetBool("Falling", verticalVelocity < 0 && !onGround);
    }


    void LateUpdate()
    {
        UpdateVisualPosition();
    }

    void UpdateVisualPosition()
    {
        if (visual == null)
            return;

        Vector3 visualPosition = visualStartPosition;
        // Elevation.
        visualPosition.y += height;
        // make sure the z sorting is through the depth (so further back things appear behind). Add height so things at the same depth (but taller height) appear in front
        visualPosition.z += rigid.position.y * visualDepthZScale - height;
        visual.localPosition = visualPosition;
    }

    void FixedUpdate()
    {
        ApplyMovement();
    }

    // Height-aware obstacle collision

    bool IsBlockedByHeight(WorldObject obj)
    {
        // Objects without WorldObject always block.
        if (obj == null)
            return true;

        // Objects taller than the player block them.
        // Lower objects are ignored.

        return obj.Height > height + heightTolerance;
    }

    float GetAllowedMovement(Vector2 origin, Vector2 size, Vector2 direction, float movement)
    {
        if (Mathf.Abs(movement) < 0.001f)
            return movement;

        // Convert axis direction to the actual direction of movement
        direction *= Mathf.Sign(movement);

        float requestedDistance = Mathf.Abs(movement);

        // Cast slightly further to maintain collision skin.
        float castDistance =
            requestedDistance + collisionSkin;

        obstacleHits.Clear();

        Physics2D.BoxCast(origin, size, 0f, direction, obstacleFilter, obstacleHits, castDistance);

        float allowedDistance = requestedDistance;

        Bounds playerBounds = new Bounds(origin, size);

        foreach (RaycastHit2D hit in obstacleHits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.attachedRigidbody == rigid)
                continue;

            WorldObject obj = hit.collider.GetComponentInParent<WorldObject>();

            // Ignore objects below the player's height.
            if (!IsBlockedByHeight(obj))
                continue;

            float safeDistanceToMove = Mathf.Max(0f, hit.distance - collisionSkin);

            allowedDistance = Mathf.Min(allowedDistance, safeDistanceToMove); //Only move as much is allowed

        }

        return Mathf.Sign(movement) * allowedDistance;
    }

    Vector2 ResolveMovement(Vector2 movement)
    {
        Bounds bounds = movementCollider.bounds;
        float allowedX = GetAllowedMovement(bounds.center, bounds.size, Vector2.right, movement.x);
        // Start the second cast from the position reached after the horizontal movement.

        Vector2 shiftedCenter = (Vector2)bounds.center + Vector2.right * allowedX;

        float allowedY = GetAllowedMovement(shiftedCenter, bounds.size, Vector2.up, movement.y);
        return new Vector2(allowedX, allowedY);
    }

    // Physics movement

    void ApplyMovement()
    {
        float dt = Time.fixedDeltaTime;

        horizontalVelocity = isJumping ? airMoveSpeed * xMovement : groundMoveSpeed * xMovement;
        float dx = horizontalVelocity * dt;
        float depthMovement = 0f;

        //Only enable aerial depth movement if not using traditional controls
        if (onGround || !streetsOfRageMovement)
        {
            depthMovement = groundMoveSpeed * yMovement * dt;
        }

        Vector2 groundMovement = new Vector2(dx, depthMovement);

        // Resolve obstacle collisions.
        Vector2 allowedMovement = ResolveMovement(groundMovement);
        // Check platform boundaries.
        allowedMovement = ResolvePlatformEdge(allowedMovement);
        // Move Rigidbody in X and depth only.
        rigid.MovePosition(rigid.position + allowedMovement);
        // Jumping modifies height independently
        UpdateJumpHeight(dt, allowedMovement);
    }

    // Vertical movement, jump height and gravity

    void UpdateJumpHeight(float dt, Vector2 groundMovement)
    {
        if (!isJumping)
            return;

        float previousHeight = height;

        //Update with SUVAT
        float nextHeight = height + verticalVelocity * dt + 0.5f * gravityForce * dt * dt;

        float nextVelocity = Mathf.Max(terminalNegativeVelocity, verticalVelocity + gravityForce * dt);

        // Check for landing while descending.

        if (nextVelocity < 0f && nextHeight < previousHeight)
        {
            WorldObject landingSurface = FindLandingSurface(previousHeight, nextHeight, groundMovement);

            if (landingSurface != null)
            {
                LandOnPlatform(landingSurface);

                return;
            }
        }

        //Update height and velocity
        height = nextHeight;
        verticalVelocity = nextVelocity;
    }


    // Platform support checks

    //Check if player feet are inside the platform width

    bool FootOverlapsPlatformWidth(WorldObject platform, Vector2 footPosition)
    {
        if (platform == null)
            return false;

        Collider2D widthCollider = platform.PlatformWidthCollider;

        if (widthCollider == null)
            return false;

        Bounds bounds = widthCollider.bounds;

        // Only check x (width) bounds
        float footMinX = footPosition.x - footSize.x * 0.5f;

        float footMaxX = footPosition.x + footSize.x * 0.5f;

        return footMaxX >= bounds.min.x && footMinX <= bounds.max.x;
    }

    bool IsWithinPlatformDepth(WorldObject platform, float playerDepth)
    {
        return playerDepth >= platform.MinDepth - platformDepthTolerance;
    }


    // Checks whether the player's feet are supported by a platform
    // at the predicted horizontal and depth position.
    bool IsValidPlatformPosition(WorldObject platform, Vector2 leftPosition, Vector2 rightPosition, float playerDepth)
    {
        if (platform == null || !platform.IsPlatform)
            return false;

        if (platform.PlatformWidthCollider == null)
            return false;

        // Check whether either foot overlaps the platform width.
        bool left = FootOverlapsPlatformWidth(platform, leftPosition);

        bool right = FootOverlapsPlatformWidth(platform, rightPosition);

        if (!left && !right)
            return false;

        // Check the platform's depth boundary.
        return IsWithinPlatformDepth(platform, playerDepth);
    }


    // Find a platform at the player's current height.
    WorldObject FindPlatformAtHeight(float targetHeight, Vector2 groundMovement)
    {
        WorldObject bestPlatform = null;
        float bestDifference = float.MaxValue;

        // Predict foot positions after ground movement.
        Vector2 leftPosition = (Vector2)leftFootPoint.position + groundMovement;

        Vector2 rightPosition = (Vector2)rightFootPoint.position + groundMovement;
        float playerDepth = Depth + groundMovement.y;
        foreach (WorldObject obj in WorldObject.ActiveObjects)
        {
            // Check whether the platform is at the player's height.
            float difference = Mathf.Abs(obj.Height - targetHeight);

            if (difference > heightTolerance)
                continue;

            // Check whether the player is positioned over the platform.
            if (!IsValidPlatformPosition(obj, leftPosition, rightPosition, playerDepth))
                continue;

            // Choose the closest height match.
            if (difference < bestDifference)
            {
                bestDifference = difference;
                bestPlatform = obj;
            }
        }

        return bestPlatform;
    }


    // Find a platform the player is descending onto.
    WorldObject FindLandingSurface(float previousHeight, float nextHeight, Vector2 groundMovement)
    {
        WorldObject bestPlatform = null;

        // Predict foot positions after ground movement.
        Vector2 leftPosition = (Vector2)leftFootPoint.position + groundMovement;

        Vector2 rightPosition = (Vector2)rightFootPoint.position + groundMovement;

        float playerDepth = Depth + groundMovement.y;

        foreach (WorldObject obj in WorldObject.ActiveObjects)
        {
            // Only land when descending through the platform height.
            bool crossedHeight =
                previousHeight >= obj.Height - landingTolerance &&
                nextHeight <= obj.Height;

            if (!crossedHeight)
                continue;

            // Check whether the player is positioned over the platform.
            if (!IsValidPlatformPosition(obj, leftPosition, rightPosition, playerDepth))
                continue;

            // Choose the highest valid landing surface.
            if (bestPlatform == null || obj.Height > bestPlatform.Height)
            {
                bestPlatform = obj;
            }
        }

        return bestPlatform;
    }


    void LandOnPlatform(WorldObject platform)
    {
        currentPlatform = platform;

        height = platform.Height;
        verticalVelocity = 0f;

        isJumping = false;
        onGround = true;

        coyoteBuffer = 0f;
        jumpedWhileMoving = false;
    }

    // Platform edges and falling

    Vector2 ResolvePlatformEdge(Vector2 movement)
    {
        if (!onGround || currentPlatform == null)
            return movement;

        Vector2 allowedMovement = movement;

        // MAX Walk DEPTH: Always block going further (when on the platform)
        float predictedDepth = Depth + allowedMovement.y;

        if (predictedDepth > currentPlatform.MaxWalkDepth)
        {
            allowedMovement.y = currentPlatform.MaxWalkDepth - Depth;
        }

        // Check platform width

        Vector2 predictedLeft = (Vector2)leftFootPoint.position + allowedMovement;

        Vector2 predictedRight = (Vector2)rightFootPoint.position + allowedMovement;

        bool leftSupported = FootOverlapsPlatformWidth(currentPlatform, predictedLeft);

        bool rightSupported = FootOverlapsPlatformWidth(currentPlatform, predictedRight);

        bool widthSupported = leftSupported || rightSupported;

        // Check MIN depth, i.e. the platform ledge at the bottom

        predictedDepth = Depth + allowedMovement.y;

        bool minDepthSupported = predictedDepth >= currentPlatform.MinDepth - platformDepthTolerance;

        // If still on platform

        if (widthSupported && minDepthSupported)
            return allowedMovement;

        // Next movement is off platform. Check if this platform can be walked off of

        if (currentPlatform.CanWalkOff)
        {
            StartFalling();
            return allowedMovement;
        }

        // Cannot walk off: restrict movement

        // Prevent crossing minimum depth.
        if (!minDepthSupported)
        {
            allowedMovement.y = Mathf.Max(allowedMovement.y, currentPlatform.MinDepth - Depth);
        }

        // Prevent leaving platform width.
        if (!widthSupported)
        {
            allowedMovement.x = 0f;
        }

        return allowedMovement;
    }

    void StartFalling()
    {
        currentPlatform = null;

        onGround = false;
        isJumping = true;

        verticalVelocity = 0f;

        jumpedWhileMoving = false;

        // Allow coyote time after leaving the platform.

        coyoteBuffer = coyoteTime;
    }


    // Editor debug visualisation

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        //Draw the left and right foot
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
