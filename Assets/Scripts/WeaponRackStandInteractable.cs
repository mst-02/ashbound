using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bow Crafting Stand & Weapon Rack: lets players open Archery Crafting or rack & retrieve weapons/tools.
/// </summary>
public class WeaponRackStandInteractable : MonoBehaviour, IInteractable
{
    public bool isBowStand = false;
    private readonly List<ItemData> rackedItems = new List<ItemData>();

    public string GetInteractionPrompt()
    {
        if (isBowStand) return "🏹 [E] Craft Bow / Arrows (Archery Station)";
        ItemData held = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        if (held != null && rackedItems.Count < 3)
            return $"⚔️ [E] Hang {held.itemName} on Rack ({rackedItems.Count}/3)";
        return rackedItems.Count > 0
            ? $"⚔️ [E] Take Weapon from Rack ({rackedItems.Count}/3)"
            : "⚔️ Weapon Rack (Hold Tool/Weapon & press [E])";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isBowStand)
        {
            CraftingManager.Instance?.NotifyStationOpened(CraftingStationType.CraftingTable);
            DiegeticBackpackController.OpenBackpack(interactor);
            UIManager.Instance?.ShowTemporaryPrompt("🏹 Archery Stand Ready! Craft Bow & Stone Arrows from Backpack Crafting.", 2.4f);
            return;
        }

        Inventory inv = Inventory.Instance;
        if (inv == null) return;
        ItemData held = inv.GetActiveHotbarItem();
        if (held != null && rackedItems.Count < 3)
        {
            inv.RemoveFromTotalInventory(held, 1);
            rackedItems.Add(held);
            UIManager.Instance?.ShowTemporaryPrompt($"⚔️ Hung {held.itemName} on Weapon Rack ({rackedItems.Count}/3).", 1.8f);
            return;
        }

        if (rackedItems.Count > 0)
        {
            ItemData last = rackedItems[rackedItems.Count - 1];
            rackedItems.RemoveAt(rackedItems.Count - 1);
            inv.AddItemReturningAdded(last, 1);
            UIManager.Instance?.ShowTemporaryPrompt($"⚔️ Took {last.itemName} from Weapon Rack.", 1.8f);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt("⚔️ Hold a tool or weapon in hand to mount it on the rack!", 1.8f);
        }
    }
}
