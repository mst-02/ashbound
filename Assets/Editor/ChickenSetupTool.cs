using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Sets up Chicken 1 and Chicken 2 assets into fully functional prefabs and populates the island:
/// - Imports and configures chicken1.fbx and chicken 2.fbx
/// - Applies high-quality URP Lit chicken materials (Feathers, Comb, Beak, Feet, Eyes)
/// - Configures CapsuleColliders and ChickenAI (3 hits to kill, [E] to harvest meat, realistic animations)
/// - Creates Chicken_Prefab1.prefab and Chicken_Prefab2.prefab in Assets/Prefabs/Environment/
/// - Populates the island grassy plains with a lively flock of both chicken types
/// - Safe auto-execution once on reload and 1-click Unity menu item
/// </summary>
[InitializeOnLoad]
public static class ChickenSetupTool
{
    private const string CHICKEN1_PATH = "Assets/Art/Models/Environment/chicken1.fbx";
    private const string CHICKEN2_PATH = "Assets/Art/Models/Environment/chicken 2.fbx";
    private const string CHICKEN_MEAT_PATH = "Assets/Art/Models/Environment/chicken meat.fbx";
    private const string FEATHER_PATH = "Assets/Art/Models/Environment/feather.fbx";
    private const string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private const string TEXTURES_DIR = "Assets/Art/Textures/Environment";
    private const string PREFABS_DIR = "Assets/Prefabs/Environment";
    private const string FLAG_FILE = "Temp/ChickenSetupDone.flag";

    static ChickenSetupTool()
    {
        EditorApplication.delayCall += AutoRunOnce;
    }

    private static void AutoRunOnce()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        if (File.Exists(FLAG_FILE)) return;

        Debug.Log("[ChickenSetupTool] Auto-setting up Chickens on domain reload...");
        ExecuteSetup();
        try { File.WriteAllText(FLAG_FILE, DateTime.Now.ToString()); } catch { }
    }

    [MenuItem("Tools/Ashbound/🐔 Setup Chickens & Populate Island")]
    public static void ExecuteSetupManual()
    {
        ExecuteSetup();
    }

    public static void ExecuteSetup()
    {
        Debug.Log("[ChickenSetupTool] Starting Chicken setup...");

        GameObject fbx1 = AssetDatabase.LoadAssetAtPath<GameObject>(CHICKEN1_PATH);
        if (fbx1 != null)
        {
            GameObject inst1 = UnityEngine.Object.Instantiate(fbx1);
            Renderer r1 = inst1.GetComponentInChildren<Renderer>();
            if (r1 != null)
            {
                Bounds b1 = r1.bounds;
                Debug.Log($"[ChickenSetupTool] >>> FBX 1 (chicken1) at scale 1: size={b1.size}, min={b1.min}, max={b1.max}");
            }
            UnityEngine.Object.DestroyImmediate(inst1);
        }

        GameObject fbx2 = AssetDatabase.LoadAssetAtPath<GameObject>(CHICKEN2_PATH);
        if (fbx2 != null)
        {
            GameObject inst2 = UnityEngine.Object.Instantiate(fbx2);
            Renderer r2 = inst2.GetComponentInChildren<Renderer>();
            if (r2 != null)
            {
                Bounds b2 = r2.bounds;
                Debug.Log($"[ChickenSetupTool] >>> FBX 2 (chicken 2) at scale 1: size={b2.size}, min={b2.min}, max={b2.max}");
            }
            UnityEngine.Object.DestroyImmediate(inst2);
        }

        // Ensure materials directory exists
        if (!Directory.Exists(PREFABS_DIR)) Directory.CreateDirectory(PREFABS_DIR);

        // Load ItemData
        ItemData cleanMeat = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/clean_meat.asset");
        if (cleanMeat == null)
        {
            Debug.LogWarning("[ChickenSetupTool] clean_meat.asset not found at path, searching...");
            string[] guids = AssetDatabase.FindAssets("clean_meat t:ItemData");
            if (guids.Length > 0)
            {
                cleanMeat = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        // Load Chicken Materials
        Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Body.mat");
        Material brownMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Brown.mat");
        Material featherDarkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_FeatherDark.mat");
        Material redMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Red.mat");
        Material beakMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Beak.mat");
        Material feetMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Feet.mat");
        Material eyeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Eye.mat");

        // 1. Setup Chicken Meat Material & Drop Prefab (using chicken meat.fbx)
        Material meatMat = SetupChickenMeatMaterial(brownMat != null ? brownMat.shader : Shader.Find("Universal Render Pipeline/Lit"));
        GameObject meatDropPrefab = BuildChickenMeatPrefab(cleanMeat, meatMat);

        // 2. Setup Feather Burst Prefab (using feather.fbx)
        GameObject featherBurstPrefab = BuildFeatherBurstPrefab(new Material[] { bodyMat, brownMat, featherDarkMat, redMat });

        GameObject whiteEggDrop = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS_DIR}/WhiteEgg_Drop.prefab");
        GameObject brownEggDrop = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS_DIR}/BrownEgg_Drop.prefab");

        // 3. Create / Configure Chicken 2 Prefab (Chubby Plump Chicken - ~0.76m height)
        // Submesh order for chicken 2.fbx: [0]=Feet, [1]=Body, [2]=Comb, [3]=Beak, [4]=Eye
        GameObject prefab2 = BuildChickenPrefab(
            "Chicken_Prefab2",
            CHICKEN2_PATH,
            new Vector3(0.40f, 0.40f, 0.40f), // Proportional realistic chicken size
            new Vector3(0f, 0.38f, 0f), // Lifts mesh so feet stand firmly on ground
            new Vector3(0f, 180f, 0f), // Flipped so head points forward in walk direction!
            new Material[] { feetMat, bodyMat, redMat, beakMat, eyeMat },
            cleanMeat,
            meatDropPrefab,
            featherBurstPrefab,
            whiteEggDrop,
            0.35f, 0.76f, new Vector3(0f, 0.38f, 0f)
        );

        // 4. Create / Configure Chicken 1 Prefab (Spotted/Brown Hen - ~0.76m height)
        // Submesh order for chicken1.fbx: [0]=Body, [1]=Comb, [2]=Beak, [3]=Feet, [4]=Wings, [5]=Eye
        GameObject prefab1 = BuildChickenPrefab(
            "Chicken_Prefab1",
            CHICKEN1_PATH,
            new Vector3(9.0f, 9.0f, 9.0f), // Proportional realistic chicken size
            new Vector3(0f, 0.325f, 0f), // Ground alignment placing feet flat on ground
            new Vector3(80f, 0f, 180f), // Upright standing pose with head forward and feet flat on ground!
            new Material[] { brownMat, feetMat, redMat, featherDarkMat, brownMat, eyeMat },
            cleanMeat,
            meatDropPrefab,
            featherBurstPrefab,
            brownEggDrop,
            0.30f, 0.75f, new Vector3(0f, 0.38f, 0f)
        );

        if (prefab1 != null && prefab2 != null)
        {
            PopulateIslandChickens(prefab1, prefab2);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[ChickenSetupTool] Chickens setup, Meat drop, Feather burst and island population complete!");
    }

    private static Material SetupChickenMeatMaterial(Shader urpLitShader)
    {
        string matPath = $"{MATERIALS_DIR}/Chicken_Meat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(urpLitShader ?? Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, matPath);
        }

        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TEXTURES_DIR}/Chicken_Meat_Palette.png");
        if (palette != null)
        {
            mat.SetTexture("_BaseMap", palette);
            mat.SetColor("_BaseColor", Color.white);
        }
        else
        {
            // Golden roast chicken meat color fallback
            mat.SetColor("_BaseColor", new Color(0.78f, 0.42f, 0.18f));
        }

        mat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject BuildChickenMeatPrefab(ItemData cleanMeat, Material meatMat)
    {
        string prefabPath = $"{PREFABS_DIR}/ChickenMeat_Drop.prefab";
        GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        GameObject root = new GameObject("ChickenMeat_Drop");
        root.tag = "Untagged";
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0) root.layer = interactLayer;

        // Visual child with chicken meat.fbx
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CHICKEN_MEAT_PATH);
        if (fbxAsset != null)
        {
            GameObject visual = UnityEngine.Object.Instantiate(fbxAsset, root.transform);
            visual.name = "VisualModel";
            // Scale and rotation: drumstick lying appetizingly on the ground
            visual.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            // Strip child colliders
            Collider[] childCols = visual.GetComponentsInChildren<Collider>(true);
            foreach (var c in childCols) UnityEngine.Object.DestroyImmediate(c);

            // Apply meat material
            Renderer[] rends = visual.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                if (meatMat != null)
                {
                    r.sharedMaterial = meatMat;
                }
            }
        }
        else
        {
            Debug.LogError($"[ChickenSetupTool] Could not load FBX model at {CHICKEN_MEAT_PATH}!");
        }

        // Trigger collider for [E] interaction
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.radius = 1.4f;
        sc.isTrigger = true;

        // Add WorldPickup
        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = cleanMeat;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        // Assign to clean_meat.asset
        if (cleanMeat != null)
        {
            cleanMeat.worldDropPrefab = savedPrefab;
            EditorUtility.SetDirty(cleanMeat);
        }

        Debug.Log($"[ChickenSetupTool] Created ChickenMeat_Drop prefab at {prefabPath}");
        return savedPrefab;
    }

    private static GameObject BuildFeatherBurstPrefab(Material[] featherMaterials)
    {
        string prefabPath = $"{PREFABS_DIR}/FeatherBurst_Prefab.prefab";

        GameObject root = new GameObject("FeatherBurst_Prefab");
        FeatherBurstEffect effect = root.AddComponent<FeatherBurstEffect>();
        effect.featherCount = 14;

        GameObject featherFbx = AssetDatabase.LoadAssetAtPath<GameObject>(FEATHER_PATH);
        if (featherFbx != null)
        {
            MeshFilter mf = featherFbx.GetComponentInChildren<MeshFilter>();
            if (mf != null) effect.featherMesh = mf.sharedMesh;
        }

        var validMats = new List<Material>();
        if (featherMaterials != null)
        {
            foreach (var m in featherMaterials)
            {
                if (m != null) validMats.Add(m);
            }
        }
        effect.featherMaterials = validMats.ToArray();

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        Debug.Log($"[ChickenSetupTool] Created FeatherBurst_Prefab at {prefabPath}");
        return savedPrefab;
    }

    private static GameObject BuildChickenPrefab(
        string prefabName,
        string modelFbxPath,
        Vector3 visualScale,
        Vector3 visualLocalPos,
        Vector3 visualRotEuler,
        Material[] materials,
        ItemData meatItem,
        GameObject meatDropPrefab,
        GameObject featherBurstPrefab,
        GameObject eggDropPrefab,
        float colRadius,
        float colHeight,
        Vector3 colCenter)
    {
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelFbxPath);
        if (fbxAsset == null)
        {
            Debug.LogError($"[ChickenSetupTool] Could not load FBX model at {modelFbxPath}!");
            return null;
        }

        // Create Root Object
        GameObject root = new GameObject(prefabName);
        root.tag = "Untagged";
        root.layer = LayerMask.NameToLayer("Default");

        // Instantiate Model as child
        GameObject visual = UnityEngine.Object.Instantiate(fbxAsset, root.transform);
        visual.name = "VisualModel";
        visual.transform.localPosition = visualLocalPos;
        visual.transform.localRotation = Quaternion.Euler(visualRotEuler);
        visual.transform.localScale = visualScale;

        // Strip any auto-generated colliders/animators from child
        Collider[] childCols = visual.GetComponentsInChildren<Collider>(true);
        foreach (var c in childCols) UnityEngine.Object.DestroyImmediate(c);

        // Apply materials to renderers
        Renderer[] rends = visual.GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            if (materials != null && materials.Length > 0)
            {
                Material[] assigned = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < assigned.Length; i++)
                {
                    assigned[i] = materials[Mathf.Min(i, materials.Length - 1)];
                }
                r.sharedMaterials = assigned;
            }
        }

        // Add Root CapsuleCollider
        CapsuleCollider col = root.AddComponent<CapsuleCollider>();
        col.radius = colRadius;
        col.height = colHeight;
        col.center = colCenter;

        // Add ChickenAI
        ChickenAI ai = root.AddComponent<ChickenAI>();
        ai.chickenName = prefabName.Contains("1") ? "Chicken (Spotted)" : "Chicken (Plump)";
        ai.maxHits = 3;
        ai.walkSpeed = 1.5f;
        ai.fleeSpeed = 4.2f;
        ai.visualModel = visual.transform;
        ai.meatItem = meatItem;
        ai.meatQuantity = 1;
        ai.meatDropPrefab = meatDropPrefab;
        ai.featherBurstPrefab = featherBurstPrefab;
        ai.eggDropPrefab = eggDropPrefab;
        ai.canLayEggs = true;
        ai.minEggLayInterval = 120f;
        ai.maxEggLayInterval = 240f;

        // Save as Prefab
        string prefabPath = $"{PREFABS_DIR}/{prefabName}.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        Debug.Log($"[ChickenSetupTool] Saved prefab to {prefabPath}");
        return savedPrefab;
    }

    private static void PopulateIslandChickens(GameObject chickenPrefab1, GameObject chickenPrefab2)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded) return;

        // Find or create container
        GameObject container = GameObject.Find("--- CHICKENS CONTAINER ---");
        if (container != null)
        {
            UnityEngine.Object.DestroyImmediate(container);
        }

        container = new GameObject("--- CHICKENS CONTAINER ---");

        // Island pasture coordinates (scattered around grassy regions near campfire, clearings, and gentle hillocks)
        Vector2[] spawnPositions = new Vector2[]
        {
            new Vector2(8f, 6f),
            new Vector2(14f, -4f),
            new Vector2(-6f, 15f),
            new Vector2(-15f, -8f),
            new Vector2(22f, 12f),
            new Vector2(-12f, 24f),
            new Vector2(18f, -18f),
            new Vector2(-22f, 8f),
            new Vector2(5f, -22f),
            new Vector2(-28f, -14f),
            new Vector2(26f, -10f),
            new Vector2(-18f, 32f)
        };

        int count = 0;
        for (int i = 0; i < spawnPositions.Length; i++)
        {
            Vector2 xz = spawnPositions[i];
            GameObject prefabToSpawn = (i % 2 == 0) ? chickenPrefab2 : chickenPrefab1;

            // Raycast down to find dry island terrain ground
            Ray ray = new Ray(new Vector3(xz.x, 80f, xz.y), Vector3.down);
            RaycastHit[] hits = Physics.RaycastAll(ray, 120f, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit bestHit = default;
            bool foundGround = false;
            float bestDist = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.collider.isTrigger) continue;
                string colName = h.collider.name.ToLower();
                if (colName.Contains("river") || colName.Contains("ocean") || colName.Contains("water") || colName.Contains("tree")) continue;

                if (h.point.y > 0.2f && h.distance < bestDist)
                {
                    bestDist = h.distance;
                    bestHit = h;
                    foundGround = true;
                }
            }

            if (foundGround)
            {
                GameObject chicken = (GameObject)PrefabUtility.InstantiatePrefab(prefabToSpawn, container.transform);
                chicken.name = $"Chicken_{(i % 2 == 0 ? "2" : "1")}_{i + 1:D2}";
                chicken.transform.position = bestHit.point;
                chicken.transform.rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

                count++;
            }
        }

        if (!EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[ChickenSetupTool] Successfully spawned {count} chickens across the island into '{container.name}'!");
    }
}

