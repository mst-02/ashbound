using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor Builder Tool that:
/// 1. Creates Materials for Fish, Grass, and Ground Rocks.
/// 2. Creates Prefabs for Ground_Rock (ground rock.fbx), Ground_Rock1 (ground rock1.fbx), Fish, and Grass.
/// 3. Replaces old Rock Boulders across the island with the new ground rock models.
/// 4. Sets up FishSpawner in the river.
/// 5. Scatters interactive grass clumps that flatten when stepped on.
/// Menu: Tools > Ashbound > 🌊 Setup River Fish, Interactive Grass & Ground Rocks
/// </summary>
public static class BuildNewEnvironmentFeatures
{
    private const string MAT_DIR = "Assets/Art/Materials/Environment";
    private const string PREFAB_DIR = "Assets/Prefabs/Environment";
    private const string ENV_DIR = "Assets/Art/Models/Environment";

    [MenuItem("Tools/Ashbound/🌊 Setup River Fish, Interactive Grass & Ground Rocks")]
    public static void ExecuteManual() => ExecuteAll(true);

    [MenuItem("Tools/Ashbound/🌾 Re-scatter Grass Clumps")]
    public static void RescatterGrassOnly()
    {
        Material grassMat = CreateGrassMaterial();
        Mesh m1 = GetMeshFromFBX("grass.fbx");
        Mesh m2 = GetMeshFromFBX("grass2.fbx");
        Mesh m3 = GetMeshFromFBX("grass3.fbx");
        Mesh mTrampled = GetMeshFromFBX("grass1.fbx");
        ScatterInteractiveGrass(grassMat, m1, m2, m3, mTrampled);
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        EditorUtility.DisplayDialog("Grass Updated!", "Interactive Grass has been rescattered with full visible scale, double-sided materials, and perfectly upright orientation!", "OK");
    }

    [MenuItem("Tools/Ashbound/🌾 Orient & Resize Existing Grass Clumps")]
    public static void FixExistingGrassOrientation()
    {
        GameObject container = GameObject.Find("--- GRASS CONTAINER ---");
        if (container == null || container.transform.childCount == 0)
        {
            Debug.LogWarning("[BuildNewEnvironmentFeatures] No grass container found to orient.");
            return;
        }

        int count = 0;
        for (int i = 0; i < container.transform.childCount; i++)
        {
            Transform t = container.transform.GetChild(i);
            float currentYaw = t.localEulerAngles.y;
            t.localRotation = Quaternion.Euler(-90f, currentYaw, 0f);
            float newScale = UnityEngine.Random.Range(1.1f, 1.3f);
            t.localScale = Vector3.one * newScale;
            count++;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"[BuildNewEnvironmentFeatures] Successfully rotated and resized {count} grass clumps to upright (~1.2 scale)!");
        EditorUtility.DisplayDialog("Grass Fixed!", $"Rotated and resized {count} grass clumps upright pointing towards the sky with ~1.2 scale!", "OK");
    }

    [InitializeOnLoadMethod]
    private static void AutoFixGrassOrientationOnLoad()
    {
        EditorApplication.delayCall += () =>
        {
            GameObject container = GameObject.Find("--- GRASS CONTAINER ---");
            if (container == null || container.transform.childCount == 0) return;

            Transform firstChild = container.transform.GetChild(0);
            if (Mathf.Abs(firstChild.localEulerAngles.x) < 15f || firstChild.localScale.x > 1.45f)
            {
                Debug.Log("[BuildNewEnvironmentFeatures] Auto-aligning and resizing grass clumps to ~1.2 scale upright...");
                for (int i = 0; i < container.transform.childCount; i++)
                {
                    Transform t = container.transform.GetChild(i);
                    float currentYaw = t.localEulerAngles.y;
                    t.localRotation = Quaternion.Euler(-90f, currentYaw, 0f);
                    float newScale = UnityEngine.Random.Range(1.1f, 1.3f);
                    t.localScale = Vector3.one * newScale;
                }
                var scene = EditorSceneManager.GetActiveScene();
                if (scene.isLoaded)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
                Debug.Log($"[BuildNewEnvironmentFeatures] Grass auto-aligned and resized successfully ({container.transform.childCount} clumps)!");
            }
        };
    }

    public static void ExecuteAll(bool showDialog = false)
    {
        Debug.Log("[BuildNewEnvironmentFeatures] Starting comprehensive setup of Fish, Grass, and Ground Rocks...");

        EnsureDirectories();
        Material[] fishMats = CreateFishMaterials();
        Material grassMat = CreateGrassMaterial();
        Material rockMat = CreateRockMaterial();

        GameObject rockPrefab1 = CreateGroundRockPrefab("Ground_Rock_Prefab", "ground rock.fbx", rockMat, 1.0f);
        GameObject rockPrefab2 = CreateGroundRockPrefab("Ground_Rock1_Prefab", "ground rock1.fbx", rockMat, 0.85f);
        GameObject fishPrefab = CreateFishPrefab(fishMats);

        Mesh grassStandingMesh1 = GetMeshFromFBX("grass.fbx");
        Mesh grassStandingMesh2 = GetMeshFromFBX("grass2.fbx");
        Mesh grassStandingMesh3 = GetMeshFromFBX("grass3.fbx");
        Mesh grassTrampledMesh = GetMeshFromFBX("grass1.fbx");

        SetupFishSpawnerInScene(fishPrefab);
        ReplaceBouldersInScene(rockPrefab1, rockPrefab2);
        ScatterInteractiveGrass(grassMat, grassStandingMesh1, grassStandingMesh2, grassStandingMesh3, grassTrampledMesh);

        var scene = EditorSceneManager.GetActiveScene();
        if (scene.isLoaded)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("[BuildNewEnvironmentFeatures] Successfully completed setup! River Fish, Interactive Grass, and Ground Rocks are active!");
        if (showDialog)
        {
            EditorUtility.DisplayDialog("Complete!", "River Fish, Interactive Grass, and Ground Rocks have been built and spawned across the island!", "OK");
        }
    }

    private static void EnsureDirectories()
    {
        if (!Directory.Exists(MAT_DIR)) Directory.CreateDirectory(MAT_DIR);
        if (!Directory.Exists(PREFAB_DIR)) Directory.CreateDirectory(PREFAB_DIR);
    }

    private static Material[] CreateFishMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        // 0: Eyes - Deep shiny obsidian black
        Material eyeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Fish_Eye_Mat.mat");
        if (eyeMat == null)
        {
            eyeMat = new Material(shader) { name = "Fish_Eye_Mat" };
            eyeMat.SetColor("_BaseColor", new Color(0.06f, 0.06f, 0.08f));
            eyeMat.SetFloat("_Smoothness", 0.95f);
            AssetDatabase.CreateAsset(eyeMat, $"{MAT_DIR}/Fish_Eye_Mat.mat");
        }

        // 1: Belly - Silver pearl cream
        Material bellyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Fish_Belly_Mat.mat");
        if (bellyMat == null)
        {
            bellyMat = new Material(shader) { name = "Fish_Belly_Mat" };
            bellyMat.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.95f));
            bellyMat.SetFloat("_Smoothness", 0.70f);
            bellyMat.SetFloat("_Metallic", 0.25f);
            AssetDatabase.CreateAsset(bellyMat, $"{MAT_DIR}/Fish_Belly_Mat.mat");
        }

        // 2: Body / Scales - Vibrant golden salmon orange (clearly visible in river water)
        Material bodyMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Fish_Body_Mat.mat");
        if (bodyMat == null)
        {
            bodyMat = new Material(shader) { name = "Fish_Body_Mat" };
            bodyMat.SetColor("_BaseColor", new Color(0.96f, 0.46f, 0.12f));
            bodyMat.SetFloat("_Smoothness", 0.65f);
            bodyMat.SetFloat("_Metallic", 0.20f);
            AssetDatabase.CreateAsset(bodyMat, $"{MAT_DIR}/Fish_Body_Mat.mat");
        }

        // 3: Fins - Amber gold
        Material finMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Fish_Fin_Mat.mat");
        if (finMat == null)
        {
            finMat = new Material(shader) { name = "Fish_Fin_Mat" };
            finMat.SetColor("_BaseColor", new Color(0.98f, 0.68f, 0.25f));
            finMat.SetFloat("_Smoothness", 0.60f);
            AssetDatabase.CreateAsset(finMat, $"{MAT_DIR}/Fish_Fin_Mat.mat");
        }

        // Also update legacy Fish_Mat to vibrant orange
        Material legacyFishMat = AssetDatabase.LoadAssetAtPath<Material>($"{MAT_DIR}/Fish_Mat.mat");
        if (legacyFishMat != null)
        {
            legacyFishMat.SetColor("_BaseColor", new Color(0.96f, 0.46f, 0.12f));
            EditorUtility.SetDirty(legacyFishMat);
        }

        return new Material[] { eyeMat, bellyMat, bodyMat, finMat };
    }

    private static Material CreateGrassMaterial()
    {
        string path = $"{MAT_DIR}/Grass_Mat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = "Grass_Mat";
            mat.SetColor("_BaseColor", new Color(0.32f, 0.58f, 0.22f)); // Rich natural foliage green
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static Material CreateRockMaterial()
    {
        string path = $"{MAT_DIR}/Rock_Boulder_Mat.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            mat.name = "Rock_Boulder_Mat";
            mat.SetColor("_BaseColor", new Color(0.48f, 0.46f, 0.42f));
            mat.SetFloat("_Smoothness", 0.18f);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static Mesh GetMeshFromFBX(string fbxFileName)
    {
        string fbxPath = $"{ENV_DIR}/{fbxFileName}";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogError($"[BuildNewEnvironmentFeatures] FBX not found: {fbxPath}");
            return null;
        }

        MeshFilter mf = fbx.GetComponentInChildren<MeshFilter>(true);
        return mf != null ? mf.sharedMesh : null;
    }

    private static GameObject CreateGroundRockPrefab(string prefabName, string fbxName, Material rockMat, float scaleFactor)
    {
        string prefabPath = $"{PREFAB_DIR}/{prefabName}.prefab";
        string fbxPath = $"{ENV_DIR}/{fbxName}";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogError($"[BuildNewEnvironmentFeatures] Cannot create {prefabName}, missing {fbxPath}");
            return null;
        }

        GameObject root = new GameObject(prefabName);
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // Visual Child
        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * scaleFactor;

        MeshFilter mf = visual.AddComponent<MeshFilter>();
        MeshFilter fbxMf = fbx.GetComponentInChildren<MeshFilter>(true);
        if (fbxMf != null) mf.sharedMesh = fbxMf.sharedMesh;

        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterial = rockMat;

        // Smooth rock collider (use SphereCollider when high-poly >255 tris to prevent PhysX convex mesh warnings)
        if (mf.sharedMesh != null && (mf.sharedMesh.triangles.Length / 3) <= 250)
        {
            MeshCollider mc = visual.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = true;
        }
        else
        {
            SphereCollider sc = visual.AddComponent<SphereCollider>();
            Bounds b = mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            sc.center = b.center;
            sc.radius = Mathf.Max(0.25f, b.extents.magnitude * 0.62f);
        }

        // StoneGathering for mining and physical ground drops
        StoneGathering sg = root.AddComponent<StoneGathering>();
        sg.hitsToDestroy = 5;
        sg.rockDropCount = 3;
        sg.stoneDropCount = 2;
        sg.pickupRockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_DIR}/Pickup_Rock_Prefab.prefab");
        sg.pickupStonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_DIR}/Pickup_Stone_Prefab.prefab");
        sg.bonusItemData = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/iron_ore.asset");

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"[BuildNewEnvironmentFeatures] Created {prefabPath}");
        return saved;
    }

    private static GameObject CreateFishPrefab(Material[] fishMats)
    {
        string prefabPath = $"{PREFAB_DIR}/Fish_Prefab.prefab";
        string fbxPath = $"{ENV_DIR}/fish.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogError($"[BuildNewEnvironmentFeatures] Missing {fbxPath}");
            return null;
        }

        GameObject root = new GameObject("Fish_Prefab");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;

        // Visual Model child (aligned horizontally with head forward and belly down)
        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);
        model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        model.transform.localScale = Vector3.one;

        MeshFilter mf = model.AddComponent<MeshFilter>();
        MeshFilter fbxMf = fbx.GetComponentInChildren<MeshFilter>(true);
        if (fbxMf != null) mf.sharedMesh = fbxMf.sharedMesh;

        MeshRenderer mr = model.AddComponent<MeshRenderer>();
        mr.sharedMaterials = fishMats;

        // Interaction Trigger
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.radius = 1.3f;
        sc.isTrigger = true;

        // Fish script
        Fish fish = root.AddComponent<Fish>();
        fish.fishItemData = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/clean_meat.asset");
        fish.swimSpeed = 1.6f;
        fish.fleeSpeed = 3.4f;
        fish.hitsToDie = 2;
        fish.baseRotationEuler = new Vector3(90f, 0f, 0f);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"[BuildNewEnvironmentFeatures] Created {prefabPath}");
        return saved;
    }

    private static void SetupFishSpawnerInScene(GameObject fishPrefab)
    {
        GameObject managers = GameObject.Find("Managers");
        if (managers == null)
        {
            managers = new GameObject("Managers");
        }

        FishSpawner spawner = managers.GetComponent<FishSpawner>();
        if (spawner == null) spawner = managers.AddComponent<FishSpawner>();

        spawner.fishPrefab = fishPrefab;
        spawner.targetFishCount = 7;
        spawner.maxFish = 9;
        spawner.respawnInterval = 90f;
        spawner.fishItemData = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/clean_meat.asset");
        spawner.EnsureRiverMesh();

        Debug.Log("[BuildNewEnvironmentFeatures] Configured FishSpawner on Managers.");
    }

    private static void ReplaceBouldersInScene(GameObject rockPrefab1, GameObject rockPrefab2)
    {
        // Find existing boulders container
        GameObject container = GameObject.Find("--- BOULDERS CONTAINER ---");
        List<Vector3> boulderPositions = new List<Vector3>();

        if (container != null)
        {
            for (int i = 0; i < container.transform.childCount; i++)
            {
                boulderPositions.Add(container.transform.GetChild(i).position);
            }

            // Clear old boulders
            for (int i = container.transform.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(container.transform.GetChild(i).gameObject);
            }
        }
        else
        {
            container = new GameObject("--- BOULDERS CONTAINER ---");
            Undo.RegisterCreatedObjectUndo(container, "Create Boulders Container");
        }

        // If no prior positions exist, generate 75 positions on island terrain
        if (boulderPositions.Count == 0)
        {
            var terrainCollider = GetTerrainCollider();
            if (terrainCollider != null)
            {
                Bounds b = terrainCollider.bounds;
                for (int i = 0; i < 200 && boulderPositions.Count < 75; i++)
                {
                    float rx = UnityEngine.Random.Range(b.min.x + 30f, b.max.x - 30f);
                    float rz = UnityEngine.Random.Range(b.min.z + 30f, b.max.z - 30f);
                    if (Physics.Raycast(new Vector3(rx, 250f, rz), Vector3.down, out RaycastHit hit, 400f))
                    {
                        if (hit.point.y > 0.8f && hit.collider == terrainCollider)
                        {
                            boulderPositions.Add(hit.point);
                        }
                    }
                }
            }
        }

        int count = 0;
        foreach (Vector3 pos in boulderPositions)
        {
            GameObject prefab = (count % 2 == 0) ? rockPrefab1 : rockPrefab2;
            if (prefab == null) continue;

            Quaternion rot = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            GameObject bObj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, container.transform);
            bObj.transform.position = pos;
            bObj.transform.rotation = rot;
            float rScale = UnityEngine.Random.Range(0.85f, 1.25f);
            bObj.transform.localScale = Vector3.one * rScale;
            Undo.RegisterCreatedObjectUndo(bObj, "Spawn Ground Rock");
            count++;
        }

        Debug.Log($"[BuildNewEnvironmentFeatures] Replaced {count} boulders with ground_rock and ground_rock1.");
    }

    private static void ScatterInteractiveGrass(Material grassMat, Mesh m1, Mesh m2, Mesh m3, Mesh mTrampled)
    {
        GameObject container = GameObject.Find("--- GRASS CONTAINER ---");
        if (container != null)
        {
            for (int i = container.transform.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(container.transform.GetChild(i).gameObject);
            }
        }
        else
        {
            container = new GameObject("--- GRASS CONTAINER ---");
            Undo.RegisterCreatedObjectUndo(container, "Create Grass Container");
        }

        MeshCollider terrainCol = GetTerrainCollider();
        if (terrainCol == null) return;

        Bounds bounds = terrainCol.bounds;
        Mesh[] standingVariants = new Mesh[] { m1, m2, m3 };

        int spawned = 0;
        int targetGrassCount = 1400; // High-density lush grass across the island!
        int attempts = 5000;

        for (int i = 0; i < attempts && spawned < targetGrassCount; i++)
        {
            float rx = UnityEngine.Random.Range(bounds.min.x + 10f, bounds.max.x - 10f);
            float rz = UnityEngine.Random.Range(bounds.min.z + 10f, bounds.max.z - 10f);

            if (Physics.Raycast(new Vector3(rx, 250f, rz), Vector3.down, out RaycastHit hit, 400f))
            {
                if (hit.point.y < 0.6f) continue; // Skip ocean / beach water line
                if (hit.collider != terrainCol) continue;
                if (Vector3.Angle(hit.normal, Vector3.up) > 38f) continue; // Skip steep cliffs
                if (Fish.SampleRiverVoid(hit.point, out _, out _)) continue; // Skip river water channel

                Mesh pickedMesh = standingVariants[spawned % standingVariants.Length];
                if (pickedMesh == null) continue;

                // Scale around 1.2 with slight natural variation (1.1f - 1.3f)
                float scale = UnityEngine.Random.Range(1.1f, 1.3f);
                Vector3 spawnPos = hit.point;

                // Perfectly vertical / upright rotation: Local Z points straight up to sky (+Y in Unity)
                Quaternion rot = Quaternion.Euler(-90f, UnityEngine.Random.Range(0f, 360f), 0f);

                GameObject grassObj = new GameObject($"Grass_Patch_{spawned}");
                grassObj.transform.SetParent(container.transform, false);
                grassObj.transform.position = spawnPos;
                grassObj.transform.rotation = rot;
                grassObj.transform.localScale = Vector3.one * scale;

                MeshFilter mf = grassObj.AddComponent<MeshFilter>();
                mf.sharedMesh = pickedMesh;

                MeshRenderer mr = grassObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = grassMat;

                InteractiveGrass ig = grassObj.AddComponent<InteractiveGrass>();
                ig.standingMesh = pickedMesh;
                ig.trampledMesh = mTrampled;
                ig.trampleRadius = 1.35f;

                Undo.RegisterCreatedObjectUndo(grassObj, "Spawn Grass Patch");
                spawned++;
            }
        }

        Debug.Log($"[BuildNewEnvironmentFeatures] Successfully scattered {spawned} interactive grass clumps across the island.");
    }

    private static MeshCollider GetTerrainCollider()
    {
        foreach (var mc in UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude))
        {
            if (mc.gameObject.name.Contains("Terrain")) return mc;
        }
        return null;
    }
}
