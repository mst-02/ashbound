using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 4.1 assets:
/// - Items: fresh_milk, leather, wool (plus updates leather_chest recipe to use Leather)
/// - Prefabs & Buildables: wooden_gate (FarmGate) and feeding_trough (FarmEnclosure)
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase4FarmSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string RecipesDir = "Assets/ScriptableObjects/Recipes";
    private const string BuildablesDir = "Assets/Resources/Buildables";
    private const string PrefabsDir = "Assets/Prefabs/Buildables";

    static AshboundPhase4FarmSetup()
    {
        EditorApplication.delayCall += EnsureStep41AssetsExist;
    }

    private static void EnsureStep41AssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/fresh_milk.asset") ||
            !File.Exists($"{ItemsDir}/wool.asset") ||
            !File.Exists($"{BuildablesDir}/wooden_gate.asset") ||
            !File.Exists($"{BuildablesDir}/feeding_trough.asset"))
        {
            SetupStep41(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 4.1 (Farms, Livestock, Milk & Wool)")]
    public static void SetupStep41Menu()
    {
        SetupStep41(silent: false);
    }

    public static void SetupStep41(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        Directory.CreateDirectory(RecipesDir);
        Directory.CreateDirectory(BuildablesDir);
        Directory.CreateDirectory(PrefabsDir);

        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wood.asset");
        ItemData halfLog = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/half_log.asset");
        ItemData stick = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/stick.asset");
        ItemData rope = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/rope.asset");

        // 1. Livestock Products
        UpsertItem("fresh_milk", "Fresh Milk", "Rich farm milk from a Cow. Restores +20 Hunger and +15 Health.",
            ItemCategory.Consumable, 10, hungerRestore: 20f, healthRestore: 15f);
        ItemData leather = UpsertItem("leather", "Leather", "Sturdy hide harvested from Cows and Boars. Used to craft Leather Armor and gear.",
            ItemCategory.Resource, 50);
        UpsertItem("wool", "Wool", "Soft warm fleece sheared from Sheep. Essential for bedding and insulation.",
            ItemCategory.Resource, 50);

        // Update Leather Armor recipe to use Leather instead of Clean Meat if present
        CraftingRecipe leatherChestRecipe = AssetDatabase.LoadAssetAtPath<CraftingRecipe>($"{RecipesDir}/recipe_leather_chest.asset");
        if (leatherChestRecipe != null && leather != null)
        {
            var ings = new List<LevelUpgradeCost> { new LevelUpgradeCost { item = leather, amount = 3 } };
            if (rope != null) ings.Add(new LevelUpgradeCost { item = rope, amount = 2 });
            leatherChestRecipe.ingredients = ings;
            EditorUtility.SetDirty(leatherChestRecipe);
        }

        // 2. Farm Gate & Feeding Trough Prefabs + Buildables
        GameObject gatePrefab = CreateOrUpdateFarmGatePrefab();
        GameObject troughPrefab = CreateOrUpdateFeedingTroughPrefab();

        UpsertBuildable("wooden_gate", "Wooden Farm Gate",
            "Swinging wooden pen gate. Open [E] to herd animals inside, then close [E] to seal the Farm Enclosure.",
            BuildableCategory.Buildings, gatePrefab,
            (halfLog ?? wood, 2), (stick ?? wood, 2), (rope, 1));

        UpsertBuildable("feeding_trough", "Feeding Trough",
            "Place inside a closed Fence + Gate pen and fill with Berries, Apples, or Leaves to enable Egg Laying and Animal Breeding.",
            BuildableCategory.Utilities, troughPrefab,
            (halfLog ?? wood, 2), (wood, 3));

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase4FarmSetup] Farm items (Milk, Leather, Wool) and Buildables (Wooden Gate, Feeding Trough) generated!");
        }
    }

    private static ItemData UpsertItem(string id, string displayName, string desc, ItemCategory category, int maxStack,
        float hungerRestore = 0f, float healthRestore = 0f)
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
        item.category = category;
        item.maxStackSize = maxStack;
        item.isConsumable = (category == ItemCategory.Consumable);
        item.hungerRestored = hungerRestore;
        item.healthRestored = healthRestore;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void UpsertBuildable(string id, string title, string desc, BuildableCategory category,
        GameObject prefab, params (ItemData item, int amount)[] reqPairs)
    {
        string path = $"{BuildablesDir}/{id}.asset";
        BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
        if (bd == null)
        {
            bd = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bd, path);
        }

        bd.buildableId = id;
        bd.buildableName = title;
        bd.description = desc;
        bd.category = category;
        bd.builtPrefab = prefab;
        bd.snapToGround = true;
        bd.alignToSlope = false;
        bd.groundClearance = 0.05f;

        var reqs = new List<ResourceRequirement>();
        foreach (var pair in reqPairs)
        {
            if (pair.item != null)
            {
                reqs.Add(new ResourceRequirement { item = pair.item, amount = pair.amount });
            }
        }
        bd.requirements = reqs.ToArray();
        EditorUtility.SetDirty(bd);
    }

    private static Material GetOrCreateMat(string name, Color color)
    {
        string matDir = "Assets/Art/Materials/Farm";
        Directory.CreateDirectory(matDir);
        string path = $"{matDir}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateOrUpdateFarmGatePrefab()
    {
        string prefabPath = $"{PrefabsDir}/Wooden_Gate_Prefab.prefab";
        GameObject root = new GameObject("Wooden_Gate_Prefab");

        Material woodMat = GetOrCreateMat("Farm_Wood", new Color(0.48f, 0.32f, 0.18f));

        // Left & Right fixed anchor posts
        CreatePart(root.transform, "PostL", PrimitiveType.Cube, new Vector3(-1.15f, 0.65f, 0f), new Vector3(0.22f, 1.3f, 0.22f), woodMat);
        CreatePart(root.transform, "PostR", PrimitiveType.Cube, new Vector3(1.15f, 0.65f, 0f), new Vector3(0.22f, 1.3f, 0.22f), woodMat);

        // Swinging Gate Pivot centered on left post
        GameObject pivot = new GameObject("GatePivot");
        pivot.transform.SetParent(root.transform, false);
        pivot.transform.localPosition = new Vector3(-1.05f, 0f, 0f);

        CreatePart(pivot.transform, "RailTop", PrimitiveType.Cube, new Vector3(1.05f, 0.92f, 0f), new Vector3(2.1f, 0.16f, 0.14f), woodMat);
        CreatePart(pivot.transform, "RailMid", PrimitiveType.Cube, new Vector3(1.05f, 0.56f, 0f), new Vector3(2.1f, 0.16f, 0.14f), woodMat);
        CreatePart(pivot.transform, "Brace", PrimitiveType.Cube, new Vector3(1.05f, 0.74f, 0f), new Vector3(0.14f, 0.85f, 0.14f), woodMat);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.65f, 0f);
        box.size = new Vector3(2.4f, 1.3f, 0.45f);

        FarmGate gate = root.AddComponent<FarmGate>();
        gate.doorPivot = pivot.transform;

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreateOrUpdateFeedingTroughPrefab()
    {
        string prefabPath = $"{PrefabsDir}/Feeding_Trough_Prefab.prefab";
        GameObject root = new GameObject("Feeding_Trough_Prefab");

        Material woodMat = GetOrCreateMat("Farm_Wood", new Color(0.48f, 0.32f, 0.18f));
        Material grainMat = GetOrCreateMat("Farm_Grain", new Color(0.82f, 0.68f, 0.26f));

        // Basin walls & legs
        CreatePart(root.transform, "Base", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(1.75f, 0.12f, 0.82f), woodMat);
        CreatePart(root.transform, "SideF", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.36f), new Vector3(1.75f, 0.36f, 0.10f), woodMat);
        CreatePart(root.transform, "SideB", PrimitiveType.Cube, new Vector3(0f, 0.42f, -0.36f), new Vector3(1.75f, 0.36f, 0.10f), woodMat);
        CreatePart(root.transform, "EndL", PrimitiveType.Cube, new Vector3(-0.82f, 0.42f, 0f), new Vector3(0.10f, 0.36f, 0.82f), woodMat);
        CreatePart(root.transform, "EndR", PrimitiveType.Cube, new Vector3(0.82f, 0.42f, 0f), new Vector3(0.10f, 0.36f, 0.82f), woodMat);

        GameObject fill = CreatePart(root.transform, "FeedFill", PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(1.50f, 0.16f, 0.58f), grainMat);
        fill.SetActive(false);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.35f, 0f);
        box.size = new Vector3(1.85f, 0.70f, 0.90f);

        root.AddComponent<FarmEnclosure>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject CreatePart(Transform parent, string name, PrimitiveType shape, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        return part;
    }
}
