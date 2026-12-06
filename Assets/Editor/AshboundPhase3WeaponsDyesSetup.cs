using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 3.2 items & recipes:
/// - 4 Biome Flowers & 4 Dyes + Dye crafting recipes
/// - Feather, Wooden Bow, Wooden Arrow, Poison Arrow, Wooden Spear + recipes
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase3WeaponsDyesSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string RecipesDir = "Assets/ScriptableObjects/Recipes";

    static AshboundPhase3WeaponsDyesSetup()
    {
        EditorApplication.delayCall += EnsureStep32AssetsExist;
    }

    private static void EnsureStep32AssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/wooden_bow.asset") ||
            !File.Exists($"{ItemsDir}/wooden_arrow.asset") ||
            !File.Exists($"{ItemsDir}/dye_red.asset"))
        {
            SetupStep32(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 3.2 (Flowers, Dyes, Bow & Spear)")]
    public static void SetupStep32Menu()
    {
        SetupStep32(silent: false);
    }

    public static void SetupStep32(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(RecipesDir);

        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wood.asset");
        ItemData stick = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/stick.asset");
        ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/stone.asset");
        ItemData rope = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/rope.asset");

        // 1. Flowers & Dyes
        ItemData flRed = UpsertItem("flower_red", "Crimson Poppy", "Wild red woodland flower used to craft Red Dye.", ItemCategory.Resource, 50);
        ItemData flYellow = UpsertItem("flower_yellow", "Sun Daisy", "Bright yellow meadow flower used to craft Yellow Dye.", ItemCategory.Resource, 50);
        ItemData flGold = UpsertItem("flower_gold", "Desert Marigold", "Sun-baked desert blossom used to craft Gold Dye.", ItemCategory.Resource, 50);
        ItemData flBlue = UpsertItem("flower_blue", "Frost Lotus", "Rare arctic bloom used to craft Blue Dye.", ItemCategory.Resource, 50);

        ItemData dyeRed = UpsertItem("dye_red", "Red Dye", "Right-click aiming at structures/flags or in air to dye equipped Armor.", ItemCategory.Material, 20);
        ItemData dyeYellow = UpsertItem("dye_yellow", "Yellow Dye", "Right-click aiming at structures/flags or in air to dye equipped Armor.", ItemCategory.Material, 20);
        ItemData dyeGold = UpsertItem("dye_gold", "Gold Dye", "Right-click aiming at structures/flags or in air to dye equipped Armor.", ItemCategory.Material, 20);
        ItemData dyeBlue = UpsertItem("dye_blue", "Blue Dye", "Right-click aiming at structures/flags or in air to dye equipped Armor.", ItemCategory.Material, 20);

        UpsertRecipe("recipe_dye_red", "Craft Red Dye", CraftingStationType.CraftingTable, dyeRed, 1, (flRed, 2));
        UpsertRecipe("recipe_dye_yellow", "Craft Yellow Dye", CraftingStationType.CraftingTable, dyeYellow, 1, (flYellow, 2));
        UpsertRecipe("recipe_dye_gold", "Craft Gold Dye", CraftingStationType.CraftingTable, dyeGold, 1, (flGold, 2));
        UpsertRecipe("recipe_dye_blue", "Craft Blue Dye", CraftingStationType.CraftingTable, dyeBlue, 1, (flBlue, 2));

        // 2. Feathers, Bow, Arrows & Spear
        ItemData feather = UpsertItem("feather", "Feather", "Light plumage dropped by chickens and wild birds. Used to fletch Arrows.", ItemCategory.Resource, 99);

        ItemData bow = UpsertItem("wooden_bow", "Wooden Bow", "Ranged hunting bow. Fires Wooden or Venom Arrows with Left-Click.", ItemCategory.Weapon, 1);
        bow.equipmentSlot = EquipmentSlotType.MainHand;
        bow.toolAttackPower = 22f;
        EditorUtility.SetDirty(bow);

        ItemData arrow = UpsertItem("wooden_arrow", "Wooden Arrow", "Standard arrow ammo fired by the Wooden Bow.", ItemCategory.Weapon, 99);
        ItemData poisonArrow = UpsertItem("poison_arrow", "Venom Arrow", "Scorpion-venom tipped arrow dealing heavy poison damage.", ItemCategory.Weapon, 99);

        ItemData spear = UpsertItem("wooden_spear", "Wooden Spear", "Long-reach primitive spear for keeping predators at distance.", ItemCategory.Weapon, 1);
        spear.equipmentSlot = EquipmentSlotType.MainHand;
        spear.toolAttackPower = 18f;
        EditorUtility.SetDirty(spear);

        UpsertRecipe("recipe_wooden_bow", "Craft Wooden Bow", CraftingStationType.CraftingTable, bow, 1, (wood, 2), (rope, 2));
        UpsertRecipe("recipe_wooden_arrow", "Craft Arrows (x4)", CraftingStationType.CraftingTable, arrow, 4, (stick, 1), (stone, 1), (feather, 1));
        UpsertRecipe("recipe_wooden_spear", "Craft Wooden Spear", CraftingStationType.CraftingTable, spear, 1, (wood, 1), (stick, 1), (stone, 1), (rope, 1));

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase3WeaponsDyesSetup] Flowers, Dyes, Bow, Arrows, Spear & Feathers synced!");
        }
    }

    private static ItemData UpsertItem(string id, string displayName, string desc, ItemCategory cat, int maxStack)
    {
        string path = $"{ItemsDir}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = id;
        item.itemName = displayName;
        item.description = desc;
        item.category = cat;
        item.maxStackSize = maxStack;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void UpsertRecipe(string assetName, string recipeName, CraftingStationType station, ItemData result, int amount, params (ItemData item, int count)[] reqs)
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
        recipe.requiredStation = station;
        recipe.resultItem = result;
        recipe.resultAmount = amount;
        recipe.ingredients = list;
        EditorUtility.SetDirty(recipe);
    }
}
