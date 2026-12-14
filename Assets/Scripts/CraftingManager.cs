using System;
using System.Collections.Generic;
using UnityEngine;

public class CraftingManager : MonoBehaviour
{
    public static CraftingManager Instance { get; private set; }

    [Header("All Registered Recipes")]
    public List<CraftingRecipe> allRecipes = new List<CraftingRecipe>();

    // Decoupled C# Events
    public static event Action<CraftingRecipe> OnRecipeCrafted;
    public static event Action<CraftingStationType> OnCraftingStationOpened;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        if (allRecipes == null || allRecipes.Count == 0)
        {
            LoadAllRecipes();
        }
    }

    public void LoadAllRecipes()
    {
        if (allRecipes == null) allRecipes = new List<CraftingRecipe>();

        var registryRecipes = AshboundAssetRegistry.GetAllRecipes();
        if (registryRecipes != null && registryRecipes.Count > 0)
        {
            foreach (var r in registryRecipes)
            {
                if (r != null && IsValidRecipe(r) && !allRecipes.Contains(r)) allRecipes.Add(r);
            }
        }

        CraftingRecipe[] loaded = Resources.LoadAll<CraftingRecipe>("Recipes");
        if (loaded != null && loaded.Length > 0)
        {
            foreach (var r in loaded)
            {
                if (r != null && IsValidRecipe(r) && !allRecipes.Contains(r)) allRecipes.Add(r);
            }
        }

        foreach (var ex in AshboundV150ContentBootstrap.ExtraRecipes)
        {
            if (ex != null && !allRecipes.Contains(ex)) allRecipes.Add(ex);
        }
    }

    private bool IsValidRecipe(CraftingRecipe r)
    {
        if (r == null) return false;
        string id = r.recipeId != null ? r.recipeId.ToLower() : "";
        string name = r.recipeName != null ? r.recipeName.ToLower() : "";
        // Single unified axe only (Wood + Stone + Rope) - cancel separate iron/gold axes
        if (id.Contains("iron_axe") || id.Contains("gold_axe") || name.Contains("iron axe") || name.Contains("gold axe"))
        {
            return false;
        }
        // Prune legacy generic meat recipes superseded by 4x4 species-specific meat recipes
        string resId = r.resultItem != null && r.resultItem.itemId != null ? r.resultItem.itemId.ToLower() : "";
        if (id == "recipe_clean_meat" || id == "recipe_cooked_meat" || id == "recipe_dried_meat" || id == "recipe_corrupted_meat" ||
            resId == "clean_meat" || resId == "cooked_meat" || resId == "dried_meat" || resId == "corrupted_meat")
        {
            return false;
        }
        return true;
    }

    public void NotifyStationOpened(CraftingStationType station)
    {
        OnCraftingStationOpened?.Invoke(station);
    }

    public List<CraftingRecipe> GetRecipesForStation(CraftingStationType station)
    {
        List<CraftingRecipe> result = new List<CraftingRecipe>();
        for (int i = 0; i < allRecipes.Count; i++)
        {
            CraftingRecipe r = allRecipes[i];
            if (r == null) continue;
            // Backpack / HandCrafting unlocks tools, weapons, bow, arrows, torch, rope, campfire kit cleanly without needing a table!
            if (station == CraftingStationType.HandCrafting)
            {
                if (r.recipeId == "recipe_crafting_table" || (r.resultItem != null && r.resultItem.itemId == "crafting_table")) continue;
                if (r.requiredStation == CraftingStationType.HandCrafting || r.requiredStation == CraftingStationType.CraftingTable)
                    result.Add(r);
            }
            else if (r.requiredStation == station)
            {
                result.Add(r);
            }
        }
        return result;
    }

    public bool TryCraft(CraftingRecipe recipe)
    {
        if (recipe == null) return false;

        Inventory playerInv = Inventory.Instance;
        if (playerInv == null)
        {
            Debug.LogWarning("[CraftingManager] Cannot craft: No player inventory found.");
            return false;
        }

        if (recipe.Craft(playerInv))
        {
            OnRecipeCrafted?.Invoke(recipe);
            return true;
        }
        else
        {
            Debug.Log($"[CraftingManager] Cannot craft {recipe.recipeName}: Missing ingredients!");
            return false;
        }
    }

}
