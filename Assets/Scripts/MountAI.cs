using System.Collections.Generic;
using UnityEngine;

public enum MountSpecies
{
    Horse,
    Camel
}

/// <summary>
/// Rideable Horse and Camel mounts for Ashbound:
/// - Horse: High speed across Home Forest and Arctic Islands. Strictly refuses the Desert:
///   entering Desert heat triggers an immediate buck-off and panic flee back toward Home Island.
/// - Camel: Desert-hardy mount with a 6-stack Cargo Saddlebag ([F] to stash active Hotbar stack or retrieve cargo).
/// </summary>
[DefaultExecutionOrder(-20)]
[RequireComponent(typeof(CapsuleCollider))]
public class MountAI : MonoBehaviour, IInteractable, IUpgradable
{
    public static readonly List<MountAI> AllMounts = new List<MountAI>();

    // Desert biome center from SetupTriIslandArchipelago (250, 0, 270), radius ~95-105m
    private static readonly Vector2 DesertCenterXZ = new Vector2(250f, 270f);
    private static readonly Vector3 HorseDesertEscapePoint = new Vector3(115f, 2f, 128f);

    [Header("Mount Settings")]
    public MountSpecies species = MountSpecies.Horse;
    public float walkSpeed = 6.2f;
    public float sprintSpeed = 11.4f;
    public float turnSpeed = 9f;
    public int maxCargoStacks = 6;

    [Header("Cargo State (Camel)")]
    public List<InventorySlot> cargoItems = new List<InventorySlot>();

    public bool IsMounted { get; private set; }
    public float CurrentMountSpeed { get; private set; }
    public bool IsGalloping { get; private set; }
    private Transform riderTransform;
    private PlayerStats riderStats;
    private CharacterController riderController;
    private MouseLook riderMouseLook;
    private Vector3 saddleLocalOffset;
    private float mountVerticalVel = 0f;
    private bool mountGrounded = true;

    private float desertPanicTimer = 0f;
    private float buckCooldown = 0f;
    private Transform visualRoot;
    private float gaitTimer = 0f;
    private float smoothedMountSpeed = 0f;
    private Vector3 smoothedMoveDir = Vector3.forward;
    private float mountPitchAngle = 0f;
    private float mountRollAngle = 0f;

    private Vector3 wanderHome;
    private Vector3 wanderTarget;
    private float wanderWaitTimer = 2f;

    private void OnEnable()
    {
        if (!AllMounts.Contains(this)) AllMounts.Add(this);
    }

    private void OnDisable()
    {
        AllMounts.Remove(this);
        if (IsMounted) DismountPlayer(false);
    }

    private void Awake()
    {
        ConfigureSpecies();
        BuildVisual();
        AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);
        wanderHome = transform.position;
        SnapToGroundImmediate();
        PickWanderTarget();
    }

    private void ConfigureSpecies()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.isTrigger = false;
        if (species == MountSpecies.Horse)
        {
            walkSpeed = 5.8f;
            sprintSpeed = 11.4f;
            saddleLocalOffset = new Vector3(0f, 1.50f, 0.01f);
            transform.localScale = Vector3.one * 0.86f;
            col.radius = 0.56f;
            col.height = 1.65f;
            col.center = new Vector3(0f, 0.85f, 0f);
        }
        else
        {
            walkSpeed = 5.2f;
            sprintSpeed = 9.4f;
            saddleLocalOffset = new Vector3(0f, 1.72f, 0.14f);
            transform.localScale = Vector3.one * 0.90f;
            col.radius = 0.62f;
            col.height = 1.80f;
            col.center = new Vector3(0f, 0.92f, 0f);
        }
    }

    private void Update()
    {
        if (buckCooldown > 0f) buckCooldown -= Time.deltaTime;

        // Enforce Horse Desert panic rule
        if (species == MountSpecies.Horse && IsInsideDesertBiome(transform.position))
        {
            if (IsMounted)
            {
                DismountPlayer(buckedOff: true);
            }
            desertPanicTimer = 6.0f;
        }

        if (desertPanicTimer > 0f)
        {
            desertPanicTimer -= Time.deltaTime;
            Vector3 fleeDir = (HorseDesertEscapePoint - transform.position);
            fleeDir.y = 0f;
            if (fleeDir.sqrMagnitude > 0.1f)
            {
                MoveMountStep(fleeDir.normalized, sprintSpeed, ignoreDangerCheck: true);
                AnimateGait(sprintSpeed);
            }
            return;
        }

        if (IsMounted)
        {
            UpdateMountedRiding();
        }
        else
        {
            if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;
            UpdateIdleWandering();
        }
    }

    private void UpdateMountedRiding()
    {
        if (riderTransform == null || (riderStats != null && riderStats.lifeState == PlayerLifeState.Dead))
        {
            DismountPlayer(false);
            return;
        }

        if (PlayerMovement.IsGameplayInputBlocked)
        {
            CurrentMountSpeed = 0f;
            IsGalloping = false;
            SyncRiderOnSaddle();
            AnimateGait(0f);
            AshboundAudioManager.StopAllMovementLoopsImmediate();
            return;
        }

        if (mountGrounded && AshboundInput.GetActionDown(GameAction.Jump))
        {
            mountVerticalVel = 6.6f;
            mountGrounded = false;
        }

        Vector2 mv = AshboundInput.GetMoveVector();
        float targetSpd = 0f;
        Vector3 desiredDir = transform.forward;
        bool rotateToInput = false;
        bool sprinting = false;

        if (mv.y < -0.05f && Mathf.Abs(mv.x) < 0.05f)
        {
            // Pure Reverse [S / Down]: step smoothly backward without spinning horse or camera
            targetSpd = walkSpeed * 0.62f * Mathf.Clamp01(Mathf.Abs(mv.y));
            desiredDir = -transform.forward;
            rotateToInput = false;
        }
        else if (mv.sqrMagnitude > 0.01f)
        {
            Transform camTr = Camera.main != null ? Camera.main.transform : riderTransform;
            Vector3 camFwd = camTr.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude < 0.001f) camFwd = transform.forward;
            camFwd.Normalize();

            Vector3 camRight = camTr.right;
            camRight.y = 0f;
            if (camRight.sqrMagnitude < 0.001f) camRight = transform.right;
            camRight.Normalize();

            Vector3 worldDir = (camFwd * mv.y + camRight * mv.x);
            worldDir.y = 0f;
            if (worldDir.sqrMagnitude > 0.001f)
            {
                worldDir.Normalize();
                sprinting = AshboundInput.IsSprintActive(true) && mv.y > 0.05f;
                float rawSpd = (mv.y < -0.05f) ? walkSpeed * 0.72f : (sprinting ? sprintSpeed : walkSpeed);
                float facingAlign = Mathf.Clamp01(Vector3.Dot(transform.forward, worldDir));
                float pivotThrottle = Mathf.Lerp(0.52f, 1.0f, facingAlign);
                targetSpd = rawSpd * pivotThrottle;
                desiredDir = worldDir;
                rotateToInput = true;
            }
        }

        // Realistic equestrian momentum: smooth acceleration & coasting deceleration
        float accelRate = targetSpd > smoothedMountSpeed ? (sprinting ? 14f : 18f) : 22f;
        smoothedMountSpeed = Mathf.MoveTowards(smoothedMountSpeed, targetSpd, accelRate * Time.deltaTime);
        if (targetSpd > 0.05f)
        {
            smoothedMoveDir = Vector3.Slerp(smoothedMoveDir, desiredDir, Time.deltaTime * 10f).normalized;
        }

        if (smoothedMountSpeed > 0.05f || !mountGrounded)
        {
            Vector3 moveVec = smoothedMountSpeed > 0.05f ? smoothedMoveDir : transform.forward;
            MoveMountStep(moveVec, smoothedMountSpeed, ignoreDangerCheck: false, rotateToDir: rotateToInput, turnTargetDir: desiredDir);
        }
        else
        {
            mountRollAngle = Mathf.Lerp(mountRollAngle, 0f, Time.deltaTime * 8f);
            mountPitchAngle = Mathf.Lerp(mountPitchAngle, 0f, Time.deltaTime * 8f);
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
            }
        }

        CurrentMountSpeed = smoothedMountSpeed;
        IsGalloping = sprinting && smoothedMountSpeed > 5.2f;
        AnimateGait(smoothedMountSpeed);
        SyncRiderOnSaddle();
    }

    private void UpdateIdleWandering()
    {
        wanderWaitTimer -= Time.deltaTime;
        if (wanderWaitTimer <= 0f)
        {
            Vector3 delta = wanderTarget - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 1.2f)
            {
                PickWanderTarget();
                wanderWaitTimer = Random.Range(3f, 7f);
                AnimateGait(0f);
            }
            else
            {
                MoveMountStep(delta.normalized, walkSpeed * 0.4f, ignoreDangerCheck: false);
                AnimateGait(walkSpeed * 0.4f);
            }
        }
        else
        {
            AnimateGait(0f);
        }
    }

    private void MoveMountStep(Vector3 dir, float speed, bool ignoreDangerCheck, bool rotateToDir = true, Vector3? turnTargetDir = null)
    {
        Vector3 step = speed > 0.01f ? dir * (speed * Time.deltaTime) : Vector3.zero;
        CapsuleCollider mountCol = GetComponent<CapsuleCollider>();
        float castRadius = mountCol != null ? Mathf.Clamp(mountCol.radius * transform.localScale.x, 0.42f, 0.65f) : 0.48f;
        float footClearance = castRadius + 0.35f;

        bool IsGroundLikeCollider(Collider c)
        {
            if (c is TerrainCollider) return true;
            string lowName = c.gameObject.name.ToLowerInvariant();
            return lowName.Contains("terrain") || lowName.Contains("map") || lowName.Contains("floor") ||
                   lowName.Contains("bridge") || lowName.Contains("ramp") || lowName.Contains("ground") ||
                   lowName.Contains("island") || lowName.Contains("beach") || lowName.Contains("sand") ||
                   lowName.Contains("shore") || lowName.Contains("deck");
        }

        bool IsObstacleCollider(Collider c)
        {
            if (c == null || c.isTrigger) return false;
            if (c.transform.root == transform.root) return false;
            if (riderTransform != null && c.transform.IsChildOf(riderTransform)) return false;
            if (WorldDropHelper.IsWaterCollider(c)) return false;
            if (IsGroundLikeCollider(c)) return false;
            if (c.GetComponentInParent<WorldPickup>() != null || c.GetComponentInParent<ChickenAI>() != null) return false;
            return true;
        }

        // Body-capsule sweep kept cleanly above hoof/ground clearance (0.35m+) with multi-hit slide across trees & walls
        Vector3 remaining = step;
        Vector3 sweptOffset = Vector3.zero;
        for (int iter = 0; iter < 3 && remaining.sqrMagnitude > 0.000001f; iter++)
        {
            Vector3 probeBase = transform.position + sweptOffset;
            Vector3 p1 = probeBase + Vector3.up * footClearance;
            Vector3 p2 = probeBase + Vector3.up * 1.55f;
            float dist = remaining.magnitude;
            Vector3 moveDir = remaining / dist;

            RaycastHit[] hits = Physics.CapsuleCastAll(p1, p2, castRadius, moveDir, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            bool hitSolidWall = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (!IsObstacleCollider(h.collider)) continue;
                if (h.normal.y >= 0.45f) continue; // Walkable hillside or ramp

                float allowed = Mathf.Max(0f, h.distance - 0.03f);
                sweptOffset += moveDir * allowed;
                Vector3 leftover = remaining - moveDir * allowed;
                Vector3 wallNormalFlat = new Vector3(h.normal.x, 0f, h.normal.z);
                if (wallNormalFlat.sqrMagnitude > 0.001f)
                {
                    wallNormalFlat.Normalize();
                    remaining = Vector3.ProjectOnPlane(leftover, wallNormalFlat);
                }
                else remaining = Vector3.zero;
                hitSolidWall = true;
                break;
            }
            if (!hitSolidWall)
            {
                sweptOffset += remaining;
                break;
            }
        }

        Vector3 next = transform.position + sweptOffset;

        // OverlapCapsule horizontal depenetration (using a local test without mutating transform.position mid-frame)
        if (mountCol != null)
        {
            Collider[] overlaps = Physics.OverlapCapsule(next + Vector3.up * footClearance, next + Vector3.up * 1.55f, castRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Collider other = overlaps[i];
                if (!IsObstacleCollider(other)) continue;

                if (Physics.ComputePenetration(mountCol, next, transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 pushDir, out float pushDist))
                {
                    Vector3 flatPush = new Vector3(pushDir.x, 0f, pushDir.z);
                    if (flatPush.sqrMagnitude > 0.001f)
                    {
                        next += flatPush.normalized * (Mathf.Min(pushDist, 0.35f) + 0.01f);
                    }
                }
            }
        }

        float currentGroundY = transform.position.y;
        WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out currentGroundY);

        if (WorldDropHelper.TrySampleAnimalGround(next, transform, out float groundY))
        {
            // Only block walking DEEPER into deep water, never trap a horse that is already near the shore
            if (groundY < 0.25f && groundY < currentGroundY - 0.01f)
            {
                if (!ignoreDangerCheck)
                {
                    if (!IsMounted) PickWanderTarget();
                    next.x = transform.position.x;
                    next.z = transform.position.z;
                    groundY = currentGroundY;
                }
            }

            if (!mountGrounded || mountVerticalVel > 0.1f)
            {
                mountVerticalVel -= 18f * Time.deltaTime;
                next.y = transform.position.y + mountVerticalVel * Time.deltaTime;
                if (next.y <= groundY)
                {
                    next.y = groundY;
                    mountVerticalVel = 0f;
                    mountGrounded = true;
                }
            }
            else
            {
                mountGrounded = true;
                next.y = Mathf.Lerp(transform.position.y, groundY, Time.deltaTime * 18f);
            }
        }
        else if (!ignoreDangerCheck)
        {
            return;
        }

        transform.position = next;
        Vector3 lookDir = turnTargetDir ?? dir;
        float turnBank = 0f;
        if (rotateToDir && lookDir.sqrMagnitude > 0.001f)
        {
            float prevYaw = transform.eulerAngles.y;
            Vector3 flatLook = new Vector3(lookDir.x, 0f, lookDir.z);
            if (flatLook.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatLook.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 7.2f);
            }
            float deltaYaw = Mathf.DeltaAngle(prevYaw, transform.eulerAngles.y);
            if (IsMounted)
            {
                riderMouseLook?.CompensateMountYaw(deltaYaw);
            }
            turnBank = Mathf.Clamp(-deltaYaw / Mathf.Max(0.005f, Time.deltaTime) * 0.032f, -5.5f, 5.5f);
        }
        mountRollAngle = Mathf.Lerp(mountRollAngle, turnBank, Time.deltaTime * 7f);

        float targetSlopePitch = 0f;
        if (mountGrounded && Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.down, out RaycastHit slopeHit, 2.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            float forwardSlope = Vector3.Dot(Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, slopeHit.normal);
            targetSlopePitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(forwardSlope, -0.5f, 0.5f)) * Mathf.Rad2Deg * 0.65f, -14f, 14f);
        }
        mountPitchAngle = Mathf.Lerp(mountPitchAngle, targetSlopePitch, Time.deltaTime * 8f);
    }

    private void SyncRiderOnSaddle()
    {
        if (riderTransform != null)
        {
            Vector3 bobWorld = visualRoot != null ? (transform.rotation * Vector3.Scale(visualRoot.localPosition, transform.localScale)) : Vector3.zero;
            riderTransform.position = transform.TransformPoint(saddleLocalOffset) + bobWorld;
            riderTransform.rotation = transform.rotation;
        }
    }

    public static bool IsInsideDesertBiome(Vector3 pos)
    {
        Vector2 xz = new Vector2(pos.x, pos.z);
        return Vector2.Distance(xz, DesertCenterXZ) <= 102f;
    }

    public void MountPlayer(GameObject playerObj)
    {
        if (IsMounted || playerObj == null || buckCooldown > 0f) return;
        if (species == MountSpecies.Horse && IsInsideDesertBiome(transform.position))
        {
            UIManager.Instance?.ShowTemporaryPrompt("Horses refuse to enter or be ridden in the scorching Desert!", 2.2f);
            return;
        }

        PlayerMovement pm = playerObj.GetComponentInParent<PlayerMovement>();
        if (pm == null || PlayerMovement.ActiveMount != null) return;

        riderTransform = pm.transform;
        riderStats = pm.GetComponent<PlayerStats>();
        riderController = pm.GetComponent<CharacterController>();
        riderMouseLook = pm.GetComponentInChildren<MouseLook>(true);

        if (riderController != null) riderController.enabled = false;

        IsMounted = true;
        PlayerMovement.ActiveMount = this;
        riderTransform.rotation = transform.rotation;
        riderMouseLook?.ResetMountFreeYaw();
        SyncRiderOnSaddle();

        AshboundAudioManager.PlayMountNeighSound();
        UIManager.Instance?.ShowTemporaryPrompt($"Mounted {species}! Press [E] or [F] to dismount.", 2.2f);
    }

    public void DismountPlayer(bool buckedOff)
    {
        if (!IsMounted && PlayerMovement.ActiveMount != this) return;

        Vector3 dismountPos = transform.position + transform.right * 1.45f + Vector3.up * 0.4f;
        if (Physics.Raycast(dismountPos + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!WorldDropHelper.IsWaterCollider(hit.collider))
            {
                dismountPos.y = hit.point.y + 0.1f;
            }
        }

        if (riderTransform != null)
        {
            riderTransform.position = dismountPos;
            riderTransform.GetComponentInChildren<MouseLook>(true)?.ResetMountFreeYaw();
        }
        if (riderController != null)
        {
            riderController.enabled = true;
        }

        if (buckedOff && riderStats != null)
        {
            buckCooldown = 3.5f;
            riderStats.TakeDamage(8f, -transform.forward, "Desert Heat Buck-Off");
            UIManager.Instance?.ShowTemporaryPrompt("🐎 Your Horse panicked in the Desert heat, bucked you off, and fled!", 3.2f);
        }

        IsMounted = false;
        CurrentMountSpeed = 0f;
        IsGalloping = false;
        AshboundAudioManager.StopAllMovementLoopsImmediate();
        if (PlayerMovement.ActiveMount == this) PlayerMovement.ActiveMount = null;
        riderTransform = null;
        riderStats = null;
        riderController = null;
        riderMouseLook = null;
    }

    // IInteractable -> Mount / Dismount
    public string GetInteractionPrompt()
    {
        if (IsMounted) return "";
        if (species == MountSpecies.Horse)
        {
            return "🐎 [E] Ride Horse";
        }
        return $"🐪 [E] Ride Camel (Cargo: {cargoItems.Count}/{maxCargoStacks})";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsMounted) MountPlayer(interactor);
    }

    // IUpgradable -> Camel Cargo Saddlebag [F]
    public string GetUpgradePrompt()
    {
        if (species != MountSpecies.Camel || IsMounted) return "";
        return $"🎒 [F] Stash Hotbar / Take Camel Cargo ({cargoItems.Count}/{maxCargoStacks})";
    }

    public bool CanUpgrade() => species == MountSpecies.Camel && !IsMounted;

    public void TryUpgrade()
    {
        if (species != MountSpecies.Camel || IsMounted) return;
        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        ItemData held = inv.GetActiveHotbarItem();
        if (held != null && cargoItems.Count < maxCargoStacks)
        {
            int qty = inv.GetHotbarItemCount(held);
            if (qty > 0)
            {
                inv.RemoveFromTotalInventory(held, qty);
                cargoItems.Add(new InventorySlot(held, qty));
                UIManager.Instance?.ShowTemporaryPrompt($"🎒 Stashed {qty}x {held.itemName} in Camel Cargo ({cargoItems.Count}/{maxCargoStacks}).", 2.2f);
                return;
            }
        }

        // Retrieve stored cargo back into inventory (drop excess safely if full)
        if (cargoItems.Count > 0)
        {
            int retrieved = 0;
            for (int i = cargoItems.Count - 1; i >= 0; i--)
            {
                var slot = cargoItems[i];
                if (slot == null || slot.item == null || slot.quantity <= 0)
                {
                    cargoItems.RemoveAt(i);
                    continue;
                }

                int added = inv.AddItemReturningAdded(slot.item, slot.quantity);
                retrieved += added;
                int left = slot.quantity - added;
                if (left > 0)
                {
                    WorldDropHelper.SpawnDrop(slot.item, left, transform.position + Vector3.up * 0.6f, 0.7f);
                }
                cargoItems.RemoveAt(i);
            }
            UIManager.Instance?.ShowTemporaryPrompt($"🎒 Retrieved Camel Cargo (+{retrieved} items).", 2.2f);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt("🎒 Hold an item on Hotbar & press [F] to store in Camel Cargo!", 2.2f);
        }
    }

    private void PickWanderTarget()
    {
        Vector2 rnd = Random.insideUnitCircle * 14f;
        wanderTarget = wanderHome + new Vector3(rnd.x, 0f, rnd.y);
    }

    private void SnapToGroundImmediate()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float groundY))
        {
            Vector3 p = transform.position;
            p.y = groundY;
            transform.position = p;
        }
    }

    public int MountStrideIndex => Mathf.FloorToInt(gaitTimer / (IsGalloping ? Mathf.PI * 1.45f : Mathf.PI));

    private void AnimateGait(float speed)
    {
        if (visualRoot == null) return;
        if (speed > 0.25f)
        {
            bool galloping = speed > 5.2f;
            float freq = Mathf.Clamp(speed * (galloping ? 1.55f : 1.32f), 3.2f, 13.5f);
            gaitTimer += Time.deltaTime * freq;
            float liftAmp = galloping ? 0.068f : 0.035f;
            float pitchAmp = galloping ? 2.6f : 1.0f;
            float bobY = (0.5f - 0.5f * Mathf.Cos(gaitTimer * 2f)) * liftAmp;
            visualRoot.localPosition = new Vector3(0f, bobY, 0f);
            visualRoot.localRotation = Quaternion.Euler(mountPitchAngle + Mathf.Sin(gaitTimer) * pitchAmp, 0f, mountRollAngle);
        }
        else
        {
            float idleBreath = Mathf.Sin(Time.time * 1.9f) * 0.008f;
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, new Vector3(0f, idleBreath, 0f), Time.deltaTime * 7f);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(mountPitchAngle, 0f, mountRollAngle), Time.deltaTime * 7f);
        }
    }

    private void BuildVisual()
    {
        string rigKey = species == MountSpecies.Horse ? "Creature_Horse_3D" : "Creature_Camel_3D";
        GameObject rigPref = AshboundAssetRegistry.GetPrefab(rigKey);
        if (rigPref != null)
        {
            GameObject inst = Instantiate(rigPref, transform);
            Transform vm = inst.transform.Find("VisualModel");
            if (vm != null)
            {
                vm.SetParent(transform, false);
                vm.name = "VisualModel";
                if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
                visualRoot = vm;
                return;
            }
            if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
        }

        GameObject root = new GameObject("VisualModel");
        root.transform.SetParent(transform, false);
        visualRoot = root.transform;

        if (species == MountSpecies.Horse)
        {
            Color coat = new Color(0.48f, 0.30f, 0.18f);
            Color mane = new Color(0.14f, 0.10f, 0.08f);
            AddBox(root.transform, "Body", new Vector3(0f, 1.05f, 0f), new Vector3(0.72f, 0.68f, 1.75f), coat);
            AddBox(root.transform, "Neck", new Vector3(0f, 1.48f, 0.85f), new Vector3(0.38f, 0.65f, 0.42f), coat);
            AddBox(root.transform, "Mane", new Vector3(0f, 1.56f, 0.72f), new Vector3(0.16f, 0.56f, 0.24f), mane);
            AddBox(root.transform, "Head", new Vector3(0f, 1.72f, 1.18f), new Vector3(0.36f, 0.36f, 0.62f), coat);
            AddBox(root.transform, "Tail", new Vector3(0f, 1.02f, -0.98f), new Vector3(0.14f, 0.55f, 0.18f), mane);
            AddFourLegs(root.transform, 0.25f, 0.62f, 0.78f, 0.18f, coat);
        }
        else
        {
            Color sandCoat = new Color(0.78f, 0.64f, 0.40f);
            Color bagColor = new Color(0.45f, 0.28f, 0.16f);
            AddBox(root.transform, "Body", new Vector3(0f, 1.18f, 0f), new Vector3(0.74f, 0.68f, 1.80f), sandCoat);
            AddBox(root.transform, "Hump", new Vector3(0f, 1.65f, -0.05f), new Vector3(0.56f, 0.42f, 0.75f), sandCoat);
            AddBox(root.transform, "SaddleBagL", new Vector3(-0.46f, 1.24f, -0.20f), new Vector3(0.24f, 0.42f, 0.52f), bagColor);
            AddBox(root.transform, "SaddleBagR", new Vector3(0.46f, 1.24f, -0.20f), new Vector3(0.24f, 0.42f, 0.52f), bagColor);
            AddBox(root.transform, "Neck", new Vector3(0f, 1.55f, 0.92f), new Vector3(0.32f, 0.72f, 0.36f), sandCoat);
            AddBox(root.transform, "Head", new Vector3(0f, 1.88f, 1.18f), new Vector3(0.34f, 0.32f, 0.56f), sandCoat);
            AddFourLegs(root.transform, 0.26f, 0.64f, 0.92f, 0.18f, sandCoat);
        }
    }

    private void AddFourLegs(Transform parent, float xOff, float zOff, float height, float w, Color col)
    {
        float y = height * 0.5f;
        Vector3 s = new Vector3(w, height, w);
        AddBox(parent, "LegFL", new Vector3(-xOff, y, zOff), s, col);
        AddBox(parent, "LegFR", new Vector3(xOff, y, zOff), s, col);
        AddBox(parent, "LegBL", new Vector3(-xOff, y, -zOff), s, col);
        AddBox(parent, "LegBR", new Vector3(xOff, y, -zOff), s, col);
    }

    private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        Collider c = part.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = part.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
    }
}
