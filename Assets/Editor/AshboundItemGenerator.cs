using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AshboundItemGenerator
{
    private const string ItemFolder = "Assets/ScriptableObjects/Items";
    private const string RecipeFolder = "Assets/ScriptableObjects/Recipes";

    [MenuItem("Tools/Ashbound/Ashbound Control Center", false, 0)]
    public static void OpenControlCenter()
    {
        AshboundSetupWindow.ShowWindow();
    }

    [MenuItem("Tools/Ashbound/Build In-Game Stylized HUD in Scene", false, 1)]
    public static void BuildStylizedHUDMenu()
    {
        AshboundHUDBuilder.BuildStylizedHUD();
    }

    [MenuItem("Tools/Ashbound/Generate GDD Item Assets", false, 10)]
    public static void GenerateDefaultItems()
    {
        if (!Directory.Exists(ItemFolder))
        {
            Directory.CreateDirectory(ItemFolder);
            AssetDatabase.Refresh();
        }

        // Fuel items from GDD Mind Map 4
        CreateItem("leaves", "Leaves", "Abundant plant foliage. Weak fuel source.", ItemCategory.Fuel, true, 2f);
        CreateItem("fiber", "Fiber", "Plant fiber. Emergency low-tier fuel.", ItemCategory.Fuel, true, 3f);
        CreateItem("stick", "Stick", "Small wooden sticks. Quick basic fuel.", ItemCategory.Fuel, true, 5f);
        CreateItem("wood", "Wood", "Sturdy log. Primary fuel source.", ItemCategory.Fuel, true, 15f);
        // dry_wood REMOVED — game uses only 'wood' now
        CreateItem("coal", "Coal", "Dense black combustible rock. Potent fuel.", ItemCategory.Fuel, true, 25f);
        CreateItem("oil_flask", "Oil Flask", "Flammable crude oil. Valuable high-tier fuel.", ItemCategory.Fuel, true, 30f);
        CreateItem("special_fuel", "Special Fuel", "Advanced alchemical condensed fuel.", ItemCategory.Fuel, true, 40f);

        // Crafting & Revival items from GDD Mind Map 3 & 5 & 7
        CreateItem("stone", "Stone", "Hard mineral gathered from rocks.", ItemCategory.Material, false, 0f);
        CreateItem("iron_ore", "Iron Ore", "Raw metallic ore found in mountain zones.", ItemCategory.Material, false, 0f);
        CreateItem("iron_ingot", "Iron Ingot", "Smelted refined iron metal.", ItemCategory.Material, false, 0f);
        CreateItem("rope", "Rope", "Braided strong cord from plant fiber.", ItemCategory.Material, false, 0f);
        CreateItem("crafting_table", "Worktable", "Essential crafting table required to assemble advanced tools, weapons, and armor.", ItemCategory.Building, true, 20f);
        CreateItem("campfire_item", "Campfire Kit", "Portable sacred campfire structure kit.", ItemCategory.Building, true, 30f);
        CreateItem("furnace_item", "Smelting Furnace", "High-heat stone furnace used to smelt ores into ingots.", ItemCategory.Building, false, 0f);
        CreateItem("purification_station_item", "Purification Station", "Purification rack used to cleanse corrupted monster meat.", ItemCategory.Building, false, 0f);
        CreateItem("storage_chest", "Storage Chest", "Wooden chest providing safe item storage.", ItemCategory.Building, true, 15f);
        CreateItem("wooden_barricade", "Wooden Barricade", "Defensive wooden spikes repelling nocturnal beasts.", ItemCategory.Building, true, 15f);

        // Equipment items (Weapons, Tools, Armor, OffHand)
        CreateEquipableItem("stone_axe", "Stone Axe", "Basic tool for chopping wood and cutting foes.", ItemCategory.Tool, EquipmentSlotType.MainHand, 15f, 0f);
        CreateEquipableItem("stone_pickaxe", "Stone Pickaxe", "Basic tool for mining stone and breaking cave barriers.", ItemCategory.Tool, EquipmentSlotType.MainHand, 12f, 0f);
        CreateEquipableItem("iron_axe", "Iron Axe", "Reinforced iron axe for swift logging and deadly strikes.", ItemCategory.Tool, EquipmentSlotType.MainHand, 28f, 0f);
        CreateEquipableItem("iron_pickaxe", "Iron Pickaxe", "Heavy iron pickaxe capable of piercing deep cave barriers.", ItemCategory.Tool, EquipmentSlotType.MainHand, 24f, 0f);
        CreateEquipableItem("iron_sword", "Iron Sword", "Forged melee weapon dealing formidable damage to nocturnal beasts.", ItemCategory.Weapon, EquipmentSlotType.MainHand, 38f, 0f);

        CreateEquipableItem("torch", "Torch", "Portable light source. Holds back darkness and illuminates caves.", ItemCategory.Tool, EquipmentSlotType.OffHand, 5f, 0f, isFuel: true, fuelValue: 10f);
        CreateEquipableItem("wooden_shield", "Wooden Shield", "Sturdy timber shield providing +10 damage resistance.", ItemCategory.Armor, EquipmentSlotType.OffHand, 0f, 10f);
        CreateEquipableItem("iron_shield", "Iron Shield", "Heavy riveted iron shield providing +25 damage resistance.", ItemCategory.Armor, EquipmentSlotType.OffHand, 0f, 25f);

        CreateEquipableItem("bone_helmet", "Bone Helmet", "Reinforced skull cap providing +8 damage resistance.", ItemCategory.Armor, EquipmentSlotType.Head, 0f, 8f);
        CreateEquipableItem("iron_helmet", "Iron Helmet", "Forged steel cap providing +18 damage resistance.", ItemCategory.Armor, EquipmentSlotType.Head, 0f, 18f);
        CreateEquipableItem("leather_chest", "Leather Armor", "Tough protective tunic providing +15 damage resistance.", ItemCategory.Armor, EquipmentSlotType.Chest, 0f, 15f);
        CreateEquipableItem("iron_chest", "Iron Plate Armor", "Heavy metallic breastplate providing +35 damage resistance.", ItemCategory.Armor, EquipmentSlotType.Chest, 0f, 35f);

        // Food & Consumables
        CreateConsumableItem("corrupted_meat", "Corrupted Meat", "Foul mutated flesh dropped by night beasts. Edible in desperate emergencies (-5 HP, +18 Hunger).", -5f, 18f);
        CreateConsumableItem("clean_meat", "Clean Meat", "Purified meat. Restores health and hunger.", 20f, 35f);
        CreateConsumableItem("cooked_meat", "Cooked Meat", "Savory cooked steak. Restores significant health and hunger.", 40f, 55f);
        CreateConsumableItem("herbal_bandage", "Herbal Bandage", "Medicinal plant wrap. Restores 35 health instantly.", 35f, 0f);

        CreateReviveStone("rare_stone", "Rare Revive Stone", "A supernatural resonant gemstone capable of reviving a fallen ally.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Ashbound] Successfully created all GDD ItemData assets in: " + ItemFolder);
    }

    [MenuItem("Tools/Ashbound/Generate GDD Crafting Recipes")]
    public static void GenerateDefaultRecipes()
    {
        GenerateDefaultItems();

        if (!Directory.Exists(RecipeFolder))
        {
            Directory.CreateDirectory(RecipeFolder);
            AssetDatabase.Refresh();
        }

        ItemData wood = LoadItem("wood");
        ItemData stick = LoadItem("stick");
        ItemData stone = LoadItem("stone");
        ItemData fiber = LoadItem("fiber");
        ItemData coal = LoadItem("coal");
        // dry_wood REMOVED — game uses only 'wood'
        ItemData ironOre = LoadItem("iron_ore");
        ItemData ironIngot = LoadItem("iron_ingot");
        ItemData oilFlask = LoadItem("oil_flask");
        ItemData specialFuel = LoadItem("special_fuel");
        ItemData rope = LoadItem("rope");
        ItemData craftingTable = LoadItem("crafting_table");
        ItemData campfireItem = LoadItem("campfire_item");
        ItemData furnaceItem = LoadItem("furnace_item");
        ItemData purificationStationItem = LoadItem("purification_station_item");
        ItemData storageChest = LoadItem("storage_chest");
        ItemData woodenBarricade = LoadItem("wooden_barricade");
        ItemData torch = LoadItem("torch");
        ItemData stoneAxe = LoadItem("stone_axe");
        ItemData stonePickaxe = LoadItem("stone_pickaxe");
        ItemData ironAxe = LoadItem("iron_axe");
        ItemData ironPickaxe = LoadItem("iron_pickaxe");
        ItemData ironSword = LoadItem("iron_sword");
        ItemData woodenShield = LoadItem("wooden_shield");
        ItemData ironShield = LoadItem("iron_shield");
        ItemData boneHelmet = LoadItem("bone_helmet");
        ItemData ironHelmet = LoadItem("iron_helmet");
        ItemData leatherChest = LoadItem("leather_chest");
        ItemData ironChest = LoadItem("iron_chest");
        ItemData corruptedMeat = LoadItem("corrupted_meat");
        ItemData cleanMeat = LoadItem("clean_meat");
        ItemData cookedMeat = LoadItem("cooked_meat");
        ItemData herbalBandage = LoadItem("herbal_bandage");

        // --- 1. HAND CRAFTING (Pocket Recipes - Available in Bag [I] Anywhere) ---
        // Sticks: 1 Wood -> 2 Sticks
        CreateRecipe("recipe_sticks", "Craft Sticks", CraftingStationType.HandCrafting, stick, 2, 0f,
            new LevelUpgradeCost { item = wood, amount = 1 });

        // Rope: 2 Fiber + 1 Wood -> 1 Rope
        CreateRecipe("recipe_rope", "Weave Rope", CraftingStationType.HandCrafting, rope, 1, 0f,
            new LevelUpgradeCost { item = fiber, amount = 2 },
            new LevelUpgradeCost { item = wood, amount = 1 });

        // Torch: 1 Wood + 1 Fiber -> 1 Torch
        CreateRecipe("recipe_torch", "Craft Torch", CraftingStationType.HandCrafting, torch, 1, 0f,
            new LevelUpgradeCost { item = wood, amount = 1 },
            new LevelUpgradeCost { item = fiber, amount = 1 });

        // Herbal Bandage: 2 Fiber -> 1 Bandage
        CreateRecipe("recipe_bandage", "Craft Bandage", CraftingStationType.HandCrafting, herbalBandage, 1, 0f,
            new LevelUpgradeCost { item = fiber, amount = 2 });

        // Worktable / Crafting Table: 4 Wood -> 1 Worktable
        CreateRecipe("recipe_crafting_table", "Build Worktable", CraftingStationType.HandCrafting, craftingTable, 1, 0f,
            new LevelUpgradeCost { item = wood, amount = 4 });

        // Campfire: 5 Wood + 3 Stone + 1 Fiber -> 1 Campfire Kit
        CreateRecipe("recipe_campfire", "Build Campfire Kit", CraftingStationType.HandCrafting, campfireItem, 1, 0f,
            new LevelUpgradeCost { item = wood, amount = 5 },
            new LevelUpgradeCost { item = stone, amount = 3 },
            new LevelUpgradeCost { item = fiber, amount = 1 });

        // --- 2. WORKTABLE / CRAFTING TABLE (Advanced Stations & Gear) ---
        // Axe (Single Unified Axe): 3 Wood + 2 Stone + 1 Rope -> 1 Axe
        CreateRecipe("recipe_stone_axe", "Craft Axe", CraftingStationType.CraftingTable, stoneAxe, 1, 1f,
            new LevelUpgradeCost { item = wood, amount = 3 },
            new LevelUpgradeCost { item = stone, amount = 2 },
            new LevelUpgradeCost { item = rope, amount = 1 });

        // Stone Pickaxe: 3 Wood + 3 Stone -> 1 Stone Pickaxe
        CreateRecipe("recipe_stone_pickaxe", "Craft Stone Pickaxe", CraftingStationType.CraftingTable, stonePickaxe, 1, 1f,
            new LevelUpgradeCost { item = wood, amount = 3 },
            new LevelUpgradeCost { item = stone, amount = 3 });

        // Wooden Shield: 4 Wood + 1 Rope -> 1 Wooden Shield
        CreateRecipe("recipe_wooden_shield", "Craft Wooden Shield", CraftingStationType.CraftingTable, woodenShield, 1, 1f,
            new LevelUpgradeCost { item = wood, amount = 4 },
            new LevelUpgradeCost { item = rope, amount = 1 });

        // Bone Helmet: 4 Stone + 1 Rope -> 1 Bone Helmet
        CreateRecipe("recipe_bone_helmet", "Craft Bone Helmet", CraftingStationType.CraftingTable, boneHelmet, 1, 1f,
            new LevelUpgradeCost { item = stone, amount = 4 },
            new LevelUpgradeCost { item = rope, amount = 1 });

        // Leather Chest: 2 Clean Meat + 2 Rope -> 1 Leather Armor
        CreateRecipe("recipe_leather_chest", "Craft Leather Armor", CraftingStationType.CraftingTable, leatherChest, 1, 1.5f,
            new LevelUpgradeCost { item = cleanMeat, amount = 2 },
            new LevelUpgradeCost { item = rope, amount = 2 });

        // Storage Chest: 6 Wood + 2 Rope -> 1 Storage Chest
        CreateRecipe("recipe_storage_chest", "Build Storage Chest", CraftingStationType.CraftingTable, storageChest, 1, 1f,
            new LevelUpgradeCost { item = wood, amount = 6 },
            new LevelUpgradeCost { item = rope, amount = 2 });

        // Wooden Barricade: 4 Wood + 2 Sticks -> 1 Wooden Barricade
        CreateRecipe("recipe_wooden_barricade", "Build Barricade", CraftingStationType.CraftingTable, woodenBarricade, 1, 1f,
            new LevelUpgradeCost { item = wood, amount = 4 },
            new LevelUpgradeCost { item = stick, amount = 2 });

        // Dry Wood recipe REMOVED — game uses only 'wood' now

        // Smelting Furnace: 8 Stone + 4 Wood -> 1 Smelting Furnace
        CreateRecipe("recipe_furnace", "Build Smelting Furnace", CraftingStationType.CraftingTable, furnaceItem, 1, 2f,
            new LevelUpgradeCost { item = stone, amount = 8 },
            new LevelUpgradeCost { item = wood, amount = 4 });

        // Purification Station: 6 Stone + 4 Wood + 2 Iron Ingot -> 1 Purification Station
        CreateRecipe("recipe_purification_station", "Build Purification Rack", CraftingStationType.CraftingTable, purificationStationItem, 1, 2f,
            new LevelUpgradeCost { item = stone, amount = 6 },
            new LevelUpgradeCost { item = wood, amount = 4 },
            new LevelUpgradeCost { item = ironIngot, amount = 2 });

        // Iron Axe disabled: only ONE unified Axe is used across the game
        // CreateRecipe("recipe_iron_axe", "Forge Iron Axe", CraftingStationType.CraftingTable, ironAxe, 1, 2f,
        //     new LevelUpgradeCost { item = wood, amount = 3 },
        //     new LevelUpgradeCost { item = ironIngot, amount = 2 });

        // Iron Pickaxe: 3 Wood + 3 Iron Ingot -> 1 Iron Pickaxe
        CreateRecipe("recipe_iron_pickaxe", "Forge Iron Pickaxe", CraftingStationType.CraftingTable, ironPickaxe, 1, 2f,
            new LevelUpgradeCost { item = wood, amount = 3 },
            new LevelUpgradeCost { item = ironIngot, amount = 3 });

        // Iron Sword: 2 Wood + 3 Iron Ingot -> 1 Iron Sword
        CreateRecipe("recipe_iron_sword", "Forge Iron Sword", CraftingStationType.CraftingTable, ironSword, 1, 2f,
            new LevelUpgradeCost { item = wood, amount = 2 },
            new LevelUpgradeCost { item = ironIngot, amount = 3 });

        // Iron Shield: 4 Wood + 3 Iron Ingot -> 1 Iron Shield
        CreateRecipe("recipe_iron_shield", "Forge Iron Shield", CraftingStationType.CraftingTable, ironShield, 1, 2f,
            new LevelUpgradeCost { item = wood, amount = 4 },
            new LevelUpgradeCost { item = ironIngot, amount = 3 });

        // Iron Helmet: 4 Iron Ingot + 1 Rope -> 1 Iron Helmet
        CreateRecipe("recipe_iron_helmet", "Forge Iron Helmet", CraftingStationType.CraftingTable, ironHelmet, 1, 2f,
            new LevelUpgradeCost { item = ironIngot, amount = 4 },
            new LevelUpgradeCost { item = rope, amount = 1 });

        // Iron Plate Armor: 6 Iron Ingot + 2 Rope -> 1 Iron Chest Armor
        CreateRecipe("recipe_iron_chest", "Forge Iron Plate Armor", CraftingStationType.CraftingTable, ironChest, 1, 3f,
            new LevelUpgradeCost { item = ironIngot, amount = 6 },
            new LevelUpgradeCost { item = rope, amount = 2 });

        // --- 3. SMELTING FURNACE (High-Heat Smelting) ---
        // Iron Ingot: 2 Iron Ore + 1 Coal -> 1 Iron Ingot
        CreateRecipe("recipe_iron_ingot", "Smelt Iron Ingot", CraftingStationType.Furnace, ironIngot, 1, 3f,
            new LevelUpgradeCost { item = ironOre, amount = 2 },
            new LevelUpgradeCost { item = coal, amount = 1 });

        // Charcoal / Coal: 2 Wood -> 1 Coal
        CreateRecipe("recipe_charcoal", "Smelt Charcoal", CraftingStationType.Furnace, coal, 1, 2f,
            new LevelUpgradeCost { item = wood, amount = 2 });

        // --- 4. PURIFICATION STATION (Food & Meat Processing) ---
        // Clean Meat: 1 Corrupted Meat -> 1 Clean Meat
        CreateRecipe("recipe_clean_meat", "Purify Corrupted Meat", CraftingStationType.PurificationStation, cleanMeat, 1, 2f,
            new LevelUpgradeCost { item = corruptedMeat, amount = 1 });

        // Cooked Meat: 1 Clean Meat + 1 Wood -> 1 Cooked Meat
        CreateRecipe("recipe_cooked_meat", "Cook Savory Steak", CraftingStationType.PurificationStation, cookedMeat, 1, 1.5f,
            new LevelUpgradeCost { item = cleanMeat, amount = 1 },
            new LevelUpgradeCost { item = wood, amount = 1 });

        // --- 5. FUEL PROCESSOR (Advanced Alchemical Fuels) ---
        // Special Fuel: 2 Oil Flask + 2 Coal + 1 Dry Wood -> 1 Special Fuel
        CreateRecipe("recipe_special_fuel", "Synthesize Special Fuel", CraftingStationType.FuelProcessor, specialFuel, 1, 3f,
            new LevelUpgradeCost { item = oilFlask, amount = 2 },
            new LevelUpgradeCost { item = coal, amount = 2 },
            new LevelUpgradeCost { item = wood, amount = 1 });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Ashbound] Successfully created all GDD Crafting Recipes in: " + RecipeFolder);

        // Sync with CraftingManager if in scene
        CraftingManager manager = Object.FindAnyObjectByType<CraftingManager>();
        if (manager != null)
        {
            manager.allRecipes.Clear();
            string[] recipeGuids = AssetDatabase.FindAssets("t:CraftingRecipe", new[] { RecipeFolder });
            foreach (string guid in recipeGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                CraftingRecipe r = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(path);
                if (r != null) manager.allRecipes.Add(r);
            }
            EditorUtility.SetDirty(manager);
            Debug.Log($"[Ashbound] Synced {manager.allRecipes.Count} recipes to CraftingManager in scene!");
        }
    }

    [MenuItem("Tools/Ashbound/Setup Campfire Upgrades in Scene")]
    public static void ConfigureCampfireLevels()
    {
        Campfire campfire = Object.FindAnyObjectByType<Campfire>();
        if (campfire == null)
        {
            Debug.LogWarning("[Ashbound] No Campfire found in the current scene to configure.");
            return;
        }

        ItemData wood = LoadItem("wood");
        ItemData stone = LoadItem("stone");
        ItemData coal = LoadItem("coal");
        // dry_wood removed — using wood instead
        ItemData ironOre = LoadItem("iron_ore");
        ItemData oilFlask = LoadItem("oil_flask");

        if (wood == null)
        {
            GenerateDefaultItems();
            wood = LoadItem("wood");
            stone = LoadItem("stone");
            coal = LoadItem("coal");
            // dry_wood removed
            ironOre = LoadItem("iron_ore");
            oilFlask = LoadItem("oil_flask");
        }

        Undo.RecordObject(campfire, "Configure Campfire Upgrades");

        campfire.levelConfigs = new List<CampfireLevelConfig>
        {
            new()
            {
                level = 1,
                maxFuel = 100f,
                burnRatePerMinute = 12f,
                protectionRadius = 20f,
                upgradeCosts = new List<LevelUpgradeCost>
                {
                    new() { item = wood, amount = 5 },
                    new() { item = stone, amount = 5 }
                }
            },
            new()
            {
                level = 2,
                maxFuel = 120f,
                burnRatePerMinute = 10f,
                protectionRadius = 22f,
                upgradeCosts = new List<LevelUpgradeCost>
                {
                    new() { item = wood, amount = 10 },
                    new() { item = coal, amount = 5 }
                }
            },
            new()
            {
                level = 3,
                maxFuel = 150f,
                burnRatePerMinute = 8f,
                protectionRadius = 26f,
                upgradeCosts = new List<LevelUpgradeCost>
                {
                    new() { item = wood, amount = 10 },
                    new() { item = ironOre, amount = 5 },
                    new() { item = oilFlask, amount = 2 }
                }
            },
            new()
            {
                level = 4,
                maxFuel = 180f,
                burnRatePerMinute = 6f,
                protectionRadius = 30f,
                upgradeCosts = new List<LevelUpgradeCost>()
            }
        };

        EditorUtility.SetDirty(campfire);
        Debug.Log("[Ashbound] Successfully configured Campfire Levels (1-4) with exact GDD costs!");
    }

    private static ItemData LoadItem(string id)
    {
        return AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemFolder}/{id}.asset");
    }

    private static void CreateItem(string id, string displayName, string desc, ItemCategory cat, bool isFuel, float fuelVal)
    {
        string assetPath = $"{ItemFolder}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);

        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = id;
        item.itemName = displayName;
        item.description = desc;
        item.category = cat;
        item.isFuel = isFuel;
        item.fuelValue = fuelVal;

        EditorUtility.SetDirty(item);
    }

    private static void CreateConsumableItem(string id, string displayName, string desc, float hp, float hunger)
    {
        string assetPath = $"{ItemFolder}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);

        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = id;
        item.itemName = displayName;
        item.description = desc;
        item.category = ItemCategory.Consumable;
        item.isFuel = false;
        item.isConsumable = true;
        item.healthRestored = hp;
        item.hungerRestored = hunger;

        EditorUtility.SetDirty(item);
    }

    private static void CreateReviveStone(string id, string displayName, string desc)
    {
        string assetPath = $"{ItemFolder}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);

        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = id;
        item.itemName = displayName;
        item.description = desc;
        item.category = ItemCategory.Special;
        item.isFuel = false;
        item.isReviveStone = true;

        EditorUtility.SetDirty(item);
    }

    private static void CreateEquipableItem(string id, string displayName, string desc, ItemCategory cat, EquipmentSlotType slot, float attackPower, float defense, bool isFuel = false, float fuelValue = 0f)
    {
        string assetPath = $"{ItemFolder}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);

        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, assetPath);
        }

        item.itemId = id;
        item.itemName = displayName;
        item.description = desc;
        item.category = cat;
        item.equipmentSlot = slot;
        item.toolAttackPower = attackPower;
        item.armorDefense = defense;
        item.isFuel = isFuel;
        item.fuelValue = fuelValue;

        EditorUtility.SetDirty(item);
    }

    private static void CreateRecipe(string id, string displayName, CraftingStationType station, ItemData result, int resultCount, float duration, params LevelUpgradeCost[] ingredients)
    {
        string assetPath = $"{RecipeFolder}/{id}.asset";
        CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(assetPath);

        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(recipe, assetPath);
        }

        recipe.recipeId = id;
        recipe.recipeName = displayName;
        recipe.requiredStation = station;
        recipe.resultItem = result;
        recipe.resultAmount = resultCount;
        recipe.craftDuration = duration;
        recipe.ingredients = new List<LevelUpgradeCost>(ingredients);

        EditorUtility.SetDirty(recipe);
    }

    [MenuItem("Tools/Ashbound/Configure Scene Monsters Loot")]
    public static void ConfigureMonsterLoot()
    {
        GenerateDefaultItems();
        ItemData corrupted = LoadItem("corrupted_meat");
        ItemData clean = LoadItem("clean_meat");

        MonsterAI[] monsters = Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Include);
        foreach (MonsterAI m in monsters)
        {
            Undo.RecordObject(m, "Configure Monster Loot");
            if (m.mutatedLootDrops == null || m.mutatedLootDrops.Count == 0)
            {
                m.mutatedLootDrops = new List<LevelUpgradeCost>
                {
                    new() { item = corrupted, amount = 1 }
                };
            }

            if (m.normalLootDrops == null || m.normalLootDrops.Count == 0)
            {
                m.normalLootDrops = new List<LevelUpgradeCost>
                {
                    new() { item = clean, amount = 1 }
                };
            }
            EditorUtility.SetDirty(m);
        }
        Debug.Log($"[Ashbound] Configured default loot drops for {monsters.Length} monsters in scene!");
    }

    [MenuItem("Tools/Ashbound/Spawn Starter Axe & Resources in Scene", false, 15)]
    public static void SpawnStarterResourcesAndAxe()
    {
        Campfire campfire = Object.FindAnyObjectByType<Campfire>();
        Vector3 center = campfire != null ? campfire.transform.position : Vector3.zero;

        GameObject oldRoot = GameObject.Find("Starter_Resources");
        if (oldRoot != null) Undo.DestroyObjectImmediate(oldRoot);

        GameObject root = new GameObject("Starter_Resources");
        Undo.RegisterCreatedObjectUndo(root, "Spawn Starter Resources");

        ItemData stoneAxe = LoadItem("stone_axe");
        ItemData wood = LoadItem("wood");
        ItemData stone = LoadItem("stone");
        ItemData stick = LoadItem("stick");
        ItemData leaves = LoadItem("leaves");
        // dry_wood removed
        ItemData coal = LoadItem("coal");
        ItemData ironOre = LoadItem("iron_ore");

        // 1. Starter Stone Axe Pickup (Placed right in front of the campfire)
        if (stoneAxe != null)
        {
            GameObject axeObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            axeObj.name = "Pickup_Starter_Stone_Axe";
            axeObj.transform.SetParent(root.transform);
            axeObj.transform.position = center + new Vector3(1.4f, 0.25f, 0.8f);
            axeObj.transform.localScale = new Vector3(0.2f, 0.6f, 0.2f);

            Collider col = axeObj.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            WorldPickup pickup = axeObj.AddComponent<WorldPickup>();
            pickup.itemData = stoneAxe;
            pickup.amount = 1;
        }

        // 2. Three varieties of trees nearby
        CreateTreeObject(root.transform, "Tree_Oak", TreeKind.Oak, center + new Vector3(4.5f, 0f, 3.5f), 
            wood, stick, null, 3, 2, 0);

        CreateTreeObject(root.transform, "Tree_Pine", TreeKind.Pine, center + new Vector3(6f, 0f, -3f), 
            wood, stick, leaves, 4, 2, 1);

        CreateTreeObject(root.transform, "Tree_Birch", TreeKind.Birch, center + new Vector3(-4.5f, 0f, 4f), 
            wood, stick, wood, 2, 1, 1);

        // 3. Two Stone Boulders
        CreateRockObject(root.transform, "Rock_CoalVein", center + new Vector3(-4f, 0f, -3.5f), stone, coal, 3, 1);
        CreateRockObject(root.transform, "Rock_IronVein", center + new Vector3(3.5f, 0f, -5.5f), stone, ironOre, 3, 1);

        // 4. Loose Wood and Stone Pickups (for immediate pocket crafting tests)
        if (wood != null)
        {
            CreatePickupObject(root.transform, "Pickup_Wood_Bundle", center + new Vector3(-1.2f, 0.2f, 1.2f), wood, 4);
        }
        if (stone != null)
        {
            CreatePickupObject(root.transform, "Pickup_Stone_Loose", center + new Vector3(-1.5f, 0.2f, -1.0f), stone, 3);
        }

        // 5. Water Hazard check
        WaterHazard water = Object.FindAnyObjectByType<WaterHazard>();
        if (water == null)
        {
            GameObject waterObj = GameObject.Find("Water") ?? GameObject.Find("Ocean") ?? GameObject.Find("Sea");
            if (waterObj == null)
            {
                waterObj = new GameObject("Ocean_Water_Zone");
                waterObj.transform.position = new Vector3(0f, 0f, 0f);
            }
            waterObj.AddComponent<WaterHazard>();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Ashbound] Successfully spawned Starter Stone Axe, 3 varieties of Trees, Rock nodes, and test resources!");
    }

    private static void CreateTreeObject(Transform parent, string name, TreeKind kind, Vector3 pos, ItemData wood, ItemData stick, ItemData bonus, int wAmt, int sAmt, int bAmt)
    {
        GameObject tree = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tree.name = name;
        tree.transform.SetParent(parent);
        tree.transform.position = pos + new Vector3(0f, 2.5f, 0f);
        tree.transform.localScale = new Vector3(0.8f, 2.5f, 0.8f);

        TreeGathering tg = tree.AddComponent<TreeGathering>();
        tg.treeKind = kind;
        tg.hitsToDestroy = 4;
        tg.woodItemData = wood;
        tg.woodAmount = wAmt;
        tg.stickItemData = stick;
        tg.stickAmount = sAmt;
        tg.bonusItemData = bonus;
        tg.bonusAmount = bAmt;
    }

    private static void CreateRockObject(Transform parent, string name, Vector3 pos, ItemData stone, ItemData bonus, int sAmt, int bAmt)
    {
        GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = name;
        rock.transform.SetParent(parent);
        rock.transform.position = pos + new Vector3(0f, 0.8f, 0f);
        rock.transform.localScale = new Vector3(1.6f, 1.3f, 1.6f);

        StoneGathering sg = rock.AddComponent<StoneGathering>();
        sg.hitsToDestroy = 4;
        sg.stoneItemData = stone;
        sg.stoneAmount = sAmt;
        sg.bonusItemData = bonus;
        sg.bonusAmount = bAmt;
        sg.bonusDropChance = 0.5f;
    }

    private static void CreatePickupObject(Transform parent, string name, Vector3 pos, ItemData item, int amt)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.position = pos;
        obj.transform.localScale = new Vector3(0.4f, 0.3f, 0.4f);

        Collider col = obj.GetComponent<Collider>();
        if (col != null) col.isTrigger = true;

        WorldPickup wp = obj.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = amt;
    }

    [MenuItem("Tools/Ashbound/Auto-Configure Island Map & Resources", false, 16)]
    public static void ConfigureIslandModelComponents()
    {
        ItemData wood = LoadItem("wood");
        ItemData stone = LoadItem("stone");
        ItemData stick = LoadItem("stick");
        // dry_wood removed
        ItemData leaves = LoadItem("leaves");

        int treesFound = 0;
        int rocksFound = 0;
        int watersFound = 0;

        MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            string n = r.gameObject.name.ToLower();

            if (n.Contains("tree") || n.Contains("pine") || n.Contains("birch") || n.Contains("oak") || n.Contains("palm"))
            {
                if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<CapsuleCollider>();
                TreeGathering tg = r.GetComponent<TreeGathering>() ?? r.gameObject.AddComponent<TreeGathering>();
                tg.woodItemData = wood;
                tg.stickItemData = stick;
                if (n.Contains("pine")) { tg.treeKind = TreeKind.Pine; tg.bonusItemData = leaves; tg.bonusAmount = 1; }
                else if (n.Contains("birch")) { tg.treeKind = TreeKind.Birch; tg.bonusItemData = wood; tg.bonusAmount = 1; }
                else { tg.treeKind = TreeKind.Oak; }
                treesFound++;
            }
            else if (n.Contains("rock") || n.Contains("stone") || n.Contains("boulder") || n.Contains("ore"))
            {
                if (r.GetComponent<Collider>() == null) r.gameObject.AddComponent<MeshCollider>();
                StoneGathering sg = r.GetComponent<StoneGathering>() ?? r.gameObject.AddComponent<StoneGathering>();
                sg.stoneItemData = stone;
                rocksFound++;
            }
            else if (n.Contains("water") || n.Contains("sea") || n.Contains("ocean"))
            {
                if (r.GetComponent<WaterHazard>() == null) r.gameObject.AddComponent<WaterHazard>();
                watersFound++;
            }
            else if (n.Contains("island") || n.Contains("ground") || n.Contains("terrain") || n.Contains("sand") || n.Contains("cliff"))
            {
                if (r.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.convex = false;
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog(
            "Island Auto-Configuration",
            $"Island configuration complete!\n\n" +
            $"• Trees configured: {treesFound}\n" +
            $"• Rocks configured: {rocksFound}\n" +
            $"• Water hazards configured: {watersFound}\n" +
            $"• Walkable MeshColliders assigned to terrain",
            "Great!");
    }
}

public class AshboundSetupWindow : EditorWindow
{
    private Vector2 scrollPos;

    [MenuItem("Tools/Ashbound/Ashbound Control Center Window", false, 0)]
    [MenuItem("Window/Ashbound Control Center", false, 0)]
    public static void ShowWindow()
    {
        AshboundSetupWindow window = GetWindow<AshboundSetupWindow>("Ashbound Control Center");
        window.minSize = new Vector2(480, 560);
        window.Show();
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        EditorGUILayout.Space(10);
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter
        };
        EditorGUILayout.LabelField("⚔️ ASHBOUND — SETUP & CONTROL CENTER ⚔️", titleStyle);
        EditorGUILayout.Space(5);

        EditorGUILayout.HelpBox(
            "This tool safely configures your Scene and builds the stylized In-Game HUD matching the GDD.\n" +
            "Old placeholder elements (fire, health, stamina, Image, inventory Panel) are cleanly DISABLED (hidden), NOT deleted, so none of your existing components or scripts are lost.",
            MessageType.Info);

        EditorGUILayout.Space(10);

        // --- SCENE DIAGNOSTICS ---
        EditorGUILayout.LabelField("🔍 Scene Status Diagnostics", EditorStyles.boldLabel);
        EditorGUILayout.BeginVertical("box");

        DrawStatusItem("Canvas", Object.FindAnyObjectByType<Canvas>() != null);
        DrawStatusItem("Managers / GameManager", GameObject.Find("Managers") != null);
        DrawStatusItem("UIManager", Object.FindAnyObjectByType<UIManager>() != null);
        DrawStatusItem("Player (PlayerStats)", Object.FindAnyObjectByType<PlayerStats>() != null);
        DrawStatusItem("Campfire", Object.FindAnyObjectByType<Campfire>() != null);
        DrawStatusItem("DayNightCycle", Object.FindAnyObjectByType<DayNightCycle>() != null);

        // Old placeholders check
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            string[] placeholders = { "fire", "health", "stamina", "Image", "inventory Panel" };
            int foundCount = 0;
            foreach (var p in placeholders)
            {
                if (canvas.transform.Find(p) != null) foundCount++;
            }

            if (foundCount > 0)
            {
                EditorGUILayout.HelpBox($"Found {foundCount} old placeholder UI element(s) in Canvas. Clicking 'Build HUD' will safely deactivate them and create the new stylized HUD.", MessageType.None);
            }
        }

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(15);

        // --- PRIMARY ACTIONS ---
        EditorGUILayout.LabelField("🎯 Automated Actions", EditorStyles.boldLabel);

        GUI.backgroundColor = new Color(0.2f, 0.75f, 0.35f);
        if (GUILayout.Button("🚀 1-CLICK COMPLETE SETUP (HUD + Campfire + Items)", GUILayout.Height(40)))
        {
            PerformFullSetup();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(8);

        GUI.backgroundColor = new Color(0.25f, 0.55f, 0.95f);
        if (GUILayout.Button("🎨 Build In-Game Stylized HUD", GUILayout.Height(34)))
        {
            AshboundHUDBuilder.BuildStylizedHUD();
            EditorUtility.DisplayDialog("Ashbound HUD", "Stylized HUD built successfully!\nOld placeholders have been cleanly disabled.", "OK");
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(5);

        if (GUILayout.Button("🔥 Configure Campfire Upgrades & Lights in Scene", GUILayout.Height(28)))
        {
            AshboundItemGenerator.ConfigureCampfireLevels();
            EditorUtility.DisplayDialog("Campfire Upgrades", "Campfire upgraded with 4 tiers and light linked!", "OK");
        }

        EditorGUILayout.Space(5);

        if (GUILayout.Button("📦 Generate GDD ScriptableObjects (Items & Recipes)", GUILayout.Height(28)))
        {
            AshboundItemGenerator.GenerateDefaultItems();
            AshboundItemGenerator.GenerateDefaultRecipes();
            EditorUtility.DisplayDialog("GDD Items & Recipes", "All GDD items and crafting recipes generated in Assets/ScriptableObjects!", "OK");
        }

        EditorGUILayout.Space(5);

        if (GUILayout.Button("👾 Configure Scene Monster Loot Drops", GUILayout.Height(28)))
        {
            AshboundItemGenerator.ConfigureMonsterLoot();
            EditorUtility.DisplayDialog("Monster Loot", "Monsters in scene configured with Corrupted/Clean meat loot drops!", "OK");
        }

        EditorGUILayout.Space(5);

        if (GUILayout.Button("🪓 Spawn Starter Stone Axe & Resources in Scene", GUILayout.Height(28)))
        {
            AshboundItemGenerator.SpawnStarterResourcesAndAxe();
            EditorUtility.DisplayDialog("Starter Resources", "Spawned Starter Stone Axe, 3 varieties of Trees, Rock nodes, and test pickups in scene!", "OK");
        }

        EditorGUILayout.Space(5);

        if (GUILayout.Button("🏝️ Auto-Configure Island Map & Resources (From Blender FBX)", GUILayout.Height(28)))
        {
            AshboundItemGenerator.ConfigureIslandModelComponents();
        }

        EditorGUILayout.Space(15);
        EditorGUILayout.EndScrollView();
    }

    private void DrawStatusItem(string label, bool isOk)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(label, GUILayout.Width(220));
        if (isOk)
        {
            GUI.color = Color.green;
            EditorGUILayout.LabelField("✓ Ready", EditorStyles.boldLabel);
        }
        else
        {
            GUI.color = new Color(1f, 0.6f, 0.2f);
            EditorGUILayout.LabelField("⚠️ Not Found in Scene", EditorStyles.boldLabel);
        }
        GUI.color = Color.white;
        EditorGUILayout.EndHorizontal();
    }

    private void PerformFullSetup()
    {
        AshboundItemGenerator.GenerateDefaultItems();
        AshboundItemGenerator.GenerateDefaultRecipes();
        AshboundItemGenerator.ConfigureCampfireLevels();
        AshboundItemGenerator.ConfigureMonsterLoot();
        AshboundHUDBuilder.BuildStylizedHUD();
        AshboundItemGenerator.SpawnStarterResourcesAndAxe();

        EditorUtility.DisplayDialog(
            "Ashbound Setup Complete",
            "Everything has been successfully configured!\n\n" +
            "• GDD Items & Recipes created\n" +
            "• Campfire Lv 1-4 upgrade costs configured\n" +
            "• Monster loot assigned\n" +
            "• Old placeholder UI elements cleanly disabled\n" +
            "• Stylized HUD built and linked to UIManager\n" +
            "• Starter Stone Axe & harvestable trees/rocks spawned\n\n" +
            "Don't forget to press Ctrl+S to save your scene!",
            "Great!");
    }
}
