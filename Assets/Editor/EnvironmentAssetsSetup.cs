using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sets up high quality URP materials and harvesting components on the new 3D Environment models
/// (TREE, TREE_1, TREE_2, ROCK, STONE), generates Prefabs, and scatters them across the Island
/// matching the 3 color biome zones and geological formations.
/// </summary>
public static class EnvironmentAssetsSetup
{
    private static readonly string PREFABS_DIR = "Assets/Prefabs/Environment";
    private static readonly string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private static readonly string MODELS_DIR = "Assets/Art/Models/Environment";
    private static readonly string ITEMS_DIR = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/Setup Environment Prefabs & Biomes")]
    public static void SetupPrefabsAndScatterIsland()
    {
        Debug.Log("[EnvironmentAssetsSetup] Starting environment prefabs setup...");

        // 1. Ensure Folders Exist
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Environment");
        if (!AssetDatabase.IsValidFolder(MATERIALS_DIR))
            AssetDatabase.CreateFolder("Assets/Art/Materials", "Environment");

        // Ensure Terrain.001_Color.png is marked isReadable for pixel color sampling
        string texPath = "Assets/Art/Textures/Environment/Terrain.001_Color.png";
        TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (ti != null && !ti.isReadable)
        {
            ti.isReadable = true;
            ti.SaveAndReimport();
        }

        // 2. Resolve URP Lit Shader
        Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLitShader == null) urpLitShader = Shader.Find("Universal Render Pipeline/Simple Lit");
        if (urpLitShader == null) urpLitShader = Shader.Find("Standard");

        // 3. Setup Materials
        Material barkLightMat = GetOrCreateColorMaterial("Bark_Light_Mat", urpLitShader, new Color(0.25f, 0.15f, 0.08f), 0.05f);
        Material leafSunMat = GetOrCreateColorMaterial("Leaf_Sun_Mat", urpLitShader, new Color(0.38f, 0.68f, 0.18f), 0.15f);

        Material barkDeepMat = GetOrCreateColorMaterial("Bark_Deep_Mat", urpLitShader, new Color(0.22f, 0.13f, 0.07f), 0.05f);
        Material leafDeepMat = GetOrCreateColorMaterial("Leaf_Deep_Mat", urpLitShader, new Color(0.12f, 0.44f, 0.15f), 0.15f);

        Material barkDarkMat = GetOrCreateColorMaterial("Bark_Dark_Mat", urpLitShader, new Color(0.09f, 0.06f, 0.04f), 0.05f);
        Material leafDarkMat = GetOrCreateColorMaterial("Leaf_Dark_Mat", urpLitShader, new Color(0.05f, 0.20f, 0.10f), 0.15f);

        Material rockBoulderMat = GetOrCreateColorMaterial("Rock_Boulder_Mat", urpLitShader, new Color(0.42f, 0.41f, 0.40f), 0.10f);
        Material stonePickupMat = GetOrCreateColorMaterial("Stone_Pickup_Mat", urpLitShader, new Color(0.50f, 0.48f, 0.46f), 0.12f);

        // 4. Load Resource ItemData Scriptables
        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/wood.asset");
        ItemData stickItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stick.asset");
        // dry_wood removed — game uses only 'wood' now
        ItemData stoneItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stone.asset");
        ItemData rockItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/rock.asset");
        ItemData coalItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/coal.asset");

        // 5. Load Model FBXs
        GameObject fbxTree0 = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/TREE.fbx");
        GameObject fbxTree1 = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/TREE_1.fbx");
        GameObject fbxTree2 = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/TREE_2.fbx");
        GameObject fbxRock = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/ROCK.fbx");
        GameObject fbxStone = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/STONE.fbx");
        GameObject fbxWood = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/wood.fbx");
        GameObject fbxStick = AssetDatabase.LoadAssetAtPath<GameObject>($"{MODELS_DIR}/Stick.fbx");

        if (fbxTree0 == null || fbxTree1 == null || fbxTree2 == null || fbxRock == null || fbxStone == null)
        {
            Debug.LogError("[EnvironmentAssetsSetup] Could not find one or more FBX models in " + MODELS_DIR);
            return;
        }

        // Materials for Wood and Stick pickups
        Material woodDropMat = GetOrCreateColorMaterial("Wood_Drop_Mat", urpLitShader, new Color(0.48f, 0.30f, 0.16f), 0.08f);
        Material stickDropMat = GetOrCreateColorMaterial("Stick_Drop_Mat", urpLitShader, new Color(0.55f, 0.38f, 0.20f), 0.06f);

        // Build Wood & Stick Drop Prefabs (built identically to Stone & Rock pickups)
        GameObject dropWoodPrefab = (fbxWood != null && woodItem != null)
            ? CreatePickupPrefab("Drop_Wood_Prefab", fbxWood, woodDropMat, woodItem, 1, 1.2f, 1.4f)
            : null;

        GameObject dropStickPrefab = (fbxStick != null && stickItem != null)
            ? CreatePickupPrefab("Drop_Stick_Prefab", fbxStick, stickDropMat, stickItem, 1, 1.2f, 1.4f)
            : null;

        // 6. BUILD PREFAB: Tree_Zone1 (Light Green / Oak scaled to match ~14m forest trees)
        GameObject tree0Prefab = CreateTreePrefab(
            "Tree_Zone1_Prefab", fbxTree0,
            new Material[] { barkLightMat, leafSunMat },
            TreeKind.Oak, 4,
            woodItem, 3,
            stickItem, 2,
            null, 0,
            new Vector3(0f, 6.75f, 0f), 0.6f, 13.5f,
            new Vector3(0f, 9.35f, 0f), 4.3f,
            245f
        );

        // 7. BUILD PREFAB: Tree_Zone2 (Medium Green)
        GameObject tree1Prefab = CreateTreePrefab(
            "Tree_Zone2_Prefab", fbxTree1,
            new Material[] { barkDeepMat, leafDeepMat },
            TreeKind.Birch, 6,
            woodItem, 5,
            stickItem, 3,
            woodItem, 1,
            new Vector3(0f, 7.0f, 0f), 0.85f, 14.0f,
            new Vector3(0f, 9.5f, 0f), 3.8f
        );

        // 8. BUILD PREFAB: Tree_Zone3 (Dark Green / Pine)
        GameObject tree2Prefab = CreateTreePrefab(
            "Tree_Zone3_Prefab", fbxTree2,
            new Material[] { barkDarkMat, leafDarkMat },
            TreeKind.Pine, 8,
            woodItem, 7,
            stickItem, 4,
            woodItem, 2,
            new Vector3(0f, 14.5f, 0f), 1.1f, 29.0f,
            new Vector3(0f, 18.0f, 0f), 4.6f
        );

        // 9. BUILD PREFAB: Rock_Boulder (Big Mining Rock)
        GameObject boulderPrefab = CreateBoulderPrefab(
            "Rock_Boulder_Prefab", fbxRock,
            rockBoulderMat,
            5,
            stoneItem, 4,
            rockItem, 2,
            coalItem, 1,
            6.0f
        );

        // 10. BUILD PREFAB: Pickup_Rock (Small Rock on Ground)
        GameObject pickupRockPrefab = CreatePickupPrefab(
            "Pickup_Rock_Prefab", fbxRock,
            rockBoulderMat,
            rockItem, 1,
            0.55f, 1.4f
        );

        // 11. BUILD PREFAB: Pickup_Stone (Loose Stone on Ground)
        GameObject pickupStonePrefab = CreatePickupPrefab(
            "Pickup_Stone_Prefab", fbxStone,
            stonePickupMat,
            stoneItem, 1,
            3.5f, 1.4f
        );

        // 12. Setup 3D Axe Model & Prefab
        SetupAxePrefab();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 13. Scatter on Island Scene
        ScatterOnIsland(tree0Prefab, tree1Prefab, tree2Prefab, boulderPrefab, pickupRockPrefab, pickupStonePrefab);

        Debug.Log("[EnvironmentAssetsSetup] Environment Prefabs & Biome Spawner successfully configured!");
    }

    private static Material GetOrCreateColorMaterial(string matName, Shader shader, Color color, float smoothness)
    {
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

        // Render Face: BOTH (Two-Sided / Cull Off) so leaves and bark are visible from both front and back
        mat.SetFloat("_Cull", 0f);
        if (mat.HasProperty("_DoubleSidedGI")) mat.SetFloat("_DoubleSidedGI", 1f);
        mat.doubleSidedGI = true;

        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateTreePrefab(
        string prefabName, GameObject fbxSource, Material[] materials,
        TreeKind kind, int hits,
        ItemData wood, int woodAmt,
        ItemData stick, int stickAmt,
        ItemData bonus, int bonusAmt,
        Vector3 colCenter, float colRadius, float colHeight,
        Vector3 canopyCenter, float canopyRadius,
        float visualScale = 100f)
    {
        string savePath = $"{PREFABS_DIR}/{prefabName}.prefab";

        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject visual = Object.Instantiate(fbxSource, root.transform);
        visual.name = "VisualModel";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        visual.transform.localScale = Vector3.one * visualScale; // FBX units to meters

        if (PrefabUtility.IsPartOfPrefabInstance(visual))
        {
            PrefabUtility.UnpackPrefabInstanceAndReturnNewOutermostRoots(visual, PrefabUnpackMode.Completely);
        }

        // Remove any hollow/concave MeshColliders so the player never gets stuck inside when jumping
        foreach (var col in visual.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(col);
        }

        MeshRenderer[] renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var mr in renderers)
        {
            if (materials != null && materials.Length > 0)
            {
                Material[] assigned = new Material[mr.sharedMaterials.Length];
                for (int i = 0; i < assigned.Length; i++)
                {
                    assigned[i] = materials[Mathf.Min(i, materials.Length - 1)];
                }
                mr.sharedMaterials = assigned;
            }
        }

        // Trunk solid collider
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.center = colCenter;
        cc.radius = colRadius;
        cc.height = colHeight;
        cc.direction = 1;

        // Canopy foliage solid collider: blocks player from penetrating leaves and catches axe hits on foliage
        SphereCollider canopyCol = root.AddComponent<SphereCollider>();
        canopyCol.center = canopyCenter;
        canopyCol.radius = canopyRadius;

        TreeGathering tg = root.AddComponent<TreeGathering>();
        tg.treeKind = kind;
        tg.hitsToDestroy = hits;
        tg.woodItemData = wood;
        tg.woodAmount = woodAmt;
        tg.stickItemData = stick;
        tg.stickAmount = stickAmt;
        tg.bonusItemData = bonus;
        tg.bonusAmount = bonusAmt;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateBoulderPrefab(
        string prefabName, GameObject fbxSource, Material material,
        int hits, ItemData stone, int stoneAmt,
        ItemData rock, int rockAmt,
        ItemData bonus, int bonusAmt, float visualScale)
    {
        string savePath = $"{PREFABS_DIR}/{prefabName}.prefab";

        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject visual = Object.Instantiate(fbxSource, root.transform);
        visual.name = "VisualModel";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        visual.transform.localScale = Vector3.one * visualScale;

        if (PrefabUtility.IsPartOfPrefabInstance(visual))
        {
            PrefabUtility.UnpackPrefabInstanceAndReturnNewOutermostRoots(visual, PrefabUnpackMode.Completely);
        }

        MeshRenderer[] renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var mr in renderers)
        {
            mr.sharedMaterial = material;
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                MeshCollider mc = mr.GetComponent<MeshCollider>();
                if (mc == null) mc = mr.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;
            }
        }

        StoneGathering sg = root.AddComponent<StoneGathering>();
        sg.hitsToDestroy = hits;
        sg.stoneItemData = stone;
        sg.stoneAmount = stoneAmt;
        sg.rockItemData = rock;
        sg.rockAmount = rockAmt;
        sg.bonusItemData = bonus;
        sg.bonusAmount = bonusAmt;
        sg.bonusDropChance = 0.5f;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreatePickupPrefab(
        string prefabName, GameObject fbxSource, Material material,
        ItemData item, int amount, float visualScale, float triggerRadius)
    {
        string savePath = $"{PREFABS_DIR}/{prefabName}.prefab";

        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        GameObject visual = Object.Instantiate(fbxSource, root.transform);
        visual.name = "VisualModel";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        visual.transform.localScale = Vector3.one * visualScale;

        if (PrefabUtility.IsPartOfPrefabInstance(visual))
        {
            PrefabUtility.UnpackPrefabInstanceAndReturnNewOutermostRoots(visual, PrefabUnpackMode.Completely);
        }

        MeshRenderer[] renderers = visual.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var mr in renderers)
        {
            mr.sharedMaterial = material;
            Collider existingCol = mr.GetComponent<Collider>();
            if (existingCol != null) Object.DestroyImmediate(existingCol);
        }

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.center = new Vector3(0f, 0.25f, 0f);
        sc.radius = triggerRadius;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = amount;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, savePath);

        // Also save to Resources/DropPrefabs for dynamic loading
        string resFolder = "Assets/Resources/DropPrefabs";
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(resFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "DropPrefabs");

        string shortName = prefabName.Replace("_Prefab", "");
        PrefabUtility.SaveAsPrefabAsset(root, $"{resFolder}/{shortName}.prefab");

        Object.DestroyImmediate(root);
        return prefab;
    }

    public static void ScatterOnIsland(
        GameObject tree0, GameObject tree1, GameObject tree2,
        GameObject boulder, GameObject pickupRock, GameObject pickupStone)
    {
        GameObject managersObj = GameObject.Find("Managers");
        if (managersObj == null) managersObj = new GameObject("Managers");
        managersObj.transform.position = Vector3.zero;
        managersObj.transform.rotation = Quaternion.identity;
        managersObj.transform.localScale = Vector3.one;

        TreeBiomeManager biomeManager = managersObj.GetComponent<TreeBiomeManager>();
        if (biomeManager == null)
        {
            biomeManager = managersObj.AddComponent<TreeBiomeManager>();
            Undo.RegisterCreatedObjectUndo(biomeManager, "Create TreeBiomeManager");
        }

        Undo.RecordObject(biomeManager, "Assign Biome Prefabs");
        biomeManager.treeType1Prefab = tree0;
        biomeManager.treeType2Prefab = tree1;
        biomeManager.treeType3Prefab = tree2;
        biomeManager.boulderPrefab = boulder;
        biomeManager.pickupRockPrefab = pickupRock;
        biomeManager.pickupStonePrefab = pickupStone;

        // Load terrain color texture
        Texture2D terrainTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Environment/Terrain.001_Color.png");
        if (terrainTex != null) biomeManager.terrainColorMap = terrainTex;

        // Find terrain collider
        MeshCollider[] allCols = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude);
        foreach (var c in allCols)
        {
            if (c.gameObject.name.Contains("Terrain"))
            {
                biomeManager.terrainCollider = c;
                break;
            }
        }

        // Execute procedural placement
        biomeManager.GenerateBiomes();
        EditorUtility.SetDirty(biomeManager);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }

    public static GameObject SetupAxePrefab()
    {
        return BuildNormalizedAxe.Build();
    }
}
