using System.Collections.Generic;
using UnityEngine;

public class CraftingStation : MonoBehaviour, IInteractable
{
    [Header("Station Details")]
    public CraftingStationType stationType = CraftingStationType.CraftingTable;
    public string stationName = "Crafting Table";

    [Header("Station Recipes")]
    [Tooltip("Specific recipes craftable at this station. If empty, pulls from CraftingManager.")]
    public List<CraftingRecipe> localRecipes = new List<CraftingRecipe>();

    private BuildableStructure buildable;
    private bool IsStructureBuilt
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }

    public string GetInteractionPrompt()
    {
        if (!IsStructureBuilt) return "";
        CraftingRecipe craftable = GetFirstCraftableRecipe();
        if (craftable != null)
        {
            return $"[E] {stationName}: Craft {craftable.resultItem.itemName}";
        }

        return $"[E] Use {stationName}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsStructureBuilt) return;
        if (CraftingManager.Instance != null)
        {
            CraftingManager.Instance.NotifyStationOpened(stationType);
        }

        // Quick craft next available craftable recipe
        CraftingRecipe craftable = GetFirstCraftableRecipe();
        if (craftable != null)
        {
            if (CraftingManager.Instance != null)
            {
                CraftingManager.Instance.TryCraft(craftable);
            }
            else if (Inventory.Instance != null)
            {
                craftable.Craft(Inventory.Instance);
            }
        }
        else
        {
            Debug.Log($"[{stationName}] No craftable recipes with current inventory items.");
        }
    }

    private CraftingRecipe GetFirstCraftableRecipe()
    {
        Inventory inv = Inventory.Instance;
        if (inv == null) return null;

        List<CraftingRecipe> recipes = localRecipes.Count > 0 
            ? localRecipes 
            : (CraftingManager.Instance != null ? CraftingManager.Instance.GetRecipesForStation(stationType) : null);

        if (recipes == null) return null;

        for (int i = 0; i < recipes.Count; i++)
        {
            if (recipes[i] != null && recipes[i].CanCraft(inv))
            {
                return recipes[i];
            }
        }
        return null;
    }
}
