using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 4.3 Wooden Bed prefab and BuildableData for the Sleep System.
/// Uses persistent Materials under Assets/Art/Materials/Farm so prefab materials never break.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase4SleepSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";
    private const string BuildablesDir = "Assets/Resources/Buildables";
    private const string PrefabsDir = "Assets/Prefabs/Buildables";
    private const string MatDir = "Assets/Art/Materials/Farm";

    static AshboundPhase4SleepSetup()
    {
        EditorApplication.delayCall += EnsureStep43AssetsExist;
    }

    private static void EnsureStep43AssetsExist()
    {
        if (!File.Exists($"{BuildablesDir}/wooden_bed.asset") ||
            !File.Exists($"{PrefabsDir}/Wooden_Bed_Prefab.prefab"))
        {
            SetupStep43(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 4.3 (Wooden Bed & Sleep System)")]
    public static void SetupStep43Menu()
    {
        SetupStep43(silent: false);
    }

    public static void SetupStep43(bool silent = false)
    {
        Directory.CreateDirectory(BuildablesDir);
        Directory.CreateDirectory(PrefabsDir);
        Directory.CreateDirectory(MatDir);

        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wood.asset");
        ItemData halfLog = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/half_log.asset");
        ItemData wool = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/wool.asset");
        ItemData leather = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/leather.asset");

        GameObject bedPrefab = CreateOrUpdateBedPrefab();
        UpsertBedBuildable(bedPrefab, halfLog ?? wood, wood, wool, leather);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase4SleepSetup] Wooden Bed prefab & BuildableData generated!");
        }
    }

    private static GameObject CreateOrUpdateBedPrefab()
    {
        string prefabPath = $"{PrefabsDir}/Wooden_Bed_Prefab.prefab";
        GameObject root = new GameObject("Wooden_Bed_Prefab");

        Material woodMat = GetOrCreateMat("Bed_Wood", new Color(0.40f, 0.25f, 0.14f));
        Material mattressMat = GetOrCreateMat("Bed_WoolWhite", new Color(0.94f, 0.92f, 0.88f));
        Material blanketMat = GetOrCreateMat("Bed_Blanket", new Color(0.65f, 0.20f, 0.22f));

        // Base timber frame + 4 posts + headboard
        CreatePart(root.transform, "Frame", PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(1.25f, 0.20f, 2.25f), woodMat);
        CreatePart(root.transform, "Headboard", PrimitiveType.Cube, new Vector3(0f, 0.62f, -1.06f), new Vector3(1.25f, 0.72f, 0.14f), woodMat);
        CreatePart(root.transform, "Mattress", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0.04f), new Vector3(1.12f, 0.18f, 2.02f), mattressMat);
        CreatePart(root.transform, "Pillow", PrimitiveType.Cube, new Vector3(0f, 0.56f, -0.74f), new Vector3(0.84f, 0.14f, 0.42f), mattressMat);
        CreatePart(root.transform, "Blanket", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.32f), new Vector3(1.15f, 0.16f, 1.44f), blanketMat);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.45f, 0f);
        box.size = new Vector3(1.35f, 0.90f, 2.35f);

        root.AddComponent<SleepBed>();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static void UpsertBedBuildable(GameObject bedPrefab, ItemData timber, ItemData wood, ItemData wool, ItemData leather)
    {
        string path = $"{BuildablesDir}/wooden_bed.asset";
        BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
        if (bd == null)
        {
            bd = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bd, path);
        }

        bd.buildableId = "wooden_bed";
        bd.buildableName = "Wooden Bed";
        bd.description = "Rest until morning (06:00). Requires unanimous vote in Co-op and is blocked if nearby mutated/hostile creatures threaten you.";
        bd.category = BuildableCategory.Buildings;
        bd.builtPrefab = bedPrefab;
        bd.snapToGround = true;
        bd.alignToSlope = false;
        bd.groundClearance = 0.05f;

        var reqs = new List<ResourceRequirement>();
        if (timber != null) reqs.Add(new ResourceRequirement { item = timber, amount = 4 });
        else if (wood != null) reqs.Add(new ResourceRequirement { item = wood, amount = 4 });
        if (wool != null) reqs.Add(new ResourceRequirement { item = wool, amount = 3 });
        if (leather != null) reqs.Add(new ResourceRequirement { item = leather, amount = 1 });
        bd.requirements = reqs.ToArray();

        EditorUtility.SetDirty(bd);
    }

    private static Material GetOrCreateMat(string name, Color color)
    {
        string path = $"{MatDir}/{name}.mat";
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

    private static void CreatePart(Transform parent, string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(part.GetComponent<Collider>());
    }
}
