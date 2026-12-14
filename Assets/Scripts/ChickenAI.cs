using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Smart Chicken AI for Ashbound:
/// - Intelligent State Machine: Idle, Alert (observing player), Pecking, Wandering, Fleeing, Dead.
/// - Flocking & Anti-Clustering: Autonomous separation so chickens never stack or bunch up together.
/// - Environmental & Obstacle Avoidance: Whisker steering around trees, rocks, steep cliffs, and ocean water.
/// - Realistic Procedural Animation:
///   * Snappy inquisitive head turns (monocular avian vision).
///   * Natural body waddle and forward head bobbing on strides.
///   * Rapid pecking bursts with ground interaction.
///   * Frantic high-speed flee with fluttering wing panic when startled.
///   * Smooth death pose on defeat (harvestable with [E] for +1 Clean Meat).
/// - Player Awareness: Alerts when player is near, flees when player charges or strikes.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class ChickenAI : MonoBehaviour, IInteractable
{
    private static readonly List<ChickenAI> allChickens = new List<ChickenAI>();

    [Header("Chicken Configuration")]
    public string chickenName = "Chicken";
    public int maxHits = 3;
    public int currentHits = 0;
    public bool isDead = false;
    private float lastHitTime = -1f;
    public float hitCooldown = 0.35f;

    [Header("Movement Speeds")]
    public float walkSpeed = 1.3f;
    public float fleeSpeed = 4.2f;
    public float turnSpeed = 8.0f;
    public float wanderRadius = 18f;

    [Header("Player Awareness & Distances")]
    public float alertDistance = 6.5f;
    public float panicDistance = 3.2f;

    [Header("Visual Model")]
    public Transform visualModel;

    [Header("Drops & Effects")]
    public ItemData meatItem;
    public int meatQuantity = 1;
    public GameObject meatDropPrefab;
    public GameObject featherBurstPrefab;

    [Header("Egg Laying Mechanics")]
    public GameObject eggDropPrefab;
    public float minEggLayInterval = 120f;
    public float maxEggLayInterval = 240f;
    public bool canLayEggs = true;
    private float eggLayTimer = -1f;

    // AI States
    public enum ChickenState { Idle, Alert, Pecking, Wandering, Fleeing, Dead }
    public ChickenState currentState = ChickenState.Idle;

    private Vector3 homePosition;
    private Vector3 currentTarget;
    private float stateTimer = 0f;
    private float fleeTimer = 0f;
    private Vector3 fleeDirection;
    private float currentSpeed = 0f;

    // Procedural Animation Variables
    private float animCycle = 0f;
    private Quaternion initialModelRot;
    private Vector3 initialModelPos;
    private int peckCount = 0;
    private float peckTimer = 0f;
    private float targetLookAngle = 0f;
    private float currentLookAngle = 0f;
    private float nextHeadTurnTimer = 0f;

    private CapsuleCollider chickenCollider;
    private Transform playerTransform;
    private float playerCheckTimer = 0f;
    private NightMutationController nightMutation;
    private float nightAttackTimer = 0f;
    private Transform followTarget;
    private float followRemaining = 0f;

    public static List<ChickenAI> AllChickens => allChickens;

    void OnEnable()
    {
        if (!allChickens.Contains(this)) allChickens.Add(this);
    }

    void OnDisable()
    {
        allChickens.Remove(this);
    }

    void Awake()
    {
        chickenCollider = GetComponent<CapsuleCollider>();
        if (visualModel == null && transform.childCount > 0)
        {
            visualModel = transform.GetChild(0);
        }

        bool isChicken1 = (chickenName != null && chickenName.Contains("Spotted")) || gameObject.name.Contains("Chicken_1") || gameObject.name.Contains("Prefab1");

        if (visualModel != null)
        {
            if (isChicken1)
            {
                visualModel.localPosition = new Vector3(0f, 0.325f, 0f);
                visualModel.localRotation = Quaternion.Euler(80f, 0f, 180f);
                visualModel.localScale = new Vector3(9.0f, 9.0f, 9.0f);
            }
            else
            {
                visualModel.localPosition = new Vector3(0f, 0.38f, 0f);
                visualModel.localRotation = Quaternion.Euler(0f, 180f, 0f);
                visualModel.localScale = new Vector3(0.40f, 0.40f, 0.40f);
            }

            initialModelRot = visualModel.localRotation;
            initialModelPos = visualModel.localPosition;

            ApplyRuntimeMaterials(visualModel, isChicken1);
        }

        homePosition = transform.position;

        // Failsafe: snap to island ground immediately if spawned off-surface
        SnapToGroundImmediate();
        PickNewWanderTarget();

        // Auto load Poultry raw meat item if not assigned
        if (meatItem == null)
        {
            meatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw);
        }

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = MeatSpecies.Poultry;

        // Stagger initial egg lay times so chickens don't all lay at the same second
        eggLayTimer = Random.Range(35f, 90f);

        // Self-healing: auto bind egg drop prefab if missing
        if (eggDropPrefab == null)
        {
            string eggKey = isChicken1 ? "BrownEgg_Drop" : "WhiteEgg_Drop";
            eggDropPrefab = AshboundAssetRegistry.GetPrefab(eggKey);
        }

        AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);
    }

    private void ApplyRuntimeMaterials(Transform modelTransform, bool isChicken1)
    {
        Renderer r = modelTransform.GetComponentInChildren<Renderer>();
        if (r == null) return;

        Material brownMat = AshboundAssetRegistry.GetMaterial("Chicken_Brown");
        Material bodyMat = AshboundAssetRegistry.GetMaterial("Chicken_Body");
        Material redMat = AshboundAssetRegistry.GetMaterial("Chicken_Red");
        Material feetMat = AshboundAssetRegistry.GetMaterial("Chicken_Feet");
        Material darkFeatherMat = AshboundAssetRegistry.GetMaterial("Chicken_FeatherDark");
        Material eyeMat = AshboundAssetRegistry.GetMaterial("Chicken_Eye");

        if (isChicken1 && brownMat != null && feetMat != null && redMat != null && darkFeatherMat != null)
        {
            // Submesh 0=Body, 1=Feet, 2=Comb, 3=Tail Feathers, 4=Wings, 5=Eyes
            r.sharedMaterials = new Material[] { brownMat, feetMat, redMat, darkFeatherMat, brownMat, eyeMat };
        }
        else if (!isChicken1 && feetMat != null && bodyMat != null && redMat != null)
        {
            Material beakMat = AshboundAssetRegistry.GetMaterial("Chicken_Beak");
            // Chicken 2: [0]=Feet, [1]=Body, [2]=Comb, [3]=Beak, [4]=Eye
            r.sharedMaterials = new Material[] { feetMat, bodyMat, redMat, beakMat, eyeMat };
        }
    }

    void Start()
    {
        LocatePlayer();
        if (meatItem == null)
        {
            meatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw);
        }
    }

    void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        UpdatePerception();
        UpdateAIStateMachine();
        UpdateProceduralAnimation();
        SnapToTerrain();

        if (canLayEggs)
        {
            UpdateEggLaying();
        }
    }

    private void LocatePlayer()
    {
        if (PlayerStats.LocalPlayer != null)
        {
            playerTransform = PlayerStats.LocalPlayer.transform;
            return;
        }

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
        {
            playerTransform = p.transform;
            return;
        }

        Camera cam = Camera.main;
        if (cam != null)
        {
            playerTransform = cam.transform.root;
        }
    }

    private void UpdatePerception()
    {
        playerCheckTimer -= Time.deltaTime;
        if (playerCheckTimer <= 0f)
        {
            playerCheckTimer = 0.25f;
            if (playerTransform == null) LocatePlayer();
        }

        if (playerTransform == null) return;

        float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // Nighttime Mutation: Chicken turns hostile within sight radius (18m) unless player is inside a lit Campfire circle
        if (nightMutation != null && nightMutation.isNightMutated)
        {
            Campfire litFire = Campfire.FindNearestLitCampfire(transform.position, 32f);
            if (litFire != null && Vector3.Distance(transform.position, litFire.transform.position) <= litFire.lightRadius + 0.5f)
            {
                TriggerFlee(litFire.transform.position);
                return;
            }

            if (distToPlayer > 18f)
            {
                return;
            }

            Vector3 dirToPlayer = playerTransform.position - transform.position;
            dirToPlayer.y = 0f;
            if (dirToPlayer.sqrMagnitude > 0.01f)
            {
                dirToPlayer.Normalize();
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirToPlayer), Time.deltaTime * turnSpeed);
                if (distToPlayer > 1.35f)
                {
                    currentState = ChickenState.Wandering;
                    currentTarget = playerTransform.position;
                    currentSpeed = fleeSpeed * 0.9f;
                    transform.position += dirToPlayer * (currentSpeed * Time.deltaTime);
                }
                else
                {
                    nightAttackTimer -= Time.deltaTime;
                    if (nightAttackTimer <= 0f)
                    {
                        nightAttackTimer = 1.2f;
                        PlayerStats ps = playerTransform.GetComponent<PlayerStats>();
                        if (ps != null && ps.lifeState == PlayerLifeState.Alive)
                        {
                            ps.TakeDamage(6f, dirToPlayer, "Mutated Night Chicken");
                        }
                    }
                }
            }
            return;
        }

        if (currentState == ChickenState.Fleeing) return;

        if (followRemaining > 0f || IsPlayerHoldingFeed())
        {
            return;
        }

        // 1. Panic Trigger: Player got dangerously close
        if (distToPlayer <= panicDistance)
        {
            TriggerFlee(playerTransform.position);
            return;
        }

        // 2. Alert Trigger: Player is nearby within noticing range
        if (distToPlayer <= alertDistance && currentState != ChickenState.Alert)
        {
            // Enter alert, pause and watch player
            currentState = ChickenState.Alert;
            stateTimer = Random.Range(2.0f, 4.0f);
        }
    }

    private void UpdateAIStateMachine()
    {
        stateTimer -= Time.deltaTime;

        if (followTarget != null && followRemaining > 0f && currentState != ChickenState.Fleeing)
        {
            followRemaining -= Time.deltaTime;
            if (followRemaining <= 0f)
            {
                followTarget = null;
            }
            else
            {
                float d = Vector3.Distance(transform.position, followTarget.position);
                if (d > 2.2f)
                {
                    SmartMoveTowards(followTarget.position, walkSpeed * 1.45f);
                }
                else
                {
                    currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                }
                homePosition = transform.position;
                return;
            }
        }

        switch (currentState)
        {
            case ChickenState.Idle:
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                UpdateHeadLook();

                if (stateTimer <= 0f)
                {
                    // 45% chance pecking, 45% wandering, 10% rest
                    float roll = Random.value;
                    if (roll < 0.45f)
                    {
                        StartPecking();
                    }
                    else if (roll < 0.90f)
                    {
                        PickNewWanderTarget();
                        currentState = ChickenState.Wandering;
                        stateTimer = Random.Range(4.0f, 8.0f);
                    }
                    else
                    {
                        stateTimer = Random.Range(2.0f, 4.0f);
                    }
                }
                break;

            case ChickenState.Alert:
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                // Turn head quizzically towards player
                if (playerTransform != null)
                {
                    Vector3 toPlayer = (playerTransform.position - transform.position);
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.01f)
                    {
                        // Birds turn side-on or face slightly offset
                        float angleToPlayer = Vector3.SignedAngle(transform.forward, toPlayer.normalized, Vector3.up);
                        targetLookAngle = Mathf.Clamp(angleToPlayer, -65f, 65f);
                    }

                    // If player moved away, return to idle
                    if (Vector3.Distance(transform.position, playerTransform.position) > alertDistance * 1.3f)
                    {
                        currentState = ChickenState.Idle;
                        stateTimer = 1.5f;
                    }
                }

                if (stateTimer <= 0f)
                {
                    currentState = ChickenState.Idle;
                    stateTimer = Random.Range(1.5f, 3.5f);
                }
                break;

            case ChickenState.Pecking:
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 8f);
                peckTimer += Time.deltaTime * 7.5f;
                if (stateTimer <= 0f)
                {
                    currentState = ChickenState.Idle;
                    stateTimer = Random.Range(1.5f, 3.0f);
                    targetLookAngle = Random.Range(-35f, 35f);
                }
                break;

            case ChickenState.Wandering:
                SmartMoveTowards(currentTarget, walkSpeed);

                Vector3 distVec = currentTarget - transform.position;
                distVec.y = 0f;
                if (distVec.magnitude < 1.0f || stateTimer <= 0f)
                {
                    currentState = ChickenState.Idle;
                    stateTimer = Random.Range(2.0f, 5.0f);
                    targetLookAngle = Random.Range(-40f, 40f);
                }
                break;

            case ChickenState.Fleeing:
                fleeTimer -= Time.deltaTime;

                // Add slight zig-zag evasive impulse
                Vector3 zigZag = Vector3.Cross(fleeDirection, Vector3.up) * Mathf.Sin(Time.time * 6.5f) * 0.35f;
                Vector3 targetFleePos = transform.position + (fleeDirection + zigZag).normalized * 5f;

                SmartMoveTowards(targetFleePos, fleeSpeed);

                if (fleeTimer <= 0f)
                {
                    currentState = ChickenState.Alert;
                    stateTimer = 2.0f;
                }
                break;
        }
    }

    private void UpdateHeadLook()
    {
        nextHeadTurnTimer -= Time.deltaTime;
        if (nextHeadTurnTimer <= 0f)
        {
            nextHeadTurnTimer = Random.Range(0.8f, 2.2f);
            targetLookAngle = Random.Range(-45f, 45f);
        }
        currentLookAngle = Mathf.Lerp(currentLookAngle, targetLookAngle, Time.deltaTime * 10f);
    }

    /// <summary>
    /// Intelligent steering: integrates target heading, peer separation, obstacle avoidance, and water safety.
    /// </summary>
    private void SmartMoveTowards(Vector3 targetPos, float targetSpeed)
    {
        Vector3 desiredDir = (targetPos - transform.position);
        desiredDir.y = 0f;

        if (desiredDir.sqrMagnitude < 0.05f) return;
        desiredDir.Normalize();

        // 1. Flock Separation: avoid bunching up with other chickens
        Vector3 separationForce = Vector3.zero;
        int neighborCount = 0;
        for (int i = 0; i < allChickens.Count; i++)
        {
            ChickenAI other = allChickens[i];
            if (other == null || other == this || other.isDead) continue;

            Vector3 diff = transform.position - other.transform.position;
            diff.y = 0f;
            float dist = diff.magnitude;
            if (dist < 1.8f && dist > 0.001f)
            {
                separationForce += (diff / dist) * (1.8f - dist);
                neighborCount++;
            }
        }
        if (neighborCount > 0)
        {
            desiredDir = (desiredDir + separationForce * 1.5f).normalized;
        }

        // 2. Whisker Obstacle Avoidance (Left, Center, Right)
        Vector3 centerRay = transform.forward;
        Vector3 leftRay = Quaternion.Euler(0f, -32f, 0f) * transform.forward;
        Vector3 rightRay = Quaternion.Euler(0f, 32f, 0f) * transform.forward;

        float whiskerDist = 1.4f;
        Vector3 avoidForce = Vector3.zero;

        if (Physics.Raycast(transform.position + Vector3.up * 0.4f, centerRay, out RaycastHit hitC, whiskerDist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsValidObstacle(hitC.collider))
            {
                avoidForce += -centerRay * 1.2f;
            }
        }
        if (Physics.Raycast(transform.position + Vector3.up * 0.4f, leftRay, out RaycastHit hitL, whiskerDist * 0.85f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsValidObstacle(hitL.collider))
            {
                avoidForce += rightRay * 0.9f;
            }
        }
        if (Physics.Raycast(transform.position + Vector3.up * 0.4f, rightRay, out RaycastHit hitR, whiskerDist * 0.85f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (IsValidObstacle(hitR.collider))
            {
                avoidForce += leftRay * 0.9f;
            }
        }

        desiredDir = (desiredDir + avoidForce * 2.0f).normalized;

        // 3. Smooth Rotation & Forward Movement
        Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Time.deltaTime * 6f);

        Vector3 flatForward = transform.forward;
        flatForward.y = 0f;
        if (flatForward.sqrMagnitude > 0.001f)
        {
            flatForward.Normalize();
            Vector3 desired = transform.position + flatForward * currentSpeed * Time.deltaTime;
            transform.position = WorldDropHelper.ResolveAnimalObstacleSlide(transform.position, desired, 0.34f, transform.root);
        }
    }

    private bool IsValidObstacle(Collider col)
    {
        if (col == null || col == chickenCollider || col.transform.IsChildOf(transform) || col.isTrigger) return false;
        string name = col.name.ToLower();
        return !name.Contains("terrain") && !name.Contains("island") && !name.Contains("grass");
    }

    private void PickNewWanderTarget()
    {
        // Pick target within meadow radius around home position
        Vector2 circle = Random.insideUnitCircle * wanderRadius;
        Vector3 cand = homePosition + new Vector3(circle.x, 0f, circle.y);

        if (WorldDropHelper.TrySampleAnimalGround(cand, transform, out float gy) && gy > 0.8f)
        {
            currentTarget = new Vector3(cand.x, gy, cand.z);
            return;
        }
        currentTarget = homePosition;
    }

    public void TriggerFlee(Vector3 threatPos)
    {
        if (isDead) return;

        fleeDirection = (transform.position - threatPos);
        fleeDirection.y = 0f;
        if (fleeDirection.sqrMagnitude < 0.01f) fleeDirection = -transform.forward;
        fleeDirection.Normalize();

        currentState = ChickenState.Fleeing;
        fleeTimer = Random.Range(3.5f, 5.5f);
        currentSpeed = fleeSpeed;
    }

    private void StartPecking()
    {
        currentState = ChickenState.Pecking;
        peckCount = Random.Range(2, 5);
        stateTimer = peckCount * 0.42f;
        peckTimer = 0f;
    }

    private void SnapToGroundImmediate()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy) && gy > 0.6f)
        {
            transform.position = new Vector3(transform.position.x, gy, transform.position.z);
            homePosition = transform.position;
        }
    }

    private void SnapToTerrain()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy) && gy > 0.6f)
        {
            Vector3 pos = transform.position;
            pos.y = gy;
            transform.position = Vector3.Lerp(transform.position, pos, Time.deltaTime * 24f);

            // Keep upright on the terrain; prevent tilting into ground
            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude > 0.001f)
            {
                Quaternion uprightRot = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, uprightRot, Time.deltaTime * 12f);
            }
        }
    }

    /// <summary>
    /// Procedural Animation Controller:
    /// Dynamically simulates natural chicken waddling, pecking, head bobbing, and wing flapping.
    /// </summary>
    private void UpdateProceduralAnimation()
    {
        if (visualModel == null) return;

        if (currentState == ChickenState.Wandering || currentState == ChickenState.Fleeing)
        {
            float animSpeed = currentState == ChickenState.Fleeing ? 18f : 8.5f;
            animCycle += Time.deltaTime * animSpeed;

            // Rhythmic side-to-side waddle roll
            float waddleRoll = Mathf.Sin(animCycle) * (currentState == ChickenState.Fleeing ? 12f : 6.0f);
            // Vertical bounce
            float bounce = Mathf.Abs(Mathf.Sin(animCycle)) * (currentState == ChickenState.Fleeing ? 0.06f : 0.035f);
            // Forward head-bob pitch
            float headBobPitch = Mathf.Cos(animCycle) * (currentState == ChickenState.Fleeing ? 14f : 7f);

            visualModel.localPosition = initialModelPos + new Vector3(0f, bounce, 0f);
            visualModel.localRotation = Quaternion.Euler(headBobPitch, 0f, waddleRoll) * initialModelRot;
        }
        else if (currentState == ChickenState.Pecking)
        {
            // Rapid pecking motion: dips down towards ground
            float dip = Mathf.Clamp01(Mathf.Sin(peckTimer * Mathf.PI));
            float peckPitch = dip * 38f;
            float peckDown = dip * 0.08f;

            visualModel.localPosition = initialModelPos + new Vector3(0f, -peckDown, dip * 0.05f);
            visualModel.localRotation = Quaternion.Euler(peckPitch, 0f, 0f) * initialModelRot;
        }
        else if (currentState == ChickenState.Alert)
        {
            // Tense alert posture with slight head tilt and eye-tracking
            float alertBreathing = Mathf.Sin(Time.time * 4.0f) * 0.008f;
            visualModel.localPosition = initialModelPos + new Vector3(0f, alertBreathing, 0f);

            Quaternion alertRot = Quaternion.Euler(5f, targetLookAngle, 4f);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, alertRot * initialModelRot, Time.deltaTime * 10f);
        }
        else if (currentState == ChickenState.Idle)
        {
            // Subtle breathing and snappy inquisitive bird look
            float breathe = Mathf.Sin(Time.time * 2.5f) * 0.012f;
            visualModel.localPosition = initialModelPos + new Vector3(0f, breathe, 0f);

            Quaternion idleLook = Quaternion.Euler(0f, currentLookAngle, 0f);
            visualModel.localRotation = Quaternion.Slerp(visualModel.localRotation, idleLook * initialModelRot, Time.deltaTime * 8f);
        }
    }

    /// <summary>
    /// Registered when player strikes the chicken with bare hands, axe, pickaxe, or sword.
    /// Takes exactly 3 hits to kill!
    /// </summary>
    public void TakeHit(Vector3 attackerPos = default)
    {
        if (isDead) return;
        if (Time.time < lastHitTime + hitCooldown) return;
        lastHitTime = Time.time;

        currentHits++;

        if (Application.isPlaying)
        {
            Vector3 awayDir = attackerPos != default ? (transform.position - attackerPos).normalized : -transform.forward;
            AshboundVfxAndAnim.SpawnImpactBurst(
                transform.position + Vector3.up * 0.35f,
                awayDir + Vector3.up * 0.55f,
                new Color(0.78f, 0.08f, 0.08f),
                new Color(0.95f, 0.90f, 0.85f),
                10, 3.2f, 0.06f);
        }

        if (currentHits >= maxHits)
        {
            Die();
        }
        else
        {
            if (attackerPos != default)
            {
                fleeDirection = (transform.position - attackerPos).normalized;
                fleeDirection.y = 0f;
            }
            else
            {
                fleeDirection = -transform.forward;
            }

            if (fleeDirection.sqrMagnitude < 0.01f) fleeDirection = Random.insideUnitSphere;
            fleeDirection.Normalize();

            currentState = ChickenState.Fleeing;
            fleeTimer = Random.Range(4.0f, 6.0f);
            currentSpeed = fleeSpeed;

            // Startle recoil impulse (no noisy hit-count text popup)
            transform.position += fleeDirection * 0.35f + Vector3.up * 0.12f;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        currentState = ChickenState.Dead;
        currentSpeed = 0f;

        // Disable collider immediately so player weapon doesn't strike dead chicken
        if (chickenCollider != null) chickenCollider.enabled = false;

        // 1. Trigger Feathers Burst Visual Effect
        SpawnFeatherBurst();

        // 2. Spawn Chicken Meat Drop (chicken meat.fbx)
        SpawnMeatDrop();

        // 3. Vanish Chicken after feather burst
        StartCoroutine(DisappearRoutine());
    }

    private void SpawnFeatherBurst()
    {
        Vector3 effectPos = transform.position + Vector3.up * 0.25f;

        GameObject burstPrefabToUse = featherBurstPrefab;
        if (burstPrefabToUse == null)
        {
            bool isWhite = (chickenName != null && chickenName.Contains("Plump")) || gameObject.name.Contains("Chicken_2") || gameObject.name.Contains("Prefab2");
            string prefabKey = isWhite ? "FeatherBurstWhite_Prefab" : "FeatherBurst_Prefab";
            burstPrefabToUse = AshboundAssetRegistry.GetPrefab(prefabKey);
        }

        if (burstPrefabToUse != null)
        {
            Instantiate(burstPrefabToUse, effectPos, Quaternion.identity);
        }
        else
        {
            // Auto-load or spawn procedural feather burst
            GameObject effectObj = new GameObject("FeatherBurstEffect");
            effectObj.transform.position = effectPos;
            FeatherBurstEffect fbe = effectObj.AddComponent<FeatherBurstEffect>();
            bool isWhite = (chickenName != null && chickenName.Contains("Plump")) || gameObject.name.Contains("Chicken_2") || gameObject.name.Contains("Prefab2");
            string matKey = isWhite ? "Chicken_FeatherWhite" : "Chicken_Feather";
            Material fm = AshboundAssetRegistry.GetMaterial(matKey);
            if (fm != null) fbe.featherMaterials = new Material[] { fm };
        }
    }

    private void SpawnMeatDrop()
    {
        Vector3 dropOrigin = transform.position + Vector3.up * 0.2f;
        ItemData dropMeat = nightMutation != null
            ? (nightMutation.GetCurrentMeatDropItem() ?? meatItem)
            : (MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw) ?? meatItem);

        if (dropMeat != null)
        {
            WorldDropHelper.SpawnDrop(dropMeat, meatQuantity > 0 ? meatQuantity : 1, dropOrigin, 0.4f);
        }
        else
        {
            GameObject drop = CreateProceduralMeatDrop(dropOrigin);
            if (drop != null)
            {
                EnsureValidMeatMesh(drop);
                WorldPickup wp = drop.GetComponent<WorldPickup>() ?? drop.AddComponent<WorldPickup>();
                wp.amount = meatQuantity > 0 ? meatQuantity : 1;
                wp.enableAutoPickup = false;
                wp.SnapToGround();
            }
        }

        if (UIManager.Instance != null)
        {
            string label = dropMeat != null ? dropMeat.itemName : "Poultry Meat";
            UIManager.Instance.ShowTemporaryPrompt($"🍗 Chicken Defeated! Dropped {label} on the ground.", 2.2f);
        }

        ItemData featherItem = AshboundAssetRegistry.GetItem("feather");
        if (featherItem != null)
        {
            WorldDropHelper.SpawnDrop(featherItem, 1, transform.position + Vector3.up * 0.25f, 0.55f);
        }
    }

    private void EnsureValidMeatMesh(GameObject drop)
    {
        MeshFilter mf = drop.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null)
        {
            Debug.LogWarning("[ChickenAI] Missing mesh detected on meat drop! Binding clean chicken_meat.fbx model dynamically.");
            Transform oldVisual = drop.transform.Find("VisualModel");
            if (oldVisual != null) Destroy(oldVisual.gameObject);

            GameObject modelFbx = AshboundAssetRegistry.GetPrefab("chicken_meat")
                ?? AshboundAssetRegistry.GetPrefab("chicken meat");
            if (modelFbx != null)
            {
                GameObject visual = Instantiate(modelFbx, drop.transform);
                visual.name = "VisualModel";
                visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Destroy(c);

                Material partMeat = AshboundAssetRegistry.GetMaterial("Part_Meat");
                Material partBone = AshboundAssetRegistry.GetMaterial("Part_Bone");
                if (partMeat != null && partBone != null)
                {
                    foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    {
                        r.sharedMaterials = new Material[] { partMeat, partBone };
                    }
                }
            }
            else
            {
                // Fallback procedural drumstick primitive
                GameObject prim = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                prim.name = "VisualModel";
                prim.transform.SetParent(drop.transform, false);
                prim.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                prim.transform.localScale = new Vector3(0.18f, 0.28f, 0.18f);
                Collider c = prim.GetComponent<Collider>();
                if (c != null) Destroy(c);
            }
        }
    }

    private GameObject CreateProceduralMeatDrop(Vector3 pos)
    {
        GameObject drop = new GameObject("ChickenMeat_Drop");
        drop.transform.position = pos;

        GameObject modelFbx = AshboundAssetRegistry.GetPrefab("chicken_meat")
            ?? AshboundAssetRegistry.GetPrefab("chicken meat");
        if (modelFbx != null)
        {
            GameObject visual = Instantiate(modelFbx, drop.transform);
            visual.name = "VisualModel";
            visual.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Collider[] childCols = visual.GetComponentsInChildren<Collider>(true);
            foreach (var c in childCols) Destroy(c);

            Renderer[] rends = visual.GetComponentsInChildren<Renderer>(true);
            Material partMeat = AshboundAssetRegistry.GetMaterial("Part_Meat");
            Material partBone = AshboundAssetRegistry.GetMaterial("Part_Bone");
            if (partMeat != null && partBone != null)
            {
                foreach (var r in rends) r.sharedMaterials = new Material[] { partMeat, partBone };
            }
            else
            {
                Material meatMat = AshboundAssetRegistry.GetMaterial("Chicken_Meat");
                if (meatMat != null)
                {
                    foreach (var r in rends) r.sharedMaterial = meatMat;
                }
            }
        }
        else
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cube.name = "VisualModel";
            cube.transform.SetParent(drop.transform, false);
            cube.transform.localScale = new Vector3(0.2f, 0.35f, 0.2f);
            Collider c = cube.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        SphereCollider sc = drop.AddComponent<SphereCollider>();
        sc.radius = 1.4f;
        sc.isTrigger = true;

        WorldPickup wp = drop.AddComponent<WorldPickup>();
        wp.itemData = meatItem;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        return drop;
    }

    private IEnumerator DisappearRoutine()
    {
        // Smooth quick shrink of chicken into the feather burst (0.12s), then destroy
        Renderer[] allRends = GetComponentsInChildren<Renderer>();
        Vector3 startScale = transform.localScale;
        float duration = 0.12f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t * t);
            yield return null;
        }

        foreach (var r in allRends)
        {
            if (r != null) r.enabled = false;
        }

        Destroy(gameObject);
    }

    // =========================================================================
    // EGG LAYING MECHANICS (NO STREET EGGS — Enclosed Fed Pen with >= 2 Chickens)
    // =========================================================================
    private void UpdateEggLaying()
    {
        if (isDead || eggDropPrefab == null) return;
        // Do not lay eggs while fleeing/panicking or when night-mutated
        if (currentState == ChickenState.Fleeing) return;
        if (nightMutation != null && nightMutation.isNightMutated) return;

        // Strict Ashbound Rule: No Street Eggs.
        // Eggs ONLY spawn when >= 2 chickens are inside a closed, fed FarmEnclosure pen.
        FarmEnclosure pen = FarmEnclosure.FindFedEnclosedPenContaining(transform.position);
        if (pen == null) return;

        int chickensInPen = 0;
        for (int i = 0; i < allChickens.Count; i++)
        {
            ChickenAI other = allChickens[i];
            if (other != null && !other.isDead && pen.ContainsPoint(other.transform.position))
            {
                chickensInPen++;
            }
        }
        if (chickensInPen < 2) return;

        eggLayTimer -= Time.deltaTime;
        if (eggLayTimer <= 0f)
        {
            if (pen.ConsumeFeed(1))
            {
                LayEgg();
            }
            eggLayTimer = Random.Range(minEggLayInterval, maxEggLayInterval);
        }
    }

    public void LayEgg()
    {
        if (isDead) return;

        bool isChicken1 = (chickenName != null && chickenName.Contains("Spotted")) || gameObject.name.Contains("Chicken_1") || gameObject.name.Contains("Prefab1");

        // Position egg firmly on the actual ground behind chicken, never floating or on top of chicken
        Vector3 eggPos = transform.position - transform.forward * 0.45f;
        RaycastHit[] hits = Physics.RaycastAll(eggPos + Vector3.up * 2f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore);
        float bestGroundY = transform.position.y;
        bool foundGround = false;

        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            if (h.collider.GetComponentInParent<ChickenAI>() != null) continue;
            if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<PlayerMovement>() != null) continue;
            if (h.collider.GetComponentInParent<MonsterAI>() != null) continue;
            if (h.collider.GetComponentInParent<WorldPickup>() != null) continue;

            bestGroundY = h.point.y;
            foundGround = true;
            break;
        }

        if (foundGround)
        {
            eggPos.y = bestGroundY + 0.02f;
        }

        GameObject eggObj = null;

        if (eggDropPrefab != null)
        {
            eggObj = Instantiate(eggDropPrefab, eggPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        }
        else
        {
            // Dynamic fallback: Load FBX model directly
            string fbxKey = isChicken1 ? "brown egg" : "white egg";
            GameObject fbx = AshboundAssetRegistry.GetPrefab(fbxKey)
                ?? AshboundAssetRegistry.GetPrefab(isChicken1 ? "BrownEgg" : "WhiteEgg");
            if (fbx != null)
            {
                eggObj = Instantiate(fbx, eggPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                foreach (var c in eggObj.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            if (eggObj == null)
            {
                eggObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eggObj.transform.position = eggPos;
                eggObj.transform.localScale = new Vector3(0.22f, 0.28f, 0.22f);
            }

            eggObj.name = isChicken1 ? "BrownEgg_Drop" : "WhiteEgg_Drop";

            // Attach interaction trigger
            SphereCollider sc = eggObj.GetComponent<SphereCollider>();
            if (sc == null) sc = eggObj.AddComponent<SphereCollider>();
            sc.radius = 1.35f;
            sc.isTrigger = true;

            // Attach WorldPickup
            WorldPickup wpFallback = eggObj.AddComponent<WorldPickup>();
            wpFallback.amount = 1;
            wpFallback.enableAutoPickup = false;
            wpFallback.itemData = AshboundAssetRegistry.GetItem(isChicken1 ? "brown_egg" : "white_egg");
        }

        WorldPickup wp = eggObj != null ? eggObj.GetComponent<WorldPickup>() : null;
        if (wp != null)
        {
            wp.SnapToGround();
        }

        // Procedural squat feedback
        if (visualModel != null && gameObject.activeInHierarchy)
        {
            StartCoroutine(EggLayAnimationRoutine());
        }

        Debug.Log($"[ChickenAI] {chickenName} laid an egg at {eggPos}!");
    }

    private IEnumerator EggLayAnimationRoutine()
    {
        if (visualModel == null) yield break;
        Vector3 origPos = visualModel.localPosition;
        float elapsed = 0f;
        float dur = 0.5f;
        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Sin((elapsed / dur) * Mathf.PI);
            visualModel.localPosition = origPos + Vector3.down * (0.07f * t);
            yield return null;
        }
        visualModel.localPosition = origPos;
    }

    // --- IInteractable Implementation (Feed Lure for Pen Herding) ---
    private static bool IsPlayerHoldingFeed()
    {
        if (Inventory.Instance == null) return false;
        ItemData held = Inventory.Instance.GetActiveHotbarItem();
        if (held == null || string.IsNullOrEmpty(held.itemId)) return false;
        string id = held.itemId.ToLowerInvariant();
        return id.Contains("berries") || id.Contains("apple") || id == "leaves";
    }

    public string GetInteractionPrompt()
    {
        if (isDead) return "";
        if (nightMutation != null && nightMutation.isNightMutated) return "";
        if (IsPlayerHoldingFeed())
        {
            return "🌿 [E] Lure Chicken (Follows to Coop Pen)";
        }
        return "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isDead) return;
        if (nightMutation != null && nightMutation.isNightMutated) return;
        if (!IsPlayerHoldingFeed()) return;

        followTarget = interactor != null ? interactor.transform : playerTransform;
        followRemaining = 28f;
        currentState = ChickenState.Alert;
        UIManager.Instance?.ShowTemporaryPrompt("🐔 Chicken is following you! Lead 2+ into a fed fenced pen for Eggs.", 2.6f);
    }
}
