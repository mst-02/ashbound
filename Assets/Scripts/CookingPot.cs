using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Interactive Cooking Pot (الطنجرة / الحلة) workstation for brewing Soups, Stews, and Egg meals.
/// Strictly requires an active burning Campfire nearby (within fireSearchRadius) or active flame.
/// </summary>
public class CookingPot : MonoBehaviour, IInteractable
{
    [Header("Cooking Pot Settings")]
    public string potName = "Cooking Pot";
    public float fireSearchRadius = 5.5f;
    public float simmerDuration = 6f;

    [Header("Runtime Simmer State")]
    public bool isSimmering = false;
    public CraftingRecipe activeRecipe;
    public float simmerTimer = 0f;
    public ItemData readyMeal;

    private BuildableStructure buildable;
    private bool IsStructureBuilt
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }

    private void Awake()
    {
        buildable = GetComponentInParent<BuildableStructure>();
    }

    void Update()
    {
        if (!IsStructureBuilt) return;
        if (!isSimmering || activeRecipe == null) return;

        // Pause simmering if fire goes out!
        if (!HasActiveHeatSource()) return;

        simmerTimer += Time.deltaTime;
        // Subtle bubbling broth pulse & steam wisps while cooking
        Transform vis = transform.Find("VisualModel");
        if (vis != null)
        {
            float simmerBob = 1.0f + Mathf.Sin(Time.time * 12f) * 0.015f;
            vis.localScale = new Vector3(simmerBob, 1f, simmerBob);
        }
        if (Random.value < Time.deltaTime * 2.5f)
        {
            AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.65f, Vector3.up,
                new Color(0.95f, 0.96f, 0.98f), new Color(1.0f, 0.78f, 0.42f), 2, 1.4f, 0.04f);
        }
        if (simmerTimer >= simmerDuration)
        {
            isSimmering = false;
            simmerTimer = 0f;
            readyMeal = activeRecipe.resultItem;
            activeRecipe = null;

            if (UIManager.Instance != null && readyMeal != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"🍲 {readyMeal.itemName} finished simmering in the Cooking Pot!", 2.5f);
            }
        }
    }

    public bool HasActiveHeatSource()
    {
        return Campfire.FindNearestLitCampfire(transform.position, fireSearchRadius) != null
            || Campfire.IsAnyCampfireBurning;
    }

    public string GetInteractionPrompt()
    {
        if (!IsStructureBuilt) return "";
        if (readyMeal != null)
        {
            return $"🍲 [E] Collect {readyMeal.itemName} (Ready!)";
        }

        if (isSimmering && activeRecipe != null)
        {
            int pct = Mathf.RoundToInt((simmerTimer / Mathf.Max(0.1f, simmerDuration)) * 100f);
            if (!HasActiveHeatSource())
            {
                return $"🔥 Simmering Paused ({pct}%) — Campfire is OUT!";
            }
            return $"🍲 Simmering {activeRecipe.resultItem.itemName}... ({pct}%)";
        }

        if (!HasActiveHeatSource())
        {
            return "🔥 Cooking Pot requires a LIT Campfire!";
        }

        CraftingRecipe nextRecipe = GetFirstCraftableSoupRecipe();
        if (nextRecipe != null)
        {
            return $"🍲 [E] Cook {nextRecipe.resultItem.itemName}";
        }

        return "🍲 Cooking Pot (Combine Meat + Egg/Berries/Apple for Soups & Stews)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsStructureBuilt) return;
        Inventory inv = interactor != null ? (interactor.GetComponent<Inventory>() ?? Inventory.Instance) : Inventory.Instance;
        if (inv == null) return;

        // 1. Collect ready meal (Inventory-full safe)
        if (readyMeal != null)
        {
            int added = inv.AddItemReturningAdded(readyMeal, 1);
            if (added <= 0)
            {
                if (UIManager.Instance != null)
                    UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear 1 slot to collect meal.", 2f);
                return;
            }
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt($"🍲 Collected {readyMeal.itemName}!", 2.2f);
            readyMeal = null;
            return;
        }

        if (isSimmering)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("🍲 Meal is still simmering...", 1.5f);
            return;
        }

        // 2. Require active fire
        if (!HasActiveHeatSource())
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("🔥 Cannot cook without a LIT Campfire!", 2.2f);
            return;
        }

        // 3. Start simmering first craftable CookingPot recipe
        CraftingRecipe recipe = GetFirstCraftableSoupRecipe();
        if (recipe == null)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("🍲 Missing soup ingredients! Check Guide Book [B] for Cooking Pot recipes.", 2.2f);
            return;
        }

        // Deduct ingredients
        for (int i = 0; i < recipe.ingredients.Count; i++)
        {
            var ing = recipe.ingredients[i];
            if (ing.item != null) inv.RemoveItem(ing.item, ing.amount);
        }

        activeRecipe = recipe;
        simmerTimer = 0f;
        isSimmering = true;

        if (UIManager.Instance != null)
            UIManager.Instance.ShowTemporaryPrompt($"🍲 Started cooking {recipe.resultItem.itemName} ({simmerDuration:F0}s)...", 2.2f);
    }

    private CraftingRecipe GetFirstCraftableSoupRecipe()
    {
        if (Inventory.Instance == null || CraftingManager.Instance == null) return null;
        List<CraftingRecipe> recipes = CraftingManager.Instance.GetRecipesForStation(CraftingStationType.CookingPot);
        if (recipes == null) return null;

        for (int i = 0; i < recipes.Count; i++)
        {
            var r = recipes[i];
            if (r != null && r.CanCraft(Inventory.Instance))
            {
                return r;
            }
        }
        return null;
    }
}
