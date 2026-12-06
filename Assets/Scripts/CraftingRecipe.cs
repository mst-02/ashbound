using System.Collections.Generic;
using UnityEngine;

public enum CraftingStationType
{
    HandCrafting,
    CraftingTable,
    Furnace,
    PurificationStation,
    FuelProcessor,
    Campfire,
    CookingPot
}

[CreateAssetMenu(fileName = "NewCraftingRecipe", menuName = "Ashbound/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    [Header("Recipe Information")]
    public string recipeId;
    public string recipeName;
    [TextArea(2, 3)]
    public string description;
    public CraftingStationType requiredStation = CraftingStationType.CraftingTable;

    [Header("Ingredients")]
    public List<LevelUpgradeCost> ingredients = new List<LevelUpgradeCost>();

    [Header("Crafting Output")]
    public ItemData resultItem;
    public int resultAmount = 1;
    [Tooltip("Crafting time in seconds. 0 = Instant.")]
    public float craftDuration = 0f;
    [Tooltip("If true, requires a burning Campfire nearby/active (disabled when fire goes out).")]
    public bool requiresActiveFire = false;

    /// <summary>
    /// Checks whether the inventory has all necessary ingredients.
    /// </summary>
    public bool CanCraft(Inventory inventory)
    {
        if (inventory == null || resultItem == null) return false;
        if (requiresActiveFire && !Campfire.IsAnyCampfireBurning) return false;

        for (int i = 0; i < ingredients.Count; i++)
        {
            var ing = ingredients[i];
            if (ing.item != null && !inventory.HasItem(ing.item, ing.amount))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Deducts ingredients and yields the crafted item.
    /// </summary>
    public bool Craft(Inventory inventory)
    {
        if (!CanCraft(inventory)) return false;

        for (int i = 0; i < ingredients.Count; i++)
        {
            var ing = ingredients[i];
            if (ing.item != null)
            {
                inventory.RemoveItem(ing.item, ing.amount);
            }
        }

        inventory.AddItem(resultItem, resultAmount);
        Debug.Log($"[Crafting] Successfully crafted {resultAmount}x {resultItem.itemName}!");
        return true;
    }
}
