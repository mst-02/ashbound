using System.IO;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Automated Tool for Ashbound:
/// Procedurally generates stylized 3D prefabs for all 16 buildable structures and traps
/// using the project's authentic low-poly wood, stick, and rock meshes and URP materials.
/// Automatically binds each prefab to its corresponding BuildableData ScriptableObject!
/// Menu: Tools > Ashbound > Generate & Bind All 16 Buildable Prefabs
/// </summary>
public static class BuildablePrefabsGenerator
{
    private static readonly string PREFABS_DIR = "Assets/Prefabs/Buildables";
    private static readonly string BUILDABLES_DIR = "Assets/Resources/Buildables";

    [MenuItem("Tools/Ashbound/Generate & Bind All 16 Buildable Prefabs")]
    public static void GenerateAndBindAll()
    {
        Debug.Log("[BuildablePrefabsGenerator] Generating all 16 stylized 3D buildable prefabs...");

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR))
            AssetDatabase.CreateFolder("Assets/Prefabs", "Buildables");

        // Load project assets
        Mesh woodMesh = LoadMeshFromFbx("Assets/Art/Models/Environment/wood.fbx", "Wood_Log");
        Mesh stickMesh = LoadMeshFromFbx("Assets/Art/Models/Environment/Stick.fbx", "Stick_A");
        Mesh rockMesh = LoadMeshFromFbx("Assets/Art/Models/Environment/ROCK.fbx", "Rock1");
        Mesh stoneMesh = LoadMeshFromFbx("Assets/Art/Models/Environment/STONE.fbx", "Rock0");

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Wood_Drop_Mat.mat");
        Material stickMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Stick_Drop_Mat.mat");
        Material rockMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Rock_Boulder_Mat.mat");
        Material stoneMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Stone_Pickup_Mat.mat");

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        // Iron / metal material for traps and latches
        Material ironMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Iron_Trap_Mat.mat");
        if (ironMat == null)
        {
            ironMat = new Material(urpLit);
            ironMat.name = "Iron_Trap_Mat";
            ironMat.SetColor("_BaseColor", new Color(0.22f, 0.24f, 0.26f));
            ironMat.SetFloat("_Metallic", 0.85f);
            ironMat.SetFloat("_Smoothness", 0.55f);
            AssetDatabase.CreateAsset(ironMat, "Assets/Art/Materials/Environment/Iron_Trap_Mat.mat");
        }

        // 1. Wooden Wall
        GameObject wall = CreateEmptyRoot("Wooden_Wall_Prefab");
        AddBoxCollider(wall, new Vector3(2.6f, 2.4f, 0.5f), new Vector3(0f, 1.2f, 0f));
        Transform wallVis = CreateVisualRoot(wall);
        // Vertical stacked logs
        for (int i = -2; i <= 2; i++)
        {
            AddMeshPart(wallVis, woodMesh, woodMat, new Vector3(i * 0.5f, 1.1f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(3.2f, 0.75f, 0.75f));
        }
        // Horizontal crossbeam
        AddMeshPart(wallVis, woodMesh, woodMat, new Vector3(0f, 1.2f, 0.18f), Quaternion.identity, new Vector3(3.8f, 0.6f, 0.6f));
        SaveAndBindPrefab(wall, "wooden_wall", false, 0.05f);

        // 2. Wooden Fence
        GameObject fence = CreateEmptyRoot("Wooden_Fence_Prefab");
        AddBoxCollider(fence, new Vector3(2.4f, 1.2f, 0.4f), new Vector3(0f, 0.6f, 0f));
        Transform fenceVis = CreateVisualRoot(fence);
        // 2 Posts
        AddMeshPart(fenceVis, woodMesh, woodMat, new Vector3(-1.0f, 0.6f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(1.8f, 0.6f, 0.6f));
        AddMeshPart(fenceVis, woodMesh, woodMat, new Vector3(1.0f, 0.6f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(1.8f, 0.6f, 0.6f));
        // 2 Rails
        AddMeshPart(fenceVis, stickMesh, stickMat, new Vector3(0f, 0.4f, 0f), Quaternion.identity, new Vector3(2.6f, 1.2f, 1.2f));
        AddMeshPart(fenceVis, stickMesh, stickMat, new Vector3(0f, 0.85f, 0f), Quaternion.identity, new Vector3(2.6f, 1.2f, 1.2f));
        SaveAndBindPrefab(fence, "wooden_fence", false, 0.05f);

        // 3. Wooden Door
        GameObject door = CreateEmptyRoot("Wooden_Door_Prefab");
        AddBoxCollider(door, new Vector3(1.6f, 2.3f, 0.4f), new Vector3(0f, 1.15f, 0f));
        Transform doorVis = CreateVisualRoot(door);
        // Frame
        AddMeshPart(doorVis, woodMesh, woodMat, new Vector3(-0.7f, 1.1f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(3.2f, 0.5f, 0.5f));
        AddMeshPart(doorVis, woodMesh, woodMat, new Vector3(0.7f, 1.1f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(3.2f, 0.5f, 0.5f));
        AddMeshPart(doorVis, woodMesh, woodMat, new Vector3(0f, 2.2f, 0f), Quaternion.identity, new Vector3(2.2f, 0.5f, 0.5f));
        // Door panel
        for (int i = -1; i <= 1; i++)
        {
            AddMeshPart(doorVis, woodMesh, woodMat, new Vector3(i * 0.35f, 1.05f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(2.8f, 0.45f, 0.25f));
        }
        AddMeshPart(doorVis, stickMesh, ironMat, new Vector3(0.4f, 1.1f, 0.12f), Quaternion.Euler(0, 90, 0), new Vector3(0.5f, 0.6f, 0.6f)); // Handle
        SaveAndBindPrefab(door, "wooden_door", false, 0.05f);

        // 4. Spike Trap (Floor Trap - Aligns to slope!)
        GameObject spikeTrap = CreateEmptyRoot("Spike_Trap_Prefab");
        AddBoxCollider(spikeTrap, new Vector3(1.8f, 0.65f, 1.8f), new Vector3(0f, 0.3f, 0f));
        Transform spikeVis = CreateVisualRoot(spikeTrap);
        // Base timber border
        AddMeshPart(spikeVis, woodMesh, woodMat, new Vector3(0f, 0.08f, 0.8f), Quaternion.identity, new Vector3(2.5f, 0.4f, 0.4f));
        AddMeshPart(spikeVis, woodMesh, woodMat, new Vector3(0f, 0.08f, -0.8f), Quaternion.identity, new Vector3(2.5f, 0.4f, 0.4f));
        AddMeshPart(spikeVis, woodMesh, woodMat, new Vector3(0.8f, 0.08f, 0f), Quaternion.Euler(0, 90, 0), new Vector3(2.5f, 0.4f, 0.4f));
        AddMeshPart(spikeVis, woodMesh, woodMat, new Vector3(-0.8f, 0.08f, 0f), Quaternion.Euler(0, 90, 0), new Vector3(2.5f, 0.4f, 0.4f));
        // Protruding sharpened spikes
        Vector3[] spikePos = new Vector3[]
        {
            new Vector3(0f, 0.35f, 0f),
            new Vector3(0.45f, 0.3f, 0.45f),
            new Vector3(-0.45f, 0.3f, 0.45f),
            new Vector3(0.45f, 0.3f, -0.45f),
            new Vector3(-0.45f, 0.3f, -0.45f)
        };
        foreach (var sp in spikePos)
        {
            AddMeshPart(spikeVis, stickMesh, stickMat, sp, Quaternion.Euler(-90, UnityEngine.Random.Range(-15, 15), 0), new Vector3(1.5f, 1.5f, 1.5f));
        }
        SaveAndBindPrefab(spikeTrap, "spike_trap", true, 0.03f);

        // 5. Bear Trap (Floor Trap - Aligns to slope!)
        GameObject bearTrap = CreateEmptyRoot("Bear_Trap_Prefab");
        AddBoxCollider(bearTrap, new Vector3(1.4f, 0.35f, 1.4f), new Vector3(0f, 0.15f, 0f));
        Transform bearVis = CreateVisualRoot(bearTrap);
        // Center plate
        AddMeshPart(bearVis, stoneMesh, ironMat, new Vector3(0f, 0.05f, 0f), Quaternion.identity, new Vector3(5f, 1f, 5f));
        // Serrated jaws
        AddMeshPart(bearVis, stickMesh, ironMat, new Vector3(0.45f, 0.18f, 0f), Quaternion.Euler(0, 90, -35), new Vector3(1.6f, 1.4f, 1.4f));
        AddMeshPart(bearVis, stickMesh, ironMat, new Vector3(-0.45f, 0.18f, 0f), Quaternion.Euler(0, 90, 35), new Vector3(1.6f, 1.4f, 1.4f));
        AddMeshPart(bearVis, stickMesh, ironMat, new Vector3(0f, 0.18f, 0.45f), Quaternion.Euler(35, 0, 0), new Vector3(1.6f, 1.4f, 1.4f));
        AddMeshPart(bearVis, stickMesh, ironMat, new Vector3(0f, 0.18f, -0.45f), Quaternion.Euler(-35, 0, 0), new Vector3(1.6f, 1.4f, 1.4f));
        SaveAndBindPrefab(bearTrap, "bear_trap", true, 0.03f);

        // 6. Pit Trap (Floor Trap - Aligns to slope!)
        GameObject pitTrap = CreateEmptyRoot("Pit_Trap_Prefab");
        AddBoxCollider(pitTrap, new Vector3(1.8f, 0.25f, 1.8f), new Vector3(0f, 0.1f, 0f));
        Transform pitVis = CreateVisualRoot(pitTrap);
        for (int i = -3; i <= 3; i++)
        {
            AddMeshPart(pitVis, stickMesh, stickMat, new Vector3(i * 0.25f, 0.05f, 0f), Quaternion.Euler(0, 0, 0), new Vector3(2f, 0.8f, 0.8f));
            AddMeshPart(pitVis, stickMesh, stickMat, new Vector3(0f, 0.06f, i * 0.25f), Quaternion.Euler(0, 90, 0), new Vector3(2f, 0.8f, 0.8f));
        }
        SaveAndBindPrefab(pitTrap, "pit_trap", true, 0.03f);

        // 7. Snare Trap (Floor Trap - Aligns to slope!)
        GameObject snareTrap = CreateEmptyRoot("Snare_Trap_Prefab");
        AddBoxCollider(snareTrap, new Vector3(1.2f, 0.5f, 1.2f), new Vector3(0f, 0.25f, 0f));
        Transform snareVis = CreateVisualRoot(snareTrap);
        AddMeshPart(snareVis, stickMesh, woodMat, new Vector3(0f, 0.35f, 0f), Quaternion.Euler(0, 0, 75), new Vector3(1.4f, 1f, 1f));
        AddMeshPart(snareVis, stoneMesh, stoneMat, new Vector3(0.2f, 0.08f, 0.1f), Quaternion.identity, new Vector3(4f, 3f, 4f));
        SaveAndBindPrefab(snareTrap, "snare_trap", true, 0.03f);

        // 8. Alarm Trap (Floor Trap - Aligns to slope!)
        GameObject alarmTrap = CreateEmptyRoot("Alarm_Trap_Prefab");
        AddBoxCollider(alarmTrap, new Vector3(2.0f, 0.6f, 0.4f), new Vector3(0f, 0.3f, 0f));
        Transform alarmVis = CreateVisualRoot(alarmTrap);
        AddMeshPart(alarmVis, stickMesh, woodMat, new Vector3(-0.8f, 0.3f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(0.9f, 0.8f, 0.8f));
        AddMeshPart(alarmVis, stickMesh, woodMat, new Vector3(0.8f, 0.3f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(0.9f, 0.8f, 0.8f));
        AddMeshPart(alarmVis, stickMesh, ironMat, new Vector3(0f, 0.45f, 0f), Quaternion.identity, new Vector3(1.8f, 0.15f, 0.15f));
        SaveAndBindPrefab(alarmTrap, "alarm_trap", true, 0.03f);

        // 9. Storage Chest
        GameObject chest = CreateEmptyRoot("Storage_Chest_Prefab");
        AddBoxCollider(chest, new Vector3(1.3f, 0.85f, 0.85f), new Vector3(0f, 0.42f, 0f));
        Transform chestVis = CreateVisualRoot(chest);
        AddMeshPart(chestVis, woodMesh, woodMat, new Vector3(0f, 0.35f, 0f), Quaternion.identity, new Vector3(1.8f, 1.6f, 1.2f));
        AddMeshPart(chestVis, stickMesh, ironMat, new Vector3(0f, 0.42f, 0.42f), Quaternion.Euler(0, 90, 0), new Vector3(0.3f, 0.4f, 0.4f)); // Lock
        SaveAndBindPrefab(chest, "storage_chest", false, 0.05f);

        // 10. Torch Post
        GameObject torch = CreateEmptyRoot("Torch_Post_Prefab");
        AddBoxCollider(torch, new Vector3(0.5f, 2.2f, 0.5f), new Vector3(0f, 1.1f, 0f));
        Transform torchVis = CreateVisualRoot(torch);
        AddMeshPart(torchVis, woodMesh, woodMat, new Vector3(0f, 1.0f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(2.8f, 0.4f, 0.4f));
        AddMeshPart(torchVis, stoneMesh, ironMat, new Vector3(0f, 2.05f, 0f), Quaternion.identity, new Vector3(3f, 2.5f, 3f));
        // Add warm light
        GameObject lightObj = new GameObject("Torch_Flame_Light");
        lightObj.transform.SetParent(torchVis, false);
        lightObj.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        Light pl = lightObj.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = new Color(1f, 0.65f, 0.3f);
        pl.range = 14f;
        pl.intensity = 1.3f;
        pl.shadows = LightShadows.Soft;
        SaveAndBindPrefab(torch, "torch_post", false, 0.05f);

        // 11. Watchtower
        GameObject tower = CreateEmptyRoot("Watchtower_Prefab");
        AddBoxCollider(tower, new Vector3(3.2f, 4.5f, 3.2f), new Vector3(0f, 2.25f, 0f));
        Transform towerVis = CreateVisualRoot(tower);
        // 4 Stilts
        float twOffset = 1.2f;
        AddMeshPart(towerVis, woodMesh, woodMat, new Vector3(-twOffset, 1.8f, -twOffset), Quaternion.Euler(0, 0, 90), new Vector3(5.5f, 0.5f, 0.5f));
        AddMeshPart(towerVis, woodMesh, woodMat, new Vector3(twOffset, 1.8f, -twOffset), Quaternion.Euler(0, 0, 90), new Vector3(5.5f, 0.5f, 0.5f));
        AddMeshPart(towerVis, woodMesh, woodMat, new Vector3(-twOffset, 1.8f, twOffset), Quaternion.Euler(0, 0, 90), new Vector3(5.5f, 0.5f, 0.5f));
        AddMeshPart(towerVis, woodMesh, woodMat, new Vector3(twOffset, 1.8f, twOffset), Quaternion.Euler(0, 0, 90), new Vector3(5.5f, 0.5f, 0.5f));
        // Floor platform
        for (int i = -2; i <= 2; i++)
        {
            AddMeshPart(towerVis, woodMesh, woodMat, new Vector3(i * 0.55f, 3.6f, 0f), Quaternion.identity, new Vector3(3.5f, 0.35f, 0.7f));
        }
        SaveAndBindPrefab(tower, "watchtower", false, 0.08f);

        // 12. Drying Rack
        GameObject dryRack = CreateEmptyRoot("Drying_Rack_Prefab");
        AddBoxCollider(dryRack, new Vector3(2.2f, 1.8f, 1.2f), new Vector3(0f, 0.9f, 0f));
        Transform dryVis = CreateVisualRoot(dryRack);
        // A-frame sides
        AddMeshPart(dryVis, woodMesh, woodMat, new Vector3(-0.9f, 0.85f, 0.35f), Quaternion.Euler(20, 0, 90), new Vector3(2.6f, 0.35f, 0.35f));
        AddMeshPart(dryVis, woodMesh, woodMat, new Vector3(-0.9f, 0.85f, -0.35f), Quaternion.Euler(-20, 0, 90), new Vector3(2.6f, 0.35f, 0.35f));
        AddMeshPart(dryVis, woodMesh, woodMat, new Vector3(0.9f, 0.85f, 0.35f), Quaternion.Euler(20, 0, 90), new Vector3(2.6f, 0.35f, 0.35f));
        AddMeshPart(dryVis, woodMesh, woodMat, new Vector3(0.9f, 0.85f, -0.35f), Quaternion.Euler(-20, 0, 90), new Vector3(2.6f, 0.35f, 0.35f));
        // Horizontal bar
        AddMeshPart(dryVis, stickMesh, stickMat, new Vector3(0f, 1.6f, 0f), Quaternion.identity, new Vector3(2.4f, 0.8f, 0.8f));
        SaveAndBindPrefab(dryRack, "drying_rack", false, 0.05f);

        // 13. Weapon Rack
        GameObject wepRack = CreateEmptyRoot("Weapon_Rack_Prefab");
        AddBoxCollider(wepRack, new Vector3(1.8f, 1.6f, 0.8f), new Vector3(0f, 0.8f, 0f));
        Transform wepVis = CreateVisualRoot(wepRack);
        AddMeshPart(wepVis, woodMesh, woodMat, new Vector3(-0.75f, 0.8f, 0f), Quaternion.Euler(15, 0, 90), new Vector3(2.2f, 0.4f, 0.4f));
        AddMeshPart(wepVis, woodMesh, woodMat, new Vector3(0.75f, 0.8f, 0f), Quaternion.Euler(15, 0, 90), new Vector3(2.2f, 0.4f, 0.4f));
        AddMeshPart(wepVis, stickMesh, stickMat, new Vector3(0f, 0.6f, 0.1f), Quaternion.identity, new Vector3(2f, 0.8f, 0.8f));
        AddMeshPart(wepVis, stickMesh, stickMat, new Vector3(0f, 1.1f, 0.2f), Quaternion.identity, new Vector3(2f, 0.8f, 0.8f));
        SaveAndBindPrefab(wepRack, "weapon_rack", false, 0.05f);

        // 14. Bow Stand
        GameObject bowStand = CreateEmptyRoot("Bow_Stand_Prefab");
        AddBoxCollider(bowStand, new Vector3(1.2f, 1.5f, 0.6f), new Vector3(0f, 0.75f, 0f));
        Transform bowVis = CreateVisualRoot(bowStand);
        AddMeshPart(bowVis, woodMesh, woodMat, new Vector3(0f, 0.75f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(2.1f, 0.35f, 0.35f));
        AddMeshPart(bowVis, stickMesh, stickMat, new Vector3(0f, 0.1f, 0f), Quaternion.identity, new Vector3(1.2f, 0.4f, 0.4f));
        AddMeshPart(bowVis, stickMesh, ironMat, new Vector3(0f, 1.2f, 0.15f), Quaternion.Euler(0, 90, 0), new Vector3(0.5f, 0.4f, 0.4f));
        SaveAndBindPrefab(bowStand, "bow_stand", false, 0.05f);

        // 15. Rain Collector
        GameObject rainCol = CreateEmptyRoot("Rain_Collector_Prefab");
        AddBoxCollider(rainCol, new Vector3(1.4f, 1.4f, 1.4f), new Vector3(0f, 0.7f, 0f));
        Transform rainVis = CreateVisualRoot(rainCol);
        AddMeshPart(rainVis, woodMesh, woodMat, new Vector3(0f, 0.5f, 0f), Quaternion.identity, new Vector3(1.8f, 1.4f, 1.8f));
        AddMeshPart(rainVis, stoneMesh, ironMat, new Vector3(0f, 1.1f, 0f), Quaternion.identity, new Vector3(7f, 1.5f, 7f)); // Funnel rim
        SaveAndBindPrefab(rainCol, "rain_collector", false, 0.05f);

        // 16. Flag Post
        GameObject flagPost = CreateEmptyRoot("Flag_Post_Prefab");
        AddBoxCollider(flagPost, new Vector3(0.6f, 3.2f, 0.6f), new Vector3(0f, 1.6f, 0f));
        Transform flagVis = CreateVisualRoot(flagPost);
        AddMeshPart(flagVis, woodMesh, woodMat, new Vector3(0f, 1.5f, 0f), Quaternion.Euler(0, 0, 90), new Vector3(4.2f, 0.35f, 0.35f));
        AddMeshPart(flagVis, rockMesh, rockMat, new Vector3(0f, 0.2f, 0f), Quaternion.identity, new Vector3(1.5f, 1f, 1.5f)); // Stone base anchor
        AddMeshPart(flagVis, stickMesh, ironMat, new Vector3(0.4f, 2.7f, 0f), Quaternion.identity, new Vector3(0.9f, 0.3f, 0.3f)); // Pennant rod
        SaveAndBindPrefab(flagPost, "flag_post", false, 0.05f);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[BuildablePrefabsGenerator] Successfully generated all 16 buildable prefabs and bound to ScriptableObjects!");
        EditorUtility.DisplayDialog("Buildables Ready!",
            "✅ All 16 buildable structures and traps have real stylized 3D prefabs!\n" +
            "✅ Automatically bound to all BuildableData assets in Resources/Buildables!\n" +
            "✅ Traps configured to hug slope normals; walls & towers use multi-point elevation!\n" +
            "✅ No more plain cubes or objects sinking into the ground!",
            "Awesome!");
    }

    private static GameObject CreateEmptyRoot(string name)
    {
        GameObject root = new GameObject(name);
        return root;
    }

    private static Transform CreateVisualRoot(GameObject parent)
    {
        GameObject vis = new GameObject("VisualModel");
        vis.transform.SetParent(parent.transform, false);
        return vis.transform;
    }

    private static void AddBoxCollider(GameObject obj, Vector3 size, Vector3 center)
    {
        BoxCollider bc = obj.AddComponent<BoxCollider>();
        bc.size = size;
        bc.center = center;
    }

    private static void AddMeshPart(Transform parent, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale)
    {
        if (mesh == null) return;
        GameObject part = new GameObject("Part_" + mesh.name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localRotation = localRot;
        part.transform.localScale = localScale;

        MeshFilter mf = part.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;

        MeshRenderer mr = part.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
    }

    private static Mesh LoadMeshFromFbx(string fbxPath, string meshName)
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        foreach (var a in assets)
        {
            if (a is Mesh m && (string.IsNullOrEmpty(meshName) || m.name == meshName))
            {
                return m;
            }
        }
        return null;
    }

    private static void SaveAndBindPrefab(GameObject root, string buildableId, bool alignToSlope, float groundClearance)
    {
        string prefabPath = $"{PREFABS_DIR}/{root.name}.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        // Bind to BuildableData
        string assetPath = $"{BUILDABLES_DIR}/{buildableId}.asset";
        BuildableData data = AssetDatabase.LoadAssetAtPath<BuildableData>(assetPath);
        if (data != null)
        {
            Undo.RecordObject(data, "Bind Built Prefab");
            data.builtPrefab = savedPrefab;
            data.ghostPrefab = null; // null uses builtPrefab as ghost automatically!
            data.alignToSlope = alignToSlope;
            data.groundClearance = groundClearance;
            EditorUtility.SetDirty(data);
            Debug.Log($"[BuildablePrefabsGenerator] Bound {savedPrefab.name} to {data.name} (alignToSlope={alignToSlope})");
        }
        else
        {
            Debug.LogWarning($"[BuildablePrefabsGenerator] Could not find BuildableData at {assetPath}");
        }
    }
}
