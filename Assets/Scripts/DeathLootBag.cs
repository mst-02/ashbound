using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dropped satchel spawned at the player's death location containing unstored items.
/// Players must walk back to recover their gear; protects against Inventory Full loss.
/// </summary>
public class DeathLootBag : MonoBehaviour, IInteractable
{
    [SerializeField] private List<InventorySlot> storedItems = new List<InventorySlot>();

    public int RemainingStacks => storedItems != null ? storedItems.Count : 0;

    public void Initialize(List<InventorySlot> items)
    {
        storedItems.Clear();
        if (items == null) return;
        foreach (var slot in items)
        {
            if (slot != null && slot.item != null && slot.quantity > 0)
            {
                storedItems.Add(new InventorySlot(slot.item, slot.quantity));
            }
        }
    }

    public string GetInteractionPrompt()
    {
        return $"🎒 [E] Recover Death Bag ({RemainingStacks} stacks)";
    }

    public void OnInteract(GameObject interactor)
    {
        Inventory inv = interactor != null ? interactor.GetComponent<Inventory>() ?? Inventory.Instance : Inventory.Instance;
        if (inv == null) return;

        int recoveredTotal = 0;
        for (int i = storedItems.Count - 1; i >= 0; i--)
        {
            var slot = storedItems[i];
            if (slot == null || slot.item == null || slot.quantity <= 0)
            {
                storedItems.RemoveAt(i);
                continue;
            }

            int added = inv.AddItemReturningAdded(slot.item, slot.quantity);
            if (added > 0)
            {
                recoveredTotal += added;
                slot.quantity -= added;
                if (slot.quantity <= 0)
                {
                    storedItems.RemoveAt(i);
                }
            }
        }

        if (UIManager.Instance != null)
        {
            if (storedItems.Count == 0)
            {
                UIManager.Instance.ShowTemporaryPrompt($"🎒 Recovered all items ({recoveredTotal})!", 2.0f);
            }
            else if (recoveredTotal > 0)
            {
                UIManager.Instance.ShowTemporaryPrompt($"🎒 Recovered {recoveredTotal} items — Inventory Full ({storedItems.Count} stacks left)!", 2.2f);
            }
            else
            {
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear space to recover your bag.", 2.0f);
            }
        }

        if (storedItems.Count == 0)
        {
            Destroy(gameObject);
        }
    }
}
