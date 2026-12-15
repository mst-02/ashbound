using System.Collections;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    public float attackRange = 3f;
    public float attackDamage = 10f;
    public float attackCooldown = 0.5f;

    public Transform playerCamera;
    public LayerMask attackableMask;

    public bool IsBlocking { get; private set; }
    public static bool IsLocalPlayerHoldingLitTorch { get; private set; }
    public static PlayerCombat LocalInstance { get; private set; }

    public static bool IsItemPurifyingKnife(ItemData item)
    {
        return item != null && !string.IsNullOrEmpty(item.itemId) &&
               item.itemId.IndexOf("purifying_knife", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool IsLocalPlayerHoldingPurifyingKnife()
    {
        if (Inventory.Instance == null) return false;
        if (IsItemPurifyingKnife(Inventory.Instance.GetActiveHotbarItem())) return true;
        return IsItemPurifyingKnife(Inventory.Instance.GetActiveMainHandItem());
    }

    private float lastAttackTime;
    private float lastEatTime;
    private PlayerStats stats;
    private bool lastHeldTorchLitState = false;
    private float torchIgniteHoldTimer = 0f;
    private Coroutine activeFishingRoutine;

    // Procedural First-Person Handheld Weapon Visuals
    private Transform handAnchor;
    private GameObject currentModelObj;
    private string lastSpawnedItemId = "";
    private Coroutine currentAnimCoroutine;
    private ProceduralAnimationRig animRig;

    private Vector3 defaultHandPos = new Vector3(0.29f, -0.17f, 0.48f);
    private Quaternion defaultHandRot = Quaternion.Euler(6f, -12f, 10f);
    private Vector3 carryHandPos = new Vector3(0.12f, -0.26f, 0.42f);
    private Quaternion carryHandRot = Quaternion.Euler(4f, -35f, 6f);
    private Vector3 blockHandPos = new Vector3(0.05f, -0.14f, 0.38f);
    private Quaternion blockHandRot = Quaternion.Euler(20f, 0f, 5f);
    private GameObject firstPersonArmObj;

    void Start()
    {
        stats = GetComponentInParent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (NetworkGameBridge.IsLocalOwner(gameObject)) LocalInstance = this;
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        if (attackableMask.value == 0)
        {
            attackableMask = ~0;
        }

        if (attackRange < 4.2f)
        {
            attackRange = 4.2f;
        }

        SetupHandAnchor();
        animRig = AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);

        if (Inventory.Instance != null)
        {
            Inventory.OnHotbarChanged += RefreshHandheldVisual;
            Inventory.OnEquipmentChanged += RefreshHandheldVisual;
        }

        RefreshHandheldVisual();
    }

    void OnDestroy()
    {
        if (Inventory.Instance != null)
        {
            Inventory.OnHotbarChanged -= RefreshHandheldVisual;
            Inventory.OnEquipmentChanged -= RefreshHandheldVisual;
        }
    }

    void SetupHandAnchor()
    {
        if (playerCamera == null) return;

        Transform existing = playerCamera.Find("HandAnchor");
        if (existing != null)
        {
            handAnchor = existing;
        }
        else
        {
            GameObject anchorObj = new GameObject("HandAnchor");
            anchorObj.transform.SetParent(playerCamera, false);
            handAnchor = anchorObj.transform;
        }

        handAnchor.localPosition = defaultHandPos;
        handAnchor.localRotation = defaultHandRot;
        EnsureFirstPersonArmGrip();
    }

    private void EnsureFirstPersonArmGrip()
    {
        if (handAnchor == null) return;
        Transform existingArm = handAnchor.Find("FirstPerson_ArmGrip");
        if (existingArm != null)
        {
            firstPersonArmObj = existingArm.gameObject;
            return;
        }

        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D");
        if (armPref != null)
        {
            firstPersonArmObj = Instantiate(armPref, handAnchor);
            firstPersonArmObj.name = "FirstPerson_ArmGrip";
            // Hero_ForearmHand_3D runs along -Y (0.. -0.285); -76 X pitch points -Y FORWARD (+Z) right into the axe handle
            firstPersonArmObj.transform.localPosition = new Vector3(0.03f, -0.09f, -0.24f);
            firstPersonArmObj.transform.localRotation = Quaternion.Euler(-76f, -12f, 12f);
            firstPersonArmObj.transform.localScale = Vector3.one * 0.96f;
        }
        else
        {
            firstPersonArmObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            firstPersonArmObj.name = "FirstPerson_ArmGrip";
            firstPersonArmObj.transform.SetParent(handAnchor, false);
            firstPersonArmObj.transform.localPosition = new Vector3(0.02f, -0.09f, -0.14f);
            firstPersonArmObj.transform.localRotation = Quaternion.Euler(75f, -10f, 0f);
            firstPersonArmObj.transform.localScale = new Vector3(0.075f, 0.16f, 0.075f);
        }

        foreach (Collider c in firstPersonArmObj.GetComponentsInChildren<Collider>(true))
            Destroy(c);

        // Match player skin tone cleanly
        int toneIdx = Mathf.Clamp(PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefSkinTone, 1), 0, PlayerCharacterCustomizer.SkinTones.Length - 1);
        Color skin = PlayerCharacterCustomizer.SkinTones[toneIdx];
        foreach (Renderer r in firstPersonArmObj.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            Material m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { color = skin };
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void Update()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;

        if (handAnchor != null)
        {
            bool showFpsHand = !PlayerMovement.IsThirdPersonActive
                && !DiegeticBookController.IsOpen
                && !DiegeticStoryBoardReader.IsOpen
                && !DiegeticBackpackController.IsOpen;
            if (handAnchor.gameObject.activeSelf != showFpsHand)
                handAnchor.gameObject.SetActive(showFpsHand);
        }

        if (stats != null && stats.lifeState != PlayerLifeState.Alive)
        {
            IsBlocking = false;
            return;
        }

        // Only handle gameplay inputs if cursor is locked & no modal UI is open
        if (PlayerMovement.IsGameplayInputBlocked)
        {
            IsBlocking = false;
            torchIgniteHoldTimer = 0f;
            ClearConsumeVisuals();
            if (activeFishingRoutine != null)
            {
                StopCoroutine(activeFishingRoutine);
                activeFishingRoutine = null;
            }
            return;
        }

        // Do not process weapon attacks while placing building structures
        if (BuildingPlacement.Instance != null && BuildingPlacement.Instance.IsPlacing)
        {
            IsBlocking = false;
            return;
        }

        HandleHotbarSelectionInput();
        HandleCombatAndActions();
    }

    void HandleHotbarSelectionInput()
    {
        if (Inventory.Instance == null) return;

        // Keys 1 through 6
        for (int i = 0; i < 6; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                Inventory.Instance.SelectHotbarSlot(i);
                break;
            }
        }

        // Mouse ScrollWheel
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0.04f)
        {
            int prev = (Inventory.Instance.activeHotbarIndex - 1 + 6) % 6;
            Inventory.Instance.SelectHotbarSlot(prev);
        }
        else if (scroll < -0.04f)
        {
            int next = (Inventory.Instance.activeHotbarIndex + 1) % 6;
            Inventory.Instance.SelectHotbarSlot(next);
        }
    }

    void HandleCombatAndActions()
    {
        ItemData activeItem = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        bool holdingTorch = Inventory.IsItemTorch(activeItem);
        bool torchLit = holdingTorch && Inventory.Instance != null && Inventory.Instance.IsActiveTorchLit();
        IsLocalPlayerHoldingLitTorch = torchLit;

        if (torchLit)
        {
            Inventory.Instance.TickActiveTorchBurn(Time.deltaTime, 120f);
            torchLit = Inventory.Instance.IsActiveTorchLit();
            IsLocalPlayerHoldingLitTorch = torchLit;
        }
        if (holdingTorch && torchLit != lastHeldTorchLitState)
        {
            lastHeldTorchLitState = torchLit;
            UpdateHeldTorchVisualState(torchLit);
        }

        // --- RIGHT MOUSE BUTTON (Torch Lighting / Food / Shield / Structure) ---
        if (holdingTorch)
        {
            IsBlocking = false;
            if (torchLit)
            {
                torchIgniteHoldTimer = 0f;
                if (AshboundInput.GetActionDown(GameAction.Secondary) && UIManager.Instance != null)
                    UIManager.Instance.ShowTemporaryPrompt("🔥 Torch is already lit!", 1.4f);
            }
            else if (AshboundInput.GetAction(GameAction.Secondary))
            {
                Campfire litFire = Campfire.FindNearestLitCampfire(transform.position, 4.5f);
                torchIgniteHoldTimer += Time.deltaTime;
                if (litFire != null || torchIgniteHoldTimer >= 0.75f)
                {
                    torchIgniteHoldTimer = 0f;
                    Inventory.Instance.LightActiveTorch();
                    UpdateHeldTorchVisualState(true);
                    lastHeldTorchLitState = true;
                    AshboundVfxAndAnim.SpawnImpactBurst(transform.position + transform.forward * 0.7f + Vector3.up * 1.2f, Vector3.up, new Color(1f, 0.72f, 0.18f), new Color(1f, 0.35f, 0.08f), 10, 2.5f, 0.05f);
                    UIManager.Instance?.ShowTemporaryPrompt(litFire != null ? "🔥 Lit your Torch from the Campfire!" : "🔥 Sparked & Lit your Torch!", 2.0f);
                }
                else
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt((torchIgniteHoldTimer / 0.75f) * 100f), 0, 99);
                    UIManager.Instance?.ShowTemporaryPrompt($"🔥 Lighting Torch... {pct}% (hold RMB)", 0.2f);
                }
            }
            else
            {
                torchIgniteHoldTimer = 0f;
                if (AshboundInput.GetActionDown(GameAction.Attack) == false && handAnchor != null && currentAnimCoroutine == null)
                {
                    // Gentle hint when freshly holding unlit torch
                }
            }
            if (handAnchor != null && currentAnimCoroutine == null)
            {
                handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, defaultHandPos, 14f * Time.deltaTime);
                handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, defaultHandRot, 14f * Time.deltaTime);
            }
        }
        else if (activeItem != null && activeItem.itemId != null && activeItem.itemId.ToLowerInvariant().Contains("fishing_rod"))
        {
            IsBlocking = false;
            if ((AshboundInput.GetActionDown(GameAction.Secondary) || AshboundInput.GetActionDown(GameAction.Attack)) && activeFishingRoutine == null)
            {
                activeFishingRoutine = StartCoroutine(FishingCastRoutine());
            }
            UpdateIdleOrCarryHandPose(activeItem);
        }
        else if (activeItem != null && activeItem.itemId != null && activeItem.itemId.ToLowerInvariant().Contains("repair_hammer"))
        {
            IsBlocking = false;
            if (AshboundInput.GetActionDown(GameAction.Attack))
            {
                TryUseRepairHammer(upgradeMode: false);
            }
            else if (AshboundInput.GetActionDown(GameAction.Secondary))
            {
                TryUseRepairHammer(upgradeMode: true);
            }
            UpdateIdleOrCarryHandPose(activeItem);
        }
        else if (activeItem != null && activeItem.itemId != null && activeItem.itemId.ToLowerInvariant().Contains("lighter"))
        {
            IsBlocking = false;
            if (AshboundInput.GetActionDown(GameAction.Secondary))
            {
                TryUseLighterRightClick();
            }
            UpdateIdleOrCarryHandPose(activeItem);
        }
        else if (IsItemPurifyingKnife(activeItem))
        {
            IsBlocking = false;
            if (AshboundInput.GetActionDown(GameAction.Secondary))
            {
                TryUsePurifyingKnife();
            }
            UpdateIdleOrCarryHandPose(activeItem);
        }
        else if (DyeUtility.IsDyeItem(activeItem))
        {
            IsBlocking = false;
            if (AshboundInput.GetActionDown(GameAction.Secondary))
            {
                if (DyeUtility.TryUseDye(activeItem, playerCamera, stats))
                {
                    Inventory.Instance.ConsumeActiveHotbarItem();
                }
            }
            if (handAnchor != null && currentAnimCoroutine == null)
            {
                handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, defaultHandPos, 14f * Time.deltaTime);
                handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, defaultHandRot, 14f * Time.deltaTime);
            }
        }
        else
        {
            // --- RIGHT MOUSE BUTTON (Consume Food / Raise Shield Block) ---
            bool isFood = activeItem != null && (
                activeItem.isConsumable ||
                activeItem.category == ItemCategory.Consumable ||
                MeatDataHelper.ResolveMeatInfo(activeItem, out _, out _)
            );

        if (isFood)
        {
            IsBlocking = false;
            if ((AshboundInput.GetActionDown(GameAction.Secondary) || AshboundInput.GetAction(GameAction.Secondary)) && Time.time >= lastEatTime + 0.6f)
            {
                ConsumeFood(activeItem);
            }
        }
        else if (activeItem != null && (
            activeItem.equipmentSlot == EquipmentSlotType.OffHand || 
            (activeItem.itemId != null && activeItem.itemId.ToLower().Contains("shield")) ||
            (activeItem.itemName != null && activeItem.itemName.ToLower().Contains("shield"))
        ))
        {
            // Shield Block
            if (AshboundInput.GetAction(GameAction.Secondary))
            {
                IsBlocking = true;
                if (handAnchor != null)
                {
                    handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, blockHandPos, 14f * Time.deltaTime);
                    handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, blockHandRot, 14f * Time.deltaTime);
                }
            }
            else
            {
                IsBlocking = false;
                if (handAnchor != null && currentAnimCoroutine == null)
                {
                    handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, defaultHandPos, 14f * Time.deltaTime);
                    handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, defaultHandRot, 14f * Time.deltaTime);
                }
            }
        }
        else if (activeItem != null && (
            activeItem.category == ItemCategory.Building ||
            (activeItem.itemId != null && (activeItem.itemId.Contains("table") || activeItem.itemId.Contains("station") || activeItem.itemId.Contains("campfire"))) ||
            (activeItem.itemName != null && (activeItem.itemName.ToLower().Contains("table") || activeItem.itemName.ToLower().Contains("workbench") || activeItem.itemName.ToLower().Contains("campfire")))
        ))
        {
            IsBlocking = false;
            if (AshboundInput.GetActionDown(GameAction.Secondary))
            {
                TryPlaceStructure(activeItem);
            }
            UpdateIdleOrCarryHandPose(activeItem);
        }
        else
        {
            IsBlocking = false;
            UpdateIdleOrCarryHandPose(activeItem);
        }
        }

        // --- PRIMARY USE / ATTACK (Holding LMB / Attack bind repeats swing) ---
        if (!IsBlocking && AshboundInput.GetAction(GameAction.Attack))
        {
            if (Time.time >= lastAttackTime + attackCooldown)
            {
                Attack();
                lastAttackTime = Time.time;
            }
        }
    }

    private void TryUseLighterRightClick()
    {
        Campfire best = null;
        float bestDist = 4.8f;
        foreach (var cf in Campfire.AllCampfires)
        {
            if (cf == null || cf.isBurning) continue;
            float d = Vector3.Distance(transform.position, cf.transform.position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = cf;
            }
        }
        if (best == null)
        {
            UIManager.Instance?.ShowTemporaryPrompt("🔥 Craft & place a Campfire Kit first, then right-click Lighter near it!", 2.5f);
            return;
        }
        best.TryIgniteWithLighter(Inventory.Instance);
    }

    public void ConsumeFood(ItemData food)
    {
        if (stats == null) stats = GetComponentInParent<PlayerStats>() ?? PlayerStats.Instance ?? FindAnyObjectByType<PlayerStats>();
        if (food == null) return;

        if (!MeatDataHelper.CanEatItem(food, out string blockReason))
        {
            lastEatTime = Time.time;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt(blockReason, 2.4f);
            }
            return;
        }

        float hungerAmount = food.hungerRestored > 0 ? food.hungerRestored : 30f;
        float healAmount = food.healthRestored > 0 ? food.healthRestored : 15f;
        if (stats != null && stats.currentHunger >= stats.maxHunger * 0.8f &&
            (!MeatDataHelper.ResolveMeatInfo(food, out _, out MeatState st) || st != MeatState.Raw))
        {
            healAmount += 10f; // Well-fed bonus healing on cooked/dried/clean foods
        }

        if (stats != null)
        {
            stats.Eat(hungerAmount, healAmount);
            float hydrationGain = ResolveHydrationGain(food);
            if (hydrationGain > 0f) stats.RestoreThirst(hydrationGain);
        }

        if (Inventory.Instance != null)
        {
            Inventory.Instance.ConsumeActiveHotbarItem();
        }
        lastEatTime = Time.time;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"Consumed {food.itemName}! (+{hungerAmount:F0} Hunger, +{healAmount:F0} HP)", 2.0f);
        }

        TriggerExternalConsumeAnimation(food);
    }

    private GameObject activeConsumeVisual;
    private bool isConsumeAnimActive = false;

    private void ClearConsumeVisuals()
    {
        isConsumeAnimActive = false;
        if (activeConsumeVisual != null)
        {
            Destroy(activeConsumeVisual);
            activeConsumeVisual = null;
        }
        if (handAnchor != null)
        {
            for (int i = handAnchor.childCount - 1; i >= 0; i--)
            {
                Transform child = handAnchor.GetChild(i);
                if (child != null && child.name == "ConsumeItem_InHand")
                {
                    Destroy(child.gameObject);
                }
            }
        }
    }

    public void TriggerExternalConsumeAnimation(ItemData food)
    {
        if (isConsumeAnimActive)
        {
            // Ignore rapid double-click spam while a bite animation is already running so nothing sticks to hand
            return;
        }
        ClearConsumeVisuals();
        if (currentAnimCoroutine != null) StopCoroutine(currentAnimCoroutine);
        currentAnimCoroutine = StartCoroutine(EatRoutine(food));
        animRig?.TriggerEat();
        GetComponentInParent<PlayerCharacterCustomizer>()?.TriggerConsumePose(0.88f);
    }

    public static float ResolveHydrationGain(ItemData food)
    {
        if (food == null) return 0f;
        string id = (food.itemId ?? "").ToLowerInvariant();
        if (id.Contains("water") || id.Contains("bottle") || id.Contains("flask") || id.Contains("brew")) return 45f;
        if (id.Contains("coconut") || id.Contains("cactus") || id.Contains("juice")) return 32f;
        if (id.Contains("soup") || id.Contains("stew")) return 28f;
        if (id.Contains("berry") || id.Contains("apple") || id.Contains("fruit")) return 14f;
        return 6f;
    }

    public void TryPlaceStructure(ItemData item)
    {
        if (item == null || playerCamera == null) return;

        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 5.0f))
        {
            // Check if hitting a tree, rock, water, or invalid obstacle
            bool hitTree = hit.collider.GetComponentInParent<TreeGathering>() != null;
            bool hitRock = hit.collider.GetComponentInParent<StoneGathering>() != null;
            string hitNameLower = hit.collider.name != null ? hit.collider.name.ToLowerInvariant() : "";
            bool invalidSurface = hitNameLower.Contains("ocean") || hitNameLower.Contains("river") ||
                                  hitNameLower.Contains("water") || hitNameLower.Contains("bridge") ||
                                  hit.point.y < 0.35f;
            if (hitTree || hitRock || invalidSurface)
            {
                if (UIManager.Instance != null) UIManager.Instance.ShowTemporaryPrompt("⚠️ Cannot place here! Aim at dry island ground.", 1.5f);
                return;
            }

            Vector3 spawnPos = hit.point;
            Quaternion spawnRot = Quaternion.Euler(0f, playerCamera.eulerAngles.y, 0f);
            string idLower = item.itemId != null ? item.itemId.ToLowerInvariant() : "";

            GameObject spawnedObj = null;

            bool isWorkstationItem = idLower.Contains("cooking_pot") || idLower.Contains("cookingpot") ||
                                     idLower.Contains("campfire") || idLower.Contains("furnace") ||
                                     idLower.Contains("purif") || idLower.Contains("fuel") ||
                                     idLower.Contains("table") || idLower.Contains("workbench") ||
                                     idLower.Contains("chest");

            if (item.worldDropPrefab != null && !isWorkstationItem)
            {
                spawnedObj = Instantiate(item.worldDropPrefab, spawnPos, spawnRot);
            }
            else if (idLower.Contains("campfire"))
            {
                GameObject campPrefab = AshboundAssetRegistry.GetPrefab("Campfire") ?? Resources.Load<GameObject>("Prefabs/Campfire");
                if (campPrefab != null) spawnedObj = Instantiate(campPrefab, spawnPos, spawnRot);
                else
                {
                    spawnedObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    spawnedObj.name = "Placed_Campfire";
                    spawnedObj.transform.position = spawnPos + Vector3.up * 0.25f;
                    spawnedObj.transform.localScale = new Vector3(1.5f, 0.3f, 1.5f);
                    spawnedObj.AddComponent<Campfire>();
                }

                // Placed campfires start EXTINGUISHED and require a Lighter to ignite!
                Campfire placedCf = spawnedObj.GetComponent<Campfire>();
                if (placedCf != null)
                {
                    float savedFuel = (stats != null && stats.hasPackedCampfireState) ? stats.packedCampfireFuel : 40f;
                    int savedLevel = (stats != null && stats.hasPackedCampfireState) ? stats.packedCampfireLevel : 1;
                    placedCf.SetExtinguishedInitialState(savedFuel, savedLevel);
                    if (stats != null) stats.hasPackedCampfireState = false;
                    if (UIManager.Instance != null)
                        UIManager.Instance.ShowTemporaryPrompt("🔥 Campfire placed unlit! Hold Lighter & Right-Click to ignite.", 2.6f);
                }
            }
            else if (idLower.Contains("cooking_pot") || idLower.Contains("cookingpot"))
            {
                GameObject potPrefab = AshboundAssetRegistry.GetPrefab("Cooking_Pot_Prefab") ?? Resources.Load<GameObject>("Prefabs/Cooking_Pot_Prefab");
                if (potPrefab != null)
                {
                    spawnedObj = Instantiate(potPrefab, spawnPos, spawnRot);
                }
                else
                {
                    spawnedObj = new GameObject("Placed_CookingPot");
                    spawnedObj.transform.position = spawnPos;
                    spawnedObj.transform.rotation = spawnRot;

                    GameObject potBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    potBody.name = "PotBody";
                    potBody.transform.SetParent(spawnedObj.transform, false);
                    potBody.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                    potBody.transform.localScale = new Vector3(0.85f, 0.35f, 0.85f);
                    Renderer r = potBody.GetComponent<Renderer>();
                    if (r != null) r.material.color = new Color(0.22f, 0.22f, 0.25f);

                    spawnedObj.AddComponent<CookingPot>();
                    BoxCollider box = spawnedObj.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.4f, 0f);
                    box.size = new Vector3(1.0f, 0.8f, 1.0f);
                }
            }
            else if (idLower.Contains("furnace"))
            {
                spawnedObj = TrySpawnStationPrefab("Furnace_Station_Prefab", "Placed_Furnace", spawnPos, spawnRot)
                    ?? CreateWorkstationObject("Placed_Furnace", spawnPos, spawnRot,
                        new Vector3(1.4f, 1.5f, 1.4f), new Color(0.32f, 0.30f, 0.28f),
                        CraftingStationType.Furnace, "Furnace");
            }
            else if (idLower.Contains("purif"))
            {
                spawnedObj = TrySpawnStationPrefab("Purification_Station_Prefab", "Placed_PurificationStation", spawnPos, spawnRot)
                    ?? CreateWorkstationObject("Placed_PurificationStation", spawnPos, spawnRot,
                        new Vector3(1.3f, 1.3f, 1.3f), new Color(0.32f, 0.52f, 0.62f),
                        CraftingStationType.PurificationStation, "Purification Station");
            }
            else if (idLower.Contains("fuel"))
            {
                spawnedObj = TrySpawnStationPrefab("FuelProcessor_Station_Prefab", "Placed_FuelProcessor", spawnPos, spawnRot)
                    ?? CreateWorkstationObject("Placed_FuelProcessor", spawnPos, spawnRot,
                        new Vector3(1.4f, 1.2f, 1.2f), new Color(0.45f, 0.35f, 0.24f),
                        CraftingStationType.FuelProcessor, "Fuel Processor");
            }
            else if (idLower.Contains("barricade"))
            {
                spawnedObj = TrySpawnStationPrefab("WoodenBarricade_Prefab", "Placed_WoodenBarricade", spawnPos, spawnRot);
            }
            else
            {
                // Crafting Table / Worktable placement
                spawnedObj = TrySpawnStationPrefab("Worktable_Station_Prefab", "Placed_Worktable", spawnPos, spawnRot);
                if (spawnedObj == null)
                {
                    spawnedObj = new GameObject("Placed_Worktable");
                    spawnedObj.transform.position = spawnPos;
                    spawnedObj.transform.rotation = spawnRot;

                    GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    top.name = "TableTop";
                    top.transform.SetParent(spawnedObj.transform, false);
                    top.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                    top.transform.localScale = new Vector3(1.8f, 0.15f, 1.1f);

                    Vector3[] legOffsets = new Vector3[] {
                        new Vector3(0.75f, 0.35f, 0.45f),
                        new Vector3(-0.75f, 0.35f, 0.45f),
                        new Vector3(0.75f, 0.35f, -0.45f),
                        new Vector3(-0.75f, 0.35f, -0.45f)
                    };
                    foreach (var offset in legOffsets)
                    {
                        GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        leg.transform.SetParent(spawnedObj.transform, false);
                        leg.transform.localPosition = offset;
                        leg.transform.localScale = new Vector3(0.15f, 0.7f, 0.15f);
                    }

                    CraftingStation station = spawnedObj.AddComponent<CraftingStation>();
                    station.stationType = CraftingStationType.CraftingTable;
                    station.stationName = "Worktable";

                    BoxCollider box = spawnedObj.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.45f, 0f);
                    box.size = new Vector3(2.0f, 0.9f, 1.3f);
                }
            }

            if (spawnedObj != null)
            {
                if (Inventory.Instance != null)
                {
                    Inventory.Instance.ConsumeActiveHotbarItem();
                }

                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt($"🔨 Placed {item.itemName} on the ground!", 1.8f);
                }
                Debug.Log($"[PlayerCombat] Successfully placed {item.itemName} at {spawnPos}");
            }
        }
        else
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Aim closer to the ground to place!", 1.5f);
            }
        }
    }

    private GameObject TrySpawnStationPrefab(string registryKey, string objName, Vector3 spawnPos, Quaternion spawnRot)
    {
        GameObject prefab = AshboundAssetRegistry.GetPrefab(registryKey);
        if (prefab == null) return null;
        GameObject go = Instantiate(prefab, spawnPos, spawnRot);
        go.name = objName;
        return go;
    }

    private GameObject CreateWorkstationObject(string objName, Vector3 spawnPos, Quaternion spawnRot,
        Vector3 bodyScale, Color tint, CraftingStationType stationType, string stationLabel)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.position = spawnPos;
        obj.transform.rotation = spawnRot;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Body";
        visual.transform.SetParent(obj.transform, false);
        visual.transform.localPosition = new Vector3(0f, bodyScale.y * 0.5f, 0f);
        visual.transform.localScale = bodyScale;
        Renderer r = visual.GetComponent<Renderer>();
        if (r != null) r.material.color = tint;

        CraftingStation station = obj.AddComponent<CraftingStation>();
        station.stationType = stationType;
        station.stationName = stationLabel;

        BoxCollider box = obj.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, bodyScale.y * 0.5f, 0f);
        box.size = bodyScale + new Vector3(0.2f, 0.1f, 0.2f);
        return obj;
    }

    void Attack()
    {
        if (playerCamera == null) return;

        float bonusWeaponPower = 0f;
        ItemData tool = Inventory.Instance != null ? (Inventory.Instance.GetActiveHotbarItem() ?? Inventory.Instance.GetActiveMainHandItem()) : null;
        if (tool != null)
        {
            bonusWeaponPower = tool.toolAttackPower;
        }

        // Ranged Bow & Arrow Attack
        if (tool != null && tool.itemId != null && tool.itemId.ToLowerInvariant().Contains("bow"))
        {
            TryFireBow(tool);
            return;
        }

        float totalDamage = attackDamage + bonusWeaponPower;
        float effectiveRange = (tool != null && tool.itemId != null && tool.itemId.ToLowerInvariant().Contains("spear"))
            ? Mathf.Max(attackRange, 5.4f)
            : attackRange;

        // Trigger tool-specific viewmodel animation AND visible 3rd-person body swing!
        bool isChoppingTool = HasAxeEquipped() || HasPickaxeEquipped();
        ClearConsumeVisuals();
        if (currentAnimCoroutine != null) StopCoroutine(currentAnimCoroutine);
        currentAnimCoroutine = StartCoroutine(PickAttackRoutine(tool));
        GetComponentInParent<PlayerCharacterCustomizer>()?.TriggerAttackPose(isChoppingTool, 0.36f);
        if (isChoppingTool) animRig?.TriggerChop();
        else animRig?.TriggerAttack();
        StartCoroutine(PlaySwingWhooshDelayed(0.08f));

        // Aim strictly IN FRONT of the Hero's eye/torso along camera crosshair (never hit trees/objects behind your back!)
        Vector3 camFwd = playerCamera.forward;
        Vector3 bodyChest = transform.position + Vector3.up * 1.15f;
        float camOffsetDist = (PlayerMovement.IsThirdPersonActive && playerCamera != null)
            ? Vector3.Distance(playerCamera.position, bodyChest)
            : 0f;
        float minValidCamDist = Mathf.Max(0f, camOffsetDist + 0.08f);
        float maxBodyReach = effectiveRange + 0.95f;
        float camCastRange = effectiveRange + camOffsetDist + 0.55f;
        float creatureCastRange = attackRange + camOffsetDist + 0.65f;

        bool IsStrictlyInFront(Vector3 worldPt)
        {
            Vector3 toPt = worldPt - bodyChest;
            if (Vector3.Dot(toPt, camFwd) <= 0.08f) return false;
            Vector3 flatFwd = new Vector3(camFwd.x, 0f, camFwd.z);
            Vector3 flatTo = new Vector3(toPt.x, 0f, toPt.z);
            if (flatFwd.sqrMagnitude > 0.01f && flatTo.sqrMagnitude > 0.01f)
            {
                if (Vector3.Dot(flatFwd.normalized, flatTo.normalized) <= 0.12f) return false;
            }
            return true;
        }

        Ray ray = new Ray(playerCamera.position, camFwd);
        RaycastHit[] hits = Physics.RaycastAll(ray, camCastRange, attackableMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        RaycastHit hit = default;
        bool hasHit = false;
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.transform.root == transform.root) continue;
            if (h.distance < minValidCamDist) continue;
            if (!IsStrictlyInFront(h.point)) continue;
            if (Vector3.Distance(transform.position, h.point) > maxBodyReach) continue;
            hit = h;
            hasHit = true;
            break;
        }

        // If direct raycast missed, check narrow forward SphereCast arc starting in front of player chest
        if (!hasHit)
        {
            Ray bodyRay = new Ray(bodyChest + camFwd * 0.15f, camFwd);
            RaycastHit[] sphereHits = Physics.SphereCastAll(bodyRay, 0.42f, effectiveRange + 0.65f, attackableMask, QueryTriggerInteraction.Ignore);
            System.Array.Sort(sphereHits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var sh in sphereHits)
            {
                if (sh.collider == null || sh.collider.transform.root == transform.root) continue;
                Vector3 closest = sh.collider.ClosestPoint(bodyChest);
                if (!IsStrictlyInFront(closest) && !IsStrictlyInFront(sh.collider.bounds.center)) continue;
                if (Vector3.Distance(transform.position, closest) > maxBodyReach) continue;
                hit = sh;
                hasHit = true;
                break;
            }
        }

        // Prioritize hitting animals/creatures strictly in front of player (responsive chicken, swooping bird & fish melee)
        Ray creatureRay = new Ray(bodyChest + camFwd * 0.10f, camFwd);
        RaycastHit[] creatureHits = Physics.SphereCastAll(creatureRay, 0.85f, attackRange + 1.15f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(creatureHits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var ch in creatureHits)
        {
            if (ch.collider == null || ch.collider.transform.root == transform.root) continue;
            BiomeBirdAI closeBird = ch.collider.GetComponentInParent<BiomeBirdAI>();
            Vector3 closestCreature = ch.collider.ClosestPoint(bodyChest);
            bool allowCloseBird = closeBird != null && Vector3.Distance(bodyChest, ch.collider.bounds.center) <= 2.35f;
            if (!allowCloseBird && !IsStrictlyInFront(closestCreature) && !IsStrictlyInFront(ch.collider.bounds.center)) continue;
            if (Vector3.Distance(transform.position, closestCreature) > attackRange + 1.25f) continue;
            ChickenAI chickenTarget = ch.collider.GetComponentInParent<ChickenAI>();
            if (chickenTarget != null && !chickenTarget.isDead)
            {
                chickenTarget.TakeHit(transform.position);
                return;
            }

            FarmAnimalAI farmTarget = ch.collider.GetComponentInParent<FarmAnimalAI>();
            if (farmTarget != null && !farmTarget.isDead)
            {
                farmTarget.TakeHit(transform.position);
                return;
            }

            WildPredatorAI predatorTarget = ch.collider.GetComponentInParent<WildPredatorAI>();
            if (predatorTarget != null && !predatorTarget.isDead)
            {
                Vector3 knock = (predatorTarget.transform.position - transform.position).normalized;
                knock.y = 0f;
                predatorTarget.TakeDamage(totalDamage, knock);
                return;
            }

            BiomeBirdAI birdTarget = ch.collider.GetComponentInParent<BiomeBirdAI>();
            if (birdTarget != null && !birdTarget.isDead)
            {
                birdTarget.TakeHit();
                return;
            }

            BiomeHazardCreatureAI biomeTarget = ch.collider.GetComponentInParent<BiomeHazardCreatureAI>();
            if (biomeTarget != null && !biomeTarget.isDead)
            {
                Vector3 knock = (biomeTarget.transform.position - transform.position).normalized;
                knock.y = 0f;
                biomeTarget.TakeDamage(totalDamage, knock);
                return;
            }

            MissingBiomeCreatureAI missingTarget = ch.collider.GetComponentInParent<MissingBiomeCreatureAI>();
            if (missingTarget != null && !missingTarget.isDead)
            {
                Vector3 knock = (missingTarget.transform.position - transform.position).normalized;
                knock.y = 0f;
                missingTarget.TakeDamage(totalDamage, knock);
                return;
            }

            CaveMonsterAI caveTarget = ch.collider.GetComponentInParent<CaveMonsterAI>();
            if (caveTarget != null && !caveTarget.isDead)
            {
                Vector3 knock = (caveTarget.transform.position - transform.position).normalized;
                knock.y = 0f;
                caveTarget.TakeDamage(totalDamage, knock, IsLocalPlayerHoldingLitTorch);
                return;
            }

            Fish fishTarget = ch.collider.GetComponentInParent<Fish>();
            if (fishTarget != null && !fishTarget.isDead)
            {
                fishTarget.TakeHit();
                return;
            }

            WorldLogSplitting splitTarget = ch.collider.GetComponentInParent<WorldLogSplitting>();
            if (splitTarget != null)
            {
                if (HasAxeEquipped())
                {
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.WoodChop);
                    splitTarget.SplitWithAxe();
                }
                else if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("Equip an Axe to split this Log into 2x Half-Logs!", 1.8f);
                }
                return;
            }
        }

        // Fallback overlap sphere so close-range swooping night birds right around player chest/head are always hit cleanly
        Collider[] closeFlyers = Physics.OverlapSphere(bodyChest + camFwd * 0.95f, 1.35f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < closeFlyers.Length; i++)
        {
            Collider cf = closeFlyers[i];
            if (cf == null || cf.transform.root == transform.root) continue;
            BiomeBirdAI flyer = cf.GetComponentInParent<BiomeBirdAI>();
            if (flyer != null && !flyer.isDead)
            {
                flyer.TakeHit();
                return;
            }
        }

        if (hasHit && hit.collider != null)
        {
            MonsterAI monster = hit.collider.GetComponentInParent<MonsterAI>();
            if (monster != null)
            {
                Vector3 knockbackDir = (monster.transform.position - transform.position).normalized;
                knockbackDir.y = 0;
                float dealtDamage = totalDamage;
                if (IsLocalPlayerHoldingLitTorch && monster.isMutated)
                {
                    dealtDamage = totalDamage * 2.5f + 18f;
                }
                monster.TakeDamage(dealtDamage, knockbackDir);
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.FleshHit);
                return;
            }

            WildPredatorAI predator = hit.collider.GetComponentInParent<WildPredatorAI>();
            if (predator != null && !predator.isDead)
            {
                Vector3 knock = (predator.transform.position - transform.position).normalized;
                knock.y = 0f;
                predator.TakeDamage(totalDamage, knock);
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.FleshHit);
                return;
            }

            TreeGathering tree = hit.collider.GetComponentInParent<TreeGathering>();
            if (tree != null)
            {
                if (HasPickaxeEquipped())
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt("Cannot chop trees with a Pickaxe! Use an Axe.", 2f);
                    }
                    return;
                }

                if (HasShovelEquipped())
                {
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt("Cannot chop trees with a Shovel! Use an Axe.", 2f);
                    }
                    return;
                }

                if (HasAxeEquipped() || tree.treeKind == TreeKind.Oak)
                {
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.WoodChop);
                    tree.TakeHit(transform.position, hasHit ? (float?)hit.point.y : null);
                }
                else
                {
                    Debug.Log($"[PlayerCombat] Cannot chop {tree.treeKind} tree with bare hands! Requires an Axe.");
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt($"Requires an Axe to chop {tree.treeKind} trees! (Punch Oak trees for starter wood)", 2f);
                    }
                }
                return;
            }

            BerryBush bush = hit.collider.GetComponentInParent<BerryBush>();
            if (bush != null)
            {
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.WoodChop);
                bush.TakeHit();
                return;
            }

            ShovelDiggableCaveEntrance digSite = hit.collider.GetComponentInParent<ShovelDiggableCaveEntrance>();
            if (digSite != null && !digSite.isCleared)
            {
                if (HasShovelEquipped())
                {
                    AshboundAudioManager.PlayRockScrapeSound();
                    digSite.OnShovelStrike(transform.position);
                }
                else
                {
                    UIManager.Instance?.ShowTemporaryPrompt("Buried Cave Entrance! Equip your Shovel to dig through.", 2.2f);
                }
                return;
            }

            PickaxeCaveSeal rockSeal = hit.collider.GetComponentInParent<PickaxeCaveSeal>();
            if (rockSeal != null && !rockSeal.isCleared)
            {
                if (HasPickaxeEquipped())
                {
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.RockMine);
                    rockSeal.OnPickaxeStrike(transform.position);
                }
                else
                {
                    UIManager.Instance?.ShowTemporaryPrompt("Sealed Mountain Cavern! Equip a Pickaxe to break open the rocks.", 2.2f);
                }
                return;
            }

            FallenHollowLog log = hit.collider.GetComponentInParent<FallenHollowLog>();
            if (log != null)
            {
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.WoodChop);
                log.TakeHit();
                return;
            }

            StoneGathering stone = hit.collider.GetComponentInParent<StoneGathering>();
            if (stone != null)
            {
                if (HasPickaxeEquipped())
                {
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.RockMine);
                    stone.TakeHit(GetPickaxePower());
                }
                else
                {
                    Debug.Log("[PlayerCombat] Cannot mine rock without pickaxe! Requires a Pickaxe.");
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt("Select a Pickaxe in your Hotbar to mine stone boulders! (Pick up loose stones on the ground)", 2.2f);
                    }
                }
                return;
            }

            BiomeHarvestNode biomeNode = hit.collider.GetComponentInParent<BiomeHarvestNode>();
            if (biomeNode != null)
            {
                biomeNode.TakeToolHit(HasAxeEquipped(), HasPickaxeEquipped());
                return;
            }

            CaveOreNode caveOre = hit.collider.GetComponentInParent<CaveOreNode>();
            if (caveOre != null)
            {
                caveOre.MineHit(HasPickaxeEquipped(), GetPickaxePower());
                return;
            }

            ChickenAI chicken = hit.collider.GetComponentInParent<ChickenAI>();
            if (chicken != null && !chicken.isDead)
            {
                chicken.TakeHit(transform.position);
                return;
            }

            FarmAnimalAI livestock = hit.collider.GetComponentInParent<FarmAnimalAI>();
            if (livestock != null && !livestock.isDead)
            {
                livestock.TakeHit(transform.position);
                return;
            }

            Fish fish = hit.collider.GetComponentInParent<Fish>();
            if (fish != null)
            {
                fish.TakeHit();
                return;
            }
        }
    }

    public bool HasAxeEquipped()
    {
        if (Inventory.Instance == null) return false;
        ItemData item = Inventory.Instance.GetActiveHotbarItem();
        if (item == null) item = Inventory.Instance.GetActiveMainHandItem();
        if (item == null) return false;
        string id = item.itemId.ToLower();
        string name = item.itemName.ToLower();
        if (id.Contains("pickaxe") || name.Contains("pickaxe")) return false;
        if (id.Contains("shovel") || name.Contains("shovel")) return false;
        return (item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon) && 
               (id.Contains("axe") || name.Contains("axe"));
    }

    private IEnumerator FishingCastRoutine()
    {
        if (playerCamera == null) { activeFishingRoutine = null; yield break; }
        bool aimedAtWater = false;
        if (Physics.Raycast(playerCamera.position, playerCamera.forward, out RaycastHit wh, 18f, ~0, QueryTriggerInteraction.Collide))
        {
            if (WorldDropHelper.IsWaterCollider(wh.collider) || (wh.collider != null && wh.collider.name.ToLowerInvariant().Contains("river")))
                aimedAtWater = true;
        }
        if (!aimedAtWater)
        {
            Vector3 probe = transform.position + transform.forward * 5.5f;
            if (Fish.SampleRiverVoid(probe, out _, out _) || (WaterHazard.Instance != null && (WaterHazard.Instance.IsInShallowWater || WaterHazard.Instance.IsSwimming)))
                aimedAtWater = true;
        }
        if (!aimedAtWater)
        {
            UIManager.Instance?.ShowTemporaryPrompt("🎣 Aim at River or Ocean water to cast your Fishing Rod!", 2.0f);
            activeFishingRoutine = null;
            yield break;
        }

        UIManager.Instance?.ShowTemporaryPrompt("🎣 Line cast! Waiting for a bite...", 2.0f);
        AshboundAudioManager.PlayFishingCastSound();
        yield return new WaitForSeconds(2.1f);
        ItemData rawFish = AshboundAssetRegistry.GetItem("raw_fish");
        if (rawFish != null && Inventory.Instance != null)
        {
            Inventory.Instance.AddItemReturningAdded(rawFish, 1);
            AshboundAudioManager.PlayWaterSplash();
            AshboundAudioManager.PlayPickupSound();
            UIManager.Instance?.ShowTemporaryPrompt("🐟 Caught a Fresh Fish with your Fishing Rod!", 2.4f);
        }
        activeFishingRoutine = null;
    }

    private void TryUseRepairHammer(bool upgradeMode)
    {
        if (playerCamera == null) return;
        if (Physics.Raycast(playerCamera.position, playerCamera.forward, out RaycastHit hit, 4.8f, ~0, QueryTriggerInteraction.Collide))
        {
            BuildableStructure bs = hit.collider.GetComponentInParent<BuildableStructure>();
            if (bs != null && bs.isCompleted)
            {
                if (upgradeMode)
                {
                    bs.TryUpgradeTierWithHammer();
                    return;
                }

                if (bs.currentHealth < bs.maxHealth)
                {
                    float heal = 35f;
                    ItemData nails = AshboundAssetRegistry.GetItem("iron_nails");
                    ItemData wood = AshboundAssetRegistry.GetItem("wood");
                    if (nails != null && Inventory.Instance != null && Inventory.Instance.RemoveFromTotalInventory(nails, 1) > 0)
                        heal = 110f;
                    else if (wood != null && Inventory.Instance != null && Inventory.Instance.RemoveFromTotalInventory(wood, 1) > 0)
                        heal = 70f;

                    bs.Repair(heal);
                    AshboundAudioManager.PlayRepairPingSound();
                }
                else
                {
                    bs.TryUpgradeTierWithHammer();
                }
                return;
            }
            AnimalTrapRuntime tr = hit.collider.GetComponentInParent<AnimalTrapRuntime>();
            if (tr != null && !tr.isArmed)
            {
                tr.ReArm();
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
                UIManager.Instance?.ShowTemporaryPrompt("🔨 Re-armed and repaired trap!", 2.0f);
                return;
            }
            BirdTrapInteractable bt = hit.collider.GetComponentInParent<BirdTrapInteractable>();
            if (bt != null && !bt.isArmed && !bt.hasBirdCatch)
            {
                bt.OnInteract(gameObject);
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
                return;
            }
        }
        UIManager.Instance?.ShowTemporaryPrompt("🔨 [LMB] Repair damaged structure/trap | [RMB] Upgrade Wood -> Stone -> Iron!", 2.2f);
    }

    private void TryUsePurifyingKnife()
    {
        if (Inventory.Instance == null) return;
        Inventory inv = Inventory.Instance;
        bool purifyAll = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        ItemData targetCorrupted = null;
        MeatSpecies targetSpecies = MeatSpecies.Game;

        if (inv.hotbarSlots != null)
        {
            for (int i = 0; i < inv.hotbarSlots.Length; i++)
            {
                var s = inv.hotbarSlots[i];
                if (s != null && s.item != null && s.quantity > 0 &&
                    MeatDataHelper.ResolveMeatInfo(s.item, out MeatSpecies sp, out MeatState st) &&
                    st == MeatState.Corrupted)
                {
                    targetCorrupted = s.item;
                    targetSpecies = sp;
                    break;
                }
            }
        }

        if (targetCorrupted == null && inv.Slots != null)
        {
            for (int i = 0; i < inv.Slots.Count; i++)
            {
                var s = inv.Slots[i];
                if (s != null && s.item != null && s.quantity > 0 &&
                    MeatDataHelper.ResolveMeatInfo(s.item, out MeatSpecies sp, out MeatState st) &&
                    st == MeatState.Corrupted)
                {
                    targetCorrupted = s.item;
                    targetSpecies = sp;
                    break;
                }
            }
        }

        if (targetCorrupted == null)
        {
            UIManager.Instance?.ShowTemporaryPrompt("🔪 No Corrupted Meat in Backpack — carry Corrupted Meat & press [RMB] (Shift: All) to purify!", 2.3f);
            return;
        }

        ItemData cleanMeat = MeatDataHelper.GetMeatItem(targetSpecies, MeatState.Raw);
        if (cleanMeat == null) return;

        int available = inv.GetTotalItemCount(targetCorrupted);
        int toPurify = purifyAll ? available : Mathf.Min(1, available);
        int removed = inv.RemoveFromTotalInventory(targetCorrupted, toPurify);
        if (removed <= 0) return;

        int added = inv.AddItemReturningAdded(cleanMeat, removed);
        if (added < removed)
        {
            WorldDropHelper.SpawnDrop(cleanMeat, removed - added, transform.position + transform.forward * 1.0f + Vector3.up * 0.4f, 0.35f);
        }

        if (currentAnimCoroutine != null) StopCoroutine(currentAnimCoroutine);
        currentAnimCoroutine = StartCoroutine(PickAttackRoutine(inv.GetActiveHotbarItem()));
        GetComponentInParent<PlayerCharacterCustomizer>()?.TriggerAttackPose(false, 0.28f);
        AshboundAudioManager.PlayRepairPingSound();
        AshboundVfxAndAnim.SpawnImpactBurst(
            transform.position + transform.forward * 0.7f + Vector3.up * 1.15f,
            Vector3.up,
            new Color(0.26f, 0.94f, 0.88f),
            new Color(1f, 0.88f, 0.40f),
            12,
            2.4f,
            0.05f);

        UIManager.Instance?.RefreshInventoryUI();
        UIManager.Instance?.RefreshHotbarUI();
        UIManager.Instance?.ShowTemporaryPrompt($"✨ Purified {removed}x {targetCorrupted.itemName} -> {cleanMeat.itemName}!", 2.2f);
    }

    public int GetPickaxePower()
    {
        if (!HasPickaxeEquipped()) return 0;
        ItemData item = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        string id = item != null && item.itemId != null ? item.itemId.ToLowerInvariant() : "";
        if (id.Contains("frost") || id.Contains("obsidian")) return 3;
        if (id.Contains("iron") || id.Contains("steel")) return 2;
        return 1;
    }

    public bool HasPickaxeEquipped()
    {
        if (Inventory.Instance == null) return false;
        ItemData item = Inventory.Instance.GetActiveHotbarItem();
        if (item == null) item = Inventory.Instance.GetActiveMainHandItem();
        if (item == null) return false;
        string id = item.itemId.ToLower();
        string name = item.itemName.ToLower();
        return (item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon) && 
               (id.Contains("pickaxe") || name.Contains("pickaxe"));
    }

    public bool HasShovelEquipped()
    {
        if (Inventory.Instance == null) return false;
        ItemData item = Inventory.Instance.GetActiveHotbarItem();
        if (item == null) item = Inventory.Instance.GetActiveMainHandItem();
        if (item == null) return false;
        string id = item.itemId.ToLower();
        string name = item.itemName.ToLower();
        return (item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon) && 
               (id.Contains("shovel") || name.Contains("shovel"));
    }

    public void TriggerDig()
    {
        ClearConsumeVisuals();
        if (currentAnimCoroutine != null) StopCoroutine(currentAnimCoroutine);
        currentAnimCoroutine = StartCoroutine(SwingRoutine());
    }

    // =========================================================================
    // FIRST PERSON WEAPON VISUALS & ANIMATION
    // =========================================================================
    public void RefreshHandheldVisual()
    {
        if (handAnchor == null) SetupHandAnchor();
        if (handAnchor == null) return;
        if (!isConsumeAnimActive) ClearConsumeVisuals();

        ItemData active = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        string id = active != null ? active.itemId : "fists";

        if (id == lastSpawnedItemId && currentModelObj != null) return;
        lastSpawnedItemId = id;

        if (currentModelObj != null)
        {
            Destroy(currentModelObj);
            currentModelObj = null;
        }

        if (active == null) return; // Empty hands / bare fists

        currentModelObj = BuildProceduralToolModel(active, handAnchor);
    }

    private GameObject BuildProceduralToolModel(ItemData item, Transform parent)
    {
        GameObject root = new GameObject("HeldModel_" + item.itemId);
        root.transform.SetParent(parent, false);

        string lowerId = item.itemId.ToLower();
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

        if (lowerId.Contains("torch"))
        {
            // Torch keeps dynamic flame & light while preferring our upgraded sculpted OBJ prefab
            GameObject torchPrefab = item.worldDropPrefab
                ?? AshboundAssetRegistry.GetPrefab("Drop_torch_Prefab")
                ?? AshboundAssetRegistry.GetPrefab("Torch");
            GameObject torchInst;
            if (torchPrefab != null)
            {
                torchInst = Instantiate(torchPrefab, root.transform);
                torchInst.name = "Torch_3D_Model";
                torchInst.transform.localPosition = new Vector3(0.02f, -0.18f, 0.06f);
                torchInst.transform.localRotation = Quaternion.Euler(14f, 0f, -8f);
                torchInst.transform.localScale = Vector3.one * 0.92f;
                foreach (var c in torchInst.GetComponentsInChildren<Collider>(true)) Destroy(c);
                WorldPickup wpTorch = torchInst.GetComponent<WorldPickup>();
                if (wpTorch != null) Destroy(wpTorch);
            }
            else
            {
                torchInst = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                torchInst.transform.SetParent(root.transform, false);
                torchInst.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                torchInst.transform.localScale = new Vector3(0.055f, 0.26f, 0.055f);
                RemoveCollider(torchInst);
                SetMaterialColor(torchInst, new Color(0.45f, 0.28f, 0.14f));
            }

            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(torchInst.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.56f, 0f);
            flame.transform.localScale = new Vector3(0.11f, 0.15f, 0.11f);
            RemoveCollider(flame);
            SetMaterialColor(flame, new Color(1.0f, 0.55f, 0.10f));

            Light l = torchInst.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.58f, 0.16f);
            l.range = 10f;
            l.intensity = 2.4f;
            l.shadows = LightShadows.Soft;

            bool isLit = Inventory.Instance != null && Inventory.Instance.IsActiveTorchLit();
            lastHeldTorchLitState = isLit;
            flame.SetActive(isLit);
            l.enabled = isLit;
            return root;
        }

        // Priority: use the item's unique bespoke 3D prefab when present (all 82 OBJ models + FBX)
        if (item.worldDropPrefab != null &&
            lowerId != "stone_axe" && lowerId != "iron_axe" && lowerId != "stone_pickaxe" && lowerId != "iron_pickaxe")
        {
            GameObject dropVis = Instantiate(item.worldDropPrefab, root.transform);
            dropVis.name = $"Held_{item.itemId}_3D";
            foreach (Collider c in dropVis.GetComponentsInChildren<Collider>(true)) Destroy(c);
            WorldPickup wp = dropVis.GetComponent<WorldPickup>();
            if (wp != null) Destroy(wp);

            if (lowerId.Contains("bow"))
            {
                dropVis.transform.localPosition = new Vector3(-0.02f, -0.22f, 0.08f);
                dropVis.transform.localRotation = Quaternion.Euler(0f, -15f, 8f);
                dropVis.transform.localScale = Vector3.one * 0.95f;
            }
            else if (lowerId.Contains("spear"))
            {
                dropVis.transform.localPosition = new Vector3(0.02f, -0.22f, 0.08f);
                dropVis.transform.localRotation = Quaternion.Euler(22f, 0f, -6f);
                dropVis.transform.localScale = Vector3.one * 0.92f;
            }
            else if (lowerId.Contains("sword"))
            {
                dropVis.transform.localPosition = new Vector3(0.02f, -0.14f, 0.08f);
                dropVis.transform.localRotation = Quaternion.Euler(14f, 0f, -8f);
                dropVis.transform.localScale = Vector3.one * 0.95f;
            }
            else if (lowerId.Contains("shield"))
            {
                dropVis.transform.localPosition = new Vector3(-0.14f, -0.18f, 0.14f);
                dropVis.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
                dropVis.transform.localScale = Vector3.one * 0.85f;
            }
            else if (lowerId.Contains("shovel"))
            {
                // Shovel OBJ has T-handle at +Y (0.78) and spade blade at Y=0: pitch -120° so T-handle sits in hand & spade points forward
                dropVis.transform.localPosition = new Vector3(0.02f, 0.14f, 0.36f);
                dropVis.transform.localRotation = Quaternion.Euler(-120f, 0f, -8f);
                dropVis.transform.localScale = Vector3.one * 0.95f;
            }
            else
            {
                dropVis.transform.localPosition = new Vector3(0.02f, -0.04f, 0.10f);
                dropVis.transform.localRotation = Quaternion.Euler(10f, 25f, -6f);
                Renderer[] dRends = dropVis.GetComponentsInChildren<Renderer>(true);
                if (dRends.Length > 0)
                {
                    Bounds db = dRends[0].bounds;
                    for (int r = 1; r < dRends.Length; r++) db.Encapsulate(dRends[r].bounds);
                    float maxDim = Mathf.Max(db.size.x, Mathf.Max(db.size.y, db.size.z));
                    float sc = maxDim > 0.01f ? Mathf.Clamp(0.24f / maxDim, 0.12f, 0.90f) : 0.65f;
                    dropVis.transform.localScale = Vector3.one * sc;
                }
                else
                {
                    dropVis.transform.localScale = Vector3.one * 0.65f;
                }
            }
            return root;
        }
        // 1. PICKAXE (Must be checked BEFORE axe because "pickaxe" contains "axe"!)
        if (lowerId.Contains("pickaxe"))
        {
            if (item.worldDropPrefab != null)
            {
                GameObject customPick = Instantiate(item.worldDropPrefab, root.transform);
                customPick.name = "Held_Pickaxe_3D";
                customPick.transform.localPosition = new Vector3(0.0f, -0.12f, 0.02f);
                customPick.transform.localRotation = Quaternion.Euler(14f, -12f, -6f);
                customPick.transform.localScale = Vector3.one * 0.86f;
                foreach (var c in customPick.GetComponentsInChildren<Collider>(true)) Destroy(c);
                return root;
            }
            GameObject pickPrefab = AshboundAssetRegistry.GetPrefab("Pickaxe_Held_Prefab")
                ?? Resources.Load<GameObject>("HeldModels/Pickaxe");

            GameObject pickInstance = null;
            if (pickPrefab != null)
            {
                pickInstance = Instantiate(pickPrefab, root.transform);
                pickInstance.name = "Pickaxe_3D_Model";
            }

            MeshFilter mf = pickInstance != null ? pickInstance.GetComponentInChildren<MeshFilter>() : null;

            // Self-healing: If prefab mesh is missing or null, directly load and bind the 3D model
            if (mf == null || mf.sharedMesh == null)
            {
                Mesh loadedMesh = AshboundAssetRegistry.GetMesh("Pickaxe_Normalized_Mesh");
                if (loadedMesh == null)
                {
                    GameObject fbx = AshboundAssetRegistry.GetPrefab("pickaxe");
                    if (fbx != null)
                    {
                        MeshFilter fbxMf = fbx.GetComponentInChildren<MeshFilter>(true);
                        if (fbxMf != null) loadedMesh = fbxMf.sharedMesh;
                    }
                }

                if (loadedMesh != null)
                {
                    if (pickInstance == null)
                    {
                        pickInstance = new GameObject("Pickaxe_3D_Model");
                        pickInstance.transform.SetParent(root.transform, false);
                    }
                    if (mf == null) mf = pickInstance.AddComponent<MeshFilter>();
                    mf.sharedMesh = loadedMesh;

                    MeshRenderer mr = pickInstance.GetComponent<MeshRenderer>();
                    if (mr == null) mr = pickInstance.AddComponent<MeshRenderer>();

                    Material woodMat = AshboundAssetRegistry.GetMaterial("Pickaxe_Handle_Mat");
                    Material headMat = AshboundAssetRegistry.GetMaterial("Pickaxe_Head_Mat");
                    if (woodMat != null && headMat != null)
                    {
                        mr.sharedMaterials = new Material[] { woodMat, headMat };
                    }
                }
            }

            if (pickInstance != null && mf != null && mf.sharedMesh != null)
            {
                pickInstance.transform.localPosition = new Vector3(0f, -0.04f, 0.05f);
                pickInstance.transform.localRotation = Quaternion.Euler(5f, 18f, -18f);

                // Ensure human-proportioned tool size (~0.55m)
                float meshH = mf.sharedMesh.bounds.size.y;
                float finalScale = 0.78f;
                if (meshH > 0.0001f && meshH < 0.20f)
                {
                    finalScale *= (0.55f / meshH);
                }
                pickInstance.transform.localScale = Vector3.one * finalScale;

                foreach (var c in pickInstance.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(c);
                }
                return root;
            }

            // Fallback Pickaxe
            if (pickInstance != null) Destroy(pickInstance);

            // Fallback Pickaxe
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.SetParent(root.transform, false);
            handle.transform.localScale = new Vector3(0.04f, 0.38f, 0.04f);
            RemoveCollider(handle);
            SetMaterialColor(handle, new Color(0.42f, 0.28f, 0.16f));

            GameObject pick = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pick.name = "PickHead";
            pick.transform.SetParent(root.transform, false);
            pick.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            pick.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
            pick.transform.localScale = new Vector3(0.28f, 0.06f, 0.05f);
            RemoveCollider(pick);
            SetMaterialColor(pick, new Color(0.45f, 0.48f, 0.52f));
            return root;
        }
        // 2. SHOVEL
        else if (lowerId.Contains("shovel"))
        {
            GameObject shovelPrefab = item.worldDropPrefab != null
                ? item.worldDropPrefab
                : (AshboundAssetRegistry.GetPrefab("Shovel_Held_Prefab")
                    ?? Resources.Load<GameObject>("HeldModels/Shovel"));

            if (shovelPrefab != null)
            {
                GameObject shovelInstance = Instantiate(shovelPrefab, root.transform);
                shovelInstance.name = "Shovel_3D_Model";
                shovelInstance.transform.localPosition = new Vector3(0.0f, -0.12f, 0.02f);
                shovelInstance.transform.localRotation = Quaternion.Euler(14f, -10f, -6f);
                shovelInstance.transform.localScale = Vector3.one * 0.84f;

                foreach (var c in shovelInstance.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(c);
                }
                return root;
            }

            // Procedural Shovel fallback
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "ShovelHandle";
            handle.transform.SetParent(root.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.10f, 0f);
            handle.transform.localScale = new Vector3(0.035f, 0.25f, 0.035f);
            RemoveCollider(handle);
            SetMaterialColor(handle, new Color(0.44f, 0.29f, 0.16f));

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "ShovelBlade";
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.34f, 0.02f);
            blade.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            blade.transform.localScale = new Vector3(0.18f, 0.16f, 0.025f);
            RemoveCollider(blade);
            SetMaterialColor(blade, new Color(0.55f, 0.58f, 0.62f));
            return root;
        }
        // 3. AXE (Only when NOT a pickaxe or shovel)
        else if (lowerId.Contains("axe"))
        {
            GameObject axePrefab = item.worldDropPrefab != null
                ? item.worldDropPrefab
                : (AshboundAssetRegistry.GetPrefab("Axe_Held_Prefab")
                    ?? Resources.Load<GameObject>("HeldModels/Axe"));

            if (axePrefab != null)
            {
                GameObject axeInstance = Instantiate(axePrefab, root.transform);
                axeInstance.name = "Axe_3D_Model";
                axeInstance.transform.localPosition = new Vector3(0.0f, -0.12f, 0.02f);
                axeInstance.transform.localRotation = Quaternion.Euler(14f, -10f, -6f);
                axeInstance.transform.localScale = Vector3.one * 0.86f;

                foreach (var c in axeInstance.GetComponentsInChildren<Collider>(true))
                {
                    Destroy(c);
                }
                return root;
            }

            // Fallback 1: Normalized Mesh Asset
            Mesh normMesh = AshboundAssetRegistry.GetMesh("Axe_Normalized_Mesh");
            if (normMesh != null)
            {
                GameObject axeModel = new GameObject("Axe_3D_Model");
                axeModel.transform.SetParent(root.transform, false);
                axeModel.transform.localPosition = new Vector3(0f, -0.04f, 0.05f);
                axeModel.transform.localRotation = Quaternion.Euler(5f, 18f, -18f);
                axeModel.transform.localScale = Vector3.one * 0.78f;

                MeshFilter mf = axeModel.AddComponent<MeshFilter>();
                mf.sharedMesh = normMesh;

                MeshRenderer mr = axeModel.AddComponent<MeshRenderer>();
                Material paletteMat = AshboundAssetRegistry.GetMaterial("Axe_Palette_Mat");
                mr.sharedMaterial = paletteMat ?? mat;
                return root;
            }

            // Fallback 2: Procedural handle + blade
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.transform.SetParent(root.transform, false);
            handle.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            handle.transform.localScale = new Vector3(0.03f, 0.10f, 0.03f);
            RemoveCollider(handle);
            SetMaterialColor(handle, new Color(0.42f, 0.26f, 0.14f));

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.14f, 0.04f);
            blade.transform.localScale = new Vector3(0.025f, 0.07f, 0.09f);
            RemoveCollider(blade);
            SetMaterialColor(blade, new Color(0.6f, 0.6f, 0.65f));
            return root;
        }
        else if (lowerId.Contains("torch"))
        {
            // 4. TORCH (Illuminates pitch black caves with dynamic point light)
            GameObject torchObj = new GameObject("Torch_Held_Model");
            torchObj.transform.SetParent(root.transform, false);
            torchObj.transform.localPosition = new Vector3(0f, -0.04f, 0.05f);
            torchObj.transform.localRotation = Quaternion.Euler(8f, 12f, -14f);

            // Shaft
            GameObject stick = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stick.name = "Stick";
            stick.transform.SetParent(torchObj.transform, false);
            stick.transform.localPosition = new Vector3(0f, 0.20f, 0f);
            stick.transform.localScale = new Vector3(0.04f, 0.20f, 0.04f);
            RemoveCollider(stick);
            SetMaterialColor(stick, new Color(0.38f, 0.24f, 0.14f));

            // Wrap
            GameObject wrap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wrap.name = "Wrap";
            wrap.transform.SetParent(torchObj.transform, false);
            wrap.transform.localPosition = new Vector3(0f, 0.40f, 0f);
            wrap.transform.localScale = new Vector3(0.075f, 0.09f, 0.075f);
            RemoveCollider(wrap);
            SetMaterialColor(wrap, new Color(0.22f, 0.18f, 0.16f));

            // Glowing flame
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = "Flame";
            flame.transform.SetParent(torchObj.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.47f, 0f);
            flame.transform.localScale = new Vector3(0.07f, 0.09f, 0.07f);
            RemoveCollider(flame);
            Material fMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            fMat.SetColor("_BaseColor", new Color(1f, 0.65f, 0.15f));
            fMat.EnableKeyword("_EMISSION");
            fMat.SetColor("_EmissionColor", new Color(1f, 0.65f, 0.15f) * 2.5f);
            flame.GetComponent<Renderer>().sharedMaterial = fMat;

            // Real dynamic Point Light for cave exploration
            GameObject lightGo = new GameObject("Held_Torch_Light");
            lightGo.transform.SetParent(torchObj.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.50f, 0f);
            Light l = lightGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.45f);
            l.range = 18f;
            l.intensity = 2.4f;
            l.shadows = LightShadows.Soft;

            bool isLit = Inventory.Instance != null && Inventory.Instance.IsActiveTorchLit();
            lastHeldTorchLitState = isLit;
            flame.SetActive(isLit);
            l.enabled = isLit;

            return root;
        }
        else if (lowerId.Contains("bow"))
        {
            // --- BOW MODEL ---
            GameObject limb = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            limb.name = "BowLimb";
            limb.transform.SetParent(root.transform, false);
            limb.transform.localScale = new Vector3(0.035f, 0.36f, 0.035f);
            RemoveCollider(limb);
            SetMaterialColor(limb, new Color(0.45f, 0.28f, 0.14f));

            GameObject bowString = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bowString.name = "BowString";
            bowString.transform.SetParent(root.transform, false);
            bowString.transform.localPosition = new Vector3(0f, 0f, -0.08f);
            bowString.transform.localScale = new Vector3(0.008f, 0.68f, 0.008f);
            RemoveCollider(bowString);
            SetMaterialColor(bowString, new Color(0.88f, 0.85f, 0.78f));
            return root;
        }
        else if (lowerId.Contains("spear"))
        {
            // --- SPEAR MODEL ---
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            shaft.transform.localScale = new Vector3(0.028f, 0.45f, 0.028f);
            RemoveCollider(shaft);
            SetMaterialColor(shaft, new Color(0.42f, 0.26f, 0.13f));

            GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.transform.SetParent(root.transform, false);
            tip.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            tip.transform.localScale = new Vector3(0.05f, 0.14f, 0.02f);
            RemoveCollider(tip);
            SetMaterialColor(tip, new Color(0.68f, 0.70f, 0.75f));
            return root;
        }
        else if (lowerId.Contains("purifying_knife"))
        {
            // --- PURIFYING BUTCHER KNIFE MODEL ---
            GameObject knifeRoot = new GameObject("PurifyingKnife_Held");
            knifeRoot.transform.SetParent(root.transform, false);
            knifeRoot.transform.localPosition = new Vector3(0.02f, -0.02f, 0.04f);
            knifeRoot.transform.localRotation = Quaternion.Euler(14f, -8f, -6f);

            GameObject grip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            grip.transform.SetParent(knifeRoot.transform, false);
            grip.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            grip.transform.localScale = new Vector3(0.036f, 0.14f, 0.044f);
            RemoveCollider(grip);
            SetMaterialColor(grip, new Color(0.28f, 0.16f, 0.09f));

            GameObject bolster = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bolster.transform.SetParent(knifeRoot.transform, false);
            bolster.transform.localPosition = new Vector3(0f, 0.12f, 0.01f);
            bolster.transform.localScale = new Vector3(0.050f, 0.024f, 0.078f);
            RemoveCollider(bolster);
            SetMaterialColor(bolster, new Color(0.80f, 0.62f, 0.24f));

            GameObject cleaver = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cleaver.transform.SetParent(knifeRoot.transform, false);
            cleaver.transform.localPosition = new Vector3(0f, 0.25f, 0.03f);
            cleaver.transform.localScale = new Vector3(0.018f, 0.25f, 0.095f);
            RemoveCollider(cleaver);
            SetMaterialColor(cleaver, new Color(0.82f, 0.88f, 0.92f));

            GameObject purifySpine = GameObject.CreatePrimitive(PrimitiveType.Cube);
            purifySpine.transform.SetParent(knifeRoot.transform, false);
            purifySpine.transform.localPosition = new Vector3(0f, 0.25f, 0.072f);
            purifySpine.transform.localScale = new Vector3(0.022f, 0.22f, 0.022f);
            RemoveCollider(purifySpine);
            Material pMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            Color pCol = new Color(0.22f, 0.92f, 0.86f);
            pMat.color = pCol;
            pMat.EnableKeyword("_EMISSION");
            pMat.SetColor("_EmissionColor", pCol * 1.1f);
            purifySpine.GetComponent<Renderer>().sharedMaterial = pMat;
            return root;
        }
        else if (lowerId.Contains("sword") || lowerId.Contains("club"))
        {
            // --- 3. SWORD / CLUB MODEL ---
            GameObject hilt = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hilt.transform.SetParent(root.transform, false);
            hilt.transform.localScale = new Vector3(0.04f, 0.12f, 0.04f);
            RemoveCollider(hilt);
            SetMaterialColor(hilt, new Color(0.35f, 0.22f, 0.12f));

            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.transform.SetParent(root.transform, false);
            blade.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            blade.transform.localScale = new Vector3(0.07f, 0.5f, 0.03f);
            RemoveCollider(blade);
            SetMaterialColor(blade, new Color(0.8f, 0.82f, 0.88f));
        }
        else if (lowerId.Contains("shield"))
        {
            // --- 4. SHIELD MODEL ---
            GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shield.transform.SetParent(root.transform, false);
            shield.transform.localPosition = new Vector3(-0.1f, 0.05f, 0.05f);
            shield.transform.localScale = new Vector3(0.38f, 0.48f, 0.06f);
            RemoveCollider(shield);
            SetMaterialColor(shield, new Color(0.35f, 0.4f, 0.5f));
        }
        else if (lowerId == "raw_fish")
        {
            // --- REALISTIC 3D RAW FISH MODEL IN HAND ---
            GameObject fishModel = null;
            GameObject fishFbx = AshboundAssetRegistry.GetPrefab("fish");
            if (fishFbx != null)
            {
                fishModel = Instantiate(fishFbx, root.transform);
                fishModel.name = "Fish_Handheld";
                var mBody = AshboundAssetRegistry.GetMaterial("Fish_Body_Mat");
                var mBelly = AshboundAssetRegistry.GetMaterial("Fish_Belly_Mat");
                var mFin = AshboundAssetRegistry.GetMaterial("Fish_Fin_Mat");
                var mEye = AshboundAssetRegistry.GetMaterial("Fish_Eye_Mat");
                if (mBody != null && mBelly != null && mFin != null && mEye != null)
                {
                    Material[] fishMats = new Material[] { mBody, mBelly, mFin, mEye };
                    foreach (var mr in fishModel.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        mr.sharedMaterials = fishMats;
                    }
                }
            }
            if (fishModel != null)
            {
                fishModel.transform.localPosition = new Vector3(0.04f, -0.06f, 0.16f);
                fishModel.transform.localRotation = Quaternion.Euler(75f, 25f, -15f);
                fishModel.transform.localScale = Vector3.one * 0.18f;
                foreach (var c in fishModel.GetComponentsInChildren<Collider>(true)) Destroy(c);
                return root;
            }
        }
        else if (lowerId == "clean_meat" || lowerId == "raw_poultry")
        {
            // --- 5. REALISTIC 3D RAW CHICKEN DRUMSTICK MEAT MODEL ---
            GameObject meatModel = null;
            GameObject heldPrefab = AshboundAssetRegistry.GetPrefab("ChickenMeat_Held_Prefab");
            if (heldPrefab != null)
            {
                meatModel = Instantiate(heldPrefab, root.transform);
                meatModel.name = "ChickenDrum_Handheld";
            }
            else
            {
                Mesh heldMesh = AshboundAssetRegistry.GetMesh("Chicken_Meat_Held_Mesh");
                Material meatMat = AshboundAssetRegistry.GetMaterial("Part_Meat")
                    ?? AshboundAssetRegistry.GetMaterial("Chicken_Meat");
                Material boneMat = AshboundAssetRegistry.GetMaterial("Part_Bone");
                if (heldMesh != null)
                {
                    meatModel = new GameObject("ChickenDrum_Handheld");
                    meatModel.transform.SetParent(root.transform, false);
                    MeshFilter mf = meatModel.AddComponent<MeshFilter>();
                    mf.sharedMesh = heldMesh;
                    MeshRenderer mr = meatModel.AddComponent<MeshRenderer>();
                    if (boneMat != null) mr.sharedMaterials = new Material[] { meatMat, boneMat };
                    else if (meatMat != null) mr.sharedMaterial = meatMat;
                }
            }
            if (meatModel != null)
            {
                // Position and orient drumstick: clearly upright in front of camera
                meatModel.transform.localPosition = new Vector3(0.04f, -0.05f, 0.14f);
                meatModel.transform.localRotation = Quaternion.Euler(20f, 15f, -12f);
                meatModel.transform.localScale = Vector3.one * 1.35f;

                foreach (var c in meatModel.GetComponentsInChildren<Collider>(true)) Destroy(c);
                return root;
            }

            // Fallback stylized drumstick primitive (bone shaft + meat head)
            GameObject drumBone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drumBone.name = "Bone";
            drumBone.transform.SetParent(root.transform, false);
            drumBone.transform.localPosition = new Vector3(0.04f, -0.06f, 0.12f);
            drumBone.transform.localScale = new Vector3(0.035f, 0.12f, 0.035f);
            RemoveCollider(drumBone);
            SetMaterialColor(drumBone, new Color(0.95f, 0.92f, 0.85f));

            GameObject drumMeat = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            drumMeat.name = "MeatHead";
            drumMeat.transform.SetParent(root.transform, false);
            drumMeat.transform.localPosition = new Vector3(0.04f, 0.06f, 0.14f);
            drumMeat.transform.localScale = new Vector3(0.14f, 0.18f, 0.14f);
            RemoveCollider(drumMeat);
            SetMaterialColor(drumMeat, new Color(0.78f, 0.42f, 0.18f));
            return root;
        }
        else if (lowerId.Contains("egg"))
        {
            // --- 6. REALISTIC LOW-POLY 3D EGG MODEL ---
            GameObject eggModel = null;
            bool isBrown = lowerId.Contains("brown");
            string heldPrefabKey = isBrown ? "BrownEgg_Held_Prefab" : "WhiteEgg_Held_Prefab";
            GameObject heldPrefab = AshboundAssetRegistry.GetPrefab(heldPrefabKey);
            if (heldPrefab != null)
            {
                eggModel = Instantiate(heldPrefab, root.transform);
                eggModel.name = isBrown ? "BrownEgg_Handheld" : "WhiteEgg_Handheld";
            }
            else
            {
                string fbxKey = isBrown ? "brown egg" : "white egg";
                GameObject fbx = AshboundAssetRegistry.GetPrefab(fbxKey)
                    ?? AshboundAssetRegistry.GetPrefab(isBrown ? "BrownEgg" : "WhiteEgg");
                if (fbx != null)
                {
                    eggModel = Instantiate(fbx, root.transform);
                    eggModel.name = isBrown ? "BrownEgg_Handheld" : "WhiteEgg_Handheld";
                }
            }
            if (eggModel != null)
            {
                eggModel.transform.localPosition = new Vector3(0.04f, -0.06f, 0.12f);
                eggModel.transform.localRotation = Quaternion.Euler(15f, 25f, -10f);
                eggModel.transform.localScale = Vector3.one * 1.0f;

                foreach (var c in eggModel.GetComponentsInChildren<Collider>(true)) Destroy(c);
                return root;
            }

            // Fallback egg primitive
            GameObject fallbackEgg = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fallbackEgg.name = "Egg_Fallback";
            fallbackEgg.transform.SetParent(root.transform, false);
            fallbackEgg.transform.localPosition = new Vector3(0.04f, -0.06f, 0.12f);
            fallbackEgg.transform.localScale = new Vector3(0.14f, 0.18f, 0.14f);
            RemoveCollider(fallbackEgg);
            SetMaterialColor(fallbackEgg, lowerId.Contains("brown") ? new Color(0.58f, 0.35f, 0.18f) : new Color(0.96f, 0.95f, 0.92f));
            return root;
        }
        else if (lowerId.Contains("rock") || lowerId.Contains("stone"))
        {
            // --- 7. REALISTIC LOW-POLY 3D STONE / ROCK MODEL IN HAND (Small, natural rock size) ---
            GameObject rockObj = new GameObject("Held_Stone_Model");
            rockObj.transform.SetParent(root.transform, false);
            rockObj.transform.localPosition = new Vector3(0.04f, -0.06f, 0.14f);
            rockObj.transform.localRotation = Quaternion.Euler(-15f, 35f, 15f);
            rockObj.transform.localScale = Vector3.one * 0.16f;

            MeshFilter mf = rockObj.AddComponent<MeshFilter>();
            MeshRenderer mr = rockObj.AddComponent<MeshRenderer>();

            GameObject rockFbx = AshboundAssetRegistry.GetPrefab("ground rock");
            Material rockMat = AshboundAssetRegistry.GetMaterial("Rock_Boulder_Mat");
            if (rockFbx != null)
            {
                MeshFilter fbxMf = rockFbx.GetComponentInChildren<MeshFilter>(true);
                if (fbxMf != null) mf.sharedMesh = fbxMf.sharedMesh;
            }
            if (rockMat != null) mr.sharedMaterial = rockMat;
            if (mf.sharedMesh == null)
            {
                GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                mf.sharedMesh = temp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(temp);
                rockObj.transform.localScale = new Vector3(0.12f, 0.09f, 0.11f);
            }
            if (mr.sharedMaterial == null)
            {
                Material rMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                rMat.color = new Color(0.55f, 0.55f, 0.58f);
                mr.sharedMaterial = rMat;
            }
            return root;
        }
        else if (lowerId.Contains("wood") && !lowerId.Contains("shield") && !lowerId.Contains("barricade"))
        {
            // --- 8. REALISTIC 3D WOOD LOG IN HAND ---
            GameObject woodObj = new GameObject("Held_Wood_Model");
            woodObj.transform.SetParent(root.transform, false);
            woodObj.transform.localPosition = new Vector3(0.03f, -0.06f, 0.16f);
            woodObj.transform.localRotation = Quaternion.Euler(25f, -20f, 35f);
            woodObj.transform.localScale = Vector3.one * 0.40f;

            MeshFilter mf = woodObj.AddComponent<MeshFilter>();
            MeshRenderer mr = woodObj.AddComponent<MeshRenderer>();

            GameObject woodPrefab = AshboundAssetRegistry.GetPrefab("Drop_Wood_Prefab");
            if (woodPrefab != null)
            {
                MeshFilter pMf = woodPrefab.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer pMr = woodPrefab.GetComponentInChildren<MeshRenderer>(true);
                if (pMf != null) mf.sharedMesh = pMf.sharedMesh;
                if (pMr != null) mr.sharedMaterials = pMr.sharedMaterials;
            }
            if (mf.sharedMesh == null)
            {
                GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mf.sharedMesh = cyl.GetComponent<MeshFilter>().sharedMesh;
                Destroy(cyl);
                woodObj.transform.localScale = new Vector3(0.12f, 0.22f, 0.12f);
            }
            if (mr.sharedMaterial == null)
            {
                Material wMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                wMat.color = new Color(0.48f, 0.32f, 0.18f);
                mr.sharedMaterial = wMat;
            }
            return root;
        }
        else if (lowerId.Contains("stick"))
        {
            // --- 9. REALISTIC 3D STICK BRANCH IN HAND ---
            GameObject stickObj = new GameObject("Held_Stick_Model");
            stickObj.transform.SetParent(root.transform, false);
            stickObj.transform.localPosition = new Vector3(0.03f, -0.04f, 0.16f);
            stickObj.transform.localRotation = Quaternion.Euler(15f, 10f, -15f);
            stickObj.transform.localScale = Vector3.one * 0.65f;

            MeshFilter mf = stickObj.AddComponent<MeshFilter>();
            MeshRenderer mr = stickObj.AddComponent<MeshRenderer>();

            GameObject stickPrefab = AshboundAssetRegistry.GetPrefab("Drop_Stick_Prefab");
            if (stickPrefab != null)
            {
                MeshFilter pMf = stickPrefab.GetComponentInChildren<MeshFilter>(true);
                MeshRenderer pMr = stickPrefab.GetComponentInChildren<MeshRenderer>(true);
                if (pMf != null) mf.sharedMesh = pMf.sharedMesh;
                if (pMr != null) mr.sharedMaterials = pMr.sharedMaterials;
            }
            if (mf.sharedMesh == null)
            {
                GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mf.sharedMesh = cyl.GetComponent<MeshFilter>().sharedMesh;
                Destroy(cyl);
                stickObj.transform.localScale = new Vector3(0.04f, 0.30f, 0.04f);
            }
            if (mr.sharedMaterial == null)
            {
                Material sMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                sMat.color = new Color(0.40f, 0.28f, 0.16f);
                mr.sharedMaterial = sMat;
            }
            return root;
        }
        else
        {
            // Resource / held item fallback: instantiate item's worldDropPrefab or Drop_<id>_Prefab normalized cleanly
            GameObject dropPref = item.worldDropPrefab
                ?? AshboundAssetRegistry.GetPrefab($"Drop_{item.itemId}_Prefab");
            if (dropPref != null)
            {
                GameObject heldVis = Instantiate(dropPref, root.transform);
                heldVis.name = $"Held_{item.itemId}_Fallback3D";
                foreach (Collider c in heldVis.GetComponentsInChildren<Collider>(true)) Destroy(c);
                WorldPickup wp = heldVis.GetComponent<WorldPickup>();
                if (wp != null) Destroy(wp);
                DropBobAnimation bob = heldVis.GetComponent<DropBobAnimation>();
                if (bob != null) Destroy(bob);

                heldVis.transform.localPosition = new Vector3(0.01f, -0.02f, 0.08f);
                heldVis.transform.localRotation = Quaternion.Euler(14f, 22f, -10f);
                Renderer[] rends = heldVis.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float scale = maxDim > 0.01f ? Mathf.Clamp(0.22f / maxDim, 0.10f, 0.90f) : 0.45f;
                    heldVis.transform.localScale = Vector3.one * scale;
                }
            }
            else
            {
                GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.transform.SetParent(root.transform, false);
                block.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
                RemoveCollider(block);
                SetMaterialColor(block, new Color(0.6f, 0.6f, 0.65f));
            }
        }

        return root;
    }

    private void RemoveCollider(GameObject obj)
    {
        Collider c = obj.GetComponent<Collider>();
        if (c != null) Destroy(c);
    }

    private void SetMaterialColor(GameObject obj, Color color)
    {
        Renderer r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Sprites/Default");
            if (urpLit != null)
            {
                Material urpMat = new Material(urpLit);
                urpMat.SetColor("_BaseColor", color);
                urpMat.color = color;
                r.sharedMaterial = urpMat;
            }
            else
            {
                r.material.color = color;
            }
        }
    }

    private static bool IsCarryingHeavyItem(ItemData item)
    {
        if (item == null) return false;
        if (item.category == ItemCategory.Building) return true;
        string id = item.itemId != null ? item.itemId.ToLowerInvariant() : "";
        return id.Contains("log") || id == "wood" || id.Contains("campfire") ||
               id.Contains("table") || id.Contains("furnace") || id.Contains("pot") || id.Contains("station");
    }

    private void UpdateIdleOrCarryHandPose(ItemData activeItem)
    {
        bool carrying = IsCarryingHeavyItem(activeItem);
        animRig?.SetCarrying(carrying);
        if (handAnchor == null || currentAnimCoroutine != null) return;

        string id = activeItem != null && activeItem.itemId != null ? activeItem.itemId.ToLowerInvariant() : "";
        bool guardingWithShield = id.Contains("shield") && Input.GetMouseButton(1);
        bool aimingBow = id.Contains("bow") && Input.GetMouseButton(1);

        // Coupled locomotion bob based on horizontal movement speed
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool isMoving = (h * h + v * v) > 0.05f;
        bool sprinting = isMoving && Input.GetKey(KeyCode.LeftShift);
        float bobFreq = sprinting ? 11.5f : (isMoving ? 7.8f : (carrying ? 2.4f : 1.7f));
        float bobAmp = sprinting ? 0.020f : (isMoving ? 0.011f : (carrying ? 0.012f : 0.005f));

        float swayY = Mathf.Sin(Time.time * bobFreq) * bobAmp;
        float swayX = isMoving ? Mathf.Cos(Time.time * bobFreq * 0.5f) * bobAmp * 0.8f : 0f;

        Vector3 targetPos = (carrying ? carryHandPos : defaultHandPos) + new Vector3(swayX, swayY, 0f);
        Quaternion targetRot = carrying ? carryHandRot : defaultHandRot;

        if (guardingWithShield)
        {
            targetPos = defaultHandPos + new Vector3(-0.22f, 0.06f, 0.14f);
            targetRot = defaultHandRot * Quaternion.Euler(8f, -38f, 10f);
        }
        else if (aimingBow)
        {
            targetPos = defaultHandPos + new Vector3(-0.14f, 0.05f, 0.04f);
            targetRot = defaultHandRot * Quaternion.Euler(4f, -18f, 8f);
        }

        handAnchor.localPosition = Vector3.Lerp(handAnchor.localPosition, targetPos, 14f * Time.deltaTime);
        handAnchor.localRotation = Quaternion.Slerp(handAnchor.localRotation, targetRot, 14f * Time.deltaTime);
    }

    private IEnumerator PlaySwingWhooshDelayed(float delaySeconds)
    {
        yield return new WaitForSeconds(delaySeconds);
        if (!PlayerMovement.IsGameplayInputBlocked)
            AshboundAudioManager.PlaySwingWhooshSound();
    }

    private IEnumerator PickAttackRoutine(ItemData tool)
    {
        string id = tool != null && tool.itemId != null ? tool.itemId.ToLowerInvariant() : "";
        if (id.Contains("pickaxe")) return MinePickRoutine();
        if (id.Contains("axe")) return ChopRoutine();
        if (id.Contains("spear")) return SpearThrustRoutine();
        if (id.Contains("shovel")) return ShovelDigRoutine();
        return SwingRoutine();
    }

    private IEnumerator MinePickRoutine()
    {
        if (handAnchor == null) yield break;
        float duration = 0.30f, elapsed = 0f;
        Vector3 windPos = defaultHandPos + new Vector3(0.02f, 0.19f, -0.06f);
        Quaternion windRot = defaultHandRot * Quaternion.Euler(-52f, 4f, -4f);
        Vector3 strikePos = defaultHandPos + new Vector3(-0.02f, -0.16f, 0.22f);
        Quaternion strikeRot = defaultHandRot * Quaternion.Euler(78f, 0f, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t < 0.28f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / 0.28f);
                handAnchor.localPosition = Vector3.Lerp(defaultHandPos, windPos, s);
                handAnchor.localRotation = Quaternion.Slerp(defaultHandRot, windRot, s);
            }
            else if (t < 0.54f)
            {
                float s = (t - 0.28f) / 0.26f;
                handAnchor.localPosition = Vector3.Lerp(windPos, strikePos, s * s);
                handAnchor.localRotation = Quaternion.Slerp(windRot, strikeRot, s * s);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - 0.54f) / 0.46f);
                handAnchor.localPosition = Vector3.Lerp(strikePos, defaultHandPos, s);
                handAnchor.localRotation = Quaternion.Slerp(strikeRot, defaultHandRot, s);
            }
            yield return null;
        }
        handAnchor.localPosition = defaultHandPos;
        handAnchor.localRotation = defaultHandRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator SpearThrustRoutine()
    {
        if (handAnchor == null) yield break;
        float duration = 0.26f, elapsed = 0f;
        Vector3 chamberPos = defaultHandPos + new Vector3(0.04f, -0.02f, -0.16f);
        Vector3 thrustPos = defaultHandPos + new Vector3(-0.04f, 0.02f, 0.36f);
        Quaternion thrustRot = defaultHandRot * Quaternion.Euler(14f, -6f, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t < 0.22f)
            {
                handAnchor.localPosition = Vector3.Lerp(defaultHandPos, chamberPos, t / 0.22f);
            }
            else if (t < 0.52f)
            {
                float s = (t - 0.22f) / 0.30f;
                handAnchor.localPosition = Vector3.Lerp(chamberPos, thrustPos, s * s);
                handAnchor.localRotation = Quaternion.Slerp(defaultHandRot, thrustRot, s);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - 0.52f) / 0.48f);
                handAnchor.localPosition = Vector3.Lerp(thrustPos, defaultHandPos, s);
                handAnchor.localRotation = Quaternion.Slerp(thrustRot, defaultHandRot, s);
            }
            yield return null;
        }
        handAnchor.localPosition = defaultHandPos;
        handAnchor.localRotation = defaultHandRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator ShovelDigRoutine()
    {
        if (handAnchor == null) yield break;
        float duration = 0.32f, elapsed = 0f;
        Vector3 plungePos = defaultHandPos + new Vector3(0f, -0.18f, 0.24f);
        Quaternion plungeRot = defaultHandRot * Quaternion.Euler(52f, 0f, -8f);
        Vector3 scoopPos = defaultHandPos + new Vector3(-0.08f, 0.12f, 0.10f);
        Quaternion scoopRot = defaultHandRot * Quaternion.Euler(-28f, -18f, 22f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t < 0.40f)
            {
                float s = t / 0.40f;
                handAnchor.localPosition = Vector3.Lerp(defaultHandPos, plungePos, s * s);
                handAnchor.localRotation = Quaternion.Slerp(defaultHandRot, plungeRot, s);
            }
            else if (t < 0.70f)
            {
                float s = (t - 0.40f) / 0.30f;
                handAnchor.localPosition = Vector3.Lerp(plungePos, scoopPos, s);
                handAnchor.localRotation = Quaternion.Slerp(plungeRot, scoopRot, s);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - 0.70f) / 0.30f);
                handAnchor.localPosition = Vector3.Lerp(scoopPos, defaultHandPos, s);
                handAnchor.localRotation = Quaternion.Slerp(scoopRot, defaultHandRot, s);
            }
            yield return null;
        }
        handAnchor.localPosition = defaultHandPos;
        handAnchor.localRotation = defaultHandRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator BowReleaseRoutine()
    {
        if (handAnchor == null) yield break;
        float duration = 0.22f, elapsed = 0f;
        Vector3 drawPos = defaultHandPos + new Vector3(-0.10f, 0.04f, -0.08f);
        Vector3 kickPos = defaultHandPos + new Vector3(-0.10f, 0.07f, 0.08f);
        Quaternion kickRot = defaultHandRot * Quaternion.Euler(-14f, -12f, 4f);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t < 0.30f)
            {
                handAnchor.localPosition = Vector3.Lerp(drawPos, kickPos, t / 0.30f);
                handAnchor.localRotation = Quaternion.Slerp(defaultHandRot, kickRot, t / 0.30f);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - 0.30f) / 0.70f);
                handAnchor.localPosition = Vector3.Lerp(kickPos, defaultHandPos, s);
                handAnchor.localRotation = Quaternion.Slerp(kickRot, defaultHandRot, s);
            }
            yield return null;
        }
        handAnchor.localPosition = defaultHandPos;
        handAnchor.localRotation = defaultHandRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator ChopRoutine()
    {
        if (handAnchor == null) yield break;
        float duration = 0.30f;
        float elapsed = 0f;
        Vector3 startPos = defaultHandPos;
        Quaternion startRot = defaultHandRot;
        Vector3 highWindup = defaultHandPos + new Vector3(0.09f, 0.15f, -0.06f);
        Quaternion highRot = defaultHandRot * Quaternion.Euler(-48f, 20f, -24f);
        Vector3 chopStrike = defaultHandPos + new Vector3(-0.15f, -0.14f, 0.21f);
        Quaternion chopRot = defaultHandRot * Quaternion.Euler(72f, -26f, 24f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t < 0.28f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t / 0.28f);
                handAnchor.localPosition = Vector3.Lerp(startPos, highWindup, s);
                handAnchor.localRotation = Quaternion.Slerp(startRot, highRot, s);
            }
            else if (t < 0.56f)
            {
                float s = (t - 0.28f) / 0.28f;
                float snap = s * s * s;
                handAnchor.localPosition = Vector3.Lerp(highWindup, chopStrike, snap);
                handAnchor.localRotation = Quaternion.Slerp(highRot, chopRot, snap);
            }
            else
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - 0.56f) / 0.44f);
                handAnchor.localPosition = Vector3.Lerp(chopStrike, startPos, s);
                handAnchor.localRotation = Quaternion.Slerp(chopRot, startRot, s);
            }
            yield return null;
        }
        handAnchor.localPosition = startPos;
        handAnchor.localRotation = startRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator SwingRoutine()
    {
        if (handAnchor == null) yield break;

        float duration = 0.26f;
        float elapsed = 0f;

        Vector3 startPos = defaultHandPos;
        Quaternion startRot = defaultHandRot;

        // Stage 1: Quick upward & back windup
        Vector3 windupPos = defaultHandPos + new Vector3(0.05f, 0.07f, -0.06f);
        Quaternion windupRot = defaultHandRot * Quaternion.Euler(-18f, 15f, -12f);

        // Stage 2: Fast Impact Chop forward and downward
        Vector3 strikePos = defaultHandPos + new Vector3(-0.14f, -0.10f, 0.22f);
        Quaternion strikeRot = defaultHandRot * Quaternion.Euler(46f, -36f, 22f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            if (t < 0.20f)
            {
                // Windup (0.0 to 0.20)
                float subT = t / 0.20f;
                handAnchor.localPosition = Vector3.Lerp(startPos, windupPos, Mathf.SmoothStep(0f, 1f, subT));
                handAnchor.localRotation = Quaternion.Slerp(startRot, windupRot, Mathf.SmoothStep(0f, 1f, subT));
            }
            else if (t < 0.52f)
            {
                // Fast Impact Chop (0.20 to 0.52)
                float subT = (t - 0.20f) / 0.32f;
                handAnchor.localPosition = Vector3.Lerp(windupPos, strikePos, subT * subT);
                handAnchor.localRotation = Quaternion.Slerp(windupRot, strikeRot, subT * subT);
            }
            else
            {
                // Smooth Recovery back to Idle (0.52 to 1.0)
                float subT = (t - 0.52f) / 0.48f;
                handAnchor.localPosition = Vector3.Lerp(strikePos, startPos, Mathf.SmoothStep(0f, 1f, subT));
                handAnchor.localRotation = Quaternion.Slerp(strikeRot, startRot, Mathf.SmoothStep(0f, 1f, subT));
            }
            yield return null;
        }

        handAnchor.localPosition = startPos;
        handAnchor.localRotation = startRot;
        currentAnimCoroutine = null;
    }

    private IEnumerator EatRoutine(ItemData food)
    {
        if (handAnchor == null)
        {
            ClearConsumeVisuals();
            currentAnimCoroutine = null;
            yield break;
        }

        isConsumeAnimActive = true;
        ClearConsumeVisuals();
        isConsumeAnimActive = true;

        string foodId = food != null && !string.IsNullOrEmpty(food.itemId) ? food.itemId.ToLowerInvariant() : "";
        bool isDrink = foodId.Contains("water") || foodId.Contains("coconut") || foodId.Contains("juice") || foodId.Contains("brew") || foodId.Contains("soup") || foodId.Contains("stew");

        if (currentModelObj != null) currentModelObj.SetActive(false);

        activeConsumeVisual = SpawnConsumeVisualModel(food, isDrink);

        Vector3 startPos = defaultHandPos;
        Quaternion startRot = defaultHandRot;
        Vector3 mouthPos = new Vector3(0.13f, -0.09f, 0.36f);
        Quaternion mouthRot = Quaternion.Euler(-22f, -24f, 18f);

        // Phase 1: Lift food cleanly up to mouth (0.24s)
        float raiseDur = 0.24f;
        float t = 0f;
        while (t < raiseDur)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / raiseDur));
            handAnchor.localPosition = Vector3.Lerp(startPos, mouthPos, k);
            handAnchor.localRotation = Quaternion.Slerp(startRot, mouthRot, k);
            yield return null;
        }

        // Phase 2: Natural bite / sip animation with single clean sound (no chaotic clip overlap!)
        for (int bite = 0; bite < 2; bite++)
        {
            if (bite == 0)
            {
                if (isDrink) AshboundAudioManager.PlayDrinkSound();
                else AshboundAudioManager.PlayEatSound();
            }

            if (playerCamera != null)
            {
                Color pColA = isDrink ? new Color(0.45f, 0.85f, 1f) : new Color(0.85f, 0.45f, 0.22f);
                Color pColB = isDrink ? new Color(0.82f, 0.96f, 1f) : new Color(0.95f, 0.72f, 0.35f);
                AshboundVfxAndAnim.SpawnImpactBurst(
                    playerCamera.position + playerCamera.forward * 0.42f - playerCamera.up * 0.10f,
                    playerCamera.forward * 0.3f + Vector3.down * 0.4f, pColA, pColB, 5, 1.4f, 0.03f);
            }

            float bt = 0f;
            float bDur = 0.22f;
            while (bt < bDur)
            {
                bt += Time.deltaTime;
                float pulse = Mathf.Sin((bt / bDur) * Mathf.PI);
                handAnchor.localPosition = mouthPos + new Vector3(0f, -0.025f * pulse, -0.03f * pulse);
                handAnchor.localRotation = mouthRot * Quaternion.Euler(14f * pulse, 0f, 0f);
                yield return null;
            }
        }

        // Phase 3: Lower hand & restore equipped tool cleanly (0.20s)
        float dropDur = 0.20f;
        t = 0f;
        while (t < dropDur)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dropDur));
            handAnchor.localPosition = Vector3.Lerp(mouthPos, startPos, k);
            handAnchor.localRotation = Quaternion.Slerp(mouthRot, startRot, k);
            yield return null;
        }

        ClearConsumeVisuals();
        handAnchor.localPosition = startPos;
        handAnchor.localRotation = startRot;
        lastSpawnedItemId = "__restore__";
        currentAnimCoroutine = null;
        RefreshHandheldVisual();
    }

    private GameObject SpawnConsumeVisualModel(ItemData food, bool isDrink)
    {
        GameObject holder = new GameObject("ConsumeItem_InHand");
        holder.transform.SetParent(handAnchor, false);
        holder.transform.localPosition = new Vector3(0.01f, -0.03f, 0.07f);
        holder.transform.localRotation = Quaternion.Euler(10f, 18f, -12f);

        GameObject pref = food != null ? food.worldDropPrefab : null;
        if (pref == null && food != null && !string.IsNullOrEmpty(food.itemId))
        {
            pref = AshboundAssetRegistry.GetPrefab($"Drop_{food.itemId}_Prefab")
                ?? AshboundAssetRegistry.GetPrefab("Drop_cooked_beef_Prefab")
                ?? AshboundAssetRegistry.GetPrefab("Drop_apple_Prefab");
        }

        if (pref != null)
        {
            GameObject vis = Instantiate(pref, holder.transform);
            foreach (Collider c in vis.GetComponentsInChildren<Collider>(true)) Destroy(c);
            WorldPickup wp = vis.GetComponent<WorldPickup>();
            if (wp != null) Destroy(wp);
            DropBobAnimation bob = vis.GetComponent<DropBobAnimation>();
            if (bob != null) Destroy(bob);

            // Auto-normalize any world drop prefab to palm size (~15cm) and center bounds inside hand
            Renderer[] rends = vis.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float scale = maxDim > 0.01f ? Mathf.Clamp(0.15f / maxDim, 0.08f, 0.75f) : 0.25f;
                vis.transform.localScale = Vector3.one * scale;

                // Recompute post-scale bounds and offset mesh center cleanly into palm
                b = rends[0].bounds;
                for (int r = 1; r < rends.Length; r++) b.Encapsulate(rends[r].bounds);
                Vector3 localOffset = holder.transform.InverseTransformPoint(b.center);
                vis.transform.localPosition += (new Vector3(0.0f, -0.028f, 0.01f) - localOffset);
            }
            else
            {
                vis.transform.localScale = Vector3.one * 0.24f;
            }
        }
        else
        {
            GameObject prim = GameObject.CreatePrimitive(isDrink ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            prim.transform.SetParent(holder.transform, false);
            RemoveCollider(prim);
            prim.transform.localScale = isDrink ? new Vector3(0.11f, 0.14f, 0.11f) : new Vector3(0.13f, 0.10f, 0.11f);
            SetMaterialColor(prim, isDrink ? new Color(0.28f, 0.68f, 0.90f) : new Color(0.74f, 0.36f, 0.18f));
        }
        return holder;
    }

    private void UpdateHeldTorchVisualState(bool isLit)
    {
        if (currentModelObj == null) return;
        Transform flameTr = currentModelObj.transform.Find("Torch_3D_Model/Flame");
        if (flameTr == null)
        {
            foreach (var tr in currentModelObj.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "Flame") { flameTr = tr; break; }
            }
        }
        if (flameTr != null) flameTr.gameObject.SetActive(isLit);

        Light torchLight = currentModelObj.GetComponentInChildren<Light>(true);
        if (torchLight != null) torchLight.enabled = isLit;
    }

    private void TryFireBow(ItemData bowItem)
    {
        if (Inventory.Instance == null || playerCamera == null) return;

        ItemData fireArrow = AshboundAssetRegistry.GetItem("fire_arrow");
        ItemData sunArrow = AshboundAssetRegistry.GetItem("sun_arrow");
        ItemData poisonArrow = AshboundAssetRegistry.GetItem("poison_arrow");
        ItemData normalArrow = AshboundAssetRegistry.GetItem("wooden_arrow");

        ItemData ammoUsed = null;
        bool isPoison = false;
        float bonusDmg = 0f;
        if (fireArrow != null && Inventory.Instance.HasItem(fireArrow, 1))
        {
            ammoUsed = fireArrow;
            bonusDmg = 24f;
        }
        else if (sunArrow != null && Inventory.Instance.HasItem(sunArrow, 1))
        {
            ammoUsed = sunArrow;
            bonusDmg = 16f;
        }
        else if (poisonArrow != null && Inventory.Instance.HasItem(poisonArrow, 1))
        {
            ammoUsed = poisonArrow;
            isPoison = true;
        }
        else if (normalArrow != null && Inventory.Instance.HasItem(normalArrow, 1))
        {
            ammoUsed = normalArrow;
        }

        if (ammoUsed == null)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("🏹 Out of Arrows! Craft Arrows inside Backpack [I] (Stick + Stone + Feather).", 2.2f);
            return;
        }

        if (!Inventory.Instance.RemoveItem(ammoUsed, 1)) return;

        ClearConsumeVisuals();
        if (currentAnimCoroutine != null) StopCoroutine(currentAnimCoroutine);
        currentAnimCoroutine = StartCoroutine(BowReleaseRoutine());

        Vector3 spawnPos = playerCamera.position + playerCamera.forward * 0.65f;
        GameObject arrowGo;
        if (ammoUsed.worldDropPrefab != null)
        {
            arrowGo = Instantiate(ammoUsed.worldDropPrefab, spawnPos, Quaternion.LookRotation(playerCamera.forward));
            arrowGo.name = isPoison ? "VenomArrow_Projectile" : "WoodenArrow_Projectile";
            foreach (Collider c in arrowGo.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var wp = arrowGo.GetComponent<WorldPickup>();
            if (wp != null) Destroy(wp);
            var bob = arrowGo.GetComponent<DropBobAnimation>();
            if (bob != null) Destroy(bob);
        }
        else
        {
            arrowGo = new GameObject(isPoison ? "VenomArrow_Projectile" : "WoodenArrow_Projectile");
            arrowGo.transform.position = spawnPos;
            GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shaft.transform.SetParent(arrowGo.transform, false);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shaft.transform.localScale = new Vector3(0.025f, 0.35f, 0.025f);
            RemoveCollider(shaft);
            SetMaterialColor(shaft, isPoison ? new Color(0.25f, 0.85f, 0.25f) : new Color(0.58f, 0.40f, 0.20f));
        }

        ArrowProjectile proj = arrowGo.AddComponent<ArrowProjectile>();
        float dmg = (bowItem.toolAttackPower > 0 ? bowItem.toolAttackPower + 10f : 32f) + bonusDmg;
        proj.Launch(playerCamera.forward, transform.root, dmg, isPoison);
        AshboundAudioManager.PlayToolImpact(ToolImpactKind.BowTwang);
    }
}
