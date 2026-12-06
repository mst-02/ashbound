using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Built Storage Chest: lets players stash active hotbar stacks [E]
/// or retrieve stored stacks cleanly with [E]/[F].
/// </summary>
public class StorageChestInteractable : MonoBehaviour, IInteractable, IUpgradable
{
    public int maxStacks = 10;
    public List<InventorySlot> storedItems = new List<InventorySlot>();

    public string GetInteractionPrompt()
    {
        ItemData held = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        if (held != null && storedItems.Count < maxStacks)
            return $"📦 [E] Store {held.itemName} in Chest ({storedItems.Count}/{maxStacks})";
        if (storedItems.Count > 0)
            return $"📦 [E] Take Items from Chest ({storedItems.Count}/{maxStacks})";
        return $"📦 Storage Chest (Empty 0/{maxStacks})";
    }

    public void OnInteract(GameObject interactor)
    {
        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        ItemData held = inv.GetActiveHotbarItem();
        if (held != null && storedItems.Count < maxStacks)
        {
            int qty = inv.GetHotbarItemCount(held);
            if (qty > 0)
            {
                inv.RemoveFromTotalInventory(held, qty);
                storedItems.Add(new InventorySlot(held, qty));
                AshboundAudioManager.PlayBackpackSound(true);
                UIManager.Instance?.ShowTemporaryPrompt($"📦 Stored {qty}x {held.itemName} ({storedItems.Count}/{maxStacks}).", 1.8f);
                return;
            }
        }

        RetrieveAll(inv);
    }

    public string GetUpgradePrompt() => storedItems.Count > 0 ? $"📦 [F] Retrieve All Chest Items ({storedItems.Count})" : "";
    public bool CanUpgrade() => storedItems.Count > 0;
    public void TryUpgrade() => RetrieveAll(Inventory.Instance);

    private void RetrieveAll(Inventory inv)
    {
        if (inv == null || storedItems.Count == 0)
        {
            UIManager.Instance?.ShowTemporaryPrompt("📦 Chest is empty — hold an item on Hotbar & press [E] to store.", 1.8f);
            return;
        }
        int total = 0;
        for (int i = storedItems.Count - 1; i >= 0; i--)
        {
            var s = storedItems[i];
            if (s == null || s.item == null || s.quantity <= 0) { storedItems.RemoveAt(i); continue; }
            int added = inv.AddItemReturningAdded(s.item, s.quantity);
            total += added;
            int left = s.quantity - added;
            if (left > 0) WorldDropHelper.SpawnDrop(s.item, left, transform.position + Vector3.up * 0.85f, 0.5f);
            storedItems.RemoveAt(i);
        }
        AshboundAudioManager.PlayBackpackSound(false);
        UIManager.Instance?.ShowTemporaryPrompt($"📦 Retrieved +{total} items from Chest!", 2.0f);
    }
}
