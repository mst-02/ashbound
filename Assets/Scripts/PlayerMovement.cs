using UnityEngine;

/// <summary>
/// Realistic, human-grounded survival character movement controller for Ashbound.
/// Implements:
/// - Smooth acceleration, deceleration curves, and human inertia (no instant jerky snaps).
/// - Diagonal movement normalization (eliminates 1.414x diagonal speed exploit).
/// - Slope-aligned movement projection (prevents stuttering/hopping down or up terrain slopes).
/// - Dynamic human head bobbing & footstep stride rhythm on first-person camera.
/// - Dynamic sprint FOV kick (smooth visual momentum).
/// - Air control inertia and realistic jump & landing impact cushioning.
/// - Continuous smooth stamina drain and crawl/crouch support.
/// </summary>
[DefaultExecutionOrder(-40)]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerMovement : MonoBehaviour
{
    public static MountAI ActiveMount;

    [Header("Human Movement Speeds (m/s)")]
    public float walkSpeed = 3.8f;
    public float jogSpeed = 5.2f;
    public float sprintSpeed = 7.6f;
    public float crouchSpeed = 2.2f;
    public float crawlSpeed = 1.2f; // Downed crawl speed

    [Header("Inertia & Ground Acceleration")]
    public float groundAcceleration = 34f;
    public float groundDeceleration = 42f;
    [Range(0.05f, 0.8f)] public float airControlMultiplier = 0.25f;

    [Header("Jump, Gravity & Slope Physics")]
    public float jumpHeight = 1.6f;
    public float gravity = -20f;
    public float maxSlopeAngle = 48f;
    public float slopeSlideFriction = 7f;

    [Header("Ground Detection")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.35f;
    public LayerMask groundMask = ~0;

    [Header("First-Person Head Bobbing (Realism FX)")]
    public Camera playerCamera;
    public bool enableHeadBob = true;
    public float walkBobFrequency = 7.8f;
    public float walkBobAmount = 0.045f;
    public float sprintBobFrequency = 12.0f;
    public float sprintBobAmount = 0.075f;
    public float idleBreathingFrequency = 1.8f;
    public float idleBreathingAmount = 0.006f;

    [Header("Dynamic FOV Kick")]
    public bool enableFOVKick = true;
    public float defaultFOV = 65f;
    public float sprintFOV = 73f;
    public float fovTransitionSpeed = 6f;

    // Components
    private CharacterController controller;
    private PlayerStats stats;

    // Kinematic Velocity States
    private Vector3 currentHorizontalVelocity;
    private float verticalVelocity;
    private float targetSpeed;
    private bool isGrounded;
    private bool wasGrounded;
    private bool isSprinting;
    private bool isCrouching;

    // Slope calculation
    private Vector3 groundNormal = Vector3.up;
    private float slopeAngle = 0f;
    private bool isSlopeTooSteep = false;

    [Header("Jump Limitation")]
    public int maxConsecutiveJumps = 2;
    private int jumpsRemaining = 2;

    [Header("Camera Mode ([V] 1st -> 3rd Far -> 3rd Close)")]
    public bool isThirdPersonCamera = false;
    public float thirdPersonDistance = 3.4f;
    public float thirdPersonCloseDistance = 1.8f;
    private int cameraViewMode = 0; // 0 = 1st Person, 1 = 3rd Person Far, 2 = 3rd Person Close
    public static bool IsThirdPersonActive { get; private set; }

    // Camera FX & Stance State
    private Vector3 cameraInitialLocalPos;
    private float bobTimer = 0f;
    private float landingCushion = 0f;
    private float baseControllerHeight = 2.0f;
    private Vector3 baseControllerCenter = Vector3.zero;
    private float crouchBlend = 0f;
    private float thirdPersonBlend = 0f;
    private float smoothedTpsDist = -1f;

    public bool IsGrounded => isGrounded;
    public bool IsSprinting => isSprinting;
    public bool IsCrouching => isCrouching;
    public float CrouchBlend => crouchBlend;
    public float GaitPhase { get; private set; } = 0f;
    public int StrideIndex => Mathf.FloorToInt(GaitPhase / Mathf.PI);

    public static bool IsGameplayInputBlocked =>
        (UIManager.Instance != null && UIManager.Instance.IsAnyModalOpen) ||
        Cursor.lockState != CursorLockMode.Locked;
    public float VerticalVelocity => verticalVelocity;
    public float HorizontalSpeed => currentHorizontalVelocity.magnitude;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        stats = GetComponent<PlayerStats>();
        if (groundAcceleration < 34f) groundAcceleration = 34f;
        if (groundDeceleration < 42f) groundDeceleration = 42f;
        fovTransitionSpeed = Mathf.Max(fovTransitionSpeed, 10f);

        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
        }

        if (playerCamera != null)
        {
            AshboundInput.EnsureInitialized();
            playerCamera.usePhysicalProperties = false;
            defaultFOV = AshboundInput.FieldOfView;
            sprintFOV = defaultFOV + 8f;
            playerCamera.fieldOfView = defaultFOV;
            if (playerCamera.transform.localPosition.y < 0.56f)
            {
                Vector3 lp = playerCamera.transform.localPosition;
                playerCamera.transform.localPosition = new Vector3(lp.x, 0.60f, lp.z);
            }
            cameraInitialLocalPos = playerCamera.transform.localPosition;
        }
        bool start3rd = AshboundInput.DefaultThirdPerson;
        cameraViewMode = start3rd ? 1 : 0;
        isThirdPersonCamera = start3rd;
        IsThirdPersonActive = start3rd;

        // Configure Controller for smoother stepping over terrain irregularities
        baseControllerHeight = Mathf.Max(1.6f, controller.height);
        baseControllerCenter = controller.center;
        controller.stepOffset = 0.45f;
        controller.slopeLimit = maxSlopeAngle;
        controller.skinWidth = 0.04f;

        // Ensure Water layer is excluded from ground detection
        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0)
        {
            groundMask &= ~(1 << waterLayer);
        }
    }

    void Start()
    {
        IgnoreWaterCollisions();
    }

    public void IgnoreWaterCollisions()
    {
        if (controller == null) controller = GetComponent<CharacterController>();
        if (controller == null) return;

        Collider[] allCols = FindObjectsByType<Collider>(FindObjectsSortMode.None);
        int waterLayer = LayerMask.NameToLayer("Water");
        foreach (var col in allCols)
        {
            if (col == null || col == controller) continue;
            string n = col.gameObject.name.ToLower();
            if (n.Contains("river") || n.Contains("stream") || n.Contains("water") || n.Contains("ocean") ||
                n.Contains("lake") || n.Contains("pond") || (waterLayer >= 0 && col.gameObject.layer == waterLayer))
            {
                Physics.IgnoreCollision(controller, col, true);
            }
        }
    }

    void Update()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;

        UpdateGroundDetection();

        // 1. Handle Life State (Dead / Downed)
        if (stats != null && stats.lifeState == PlayerLifeState.Dead)
        {
            if (ActiveMount != null) ActiveMount.DismountPlayer(false);
            ResetMotionOnLock();
            ApplyGravityOnly();
            return;
        }

        // Mounted riding still allows [V] camera toggling while LateUpdate handles third-person obstacle collision cleanly after MouseLook
        if (ActiveMount != null)
        {
            ResetMotionOnLock(clearStanceToggles: false);
            if (!IsGameplayInputBlocked)
            {
                if (AshboundInput.GetActionDown(GameAction.CameraToggle))
                {
                    cameraViewMode = (cameraViewMode + 1) % 3;
                    isThirdPersonCamera = cameraViewMode != 0;
                    IsThirdPersonActive = isThirdPersonCamera;
                    smoothedTpsDist = -1f;
                }
            }
            else
            {
                AshboundAudioManager.StopAllMovementLoopsImmediate();
            }
            return;
        }

        // 2. Isolate movement & silence motion audio immediately when UI / Modals / Cursor are open
        if (IsGameplayInputBlocked)
        {
            ResetMotionOnLock();
            AshboundAudioManager.StopAllMovementLoopsImmediate();
            ApplyGravityOnly();
            return;
        }

        // Cycle View via bound CameraToggle key: First-Person -> 3rd-Person Far -> 3rd-Person Close
        if (AshboundInput.GetActionDown(GameAction.CameraToggle))
        {
            cameraViewMode = (cameraViewMode + 1) % 3;
            isThirdPersonCamera = cameraViewMode != 0;
            IsThirdPersonActive = isThirdPersonCamera;
            smoothedTpsDist = -1f;
        }

        // 3. Process Realistic Movement (or Swimming when in deep water)
        if (WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming)
        {
            HandleSwimmingLocomotion();
        }
        else
        {
            HandleHumanLocomotion();
        }
    }

    private void LateUpdate()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;
        if (stats != null && stats.lifeState == PlayerLifeState.Dead) return;
        if (ActiveMount == null && IsGameplayInputBlocked)
        {
            if (playerCamera != null && enableFOVKick)
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, AshboundInput.FieldOfView, 12f * Time.unscaledDeltaTime);
            if (isDiegeticKneeling || crouchBlend > 0.001f)
            {
                HandleHeadBobAndFOV();
            }
            return;
        }
        HandleHeadBobAndFOV();
    }

    private void UpdateGroundDetection()
    {
        wasGrounded = isGrounded;

        // CharacterController.isGrounded is the authoritative grounding state
        isGrounded = controller.isGrounded;

        // Downward raycast to detect ground normal and slope angle (ignore river plane to detect riverbed underneath)
        int layerMask = groundMask & ~(1 << gameObject.layer);
        int waterL = LayerMask.NameToLayer("Water");
        if (waterL >= 0) layerMask &= ~(1 << waterL);

        Ray ray = new(transform.position + Vector3.up * 0.1f, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, controller.height * 0.5f + 1.5f, layerMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        RaycastHit groundHit = default;
        bool hasGroundHit = false;
        foreach (var h in hits)
        {
            if (h.collider != null && (h.collider.gameObject.name.ToLower().Contains("river") || h.collider.gameObject.name.ToLower().Contains("stream")))
            {
                continue;
            }
            groundHit = h;
            hasGroundHit = true;
            break;
        }

        if (hasGroundHit)
        {
            groundNormal = groundHit.normal;
            slopeAngle = Vector3.Angle(Vector3.up, groundNormal);
            isSlopeTooSteep = slopeAngle > maxSlopeAngle;

            if (!isGrounded && groundHit.distance < (controller.height * 0.5f + 0.2f) && verticalVelocity <= 0f)
            {
                isGrounded = true;
            }
        }
        else
        {
            groundNormal = Vector3.up;
            slopeAngle = 0f;
            isSlopeTooSteep = false;
        }

        // On flat/walkable ground, reset available jumps (max 2 consecutive jumps)
        if (isGrounded && !isSlopeTooSteep)
        {
            jumpsRemaining = maxConsecutiveJumps;
        }

        // Landing Impact Cushion: only trigger on significant free-fall from jumps/cliffs, never during downhill ground running
        if (isGrounded && !wasGrounded && verticalVelocity < -7.5f && jumpsRemaining < maxConsecutiveJumps)
        {
            landingCushion = Mathf.Clamp(Mathf.Abs(verticalVelocity) * 0.016f, 0.02f, 0.075f);
            AshboundAudioManager.PlayLandSound();
        }
    }

    private void HandleHumanLocomotion()
    {
        Vector2 mv = AshboundInput.GetMoveVector();
        float inputX = mv.x;
        float inputZ = mv.y;

        // Normalize diagonal inputs
        Vector3 rawInput = new(inputX, 0f, inputZ);
        Vector3 normalizedInput = rawInput.magnitude > 1f ? rawInput.normalized : rawInput;

        // Convert input to world move direction based on player facing direction
        Vector3 desiredMove = transform.right * normalizedInput.x + transform.forward * normalizedInput.z;
        desiredMove.y = 0f;
        if (desiredMove.sqrMagnitude > 0.001f) desiredMove.Normalize();

        // Detect slope movement direction (uphill vs downhill)
        Vector3 uphillDir = -new Vector3(groundNormal.x, 0f, groundNormal.z).normalized;
        float uphillDot = Vector3.Dot(desiredMove, uphillDir);
        bool isMovingUphill = slopeAngle > 18f && uphillDot > 0.2f;
        bool isSteepUphill = slopeAngle > 28f && uphillDot > 0.2f;

        // Downed crawl state
        if (stats != null && stats.lifeState == PlayerLifeState.Downed)
        {
            targetSpeed = crawlSpeed;
            isSprinting = false;
            isCrouching = false;
            AshboundInput.ClearStanceToggles();
        }
        else
        {
            // Crouch check (Hold vs Click Toggle mode in AshboundInput; stays crouched under low ceiling)
            bool lowCeiling = crouchBlend > 0.05f && HasLowCeilingAbove();
            isCrouching = AshboundInput.IsCrouchActive(lowCeiling);

            // Sprint check (Hold vs Click Toggle mode; forbidden when crouching or climbing steep uphill)
            bool canSprintNow = normalizedInput.z > 0.1f && !isCrouching && !isSteepUphill && isGrounded && !isSlopeTooSteep && (stats == null || stats.currentStamina > 2f);
            bool wantsSprint = AshboundInput.IsSprintActive(canSprintNow);
            if (wantsSprint && isGrounded && !isSlopeTooSteep && stats != null && stats.currentStamina > 2f)
            {
                if (stats.ConsumeStamina(stats.sprintStaminaCost * Time.deltaTime))
                {
                    targetSpeed = sprintSpeed;
                    isSprinting = true;
                }
                else
                {
                    targetSpeed = jogSpeed;
                    isSprinting = false;
                }
            }
            else if (isCrouching)
            {
                targetSpeed = crouchSpeed;
                isSprinting = false;
            }
            else
            {
                targetSpeed = (normalizedInput.magnitude > 0.1f) ? jogSpeed : 0f;
                isSprinting = false;
            }

            // Uphill penalty: If attempting to run up an incline, slow down drastically or stop on steep slope
            if (isSteepUphill)
            {
                targetSpeed = Mathf.Min(targetSpeed, 1.2f);
                isSprinting = false;
            }
            else if (isMovingUphill)
            {
                targetSpeed = Mathf.Min(targetSpeed, jogSpeed * 0.75f);
            }
        }

        // Project movement along slope surface for seamless slope tracking (eliminates downhill airborne bouncing)
        Vector3 moveAlongSlope = Vector3.ProjectOnPlane(desiredMove, groundNormal).normalized;
        Vector3 targetVelocity = (isGrounded && slopeAngle > 4f) 
            ? moveAlongSlope * targetSpeed 
            : desiredMove * targetSpeed;

        // Responsive acceleration, crisp direction changes & zero sluggish stopping
        Vector3 flatTarget = new Vector3(targetVelocity.x, 0f, targetVelocity.z);
        bool accelerating = flatTarget.sqrMagnitude > 0.01f;
        float currentRate = isGrounded
            ? (accelerating ? groundAcceleration : groundDeceleration)
            : (groundAcceleration * airControlMultiplier);
        if (isGrounded && accelerating && currentHorizontalVelocity.sqrMagnitude > 0.25f)
        {
            float align = Vector3.Dot(currentHorizontalVelocity.normalized, flatTarget.normalized);
            if (align < 0.25f) currentRate *= 1.55f;
        }

        currentHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            flatTarget,
            currentRate * Time.deltaTime
        );

        // Steep Mountain Slope Physics:
        // If the slope is steeper than maxSlopeAngle (e.g. 48 deg), the player slides down and CANNOT run up the mountain
        if (isSlopeTooSteep)
        {
            Vector3 slideDir = Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized;
            currentHorizontalVelocity += slideDir * (slopeSlideFriction * 2f * Time.deltaTime);

            // Cancel any velocity trying to push uphill into the mountain
            float movingUphill = Vector3.Dot(currentHorizontalVelocity, uphillDir);
            if (movingUphill > 0f)
            {
                currentHorizontalVelocity -= uphillDir * movingUphill;
            }
        }

        // Vertical Gravity & Jump Handling
        if (isGrounded)
        {
            // When moving on slopes, apply slope matching vertical velocity + firm downward snap
            if (verticalVelocity <= 0f)
            {
                float slopeVertical = targetVelocity.y;
                verticalVelocity = slopeVertical - 8.0f; // Firm ground adherence prevents downhill jitter
            }

            // Jump handling: STRICTLY FORBIDDEN on steep slopes or steep uphill, limited to max 2 jumps
            if (AshboundInput.GetActionDown(GameAction.Jump) && !isSlopeTooSteep && !isSteepUphill && jumpsRemaining > 0 && stats != null && stats.lifeState == PlayerLifeState.Alive)
            {
                if (stats.ConsumeStamina(14f))
                {
                    verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    jumpsRemaining--;
                    isGrounded = false;
                    AshboundAudioManager.PlayJumpSound();
                }
            }
        }
        else
        {
            // Falling: gravity applies constantly downwards
            verticalVelocity += gravity * Time.deltaTime;
            verticalVelocity = Mathf.Clamp(verticalVelocity, -45f, 25f);
        }

        // Combine horizontal movement with vertical velocity
        Vector3 finalMovement = new(
            currentHorizontalVelocity.x,
            verticalVelocity,
            currentHorizontalVelocity.z
        );

        controller.Move(finalMovement * Time.deltaTime);

        // Advance authoritative physical stride phase locked to HorizontalSpeed & grounded state
        float horizSpd = HorizontalSpeed;
        if (isGrounded && horizSpd > 0.25f)
        {
            float strideRate = Mathf.Clamp(horizSpd * 1.48f, 0f, 11.2f);
            GaitPhase += Time.deltaTime * strideRate;
        }
    }

    private void HandleSwimmingLocomotion()
    {
        Vector2 mv = AshboundInput.GetMoveVector();
        float inputX = mv.x;
        float inputZ = mv.y;

        Vector3 rawInput = new(inputX, 0f, inputZ);
        Vector3 normalizedInput = rawInput.magnitude > 1f ? rawInput.normalized : rawInput;

        Vector3 desiredMove = transform.right * normalizedInput.x + transform.forward * normalizedInput.z;
        desiredMove.y = 0f;
        if (desiredMove.sqrMagnitude > 0.001f) desiredMove.Normalize();

        bool hasStamina = stats == null || stats.currentStamina > 0.5f;
        bool wantsSprint = AshboundInput.IsSprintActive(hasStamina && normalizedInput.z > 0.1f);

        float swimTargetSpeed = 0f;
        if (normalizedInput.magnitude > 0.1f)
        {
            swimTargetSpeed = wantsSprint ? 4.8f : (hasStamina ? 3.4f : 1.7f);
        }

        isSprinting = wantsSprint;
        isCrouching = false;

        currentHorizontalVelocity = Vector3.MoveTowards(
            currentHorizontalVelocity,
            desiredMove * swimTargetSpeed,
            7.5f * Time.deltaTime
        );

        // Buoyancy toward active water surface level (ocean or elevated inland river/pond)
        float surfaceY = WaterHazard.Instance.ActiveWaterSurfaceY;
        float targetY = surfaceY - WaterHazard.Instance.swimBodySubmersion;
        if (AshboundInput.GetAction(GameAction.Jump) && hasStamina)
        {
            targetY += 0.32f; // Treading higher in water
        }
        else if (!hasStamina)
        {
            targetY -= 0.25f; // Sinking slightly when exhausted
        }

        float heightDelta = targetY - transform.position.y;
        verticalVelocity = Mathf.Lerp(verticalVelocity, Mathf.Clamp(heightDelta * 5.0f, -3.5f, 3.8f), 8.5f * Time.deltaTime);

        Vector3 swimMotion = new(currentHorizontalVelocity.x, verticalVelocity, currentHorizontalVelocity.z);
        controller.Move(swimMotion * Time.deltaTime);
    }

    private bool isDiegeticKneeling = false;
    private float diegeticCamPitch = 34f;
    private float preKneelCamPitch = 0f;
    private MouseLook cachedMouseLook;

    public bool IsDiegeticKneeling => isDiegeticKneeling;

    private bool HasLowCeilingAbove()
    {
        if (controller == null) return false;
        return Physics.SphereCast(transform.position, controller.radius * 0.85f, Vector3.up, out _, baseControllerHeight * 0.55f, groundMask, QueryTriggerInteraction.Ignore);
    }

    public void SetDiegeticKneel(bool active, float targetPitchDeg = 34f)
    {
        if (isDiegeticKneeling == active) return;
        isDiegeticKneeling = active;
        diegeticCamPitch = targetPitchDeg;
        if (cachedMouseLook == null && playerCamera != null)
            cachedMouseLook = playerCamera.GetComponent<MouseLook>();

        if (active)
        {
            isCrouching = true;
            if (cachedMouseLook != null) preKneelCamPitch = cachedMouseLook.CurrentPitch;
        }
        else
        {
            isCrouching = HasLowCeilingAbove();
            if (cachedMouseLook != null) cachedMouseLook.SetPitch(preKneelCamPitch);
        }
    }

    private void HandleHeadBobAndFOV()
    {
        if (playerCamera == null) return;
        if (DiegeticStoryBoardReader.IsZoomingInWorld) return;

        // 1. Dynamic Crouch Capsule & Camera Height Blend (feet remain planted at bottom of controller)
        float targetCrouch = (isCrouching || isDiegeticKneeling) ? 1f : 0f;
        crouchBlend = Mathf.MoveTowards(crouchBlend, targetCrouch, 5.5f * Time.deltaTime);
        if (controller != null)
        {
            float targetH = Mathf.Lerp(baseControllerHeight, baseControllerHeight * 0.58f, crouchBlend);
            float bottomOffset = baseControllerCenter.y - baseControllerHeight * 0.5f;
            controller.height = targetH;
            controller.center = new Vector3(baseControllerCenter.x, bottomOffset + targetH * 0.5f, baseControllerCenter.z);
        }
        if (isDiegeticKneeling && cachedMouseLook != null)
        {
            cachedMouseLook.SetPitch(Mathf.Lerp(cachedMouseLook.CurrentPitch, diegeticCamPitch, 9f * Time.deltaTime));
        }

        defaultFOV = AshboundInput.FieldOfView;
        sprintFOV = defaultFOV + 8f;

        // 2. Dynamic FOV Kick
        if (enableFOVKick)
        {
            float targetFOV = isSprinting && currentHorizontalVelocity.magnitude > 4.5f ? sprintFOV : defaultFOV;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, fovTransitionSpeed * Time.deltaTime);
        }

        // 3. Realistic Head Bobbing Rhythm
        enableHeadBob = AshboundInput.HeadBobEnabled;
        Vector3 targetBobOffset;
        if (enableHeadBob)
        {
            float horizontalSpeed = currentHorizontalVelocity.magnitude;
            landingCushion = Mathf.Lerp(landingCushion, 0f, 10f * Time.deltaTime);

            if (isGrounded && horizontalSpeed > 0.35f)
            {
                float amount = isSprinting ? sprintBobAmount : (isCrouching ? walkBobAmount * 0.55f : walkBobAmount);
                float bobSin = Mathf.Sin(GaitPhase);
                float verticalSway = -Mathf.Abs(bobSin) * amount;
                float horizontalSway = Mathf.Cos(GaitPhase * 0.5f) * (amount * 0.65f);
                targetBobOffset = new Vector3(horizontalSway, verticalSway - landingCushion, 0f);
            }
            else if (isGrounded)
            {
                bobTimer += Time.deltaTime * idleBreathingFrequency;
                float breathingSway = Mathf.Sin(bobTimer) * idleBreathingAmount;
                targetBobOffset = new Vector3(0f, breathingSway - landingCushion, 0f);
            }
            else
            {
                targetBobOffset = new Vector3(0f, -landingCushion, 0f);
            }
        }
        else
        {
            landingCushion = Mathf.Lerp(landingCushion, 0f, 10f * Time.deltaTime);
            targetBobOffset = new Vector3(0f, -landingCushion, 0f);
        }

        Vector3 crouchOffset = new Vector3(0f, -0.62f * crouchBlend, 0f);
        Vector3 fpsLocalPos = cameraInitialLocalPos + crouchOffset + targetBobOffset;

        thirdPersonBlend = Mathf.MoveTowards(thirdPersonBlend, isThirdPersonCamera ? 1f : 0f, 8f * Time.deltaTime);
        if (thirdPersonBlend > 0.005f)
        {
            if (playerCamera.nearClipPlane > 0.05f) playerCamera.nearClipPlane = 0.04f;

            float targetCamDist = cameraViewMode == 2 ? thirdPersonCloseDistance : thirdPersonDistance;
            float sideOffset = cameraViewMode == 2 ? 0.34f : 0.42f;
            float upOffset = cameraViewMode == 2 ? 0.22f : 0.28f;

            Vector3 headCenter = transform.TransformPoint(cameraInitialLocalPos + crouchOffset);

            // Check against ALL solid world geometry except player, active mount, animals & water
            int colMask = ~(1 << gameObject.layer);
            int wL = LayerMask.NameToLayer("Water");
            if (wL >= 0) colMask &= ~(1 << wL);

            bool ShouldIgnoreCamHit(Collider c)
            {
                if (c == null || c.isTrigger || c.transform.root == transform.root) return true;
                if (ActiveMount != null && c.transform.IsChildOf(ActiveMount.transform)) return true;
                if (WorldDropHelper.IsWaterCollider(c)) return true;
                if (c.GetComponentInParent<ChickenAI>() != null || c.GetComponentInParent<FarmAnimalAI>() != null || c.GetComponentInParent<MountAI>() != null) return true;
                return false;
            }

            // Stage 1: Protect shoulder offset first so turning sideways beside walls never pushes shoulder pivot inside geometry
            Vector3 shoulderDelta = (playerCamera.transform.right * sideOffset) + (Vector3.up * upOffset);
            float shoulderDist = shoulderDelta.magnitude;
            Vector3 shoulderDir = shoulderDist > 0.001f ? shoulderDelta / shoulderDist : Vector3.up;
            float safeShoulderDist = shoulderDist;
            RaycastHit[] shHits = Physics.SphereCastAll(headCenter, 0.24f, shoulderDir, shoulderDist, colMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(shHits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var sh in shHits)
            {
                if (ShouldIgnoreCamHit(sh.collider)) continue;
                safeShoulderDist = Mathf.Max(0f, sh.distance - 0.22f);
                break;
            }
            Vector3 pivotWorld = headCenter + shoulderDir * safeShoulderDist;

            // Stage 2: Sweep backward & edge whiskers from safe shoulder pivot with generous wall-clear margin (pulling cleanly down to 0.05m if pinned)
            Vector3 backDir = -playerCamera.transform.forward;
            float maxDist = targetCamDist;
            Vector3[] rayOrigins =
            {
                pivotWorld,
                pivotWorld + playerCamera.transform.right * 0.16f,
                pivotWorld - playerCamera.transform.right * 0.16f
            };
            for (int r = 0; r < rayOrigins.Length; r++)
            {
                RaycastHit[] camHits = Physics.SphereCastAll(rayOrigins[r], 0.24f, backDir, maxDist, colMask, QueryTriggerInteraction.Ignore);
                System.Array.Sort(camHits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var ch in camHits)
                {
                    if (ShouldIgnoreCamHit(ch.collider)) continue;
                    maxDist = Mathf.Min(maxDist, Mathf.Max(0.05f, ch.distance - 0.24f));
                    break;
                }
            }

            Vector3 tpsWorld = pivotWorld + backDir * maxDist;

            // Stage 3: Strict Floor Guard starting INSIDE current room/cave height
            float floorRayStartY = Mathf.Min(tpsWorld.y, headCenter.y) + 0.35f;
            RaycastHit[] floorHits = Physics.RaycastAll(new Vector3(tpsWorld.x, floorRayStartY, tpsWorld.z), Vector3.down, 4.5f, colMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(floorHits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var fh in floorHits)
            {
                if (ShouldIgnoreCamHit(fh.collider)) continue;
                if (fh.normal.y < 0.45f) continue;
                if (fh.point.y <= headCenter.y + 0.15f && tpsWorld.y < fh.point.y + 0.36f)
                {
                    tpsWorld.y = fh.point.y + 0.36f;
                }
                break;
            }

            // Stage 4: Final post-floor Sweep + Overlap depenetration so sideways turning near corners NEVER clips near-plane into walls
            Vector3 postDelta = tpsWorld - headCenter;
            float postDist = postDelta.magnitude;
            if (postDist > 0.04f)
            {
                Vector3 postDir = postDelta / postDist;
                RaycastHit[] postHits = Physics.SphereCastAll(headCenter, 0.22f, postDir, postDist, colMask, QueryTriggerInteraction.Ignore);
                System.Array.Sort(postHits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var ph in postHits)
                {
                    if (ShouldIgnoreCamHit(ph.collider)) continue;
                    tpsWorld = headCenter + postDir * Mathf.Max(0.05f, ph.distance - 0.22f);
                    break;
                }
            }

            // Stage 5: Near-plane iterative pull-in + direct Linecast guarantee so camera NEVER grazes or enters cliffs, trees, or walls!
            Vector3 chestAnchor = transform.position + Vector3.up * (1.25f - 0.50f * crouchBlend);
            for (int iter = 0; iter < 4; iter++)
            {
                Collider[] nearCols = Physics.OverlapSphere(tpsWorld, 0.28f, colMask, QueryTriggerInteraction.Ignore);
                bool hitSolid = false;
                for (int i = 0; i < nearCols.Length; i++)
                {
                    if (ShouldIgnoreCamHit(nearCols[i])) continue;
                    tpsWorld = Vector3.Lerp(tpsWorld, chestAnchor, 0.45f);
                    hitSolid = true;
                    break;
                }
                if (!hitSolid) break;
            }
            RaycastHit[] sightHits = Physics.Linecast(chestAnchor, tpsWorld, colMask, QueryTriggerInteraction.Ignore)
                ? Physics.RaycastAll(chestAnchor, (tpsWorld - chestAnchor).normalized, Vector3.Distance(chestAnchor, tpsWorld), colMask, QueryTriggerInteraction.Ignore)
                : System.Array.Empty<RaycastHit>();
            System.Array.Sort(sightHits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < sightHits.Length; i++)
            {
                if (ShouldIgnoreCamHit(sightHits[i].collider)) continue;
                Vector3 dir = (tpsWorld - chestAnchor).normalized;
                tpsWorld = chestAnchor + dir * Mathf.Max(0.05f, sightHits[i].distance - 0.24f);
                break;
            }

            Vector3 resolvedDelta = tpsWorld - pivotWorld;
            float desiredDist = resolvedDelta.magnitude;
            if (smoothedTpsDist < 0f)
                smoothedTpsDist = desiredDist;
            else if (desiredDist < smoothedTpsDist)
                smoothedTpsDist = Mathf.Lerp(smoothedTpsDist, desiredDist, Mathf.Clamp01(36f * Time.unscaledDeltaTime));
            else
                smoothedTpsDist = Mathf.Lerp(smoothedTpsDist, desiredDist, Mathf.Clamp01(14f * Time.unscaledDeltaTime));

            if (desiredDist > 0.001f)
            {
                tpsWorld = pivotWorld + (resolvedDelta / desiredDist) * smoothedTpsDist;
            }

            Vector3 tpsLocal = transform.InverseTransformPoint(tpsWorld);
            playerCamera.transform.localPosition = Vector3.Lerp(fpsLocalPos, tpsLocal, thirdPersonBlend);
        }
        else
        {
            smoothedTpsDist = -1f;
            // First-person anti-clip guard: zero follow lag with instant safe radius against cliff faces & walls
            if (playerCamera.nearClipPlane > 0.05f) playerCamera.nearClipPlane = 0.04f;
            Vector3 desiredFpsLocal = fpsLocalPos;
            Vector3 camWorld = transform.TransformPoint(desiredFpsLocal);
            Vector3 headCenter = transform.TransformPoint(new Vector3(0f, cameraInitialLocalPos.y + crouchOffset.y, 0f));
            int colMask = ~(1 << gameObject.layer);
            int wL = LayerMask.NameToLayer("Water");
            if (wL >= 0) colMask &= ~(1 << wL);
            Collider[] fpsCols = Physics.OverlapSphere(camWorld, 0.14f, colMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < fpsCols.Length; i++)
            {
                Collider c = fpsCols[i];
                if (c == null || c.isTrigger || c.transform.root == transform.root || WorldDropHelper.IsWaterCollider(c)) continue;
                if (ActiveMount != null && c.transform.IsChildOf(ActiveMount.transform)) continue;
                camWorld = Vector3.Lerp(camWorld, headCenter, 0.70f);
                desiredFpsLocal = transform.InverseTransformPoint(camWorld);
                break;
            }
            playerCamera.transform.localPosition = desiredFpsLocal;
        }
    }

    private void ResetMotionOnLock(bool clearStanceToggles = true)
    {
        currentHorizontalVelocity = Vector3.zero;
        targetSpeed = 0f;
        isSprinting = false;
        if (clearStanceToggles)
        {
            AshboundInput.ClearStanceToggles();
            isCrouching = isDiegeticKneeling || HasLowCeilingAbove();
        }
    }

    private void ApplyGravityOnly()
    {
        if (controller == null || !controller.enabled) return;
        verticalVelocity += gravity * Time.deltaTime;
        controller.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
    }

    /// <summary>
    /// Safely teleports the player to a target position, properly resetting CharacterController and internal velocities.
    /// </summary>
    public void Teleport(Vector3 position)
    {
        if (controller != null) controller.enabled = false;
        transform.position = position;
        currentHorizontalVelocity = Vector3.zero;
        smoothedTpsDist = -1f;
        verticalVelocity = 0f;
        isSprinting = false;
        GaitPhase = 0f;
        AshboundAudioManager.StopAllMovementLoopsImmediate();
        if (controller != null) controller.enabled = true;
    }
}
