using System.IO;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class SetupEggAssets
{
    private const string WHITE_EGG_FBX = "Assets/Art/Models/Environment/white egg.fbx";
    private const string BROWN_EGG_FBX = "Assets/Art/Models/Environment/brown egg.fbx";

    private const string WHITE_ICON_PATH = "Assets/Art/Textures/Items/white_egg_icon.png";
    private const string BROWN_ICON_PATH = "Assets/Art/Textures/Items/brown_egg_icon.png";

    private const string WHITE_MAT_PATH = "Assets/Art/Materials/Environment/White_Egg_Mat.mat";
    private const string BROWN_MAT_PATH = "Assets/Art/Materials/Environment/Brown_Egg_Mat.mat";

    private const string WHITE_ITEM_PATH = "Assets/ScriptableObjects/Items/white_egg.asset";
    private const string BROWN_ITEM_PATH = "Assets/ScriptableObjects/Items/brown_egg.asset";

    private const string WHITE_DROP_PREFAB = "Assets/Prefabs/Environment/WhiteEgg_Drop.prefab";
    private const string BROWN_DROP_PREFAB = "Assets/Prefabs/Environment/BrownEgg_Drop.prefab";

    private const string WHITE_HELD_PREFAB = "Assets/Prefabs/Items/WhiteEgg_Held_Prefab.prefab";
    private const string BROWN_HELD_PREFAB = "Assets/Prefabs/Items/BrownEgg_Held_Prefab.prefab";

    private const string CHICKEN1_PREFAB = "Assets/Prefabs/Environment/Chicken_Prefab1.prefab";
    private const string CHICKEN2_PREFAB = "Assets/Prefabs/Environment/Chicken_Prefab2.prefab";

    static SetupEggAssets()
    {
        EditorApplication.delayCall += AutoExecute;
    }

    private static void AutoExecute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        ExecuteBuild();
    }

    [MenuItem("Tools/Ashbound/🥚 Build Low-Poly Eggs & Chicken Drops")]
    public static void ExecuteBuildManual()
    {
        ExecuteBuild();
    }

    public static void ExecuteBuild()
    {
        Debug.Log("[EggAssetBuilder] === Starting Low-Poly Egg Setup ===");

        // 1. Force reimport of FBXs
        AssetDatabase.ImportAsset(WHITE_EGG_FBX, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(BROWN_EGG_FBX, ImportAssetOptions.ForceUpdate);

        // 2. Configure Icon Textures
        ConfigureIconTexture(WHITE_ICON_PATH);
        ConfigureIconTexture(BROWN_ICON_PATH);

        // 3. Materials
        Material whiteMat = GetOrCreateMaterial(WHITE_MAT_PATH, new Color(0.96f, 0.95f, 0.92f, 1.0f));
        Material brownMat = GetOrCreateMaterial(BROWN_MAT_PATH, new Color(0.58f, 0.35f, 0.18f, 1.0f));

        // 4. Load Models & Meshes
        GameObject whiteFbx = AssetDatabase.LoadAssetAtPath<GameObject>(WHITE_EGG_FBX);
        GameObject brownFbx = AssetDatabase.LoadAssetAtPath<GameObject>(BROWN_EGG_FBX);

        Mesh whiteMesh = ExtractMesh(whiteFbx);
        Mesh brownMesh = ExtractMesh(brownFbx);

        // 5. ItemData Assets
        Sprite whiteIcon = AssetDatabase.LoadAssetAtPath<Sprite>(WHITE_ICON_PATH);
        Sprite brownIcon = AssetDatabase.LoadAssetAtPath<Sprite>(BROWN_ICON_PATH);

        ItemData whiteItem = GetOrCreateEggItem(WHITE_ITEM_PATH, "white_egg", "White Egg", "A farm-fresh white egg laid by a white hen.", whiteIcon);
        ItemData brownItem = GetOrCreateEggItem(BROWN_ITEM_PATH, "brown_egg", "Brown Egg", "A farm-fresh speckled brown egg laid by a brown hen.", brownIcon);

        // 6. Held Prefabs
        GameObject whiteHeld = BuildHeldEggPrefab(WHITE_HELD_PREFAB, whiteMesh, whiteMat, "WhiteEgg_Held_Prefab");
        GameObject brownHeld = BuildHeldEggPrefab(BROWN_HELD_PREFAB, brownMesh, brownMat, "BrownEgg_Held_Prefab");

        // 7. Drop Prefabs
        GameObject whiteDrop = BuildDropEggPrefab(WHITE_DROP_PREFAB, whiteMesh, whiteMat, whiteItem, "WhiteEgg_Drop");
        GameObject brownDrop = BuildDropEggPrefab(BROWN_DROP_PREFAB, brownMesh, brownMat, brownItem, "BrownEgg_Drop");

        // Wire ItemData world drop prefabs
        whiteItem.worldDropPrefab = whiteDrop;
        brownItem.worldDropPrefab = brownDrop;
        EditorUtility.SetDirty(whiteItem);
        EditorUtility.SetDirty(brownItem);

        // 8. Update Chicken Prefabs
        UpdateChickenPrefab(CHICKEN1_PREFAB, brownDrop, "Spotted Brown Chicken");
        UpdateChickenPrefab(CHICKEN2_PREFAB, whiteDrop, "Plump White Chicken");

        // 9. Update Scene Instances
        UpdateSceneChickenInstances(brownDrop, whiteDrop);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[EggAssetBuilder] === Low-Poly Eggs & Chicken Drops Setup Complete! ===");
    }

    private static void ConfigureIconTexture(string path)
    {
        if (!File.Exists(path)) return;
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

    private static Material GetOrCreateMaterial(string path, Color baseColor)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Mesh ExtractMesh(GameObject fbx)
    {
        if (fbx == null) return null;
        MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>(true);
        return mf != null ? mf.sharedMesh : null;
    }

    private static ItemData GetOrCreateEggItem(string path, string itemId, string itemName, string desc, Sprite icon)
    {
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }
        item.itemId = itemId;
        item.itemName = itemName;
        item.description = desc;
        item.category = ItemCategory.Resource;
        item.maxStackSize = 99;
        item.isFuel = false;
        item.isConsumable = false; // Kept as pure inventory pickup item as requested
        if (icon != null) item.icon = icon;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static GameObject BuildHeldEggPrefab(string prefabPath, Mesh mesh, Material mat, string name)
    {
        GameObject root = new GameObject(name);
        MeshFilter mf = root.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[EggAssetBuilder] Saved {prefabPath}");
        return prefab;
    }

    private static GameObject BuildDropEggPrefab(string prefabPath, Mesh mesh, Material mat, ItemData item, string name)
    {
        GameObject root = new GameObject(name);

        MeshFilter mf = root.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;

        // Solid physical collider
        SphereCollider solidCol = root.AddComponent<SphereCollider>();
        solidCol.center = new Vector3(0f, 0.12f, 0f);
        solidCol.radius = 0.15f;
        solidCol.isTrigger = false;

        // Large interaction trigger for [E] / [F]
        SphereCollider triggerCol = root.AddComponent<SphereCollider>();
        triggerCol.center = new Vector3(0f, 0.12f, 0f);
        triggerCol.radius = 1.35f;
        triggerCol.isTrigger = true;

        // WorldPickup script
        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        // Rigidbody so it sits securely on island terrain
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[EggAssetBuilder] Saved {prefabPath}");
        return prefab;
    }

    private static void UpdateChickenPrefab(string prefabPath, GameObject eggDropPrefab, string label)
    {
        GameObject chickenPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (chickenPrefab == null) return;

        ChickenAI ai = chickenPrefab.GetComponent<ChickenAI>();
        if (ai != null)
        {
            ai.eggDropPrefab = eggDropPrefab;
            ai.canLayEggs = true;
            ai.minEggLayInterval = 120f;
            ai.maxEggLayInterval = 240f;
            EditorUtility.SetDirty(chickenPrefab);
            Debug.Log($"[EggAssetBuilder] Linked {eggDropPrefab.name} to {label} ({prefabPath})");
        }
    }

    private static void UpdateSceneChickenInstances(GameObject brownDrop, GameObject whiteDrop)
    {
        ChickenAI[] chickens = Object.FindObjectsByType<ChickenAI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int updated = 0;
        foreach (var c in chickens)
        {
            bool isChicken1 = (c.chickenName != null && c.chickenName.Contains("Spotted")) ||
                              c.gameObject.name.Contains("Chicken_1") ||
                              c.gameObject.name.Contains("Prefab1");
            c.eggDropPrefab = isChicken1 ? brownDrop : whiteDrop;
            c.canLayEggs = true;
            c.minEggLayInterval = 120f;
            c.maxEggLayInterval = 240f;
            EditorUtility.SetDirty(c.gameObject);
            updated++;
        }
        if (updated > 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
            Debug.Log($"[EggAssetBuilder] Updated {updated} ChickenAI instances in active scene.");
        }
    }
}

