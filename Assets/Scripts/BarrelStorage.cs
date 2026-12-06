using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Specialized food storage container for Wooden Barrels:
/// - Stores Chicken Meat (clean_meat) OR Raw Fish (raw_fish).
/// - Strict SINGLE-TYPE rule: Cannot mix chicken meat and fish in the same barrel.
/// - Controls:
///     * [E] ALWAYS DEPOSIT (Store into barrel). Hold Shift to deposit all.
///     * [F] ALWAYS WITHDRAW (Retrieve from barrel). Hold Shift to retrieve all.
/// - Realistic interior stacking: Pieces appear on the floor of the barrel (center, left, right, ring)
///   and stack upwards in layers as items are deposited.
/// - Double-sided interior floor guarantee.
/// - Capacity clamped to 30 items.
/// - Full English UI prompts and notifications.
/// - Implements IInteractable ([E] Deposit) and IUpgradable ([F] Withdraw).
/// </summary>
public class BarrelStorage : MonoBehaviour, IInteractable, IUpgradable
{
    [Header("Item References")]
    public ItemData chickenMeatItem;
    public ItemData rawFishItem;
    public ItemData rawBeefItem;
    public ItemData rawGameItem;

    [Header("Storage Configuration")]
    public ItemData storedItem = null;
    public int storedCount = 0;
    public int maxCapacity = 30;

    [Header("Visual Stacking Settings")]
    public bool enableVisualStacking = true;
    public float floorY = 0.08f;
    public float layerHeight = 0.12f;
    public int maxVisualPieces = 24;

    private Transform contentsContainer;
    private GameObject floorDisk;
    private BuildableStructure buildableStructure;
    private List<GameObject> spawnedPieces = new List<GameObject>();

    void Awake()
    {
        buildableStructure = GetComponent<BuildableStructure>();
        EnsureItemReferences();
        EnsureInteriorFloor();
    }

    void Start()
    {
        EnsureItemReferences();
        EnsureInteriorFloor();
        UpdateVisualStack();
    }

    public void EnsureItemReferences()
    {
        if (chickenMeatItem == null)
            chickenMeatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw) ?? AshboundAssetRegistry.GetItem("clean_meat");

        if (rawFishItem == null)
            rawFishItem = MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Raw);

        if (rawBeefItem == null)
            rawBeefItem = MeatDataHelper.GetMeatItem(MeatSpecies.Beef, MeatState.Raw);

        if (rawGameItem == null)
            rawGameItem = MeatDataHelper.GetMeatItem(MeatSpecies.Game, MeatState.Raw);
    }

    /// <summary>
    /// Creates a solid wood interior floor disk at the bottom of the barrel so it is never hollow/see-through.
    /// </summary>
    public void EnsureInteriorFloor()
    {
        if (floorDisk != null) return;

        Transform existing = transform.Find("Interior_Floor_Disk");
        if (existing != null)
        {
            floorDisk = existing.gameObject;
            return;
        }

        floorDisk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floorDisk.name = "Interior_Floor_Disk";
        floorDisk.transform.SetParent(transform, false);
        floorDisk.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        floorDisk.transform.localScale = new Vector3(0.82f, 0.02f, 0.82f);
        floorDisk.transform.localRotation = Quaternion.identity;

        // Remove collider from visual floor disk
        Collider col = floorDisk.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // Assign Barrel_Mat
        Renderer r = floorDisk.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = AshboundAssetRegistry.GetMaterial("Barrel_Mat");
            if (mat != null) r.sharedMaterial = mat;
        }
    }

    public bool IsReadyForStorage()
    {
        if (buildableStructure == null) return true;
        return buildableStructure.isCompleted;
    }

    // =========================================================================
    // [E] KEY: DEPOSIT (IInteractable)
    // =========================================================================

    private ItemData FindFirstStorableMeatInInventory()
    {
        if (Inventory.Instance == null) return null;
        ItemData active = Inventory.Instance.GetActiveHotbarItem();
        if (IsStorableCleanMeat(active)) return active;

        ItemData[] candidates = { chickenMeatItem, rawFishItem, rawBeefItem, rawGameItem, AshboundAssetRegistry.GetItem("clean_meat") };
        foreach (var cand in candidates)
        {
            if (cand != null && GetItemCountInInventory(cand) > 0) return cand;
        }
        return null;
    }

    private bool IsStorableCleanMeat(ItemData item)
    {
        if (item == null) return false;
        if (MeatDataHelper.ResolveMeatInfo(item, out MeatSpecies sp, out MeatState st))
        {
            return sp != MeatSpecies.None && st == MeatState.Raw;
        }
        return false;
    }

    public string GetInteractionPrompt()
    {
        if (!IsReadyForStorage()) return "";
        EnsureItemReferences();

        if (storedCount <= 0 || storedItem == null)
        {
            ItemData firstMeat = FindFirstStorableMeatInInventory();
            if (firstMeat != null)
            {
                int cnt = GetItemCountInInventory(firstMeat);
                return $"Wooden Barrel (Empty) | [E] Deposit {firstMeat.itemName} ({cnt}) (Shift: All)";
            }
            return "Wooden Barrel (Empty) - Holds Clean Raw Poultry, Fish, Beef, or Game";
        }

        if (storedCount >= maxCapacity)
        {
            return $"Wooden Barrel: FULL ({storedCount}/{maxCapacity} {storedItem.itemName})";
        }

        int sameInInv = GetItemCountInInventory(storedItem);
        if (sameInInv > 0)
        {
            return $"Wooden Barrel: {storedCount}/{maxCapacity} {storedItem.itemName} | [E] Deposit ({sameInInv}) (Shift: All)";
        }

        return $"Wooden Barrel: {storedCount}/{maxCapacity} {storedItem.itemName}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsReadyForStorage()) return;
        EnsureItemReferences();

        bool isShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        if (storedCount <= 0 || storedItem == null)
        {
            ItemData candidate = FindFirstStorableMeatInInventory();
            if (candidate != null)
            {
                DepositItem(candidate, isShift);
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("Need Clean Raw Meat (Poultry, Fish, Beef, or Game) to store in barrel!", 2.5f);
            }
            return;
        }

        int invCount = GetItemCountInInventory(storedItem);
        if (invCount > 0)
        {
            DepositItem(storedItem, isShift);
        }
        else
        {
            ItemData otherMeat = FindFirstStorableMeatInInventory();
            if (otherMeat != null && otherMeat != storedItem)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt(
                        $"Warning: This barrel is dedicated to {storedItem.itemName}! Cannot mix {otherMeat.itemName}.", 3f);
                }
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"You don't have more {storedItem.itemName} in your inventory!", 2.2f);
            }
        }
    }

    // =========================================================================
    // [F] KEY: WITHDRAW (IUpgradable)
    // =========================================================================

    public string GetUpgradePrompt()
    {
        if (!IsReadyForStorage()) return "";
        EnsureItemReferences();

        int chickenInInv = GetItemCountInInventory(chickenMeatItem);
        int fishInInv = GetItemCountInInventory(rawFishItem);

        // When empty: if player has BOTH chicken and fish, [F] lets player choose to deposit Fish
        if (storedCount <= 0 || storedItem == null)
        {
            if (chickenInInv > 0 && fishInInv > 0)
            {
                return $"[F] Deposit Raw Fish ({fishInInv})";
            }
            return "";
        }

        // When has items: [F] is ALWAYS WITHDRAW
        return "[F] Withdraw (Shift: All)";
    }

    public bool CanUpgrade()
    {
        if (!IsReadyForStorage()) return false;
        if (storedCount <= 0 || storedItem == null)
        {
            return GetItemCountInInventory(rawFishItem) > 0 && GetItemCountInInventory(chickenMeatItem) > 0;
        }
        return storedCount > 0;
    }

    public void TryUpgrade()
    {
        if (!IsReadyForStorage()) return;
        EnsureItemReferences();

        bool isShift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        // When empty: [F] deposits Fish
        if (storedCount <= 0 || storedItem == null)
        {
            int fishInInv = GetItemCountInInventory(rawFishItem);
            if (fishInInv > 0)
            {
                DepositItem(rawFishItem, isShift);
            }
            return;
        }

        // When has items: [F] ALWAYS WITHDRAWS
        WithdrawItem(isShift);
    }

    // =========================================================================
    // Deposit & Withdraw Operations
    // =========================================================================

    private void DepositItem(ItemData itemToDeposit, bool depositAll)
    {
        if (itemToDeposit == null) return;

        // Strict Single-Type Enforcement
        if (storedCount > 0 && storedItem != null && storedItem.itemId != itemToDeposit.itemId)
        {
            string currentTypeName = IsChickenMeat(storedItem) ? "Chicken Meat" : "Raw Fish";
            string incomingTypeName = IsChickenMeat(itemToDeposit) ? "Chicken Meat" : "Raw Fish";
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt(
                    $"Warning: This barrel is dedicated to {currentTypeName}! Cannot store {incomingTypeName}.", 3f);
            }
            return;
        }

        int available = GetItemCountInInventory(itemToDeposit);
        if (available <= 0)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"You don't have {itemToDeposit.itemName} in your inventory!", 2.2f);
            }
            return;
        }

        int remainingSpace = maxCapacity - storedCount;
        if (remainingSpace <= 0)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"Barrel is full! ({maxCapacity}/{maxCapacity})", 2.5f);
            }
            return;
        }

        int amountToDeposit = depositAll ? Mathf.Min(available, remainingSpace) : 1;

        if (Inventory.Instance != null)
        {
            int removed = Inventory.Instance.RemoveFromTotalInventory(itemToDeposit, amountToDeposit);
            if (removed > 0)
            {
                storedItem = itemToDeposit;
                storedCount += removed;
                UpdateVisualStack();

                string displayName = IsChickenMeat(itemToDeposit) ? "Chicken Meat" : (IsFish(itemToDeposit) ? "Raw Fish" : itemToDeposit.itemName);
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt(
                        $"Stored {removed}x {displayName} in barrel! ({storedCount}/{maxCapacity})", 2.2f);
                }
            }
        }
    }

    private void WithdrawItem(bool withdrawAll)
    {
        if (storedCount <= 0 || storedItem == null) return;

        int amountToTake = withdrawAll ? storedCount : 1;

        if (Inventory.Instance != null)
        {
            int actuallyAdded = Inventory.Instance.AddItemReturningAdded(storedItem, amountToTake);
            if (actuallyAdded <= 0)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear space before withdrawing.", 2f);
                }
                return;
            }

            storedCount -= actuallyAdded;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt(
                    $"Retrieved {actuallyAdded}x {storedItem.itemName} from barrel! ({storedCount} remaining)", 2f);
            }

            if (storedCount <= 0)
            {
                storedCount = 0;
                storedItem = null;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("Barrel is now empty.", 2.2f);
                }
            }

            UpdateVisualStack();
        }
    }

    // =========================================================================
    // Realistic Interior Stacking & Layering inside the Barrel
    // =========================================================================

    public void UpdateVisualStack()
    {
        if (!enableVisualStacking) return;

        EnsureContentsContainer();

        // If empty: clear all pieces
        if (storedCount <= 0 || storedItem == null)
        {
            ClearVisualPieces();
            return;
        }

        // Predefined 8-point ring pattern around the barrel floor
        Vector2[] ringOffsets = new Vector2[]
        {
            new Vector2(0.00f,  0.00f), // 0: Center
            new Vector2(-0.16f,  0.04f), // 1: Left
            new Vector2(0.16f, -0.04f), // 2: Right
            new Vector2(0.04f,  0.18f), // 3: Front
            new Vector2(-0.04f, -0.18f), // 4: Back
            new Vector2(-0.13f,  0.13f), // 5: Front-Left
            new Vector2(0.13f,  0.13f), // 6: Front-Right
            new Vector2(-0.13f, -0.13f)  // 7: Back-Left
        };

        int desiredCount = Mathf.Clamp(storedCount, 0, maxVisualPieces);

        // Adjust spawned list to match desired count
        while (spawnedPieces.Count > desiredCount)
        {
            int lastIdx = spawnedPieces.Count - 1;
            if (spawnedPieces[lastIdx] != null) Destroy(spawnedPieces[lastIdx]);
            spawnedPieces.RemoveAt(lastIdx);
        }

        bool isChicken = IsChickenMeat(storedItem);

        Mesh drumMesh = isChicken ? AshboundAssetRegistry.GetMesh("Chicken_Meat_Ground_Mesh") : null;
        Material meatMat = isChicken ? AshboundAssetRegistry.GetMaterial("Part_Meat") : null;
        Material boneMat = isChicken ? AshboundAssetRegistry.GetMaterial("Part_Bone") : null;
        GameObject fishFbx = !isChicken ? AshboundAssetRegistry.GetPrefab("fish") : null;
        Material[] fishMats = null;
        if (!isChicken)
        {
            var mBody = AshboundAssetRegistry.GetMaterial("Fish_Body_Mat");
            var mBelly = AshboundAssetRegistry.GetMaterial("Fish_Belly_Mat");
            var mFin = AshboundAssetRegistry.GetMaterial("Fish_Fin_Mat");
            var mEye = AshboundAssetRegistry.GetMaterial("Fish_Eye_Mat");
            if (mBody != null && mBelly != null && mFin != null && mEye != null)
                fishMats = new Material[] { mBody, mBelly, mFin, mEye };
        }

        while (spawnedPieces.Count < desiredCount)
        {
            int i = spawnedPieces.Count;
            int layer = i / ringOffsets.Length;
            int ringIdx = i % ringOffsets.Length;

            Vector2 offset2D = ringOffsets[ringIdx];
            float yPos = floorY + (layer * layerHeight);

            // Natural rotational variation
            float rotAngle = (ringIdx * 45f) + (layer * 22.5f);

            GameObject piece = new GameObject($"Piece_{i}");
            piece.transform.SetParent(contentsContainer, false);
            piece.transform.localPosition = new Vector3(offset2D.x, yPos, offset2D.y);

            if (isChicken)
            {
                if (drumMesh != null)
                {
                    MeshFilter mf = piece.AddComponent<MeshFilter>();
                    mf.sharedMesh = drumMesh;
                    MeshRenderer mr = piece.AddComponent<MeshRenderer>();
                    if (meatMat != null && boneMat != null) mr.sharedMaterials = new Material[] { meatMat, boneMat };
                    else if (meatMat != null) mr.sharedMaterial = meatMat;
                }
                piece.transform.localScale = Vector3.one * 0.42f;
                piece.transform.localRotation = Quaternion.Euler(12f, rotAngle, 8f);
            }
            else
            {
                if (fishFbx != null)
                {
                    GameObject fInst = Instantiate(fishFbx, piece.transform);
                    fInst.transform.localPosition = Vector3.zero;
                    fInst.transform.localRotation = Quaternion.Euler(90f, rotAngle, 10f);
                    fInst.transform.localScale = Vector3.one * 0.11f;
                    if (fishMats != null)
                    {
                        foreach (var mr in fInst.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            mr.sharedMaterials = fishMats;
                        }
                    }
                }
            }

            // Remove any colliders from internal visuals
            foreach (var c in piece.GetComponentsInChildren<Collider>(true)) Destroy(c);

            spawnedPieces.Add(piece);
        }
    }

    private void EnsureContentsContainer()
    {
        if (contentsContainer == null)
        {
            Transform t = transform.Find("Barrel_Contents");
            if (t == null)
            {
                GameObject obj = new GameObject("Barrel_Contents");
                obj.transform.SetParent(transform, false);
                contentsContainer = obj.transform;
            }
            else
            {
                contentsContainer = t;
            }
        }
    }

    private void ClearVisualPieces()
    {
        foreach (var p in spawnedPieces)
        {
            if (p != null) Destroy(p);
        }
        spawnedPieces.Clear();

        if (contentsContainer != null)
        {
            for (int i = contentsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(contentsContainer.GetChild(i).gameObject);
            }
        }
    }

    // =========================================================================
    // Helpers
    // =========================================================================

    private int GetItemCountInInventory(ItemData item)
    {
        if (Inventory.Instance == null || item == null) return 0;
        return Inventory.Instance.GetTotalItemCount(item);
    }

    private bool IsChickenMeat(ItemData item)
    {
        if (item == null) return false;
        string id = (item.itemId ?? "").ToLower();
        string nm = (item.itemName ?? "").ToLower();
        return id.Contains("chicken") || id.Contains("clean_meat") || nm.Contains("chicken") || (id.Contains("meat") && !id.Contains("fish"));
    }

    private bool IsFish(ItemData item)
    {
        if (item == null) return false;
        string id = (item.itemId ?? "").ToLower();
        string nm = (item.itemName ?? "").ToLower();
        return id.Contains("fish") || nm.Contains("fish");
    }
}
