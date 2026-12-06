using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates Step 3.1 wood progression assets (half_log.asset + Drop_HalfLog_Prefab.prefab)
/// and syncs AshboundAssetRegistry.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase3WoodSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string PrefabsDir = "Assets/Prefabs/Environment";

    static AshboundPhase3WoodSetup()
    {
        EditorApplication.delayCall += EnsureHalfLogExists;
    }

    private static void EnsureHalfLogExists()
    {
        if (!File.Exists($"{ItemsDir}/half_log.asset"))
        {
            SetupWoodAssets(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 3.1 (Half-Log & Wood Assets)")]
    public static void SetupWoodAssetsMenu()
    {
        SetupWoodAssets(silent: false);
    }

    public static void SetupWoodAssets(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(PrefabsDir);

        GameObject halfLogPrefab = CreateOrUpdateHalfLogPrefab();

        string path = $"{ItemsDir}/half_log.asset";
        ItemData halfLog = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (halfLog == null)
        {
            halfLog = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(halfLog, path);
        }

        halfLog.itemId = "half_log";
        halfLog.itemName = "Half-Log";
        halfLog.description = "Split timber plank/half-log made by chopping a full Log with an Axe. Essential for building cabins, walls, and bridges.";
        halfLog.category = ItemCategory.Resource;
        halfLog.maxStackSize = 99;
        halfLog.isFuel = true;
        halfLog.fuelValue = 10f;
        halfLog.worldDropPrefab = halfLogPrefab;
        EditorUtility.SetDirty(halfLog);

        CreateOrUpdateHalfLogRecipe(halfLog);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase3WoodSetup] Half-Log item, recipe & drop prefab synced!");
        }
    }

    private static void CreateOrUpdateHalfLogRecipe(ItemData halfLog)
    {
        if (halfLog == null) return;
        const string recipesDir = "Assets/ScriptableObjects/Recipes";
        if (!AssetDatabase.IsValidFolder(recipesDir))
        {
            Directory.CreateDirectory(recipesDir);
            AssetDatabase.Refresh();
        }

        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wood.asset")
            ?? AshboundAssetRegistry.GetItem("wood");
        if (woodItem == null) return;

        string recipePath = $"{recipesDir}/recipe_half_log.asset";
        CraftingRecipe recipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>(recipePath);
        if (recipe == null)
        {
            recipe = ScriptableObject.CreateInstance<CraftingRecipe>();
            AssetDatabase.CreateAsset(recipe, recipePath);
        }

        recipe.recipeId = "recipe_half_log";
        recipe.recipeName = "Split Half-Logs";
        recipe.description = "Split 1 Log into 2 Half-Logs inside your backpack for building bridges and cabins.";
        recipe.requiredStation = CraftingStationType.HandCrafting;
        recipe.ingredients = new System.Collections.Generic.List<LevelUpgradeCost>
        {
            new LevelUpgradeCost { item = woodItem, amount = 1 }
        };
        recipe.resultItem = halfLog;
        recipe.resultAmount = 2;
        recipe.craftDuration = 0f;
        recipe.requiresActiveFire = false;
        EditorUtility.SetDirty(recipe);
    }

    private static GameObject CreateOrUpdateHalfLogPrefab()
    {
        string prefabPath = $"{PrefabsDir}/Drop_HalfLog_Prefab.prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (existing != null) return existing;

        GameObject woodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Environment/Drop_Wood_Prefab.prefab");
        GameObject root = new GameObject("Drop_HalfLog_Prefab");

        if (woodPrefab != null)
        {
            GameObject visual = Object.Instantiate(woodPrefab, root.transform);
            visual.name = "VisualModel";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(0.85f, 0.52f, 0.85f);
            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var wp in visual.GetComponentsInChildren<WorldPickup>(true)) Object.DestroyImmediate(wp);
        }
        else
        {
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = "VisualModel";
            cyl.transform.SetParent(root.transform, false);
            cyl.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            cyl.transform.localScale = new Vector3(0.20f, 0.42f, 0.12f);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
        }

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.radius = 0.55f;
        sc.isTrigger = true;
        root.AddComponent<WorldPickup>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }
}
