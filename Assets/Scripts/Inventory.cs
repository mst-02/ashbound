using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public ItemData item;
    public int quantity;
    [Tooltip("-1 = no durability bar; 0 = unlit torch; 0..1 = remaining burn ratio")]
    public float durability = -1f;

    public InventorySlot(ItemData item, int quantity, float durability = -1f)
    {
        this.item = item;
        this.quantity = quantity;
        this.durability = durability;
    }
}

public class Inventory : MonoBehaviour
{
    public static Inventory Instance { get; private set; }

    [Header("Modular Inventory Slots")]
    [SerializeField] private List<InventorySlot> slots = new List<InventorySlot>();
    public IReadOnlyList<InventorySlot> Slots => slots;

    [Header("Hotbar Slots (6 Hotbar Quick Slots)")]
    public InventorySlot[] hotbarSlots = new InventorySlot[6];
    public int activeHotbarIndex = 0;

    [Header("Equipment Slots")]
    public ItemData equippedMainHand;
    public ItemData equippedOffHand;
    public ItemData equippedHead;
    public ItemData equippedChest;

    [Header("Legacy & Default Mappings")]
    [Tooltip("Optional reference to the Wood ItemData asset to sync legacy woodCount.")]
    public ItemData defaultWoodItem;
    public int woodCount = 0; // Preserved for backward compatibility

    // Decoupled C# Events
    public static event Action OnInventoryUpdated;
    public static event Action OnHotbarChanged;
    public static event Action OnEquipmentChanged;
    public static event Action<ItemData, int> OnItemAdded;
    public static event Action<ItemData, int> OnItemRemoved;
    public static event Action<int, float> OnTorchDurabilityTicked; // hotbarIndex, normalized 0..1

    public static bool IsItemTorch(ItemData item)
    {
        if (item == null) return false;
        string id = item.itemId != null ? item.itemId.ToLowerInvariant() : "";
        string nm = item.itemName != null ? item.itemName.ToLowerInvariant() : "";
        return id.Contains("torch") || nm.Contains("torch");
    }

    public bool IsActiveTorchLit()
    {
        if (activeHotbarIndex < 0 || activeHotbarIndex >= hotbarSlots.Length) return false;
        var slot = hotbarSlots[activeHotbarIndex];
        return slot != null && IsItemTorch(slot.item) && slot.quantity > 0 && slot.durability > 0.001f;
    }

    public float GetActiveTorchDurability()
    {
        if (activeHotbarIndex < 0 || activeHotbarIndex >= hotbarSlots.Length) return 0f;
        var slot = hotbarSlots[activeHotbarIndex];
        if (slot == null || !IsItemTorch(slot.item)) return 0f;
        return Mathf.Clamp01(slot.durability);
    }

    public void LightActiveTorch()
    {
        if (activeHotbarIndex < 0 || activeHotbarIndex >= hotbarSlots.Length) return;
        var slot = hotbarSlots[activeHotbarIndex];
        if (slot == null || !IsItemTorch(slot.item)) return;
        slot.durability = 1f;
        OnHotbarChanged?.Invoke();
        OnTorchDurabilityTicked?.Invoke(activeHotbarIndex, 1f);
    }

    public void TickActiveTorchBurn(float deltaTime, float maxBurnSeconds = 120f)
    {
        if (activeHotbarIndex < 0 || activeHotbarIndex >= hotbarSlots.Length) return;
        var slot = hotbarSlots[activeHotbarIndex];
        if (slot == null || !IsItemTorch(slot.item) || slot.durability <= 0.001f) return;

        float drain = deltaTime / Mathf.Max(10f, maxBurnSeconds);
        slot.durability = Mathf.Max(0f, slot.durability - drain);
        OnTorchDurabilityTicked?.Invoke(activeHotbarIndex, slot.durability);

        if (slot.durability <= 0f)
        {
            slot.durability = 0f;
            OnHotbarChanged?.Invoke();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("🔥 Your Torch burned out! Re-light it at a burning Campfire.", 2.2f);
            }
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        EnsureCapacity();

        for (int i = 0; i < 6; i++)
        {
            if (hotbarSlots[i] == null)
            {
                hotbarSlots[i] = new InventorySlot(null, 0);
            }
        }
    }

    public const int INVENTORY_CAPACITY = 16;

    public void EnsureCapacity()
    {
        while (slots.Count < INVENTORY_CAPACITY)
        {
            slots.Add(new InventorySlot(null, 0));
        }
        for (int i = 0; i < INVENTORY_CAPACITY; i++)
        {
            if (slots[i] == null) slots[i] = new InventorySlot(null, 0);
        }
    }

    void Start()
    {
        SyncLegacyWood();
        EnsureStarterTools();
        OnHotbarChanged?.Invoke();
    }

    private void EnsureStarterTools()
    {
        // If hotbar has no tool in slot 0, give starter stone axe
        if (hotbarSlots[0] == null || hotbarSlots[0].item == null)
        {
            ItemData starterAxe = AshboundAssetRegistry.GetItem("stone_axe");
            if (starterAxe != null)
            {
                hotbarSlots[0] = new InventorySlot(starterAxe, 1);
                Debug.Log("[Inventory] Granted starter Stone Axe in Hotbar Slot 1!");
            }
        }

        // If hotbar has no tool in slot 1, give starter stone pickaxe
        if (hotbarSlots.Length > 1 && (hotbarSlots[1] == null || hotbarSlots[1].item == null))
        {
            ItemData starterPick = AshboundAssetRegistry.GetItem("stone_pickaxe");
            if (starterPick != null)
            {
                hotbarSlots[1] = new InventorySlot(starterPick, 1);
                Debug.Log("[Inventory] Granted starter Stone Pickaxe in Hotbar Slot 2!");
            }
        }
    }

    /// <summary>
    /// Adds an item to the inventory (Hotbar slots and Backpack slots are fully unified).
    /// If item already exists in Hotbar, it stacks there.
    /// If item already exists in Backpack, it stacks there.
    /// If brand new, it fills the first empty Hotbar slot, then Backpack slot.
    /// </summary>
    public void AddItem(ItemData item, int amount = 1)
    {
        AddItemReturningAdded(item, amount);
    }

    public int AddItemReturningAdded(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return 0;
        EnsureCapacity();

        int remaining = amount;
        int maxStack = item.maxStackSize > 0 ? item.maxStackSize : 99;

        // 1. Search existing stacks in HOTBAR first so active/held items stack naturally
        for (int i = 0; i < hotbarSlots.Length && remaining > 0; i++)
        {
            var slot = hotbarSlots[i];
            if (slot != null && slot.item == item && slot.quantity > 0 && slot.quantity < maxStack)
            {
                int canAdd = Mathf.Min(remaining, maxStack - slot.quantity);
                slot.quantity += canAdd;
                remaining -= canAdd;
            }
        }

        // 2. Search existing stacks in BACKPACK slots
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot != null && slot.item == item && slot.quantity > 0 && slot.quantity < maxStack)
            {
                int canAdd = Mathf.Min(remaining, maxStack - slot.quantity);
                slot.quantity += canAdd;
                remaining -= canAdd;
            }
        }

        // 3. If item is completely new and not yet in inventory, place in first empty HOTBAR slot
        if (remaining > 0)
        {
            for (int i = 0; i < hotbarSlots.Length && remaining > 0; i++)
            {
                var slot = hotbarSlots[i];
                if (slot == null || slot.item == null || slot.quantity <= 0)
                {
                    int toPut = Mathf.Min(remaining, maxStack);
                    float initDur = IsItemTorch(item) ? 0f : -1f;
                    hotbarSlots[i] = new InventorySlot(item, toPut, initDur);
                    remaining -= toPut;
                }
            }
        }

        // 4. If still remaining, place into first empty BACKPACK slot
        if (remaining > 0)
        {
            for (int i = 0; i < slots.Count && remaining > 0; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.item == null || slot.quantity <= 0)
                {
                    int toPut = Mathf.Min(remaining, maxStack);
                    float initDur = IsItemTorch(item) ? 0f : -1f;
                    slots[i] = new InventorySlot(item, toPut, initDur);
                    remaining -= toPut;
                }
            }
        }

        int added = amount - remaining;

        if (defaultWoodItem != null && item == defaultWoodItem)
        {
            woodCount = GetItemCount(defaultWoodItem);
        }

        if (added > 0)
        {
            AshboundDiscoveryManager.RegisterItemAcquired(item);
            OnItemAdded?.Invoke(item, added);
            OnInventoryUpdated?.Invoke();
            OnHotbarChanged?.Invoke();

            if (UIManager.Instance != null && (item == defaultWoodItem || defaultWoodItem == null))
            {
                UIManager.Instance.UpdateInventoryUI(woodCount);
            }
        }

        if (remaining > 0)
        {
            Debug.LogWarning($"[Inventory] Inventory is completely full! Could not fit {remaining}x {item.itemName}");
        }

        Debug.Log($"[Inventory] Added {added}x {item.itemName}. Current total: {GetItemCount(item)}");
        return added;
    }

    /// <summary>
    /// Extracts all items from hotbar, backpack, and equipment slots when the player dies away from base.
    /// </summary>
    public List<InventorySlot> ExtractAllItemsForDeathDrop()
    {
        EnsureCapacity();
        var extracted = new List<InventorySlot>();

        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item != null && hotbarSlots[i].quantity > 0)
            {
                extracted.Add(new InventorySlot(hotbarSlots[i].item, hotbarSlots[i].quantity));
                hotbarSlots[i] = new InventorySlot(null, 0);
            }
        }

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].item != null && slots[i].quantity > 0)
            {
                extracted.Add(new InventorySlot(slots[i].item, slots[i].quantity));
                slots[i] = new InventorySlot(null, 0);
            }
        }

        if (equippedMainHand != null) { extracted.Add(new InventorySlot(equippedMainHand, 1)); equippedMainHand = null; }
        if (equippedOffHand != null) { extracted.Add(new InventorySlot(equippedOffHand, 1)); equippedOffHand = null; }
        if (equippedHead != null) { extracted.Add(new InventorySlot(equippedHead, 1)); equippedHead = null; }
        if (equippedChest != null) { extracted.Add(new InventorySlot(equippedChest, 1)); equippedChest = null; }

        woodCount = 0;
        OnInventoryUpdated?.Invoke();
        OnHotbarChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
        return extracted;
    }

    /// <summary>
    /// Removes an item from the unified inventory (both Backpack and Hotbar).
    /// </summary>
    public bool RemoveItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        if (!HasItem(item, amount)) return false;

        int remaining = amount;

        // Draw from backpack first (match by reference OR itemId)
        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            var slot = slots[i];
            if (slot != null && slot.item != null && slot.quantity > 0 &&
                (slot.item == item || (!string.IsNullOrEmpty(item.itemId) && slot.item.itemId == item.itemId)))
            {
                int canRemove = Mathf.Min(remaining, slot.quantity);
                slot.quantity -= canRemove;
                remaining -= canRemove;
                if (slot.quantity <= 0)
                {
                    slot.item = null;
                    slot.quantity = 0;
                }
            }
        }

        // If more needed, draw from hotbar (match by reference OR itemId)
        for (int i = 0; i < hotbarSlots.Length && remaining > 0; i++)
        {
            var slot = hotbarSlots[i];
            if (slot != null && slot.item != null && slot.quantity > 0 &&
                (slot.item == item || (!string.IsNullOrEmpty(item.itemId) && slot.item.itemId == item.itemId)))
            {
                int canRemove = Mathf.Min(remaining, slot.quantity);
                slot.quantity -= canRemove;
                remaining -= canRemove;
                if (slot.quantity <= 0)
                {
                    slot.item = null;
                    slot.quantity = 0;
                }
            }
        }

        if (defaultWoodItem != null && item == defaultWoodItem)
        {
            woodCount = GetItemCount(defaultWoodItem);
        }

        int removed = amount - remaining;
        if (removed > 0)
        {
            OnItemRemoved?.Invoke(item, removed);
            OnInventoryUpdated?.Invoke();
            OnHotbarChanged?.Invoke();

            if (UIManager.Instance != null && (item == defaultWoodItem || defaultWoodItem == null))
            {
                UIManager.Instance.UpdateInventoryUI(woodCount);
            }
        }

        Debug.Log($"[Inventory] Removed {removed}x {item.itemName}. Remaining: {GetItemCount(item)}");
        return remaining == 0;
    }

    public bool HasItem(ItemData item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        return GetItemCount(item) >= amount;
    }

    /// <summary>
    /// Unified item count across both backpack and hotbar slots.
    /// </summary>
    public int GetItemCount(ItemData item)
    {
        if (item == null) return 0;
        if (!string.IsNullOrEmpty(item.itemId)) return GetItemCountById(item.itemId);
        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].item == item)
                total += slots[i].quantity;
        }
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item == item)
                total += hotbarSlots[i].quantity;
        }
        return total;
    }

    public int GetItemCountById(string itemId)
    {
        if (string.IsNullOrEmpty(itemId)) return 0;
        int total = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].item != null && slots[i].item.itemId == itemId)
                total += slots[i].quantity;
        }
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item != null && hotbarSlots[i].item.itemId == itemId)
                total += hotbarSlots[i].quantity;
        }
        return total;
    }

    /// <summary>
    /// Returns all items in unified inventory (backpack and hotbar) marked as fuel with available count > 0.
    /// </summary>
    public List<InventorySlot> GetFuelSlots()
    {
        List<InventorySlot> fuelList = new List<InventorySlot>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].item != null && slots[i].item.isFuel && slots[i].quantity > 0)
            {
                fuelList.Add(slots[i]);
            }
        }
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item != null && hotbarSlots[i].item.isFuel && hotbarSlots[i].quantity > 0)
            {
                fuelList.Add(hotbarSlots[i]);
            }
        }
        return fuelList;
    }

    public IReadOnlyList<InventorySlot> GetAllSlots() => slots;

    // --- Equipment Methods ---
    public static EquipmentSlotType ResolveEquipmentSlot(ItemData item)
    {
        if (item == null) return EquipmentSlotType.None;
        if (item.equipmentSlot != EquipmentSlotType.None) return item.equipmentSlot;
        string id = (item.itemId ?? "").ToLowerInvariant();
        string nm = (item.itemName ?? "").ToLowerInvariant();
        if (id.Contains("helmet") || nm.Contains("helmet")) return EquipmentSlotType.Head;
        if (id.Contains("chest") || id.Contains("cloak") || id.Contains("tunic") || id.Contains("armor")) return EquipmentSlotType.Chest;
        if (id.Contains("shield") || nm.Contains("shield")) return EquipmentSlotType.OffHand;
        if (item.category == ItemCategory.Weapon || item.category == ItemCategory.Tool) return EquipmentSlotType.MainHand;
        return EquipmentSlotType.None;
    }

    public static float GetItemDefenseValue(ItemData item)
    {
        if (item == null) return 0f;
        if (item.armorDefense > 0f) return item.armorDefense;
        string id = (item.itemId ?? "").ToLowerInvariant();
        if (id == "fur_cloak") return 14f;
        if (id == "iron_shield") return 25f;
        if (id == "wooden_shield") return 10f;
        return 0f;
    }

    public static float GetItemHealthBonus(ItemData item)
    {
        if (item == null) return 0f;
        string id = (item.itemId ?? "").ToLowerInvariant();
        if (id == "iron_chest") return 55f;
        if (id == "leather_chest") return 25f;
        if (id == "fur_cloak") return 20f;
        if (id == "iron_helmet") return 30f;
        if (id == "bone_helmet") return 15f;
        if (id == "iron_shield") return 15f;
        if (id == "wooden_shield") return 8f;
        if (item.category == ItemCategory.Armor && item.armorDefense > 0f)
            return Mathf.Round(item.armorDefense * 1.5f);
        return 0f;
    }

    public bool EquipItem(ItemData item)
    {
        EquipmentSlotType slot = ResolveEquipmentSlot(item);
        if (item == null || slot == EquipmentSlotType.None) return false;

        // Unequip existing item in that slot back to inventory
        ItemData previousItem = GetEquippedItem(slot);
        if (previousItem != null)
        {
            AddItem(previousItem, 1);
        }

        // Consume 1 from inventory if present
        RemoveItem(item, 1);

        // Assign to slot
        switch (slot)
        {
            case EquipmentSlotType.MainHand: equippedMainHand = item; break;
            case EquipmentSlotType.OffHand: equippedOffHand = item; break;
            case EquipmentSlotType.Head: equippedHead = item; break;
            case EquipmentSlotType.Chest: equippedChest = item; break;
        }

        OnEquipmentChanged?.Invoke();
        OnInventoryUpdated?.Invoke();
        Debug.Log($"[Inventory] Equipped {item.itemName} in {slot}");
        return true;
    }

    public bool EquipFromSlot(bool isHotbar, int slotIndex)
    {
        EnsureCapacity();
        InventorySlot srcSlot = isHotbar
            ? ((slotIndex >= 0 && slotIndex < hotbarSlots.Length) ? hotbarSlots[slotIndex] : null)
            : ((slotIndex >= 0 && slotIndex < slots.Count) ? slots[slotIndex] : null);
        if (srcSlot == null || srcSlot.item == null || srcSlot.quantity <= 0) return false;

        ItemData item = srcSlot.item;
        EquipmentSlotType slotType = ResolveEquipmentSlot(item);
        if (slotType == EquipmentSlotType.None) return false;

        ItemData previousItem = GetEquippedItem(slotType);
        switch (slotType)
        {
            case EquipmentSlotType.MainHand: equippedMainHand = item; break;
            case EquipmentSlotType.OffHand: equippedOffHand = item; break;
            case EquipmentSlotType.Head: equippedHead = item; break;
            case EquipmentSlotType.Chest: equippedChest = item; break;
        }

        srcSlot.quantity--;
        if (srcSlot.quantity <= 0)
        {
            if (previousItem != null)
            {
                srcSlot.item = previousItem;
                srcSlot.quantity = 1;
                srcSlot.durability = -1f;
            }
            else
            {
                srcSlot.item = null;
                srcSlot.quantity = 0;
            }
        }
        else if (previousItem != null)
        {
            AddItem(previousItem, 1);
        }

        OnEquipmentChanged?.Invoke();
        OnHotbarChanged?.Invoke();
        OnInventoryUpdated?.Invoke();
        Debug.Log($"[Inventory] Equipped {item.itemName} in {slotType}");
        return true;
    }

    public void UnequipItem(EquipmentSlotType slotType)
    {
        ItemData item = GetEquippedItem(slotType);
        if (item == null) return;

        switch (slotType)
        {
            case EquipmentSlotType.MainHand: equippedMainHand = null; break;
            case EquipmentSlotType.OffHand: equippedOffHand = null; break;
            case EquipmentSlotType.Head: equippedHead = null; break;
            case EquipmentSlotType.Chest: equippedChest = null; break;
        }

        AddItem(item, 1);
        OnEquipmentChanged?.Invoke();
        OnInventoryUpdated?.Invoke();
        Debug.Log($"[Inventory] Unequipped {item.itemName} from {slotType}");
    }

    public ItemData GetEquippedItem(EquipmentSlotType slotType)
    {
        return slotType switch
        {
            EquipmentSlotType.MainHand => equippedMainHand,
            EquipmentSlotType.OffHand => equippedOffHand,
            EquipmentSlotType.Head => equippedHead,
            EquipmentSlotType.Chest => equippedChest,
            _ => null
        };
    }

    public float GetTotalArmorDefense()
    {
        return GetItemDefenseValue(equippedHead) + GetItemDefenseValue(equippedChest) + GetItemDefenseValue(equippedOffHand);
    }

    public float GetTotalArmorHealthBonus()
    {
        return GetItemHealthBonus(equippedHead) + GetItemHealthBonus(equippedChest) + GetItemHealthBonus(equippedOffHand);
    }

    public float GetWeaponAttackPower()
    {
        return equippedMainHand != null ? equippedMainHand.toolAttackPower : 0f;
    }

    // --- Legacy Support Methods ---
    public void AddWood(int amount)
    {
        woodCount += amount;
        if (defaultWoodItem != null)
        {
            InventorySlot slot = slots.Find(s => s.item == defaultWoodItem);
            if (slot != null) slot.quantity = woodCount;
            else slots.Add(new InventorySlot(defaultWoodItem, woodCount));
        }
        OnInventoryUpdated?.Invoke();
        if (UIManager.Instance != null) UIManager.Instance.UpdateInventoryUI(woodCount);
    }

    public bool HasWood(int amount)
    {
        return woodCount >= amount;
    }

    public void RemoveWood(int amount)
    {
        if (HasWood(amount))
        {
            woodCount -= amount;
            if (defaultWoodItem != null)
            {
                InventorySlot slot = slots.Find(s => s.item == defaultWoodItem);
                if (slot != null)
                {
                    slot.quantity = woodCount;
                    if (slot.quantity <= 0) slots.Remove(slot);
                }
            }
            OnInventoryUpdated?.Invoke();
            if (UIManager.Instance != null) UIManager.Instance.UpdateInventoryUI(woodCount);
        }
    }

    private void SyncLegacyWood()
    {
        if (defaultWoodItem != null && woodCount > 0 && GetItemCount(defaultWoodItem) == 0)
        {
            slots.Add(new InventorySlot(defaultWoodItem, woodCount));
        }
    }

    // =========================================================================
    // HOTBAR API
    // =========================================================================
    public void SelectHotbarSlot(int index)
    {
        if (index < 0 || index >= 6) return;
        activeHotbarIndex = index;
        OnHotbarChanged?.Invoke();
    }

    public void ClearAndRestoreFromSave(
        InventorySlot[] savedBackpack,
        InventorySlot[] savedHotbar,
        int savedActiveHotbar,
        ItemData mainHand,
        ItemData offHand,
        ItemData head,
        ItemData chest)
    {
        EnsureCapacity();
        for (int i = 0; i < INVENTORY_CAPACITY; i++)
        {
            if (savedBackpack != null && i < savedBackpack.Length && savedBackpack[i] != null && savedBackpack[i].item != null && savedBackpack[i].quantity > 0)
                slots[i] = new InventorySlot(savedBackpack[i].item, savedBackpack[i].quantity, savedBackpack[i].durability);
            else
                slots[i] = new InventorySlot(null, 0);
        }

        for (int i = 0; i < 6; i++)
        {
            if (savedHotbar != null && i < savedHotbar.Length && savedHotbar[i] != null && savedHotbar[i].item != null && savedHotbar[i].quantity > 0)
                hotbarSlots[i] = new InventorySlot(savedHotbar[i].item, savedHotbar[i].quantity, savedHotbar[i].durability);
            else
                hotbarSlots[i] = new InventorySlot(null, 0);
        }

        activeHotbarIndex = Mathf.Clamp(savedActiveHotbar, 0, 5);
        equippedMainHand = mainHand;
        equippedOffHand = offHand;
        equippedHead = head;
        equippedChest = chest;
        woodCount = defaultWoodItem != null ? GetItemCount(defaultWoodItem) : 0;

        OnEquipmentChanged?.Invoke();
        OnHotbarChanged?.Invoke();
        OnInventoryUpdated?.Invoke();
        AshboundDiscoveryManager.SeedFromInventory(this);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshEquipmentUI();
            UIManager.Instance.RefreshInventoryUI();
            UIManager.Instance.RefreshHotbarUI();
        }
    }

    public InventorySlot GetActiveHotbarSlot()
    {
        if (activeHotbarIndex >= 0 && activeHotbarIndex < hotbarSlots.Length)
        {
            return hotbarSlots[activeHotbarIndex];
        }
        return null;
    }

    public ItemData GetActiveHotbarItem()
    {
        var slot = GetActiveHotbarSlot();
        return slot != null ? slot.item : null;
    }

    public ItemData GetActiveMainHandItem()
    {
        ItemData hotbarItem = GetActiveHotbarItem();
        if (hotbarItem != null && (hotbarItem.category == ItemCategory.Tool || hotbarItem.category == ItemCategory.Weapon))
        {
            return hotbarItem;
        }
        return equippedMainHand;
    }

    public void AssignToHotbar(int hotbarIndex, ItemData item, int qty)
    {
        if (hotbarIndex < 0 || hotbarIndex >= 6) return;
        hotbarSlots[hotbarIndex] = new InventorySlot(item, qty);
        OnHotbarChanged?.Invoke();
    }

    public void SwapHotbarSlots(int indexA, int indexB)
    {
        if (indexA < 0 || indexA >= 6 || indexB < 0 || indexB >= 6) return;
        if (indexA == indexB) return;

        var slotA = hotbarSlots[indexA];
        var slotB = hotbarSlots[indexB];

        // If same item, stack together up to maxStackSize
        if (slotA != null && slotA.item != null && slotB != null && slotB.item == slotA.item)
        {
            int maxStack = slotA.item.maxStackSize > 0 ? slotA.item.maxStackSize : 99;
            int space = maxStack - slotB.quantity;
            if (space > 0)
            {
                int moveAmount = Mathf.Min(space, slotA.quantity);
                slotB.quantity += moveAmount;
                slotA.quantity -= moveAmount;
                if (slotA.quantity <= 0)
                {
                    slotA.item = null;
                    slotA.quantity = 0;
                }
                OnHotbarChanged?.Invoke();
                return;
            }
        }

        var temp = hotbarSlots[indexA];
        hotbarSlots[indexA] = hotbarSlots[indexB];
        hotbarSlots[indexB] = temp;
        OnHotbarChanged?.Invoke();
    }

    public void MoveInventoryToHotbar(int invIndex, int hotbarIndex)
    {
        MoveInventoryToHotbarSlot(invIndex, hotbarIndex);
    }

    public void MoveInventoryToHotbarSlot(int invIndex, int hotbarIndex)
    {
        EnsureCapacity();
        if (invIndex < 0 || invIndex >= INVENTORY_CAPACITY || hotbarIndex < 0 || hotbarIndex >= 6) return;
        var invSlot = slots[invIndex];
        var hotbarSlot = hotbarSlots[hotbarIndex];

        // If same item, stack together up to maxStackSize
        if (invSlot != null && invSlot.item != null && hotbarSlot != null && hotbarSlot.item == invSlot.item)
        {
            int maxStack = invSlot.item.maxStackSize > 0 ? invSlot.item.maxStackSize : 99;
            int space = maxStack - hotbarSlot.quantity;
            if (space > 0)
            {
                int moveAmount = Mathf.Min(space, invSlot.quantity);
                hotbarSlot.quantity += moveAmount;
                invSlot.quantity -= moveAmount;
                if (invSlot.quantity <= 0)
                {
                    invSlot.item = null;
                    invSlot.quantity = 0;
                }
                OnInventoryUpdated?.Invoke();
                OnHotbarChanged?.Invoke();
                return;
            }
        }

        hotbarSlots[hotbarIndex] = new InventorySlot(invSlot?.item, invSlot != null ? invSlot.quantity : 0);
        slots[invIndex] = new InventorySlot(hotbarSlot?.item, hotbarSlot != null ? hotbarSlot.quantity : 0);

        OnInventoryUpdated?.Invoke();
        OnHotbarChanged?.Invoke();
    }

    public void MoveHotbarToInventorySlot(int hotbarIndex, int invIndex)
    {
        EnsureCapacity();
        if (invIndex < 0 || invIndex >= INVENTORY_CAPACITY || hotbarIndex < 0 || hotbarIndex >= 6) return;
        var invSlot = slots[invIndex];
        var hotbarSlot = hotbarSlots[hotbarIndex];

        // If same item, stack together up to maxStackSize
        if (hotbarSlot != null && hotbarSlot.item != null && invSlot != null && invSlot.item == hotbarSlot.item)
        {
            int maxStack = hotbarSlot.item.maxStackSize > 0 ? hotbarSlot.item.maxStackSize : 99;
            int space = maxStack - invSlot.quantity;
            if (space > 0)
            {
                int moveAmount = Mathf.Min(space, hotbarSlot.quantity);
                invSlot.quantity += moveAmount;
                hotbarSlot.quantity -= moveAmount;
                if (hotbarSlot.quantity <= 0)
                {
                    hotbarSlot.item = null;
                    hotbarSlot.quantity = 0;
                }
                OnInventoryUpdated?.Invoke();
                OnHotbarChanged?.Invoke();
                return;
            }
        }

        hotbarSlots[hotbarIndex] = new InventorySlot(invSlot?.item, invSlot != null ? invSlot.quantity : 0);
        slots[invIndex] = new InventorySlot(hotbarSlot?.item, hotbarSlot != null ? hotbarSlot.quantity : 0);

        OnInventoryUpdated?.Invoke();
        OnHotbarChanged?.Invoke();
    }

    public void SwapInventorySlots(int indexA, int indexB)
    {
        EnsureCapacity();
        if (indexA < 0 || indexA >= INVENTORY_CAPACITY || indexB < 0 || indexB >= INVENTORY_CAPACITY) return;
        if (indexA == indexB) return;

        var slotA = slots[indexA];
        var slotB = slots[indexB];

        // If same item, stack together up to maxStackSize
        if (slotA != null && slotA.item != null && slotB != null && slotB.item == slotA.item)
        {
            int maxStack = slotA.item.maxStackSize > 0 ? slotA.item.maxStackSize : 99;
            int space = maxStack - slotB.quantity;
            if (space > 0)
            {
                int moveAmount = Mathf.Min(space, slotA.quantity);
                slotB.quantity += moveAmount;
                slotA.quantity -= moveAmount;
                if (slotA.quantity <= 0)
                {
                    slotA.item = null;
                    slotA.quantity = 0;
                }
                OnInventoryUpdated?.Invoke();
                return;
            }
        }

        var temp = slots[indexA];
        slots[indexA] = slots[indexB];
        slots[indexB] = temp;
        OnInventoryUpdated?.Invoke();
    }

    public int GetFirstEmptyHotbarIndex()
    {
        for (int i = 0; i < 6; i++)
        {
            if (hotbarSlots[i] == null || hotbarSlots[i].item == null || hotbarSlots[i].quantity <= 0)
                return i;
        }
        return -1;
    }

    public void MoveHotbarToInventory(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= 6) return;
        var hotbarSlot = hotbarSlots[hotbarIndex];
        if (hotbarSlot == null || hotbarSlot.item == null || hotbarSlot.quantity <= 0) return;

        AddItem(hotbarSlot.item, hotbarSlot.quantity);
        hotbarSlots[hotbarIndex] = new InventorySlot(null, 0);
        OnHotbarChanged?.Invoke();
    }

    public bool ConsumeActiveHotbarItem()
    {
        var slot = GetActiveHotbarSlot();
        if (slot == null || slot.item == null || slot.quantity <= 0) return false;

        slot.quantity--;
        if (slot.quantity <= 0)
        {
            slot.item = null;
            slot.quantity = 0;
        }
        OnHotbarChanged?.Invoke();
        return true;
    }

    public bool ConsumeHotbarSlot(int hotbarIndex)
    {
        if (hotbarIndex < 0 || hotbarIndex >= 6) return false;
        var slot = hotbarSlots[hotbarIndex];
        if (slot == null || slot.item == null || slot.quantity <= 0) return false;

        slot.quantity--;
        if (slot.quantity <= 0)
        {
            slot.item = null;
            slot.quantity = 0;
        }
        OnHotbarChanged?.Invoke();
        return true;
    }

    public bool ConsumeInventorySlot(int invIndex)
    {
        EnsureCapacity();
        if (invIndex < 0 || invIndex >= INVENTORY_CAPACITY) return false;
        var slot = slots[invIndex];
        if (slot == null || slot.item == null || slot.quantity <= 0) return false;

        slot.quantity--;
        if (slot.quantity <= 0)
        {
            slot.item = null;
            slot.quantity = 0;
        }
        OnInventoryUpdated?.Invoke();
        return true;
    }

    /// <summary>
    /// Counts how many of a specific item the player has across all 6 hotbar slots.
    /// </summary>
    public int GetHotbarItemCount(ItemData item)
    {
        if (item == null) return 0;
        int total = 0;
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item != null &&
                hotbarSlots[i].item.itemId == item.itemId)
            {
                total += hotbarSlots[i].quantity;
            }
        }
        return total;
    }

    /// <summary>
    /// Removes a specified amount of an item from hotbar slots.
    /// Returns the actual amount removed.
    /// </summary>
    public int RemoveFromHotbar(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return 0;

        int remaining = amount;
        for (int i = 0; i < hotbarSlots.Length && remaining > 0; i++)
        {
            if (hotbarSlots[i] != null && hotbarSlots[i].item != null &&
                hotbarSlots[i].item.itemId == item.itemId)
            {
                int canRemove = Mathf.Min(hotbarSlots[i].quantity, remaining);
                hotbarSlots[i].quantity -= canRemove;
                remaining -= canRemove;

                if (hotbarSlots[i].quantity <= 0)
                {
                    hotbarSlots[i].item = null;
                    hotbarSlots[i].quantity = 0;
                }
            }
        }

        int removed = amount - remaining;
        if (removed > 0)
        {
            OnHotbarChanged?.Invoke();
            OnItemRemoved?.Invoke(item, removed);
        }

        return removed;
    }

    /// <summary>
    /// Counts how many of a specific item the player has across entire inventory (both Hotbar and Backpack slots).
    /// </summary>
    public int GetTotalItemCount(ItemData item)
    {
        if (item == null) return 0;
        return GetItemCount(item);
    }

    /// <summary>
    /// Removes up to 'amount' of an item across hotbar and backpack, returning the exact quantity removed.
    /// </summary>
    public int RemoveFromTotalInventory(ItemData item, int amount)
    {
        if (item == null || amount <= 0) return 0;
        int removedFromHotbar = RemoveFromHotbar(item, amount);
        int remainingNeeded = amount - removedFromHotbar;
        int removedFromBackpack = 0;
        if (remainingNeeded > 0)
        {
            int beforeCount = GetItemCount(item);
            if (beforeCount > 0)
            {
                int toTake = Mathf.Min(beforeCount, remainingNeeded);
                if (RemoveItem(item, toTake))
                {
                    removedFromBackpack = toTake;
                }
            }
        }
        return removedFromHotbar + removedFromBackpack;
    }

    // =========================================================================
    // ITEM DROPPING SYSTEM ([Q] & DRAG-OUT-OF-INVENTORY)
    // =========================================================================

    /// <summary>
    /// Drops an item into the 3D game world in front of the player.
    /// Attached with WorldPickup so the player can aim at it and press [E] to pick it back up.
    /// </summary>
    public GameObject DropItem(ItemData item, int amount, Vector3? customSpawnPos = null, Vector3? customForward = null)
    {
        if (item == null || amount <= 0) return null;

        // Find the player in the world to guarantee item spawns directly in front of player
        Transform playerT = null;
        PlayerMovement pm = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
        if (pm != null)
        {
            playerT = pm.transform;
        }
        else
        {
            GameObject pGo = GameObject.FindGameObjectWithTag("Player");
            if (pGo != null) playerT = pGo.transform;
        }

        Transform cam = Camera.main != null ? Camera.main.transform : (playerT != null ? playerT : transform);
        Vector3 forward = customForward ?? (cam != null ? cam.forward : (playerT != null ? playerT.forward : transform.forward));
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f) forward = (playerT != null ? playerT.forward : Vector3.forward);
        forward.Normalize();

        Vector3 basePos = playerT != null ? playerT.position : transform.position;
        Vector3 candidate = basePos + forward * 1.4f + Vector3.up * 0.45f;
        Vector3 spawnPos = customSpawnPos ?? WorldDropHelper.ResolveNonOverlappingDropSpot(candidate, 0.65f, playerT != null ? playerT.position : (Vector3?)null);

        GameObject drop = null;

        // 1. Try configured worldDropPrefab
        if (item.worldDropPrefab != null)
        {
            drop = Instantiate(item.worldDropPrefab, spawnPos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
        }

        // 2. Try known drop prefabs if worldDropPrefab wasn't set
        if (drop == null)
        {
            drop = TryCreateDropFromKnownAssets(item, spawnPos);
        }

        // 3. Fallback procedural visual
        if (drop == null)
        {
            drop = CreateProceduralDropVisual(item, spawnPos);
        }

        if (drop != null)
        {
            drop.name = $"Dropped_{item.itemName}";

            // Guarantee a visible 3D mesh so no item ever appears invisible
            EnsureDropVisualMesh(drop, item);

            WorldPickup wp = drop.GetComponent<WorldPickup>();
            if (wp == null) wp = drop.AddComponent<WorldPickup>();
            wp.itemData = item;
            wp.amount = amount;
            wp.enableAutoPickup = false;
            wp.isRuntimeDrop = true;

            Collider col = drop.GetComponent<Collider>();
            if (col == null)
            {
                SphereCollider sc = drop.AddComponent<SphereCollider>();
                sc.radius = 0.5f;
                sc.isTrigger = true;
            }

            WorldDropHelper.SnapTransformToGround(drop.transform, 0.04f);

            if (item.itemId != null && item.itemId.Equals("wood", StringComparison.OrdinalIgnoreCase) &&
                drop.GetComponent<WorldLogSplitting>() == null)
            {
                drop.AddComponent<WorldLogSplitting>();
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"Dropped {amount}x {item.itemName}", 1.4f);
        }

        Debug.Log($"[Inventory] Dropped {amount}x {item.itemName} at {spawnPos}");
        return drop;
    }

    /// <summary>
    /// Drops items from the specified hotbar slot (e.g. via [Q] key or UI drag).
    /// </summary>
    public bool DropFromHotbar(int hotbarIndex, int amount = 1)
    {
        if (hotbarIndex < 0 || hotbarIndex >= 6) return false;
        var slot = hotbarSlots[hotbarIndex];
        if (slot == null || slot.item == null || slot.quantity <= 0) return false;

        int dropAmount = Mathf.Min(amount, slot.quantity);
        ItemData itemToDrop = slot.item;

        slot.quantity -= dropAmount;
        if (slot.quantity <= 0)
        {
            slot.item = null;
            slot.quantity = 0;
        }

        DropItem(itemToDrop, dropAmount);

        OnHotbarChanged?.Invoke();
        OnInventoryUpdated?.Invoke();
        return true;
    }

    /// <summary>
    /// Drops items from the currently active hotbar slot that player is holding.
    /// </summary>
    public bool DropActiveHotbarItem(int amount = 1)
    {
        return DropFromHotbar(activeHotbarIndex, amount);
    }

    /// <summary>
    /// Drops items from the specified backpack inventory slot (e.g. via [Q] key or UI drag).
    /// </summary>
    public bool DropFromInventory(int invIndex, int amount = 1)
    {
        EnsureCapacity();
        if (invIndex < 0 || invIndex >= INVENTORY_CAPACITY) return false;
        var slot = slots[invIndex];
        if (slot == null || slot.item == null || slot.quantity <= 0) return false;

        int dropAmount = Mathf.Min(amount, slot.quantity);
        ItemData itemToDrop = slot.item;

        slot.quantity -= dropAmount;
        if (slot.quantity <= 0)
        {
            slot.item = null;
            slot.quantity = 0;
        }

        DropItem(itemToDrop, dropAmount);

        OnInventoryUpdated?.Invoke();
        return true;
    }

    private GameObject TryCreateDropFromKnownAssets(ItemData item, Vector3 spawnPos)
    {
        if (item == null) return null;
        string id = (item.itemId ?? "").ToLower();
        string name = (item.itemName ?? "").ToLower();

        string prefabPath = null;
        // 1. Tools first (prevents "stone_pickaxe" or "stone_axe" matching generic "stone")
        if (id.Contains("pickaxe") || name.Contains("pickaxe"))
        {
            prefabPath = "Assets/Prefabs/Environment/Drop_Pickaxe_Prefab.prefab";
        }
        else if ((id.Contains("axe") || name.Contains("axe")) && !id.Contains("pickaxe"))
        {
            prefabPath = "Assets/Prefabs/Environment/Drop_Axe_Prefab.prefab";
        }
        else if (id.Contains("shovel") || name.Contains("shovel"))
        {
            prefabPath = "Assets/Prefabs/Items/Shovel_Held_Prefab.prefab";
        }
        // 2. Food & Animal Drops
        else if (id.Contains("meat") || name.Contains("meat"))
        {
            prefabPath = "Assets/Prefabs/Environment/ChickenMeat_Drop.prefab";
        }
        else if (id.Contains("white_egg") || (id.Contains("egg") && name.Contains("white")))
        {
            prefabPath = "Assets/Prefabs/Environment/WhiteEgg_Drop.prefab";
        }
        else if (id.Contains("brown_egg") || id.Contains("egg"))
        {
            prefabPath = "Assets/Prefabs/Environment/BrownEgg_Drop.prefab";
        }
        // 3. Resources & Drops
        else if (id.Contains("wood") || name.Contains("wood"))
        {
            prefabPath = "Assets/Prefabs/Environment/Drop_Wood_Prefab.prefab";
        }
        else if (id.Contains("stick") || name.Contains("stick"))
        {
            prefabPath = "Assets/Prefabs/Environment/Drop_Stick_Prefab.prefab";
        }
        else if (id.Contains("stone") || name.Contains("stone"))
        {
            prefabPath = "Assets/Prefabs/Environment/Pickup_Stone_Prefab.prefab";
        }
        else if (id.Contains("rock") || name.Contains("rock"))
        {
            prefabPath = "Assets/Prefabs/Environment/Pickup_Rock_Prefab.prefab";
        }

        if (!string.IsNullOrEmpty(prefabPath))
        {
            GameObject prefabAsset = AshboundAssetRegistry.GetPrefab(prefabPath);
            if (prefabAsset != null)
            {
                return Instantiate(prefabAsset, spawnPos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
            }
        }
        return null;
    }

    private void EnsureDropVisualMesh(GameObject drop, ItemData item)
    {
        if (drop == null || item == null) return;

        MeshFilter mf = drop.GetComponentInChildren<MeshFilter>();
        MeshRenderer mr = drop.GetComponentInChildren<MeshRenderer>();
        if (mf != null && mf.sharedMesh != null && mr != null && mr.sharedMaterials != null && mr.sharedMaterials.Length > 0 && mr.sharedMaterials[0] != null)
        {
            return;
        }

        Transform visual = drop.transform.Find("VisualModel");
        if (visual == null)
        {
            GameObject vGo = new GameObject("VisualModel");
            vGo.transform.SetParent(drop.transform, false);
            visual = vGo.transform;
        }

        visual.localPosition = new Vector3(0f, 0.15f, 0f);
        visual.localScale = new Vector3(0.35f, 0.35f, 0.35f);

        if (mf == null) mf = visual.gameObject.GetComponent<MeshFilter>() ?? visual.gameObject.AddComponent<MeshFilter>();
        if (mr == null) mr = visual.gameObject.GetComponent<MeshRenderer>() ?? visual.gameObject.AddComponent<MeshRenderer>();

        if (mf.sharedMesh == null)
        {
            GameObject tempPrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mf.sharedMesh = tempPrim.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempPrim);
        }

        if (mr.sharedMaterial == null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = item.category switch
            {
                ItemCategory.Tool or ItemCategory.Weapon => new Color(0.3f, 0.65f, 0.95f),
                ItemCategory.Armor => new Color(0.9f, 0.75f, 0.2f),
                ItemCategory.Consumable => new Color(0.9f, 0.35f, 0.3f),
                ItemCategory.Resource => new Color(0.65f, 0.45f, 0.25f),
                _ => new Color(0.7f, 0.7f, 0.7f)
            };
            mr.material = mat;
        }
    }

    private GameObject CreateProceduralDropVisual(ItemData item, Vector3 spawnPos)
    {
        GameObject root = new GameObject($"Drop_{item.itemName}");
        root.transform.position = spawnPos;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "DropVisual";
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
        visual.transform.localPosition = new Vector3(0f, 0.18f, 0f);

        Collider c = visual.GetComponent<Collider>();
        if (c != null) Destroy(c);

        Renderer r = visual.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = item.category switch
            {
                ItemCategory.Tool or ItemCategory.Weapon => new Color(0.3f, 0.6f, 0.9f),
                ItemCategory.Armor => new Color(0.85f, 0.75f, 0.2f),
                ItemCategory.Consumable => new Color(0.9f, 0.35f, 0.3f),
                ItemCategory.Resource => new Color(0.6f, 0.45f, 0.3f),
                _ => new Color(0.8f, 0.8f, 0.8f)
            };
            r.material = mat;
        }

        return root;
    }
}
