using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dynamic discovery & recipe-knowledge tracker for Ashbound:
/// - Tracks every raw item/resource the player has ever collected (persisted per player via PlayerPrefs).
/// - Unlocks Field Book ([B]) Info & Build entries progressively once the player obtains at least one ingredient.
/// - Fires crisp HUD/Field Book toast notifications for key conversion steps (e.g., Fiber -> Rope, Wood Log -> Half-Log).
/// </summary>
public static class AshboundDiscoveryManager
{
    private const string PrefKey = "Ashbound_DiscoveredItems_v1";

    private static HashSet<string> discovered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static bool loaded = false;
    public static int UnreadBadgeCount { get; private set; } = 0;

    public static event Action<string> OnDiscoveryUnlocked;

    public static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        discovered.Clear();

        string raw = PlayerPrefs.GetString(PrefKey, "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string id = parts[i].Trim();
                if (!string.IsNullOrEmpty(id)) discovered.Add(id);
            }
        }

        // Baseline starter knowledge (always known when waking on the beach)
        discovered.Add("torch");
        discovered.Add("lighter");
        discovered.Add("campfire");
    }

    public static void ResetForNewGame()
    {
        discovered.Clear();
        discovered.Add("torch");
        discovered.Add("lighter");
        discovered.Add("campfire");
        UnreadBadgeCount = 0;
        loaded = true;
        Save();
    }

    public static List<string> GetDiscoveredSnapshot()
    {
        EnsureLoaded();
        return new List<string>(discovered);
    }

    public static void RestoreFromSave(List<string> savedIds)
    {
        discovered.Clear();
        if (savedIds != null)
        {
            for (int i = 0; i < savedIds.Count; i++)
            {
                string id = savedIds[i];
                if (!string.IsNullOrWhiteSpace(id)) discovered.Add(id.Trim());
            }
        }
        discovered.Add("torch");
        discovered.Add("lighter");
        discovered.Add("campfire");
        UnreadBadgeCount = 0;
        loaded = true;
        Save();
    }

    public static void ClearUnreadBadge()
    {
        UnreadBadgeCount = 0;
    }

    public static bool HasDiscovered(string itemId)
    {
        EnsureLoaded();
        if (string.IsNullOrEmpty(itemId)) return false;
        return discovered.Contains(itemId.Trim());
    }

    public static void SeedFromInventory(Inventory inv)
    {
        if (inv == null) return;
        EnsureLoaded();
        bool addedAny = false;
        if (inv.hotbarSlots != null)
        {
            foreach (var s in inv.hotbarSlots)
                if (s != null && s.item != null && !string.IsNullOrEmpty(s.item.itemId))
                    addedAny |= discovered.Add(s.item.itemId.Trim());
        }
        if (inv.Slots != null)
        {
            foreach (var s in inv.Slots)
                if (s != null && s.item != null && !string.IsNullOrEmpty(s.item.itemId))
                    addedAny |= discovered.Add(s.item.itemId.Trim());
        }
        if (addedAny) Save();
    }

    public static void RegisterItemAcquired(ItemData item)
    {
        if (item == null || string.IsNullOrEmpty(item.itemId)) return;
        EnsureLoaded();

        string id = item.itemId.Trim().ToLowerInvariant();
        if (!discovered.Add(id)) return;

        Save();
        UnreadBadgeCount++;

        string hint = GetDiscoveryTip(id, item.itemName);
        if (!string.IsNullOrEmpty(hint) && Application.isPlaying)
        {
            AshboundAudioManager.PlayDiscoveryUnlockSound();
            UIManager.Instance?.ShowTemporaryPrompt($"📖 Field Book Updated: {hint}", 4.0f);
        }
        OnDiscoveryUnlocked?.Invoke(id);
    }

    public static string GetDiscoveryTip(string id, string displayName)
    {
        return id switch
        {
            "fiber" => "Fiber → Rope! Open [I] Backpack to craft Rope (2 Fiber + 1 Wood) for island bridges!",
            "wood" => "Wood Log → Half-Log! Swing an Axe at a Log (or craft in [I]) to make Half-Logs for Bridges & Beds!",
            "half_log" => "Half-Log unlocked! Use Half-Logs + Rope to rebuild Island Bridges & Shelters!",
            "rope" => "Rope unlocked! Bring Rope + Half-Logs to the broken bridges to cross islands!",
            "stone" => "Stone unlocked! Craft a Stone Axe, Stone Pickaxe, Campfire & Stone Walls in [I]/[B]!",
            "iron_ore" => "Iron Ore unlocked! Smelt in a Furnace with Coal to forge Iron Ingots, Iron Shovel, Hammer & Iron Walls!",
            "coal" => "Coal unlocked! Fuels Furnaces & smashes Iron Ore into Ingots!",
            "iron_ingot" => "Iron Ingot unlocked! Craft Iron Tools, Weapons, Repair Hammer & Iron Structures!",
            "wool" => "Wool unlocked! Build a Wooden Bed in [B] to sleep through the night safely!",
            "hay" => "Hay unlocked! Fill a Feeding Trough ([B]) with Hay to gather, heal & breed farm animals!",
            "wheat" => "Wheat unlocked! Craft into Hay (Livestock) or bake into Island Bread over a Campfire!",
            "stick" => "Sticks unlocked! Craft a Fishing Rod, Fish Trap, Torch, Bow & Arrows!",
            "raw_fish" => "Fish unlocked! Cook on a Campfire, smoke on Drying Rack, or catch passively with a Fish Trap!",
            "iron_nails" => "Iron Nails unlocked! Use with a Repair Hammer [RMB] to upgrade Wood -> Stone -> Iron, or craft Fish/Bird Traps!",
            "bone" => "Animal Bone unlocked! Craft a Bone Helmet, Bone Spear, Bone Arrows, or simmer Bone Broth!",
            "animal_fat" => "Animal Fat unlocked! Render with Coal over fire into Oil Flasks & Special Fuel!",
            "coconut" => "Coconut unlocked! Press [RMB] to crack open & restore BOTH Hunger & Thirst, or roast over fire!",
            "raw_crab" => "Shore Crab unlocked! Grill over a Campfire or simmer into Island Crab Chowder!",
            "fresh_milk" => "Fresh Milk unlocked! Drink directly (+25 Thirst) or simmer Creamy Berry Porridge in a Cooking Pot!",
            "seed_wheat" or "seed_carrot" or "seed_potato" or "seed_flax" or "seed_berry" or "seed_aloe" or "seed_frostroot"
                => "Crop Seeds unlocked! Build a Farmland Plot ([B] Utilities), till with Shovel & press [E] to plant!",
            "ship_core_4" => "Obsidian Thermal Core recovered! Bring all 4 Ship Cores + Wood, Rope & Iron Nails to Arctic Escape Cove!",
            _ => $"New entry added for {displayName}. Press [B] to inspect!"
        };
    }

    /// <summary>
    /// Returns true if the player has discovered at least one ingredient required by the buildable
    /// (keeping essential early survival structures visible once starter wood/stone/fiber are found).
    /// </summary>
    public static bool IsBuildableUnlocked(BuildableData bd)
    {
        if (bd == null) return false;
        EnsureLoaded();
        string id = (bd.buildableId ?? "").ToLowerInvariant();
        if (id == "campfire" || id == "storage_chest" || id == "wooden_wall" || id == "wooden_floor" ||
            id == "wooden_fence" || id == "wooden_gate" || id == "feeding_trough" || id == "farm_plot")
            return true;

        if (bd.requirements == null || bd.requirements.Length == 0) return true;
        foreach (var req in bd.requirements)
        {
            if (req != null && req.item != null && HasDiscovered(req.item.itemId))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Returns true if an item or its recipe output should appear in the Field Book Info section.
    /// </summary>
    public static bool IsInfoItemUnlocked(ItemData item, List<CraftingRecipe> allRecipes)
    {
        if (item == null) return false;
        EnsureLoaded();
        string id = (item.itemId ?? "").ToLowerInvariant();
        if (HasDiscovered(id)) return true;

        // Always reveal conversion target if player discovered ANY ingredient of a recipe producing it!
        if (allRecipes != null)
        {
            for (int i = 0; i < allRecipes.Count; i++)
            {
                var r = allRecipes[i];
                if (r == null || r.resultItem == null) continue;
                if (!string.Equals(r.resultItem.itemId, id, StringComparison.OrdinalIgnoreCase)) continue;
                if (r.ingredients == null) continue;
                for (int j = 0; j < r.ingredients.Count; j++)
                {
                    var ing = r.ingredients[j];
                    if (ing.item != null && HasDiscovered(ing.item.itemId))
                        return true;
                }
            }
        }
        return false;
    }

    private static void Save()
    {
        try
        {
            PlayerPrefs.SetString(PrefKey, string.Join("|", discovered));
            PlayerPrefs.Save();
        }
        catch { }
    }
}
