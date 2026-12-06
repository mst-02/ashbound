using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates all 4 unified Meat species (Poultry, Fish, Beef, Game) across all 4 states
/// (Raw, Cooked, Dried, Corrupted) plus Campfire Cooking & Purification recipes, and syncs registry.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase2MeatSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string RecipesDir = "Assets/ScriptableObjects/Recipes";

    static AshboundPhase2MeatSetup()
    {
        EditorApplication.delayCall += EnsureMeatAssetsExist;
    }

    private static void EnsureMeatAssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/raw_poultry.asset") ||
            !File.Exists($"{ItemsDir}/raw_beef.asset") ||
            !File.Exists($"{ItemsDir}/raw_game.asset") ||
            !File.Exists($"{ItemsDir}/corrupted_fish.asset"))
        {
            SetupAllMeatAssets(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 2.2 (4-Meat System & Recipes)")]
    public static void SetupStep22Menu()
    {
        SetupAllMeatAssets(silent: false);
    }

    public static void SetupAllMeatAssets(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(RecipesDir);

        GameObject chickenDrop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/ChickenMeat_Drop.prefab");
        GameObject fishDrop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Fish_Drop_Prefab.prefab");
        GameObject driedMeatDrop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/DriedMeat_Drop_Prefab.prefab");
        GameObject driedFishDrop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/DriedFish_Drop_Prefab.prefab");

        // 1. POULTRY (Chickens, Birds, Penguins)
        ItemData rawPoultry = UpsertMeat("raw_poultry", "Raw Poultry", "Raw bird meat. Must be cooked or dried before eating.", MeatSpecies.Poultry, MeatState.Raw, false, 0f, 0f, chickenDrop);
        ItemData cookedPoultry = UpsertMeat("cooked_poultry", "Cooked Poultry", "Roasted poultry. Restores hunger and health.", MeatSpecies.Poultry, MeatState.Cooked, true, 35f, 18f, chickenDrop);
        UpsertMeat("dried_poultry", "Dried Poultry Jerky", "Sun-cured poultry jerky. Safe to eat even without fire.", MeatSpecies.Poultry, MeatState.Dried, true, 48f, 30f, driedMeatDrop);
        ItemData corruptedPoultry = UpsertMeat("corrupted_poultry", "Corrupted Poultry", "Cursed night poultry. Purify at Purification Station before cooking or drying.", MeatSpecies.Poultry, MeatState.Corrupted, false, 0f, 0f, chickenDrop);

        // 2. FISH (Only raw-edible meat!)
        ItemData rawFish = UpsertMeat("raw_fish", "Raw Fish", "Fresh fish. Can be eaten raw for minor nourishment, or cooked/dried for more.", MeatSpecies.Fish, MeatState.Raw, true, 12f, 4f, fishDrop);
        ItemData cookedFish = UpsertMeat("cooked_fish", "Cooked Fish", "Grilled fish fillet. Restores solid hunger and health.", MeatSpecies.Fish, MeatState.Cooked, true, 32f, 16f, fishDrop);
        UpsertMeat("dried_fish", "Dried Fish", "Sun-cured fish. Long-lasting and safe to eat in the dark.", MeatSpecies.Fish, MeatState.Dried, true, 45f, 28f, driedFishDrop);
        ItemData corruptedFish = UpsertMeat("corrupted_fish", "Corrupted Fish", "Cursed night fish. Purify at Purification Station before eating or drying.", MeatSpecies.Fish, MeatState.Corrupted, false, 0f, 0f, fishDrop);

        // 3. BEEF (Cows, Camels)
        ItemData rawBeef = UpsertMeat("raw_beef", "Raw Beef", "Heavy cut of raw herd meat. Must be cooked or dried.", MeatSpecies.Beef, MeatState.Raw, false, 0f, 0f, chickenDrop);
        ItemData cookedBeef = UpsertMeat("cooked_beef", "Cooked Steak", "Hearty flame-seared steak. Great hunger and health recovery.", MeatSpecies.Beef, MeatState.Cooked, true, 48f, 26f, chickenDrop);
        UpsertMeat("dried_beef", "Dried Beef Jerky", "Dense cured beef jerky. Portable survival ration.", MeatSpecies.Beef, MeatState.Dried, true, 55f, 36f, driedMeatDrop);
        ItemData corruptedBeef = UpsertMeat("corrupted_beef", "Corrupted Beef", "Cursed night beef. Purify at Purification Station first.", MeatSpecies.Beef, MeatState.Corrupted, false, 0f, 0f, chickenDrop);

        // 4. GAME (Pigs/Boars, Sheep, Bears)
        ItemData rawGame = UpsertMeat("raw_game", "Raw Game Meat", "Wild game meat from pigs, sheep, or bears. Cook or dry before eating.", MeatSpecies.Game, MeatState.Raw, false, 0f, 0f, chickenDrop);
        ItemData cookedGame = UpsertMeat("cooked_game", "Cooked Game Roast", "Savory wild roast. Restores high hunger and health.", MeatSpecies.Game, MeatState.Cooked, true, 42f, 22f, chickenDrop);
        UpsertMeat("dried_game", "Dried Game Jerky", "Sun-cured wild jerky. Safe to eat anytime.", MeatSpecies.Game, MeatState.Dried, true, 50f, 32f, driedMeatDrop);
        ItemData corruptedGame = UpsertMeat("corrupted_game", "Corrupted Game Meat", "Cursed night meat. Purify at Purification Station first.", MeatSpecies.Game, MeatState.Corrupted, false, 0f, 0f, chickenDrop);

        // Tag legacy assets cleanly so existing recipes/scenes keep working
        TagLegacy("clean_meat", MeatSpecies.Poultry, MeatState.Raw, false, 0f, 0f);
        TagLegacy("cooked_meat", MeatSpecies.Game, MeatState.Cooked, true, 40f, 20f);
        TagLegacy("dried_meat", MeatSpecies.Game, MeatState.Dried, true, 50f, 35f);
        TagLegacy("corrupted_meat", MeatSpecies.Game, MeatState.Corrupted, false, 0f, 0f);

        // Cooking & Purification Recipes
        UpsertSingleIngredientRecipe("recipe_cooked_poultry", "Cook Poultry", CraftingStationType.Campfire, rawPoultry, cookedPoultry, requiresFire: true);
        UpsertSingleIngredientRecipe("recipe_cooked_fish", "Cook Fish", CraftingStationType.Campfire, rawFish, cookedFish, requiresFire: true);
        UpsertSingleIngredientRecipe("recipe_cooked_beef", "Cook Beef Steak", CraftingStationType.Campfire, rawBeef, cookedBeef, requiresFire: true);
        UpsertSingleIngredientRecipe("recipe_cooked_game", "Cook Game Roast", CraftingStationType.Campfire, rawGame, cookedGame, requiresFire: true);

        UpsertSingleIngredientRecipe("recipe_purify_poultry", "Purify Poultry", CraftingStationType.PurificationStation, corruptedPoultry, rawPoultry, requiresFire: false);
        UpsertSingleIngredientRecipe("recipe_purify_fish", "Purify Fish", CraftingStationType.PurificationStation, corruptedFish, rawFish, requiresFire: false);
        UpsertSingleIngredientRecipe("recipe_purify_beef", "Purify Beef", CraftingStationType.PurificationStation, corruptedBeef, rawBeef, requiresFire: false);
        UpsertSingleIngredientRecipe("recipe_purify_game", "Purify Game Meat", CraftingStationType.PurificationStation, corruptedGame, rawGame, requiresFire: false);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase2MeatSetup] 4-Meat System (16 items + 8 recipes) synced!");
        }
    }

    private static ItemData UpsertMeat(
        string assetName, string displayName, string desc,
        MeatSpecies species, MeatState state,
        bool edible, float hunger, float health, GameObject dropPrefab)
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
        item.maxStackSize = 20;
        item.isConsumable = edible;
        item.hungerRestored = hunger;
        item.healthRestored = health;
        item.meatSpecies = species;
        item.meatState = state;
        if (item.worldDropPrefab == null && dropPrefab != null) item.worldDropPrefab = dropPrefab;

        EditorUtility.SetDirty(item);
        return item;
    }

    private static void TagLegacy(string assetName, MeatSpecies species, MeatState state, bool edible, float hunger, float health)
    {
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{assetName}.asset");
        if (item == null) return;
        item.meatSpecies = species;
        item.meatState = state;
        item.isConsumable = edible;
        item.hungerRestored = hunger;
        item.healthRestored = health;
        EditorUtility.SetDirty(item);
    }

    private static void UpsertSingleIngredientRecipe(string assetName, string recipeName, CraftingStationType station, ItemData input, ItemData output, bool requiresFire)
    {
        if (input == null || output == null) return;
        string path = $"{RecipesDir}/{assetName}.asset";
        CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(recipe, path);
        }

        recipe.recipeId = assetName;
        recipe.recipeName = recipeName;
        recipe.requiredStation = station;
        recipe.requiresActiveFire = requiresFire;
        recipe.resultItem = output;
        recipe.resultAmount = 1;
        recipe.ingredients = new System.Collections.Generic.List<LevelUpgradeCost>
        {
            new LevelUpgradeCost { item = input, amount = 1 }
        };
        EditorUtility.SetDirty(recipe);
    }
}
