using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds pickup Prefabs for Wood and Stick drops (from chopped trees).
/// Built identically to Pickup_Stone_Prefab and Pickup_Rock_Prefab:
/// - Direct FBX visual model with Quaternion.Euler(-90f, 0f, 0f) orientation
/// - WorldPickup with exact 1-to-1 resource pickup
/// - SphereCollider trigger (radius 1.4m)
/// - Perfectly rested on ground without glitchy physics/bobbing scripts
/// </summary>
public static class BuildDropPrefabs
{
    private static readonly string MODELS_DIR = "Assets/Art/Models/Environment";
    private static readonly string PREFABS_DIR = "Assets/Prefabs/Environment";
    private static readonly string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private static readonly string ITEMS_DIR = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/Build Wood & Stick Drop Prefabs")]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Environment");

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit")
                     ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                     ?? Shader.Find("Standard");

        Material woodMat = GetOrCreateMat("Wood_Drop_Mat", urpLit, new Color(0.48f, 0.30f, 0.16f), 0.08f);
        Material stickMat = GetOrCreateMat("Stick_Drop_Mat", urpLit, new Color(0.55f, 0.38f, 0.20f), 0.06f);

        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/wood.asset");
        ItemData stickItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stick.asset");

        // Ensure FBX import settings are clean
        FixFbxImport($"{MODELS_DIR}/wood.fbx");
        FixFbxImport($"{MODELS_DIR}/Stick.fbx");

        GameObject woodFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/wood.fbx");
        GameObject stickFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/Stick.fbx");

        // Build Wood Drop Prefab
        if (woodFbx != null && woodItem != null)
        {
            BuildDrop("Drop_Wood_Prefab", woodFbx, woodMat, woodItem, 0.75f);
            Debug.Log("[BuildDropPrefabs] Built Drop_Wood_Prefab from wood.fbx");
        }
        else
        {
            Debug.LogError($"[BuildDropPrefabs] Missing wood.fbx or wood.asset");
        }

        // Build Stick Drop Prefab
        if (stickFbx != null && stickItem != null)
        {
            BuildDrop("Drop_Stick_Prefab", stickFbx, stickMat, stickItem, 0.65f);
            Debug.Log("[BuildDropPrefabs] Built Drop_Stick_Prefab from Stick.fbx");
        }
        else
        {
            Debug.LogError($"[BuildDropPrefabs] Missing Stick.fbx or stick.asset");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BuildDropPrefabs] Wood and Stick Prefabs successfully built!");
    }

    private static void FixFbxImport(string fbxPath)
    {
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null) return;

        bool needsReimport = false;

        if (!importer.isReadable)
        {
            importer.isReadable = true;
            needsReimport = true;
        }

        if (importer.globalScale != 1f)
        {
            importer.globalScale = 1f;
            needsReimport = true;
        }

        if (needsReimport)
        {
            importer.SaveAndReimport();
        }
    }

    private static void BuildDrop(string prefabName, GameObject fbxSource, Material mat, ItemData item, float targetSize)
    {
        // Measure unscaled bounds of FBX source
        GameObject temp = Object.Instantiate(fbxSource);
        temp.transform.position = Vector3.zero;
        temp.transform.rotation = Quaternion.identity;
        temp.transform.localScale = Vector3.one;

        Bounds worldBounds = new Bounds(Vector3.zero, Vector3.zero);
        bool hasBounds = false;
        foreach (var mr in temp.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!hasBounds) { worldBounds = mr.bounds; hasBounds = true; }
            else worldBounds.Encapsulate(mr.bounds);
        }
        Object.DestroyImmediate(temp);

        float maxDim = Mathf.Max(worldBounds.size.x, worldBounds.size.y, worldBounds.size.z);
        float scale = (maxDim > 0.001f) ? (targetSize / maxDim) : 1f;

        // Build the drop root GameObject identically to Pickup_Stone_Prefab / Pickup_Rock_Prefab
        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject visual = Object.Instantiate(fbxSource, root.transform);
        visual.name = "VisualModel";
        visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        visual.transform.localScale = Vector3.one * scale;

        if (PrefabUtility.IsPartOfPrefabInstance(visual))
        {
            PrefabUtility.UnpackPrefabInstanceAndReturnNewOutermostRoots(visual, PrefabUnpackMode.Completely);
        }

        // Apply material and ensure all renderers are visible
        foreach (Transform child in visual.GetComponentsInChildren<Transform>(true))
        {
            child.gameObject.SetActive(true);
        }

        foreach (var mr in visual.GetComponentsInChildren<MeshRenderer>(true))
        {
            mr.enabled = true;
            Material[] mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            mr.sharedMaterials = mats;

            // Remove any colliders on visual children
            Collider col = mr.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }

        // Trigger sphere collider for [E] interaction prompt
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.center = new Vector3(0f, 0.25f, 0f);
        sc.radius = 1.4f;

        // WorldPickup: exactly 1 item per pickup
        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;

        // NO DropBobAnimation — drops sit grounded cleanly on the terrain!

        // Save to Assets/Prefabs/Environment and Assets/Resources/DropPrefabs
        SavePrefab(root, prefabName);
        Object.DestroyImmediate(root);
    }

    private static void SavePrefab(GameObject root, string prefabName)
    {
        string savePath = $"{PREFABS_DIR}/{prefabName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, savePath);

        string resourcesDir = "Assets/Resources/DropPrefabs";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(resourcesDir))
            AssetDatabase.CreateFolder("Assets/Resources", "DropPrefabs");

        string shortName = prefabName.Replace("_Prefab", "");
        PrefabUtility.SaveAsPrefabAsset(root, $"{resourcesDir}/{shortName}.prefab");
    }

    private static Material GetOrCreateMat(string matName, Shader shader, Color color, float smoothness)
    {
        if (!AssetDatabase.IsValidFolder(MATERIALS_DIR))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials"))
                AssetDatabase.CreateFolder("Assets/Art", "Materials");
            AssetDatabase.CreateFolder("Assets/Art/Materials", "Environment");
        }

        string path = $"{MATERIALS_DIR}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = matName };
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Cull", 0f);
        mat.doubleSidedGI = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }
}
