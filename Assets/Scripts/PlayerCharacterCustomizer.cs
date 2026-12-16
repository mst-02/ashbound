using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Full Articulated 15-Joint 3D Survivor Character Rig & Locomotion Animator (Part 2):
/// - Replaces the legacy root Capsule mesh on Player and builds a complete anatomical body
///   (Pelvis, Torso, Head, Left/Right UpperArm + Forearm/Hand, Left/Right Thigh + Shin/Boot).
/// - Supports customizable Hair Style, Hair Color, Eye Color, Skin Tone, and Outfit Color.
/// - Drives realistic animations for Idle Breathing, Walk, Sprint, Jump/Airborne, Landing Impact,
///   Crouch / Sit-Down & Stand-Up recovery, Combat Swing upper-body assist, and Menu Showcase.
/// </summary>
[DefaultExecutionOrder(-10)]
public class PlayerCharacterCustomizer : MonoBehaviour
{
    public const string PrefHairStyle = "Ashbound_Char_HairStyle";
    public const string PrefHairColor = "Ashbound_Char_HairColor";
    public const string PrefEyeColor = "Ashbound_Char_EyeColor";
    public const string PrefSkinTone = "Ashbound_Char_SkinTone";
    public const string PrefOutfitColor = "Ashbound_Char_OutfitColor";

    public static readonly string[] HairStyleNames =
    {
        "Side Part",
        "Swept Ranger",
        "Textured Crop",
        "High Ponytail",
        "Wavy Flow",
        "Bandana Wrap",
        "Winter Beanie"
    };

    public static readonly string[] EyeColorNames =
    {
        "Ember Gold",
        "Ocean Blue",
        "Emerald",
        "Obsidian",
        "Cryo Cyan"
    };

    public static readonly Color[] HairColors =
    {
        new Color(0.28f, 0.16f, 0.09f),
        new Color(0.11f, 0.11f, 0.13f),
        new Color(0.86f, 0.72f, 0.30f),
        new Color(0.68f, 0.24f, 0.12f),
        new Color(0.82f, 0.85f, 0.90f),
        new Color(0.20f, 0.56f, 0.72f)
    };

    public static readonly Color[] EyeColors =
    {
        new Color(0.92f, 0.60f, 0.14f),
        new Color(0.18f, 0.56f, 0.92f),
        new Color(0.20f, 0.76f, 0.38f),
        new Color(0.10f, 0.10f, 0.12f),
        new Color(0.26f, 0.88f, 1.00f)
    };

    public static readonly Color[] SkinTones =
    {
        new Color(0.95f, 0.80f, 0.68f),
        new Color(0.86f, 0.68f, 0.52f),
        new Color(0.72f, 0.50f, 0.35f),
        new Color(0.52f, 0.34f, 0.22f),
        new Color(0.36f, 0.23f, 0.15f)
    };

    public static readonly Color[] OutfitColors =
    {
        new Color(0.22f, 0.44f, 0.72f),
        new Color(0.76f, 0.22f, 0.20f),
        new Color(0.20f, 0.56f, 0.32f),
        new Color(0.84f, 0.58f, 0.18f),
        new Color(0.48f, 0.28f, 0.68f),
        new Color(0.26f, 0.30f, 0.35f)
    };

    [Header("Mode")]
    public bool isMenuPreview = false;
    [Tooltip("0 = Off, 1 = Kneel Inspect Chest/Ground Note, 2 = Lean Inspect Wall/Trail Sign")]
    public int previewInspectPose = 0;

    [Header("Current Appearance")]
    public int hairStyle;
    public int hairColorIdx;
    public int eyeColorIdx;
    public int skinToneIdx;
    public int outfitColorIdx;
    public int equippedMask;
    public bool hasCampfirePack;
    public string heldItemId = "";

    // Hierarchical Articulated Body Pivots
    private Transform visualRoot;
    private Transform pelvisPivot;
    private Transform torsoPivot;
    private Transform headPivot;
    private Transform armLPivot, forearmLPivot;
    private Transform armRPivot, forearmRPivot;
    private Transform thighLPivot, calfLPivot;
    private Transform thighRPivot, calfRPivot;

    private Transform faceHairSocket;
    private Transform armorTorsoSocket;
    private Transform backSocket;
    private Transform rightHandSocket;

    private readonly List<Renderer> allRigRenderers = new List<Renderer>();
    private Material skinMat;
    private Material outfitMat;
    private Material outfitTrimMat;
    private Material pantsMat;

    private PlayerMovement cachedMovement;
    private MouseLook cachedMouseLook;
    private Vector3 baseVisualPos = Vector3.zero;
    private Vector3 lastWorldPos;
    private float moveAnimSpeed;
    private float gaitPhase;
    private float crouchBlendAnim;
    private float landAbsorb;
    private bool wasGroundedAnim = true;
    private float consumeAnimTimer = 0f;
    private float attackAnimTimer = 0f;
    private float attackAnimDuration = 0.36f;
    private bool attackAnimIsChop = false;

    public void TriggerConsumePose(float duration = 0.85f)
    {
        consumeAnimTimer = Mathf.Max(consumeAnimTimer, duration);
    }

    public void TriggerAttackPose(bool isChop, float duration = 0.36f)
    {
        attackAnimIsChop = isChop;
        attackAnimDuration = Mathf.Max(0.18f, duration);
        attackAnimTimer = attackAnimDuration;
    }

    private int lastAppliedHash = int.MinValue;
    private string lastHeldItem = null;
    private bool isLocalFirstPerson;
    private bool lastShowThirdPersonBody = false;
    private bool lastPackOnGround = false;
    private int lastReadingPropMode = 0;

    private void Awake()
    {
        LoadLocalPreferences();
    }

    private void Start()
    {
        cachedMovement = GetComponent<PlayerMovement>();
        cachedMouseLook = GetComponentInChildren<MouseLook>(true);
        isLocalFirstPerson = !isMenuPreview && NetworkGameBridge.IsLocalOwner(gameObject)
            && GetComponentInChildren<Camera>(true) != null;

        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null)
        {
            baseVisualPos = new Vector3(0f, cc.center.y - cc.height * 0.5f, 0f);
        }

        lastWorldPos = transform.position;
        BuildOrRefreshVisuals(forceRebuild: true);
    }

    private void Update()
    {
        AnimateFullBodyLocomotion();

        if (isMenuPreview) return;

        if (NetworkGameBridge.IsLocalOwner(gameObject))
        {
            int newMask = ComputeLocalEquipmentMask();
            bool hasPack = PlayerStats.LocalPlayer != null && PlayerStats.LocalPlayer.hasPackedCampfireState;
            ItemData held = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
            string newHeld = held != null ? (held.itemId ?? "") : "";

            bool showBodyNow = PlayerMovement.IsThirdPersonActive;
            bool packOnGround = DiegeticBackpackController.IsOpen;
            int readingModeNow = DiegeticBookController.IsOpen ? 1 : ((WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) ? 2 : 0);
            if (newMask != equippedMask || hasPack != hasCampfirePack || newHeld != heldItemId || showBodyNow != lastShowThirdPersonBody || packOnGround != lastPackOnGround || readingModeNow != lastReadingPropMode)
            {
                lastShowThirdPersonBody = showBodyNow;
                lastPackOnGround = packOnGround;
                lastReadingPropMode = readingModeNow;
                equippedMask = newMask;
                hasCampfirePack = hasPack;
                heldItemId = newHeld;
                BuildOrRefreshVisuals(forceRebuild: true);
            }
        }
    }

    public void LoadLocalPreferences()
    {
        hairStyle = Mathf.Clamp(PlayerPrefs.GetInt(PrefHairStyle, 0), 0, HairStyleNames.Length - 1);
        hairColorIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefHairColor, 0), 0, HairColors.Length - 1);
        eyeColorIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefEyeColor, 0), 0, EyeColors.Length - 1);
        skinToneIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefSkinTone, 1), 0, SkinTones.Length - 1);
        outfitColorIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefOutfitColor, 0), 0, OutfitColors.Length - 1);
    }

    public static void SaveLocalPreferences(int hair, int hairCol, int eyeCol, int skin, int outfit)
    {
        PlayerPrefs.SetInt(PrefHairStyle, Mathf.Clamp(hair, 0, HairStyleNames.Length - 1));
        PlayerPrefs.SetInt(PrefHairColor, Mathf.Clamp(hairCol, 0, HairColors.Length - 1));
        PlayerPrefs.SetInt(PrefEyeColor, Mathf.Clamp(eyeCol, 0, EyeColors.Length - 1));
        PlayerPrefs.SetInt(PrefSkinTone, Mathf.Clamp(skin, 0, SkinTones.Length - 1));
        PlayerPrefs.SetInt(PrefOutfitColor, Mathf.Clamp(outfit, 0, OutfitColors.Length - 1));
        PlayerPrefs.Save();
    }

    public int PackNetworkAppearance()
    {
        return (hairStyle & 0xF)
             | ((hairColorIdx & 0xF) << 4)
             | ((eyeColorIdx & 0xF) << 8)
             | ((skinToneIdx & 0xF) << 12)
             | ((outfitColorIdx & 0xF) << 16)
             | ((equippedMask & 0x1F) << 20)
             | (hasCampfirePack ? (1 << 25) : 0);
    }

    public void ApplyNetworkAppearance(int packed, string remoteHeldId)
    {
        hairStyle = Mathf.Clamp(packed & 0xF, 0, HairStyleNames.Length - 1);
        hairColorIdx = Mathf.Clamp((packed >> 4) & 0xF, 0, HairColors.Length - 1);
        eyeColorIdx = Mathf.Clamp((packed >> 8) & 0xF, 0, EyeColors.Length - 1);
        skinToneIdx = Mathf.Clamp((packed >> 12) & 0xF, 0, SkinTones.Length - 1);
        outfitColorIdx = Mathf.Clamp((packed >> 16) & 0xF, 0, OutfitColors.Length - 1);
        equippedMask = (packed >> 20) & 0x1F;
        hasCampfirePack = ((packed >> 25) & 1) == 1;
        heldItemId = remoteHeldId ?? "";
        BuildOrRefreshVisuals(forceRebuild: false);
    }

    public void RefreshFromPlayerPrefs()
    {
        LoadLocalPreferences();
        BuildOrRefreshVisuals(forceRebuild: true);
    }

    private int ComputeLocalEquipmentMask()
    {
        if (Inventory.Instance == null) return 0;
        int mask = 0;
        string headId = Inventory.Instance.equippedHead != null ? (Inventory.Instance.equippedHead.itemId ?? "").ToLowerInvariant() : "";
        string chestId = Inventory.Instance.equippedChest != null ? (Inventory.Instance.equippedChest.itemId ?? "").ToLowerInvariant() : "";

        if (headId == "bone_helmet") mask |= 1 << 0;
        else if (headId == "iron_helmet") mask |= 1 << 1;

        if (chestId == "leather_chest") mask |= 1 << 2;
        else if (chestId == "iron_chest") mask |= 1 << 3;
        else if (chestId == "fur_cloak") mask |= 1 << 4;
        return mask;
    }

    public void BuildOrRefreshVisuals(bool forceRebuild)
    {
        EnsureFullBodyRig();

        int currentHash = PackNetworkAppearance();
        if (!forceRebuild && currentHash == lastAppliedHash && heldItemId == lastHeldItem) return;
        lastAppliedHash = currentHash;
        lastHeldItem = heldItemId;

        ApplyBodyMaterials();
        RebuildFaceAndHair();
        RebuildArmorAndCampfirePack();
        RebuildTeammateHeldItem();
        ApplyFirstPersonVisibilityMask();
    }

    private void AnimateFullBodyLocomotion()
    {
        if (pelvisPivot == null || torsoPivot == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0.0001f) return;

        if (isMenuPreview)
        {
            if (previewInspectPose > 0)
            {
                ApplyInspectingPose(Time.time, lowTarget: previewInspectPose == 1);
                return;
            }
            float t = Time.time;
            float breath = Mathf.Sin(t * 2.1f);
            pelvisPivot.localPosition = new Vector3(0f, 0.88f + breath * 0.008f, 0f);
            pelvisPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.55f) * 10f, 0f);
            torsoPivot.localRotation = Quaternion.Euler(breath * 1.4f, Mathf.Sin(t * 0.45f) * 5f, 0f);
            headPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f, Mathf.Sin(t * 0.7f) * 9f, 0f);

            // Natural heroic relaxed stance (arms dropped cleanly at sides, slight elbow flex)
            armLPivot.localRotation = Quaternion.Euler(4f, 0f, 7f + breath * 1.2f);
            forearmLPivot.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            bool hasWeapon = !string.IsNullOrEmpty(heldItemId);
            armRPivot.localRotation = Quaternion.Euler(hasWeapon ? -12f : 6f, 0f, -6f - breath * 1.2f);
            forearmRPivot.localRotation = Quaternion.Euler(hasWeapon ? -24f : -20f, 0f, 0f);

            thighLPivot.localRotation = Quaternion.Euler(-3f, 0f, 2f);
            calfLPivot.localRotation = Quaternion.Euler(6f, 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(4f, 0f, -2f);
            calfRPivot.localRotation = Quaternion.Euler(4f, 0f, 0f);
            return;
        }

        // Inspecting / Peering Animation (Kneeling over chest/ground notes OR leaning forward intently at standing signs)
        bool isInspecting = previewInspectPose > 0 ||
            (DiegeticStoryBoardReader.IsOpen && (cachedMovement != null || NetworkGameBridge.IsLocalOwner(gameObject)));
        if (isInspecting)
        {
            bool lowTarget = previewInspectPose == 1;
            Transform zt = DiegeticStoryBoardReader.ActiveZoomTargetTransform;
            if (previewInspectPose == 0 && zt != null)
                lowTarget = zt.position.y < transform.position.y + 0.95f;
            ApplyInspectingPose(Time.time, lowTarget);
            return;
        }

        // Ground-Unrolled Backpack Crafting Kneel Pose (Green Hell / Sons of the Forest style)
        bool isCraftingBackpack = DiegeticBackpackController.IsOpen && (cachedMovement != null || NetworkGameBridge.IsLocalOwner(gameObject));
        if (isCraftingBackpack)
        {
            ApplyBackpackCraftingPose(Time.time);
            return;
        }

        // Mounted Riding Saddle Pose (legs straddling outside horse flanks, hands holding reins, NO ground walking!)
        bool isMounted = PlayerMovement.ActiveMount != null && (cachedMovement != null || NetworkGameBridge.IsLocalOwner(gameObject));
        if (isMounted)
        {
            MountAI mnt = PlayerMovement.ActiveMount;
            float mountSpd = mnt != null ? mnt.CurrentMountSpeed : 0f;
            float freq = Mathf.Clamp(mountSpd * (mountSpd > 5.0f ? 2.15f : 1.75f), 3.6f, 16f);
            float strideBounce = mountSpd > 0.25f ? Mathf.Sin(Time.time * freq) * 0.018f : Mathf.Sin(Time.time * 1.9f) * 0.006f;
            float rideLean = mountSpd > 7f ? 16f : (mountSpd > 0.25f ? 9f : 4f);

            pelvisPivot.localPosition = new Vector3(0f, 1.045f + strideBounce, -0.01f);
            pelvisPivot.localRotation = Quaternion.identity;
            if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;
            torsoPivot.localRotation = Quaternion.Euler(rideLean, 0f, 0f);
            float ridePitch = (cachedMouseLook != null && PlayerMovement.IsThirdPersonActive)
                ? Mathf.Clamp(cachedMouseLook.CurrentPitch * 0.40f, -22f, 22f) : 0f;
            headPivot.localRotation = Quaternion.Euler(-rideLean * 0.5f + ridePitch, 0f, 0f);

            // Straddle horse/camel saddle cleanly without floating or clipping ribs
            thighLPivot.localRotation = Quaternion.Euler(-45f, -12f, -30f);
            calfLPivot.localRotation = Quaternion.Euler(58f, 0f, -3f);
            thighRPivot.localRotation = Quaternion.Euler(-45f, 12f, 30f);
            calfRPivot.localRotation = Quaternion.Euler(58f, 0f, 3f);

            // Hands forward holding leather reins
            armLPivot.localRotation = Quaternion.Euler(-46f - rideLean * 0.3f, 8f, 10f);
            forearmLPivot.localRotation = Quaternion.Euler(-44f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-46f - rideLean * 0.3f, -8f, -10f);
            forearmRPivot.localRotation = Quaternion.Euler(-44f, 0f, 0f);
            return;
        }

        // Swimming Stroke Pose (when floating/swimming in ocean or elevated river water)
        bool isSwimming = WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming &&
                          (cachedMovement != null || NetworkGameBridge.IsLocalOwner(gameObject));
        if (isSwimming)
        {
            float sp = cachedMovement != null ? cachedMovement.HorizontalSpeed : 0f;
            bool moving = sp > 0.35f;
            float strokeT = Time.time * (moving ? 5.2f : 2.3f);
            float breastL = Mathf.Sin(strokeT);
            float breastR = Mathf.Sin(strokeT + (moving ? 0.25f : Mathf.PI));
            float torsoPitch = moving ? 44f : 16f;

            pelvisPivot.localPosition = new Vector3(0f, 0.86f + Mathf.Sin(strokeT * 2f) * 0.03f, 0f);
            pelvisPivot.localRotation = Quaternion.Euler(torsoPitch * 0.45f, 0f, 0f);
            torsoPivot.localRotation = Quaternion.Euler(torsoPitch, 0f, 0f);
            headPivot.localRotation = Quaternion.Euler(-torsoPitch * 0.85f, 0f, 0f);

            // Breaststroke arm sweeps (open wide & pull back smoothly)
            armLPivot.localRotation = Quaternion.Euler(-58f + breastL * 26f, -34f - Mathf.Cos(strokeT) * 28f, 18f);
            forearmLPivot.localRotation = Quaternion.Euler(-42f + breastL * 18f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-58f + breastR * 26f, 34f + Mathf.Cos(strokeT) * 28f, -18f);
            forearmRPivot.localRotation = Quaternion.Euler(-42f + breastR * 18f, 0f, 0f);

            // Alternating flutter kick
            float kick = Mathf.Sin(strokeT * 1.8f) * (moving ? 30f : 12f);
            thighLPivot.localRotation = Quaternion.Euler(14f + kick, 0f, 3f);
            calfLPivot.localRotation = Quaternion.Euler(26f + Mathf.Max(0f, -kick), 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(14f - kick, 0f, -3f);
            calfRPivot.localRotation = Quaternion.Euler(26f + Mathf.Max(0f, kick), 0f, 0f);
            return;
        }

        // Reading Book [B] or Map [M] Two-Handed Hold Pose
        bool isReadingHold = (DiegeticBookController.IsOpen || (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen)) &&
                             (cachedMovement != null || NetworkGameBridge.IsLocalOwner(gameObject));
        if (isReadingHold)
        {
            pelvisPivot.localPosition = new Vector3(0f, 0.88f, 0f);
            pelvisPivot.localRotation = Quaternion.identity;
            torsoPivot.localRotation = Quaternion.Euler(4f, 0f, 0f);
            headPivot.localRotation = Quaternion.Euler(16f, 0f, 0f);
            thighLPivot.localRotation = Quaternion.Euler(0f, 0f, 2f);
            calfLPivot.localRotation = Quaternion.Euler(4f, 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(0f, 0f, -2f);
            calfRPivot.localRotation = Quaternion.Euler(4f, 0f, 0f);

            armLPivot.localRotation = Quaternion.Euler(-56f, 24f, 8f);
            forearmLPivot.localRotation = Quaternion.Euler(-54f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-56f, -24f, -8f);
            forearmRPivot.localRotation = Quaternion.Euler(-54f, 0f, 0f);
            return;
        }

        // Gather live physics state from PlayerMovement or velocity delta for remote players
        float speed;
        bool grounded = true;
        bool crouching = false;
        float targetCrouch = 0f;
        float vertVel = 0f;

        if (cachedMovement != null)
        {
            speed = cachedMovement.HorizontalSpeed;
            grounded = cachedMovement.IsGrounded;
            crouching = cachedMovement.IsCrouching || cachedMovement.IsDiegeticKneeling;
            targetCrouch = cachedMovement.CrouchBlend;
            vertVel = cachedMovement.VerticalVelocity;
        }
        else
        {
            Vector3 delta = transform.position - lastWorldPos;
            delta.y = 0f;
            moveAnimSpeed = Mathf.Lerp(moveAnimSpeed, delta.magnitude / dt, dt * 10f);
            speed = moveAnimSpeed;
        }
        lastWorldPos = transform.position;

        if (!wasGroundedAnim && grounded && vertVel < -4f)
            landAbsorb = Mathf.Clamp(-vertVel * 0.025f, 0.06f, 0.22f);
        wasGroundedAnim = grounded;
        landAbsorb = Mathf.MoveTowards(landAbsorb, 0f, dt * 1.4f);

        crouchBlendAnim = Mathf.Lerp(crouchBlendAnim, targetCrouch, dt * 12f);

        // Smooth continuous diagonal upper/lower-body facing in 3rd Person without abrupt snapping
        if (visualRoot != null)
        {
            float targetYaw = 0f;
            if (PlayerMovement.IsThirdPersonActive && cachedMovement != null && speed > 0.35f && attackAnimTimer <= 0f)
            {
                Vector2 mv = AshboundInput.GetMoveVector();
                if (mv.sqrMagnitude > 0.02f)
                {
                    float fwdMag = Mathf.Max(0.55f, Mathf.Abs(mv.y));
                    float diag = Mathf.Atan2(mv.x, fwdMag) * Mathf.Rad2Deg;
                    targetYaw = Mathf.Clamp(mv.y >= -0.1f ? diag * 0.72f : -diag * 0.55f, -28f, 28f);
                }
            }
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(0f, targetYaw, 0f), dt * 12f);
        }

        // Compute gait phase synced directly with PlayerMovement stride & footsteps
        if (cachedMovement != null)
        {
            speed = PlayerMovement.IsGameplayInputBlocked ? 0f : speed;
            gaitPhase = cachedMovement.GaitPhase;
        }
        else if (speed > 0.2f && grounded)
        {
            float strideRate = Mathf.Clamp(speed * 1.48f, 0f, 11.2f);
            gaitPhase += dt * strideRate;
        }
        float moveWeight = Mathf.Clamp01((speed - 0.15f) / 5.0f);

        float swing = Mathf.Sin(gaitPhase) * (30f * moveWeight + (speed > 5.8f ? 10f : 0f));
        float swingCos = Mathf.Cos(gaitPhase);

        // Pelvis height & bounce (smooth settle into idle when stopping)
        float runBounce = grounded && speed > 0.25f ? Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.042f * moveWeight : Mathf.Sin(Time.time * 2.0f) * 0.008f;
        float pelvisY = 0.88f - (0.47f * crouchBlendAnim) - landAbsorb + runBounce;
        pelvisPivot.localPosition = new Vector3(0f, pelvisY, -0.05f * crouchBlendAnim);
        pelvisPivot.localRotation = Quaternion.Euler(0f, swing * 0.10f, 0f);

        // Spine leans forward smoothly during run, crouch/sit, or melee combat swing
        float forwardLean = (moveWeight * (speed > 5.5f ? 12f : 5f)) + (22f * crouchBlendAnim) + (landAbsorb * 40f);
        float torsoYaw = -swing * 0.12f;
        if (attackAnimTimer > 0f)
        {
            attackAnimTimer = Mathf.Max(0f, attackAnimTimer - dt);
            float p = 1f - (attackAnimTimer / Mathf.Max(0.01f, attackAnimDuration));
            if (p < 0.30f)
            {
                float w = Mathf.SmoothStep(0f, 1f, p / 0.30f);
                forwardLean -= w * 8f;
                torsoYaw += w * 14f;
            }
            else
            {
                float s = Mathf.Sin(Mathf.Clamp01((p - 0.30f) / 0.70f) * Mathf.PI);
                forwardLean += s * 16f;
                torsoYaw -= s * (attackAnimIsChop ? 14f : 24f);
            }
        }
        torsoPivot.localRotation = Quaternion.Euler(forwardLean, torsoYaw, 0f);
        float headPitch = (cachedMouseLook != null && PlayerMovement.IsThirdPersonActive)
            ? Mathf.Clamp(cachedMouseLook.CurrentPitch * 0.42f, -22f, 22f)
            : 0f;
        headPivot.localRotation = Quaternion.Euler(-forwardLean * 0.55f + headPitch, 0f, 0f);

        if (!grounded)
        {
            // Airborne Jump Pose: knees tucked, arms lifted for balance
            thighLPivot.localRotation = Quaternion.Euler(-42f, 0f, 3f);
            calfLPivot.localRotation = Quaternion.Euler(72f, 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(-22f, 0f, -3f);
            calfRPivot.localRotation = Quaternion.Euler(48f, 0f, 0f);

            armLPivot.localRotation = Quaternion.Euler(-38f, 0f, 18f);
            forearmLPivot.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-28f, 0f, -18f);
            forearmRPivot.localRotation = Quaternion.Euler(-40f, 0f, 0f);
        }
        else
        {
            // Grounded Blend between Upright Walk/Run and Seated Crouch-Walk
            float crouchHip = -80f * crouchBlendAnim;
            float crouchKnee = 124f * crouchBlendAnim;
            float landHip = -landAbsorb * 110f;
            float landKnee = landAbsorb * 190f;

            // Left Leg
            float thighLAng = swing * (1f - 0.35f * crouchBlendAnim) + crouchHip + landHip;
            float calfLBend = Mathf.Max(0f, -swingCos) * 42f * moveWeight + crouchKnee + landKnee + 4f;
            thighLPivot.localRotation = Quaternion.Slerp(thighLPivot.localRotation, Quaternion.Euler(thighLAng, 0f, 2f), dt * 18f);
            calfLPivot.localRotation = Quaternion.Slerp(calfLPivot.localRotation, Quaternion.Euler(calfLBend, 0f, 0f), dt * 18f);

            // Right Leg
            float thighRAng = -swing * (1f - 0.35f * crouchBlendAnim) + crouchHip + landHip;
            float calfRBend = Mathf.Max(0f, swingCos) * 42f * moveWeight + crouchKnee + landKnee + 4f;
            thighRPivot.localRotation = Quaternion.Slerp(thighRPivot.localRotation, Quaternion.Euler(thighRAng, 0f, -2f), dt * 18f);
            calfRPivot.localRotation = Quaternion.Slerp(calfRPivot.localRotation, Quaternion.Euler(calfRBend, 0f, 0f), dt * 18f);

            // Left & Right Arms (natural balanced shoulder swing, smooth settle at idle)
            float armReach = crouching ? -20f : 0f;
            armLPivot.localRotation = Quaternion.Slerp(armLPivot.localRotation, Quaternion.Euler(-swing * 0.72f + armReach, 0f, 6f), dt * 18f);
            forearmLPivot.localRotation = Quaternion.Slerp(forearmLPivot.localRotation, Quaternion.Euler(-14f - 24f * moveWeight, 0f, 0f), dt * 18f);
            armRPivot.localRotation = Quaternion.Slerp(armRPivot.localRotation, Quaternion.Euler(swing * 0.72f + armReach, 0f, -6f), dt * 18f);
            forearmRPivot.localRotation = Quaternion.Slerp(forearmRPivot.localRotation, Quaternion.Euler(-16f - 24f * moveWeight, 0f, 0f), dt * 18f);
        }

        // Right-arm action overrides apply cleanly whether grounded, walking, crouching, or jumping
        if (attackAnimTimer > 0f)
        {
            float p = 1f - (attackAnimTimer / Mathf.Max(0.01f, attackAnimDuration));
            if (p < 0.30f)
            {
                float w = Mathf.SmoothStep(0f, 1f, p / 0.30f);
                armRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-12f, -122f, w), attackAnimIsChop ? -8f * w : 24f * w, -12f * w);
                forearmRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-22f, -48f, w), 0f, 0f);
            }
            else if (p < 0.72f)
            {
                float s = Mathf.SmoothStep(0f, 1f, (p - 0.30f) / 0.42f);
                if (attackAnimIsChop)
                {
                    armRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-122f, 18f, s), Mathf.Lerp(-8f, -4f, s), Mathf.Lerp(-12f, -6f, s));
                    forearmRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-48f, -14f, s), 0f, 0f);
                }
                else
                {
                    armRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-110f, -24f, s), Mathf.Lerp(26f, -38f, s), Mathf.Lerp(-18f, 12f, s));
                    forearmRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-42f, -18f, s), 0f, 0f);
                }
            }
            else
            {
                float r = Mathf.SmoothStep(0f, 1f, (p - 0.72f) / 0.28f);
                float endPitch = attackAnimIsChop ? 18f : -24f;
                armRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(endPitch, -8f, r), Mathf.Lerp(attackAnimIsChop ? -4f : -38f, 0f, r), -6f);
                forearmRPivot.localRotation = Quaternion.Euler(Mathf.Lerp(-16f, -22f, r), 0f, 0f);
            }
        }
        else if (consumeAnimTimer > 0f)
        {
            consumeAnimTimer = Mathf.Max(0f, consumeAnimTimer - dt);
            float wave = Mathf.Sin(consumeAnimTimer * 15f) * 8f;
            armRPivot.localRotation = Quaternion.Euler(-94f + wave, 18f, 12f);
            forearmRPivot.localRotation = Quaternion.Euler(-98f - wave, 0f, 0f);
            headPivot.localRotation = Quaternion.Euler(12f + Mathf.Abs(wave) * 0.45f, 0f, 0f);
        }
    }

    public void ApplyInspectingPose(float t, bool lowTarget)
    {
        if (pelvisPivot == null || torsoPivot == null) return;
        float scanYaw = Mathf.Sin(t * 1.15f) * 5.5f;
        float scanPitch = Mathf.Sin(t * 1.90f) * 2.2f;

        if (lowTarget)
        {
            // Kneeling single-knee crouch leaning intently over chest / low note
            pelvisPivot.localPosition = new Vector3(0f, 0.50f, 0.04f);
            pelvisPivot.localRotation = Quaternion.Euler(0f, -6f, 0f);
            torsoPivot.localRotation = Quaternion.Euler(28f, 4f, 0f);
            headPivot.localRotation = Quaternion.Euler(14f + scanPitch, scanYaw, 0f);

            thighLPivot.localRotation = Quaternion.Euler(-62f, 0f, 5f);
            calfLPivot.localRotation = Quaternion.Euler(84f, 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(22f, 0f, -5f);
            calfRPivot.localRotation = Quaternion.Euler(96f, 0f, 0f);

            armLPivot.localRotation = Quaternion.Euler(-40f, 16f, 10f);
            forearmLPivot.localRotation = Quaternion.Euler(-52f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-56f, -14f, -8f);
            forearmRPivot.localRotation = Quaternion.Euler(-62f, 0f, 0f);
        }
        else
        {
            // Standing forward peer intently reading trail / cavern wall signboard
            pelvisPivot.localPosition = new Vector3(0f, 0.85f, 0.04f);
            pelvisPivot.localRotation = Quaternion.Euler(0f, 4f, 0f);
            torsoPivot.localRotation = Quaternion.Euler(18f, -3f, 0f);
            headPivot.localRotation = Quaternion.Euler(-8f + scanPitch, scanYaw, 0f);

            thighLPivot.localRotation = Quaternion.Euler(-12f, 0f, 3f);
            calfLPivot.localRotation = Quaternion.Euler(14f, 0f, 0f);
            thighRPivot.localRotation = Quaternion.Euler(14f, 0f, -3f);
            calfRPivot.localRotation = Quaternion.Euler(10f, 0f, 0f);

            armLPivot.localRotation = Quaternion.Euler(-30f, 10f, 10f);
            forearmLPivot.localRotation = Quaternion.Euler(-58f, 0f, 0f);
            armRPivot.localRotation = Quaternion.Euler(-62f, -14f, -8f);
            forearmRPivot.localRotation = Quaternion.Euler(-74f, 0f, 0f);
        }
    }

    public void ApplyBackpackCraftingPose(float t)
    {
        if (pelvisPivot == null || torsoPivot == null) return;
        float sortWave = Mathf.Sin(t * 2.6f);
        float rightWork = Mathf.Sin(t * 3.8f) * 6.5f;

        // Grounded kneeling pose leaning down over open backpack tarp & CraftWorkMat
        pelvisPivot.localPosition = new Vector3(0f, 0.48f, -0.02f);
        pelvisPivot.localRotation = Quaternion.Euler(0f, -4f, 0f);
        torsoPivot.localRotation = Quaternion.Euler(32f, 5f, 0f);
        headPivot.localRotation = Quaternion.Euler(22f + Mathf.Sin(t * 1.4f) * 2.5f, sortWave * 6f, 0f);

        thighLPivot.localRotation = Quaternion.Euler(-64f, 0f, 6f);
        calfLPivot.localRotation = Quaternion.Euler(88f, 0f, 0f);
        thighRPivot.localRotation = Quaternion.Euler(20f, 0f, -6f);
        calfRPivot.localRotation = Quaternion.Euler(98f, 0f, 0f);

        armLPivot.localRotation = Quaternion.Euler(-52f + sortWave * 3.5f, 14f, 12f);
        forearmLPivot.localRotation = Quaternion.Euler(-48f - sortWave * 4.5f, 0f, 0f);
        armRPivot.localRotation = Quaternion.Euler(-58f + rightWork, -18f - sortWave * 5f, -10f);
        forearmRPivot.localRotation = Quaternion.Euler(-54f - rightWork * 0.8f, 0f, 0f);
    }

    private void EnsureFullBodyRig()
    {
        // Hide the legacy bare Capsule mesh on the root Player GameObject!
        MeshRenderer rootMr = GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;

        if (visualRoot == null)
        {
            Transform existing = transform.Find("PlayerCharacter_VisualRoot");
            if (existing != null)
            {
                // Clean up old single-mesh rig if upgrading cleanly
                if (existing.Find("PelvisPivot") == null)
                {
                    Destroy(existing.gameObject);
                    existing = null;
                }
            }

            if (existing != null)
            {
                visualRoot = existing;
            }
            else
            {
                GameObject vr = new GameObject("PlayerCharacter_VisualRoot");
                vr.transform.SetParent(transform, false);
                visualRoot = vr.transform;
            }
        }

        visualRoot.localPosition = baseVisualPos;
        visualRoot.localRotation = Quaternion.identity;
        visualRoot.localScale = Vector3.one;

        if (pelvisPivot == null)
        {
            allRigRenderers.Clear();

            pelvisPivot = CreateJoint("PelvisPivot", visualRoot, new Vector3(0f, 0.88f, 0f));
            AttachHeroPart("Hero_Pelvis_3D", pelvisPivot, new Vector3(0.32f, 0.22f, 0.24f), PrimitiveType.Cube);

            torsoPivot = CreateJoint("TorsoPivot", pelvisPivot, new Vector3(0f, 0.11f, 0f));
            AttachHeroPart("Hero_Torso_3D", torsoPivot, new Vector3(0.38f, 0.50f, 0.24f), PrimitiveType.Capsule);

            headPivot = CreateJoint("HeadPivot", torsoPivot, new Vector3(0f, 0.50f, 0f));
            AttachHeroPart("Hero_Head_3D", headPivot, new Vector3(0.24f, 0.26f, 0.24f), PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f));

            // Arms (Pivot at shoulder joint nestled seamlessly into deltoid cap)
            armLPivot = CreateJoint("ArmLPivot", torsoPivot, new Vector3(-0.205f, 0.42f, 0f));
            AttachHeroPart("Hero_UpperArm_3D", armLPivot, new Vector3(0.11f, 0.28f, 0.11f), PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f));
            forearmLPivot = CreateJoint("ForearmLPivot", armLPivot, new Vector3(0f, -0.27f, 0f));
            AttachHeroPart("Hero_ForearmHand_3D", forearmLPivot, new Vector3(0.09f, 0.28f, 0.09f), PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f));

            armRPivot = CreateJoint("ArmRPivot", torsoPivot, new Vector3(0.205f, 0.42f, 0f));
            AttachHeroPart("Hero_UpperArm_3D", armRPivot, new Vector3(0.11f, 0.28f, 0.11f), PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f));
            forearmRPivot = CreateJoint("ForearmRPivot", armRPivot, new Vector3(0f, -0.27f, 0f));
            AttachHeroPart("Hero_ForearmHand_3D", forearmRPivot, new Vector3(0.09f, 0.28f, 0.09f), PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f));

            // Legs (Thigh at hip -> Shin + Boot at knee -> soles land cleanly at Y=0)
            thighLPivot = CreateJoint("ThighLPivot", pelvisPivot, new Vector3(-0.105f, -0.04f, 0f));
            AttachHeroPart("Hero_Thigh_3D", thighLPivot, new Vector3(0.15f, 0.40f, 0.15f), PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f));
            calfLPivot = CreateJoint("CalfLPivot", thighLPivot, new Vector3(0f, -0.40f, 0f));
            AttachHeroPart("Hero_ShinBoot_3D", calfLPivot, new Vector3(0.13f, 0.42f, 0.14f), PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f));

            thighRPivot = CreateJoint("ThighRPivot", pelvisPivot, new Vector3(0.105f, -0.04f, 0f));
            AttachHeroPart("Hero_Thigh_3D", thighRPivot, new Vector3(0.15f, 0.40f, 0.15f), PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f));
            calfRPivot = CreateJoint("CalfRPivot", thighRPivot, new Vector3(0f, -0.40f, 0f));
            AttachHeroPart("Hero_ShinBoot_3D", calfRPivot, new Vector3(0.13f, 0.42f, 0.14f), PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f));

            // Sockets attached cleanly to animated joints!
            faceHairSocket = CreateJoint("Socket_Head", headPivot, new Vector3(0f, 0.155f, 0.0f));
            armorTorsoSocket = CreateJoint("Socket_Torso", torsoPivot, new Vector3(0f, 0.26f, 0f));
            backSocket = CreateJoint("Socket_Back", torsoPivot, new Vector3(0f, 0.26f, -0.17f));
            rightHandSocket = CreateJoint("Socket_RightHand", forearmRPivot, new Vector3(0f, -0.29f, 0.03f));
        }
    }

    private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            existing.localPosition = localPos;
            return existing;
        }
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private void AttachHeroPart(string prefabKey, Transform parentJoint, Vector3 fallbackScale, PrimitiveType fallbackPrim, Vector3 fallbackPos = default)
    {
        GameObject pref = AshboundAssetRegistry.GetPrefab(prefabKey);
        GameObject part;
        if (pref != null)
        {
            part = Instantiate(pref, parentJoint);
            part.name = prefabKey;
            part.transform.localPosition = Vector3.zero;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = Vector3.one;
        }
        else
        {
            part = GameObject.CreatePrimitive(fallbackPrim);
            part.name = prefabKey + "_Fallback";
            part.transform.SetParent(parentJoint, false);
            part.transform.localPosition = fallbackPos;
            part.transform.localScale = fallbackScale;
        }

        foreach (Collider c in part.GetComponentsInChildren<Collider>(true))
            Destroy(c);
        foreach (Renderer r in part.GetComponentsInChildren<Renderer>(true))
            if (r != null) allRigRenderers.Add(r);
    }

    private void ApplyBodyMaterials()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (skinMat == null) skinMat = new Material(s) { name = "Hero_SkinTone" };
        if (outfitMat == null) outfitMat = new Material(s) { name = "Hero_OutfitCloth" };
        if (outfitTrimMat == null) outfitTrimMat = new Material(s) { name = "Hero_OutfitTrim" };
        if (pantsMat == null) pantsMat = new Material(s) { name = "Hero_PantsFabric" };

        Color skin = SkinTones[skinToneIdx];
        Color outfit = OutfitColors[outfitColorIdx];
        if (PlayerStats.LocalPlayer != null && NetworkGameBridge.IsLocalOwner(gameObject) && PlayerStats.LocalPlayer.hasArmorTint)
            outfit = Color.Lerp(outfit, PlayerStats.LocalPlayer.equippedArmorTint, 0.55f);

        SetMatColor(skinMat, skin, 0.30f);
        SetMatColor(outfitMat, outfit, 0.22f);
        SetMatColor(outfitTrimMat, Color.Lerp(outfit, Color.black, 0.28f), 0.25f);
        SetMatColor(pantsMat, Color.Lerp(new Color(0.22f, 0.24f, 0.27f), outfit, 0.14f), 0.18f);

        foreach (Renderer r in allRigRenderers)
        {
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                string mName = mats[i].name;
                if (mName.Contains("SkinTone")) { mats[i] = skinMat; changed = true; }
                else if (mName.Contains("OutfitTrim")) { mats[i] = outfitTrimMat; changed = true; }
                else if (mName.Contains("OutfitCloth")) { mats[i] = outfitMat; changed = true; }
                else if (mName.Contains("PantsFabric")) { mats[i] = pantsMat; changed = true; }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    private static void SetMatColor(Material m, Color c, float smooth)
    {
        m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
    }

    private void RebuildFaceAndHair()
    {
        if (faceHairSocket == null) return;
        ClearChildren(faceHairSocket);

        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material hairMat = new Material(s) { color = HairColors[hairColorIdx] };
        hairMat.SetFloat("_Smoothness", 0.14f);
        Material eyeWhiteMat = new Material(s) { color = new Color(0.95f, 0.95f, 0.95f) };
        Material irisMat = new Material(s) { color = EyeColors[eyeColorIdx] };
        Material pupilMat = new Material(s) { color = new Color(0.05f, 0.05f, 0.07f) };
        Material lidMat = new Material(s) { color = Color.Lerp(SkinTones[skinToneIdx], Color.black, 0.18f) };
        Material mouthMat = new Material(s) { color = Color.Lerp(SkinTones[skinToneIdx], new Color(0.45f, 0.20f, 0.18f), 0.45f) };

        // Balanced expressive eyes with subtle eyelids, clean brows & calm mouth expression (NO tattoos!)
        CreatePrim(faceHairSocket, "EyeWhiteL", PrimitiveType.Sphere, new Vector3(-0.042f, 0.012f, 0.109f), new Vector3(0.036f, 0.026f, 0.018f), eyeWhiteMat);
        CreatePrim(faceHairSocket, "EyeWhiteR", PrimitiveType.Sphere, new Vector3(0.042f, 0.012f, 0.109f), new Vector3(0.036f, 0.026f, 0.018f), eyeWhiteMat);
        CreatePrim(faceHairSocket, "IrisL", PrimitiveType.Sphere, new Vector3(-0.042f, 0.012f, 0.115f), new Vector3(0.021f, 0.021f, 0.012f), irisMat);
        CreatePrim(faceHairSocket, "IrisR", PrimitiveType.Sphere, new Vector3(0.042f, 0.012f, 0.115f), new Vector3(0.021f, 0.021f, 0.012f), irisMat);
        CreatePrim(faceHairSocket, "PupilL", PrimitiveType.Sphere, new Vector3(-0.042f, 0.012f, 0.119f), new Vector3(0.010f, 0.010f, 0.008f), pupilMat);
        CreatePrim(faceHairSocket, "PupilR", PrimitiveType.Sphere, new Vector3(0.042f, 0.012f, 0.119f), new Vector3(0.010f, 0.010f, 0.008f), pupilMat);

        var lidL = CreatePrim(faceHairSocket, "EyelidL", PrimitiveType.Sphere, new Vector3(-0.042f, 0.022f, 0.112f), new Vector3(0.038f, 0.013f, 0.018f), lidMat);
        var lidR = CreatePrim(faceHairSocket, "EyelidR", PrimitiveType.Sphere, new Vector3(0.042f, 0.022f, 0.112f), new Vector3(0.038f, 0.013f, 0.018f), lidMat);
        lidL.transform.localRotation = Quaternion.Euler(-8f, 0f, -4f);
        lidR.transform.localRotation = Quaternion.Euler(-8f, 0f, 4f);

        var browL = CreatePrim(faceHairSocket, "BrowL", PrimitiveType.Capsule, new Vector3(-0.042f, 0.038f, 0.113f), new Vector3(0.011f, 0.022f, 0.012f), hairMat);
        var browR = CreatePrim(faceHairSocket, "BrowR", PrimitiveType.Capsule, new Vector3(0.042f, 0.038f, 0.113f), new Vector3(0.011f, 0.022f, 0.012f), hairMat);
        browL.transform.localRotation = Quaternion.Euler(0f, 0f, 84f);
        browR.transform.localRotation = Quaternion.Euler(0f, 0f, -84f);

        var mouth = CreatePrim(faceHairSocket, "Mouth", PrimitiveType.Capsule, new Vector3(0f, -0.048f, 0.106f), new Vector3(0.009f, 0.022f, 0.012f), mouthMat);
        mouth.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        // Sleek sculpted multi-lock hairstyles hugging cranium cleanly (no chunky visor domes!)
        switch (hairStyle)
        {
            case 0: // Side Part (full scalp crown coverage + flat swept forehead wave, zero bald gaps!)
                CreatePrim(faceHairSocket, "HairCrown", PrimitiveType.Sphere, new Vector3(0f, 0.068f, -0.010f), new Vector3(0.246f, 0.192f, 0.252f), hairMat);
                CreatePrim(faceHairSocket, "HairNape", PrimitiveType.Sphere, new Vector3(0f, 0.002f, -0.072f), new Vector3(0.218f, 0.130f, 0.160f), hairMat);
                CreatePrim(faceHairSocket, "SideSweep", PrimitiveType.Sphere, new Vector3(-0.012f, 0.088f, 0.044f), new Vector3(0.216f, 0.090f, 0.156f), hairMat)
                    .transform.localRotation = Quaternion.Euler(14f, 6f, -8f);
                CreatePrim(faceHairSocket, "SideburnL", PrimitiveType.Capsule, new Vector3(-0.106f, 0.012f, 0.022f), new Vector3(0.024f, 0.042f, 0.040f), hairMat);
                CreatePrim(faceHairSocket, "SideburnR", PrimitiveType.Capsule, new Vector3(0.106f, 0.012f, 0.022f), new Vector3(0.024f, 0.042f, 0.040f), hairMat);
                break;

            case 1: // Swept Ranger
                CreatePrim(faceHairSocket, "HairBase", PrimitiveType.Sphere, new Vector3(0f, 0.066f, -0.014f), new Vector3(0.246f, 0.188f, 0.250f), hairMat);
                CreatePrim(faceHairSocket, "SweptCrest", PrimitiveType.Sphere, new Vector3(0f, 0.100f, 0.006f), new Vector3(0.190f, 0.095f, 0.198f), hairMat)
                    .transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
                CreatePrim(faceHairSocket, "BackFlow", PrimitiveType.Capsule, new Vector3(0f, 0.005f, -0.108f), new Vector3(0.145f, 0.088f, 0.078f), hairMat)
                    .transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                break;

            case 2: // Textured Crop (clean tapered fade)
                CreatePrim(faceHairSocket, "FadeCrown", PrimitiveType.Sphere, new Vector3(0f, 0.048f, -0.012f), new Vector3(0.230f, 0.155f, 0.235f), hairMat);
                for (int i = -1; i <= 1; i++)
                {
                    var lockTop = CreatePrim(faceHairSocket, $"CropTuft_{i}", PrimitiveType.Capsule,
                        new Vector3(i * 0.048f, 0.086f, 0.058f), new Vector3(0.056f, 0.054f, 0.058f), hairMat);
                    lockTop.transform.localRotation = Quaternion.Euler(58f, i * 16f, -i * 12f);
                }
                break;

            case 3: // High Ponytail
                CreatePrim(faceHairSocket, "HairCrown", PrimitiveType.Sphere, new Vector3(0f, 0.044f, -0.016f), new Vector3(0.236f, 0.166f, 0.242f), hairMat);
                Material bandMat = new Material(s) { color = OutfitColors[outfitColorIdx] };
                CreatePrim(faceHairSocket, "HairTie", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, -0.132f), new Vector3(0.048f, 0.016f, 0.048f), bandMat)
                    .transform.localRotation = Quaternion.Euler(64f, 0f, 0f);
                CreatePrim(faceHairSocket, "TailUpper", PrimitiveType.Capsule, new Vector3(0f, 0.010f, -0.158f), new Vector3(0.068f, 0.095f, 0.068f), hairMat)
                    .transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
                CreatePrim(faceHairSocket, "TailTip", PrimitiveType.Capsule, new Vector3(0f, -0.095f, -0.188f), new Vector3(0.048f, 0.095f, 0.048f), hairMat)
                    .transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                break;

            case 4: // Wavy Flow
                CreatePrim(faceHairSocket, "WaveTop", PrimitiveType.Sphere, new Vector3(0f, 0.045f, -0.018f), new Vector3(0.244f, 0.172f, 0.248f), hairMat);
                CreatePrim(faceHairSocket, "WaveCurlL", PrimitiveType.Capsule, new Vector3(-0.104f, 0.006f, -0.012f), new Vector3(0.066f, 0.092f, 0.108f), hairMat)
                    .transform.localRotation = Quaternion.Euler(8f, 0f, -12f);
                CreatePrim(faceHairSocket, "WaveCurlR", PrimitiveType.Capsule, new Vector3(0.104f, 0.006f, -0.012f), new Vector3(0.066f, 0.092f, 0.108f), hairMat)
                    .transform.localRotation = Quaternion.Euler(8f, 0f, 12f);
                CreatePrim(faceHairSocket, "WaveBack", PrimitiveType.Sphere, new Vector3(0f, -0.018f, -0.088f), new Vector3(0.228f, 0.145f, 0.142f), hairMat);
                break;

            case 5: // Bandana Wrap
                CreatePrim(faceHairSocket, "UnderHair", PrimitiveType.Sphere, new Vector3(0f, 0.046f, -0.012f), new Vector3(0.234f, 0.160f, 0.238f), hairMat);
                Material bandanaMat = new Material(s) { color = OutfitColors[outfitColorIdx] };
                CreatePrim(faceHairSocket, "BandanaStrap", PrimitiveType.Cylinder, new Vector3(0f, 0.062f, -0.004f), new Vector3(0.244f, 0.032f, 0.252f), bandanaMat);
                CreatePrim(faceHairSocket, "BandanaKnot", PrimitiveType.Sphere, new Vector3(0.02f, 0.056f, -0.130f), new Vector3(0.054f, 0.054f, 0.042f), bandanaMat);
                CreatePrim(faceHairSocket, "BandanaTailL", PrimitiveType.Capsule, new Vector3(-0.018f, 0.008f, -0.146f), new Vector3(0.022f, 0.065f, 0.016f), bandanaMat)
                    .transform.localRotation = Quaternion.Euler(22f, 0f, 18f);
                CreatePrim(faceHairSocket, "BandanaTailR", PrimitiveType.Capsule, new Vector3(0.042f, 0.004f, -0.144f), new Vector3(0.022f, 0.068f, 0.016f), bandanaMat)
                    .transform.localRotation = Quaternion.Euler(26f, 0f, -16f);
                break;

            case 6: // Winter Beanie
                Material beanieMat = new Material(s) { color = Color.Lerp(OutfitColors[outfitColorIdx], new Color(0.18f, 0.20f, 0.24f), 0.35f) };
                Material cuffMat = new Material(s) { color = Color.Lerp(beanieMat.color, Color.white, 0.22f) };
                CreatePrim(faceHairSocket, "BeanieCrown", PrimitiveType.Sphere, new Vector3(0f, 0.070f, -0.015f), new Vector3(0.252f, 0.175f, 0.256f), beanieMat);
                CreatePrim(faceHairSocket, "BeanieCuff", PrimitiveType.Cylinder, new Vector3(0f, 0.048f, -0.008f), new Vector3(0.254f, 0.026f, 0.258f), cuffMat);
                CreatePrim(faceHairSocket, "BeanieFringe", PrimitiveType.Capsule, new Vector3(-0.028f, 0.036f, 0.095f), new Vector3(0.042f, 0.048f, 0.042f), hairMat)
                    .transform.localRotation = Quaternion.Euler(52f, 18f, -45f);
                break;
        }
    }

    private void RebuildArmorAndCampfirePack()
    {
        if (armorTorsoSocket == null || backSocket == null) return;
        ClearChildren(armorTorsoSocket);
        ClearChildren(backSocket);

        if ((equippedMask & (1 << 1)) != 0)
            AttachAccessoryPrefab("Drop_iron_helmet_Prefab", faceHairSocket, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.70f);
        else if ((equippedMask & (1 << 0)) != 0)
            AttachAccessoryPrefab("Drop_bone_helmet_Prefab", faceHairSocket, new Vector3(0f, 0.04f, 0f), Vector3.one * 0.70f);

        if ((equippedMask & (1 << 3)) != 0)
            AttachAccessoryPrefab("Drop_iron_chest_Prefab", armorTorsoSocket, new Vector3(0f, -0.16f, 0.01f), new Vector3(1.02f, 0.94f, 1.04f));
        else if ((equippedMask & (1 << 2)) != 0)
            AttachAccessoryPrefab("Drop_leather_chest_Prefab", armorTorsoSocket, new Vector3(0f, -0.16f, 0.01f), new Vector3(1.02f, 0.94f, 1.04f));
        else if ((equippedMask & (1 << 4)) != 0)
            AttachAccessoryPrefab("Drop_fur_cloak_Prefab", armorTorsoSocket, new Vector3(0f, -0.15f, -0.04f), new Vector3(1.02f, 0.96f, 1.02f));

        // 1. Always wear sculpted expedition backpack on Survivor's back (hidden briefly only when opened flat on ground)
        bool hideBackPackWhileOpen = (isLocalFirstPerson || NetworkGameBridge.IsLocalOwner(gameObject)) && DiegeticBackpackController.IsOpen;
        if (!hideBackPackWhileOpen)
        {
            AttachAccessoryPrefab("Hero_Backpack_3D", backSocket, Vector3.zero, Vector3.one * 0.96f);
        }
        if (hasCampfirePack)
        {
            AttachAccessoryPrefab("Campfire_BackBundle_Prefab", backSocket, new Vector3(0f, -0.24f, -0.02f), Vector3.one * 0.78f);
        }
    }

    private void RebuildTeammateHeldItem()
    {
        if (rightHandSocket == null) return;
        ClearChildren(rightHandSocket);
        if (torsoPivot != null)
        {
            Transform oldReadProp = torsoPivot.Find("HeldReadingProp_3D");
            if (oldReadProp != null)
            {
                if (Application.isPlaying) Destroy(oldReadProp.gameObject);
                else DestroyImmediate(oldReadProp.gameObject);
            }
        }

        bool showBody = !isLocalFirstPerson || PlayerMovement.IsThirdPersonActive;
        if (!showBody) return;

        int readingMode = DiegeticBookController.IsOpen ? 1 : ((WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) ? 2 : 0);
        if (readingMode > 0 && torsoPivot != null)
        {
            if (readingMode == 1)
            {
                GameObject pref = AshboundAssetRegistry.GetPrefab("Survival_GuideBook_3D");
                if (pref != null)
                {
                    GameObject bk = Instantiate(pref, torsoPivot);
                    bk.name = "HeldReadingProp_3D";
                    bk.transform.localPosition = new Vector3(0f, 0.24f, 0.40f);
                    bk.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
                    bk.transform.localScale = Vector3.one * 0.85f;
                    StripNonVisuals(bk);
                }
            }
            else
            {
                GameObject mp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mp.name = "HeldReadingProp_3D";
                mp.transform.SetParent(torsoPivot, false);
                mp.transform.localPosition = new Vector3(0f, 0.24f, 0.42f);
                mp.transform.localRotation = Quaternion.Euler(48f, 0f, 0f);
                mp.transform.localScale = new Vector3(0.46f, 0.015f, 0.34f);
                Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material mapMat = new Material(urp) { color = new Color(0.84f, 0.78f, 0.64f) };
                mp.GetComponent<Renderer>().sharedMaterial = mapMat;
                StripNonVisuals(mp);
            }
            return;
        }

        if (string.IsNullOrEmpty(heldItemId)) return;

        ItemData item = AshboundAssetRegistry.GetItem(heldItemId);
        if (item != null && item.worldDropPrefab != null)
        {
            GameObject go = Instantiate(item.worldDropPrefab, rightHandSocket);
            string lowId = heldItemId.ToLowerInvariant();
            if (lowId.Contains("shovel"))
            {
                go.transform.localPosition = new Vector3(0f, -0.02f, 0.52f);
                go.transform.localRotation = Quaternion.Euler(-102f, 0f, 0f);
                go.transform.localScale = Vector3.one * 0.85f;
            }
            else if (lowId.Contains("axe") || lowId.Contains("pickaxe") || lowId.Contains("sword") ||
                     lowId.Contains("spear") || lowId.Contains("torch"))
            {
                go.transform.localPosition = new Vector3(0f, -0.02f, -0.06f);
                go.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
                go.transform.localScale = Vector3.one * 0.85f;
            }
            else if (lowId.Contains("bow"))
            {
                go.transform.localPosition = new Vector3(0f, -0.04f, 0.04f);
                go.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                go.transform.localScale = Vector3.one * 0.85f;
            }
            else if (lowId.Contains("shield"))
            {
                go.transform.localPosition = new Vector3(0.04f, -0.02f, 0.04f);
                go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                go.transform.localScale = Vector3.one * 0.78f;
            }
            else
            {
                go.transform.localPosition = new Vector3(0f, -0.02f, 0.04f);
                go.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
                go.transform.localScale = Vector3.one * 0.55f;
            }
            StripNonVisuals(go);
        }
    }

    private void AttachAccessoryPrefab(string prefabKey, Transform parent, Vector3 localPos, Vector3 localScale)
    {
        GameObject pref = AshboundAssetRegistry.GetPrefab(prefabKey);
        if (pref == null || parent == null) return;
        GameObject inst = Instantiate(pref, parent);
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = localScale;
        StripNonVisuals(inst);
    }

    private static void StripNonVisuals(GameObject go)
    {
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) SafeDestroy(c);
        SafeDestroy(go.GetComponent<WorldPickup>());
        SafeDestroy(go.GetComponent<DropBobAnimation>());
    }

    private void ApplyFirstPersonVisibilityMask()
    {
        if (visualRoot == null) return;
        bool renderBody = !isLocalFirstPerson || PlayerMovement.IsThirdPersonActive;
        ShadowCastingMode mode = renderBody ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null) r.shadowCastingMode = mode;
        }
    }

    private static void ClearChildren(Transform parent)
    {
        if (parent == null) return;
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            SafeDestroy(parent.GetChild(i).gameObject);
        }
    }

    private static void SafeDestroy(UnityEngine.Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private static GameObject CreatePrim(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(shape);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        SafeDestroy(p.GetComponent<Collider>());
        Renderer r = p.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        return p;
    }
}
