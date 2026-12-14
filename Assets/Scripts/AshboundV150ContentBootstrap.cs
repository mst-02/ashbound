using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime content pack for Ashbound v1.5.0:
/// - Priority missing tools: Iron Shovel, Fishing Rod, Repair Hammer (+ Hay & Wheat resources).
/// - Layered multi-part Stone & Iron Wall / Door / Floor buildables registered directly into the [B] Field Book.
/// - Cleanly avoids modifying fragile binary asset GUIDs and guarantees zero missing refs in builds.
/// </summary>
public static class AshboundV150ContentBootstrap
{
    private static bool initialized = false;
    public static readonly List<BuildableData> ExtraBuildables = new List<BuildableData>();
    public static readonly List<ItemData> ExtraItems = new List<ItemData>();
    public static readonly List<CraftingRecipe> ExtraRecipes = new List<CraftingRecipe>();
    private static GameObject hiddenPrefabHolder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapOnLoad()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        EnsureInitialized();
    }

    public static void EnsureInitialized()
    {
        if (initialized) return;
        if (AshboundAssetRegistry.Instance == null) return;
        initialized = true;

        if (hiddenPrefabHolder == null)
        {
            hiddenPrefabHolder = new GameObject("Ashbound_V150_RuntimePrefabs");
            Object.DontDestroyOnLoad(hiddenPrefabHolder);
            hiddenPrefabHolder.SetActive(false);
        }

        // 1. Register new Items (Hay, Wheat, Iron Shovel, Fishing Rod, Repair Hammer)
        ItemData hay = EnsureItem("hay", "Hay", "Dried golden stalks for feeding & breeding farm animals at a Feeding Trough.", ItemCategory.Resource, 99, new Color(0.84f, 0.72f, 0.28f));
        ItemData wheat = EnsureItem("wheat", "Wheat", "Farmed golden grain. Craft into Hay for livestock or rations.", ItemCategory.Resource, 99, new Color(0.90f, 0.76f, 0.30f));
        ItemData ironShovel = EnsureItem("iron_shovel", "Iron Shovel", "Forged heavy shovel — digs collapsed cave landslides 2x faster than a basic shovel.", ItemCategory.Tool, 1, new Color(0.62f, 0.65f, 0.70f));
        ItemData fishingRod = EnsureItem("fishing_rod", "Fishing Rod", "Cast [LMB/RMB] into River or Ocean to reel in Raw Fish cleanly from shore!", ItemCategory.Tool, 1, new Color(0.64f, 0.44f, 0.22f));
        ItemData repairHammer = EnsureItem("repair_hammer", "Repair Hammer", "Hit or [E] damaged walls, structures & sprung traps to restore durability and re-arm.", ItemCategory.Tool, 1, new Color(0.55f, 0.57f, 0.62f));

        // 2. Register Recipes cleanly (Fiber -> Hay, Iron Shovel, Fishing Rod, Repair Hammer)
        ItemData fiber = AshboundAssetRegistry.GetItem("fiber");
        ItemData stick = AshboundAssetRegistry.GetItem("stick");
        ItemData rope = AshboundAssetRegistry.GetItem("rope");
        ItemData wood = AshboundAssetRegistry.GetItem("wood");
        ItemData ironIngot = AshboundAssetRegistry.GetItem("iron_ingot") ?? AshboundAssetRegistry.GetItem("iron_ore");
        ItemData stone = AshboundAssetRegistry.GetItem("stone");

        if (fiber != null && hay != null)
            EnsureRecipe("recipe_hay_bundle", "Hay Bundle", hay, 2, CraftingStationType.HandCrafting, (fiber, 3));
        if (wheat != null && hay != null)
            EnsureRecipe("recipe_wheat_to_hay", "Dry Wheat to Hay", hay, 3, CraftingStationType.HandCrafting, (wheat, 2));
        if (ironShovel != null && stick != null && rope != null && ironIngot != null)
            EnsureRecipe("recipe_iron_shovel", "Iron Shovel", ironShovel, 1, CraftingStationType.HandCrafting, (ironIngot, 1), (stick, 2), (rope, 1));
        if (fishingRod != null && stick != null && rope != null)
            EnsureRecipe("recipe_fishing_rod", "Fishing Rod", fishingRod, 1, CraftingStationType.HandCrafting, (stick, 3), (rope, 2));
        if (repairHammer != null && wood != null && rope != null && ironIngot != null)
            EnsureRecipe("recipe_repair_hammer", "Repair Hammer", repairHammer, 1, CraftingStationType.HandCrafting, (ironIngot, 2), (wood, 2), (rope, 1));

        // Refresh registry & CraftingManager caches
        AshboundAssetRegistry.Instance.BuildLookupCaches();
        if (CraftingManager.Instance != null)
        {
            foreach (var r in ExtraRecipes)
            {
                if (r != null && !CraftingManager.Instance.allRecipes.Contains(r))
                    CraftingManager.Instance.allRecipes.Add(r);
            }
        }

        // 3. Register Upgraded Multi-Part Stone & Iron Buildings (Walls, Doors, Floors)
        if (stone != null && wood != null)
        {
            EnsureLayeredBuilding("stone_wall", "Stone Wall", "Reinforced dressed-stone masonry wall with heavy plinth, pilasters & cornice cap.",
                isIron: false, kind: StructKind.Wall, (stone, 4), (wood, 1));
            EnsureLayeredBuilding("stone_door", "Stone Doorway", "Heavy stone arched doorway with timber door leaf & iron hinges.",
                isIron: false, kind: StructKind.Door, (stone, 4), (wood, 2));
            EnsureLayeredBuilding("stone_floor", "Stone Floor", "Beveled flagstone foundation slab raised above uneven earth.",
                isIron: false, kind: StructKind.Floor, (stone, 3));
        }

        if (ironIngot != null && stone != null)
        {
            EnsureLayeredBuilding("iron_wall", "Iron Wall", "Fortified riveted iron bulkhead with cross-bracing & corner gusset plates.",
                isIron: true, kind: StructKind.Wall, (ironIngot, 3), (stone, 2));
            EnsureLayeredBuilding("iron_door", "Iron Door", "Heavy riveted fortress door designed to withstand night predator assaults.",
                isIron: true, kind: StructKind.Door, (ironIngot, 3), (stone, 1));
            EnsureLayeredBuilding("iron_floor", "Iron Floor", "Reinforced steel deck plating with ribbed traction strips.",
                isIron: true, kind: StructKind.Floor, (ironIngot, 2), (stone, 2));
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
        return null;
    }

    private static ItemData EnsureItem(string id, string name, string desc, ItemCategory cat, int maxStack, Color iconTint)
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
        item.icon = BuildSimpleTintSprite(iconTint);
        AshboundAssetRegistry.Instance.items.Add(item);
        ExtraItems.Add(item);
        return item;
    }

    private static void EnsureRecipe(string recipeId, string recipeName, ItemData result, int amount, CraftingStationType station, params (ItemData item, int qty)[] ingredients)
    {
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
        recipe.ingredients = new List<LevelUpgradeCost>();
        foreach (var ing in ingredients)
        {
            if (ing.item != null)
                recipe.ingredients.Add(new LevelUpgradeCost { item = ing.item, amount = ing.qty });
        }
        AshboundAssetRegistry.Instance.recipes.Add(recipe);
        ExtraRecipes.Add(recipe);
    }

    private enum StructKind { Wall, Door, Floor }

    private static void EnsureLayeredBuilding(string id, string name, string desc, bool isIron, StructKind kind, params (ItemData item, int qty)[] reqs)
    {
        foreach (var b in ExtraBuildables)
            if (b != null && b.buildableId == id) return;

        GameObject pref = new GameObject($"Buildable_{id}_Runtime");
        pref.transform.SetParent(hiddenPrefabHolder.transform, false);
        BuildLayeredGeometry(pref.transform, isIron, kind);

        BuildableData bd = ScriptableObject.CreateInstance<BuildableData>();
        bd.name = id;
        bd.buildableId = id;
        bd.buildableName = name;
        bd.description = desc;
        bd.category = BuildableCategory.Buildings;
        bd.builtPrefab = pref;
        bd.snapToGround = true;
        bd.placementRange = 8f;
        bd.alignToSlope = kind == StructKind.Floor;
        bd.groundClearance = 0.03f;
        bd.icon = BuildSimpleTintSprite(isIron ? new Color(0.32f, 0.36f, 0.42f) : new Color(0.56f, 0.56f, 0.54f));
        var reqList = new List<ResourceRequirement>();
        foreach (var req in reqs)
        {
            if (req.item != null)
                reqList.Add(new ResourceRequirement { item = req.item, amount = req.qty });
        }
        bd.requirements = reqList.ToArray();
        ExtraBuildables.Add(bd);
    }

    private static void BuildLayeredGeometry(Transform root, bool isIron, StructKind kind)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material baseMat = new Material(sh)
        {
            color = isIron ? new Color(0.24f, 0.27f, 0.31f) : new Color(0.50f, 0.50f, 0.48f)
        };
        baseMat.SetFloat("_Metallic", isIron ? 0.82f : 0.04f);
        baseMat.SetFloat("_Smoothness", isIron ? 0.48f : 0.08f);

        Material trimMat = new Material(sh)
        {
            color = isIron ? new Color(0.14f, 0.16f, 0.19f) : new Color(0.36f, 0.35f, 0.34f)
        };
        trimMat.SetFloat("_Metallic", isIron ? 0.88f : 0.08f);
        trimMat.SetFloat("_Smoothness", isIron ? 0.55f : 0.12f);

        Material accentMat = new Material(sh)
        {
            color = isIron ? new Color(0.56f, 0.60f, 0.66f) : new Color(0.62f, 0.60f, 0.56f)
        };
        accentMat.SetFloat("_Metallic", isIron ? 0.92f : 0.02f);
        accentMat.SetFloat("_Smoothness", isIron ? 0.62f : 0.06f);

        void Part(string n, Vector3 pos, Vector3 scale, Material m, Vector3 rot = default)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(root, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Object.Destroy(c);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        if (kind == StructKind.Wall)
        {
            // Structural base plinth, core body, left/right pilasters, top cornice cap + masonry or cross-bracing detail
            Part("PlinthBase", new Vector3(0f, 0.22f, 0f), new Vector3(3.12f, 0.44f, 0.44f), trimMat);
            Part("CorePanel", new Vector3(0f, 1.50f, 0f), new Vector3(2.96f, 2.38f, 0.28f), baseMat);
            Part("PilasterL", new Vector3(-1.42f, 1.50f, 0f), new Vector3(0.26f, 3.00f, 0.42f), trimMat);
            Part("PilasterR", new Vector3(1.42f, 1.50f, 0f), new Vector3(0.26f, 3.00f, 0.42f), trimMat);
            Part("CorniceCap", new Vector3(0f, 2.86f, 0f), new Vector3(3.16f, 0.28f, 0.48f), accentMat);

            if (isIron)
            {
                Part("BraceA", new Vector3(0f, 1.50f, 0.16f), new Vector3(0.14f, 2.75f, 0.08f), accentMat, new Vector3(0f, 0f, 42f));
                Part("BraceB", new Vector3(0f, 1.50f, 0.16f), new Vector3(0.14f, 2.75f, 0.08f), accentMat, new Vector3(0f, 0f, -42f));
                Part("MidRib", new Vector3(0f, 1.50f, -0.15f), new Vector3(2.85f, 0.16f, 0.08f), trimMat);
            }
            else
            {
                // Stepped stone ashlar block relief across both faces
                for (int r = 0; r < 3; r++)
                {
                    float y = 0.85f + r * 0.68f;
                    float xOff = (r % 2 == 0) ? -0.55f : 0.55f;
                    Part($"Ashlar_{r}_A", new Vector3(xOff, y, 0.155f), new Vector3(1.05f, 0.34f, 0.06f), accentMat);
                    Part($"Ashlar_{r}_B", new Vector3(-xOff, y, -0.155f), new Vector3(1.05f, 0.34f, 0.06f), accentMat);
                }
            }

            BoxCollider bc = root.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.50f, 0f);
            bc.size = new Vector3(3.04f, 3.00f, 0.40f);
        }
        else if (kind == StructKind.Door)
        {
            Part("JambL", new Vector3(-1.12f, 1.50f, 0f), new Vector3(0.82f, 3.00f, 0.40f), trimMat);
            Part("JambR", new Vector3(1.12f, 1.50f, 0f), new Vector3(0.82f, 3.00f, 0.40f), trimMat);
            Part("Lintel", new Vector3(0f, 2.66f, 0f), new Vector3(3.16f, 0.68f, 0.48f), baseMat);
            Part("Keystone", new Vector3(0f, 2.52f, 0f), new Vector3(0.46f, 0.46f, 0.54f), accentMat);

            Material leafMat = new Material(sh)
            {
                color = isIron ? new Color(0.18f, 0.21f, 0.25f) : new Color(0.36f, 0.23f, 0.12f)
            };
            leafMat.SetFloat("_Metallic", isIron ? 0.85f : 0.05f);
            Part("DoorLeaf", new Vector3(0f, 1.15f, 0f), new Vector3(1.38f, 2.28f, 0.14f), leafMat);
            Part("StrapTop", new Vector3(0f, 1.85f, 0.09f), new Vector3(1.36f, 0.12f, 0.05f), accentMat);
            Part("StrapBot", new Vector3(0f, 0.52f, 0.09f), new Vector3(1.36f, 0.12f, 0.05f), accentMat);
            Part("Handle", new Vector3(0.48f, 1.10f, 0.13f), new Vector3(0.10f, 0.22f, 0.10f), accentMat);

            BoxCollider bcL = root.gameObject.AddComponent<BoxCollider>();
            bcL.center = new Vector3(-1.12f, 1.50f, 0f);
            bcL.size = new Vector3(0.82f, 3.00f, 0.40f);
            BoxCollider bcR = root.gameObject.AddComponent<BoxCollider>();
            bcR.center = new Vector3(1.12f, 1.50f, 0f);
            bcR.size = new Vector3(0.82f, 3.00f, 0.40f);
        }
        else // Floor
        {
            Part("SlabCore", new Vector3(0f, 0.10f, 0f), new Vector3(3.04f, 0.22f, 3.04f), baseMat);
            Part("EdgeFrameN", new Vector3(0f, 0.14f, 1.48f), new Vector3(3.10f, 0.18f, 0.16f), trimMat);
            Part("EdgeFrameS", new Vector3(0f, 0.14f, -1.48f), new Vector3(3.10f, 0.18f, 0.16f), trimMat);
            Part("EdgeFrameE", new Vector3(1.48f, 0.14f, 0f), new Vector3(0.16f, 0.18f, 3.10f), trimMat);
            Part("EdgeFrameW", new Vector3(-1.48f, 0.14f, 0f), new Vector3(0.16f, 0.18f, 3.10f), trimMat);

            if (isIron)
            {
                for (int s = -1; s <= 1; s++)
                    Part($"Rib_{s}", new Vector3(0f, 0.22f, s * 0.85f), new Vector3(2.85f, 0.04f, 0.12f), accentMat);
            }
            else
            {
                Part("Flagstone1", new Vector3(-0.72f, 0.22f, -0.72f), new Vector3(1.30f, 0.04f, 1.30f), accentMat);
                Part("Flagstone2", new Vector3(0.72f, 0.22f, 0.72f), new Vector3(1.30f, 0.04f, 1.30f), accentMat);
            }

            BoxCollider bc = root.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.11f, 0f);
            bc.size = new Vector3(3.06f, 0.24f, 3.06f);
        }
    }

    private static Sprite BuildSimpleTintSprite(Color c)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        Color[] px = new Color[256];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                bool border = x == 0 || y == 0 || x == 15 || y == 15;
                px[y * 16 + x] = border ? Color.Lerp(c, Color.black, 0.4f) : c;
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f));
    }
}
