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

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase3WoodSetup] Half-Log item & drop prefab synced!");
        }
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
