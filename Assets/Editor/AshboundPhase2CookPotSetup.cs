using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 2.3 Cooking Pot workstation, Soup/Stew/Omelet items, recipes, prefab, and BuildableData.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase2CookPotSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string RecipesDir = "Assets/ScriptableObjects/Recipes";
    private const string BuildablesDir = "Assets/Resources/Buildables";
    private const string PrefabsDir = "Assets/Prefabs/Buildables";

    static AshboundPhase2CookPotSetup()
    {
        EditorApplication.delayCall += EnsureCookPotExists;
    }

    private static void EnsureCookPotExists()
    {
        if (!File.Exists($"{ItemsDir}/soup_poultry.asset") ||
            !File.Exists($"{BuildablesDir}/cooking_pot.asset"))
        {
            SetupCookingPotMenu(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 2.3 (Cooking Pot & Soup Recipes)")]
    public static void SetupCookingPotMenuCmd()
    {
        SetupCookingPotMenu(silent: false);
    }

    public static void SetupCookingPotMenu(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(RecipesDir);
        Directory.CreateDirectory(BuildablesDir);
        Directory.CreateDirectory(PrefabsDir);

        ItemData rawPoultry = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/raw_poultry.asset");
        ItemData rawFish = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/raw_fish.asset");
        ItemData rawBeef = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/raw_beef.asset");
        ItemData rawGame = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/raw_game.asset");
        ItemData brownEgg = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/brown_egg.asset");
        ItemData whiteEgg = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/white_egg.asset");
        ItemData egg = brownEgg ?? whiteEgg;
        ItemData berries = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wild_berries.asset");
        ItemData apple = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/apple.asset");
        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wood.asset");
        ItemData ironIngot = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/iron_ingot.asset");
        ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/stone.asset");

        // 1. Meal Items
        ItemData soupPoultry = UpsertMeal("soup_poultry", "Poultry & Egg Soup", "Warm nourishing poultry broth with egg and berries.", 65f, 40f);
        ItemData stewBeef = UpsertMeal("stew_beef", "Hearty Beef Stew", "Rich slow-simmered beef stew with apple and berries.", 80f, 50f);
        ItemData soupFish = UpsertMeal("soup_fish", "Fisherman's Chowder", "Creamy coastal fish chowder.", 60f, 38f);
        ItemData stewGame = UpsertMeal("stew_game", "Hunter's Game Stew", "Savory wild game stew.", 72f, 45f);
        ItemData omelet = UpsertMeal("egg_omelet", "Wild Berry Omelet", "Filling pan omelet made with farm eggs.", 45f, 25f);

        // 2. Cooking Pot Recipes (strictly requiresActiveFire = true)
        UpsertPotRecipe("recipe_soup_poultry", "Cook Poultry Soup", soupPoultry,
            (rawPoultry, 1), (egg, 1), (berries, 1));
        UpsertPotRecipe("recipe_stew_beef", "Cook Beef Stew", stewBeef,
            (rawBeef, 1), (apple, 1), (berries, 1));
        UpsertPotRecipe("recipe_soup_fish", "Cook Fish Chowder", soupFish,
            (rawFish, 1), (berries, 1), (egg, 1));
        UpsertPotRecipe("recipe_stew_game", "Cook Game Stew", stewGame,
            (rawGame, 1), (apple, 1), (egg, 1));
        UpsertPotRecipe("recipe_egg_omelet", "Cook Berry Omelet", omelet,
            (egg, 2), (berries, 1));

        // 3. Cooking Pot Prefab + BuildableData
        GameObject potPrefab = CreateOrUpdateCookingPotPrefab();
        CreateOrUpdateCookingPotBuildable(potPrefab, ironIngot, stone, wood);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase2CookPotSetup] Cooking Pot, 5 Soup/Stew meals, and BuildableData synced!");
        }
    }

    private static ItemData UpsertMeal(string assetName, string displayName, string desc, float hunger, float health)
    {
        string path = $"{ItemsDir}/{assetName}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = assetName;
        item.itemName = displayName;
        item.description = desc;
        item.category = ItemCategory.Consumable;
        item.maxStackSize = 10;
        item.isConsumable = true;
        item.hungerRestored = hunger;
        item.healthRestored = health;
        item.meatSpecies = MeatSpecies.None;
        item.meatState = MeatState.None;

        EditorUtility.SetDirty(item);
        return item;
    }

    private static void UpsertPotRecipe(string assetName, string recipeName, ItemData result, params (ItemData item, int count)[] reqs)
    {
        if (result == null) return;
        var list = new List<LevelUpgradeCost>();
        foreach (var r in reqs)
        {
            if (r.item != null && r.count > 0)
            {
                list.Add(new LevelUpgradeCost { item = r.item, amount = r.count });
            }
        }
        if (list.Count == 0) return;

        string path = $"{RecipesDir}/{assetName}.asset";
        CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(recipe, path);
        }

        recipe.recipeId = assetName;
        recipe.recipeName = recipeName;
        recipe.requiredStation = CraftingStationType.CookingPot;
        recipe.requiresActiveFire = true;
        recipe.resultItem = result;
        recipe.resultAmount = 1;
        recipe.ingredients = list;
        EditorUtility.SetDirty(recipe);
    }

    public static GameObject CreateOrUpdateCookingPotPrefab()
    {
        string prefabPath = $"{PrefabsDir}/Cooking_Pot_Prefab.prefab";
        string ironMatPath = "Assets/Art/Materials/Environment/CookingPot_Iron_Mat.mat";
        string woodMatPath = "Assets/Art/Materials/Environment/CookingPot_Wood_Mat.mat";
        Directory.CreateDirectory("Assets/Art/Materials/Environment");

        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material ironMat = AssetDatabase.LoadAssetAtPath<Material>(ironMatPath);
        if (ironMat == null)
        {
            ironMat = new Material(urp) { color = new Color(0.20f, 0.21f, 0.24f) };
            AssetDatabase.CreateAsset(ironMat, ironMatPath);
        }

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>(woodMatPath);
        if (woodMat == null)
        {
            woodMat = new Material(urp) { color = new Color(0.38f, 0.24f, 0.14f) };
            AssetDatabase.CreateAsset(woodMat, woodMatPath);
        }

        GameObject root = new GameObject("Cooking_Pot_Prefab");

        // Tripod legs
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 120f * Mathf.Deg2Rad;
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leg.name = $"TripodLeg_{i}";
            leg.transform.SetParent(root.transform, false);
            leg.transform.localPosition = new Vector3(Mathf.Cos(ang) * 0.35f, 0.45f, Mathf.Sin(ang) * 0.35f);
            leg.transform.localRotation = Quaternion.Euler(Mathf.Sin(ang) * 18f, 0f, -Mathf.Cos(ang) * 18f);
            leg.transform.localScale = new Vector3(0.05f, 0.50f, 0.05f);
            leg.GetComponent<Renderer>().sharedMaterial = woodMat;
            Object.DestroyImmediate(leg.GetComponent<Collider>());
        }

        // Cast-iron pot cauldron
        GameObject cauldron = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cauldron.name = "CauldronBody";
        cauldron.transform.SetParent(root.transform, false);
        cauldron.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        cauldron.transform.localScale = new Vector3(0.55f, 0.22f, 0.55f);
        cauldron.GetComponent<Renderer>().sharedMaterial = ironMat;
        Object.DestroyImmediate(cauldron.GetComponent<Collider>());

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.48f, 0f);
        box.size = new Vector3(0.95f, 0.96f, 0.95f);

        root.AddComponent<CookingPot>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static void CreateOrUpdateCookingPotBuildable(GameObject potPrefab, ItemData ironIngot, ItemData stone, ItemData wood)
    {
        string path = $"{BuildablesDir}/cooking_pot.asset";
        BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
        if (bd == null)
        {
            bd = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bd, path);
        }

        bd.buildableId = "cooking_pot";
        bd.buildableName = "Cooking Pot";
        bd.description = "Cast-iron cauldron for simmering nourishing soups, stews, and omelets near a lit Campfire.";
        bd.category = BuildableCategory.Utilities;
        bd.builtPrefab = potPrefab;
        bd.snapToGround = true;

        var reqs = new List<ResourceRequirement>();
        if (ironIngot != null) reqs.Add(new ResourceRequirement { item = ironIngot, amount = 2 });
        else if (stone != null) reqs.Add(new ResourceRequirement { item = stone, amount = 4 });
        if (wood != null) reqs.Add(new ResourceRequirement { item = wood, amount = 3 });
        bd.requirements = reqs.ToArray();

        EditorUtility.SetDirty(bd);
    }
}
