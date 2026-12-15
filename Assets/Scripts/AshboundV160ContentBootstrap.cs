using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime content & progression pack for Ashbound v1.6.0:
/// - Iron Nails (unlocking Hammer upgrading, traps & Escape Ship hull riveting)
/// - Animal Bone & Fat economy (+ Bone/Sun/Sulfur Weapons, Frost-Iron Pickaxe & Obsidian Blade)
/// - 7 Farmable Seeds & Crops (Wheat, Carrot, Potato, Flax, Berry Sapling, Aloe, Frostroot)
/// - Fruits, Coconut & Cactus Thirst fixes, Milk recipes, Shore Crab meats & Cooked/Stew meals
/// - Farm Plot, Wicker Fish Trap & Bird Snare Net buildables + Ship Core #4 (Obsidian Reactor)
/// </summary>
public static class AshboundV160ContentBootstrap
{
    private static bool initialized = false;
    private static GameObject hiddenPrefabHolder;

    public static readonly List<BuildableData> ExtraBuildables = new List<BuildableData>();
    public static readonly List<ItemData> ExtraItems = new List<ItemData>();
    public static readonly List<CraftingRecipe> ExtraRecipes = new List<CraftingRecipe>();

    private enum DropVisualShape
    {
        NailsBundle,
        Bone,
        FatChunk,
        SeedPouch,
        GrainWheat,
        Carrot,
        Potato,
        AloeLeaf,
        FrostRoot,
        DatesCluster,
        FrostBerry,
        BreadLoaf,
        BowlMeal,
        TonicBottle,
        CrabShell,
        WeaponSpear,
        WeaponBlade,
        PurifyingKnife,
        Pickaxe,
        ArrowBundle,
        VolcanicCore
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapOnLoad()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        EnsureInitialized();
    }

    public static void EnsureInitialized()
    {
        if (AshboundAssetRegistry.Instance == null) return;
        AshboundV150ContentBootstrap.EnsureInitialized();
        if (initialized) return;
        initialized = true;

        if (hiddenPrefabHolder == null)
        {
            hiddenPrefabHolder = new GameObject("Ashbound_V160_RuntimePrefabs");
            Object.DontDestroyOnLoad(hiddenPrefabHolder);
            hiddenPrefabHolder.SetActive(false);
        }

        PatchExistingEdibles();
        RegisterStructuralAndCreatureMaterials();
        RegisterFruitsFoodsAndSeeds();
        RegisterGearAndBiomeWeapons();
        RegisterNewBuildables();

        AshboundAssetRegistry.Instance.BuildLookupCaches();
        if (CraftingManager.Instance != null)
        {
            for (int i = 0; i < ExtraRecipes.Count; i++)
            {
                var r = ExtraRecipes[i];
                if (r != null && !CraftingManager.Instance.allRecipes.Contains(r))
                    CraftingManager.Instance.allRecipes.Add(r);
            }
        }
    }

    private static void PatchExistingEdibles()
    {
        ItemData coconut = AshboundAssetRegistry.GetItem("coconut");
        if (coconut != null)
        {
            coconut.category = ItemCategory.Consumable;
            coconut.isConsumable = true;
            coconut.hungerRestored = Mathf.Max(coconut.hungerRestored, 18f);
            coconut.thirstRestored = Mathf.Max(coconut.thirstRestored, 30f);
            coconut.healthRestored = Mathf.Max(coconut.healthRestored, 10f);
            coconut.description = "Hard-shelled coastal & desert palm fruit. Press [RMB] to eat & drink (+18 Hunger, +30 Thirst, +10 HP).";
        }

        ItemData cactus = AshboundAssetRegistry.GetItem("cactus_fruit");
        if (cactus != null)
        {
            cactus.category = ItemCategory.Consumable;
            cactus.isConsumable = true;
            cactus.hungerRestored = Mathf.Max(cactus.hungerRestored, 14f);
            cactus.thirstRestored = Mathf.Max(cactus.thirstRestored, 26f);
            cactus.healthRestored = Mathf.Max(cactus.healthRestored, 12f);
            cactus.description = "Juicy spiky desert fruit. Restores +14 Hunger, +26 Thirst & +12 Health.";
        }

        ItemData milk = AshboundAssetRegistry.GetItem("fresh_milk");
        if (milk != null)
        {
            milk.category = ItemCategory.Consumable;
            milk.isConsumable = true;
            milk.hungerRestored = Mathf.Max(milk.hungerRestored, 15f);
            milk.thirstRestored = Mathf.Max(milk.thirstRestored, 25f);
            milk.healthRestored = Mathf.Max(milk.healthRestored, 10f);
            milk.description = "Fresh milk from island Cows. Drink [RMB] (+25 Thirst, +15 Hunger) or simmer into Berry Porridge.";
        }

        ItemData repairHammer = AshboundAssetRegistry.GetItem("repair_hammer");
        if (repairHammer != null)
        {
            repairHammer.description = "[LMB] Repair structures/traps cleanly | [RMB] Upgrade built Wood -> Stone -> Iron structures using Iron Nails!";
        }
    }

    private static void RegisterStructuralAndCreatureMaterials()
    {
        ItemData ironIngot = AshboundAssetRegistry.GetItem("iron_ingot") ?? AshboundAssetRegistry.GetItem("iron_ore");
        ItemData coal = AshboundAssetRegistry.GetItem("coal");
        ItemData fiber = AshboundAssetRegistry.GetItem("fiber");
        ItemData stick = AshboundAssetRegistry.GetItem("stick");
        ItemData leaves = AshboundAssetRegistry.GetItem("leaves");

        ItemData ironNails = EnsureItem("iron_nails", "Iron Nails",
            "Forged iron spikes used with a Repair Hammer to reinforce walls, build Fish Traps & rivet the Escape Ship.",
            ItemCategory.Material, 99, new Color(0.62f, 0.66f, 0.72f), DropVisualShape.NailsBundle);

        ItemData bone = EnsureItem("bone", "Animal Bone",
            "Sturdy wild beast bone. Crafts Bone Helms, Bone Spears, Bone Arrows & hearty Bone Broth.",
            ItemCategory.Material, 99, new Color(0.90f, 0.87f, 0.78f), DropVisualShape.Bone);

        ItemData animalFat = EnsureItem("animal_fat", "Animal Fat",
            "Rich tallow from boars, bears & predators. Render with Coal into Oil Flasks & Special Fuel.",
            ItemCategory.Resource, 99, new Color(0.94f, 0.86f, 0.60f), DropVisualShape.FatChunk);

        ItemData core4 = EnsureItem("ship_core_4", "Obsidian Thermal Core",
            "Volcanic magma-forged reactor core from Cave #4 (Obsidian Caldera). Required to melt Arctic pack ice for the Escape Ship!",
            ItemCategory.Special, 1, new Color(1.0f, 0.42f, 0.12f), DropVisualShape.VolcanicCore);
        if (core4 != null) core4.maxStackSize = 1;

        if (ironIngot != null && ironNails != null)
        {
            EnsureRecipe("recipe_iron_nails_hand", "Forge Iron Nails", ironNails, 8, CraftingStationType.HandCrafting, (ironIngot, 1));
            EnsureRecipe("recipe_iron_nails_furnace", "Smelt Iron Nails", ironNails, 12, CraftingStationType.Furnace, (ironIngot, 1));
        }

        ItemData oilFlask = AshboundAssetRegistry.GetItem("oil_flask");
        if (oilFlask != null && animalFat != null && coal != null)
        {
            EnsureRecipe("recipe_render_oil_fat", "Render Oil Flask", oilFlask, 2, CraftingStationType.Campfire, true, (animalFat, 2), (coal, 1));
            EnsureRecipe("recipe_fuel_render_oil", "Refine Animal Oil", oilFlask, 3, CraftingStationType.FuelProcessor, false, (animalFat, 2), (coal, 1));
        }

        ItemData armorHelmet = AshboundAssetRegistry.GetItem("bone_helmet");
        if (armorHelmet != null && bone != null)
        {
            EnsureRecipe("recipe_bone_helmet_from_bones", "Bone Helmet", armorHelmet, 1, CraftingStationType.HandCrafting,
                (bone, 4), (AshboundAssetRegistry.GetItem("leather") ?? stick, 1));
        }

        // Extra stick / hay quick recipes if missing
        ItemData wood = AshboundAssetRegistry.GetItem("wood");
        if (stick != null && wood != null && leaves != null)
            EnsureRecipe("recipe_kindling_from_leaves", "Emergency Fiber Bundle", fiber, 2, CraftingStationType.HandCrafting, (leaves, 3));
    }

    private static void RegisterFruitsFoodsAndSeeds()
    {
        ItemData coconut = AshboundAssetRegistry.GetItem("coconut");
        ItemData apple = AshboundAssetRegistry.GetItem("apple");
        ItemData berries = AshboundAssetRegistry.GetItem("wild_berries");
        ItemData wheat = AshboundAssetRegistry.GetItem("wheat");
        ItemData milk = AshboundAssetRegistry.GetItem("fresh_milk");
        ItemData fiber = AshboundAssetRegistry.GetItem("fiber");
        ItemData bone = AshboundAssetRegistry.GetItem("bone");
        ItemData rawGame = AshboundAssetRegistry.GetItem("raw_game");

        // 7 Crop Seeds
        EnsureItem("seed_wheat", "Wheat Seeds", "Plant in a tilled Farm Plot [E] to grow golden Wheat & Hay for livestock.", ItemCategory.Resource, 99, new Color(0.86f, 0.74f, 0.34f), DropVisualShape.SeedPouch);
        EnsureItem("seed_carrot", "Carrot Seeds", "Plant in a Farm Plot [E] to harvest crisp Wild Carrots.", ItemCategory.Resource, 99, new Color(0.92f, 0.50f, 0.16f), DropVisualShape.SeedPouch);
        EnsureItem("seed_potato", "Potato Sprout", "Plant in a Farm Plot [E] to grow hearty Island Potatoes.", ItemCategory.Resource, 99, new Color(0.70f, 0.56f, 0.34f), DropVisualShape.SeedPouch);
        EnsureItem("seed_flax", "Flax Seeds", "Plant along fertile plots [E] to harvest abundant Plant Fiber for Rope.", ItemCategory.Resource, 99, new Color(0.45f, 0.74f, 0.34f), DropVisualShape.SeedPouch);
        EnsureItem("seed_berry", "Berry Sapling", "Plant in a Farm Plot [E] for a regrowing Berry bush!", ItemCategory.Resource, 99, new Color(0.72f, 0.22f, 0.44f), DropVisualShape.SeedPouch);
        EnsureItem("seed_aloe", "Desert Aloe Seeds", "Drought-hardy medicinal succulent seeds found on Desert/Volcanic coasts.", ItemCategory.Resource, 99, new Color(0.32f, 0.78f, 0.46f), DropVisualShape.SeedPouch);
        EnsureItem("seed_frostroot", "Arctic Frostroot Seeds", "Cold-adapted root bulb found in the snowy Arctic highlands.", ItemCategory.Resource, 99, new Color(0.44f, 0.80f, 0.96f), DropVisualShape.SeedPouch);

        // New Crops, Fruits, Shellfish & Cooked Meals
        ItemData carrot = EnsureConsumable("carrot", "Wild Carrot", "Sweet crisp root. Restores +18 Hunger, +6 Thirst & +8 HP.", 99, new Color(0.94f, 0.48f, 0.14f), 18f, 6f, 8f, DropVisualShape.Carrot);
        ItemData potato = EnsureConsumable("potato", "Island Potato", "Earthy tuber. Bake on a Campfire or simmer into stews (+14 Hunger, +5 HP).", 99, new Color(0.74f, 0.58f, 0.38f), 14f, 0f, 5f, DropVisualShape.Potato);
        ItemData bakedPotato = EnsureConsumable("baked_potato", "Baked Potato", "Hot roasted potato with crispy skin (+38 Hunger, +18 HP).", 20, new Color(0.84f, 0.64f, 0.34f), 38f, 0f, 18f, DropVisualShape.Potato);
        ItemData bread = EnsureConsumable("island_bread", "Island Bread", "Hearty fire-baked wheat loaf (+45 Hunger, +18 HP).", 20, new Color(0.86f, 0.66f, 0.32f), 45f, 0f, 18f, DropVisualShape.BreadLoaf);

        ItemData aloe = EnsureConsumable("aloe_herb", "Medicinal Aloe", "Soothing succulent leaf. Eats raw (+10 Thirst, +14 HP) or crafts Aloe Tonic.", 99, new Color(0.34f, 0.78f, 0.44f), 6f, 10f, 14f, DropVisualShape.AloeLeaf);
        ItemData aloeTonic = EnsureConsumable("aloe_tonic", "Aloe Healing Tonic", "Potent herbal elixir (+45 HP, +35 Thirst, +12 Hunger).", 10, new Color(0.28f, 0.88f, 0.58f), 12f, 35f, 45f, DropVisualShape.TonicBottle);
        ItemData frostroot = EnsureConsumable("frostroot", "Arctic Frostroot", "Peppery frost-grown bulb (+20 Hunger, +10 HP).", 99, new Color(0.52f, 0.84f, 0.96f), 20f, 6f, 10f, DropVisualShape.FrostRoot);
        ItemData frostStew = EnsureConsumable("frost_stew", "Arctic Warming Chowder", "Steaming spiced stew built for the Arctic (+65 Hunger, +28 Thirst, +36 HP).", 10, new Color(0.95f, 0.64f, 0.32f), 65f, 28f, 36f, DropVisualShape.BowlMeal);

        ItemData dates = EnsureConsumable("palm_dates", "Desert Oasis Dates", "Sweet caramel palm dates (+20 Hunger, +10 Thirst, +12 HP).", 25, new Color(0.56f, 0.28f, 0.14f), 20f, 10f, 12f, DropVisualShape.DatesCluster);
        ItemData frostBerry = EnsureConsumable("frost_berry", "Arctic Frostberries", "Crisp glacial berries that cool thirst & boost stamina (+15 Hunger, +18 Thirst, +8 HP).", 25, new Color(0.42f, 0.76f, 0.98f), 15f, 18f, 8f, DropVisualShape.FrostBerry);

        ItemData roastCoconut = EnsureConsumable("roasted_coconut", "Roasted Coconut", "Fire-cracked sweet coconut meat (+34 Hunger, +22 Thirst, +18 HP).", 15, new Color(0.62f, 0.40f, 0.24f), 34f, 22f, 18f, DropVisualShape.BowlMeal);
        ItemData fruitSalad = EnsureConsumable("fruit_salad", "Tropical Fruit Bowl", "Crisp island Apple, Coconut & Berries (+50 Hunger, +40 Thirst, +32 HP).", 10, new Color(0.96f, 0.56f, 0.32f), 50f, 40f, 32f, DropVisualShape.BowlMeal);
        ItemData porridge = EnsureConsumable("creamy_porridge", "Creamy Berry Porridge", "Rich Fresh Milk, Wheat & Berry breakfast (+58 Hunger, +32 Thirst, +35 HP).", 10, new Color(0.94f, 0.88f, 0.76f), 58f, 32f, 35f, DropVisualShape.BowlMeal);

        ItemData rawCrab = EnsureItem("raw_crab", "Raw Shore Crab", "Fresh coastal crab. Cook over a Campfire or in a Cooking Pot.", ItemCategory.Resource, 20, new Color(0.86f, 0.32f, 0.20f), DropVisualShape.CrabShell);
        if (rawCrab != null) { rawCrab.meatSpecies = MeatSpecies.Fish; rawCrab.meatState = MeatState.Raw; }
        ItemData cookedCrab = EnsureConsumable("cooked_crab", "Roasted Shore Crab", "Sweet fire-grilled crab meat (+34 Hunger, +18 HP).", 20, new Color(0.94f, 0.44f, 0.22f), 34f, 4f, 18f, DropVisualShape.CrabShell);
        if (cookedCrab != null) { cookedCrab.meatSpecies = MeatSpecies.Fish; cookedCrab.meatState = MeatState.Cooked; }
        ItemData crabChowder = EnsureConsumable("crab_chowder", "Island Crab Chowder", "Thick coastal bisque with Potato & Crab (+68 Hunger, +34 Thirst, +38 HP).", 10, new Color(0.98f, 0.68f, 0.36f), 68f, 34f, 38f, DropVisualShape.BowlMeal);
        ItemData boneBroth = EnsureConsumable("bone_broth", "Hearty Bone Broth", "Slow-simmered bone, carrot & wild meat stock (+62 Hunger, +34 Thirst, +42 HP).", 10, new Color(0.82f, 0.54f, 0.28f), 62f, 34f, 42f, DropVisualShape.BowlMeal);

        // Cooking & Crafting Recipes
        if (wheat != null && bread != null)
            EnsureRecipe("recipe_island_bread", "Bake Island Bread", bread, 1, CraftingStationType.Campfire, true, (wheat, 3));
        if (potato != null && bakedPotato != null)
            EnsureRecipe("recipe_baked_potato", "Bake Potato", bakedPotato, 1, CraftingStationType.Campfire, true, (potato, 1));
        if (coconut != null && roastCoconut != null)
            EnsureRecipe("recipe_roasted_coconut", "Roast Coconut", roastCoconut, 1, CraftingStationType.Campfire, true, (coconut, 1));
        if (rawCrab != null && cookedCrab != null)
            EnsureRecipe("recipe_cooked_crab", "Grill Shore Crab", cookedCrab, 1, CraftingStationType.Campfire, true, (rawCrab, 1));

        if (fruitSalad != null && berries != null)
        {
            if (apple != null && coconut != null)
                EnsureRecipe("recipe_tropical_fruit_salad", "Tropical Fruit Bowl", fruitSalad, 1, CraftingStationType.HandCrafting, (apple, 1), (coconut, 1), (berries, 2));
            else if (apple != null)
                EnsureRecipe("recipe_apple_berry_salad", "Orchard Fruit Bowl", fruitSalad, 1, CraftingStationType.HandCrafting, (apple, 2), (berries, 2));
        }

        if (aloe != null && aloeTonic != null)
        {
            EnsureRecipe("recipe_aloe_tonic", "Brew Aloe Healing Tonic", aloeTonic, 1, CraftingStationType.HandCrafting, (aloe, 2), (berries ?? aloe, 1));
            ItemData bandage = AshboundAssetRegistry.GetItem("herbal_bandage");
            if (bandage != null && fiber != null)
                EnsureRecipe("recipe_aloe_bandage", "Aloe Field Bandage", bandage, 2, CraftingStationType.HandCrafting, (aloe, 1), (fiber, 2));
        }

        if (milk != null && wheat != null && berries != null && porridge != null)
            EnsureRecipe("recipe_creamy_porridge", "Simmer Berry Porridge", porridge, 1, CraftingStationType.CookingPot, true, (milk, 1), (wheat, 2), (berries, 2));

        if (frostroot != null && frostStew != null)
        {
            ItemData meatIng = rawGame ?? carrot ?? wheat;
            if (meatIng != null)
                EnsureRecipe("recipe_frost_stew", "Simmer Arctic Chowder", frostStew, 1, CraftingStationType.CookingPot, true, (frostroot, 2), (meatIng, 1));
        }

        if (rawCrab != null && crabChowder != null)
            EnsureRecipe("recipe_crab_chowder", "Simmer Crab Chowder", crabChowder, 1, CraftingStationType.CookingPot, true, (rawCrab, 2), (potato ?? berries ?? coconut, 1));

        if (bone != null && boneBroth != null)
            EnsureRecipe("recipe_bone_broth", "Simmer Bone Broth", boneBroth, 1, CraftingStationType.CookingPot, true, (bone, 2), (carrot ?? berries, 1), (rawGame ?? rawCrab, 1));
    }

    private static void RegisterGearAndBiomeWeapons()
    {
        ItemData stick = AshboundAssetRegistry.GetItem("stick");
        ItemData rope = AshboundAssetRegistry.GetItem("rope");
        ItemData wood = AshboundAssetRegistry.GetItem("wood");
        ItemData coal = AshboundAssetRegistry.GetItem("coal");
        ItemData bone = AshboundAssetRegistry.GetItem("bone");
        ItemData nails = AshboundAssetRegistry.GetItem("iron_nails");
        ItemData feather = AshboundAssetRegistry.GetItem("feather");
        ItemData sunQuartz = AshboundAssetRegistry.GetItem("sun_quartz");
        ItemData sulfur = AshboundAssetRegistry.GetItem("sulfur");
        ItemData frostIron = AshboundAssetRegistry.GetItem("frost_iron");
        ItemData rareCrystal = AshboundAssetRegistry.GetItem("rare_crystal");
        ItemData ironIngot = AshboundAssetRegistry.GetItem("iron_ingot") ?? AshboundAssetRegistry.GetItem("iron_ore");
        ItemData leather = AshboundAssetRegistry.GetItem("leather");
        ItemData woodenArrow = AshboundAssetRegistry.GetItem("wooden_arrow");

        ItemData boneSpear = EnsureItem("bone_spear", "Bone Hunter Spear",
            "Jagged beast-bone spear with longer hunting reach (+26 Attack).", ItemCategory.Weapon, 1,
            new Color(0.86f, 0.82f, 0.72f), DropVisualShape.WeaponSpear);
        if (boneSpear != null) { boneSpear.equipmentSlot = EquipmentSlotType.MainHand; boneSpear.toolAttackPower = 26f; }

        ItemData frostPick = EnsureItem("frost_pickaxe", "Frost-Iron Pickaxe",
            "Glacial alloy mining pickaxe — shatters cavern boulders & rare veins effortlessly (+28 Attack).", ItemCategory.Tool, 1,
            new Color(0.46f, 0.82f, 0.96f), DropVisualShape.Pickaxe);
        if (frostPick != null) { frostPick.equipmentSlot = EquipmentSlotType.MainHand; frostPick.toolAttackPower = 28f; }

        ItemData obsidianBlade = EnsureItem("obsidian_blade", "Caldera Obsidian Blade",
            "Forged from Rare Crystal, Iron & Sulfur — lethal volcanic edge (+46 Attack).", ItemCategory.Weapon, 1,
            new Color(0.92f, 0.34f, 0.16f), DropVisualShape.WeaponBlade);
        if (obsidianBlade != null) { obsidianBlade.equipmentSlot = EquipmentSlotType.MainHand; obsidianBlade.toolAttackPower = 46f; }

        ItemData purifyingKnife = EnsureItem("purifying_knife", "Purifying Butcher Knife",
            "Ash-blessed butcher cleaver. Press [RMB] to purify Corrupted Meat into clean Raw Meat, or carve mutated beasts cleanly (+22 Attack).",
            ItemCategory.Tool, 1, new Color(0.28f, 0.88f, 0.84f), DropVisualShape.PurifyingKnife);
        if (purifyingKnife != null) { purifyingKnife.equipmentSlot = EquipmentSlotType.MainHand; purifyingKnife.toolAttackPower = 22f; }

        ItemData sunArrow = EnsureItem("sun_arrow", "Sun-Quartz Flare Arrow",
            "Radiant desert-quartz tipped arrows that strike hard (+10 ranged impact).", ItemCategory.Material, 99,
            new Color(0.98f, 0.72f, 0.20f), DropVisualShape.ArrowBundle);

        ItemData fireArrow = EnsureItem("fire_arrow", "Sulfur Blazing Arrow",
            "Volatile sulfur-tipped arrows ignited at release for scorching cavern hits.", ItemCategory.Material, 99,
            new Color(0.96f, 0.36f, 0.14f), DropVisualShape.ArrowBundle);

        if (boneSpear != null && bone != null && stick != null && rope != null)
            EnsureRecipe("recipe_bone_spear", "Bone Hunter Spear", boneSpear, 1, CraftingStationType.CraftingTable, (bone, 2), (stick, 2), (rope, 1));

        if (frostPick != null && frostIron != null && wood != null && nails != null)
            EnsureRecipe("recipe_frost_pickaxe", "Frost-Iron Pickaxe", frostPick, 1, CraftingStationType.CraftingTable, (frostIron, 2), (wood, 2), (nails, 2));

        if (obsidianBlade != null && rareCrystal != null && ironIngot != null && sulfur != null)
            EnsureRecipe("recipe_obsidian_blade", "Caldera Obsidian Blade", obsidianBlade, 1, CraftingStationType.CraftingTable,
                (rareCrystal, 2), (ironIngot, 2), (sulfur, 2), (leather ?? rope, 1));

        ItemData stone = AshboundAssetRegistry.GetItem("stone");
        if (purifyingKnife != null && stick != null && (stone != null || ironIngot != null))
            EnsureRecipe("recipe_purifying_knife", "Purifying Butcher Knife", purifyingKnife, 1, CraftingStationType.HandCrafting,
                false, (stone ?? ironIngot, 2), (stick, 1), (coal ?? feather ?? stick, 1));

        if (sunArrow != null && stick != null && sunQuartz != null)
            EnsureRecipe("recipe_sun_arrow", "Sun-Quartz Arrows (x6)", sunArrow, 6, CraftingStationType.CraftingTable,
                (stick, 2), (sunQuartz, 1), (feather ?? stick, 1));

        if (fireArrow != null && woodenArrow != null && sulfur != null && coal != null)
            EnsureRecipe("recipe_fire_arrow", "Sulfur Fire Arrows (x6)", fireArrow, 6, CraftingStationType.CraftingTable,
                (woodenArrow, 2), (sulfur, 1), (coal, 1));
    }

    private static void RegisterNewBuildables()
    {
        ItemData wood = AshboundAssetRegistry.GetItem("wood");
        ItemData stone = AshboundAssetRegistry.GetItem("stone");
        ItemData stick = AshboundAssetRegistry.GetItem("stick");
        ItemData rope = AshboundAssetRegistry.GetItem("rope");
        ItemData fiber = AshboundAssetRegistry.GetItem("fiber");
        ItemData nails = AshboundAssetRegistry.GetItem("iron_nails");

        if (wood != null && stone != null)
        {
            EnsureNewBuildable("farm_plot", "Farmland Soil Plot",
                "Place on island soil. Till with a Shovel, plant Seeds [E] & water (or let Rain double growth!).",
                BuildableCategory.Utilities, BuildFarmPlotPrefab(),
                alignToSlope: true, clearance: 0.03f, new Color(0.42f, 0.30f, 0.16f),
                (wood, 4), (stone, 4));
        }

        if (stick != null && rope != null && nails != null)
        {
            EnsureNewBuildable("fish_trap", "Wicker Fish Trap",
                "Place in River or Ocean shallows. Automatically traps Fish & Shellfish every 45s ([E] Collect).",
                BuildableCategory.Traps, BuildFishTrapPrefab(),
                alignToSlope: false, clearance: 0.02f, new Color(0.32f, 0.62f, 0.72f),
                (stick, 4), (rope, 2), (nails, 2));
        }

        if (stick != null && fiber != null && nails != null)
        {
            EnsureNewBuildable("bird_trap", "Bird Snare Net",
                "Baited coastal/forest perch trap. Lures wild birds for Poultry & Feathers ([E] Collect).",
                BuildableCategory.Traps, BuildBirdTrapPrefab(),
                alignToSlope: true, clearance: 0.02f, new Color(0.76f, 0.56f, 0.34f),
                (stick, 4), (fiber, 2), (nails, 2));
        }
    }

    public static BuildableData FindExtraBuildable(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        for (int i = 0; i < ExtraBuildables.Count; i++)
        {
            var b = ExtraBuildables[i];
            if (b != null && (string.Equals(b.buildableId, key, System.StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(b.buildableName, key, System.StringComparison.OrdinalIgnoreCase)))
                return b;
        }
        return AshboundV150ContentBootstrap.FindExtraBuildable(key);
    }

    private static ItemData EnsureConsumable(string id, string name, string desc, int stack, Color tint,
        float hunger, float thirst, float health, DropVisualShape shape)
    {
        ItemData it = EnsureItem(id, name, desc, ItemCategory.Consumable, stack, tint, shape);
        if (it != null)
        {
            it.isConsumable = true;
            it.hungerRestored = hunger;
            it.thirstRestored = thirst;
            it.healthRestored = health;
        }
        return it;
    }

    private static ItemData EnsureItem(string id, string name, string desc, ItemCategory cat, int maxStack, Color iconTint, DropVisualShape shape)
    {
        ItemData existing = AshboundAssetRegistry.GetItem(id);
        if (existing != null) return existing;

        ItemData item = ScriptableObject.CreateInstance<ItemData>();
        item.name = id;
        item.itemId = id;
        item.itemName = name;
        item.description = desc;
        item.category = cat;
        item.maxStackSize = maxStack;
        item.icon = BuildSimpleTintSprite(iconTint, shape);
        item.worldDropPrefab = BuildWorldDropPrefab(id, iconTint, shape);

        AshboundAssetRegistry.Instance.items.Add(item);
        ExtraItems.Add(item);
        return item;
    }

    private static void EnsureRecipe(string recipeId, string recipeName, ItemData result, int amount, CraftingStationType station, params (ItemData item, int qty)[] ingredients)
    {
        EnsureRecipe(recipeId, recipeName, result, amount, station, station == CraftingStationType.Campfire || station == CraftingStationType.CookingPot, ingredients);
    }

    private static void EnsureRecipe(string recipeId, string recipeName, ItemData result, int amount, CraftingStationType station, bool requiresFire, params (ItemData item, int qty)[] ingredients)
    {
        if (result == null) return;
        foreach (var r in AshboundAssetRegistry.Instance.recipes)
        {
            if (r != null && string.Equals(r.recipeId, recipeId, System.StringComparison.OrdinalIgnoreCase))
                return;
        }

        CraftingRecipe recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
        recipe.name = recipeId;
        recipe.recipeId = recipeId;
        recipe.recipeName = recipeName;
        recipe.resultItem = result;
        recipe.resultAmount = amount;
        recipe.requiredStation = station;
        recipe.requiresActiveFire = requiresFire;
        recipe.ingredients = new List<LevelUpgradeCost>();
        foreach (var ing in ingredients)
        {
            if (ing.item != null)
                recipe.ingredients.Add(new LevelUpgradeCost { item = ing.item, amount = ing.qty });
        }

        AshboundAssetRegistry.Instance.recipes.Add(recipe);
        ExtraRecipes.Add(recipe);
    }

    private static void EnsureNewBuildable(string id, string name, string desc, BuildableCategory cat, GameObject prefab,
        bool alignToSlope, float clearance, Color iconTint, params (ItemData item, int qty)[] reqs)
    {
        for (int i = 0; i < ExtraBuildables.Count; i++)
            if (ExtraBuildables[i] != null && ExtraBuildables[i].buildableId == id) return;

        BuildableData bd = ScriptableObject.CreateInstance<BuildableData>();
        bd.name = id;
        bd.buildableId = id;
        bd.buildableName = name;
        bd.description = desc;
        bd.category = cat;
        bd.builtPrefab = prefab;
        bd.snapToGround = true;
        bd.placementRange = 8.5f;
        bd.alignToSlope = alignToSlope;
        bd.groundClearance = clearance;
        bd.icon = BuildSimpleTintSprite(iconTint, DropVisualShape.BowlMeal);

        var reqList = new List<ResourceRequirement>();
        foreach (var req in reqs)
        {
            if (req.item != null) reqList.Add(new ResourceRequirement { item = req.item, amount = req.qty });
        }
        bd.requirements = reqList.ToArray();
        ExtraBuildables.Add(bd);
    }

    private static GameObject BuildFarmPlotPrefab()
    {
        GameObject root = new GameObject("Buildable_farm_plot_Runtime");
        root.transform.SetParent(hiddenPrefabHolder.transform, false);

        Material timberMat = MakeMat(new Color(0.42f, 0.27f, 0.14f), 0.04f, 0.12f);
        Material soilMat = MakeMat(new Color(0.28f, 0.18f, 0.11f), 0.02f, 0.06f);
        Material ridgeMat = MakeMat(new Color(0.22f, 0.14f, 0.08f), 0.02f, 0.04f);

        AddPart(root.transform, PrimitiveType.Cube, "SoilBed", new Vector3(0f, 0.08f, 0f), new Vector3(2.28f, 0.16f, 2.28f), soilMat);
        AddPart(root.transform, PrimitiveType.Cube, "FrameN", new Vector3(0f, 0.14f, 1.18f), new Vector3(2.48f, 0.26f, 0.14f), timberMat);
        AddPart(root.transform, PrimitiveType.Cube, "FrameS", new Vector3(0f, 0.14f, -1.18f), new Vector3(2.48f, 0.26f, 0.14f), timberMat);
        AddPart(root.transform, PrimitiveType.Cube, "FrameE", new Vector3(1.18f, 0.14f, 0f), new Vector3(0.14f, 0.26f, 2.22f), timberMat);
        AddPart(root.transform, PrimitiveType.Cube, "FrameW", new Vector3(-1.18f, 0.14f, 0f), new Vector3(0.14f, 0.26f, 2.22f), timberMat);

        for (int r = -1; r <= 1; r++)
            AddPart(root.transform, PrimitiveType.Cube, $"Furrow_{r}", new Vector3(0f, 0.17f, r * 0.62f), new Vector3(1.98f, 0.05f, 0.24f), ridgeMat);

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.18f, 0f);
        bc.size = new Vector3(2.46f, 0.34f, 2.46f);
        return root;
    }

    private static GameObject BuildFishTrapPrefab()
    {
        GameObject root = new GameObject("Buildable_fish_trap_Runtime");
        root.transform.SetParent(hiddenPrefabHolder.transform, false);

        Material wickerMat = MakeMat(new Color(0.56f, 0.42f, 0.24f), 0.02f, 0.12f);
        Material hoopMat = MakeMat(new Color(0.32f, 0.22f, 0.12f), 0.04f, 0.15f);
        Material buoyMat = MakeMat(new Color(0.92f, 0.34f, 0.14f), 0.05f, 0.42f);

        AddPart(root.transform, PrimitiveType.Cylinder, "TrapBasket", new Vector3(0f, 0.32f, 0f), new Vector3(0.92f, 0.48f, 0.92f), wickerMat, new Vector3(90f, 0f, 0f));
        AddPart(root.transform, PrimitiveType.Cylinder, "FunnelLip", new Vector3(0f, 0.32f, 0.48f), new Vector3(0.55f, 0.08f, 0.55f), hoopMat, new Vector3(90f, 0f, 0f));
        AddPart(root.transform, PrimitiveType.Cube, "SideSkidL", new Vector3(-0.42f, 0.08f, 0f), new Vector3(0.10f, 0.14f, 1.10f), hoopMat);
        AddPart(root.transform, PrimitiveType.Cube, "SideSkidR", new Vector3(0.42f, 0.08f, 0f), new Vector3(0.10f, 0.14f, 1.10f), hoopMat);
        AddPart(root.transform, PrimitiveType.Cylinder, "BuoyLine", new Vector3(0.28f, 0.52f, 0.15f), new Vector3(0.03f, 0.38f, 0.03f), hoopMat);
        AddPart(root.transform, PrimitiveType.Sphere, "SignalBuoy", new Vector3(0.28f, 0.88f, 0.15f), new Vector3(0.24f, 0.24f, 0.24f), buoyMat);

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.42f, 0f);
        bc.size = new Vector3(1.15f, 0.92f, 1.25f);
        return root;
    }

    private static GameObject BuildBirdTrapPrefab()
    {
        GameObject root = new GameObject("Buildable_bird_trap_Runtime");
        root.transform.SetParent(hiddenPrefabHolder.transform, false);

        Material woodMat = MakeMat(new Color(0.46f, 0.30f, 0.16f), 0.02f, 0.10f);
        Material twineMat = MakeMat(new Color(0.76f, 0.68f, 0.48f), 0.02f, 0.08f);
        Material grainMat = MakeMat(new Color(0.92f, 0.78f, 0.30f), 0.02f, 0.12f);

        AddPart(root.transform, PrimitiveType.Cube, "BaseFrameN", new Vector3(0f, 0.06f, 0.56f), new Vector3(1.24f, 0.08f, 0.08f), woodMat);
        AddPart(root.transform, PrimitiveType.Cube, "BaseFrameS", new Vector3(0f, 0.06f, -0.56f), new Vector3(1.24f, 0.08f, 0.08f), woodMat);
        AddPart(root.transform, PrimitiveType.Cube, "BaseFrameE", new Vector3(0.56f, 0.06f, 0f), new Vector3(0.08f, 0.08f, 1.04f), woodMat);
        AddPart(root.transform, PrimitiveType.Cube, "BaseFrameW", new Vector3(-0.56f, 0.06f, 0f), new Vector3(0.08f, 0.08f, 1.04f), woodMat);
        AddPart(root.transform, PrimitiveType.Cube, "PerchBar", new Vector3(0f, 0.48f, -0.22f), new Vector3(0.98f, 0.06f, 0.06f), woodMat);
        AddPart(root.transform, PrimitiveType.Cube, "PropStick", new Vector3(0.28f, 0.28f, 0.24f), new Vector3(0.06f, 0.56f, 0.06f), woodMat, new Vector3(18f, 0f, -12f));

        GameObject hoopPivot = new GameObject("NetHoopPivot");
        hoopPivot.transform.SetParent(root.transform, false);
        hoopPivot.transform.localPosition = new Vector3(0f, 0.08f, -0.52f);
        AddPart(hoopPivot.transform, PrimitiveType.Cube, "NetGrid", new Vector3(0f, 0.48f, 0.48f), new Vector3(1.06f, 0.04f, 1.04f), twineMat, new Vector3(-28f, 0f, 0f));

        AddPart(root.transform, PrimitiveType.Sphere, "BaitSeeds", new Vector3(0f, 0.07f, 0.04f), new Vector3(0.24f, 0.08f, 0.24f), grainMat);

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.34f, 0f);
        bc.size = new Vector3(1.28f, 0.68f, 1.28f);
        return root;
    }

    private static GameObject BuildWorldDropPrefab(string id, Color tint, DropVisualShape shape)
    {
        GameObject root = new GameObject($"Drop_{id}_Prefab");
        root.transform.SetParent(hiddenPrefabHolder.transform, false);
        Material m = MakeMat(tint, shape == DropVisualShape.NailsBundle || shape == DropVisualShape.WeaponBlade ? 0.68f : 0.05f, 0.32f);

        switch (shape)
        {
            case DropVisualShape.NailsBundle:
                Material metalMat = MakeMat(tint, 0.85f, 0.55f);
                for (int i = -1; i <= 1; i++)
                    AddPart(root.transform, PrimitiveType.Cylinder, $"Nail_{i}", new Vector3(i * 0.05f, 0.08f, 0f), new Vector3(0.03f, 0.11f, 0.03f), metalMat, new Vector3(90f, i * 14f, 0f));
                break;
            case DropVisualShape.Bone:
                AddPart(root.transform, PrimitiveType.Cylinder, "Shaft", new Vector3(0f, 0.07f, 0f), new Vector3(0.06f, 0.16f, 0.06f), m, new Vector3(0f, 0f, 90f));
                AddPart(root.transform, PrimitiveType.Sphere, "KnobL", new Vector3(-0.14f, 0.07f, 0f), new Vector3(0.09f, 0.09f, 0.09f), m);
                AddPart(root.transform, PrimitiveType.Sphere, "KnobR", new Vector3(0.14f, 0.07f, 0f), new Vector3(0.09f, 0.09f, 0.09f), m);
                break;
            case DropVisualShape.VolcanicCore:
                Material coreGlow = MakeMat(tint, 0.25f, 0.65f);
                coreGlow.EnableKeyword("_EMISSION");
                coreGlow.SetColor("_EmissionColor", tint * 1.4f);
                AddPart(root.transform, PrimitiveType.Sphere, "CoreOrb", new Vector3(0f, 0.16f, 0f), new Vector3(0.28f, 0.28f, 0.28f), coreGlow);
                AddPart(root.transform, PrimitiveType.Cube, "BasaltRing", new Vector3(0f, 0.16f, 0f), new Vector3(0.36f, 0.08f, 0.36f), MakeMat(new Color(0.14f, 0.13f, 0.15f), 0.7f, 0.45f), new Vector3(22f, 35f, 18f));
                break;
            case DropVisualShape.WeaponSpear:
            case DropVisualShape.WeaponBlade:
            case DropVisualShape.Pickaxe:
                Material grip = MakeMat(new Color(0.40f, 0.24f, 0.12f), 0.04f, 0.12f);
                AddPart(root.transform, PrimitiveType.Cylinder, "Haft", new Vector3(0f, 0.07f, 0f), new Vector3(0.045f, 0.28f, 0.045f), grip, new Vector3(90f, 0f, 0f));
                AddPart(root.transform, PrimitiveType.Cube, "Head", new Vector3(0f, 0.08f, 0.24f), new Vector3(0.12f, 0.04f, 0.22f), m);
                break;
            case DropVisualShape.PurifyingKnife:
                Material handleMat = MakeMat(new Color(0.28f, 0.16f, 0.09f), 0.05f, 0.22f);
                Material steelMat = MakeMat(new Color(0.78f, 0.84f, 0.88f), 0.85f, 0.65f);
                Material glowFuller = MakeMat(tint, 0.2f, 0.8f);
                glowFuller.EnableKeyword("_EMISSION");
                glowFuller.SetColor("_EmissionColor", tint * 0.9f);
                AddPart(root.transform, PrimitiveType.Cube, "Grip", new Vector3(0f, 0.06f, -0.10f), new Vector3(0.045f, 0.05f, 0.18f), handleMat);
                AddPart(root.transform, PrimitiveType.Cube, "Guard", new Vector3(0f, 0.06f, 0.00f), new Vector3(0.06f, 0.10f, 0.03f), MakeMat(new Color(0.75f, 0.58f, 0.22f), 0.8f, 0.55f));
                AddPart(root.transform, PrimitiveType.Cube, "CleaverBlade", new Vector3(0f, 0.08f, 0.16f), new Vector3(0.025f, 0.11f, 0.28f), steelMat);
                AddPart(root.transform, PrimitiveType.Cube, "PurifyEdge", new Vector3(0f, 0.10f, 0.16f), new Vector3(0.030f, 0.024f, 0.24f), glowFuller);
                break;
            case DropVisualShape.SeedPouch:
                AddPart(root.transform, PrimitiveType.Cube, "Pouch", new Vector3(0f, 0.08f, 0f), new Vector3(0.18f, 0.14f, 0.16f), MakeMat(new Color(0.58f, 0.46f, 0.30f), 0.02f, 0.08f));
                AddPart(root.transform, PrimitiveType.Sphere, "Stripe", new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.08f, 0.12f), m);
                break;
            case DropVisualShape.Carrot:
                AddPart(root.transform, PrimitiveType.Cylinder, "Body", new Vector3(0f, 0.07f, 0f), new Vector3(0.08f, 0.16f, 0.08f), m, new Vector3(90f, 0f, 0f));
                AddPart(root.transform, PrimitiveType.Cube, "Top", new Vector3(0f, 0.08f, -0.15f), new Vector3(0.08f, 0.06f, 0.09f), MakeMat(new Color(0.24f, 0.64f, 0.22f), 0.02f, 0.1f));
                break;
            case DropVisualShape.CrabShell:
                AddPart(root.transform, PrimitiveType.Sphere, "Shell", new Vector3(0f, 0.08f, 0f), new Vector3(0.24f, 0.11f, 0.22f), m);
                AddPart(root.transform, PrimitiveType.Cube, "ClawL", new Vector3(-0.16f, 0.08f, 0.10f), new Vector3(0.07f, 0.06f, 0.10f), m);
                AddPart(root.transform, PrimitiveType.Cube, "ClawR", new Vector3(0.16f, 0.08f, 0.10f), new Vector3(0.07f, 0.06f, 0.10f), m);
                break;
            case DropVisualShape.BowlMeal:
            case DropVisualShape.BreadLoaf:
                AddPart(root.transform, PrimitiveType.Cylinder, "Bowl", new Vector3(0f, 0.06f, 0f), new Vector3(0.24f, 0.07f, 0.24f), MakeMat(new Color(0.48f, 0.32f, 0.18f), 0.05f, 0.2f));
                AddPart(root.transform, PrimitiveType.Sphere, "Food", new Vector3(0f, 0.10f, 0f), new Vector3(0.19f, 0.09f, 0.19f), m);
                break;
            case DropVisualShape.TonicBottle:
                AddPart(root.transform, PrimitiveType.Cylinder, "Flask", new Vector3(0f, 0.12f, 0f), new Vector3(0.14f, 0.16f, 0.14f), m);
                AddPart(root.transform, PrimitiveType.Cylinder, "Cork", new Vector3(0f, 0.27f, 0f), new Vector3(0.07f, 0.04f, 0.07f), MakeMat(new Color(0.55f, 0.36f, 0.20f), 0.02f, 0.1f));
                break;
            default:
                AddPart(root.transform, PrimitiveType.Cube, "Chunk", new Vector3(0f, 0.09f, 0f), new Vector3(0.20f, 0.16f, 0.20f), m, new Vector3(0f, 28f, 0f));
                break;
        }

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.42f;
        sc.center = new Vector3(0f, 0.14f, 0f);
        root.AddComponent<DropBobAnimation>();
        root.AddComponent<WorldPickup>();
        return root;
    }

    private static Material MakeMat(Color c, float metallic, float smoothness)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(sh) { color = c };
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    private static void AddPart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.Destroy(c);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private static Sprite BuildSimpleTintSprite(Color c, DropVisualShape shape)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] px = new Color[256];
        Color borderCol = Color.Lerp(c, Color.black, 0.42f);
        Color accent = Color.Lerp(c, Color.white, 0.35f);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool edge = x == 0 || y == 0 || x == 15 || y == 15;
                bool coreMark = (shape == DropVisualShape.VolcanicCore || shape == DropVisualShape.BowlMeal || shape == DropVisualShape.TonicBottle)
                    && (Mathf.Abs(x - 7.5f) + Mathf.Abs(y - 7.5f) < 4.5f);
                bool band = shape == DropVisualShape.SeedPouch && y >= 5 && y <= 10 && x >= 4 && x <= 11;
                px[y * 16 + x] = edge ? borderCol : (coreMark || band ? accent : c);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
}
