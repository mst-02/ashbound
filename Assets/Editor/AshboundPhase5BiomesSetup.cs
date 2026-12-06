using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 5.2 Desert & Arctic items & recipes:
/// - Desert: coconut, cactus_fruit, sun_quartz, ship_core_2
/// - Arctic: glacial_ice, frost_iron, fur_cloak (+ recipe_fur_cloak)
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase5BiomesSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string RecipesDir = "Assets/ScriptableObjects/Recipes";

    static AshboundPhase5BiomesSetup()
    {
        EditorApplication.delayCall += EnsureStep52AssetsExist;
    }

    private static void EnsureStep52AssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/coconut.asset") ||
            !File.Exists($"{ItemsDir}/sun_quartz.asset") ||
            !File.Exists($"{ItemsDir}/frost_iron.asset") ||
            !File.Exists($"{ItemsDir}/fur_cloak.asset"))
        {
            SetupStep52(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 5.2 (Desert & Arctic Biome Items)")]
    public static void SetupStep52Menu()
    {
        SetupStep52(silent: false);
    }

    public static void SetupStep52(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(RecipesDir);

        // Desert Items
        UpsertItem("coconut", "Coconut", "Hard-shelled desert palm fruit. Restores +18 Hunger and +10 Health.",
            ItemCategory.Consumable, 10, isConsumable: true, hunger: 18f, health: 10f);
        UpsertItem("cactus_fruit", "Cactus Fruit", "Juicy spiky desert fruit. Restores +12 Hunger and +12 Health.",
            ItemCategory.Consumable, 15, isConsumable: true, hunger: 12f, health: 12f);
        UpsertItem("sun_quartz", "Sun-Quartz", "Radiant orange mineral mined from Desert Sandstone ridges.",
            ItemCategory.Resource, 50);
        UpsertItem("ship_core_2", "Solar Dynamo Ship Core #2", "Recovered solar engine core from the Desert Ridge. Needed to rebuild the Escape Ship.",
            ItemCategory.Material, 5);

        // Arctic Items & Fur Cloak Armor
        UpsertItem("glacial_ice", "Glacial Ice", "Dense permafrost ice shard harvested from Arctic glaciers.",
            ItemCategory.Resource, 50);
        UpsertItem("frost_iron", "Frost-Iron Ore", "Rare cold-forged blue iron ore mined on Arctic ridges.",
            ItemCategory.Resource, 50);

        ItemData furCloak = UpsertArmor("fur_cloak", "Arctic Fur Cloak",
            "Thick insulated Wool & Leather cloak (+22 Armor, drastically slows Arctic freezing).",
            EquipmentSlotType.Chest, 22f);

        ItemData wool = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wool.asset");
        ItemData leather = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/leather.asset");
        ItemData rope = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/rope.asset");

        if (wool != null && leather != null)
        {
            UpsertRecipe("recipe_fur_cloak", "Craft Arctic Fur Cloak", CraftingStationType.CraftingTable,
                furCloak, 1, (wool, 3), (leather, 3), (rope, 1));
        }

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase5BiomesSetup] Desert & Arctic items and Fur Cloak recipe synced!");
        }
    }

    private static ItemData UpsertItem(string id, string title, string desc, ItemCategory cat, int maxStack,
        bool isConsumable = false, float hunger = 0f, float health = 0f)
    {
        string path = $"{ItemsDir}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = id;
        item.itemName = title;
        item.description = desc;
        item.category = cat;
        item.maxStackSize = maxStack;
        item.isConsumable = isConsumable;
        item.hungerRestored = hunger;
        item.healthRestored = health;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static ItemData UpsertArmor(string id, string title, string desc, EquipmentSlotType slot, float defense)
    {
        string path = $"{ItemsDir}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = id;
        item.itemName = title;
        item.description = desc;
        item.category = ItemCategory.Armor;
        item.equipmentSlot = slot;
        item.armorDefense = defense;
        item.maxStackSize = 1;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void UpsertRecipe(string id, string title, CraftingStationType station, ItemData result, int resultAmount,
        params (ItemData item, int amount)[] reqs)
    {
        string path = $"{RecipesDir}/{id}.asset";
        CraftingRecipe r = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
        if (r == null)
        {
            r = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(r, path);
        }

        r.recipeId = id;
        r.recipeName = title;
        r.requiredStation = station;
        r.resultItem = result;
        r.resultAmount = resultAmount;
        r.requiresActiveFire = false;

        var list = new List<LevelUpgradeCost>();
        foreach (var pair in reqs)
        {
            if (pair.item != null && pair.amount > 0)
            {
                list.Add(new LevelUpgradeCost { item = pair.item, amount = pair.amount });
            }
        }
        r.ingredients = list;
        EditorUtility.SetDirty(r);
    }
}
