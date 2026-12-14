using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Placed building frame that requires resource delivery before becoming functional.
/// Player approaches and presses [E] to deliver resources from their HOTBAR (not full inventory).
/// Once all requirements are met, the structure becomes fully built and functional.
/// Implements IInteractable for [E] pickup system.
/// </summary>
public class BuildableStructure : MonoBehaviour, IInteractable, IUpgradable
{
    // Active player-placed structures for tree exclusion & spatial queries
    public static readonly List<BuildableStructure> AllStructures = new List<BuildableStructure>();

    void OnEnable()
    {
        if (!AllStructures.Contains(this))
        {
            AllStructures.Add(this);
        }
    }

    void OnDisable()
    {
        AllStructures.Remove(this);
    }

    [Header("Build Data (Set at runtime)")]
    public BuildableData buildData;

    [Header("State")]
    public bool isCompleted = false;
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    public void Repair(float amount)
    {
        if (currentHealth >= maxHealth) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.Max(1f, amount));
        AshboundAudioManager.PlayRepairPingSound();
        AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.06f, 0.18f);
        UIManager.Instance?.ShowTemporaryPrompt($"🔨 Repaired {buildData?.buildableName ?? "Structure"} ({Mathf.RoundToInt(currentHealth)}/{Mathf.RoundToInt(maxHealth)} HP)", 1.8f);
    }

    /// <summary>
    /// Upgrades a completed Wood structure to Stone, or Stone structure to Iron in-place using a Repair Hammer and Iron Nails.
    /// </summary>
    public bool TryUpgradeTierWithHammer()
    {
        if (!isCompleted || buildData == null || Inventory.Instance == null) return false;
        string bid = (buildData.buildableId ?? "").ToLowerInvariant();
        string nextId = bid switch
        {
            "wooden_wall" => "stone_wall",
            "wooden_door" => "stone_door",
            "wooden_floor" => "stone_floor",
            "stone_wall" => "iron_wall",
            "stone_door" => "iron_door",
            "stone_floor" => "iron_floor",
            _ => null
        };
        if (string.IsNullOrEmpty(nextId))
        {
            UIManager.Instance?.ShowTemporaryPrompt($"🔨 {buildData.buildableName} is already at max structural tier!", 1.8f);
            return false;
        }

        AshboundV160ContentBootstrap.EnsureInitialized();
        BuildableData nextData = AshboundV160ContentBootstrap.FindExtraBuildable(nextId);
        if (nextData == null || nextData.builtPrefab == null) return false;

        bool toIron = nextId.StartsWith("iron_");
        ItemData primaryMat = AshboundAssetRegistry.GetItem(toIron ? "iron_ingot" : "stone");
        int primaryCost = toIron ? 2 : 3;
        ItemData nailItem = AshboundAssetRegistry.GetItem("iron_nails");
        int nailCost = toIron ? 4 : 2;

        Inventory inv = Inventory.Instance;
        int havePrimary = primaryMat != null ? inv.GetTotalItemCount(primaryMat) : 0;
        int haveNails = nailItem != null ? inv.GetTotalItemCount(nailItem) : 0;

        if ((primaryMat != null && havePrimary < primaryCost) || (nailItem != null && haveNails < nailCost))
        {
            string pName = primaryMat != null ? primaryMat.itemName : (toIron ? "Iron Ingot" : "Stone");
            UIManager.Instance?.ShowTemporaryPrompt(
                $"🔨 Upgrade to {nextData.buildableName} needs: {primaryCost}x {pName} ({havePrimary}) + {nailCost}x Iron Nails ({haveNails})", 3.0f);
            return false;
        }

        if (primaryMat != null) inv.RemoveFromTotalInventory(primaryMat, primaryCost);
        if (nailItem != null) inv.RemoveFromTotalInventory(nailItem, nailCost);

        GameObject upgradedObj = Instantiate(nextData.builtPrefab, transform.position, transform.rotation);
        upgradedObj.name = nextData.buildableName + "_Built";

        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            upgradedObj.layer = interactLayer;
            foreach (Transform t in upgradedObj.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = interactLayer;
        }

        BuildableStructure nextBs = upgradedObj.GetComponent<BuildableStructure>() ?? upgradedObj.AddComponent<BuildableStructure>();
        nextBs.Initialize(nextData);
        nextBs.RestoreSavedProgress(true, null, null);
        nextBs.currentHealth = nextBs.maxHealth;

        AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
        AshboundAudioManager.PlayRepairPingSound();
        AshboundVfxAndAnim.PlayPulseBounce(nextBs, upgradedObj.transform, 1.14f, 0.28f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 1.1f, Vector3.up,
            toIron ? new Color(0.75f, 0.85f, 1.0f) : new Color(0.65f, 0.65f, 0.62f), Color.white, 14, 3.6f, 0.08f);
        UIManager.Instance?.ShowTemporaryPrompt($"⚒️ Upgraded to {nextData.buildableName} ({Mathf.RoundToInt(nextBs.maxHealth)} HP)!", 2.5f);

        Destroy(gameObject);
        return true;
    }

    // Track delivered resources
    private Dictionary<string, int> deliveredResources = new Dictionary<string, int>();

    [System.Serializable]
    private struct SavedRendererMaterials
    {
        public Renderer renderer;
        public Material[] originalMats;
    }
    private List<SavedRendererMaterials> savedMaterials = new List<SavedRendererMaterials>();

    public void Initialize(BuildableData data)
    {
        buildData = data;
        isCompleted = false;
        string bid = (data?.buildableId ?? "").ToLowerInvariant();
        maxHealth = bid.StartsWith("iron_") ? 520f : (bid.StartsWith("stone_") ? 280f : 100f);
        currentHealth = maxHealth;
        deliveredResources.Clear();

        // Cache original materials before any frame tint is applied
        savedMaterials.Clear();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r != null && r.sharedMaterials != null)
            {
                savedMaterials.Add(new SavedRendererMaterials
                {
                    renderer = r,
                    originalMats = (Material[])r.sharedMaterials.Clone()
                });
            }
        }

        foreach (var l in GetComponentsInChildren<Light>(true))
        {
            if (l != null) l.enabled = false;
        }

        if (data != null && data.requirements != null)
        {
            foreach (var req in data.requirements)
            {
                if (req.item != null)
                {
                    deliveredResources[req.item.itemId] = 0;
                }
            }
        }

        Debug.Log($"[BuildableStructure] Initialized frame for: {data?.buildableName ?? "Unknown"} with {savedMaterials.Count} renderers");
    }

    public string GetInteractionPrompt()
    {
        if (isCompleted)
        {
            var interactables = GetComponents<IInteractable>();
            foreach (var inter in interactables)
            {
                if (inter != (IInteractable)this)
                {
                    string p = inter.GetInteractionPrompt();
                    if (!string.IsNullOrEmpty(p)) return p;
                }
            }
            return "";
        }
        if (buildData == null) return "[E] Interact";

        string prompt = $"🏗️ {buildData.buildableName}\n";

        bool allMet = true;
        if (buildData.requirements != null)
        {
            foreach (var req in buildData.requirements)
            {
                if (req.item == null) continue;

                int delivered = GetDelivered(req.item.itemId);
                int needed = req.amount;
                int playerTotal = GetTotalItemCount(req.item);

                if (delivered >= needed)
                {
                    prompt += $"  ✅ {req.item.itemName}: {delivered}/{needed}\n";
                }
                else
                {
                    allMet = false;
                    if (playerTotal > 0)
                    {
                        prompt += $"  [E] Deliver {req.item.itemName}: {delivered}/{needed} (Have: {playerTotal})\n";
                    }
                    else
                    {
                        prompt += $"  ❌ {req.item.itemName}: {delivered}/{needed} (Need in inventory!)\n";
                    }
                }
            }
        }

        if (allMet)
        {
            prompt += "\n[E] Complete Build!";
        }

        return prompt;
    }

    public void OnInteract(GameObject interactor)
    {
        if (isCompleted)
        {
            var interactables = GetComponents<IInteractable>();
            foreach (var inter in interactables)
            {
                if (inter != (IInteractable)this)
                {
                    inter.OnInteract(interactor);
                    return;
                }
            }
            return;
        }

        if (buildData == null) return;

        bool deliveredAnything = false;
        string missingNames = "";

        if (buildData.requirements != null)
        {
            foreach (var req in buildData.requirements)
            {
                if (req.item == null) continue;

                int delivered = GetDelivered(req.item.itemId);
                int needed = req.amount;

                if (delivered >= needed) continue; // Already fulfilled

                // Check entire inventory (Hotbar + Bag)
                int totalAvailable = GetTotalItemCount(req.item);
                ItemData deliverItem = req.item;

                // Allow Wood Logs as fallback when Half-Log is requested
                if (totalAvailable <= 0 && string.Equals(req.item.itemId, "half_log", System.StringComparison.OrdinalIgnoreCase))
                {
                    ItemData woodFallback = AshboundAssetRegistry.GetItem("wood");
                    if (woodFallback != null)
                    {
                        int woodCount = GetTotalItemCount(woodFallback);
                        if (woodCount > 0)
                        {
                            totalAvailable = woodCount;
                            deliverItem = woodFallback;
                        }
                    }
                }

                if (totalAvailable > 0)
                {
                    int toDeliver = Mathf.Min(totalAvailable, needed - delivered);
                    int actuallyRemoved = RemoveFromTotalInventory(deliverItem, toDeliver);
                    if (actuallyRemoved <= 0) continue;

                    deliveredResources[req.item.itemId] = delivered + actuallyRemoved;
                    deliveredAnything = true;

                    Debug.Log($"[BuildableStructure] Delivered {actuallyRemoved}x {deliverItem.itemName} for {req.item.itemName} ({delivered + actuallyRemoved}/{needed})");
                    AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
                    AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.07f, 0.18f);
                    AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.7f, Vector3.up,
                        new Color(0.84f, 0.70f, 0.44f), Color.white, 6, 2.4f, 0.06f);

                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt(
                            $"📦 Delivered {actuallyRemoved}x {deliverItem.itemName} ({delivered + actuallyRemoved}/{needed})", 2f);
                    }

                    break; // Deliver one resource batch per press for crisp feedback
                }
                else
                {
                    if (!string.IsNullOrEmpty(missingNames)) missingNames += ", ";
                    missingNames += $"{req.item.itemName} ({delivered}/{needed})";
                }
            }
        }

        // Check if ALL requirements met after delivery
        if (CheckAllRequirementsMet())
        {
            CompleteBuild();
        }
        else if (!deliveredAnything && !string.IsNullOrEmpty(missingNames))
        {
            UIManager.Instance?.ShowTemporaryPrompt($"❌ Need in inventory: {missingNames}", 2.6f);
        }
    }

    private bool CheckAllRequirementsMet()
    {
        if (buildData == null || buildData.requirements == null) return true;

        foreach (var req in buildData.requirements)
        {
            if (req.item == null) continue;
            int delivered = GetDelivered(req.item.itemId);
            if (delivered < req.amount) return false;
        }
        return true;
    }

    private void CompleteBuild()
    {
        isCompleted = true;
        Debug.Log($"[BuildableStructure] BUILD COMPLETE: {buildData.buildableName}!");

        // Make the structure fully opaque and functional
        MakeOpaque();
        foreach (var l in GetComponentsInChildren<Light>(true))
        {
            if (l != null) l.enabled = true;
        }
        AttachFunctionalBehavior();

        FarmEnclosure.NotifyStructureChanged();
        AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
        AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.16f, 0.30f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.9f, Vector3.up,
            new Color(0.95f, 0.72f, 0.22f), new Color(0.54f, 0.34f, 0.18f), 14, 3.8f, 0.08f);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt(
                $"✅ {buildData.buildableName} is now complete!", 3f);
        }
    }

    private void MakeOpaque()
    {
        // If we saved the original textured materials of the prefab, restore them!
        if (savedMaterials.Count > 0)
        {
            foreach (var sm in savedMaterials)
            {
                if (sm.renderer != null && sm.originalMats != null)
                {
                    sm.renderer.sharedMaterials = sm.originalMats;
                }
            }
            Debug.Log($"[BuildableStructure] Restored original textured materials for {savedMaterials.Count} renderers");
            return;
        }

        // Fallback for primitive cubes: replace frame material with fully solid opaque material
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material solidMat = new Material(shader);
        solidMat.color = new Color(0.55f, 0.4f, 0.22f, 1f);

        // Force OPAQUE rendering
        solidMat.SetFloat("_Surface", 0f); // 0 = Opaque in URP
        solidMat.SetFloat("_ZWrite", 1f);
        solidMat.SetFloat("_SrcBlend", 1f);
        solidMat.SetFloat("_DstBlend", 0f);
        solidMat.renderQueue = 2000; // Opaque queue
        solidMat.SetOverrideTag("RenderType", "Opaque");
        solidMat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
        {
            r.enabled = true;
            r.gameObject.SetActive(true);
            Material[] mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = solidMat;
            r.sharedMaterials = mats;
        }

        Debug.Log($"[BuildableStructure] Made structure opaque with {renderers.Length} renderers");
    }

    private int GetDelivered(string itemId)
    {
        if (deliveredResources.TryGetValue(itemId, out int val)) return val;
        return 0;
    }

    public Dictionary<string, int> GetDeliveredSnapshot()
    {
        return new Dictionary<string, int>(deliveredResources);
    }

    public void RestoreSavedProgress(bool completed, List<string> keys, List<int> vals)
    {
        deliveredResources.Clear();
        if (keys != null && vals != null)
        {
            int count = Mathf.Min(keys.Count, vals.Count);
            for (int i = 0; i < count; i++)
            {
                if (!string.IsNullOrEmpty(keys[i]))
                    deliveredResources[keys[i]] = vals[i];
            }
        }

        if (completed)
        {
            isCompleted = true;
            MakeOpaque();
            foreach (var l in GetComponentsInChildren<Light>(true))
            {
                if (l != null) l.enabled = true;
            }
            AttachFunctionalBehavior();

            FarmEnclosure.NotifyStructureChanged();
        }
    }

    private void AttachFunctionalBehavior()
    {
        if (buildData == null || string.IsNullOrEmpty(buildData.buildableId)) return;
        string bid = buildData.buildableId.ToLowerInvariant();
        if (bid == "feeding_trough" && GetComponent<FeedingTroughInteractable>() == null)
            gameObject.AddComponent<FeedingTroughInteractable>();
        else if (bid == "farm_plot" && GetComponent<FarmPlotInteractable>() == null)
            gameObject.AddComponent<FarmPlotInteractable>();
        else if (bid == "fish_trap" && GetComponent<FishTrapInteractable>() == null)
            gameObject.AddComponent<FishTrapInteractable>();
        else if (bid == "bird_trap" && GetComponent<BirdTrapInteractable>() == null)
            gameObject.AddComponent<BirdTrapInteractable>();
    }

    private int GetTotalItemCount(ItemData item)
    {
        if (Inventory.Instance == null || item == null) return 0;
        return Inventory.Instance.GetTotalItemCount(item);
    }

    private int RemoveFromTotalInventory(ItemData item, int amount)
    {
        if (Inventory.Instance == null || item == null) return 0;
        return Inventory.Instance.RemoveFromTotalInventory(item, amount);
    }

    private int GetHotbarItemCount(ItemData item)
    {
        if (Inventory.Instance == null) return 0;
        return Inventory.Instance.GetHotbarItemCount(item);
    }

    // =========================================================================
    // IUpgradable Implementation (Delegates to BarrelStorage when completed)
    // =========================================================================
    public string GetUpgradePrompt()
    {
        if (isCompleted)
        {
            var storage = GetComponent<BarrelStorage>();
            if (storage != null) return storage.GetUpgradePrompt();
        }
        return "";
    }

    public bool CanUpgrade()
    {
        if (isCompleted)
        {
            var storage = GetComponent<BarrelStorage>();
            if (storage != null) return storage.CanUpgrade();
        }
        return false;
    }

    public void TryUpgrade()
    {
        if (isCompleted)
        {
            var storage = GetComponent<BarrelStorage>();
            if (storage != null) storage.TryUpgrade();
        }
    }
}
