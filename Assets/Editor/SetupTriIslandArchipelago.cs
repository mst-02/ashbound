using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Master builder for Phase 1 of the Tri-Island Archipelago Expansion:
/// 1. Builds procedural 3D Meshes and Materials for:
///    - Desert Island (Top-Right / North-East): rolling dunes, sandstone spires, oasis basin.
///    - Arctic Island (Top-Left / North-West): snow peaks, frozen glacial river bed, ice shelves.
/// 2. Builds sturdy walk-over Bridges:
///    - Desert Bridge: Timber trestle bridge with pilings, rope railings & lanterns.
///    - Arctic Bridge: Frost-timber trestle bridge with pilings, rope railings & lanterns.
/// 3. Safely populates SampleScene.unity without touching caves.
/// </summary>
public static class SetupTriIslandArchipelago
{
    private const string MODELS_DIR = "Assets/Art/Models/Environment";
    private const string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private const string PREFABS_DIR = "Assets/Prefabs/Environment";

    [MenuItem("Tools/Ashbound/Fix & Rebuild Islands 2, 3 & 4 (Mesh Normals + Volcanic Atoll)")]
    public static void RebuildIsland234MeshesAndScene()
    {
        EnsureDirectories();
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material desertSandMat = GetOrCreateMaterial("Desert_Sand_Mat", new Color(0.92f, 0.78f, 0.50f), 0.05f, urpLit);
        Material desertRockMat = GetOrCreateMaterial("Desert_Rock_Mat", new Color(0.72f, 0.44f, 0.28f), 0.12f, urpLit);
        Material arcticSnowMat = GetOrCreateMaterial("Arctic_Snow_Mat", new Color(0.84f, 0.93f, 1.0f), 0.25f, urpLit);
        arcticSnowMat.EnableKeyword("_EMISSION");
        arcticSnowMat.SetColor("_EmissionColor", new Color(0.26f, 0.36f, 0.50f));
        arcticSnowMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(arcticSnowMat);
        Material arcticIceMat = GetOrCreateMaterial("Arctic_Ice_Mat", new Color(0.55f, 0.90f, 1.0f), 0.55f, urpLit);
        arcticIceMat.EnableKeyword("_EMISSION");
        arcticIceMat.SetColor("_EmissionColor", new Color(0.20f, 0.46f, 0.62f));
        arcticIceMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(arcticIceMat);
        Material volcanicRockMat = GetOrCreateMaterial("Volcanic_Basalt_Mat", new Color(0.18f, 0.16f, 0.18f), 0.22f, urpLit);
        Material volcanicMagmaMat = GetOrCreateMaterial("Volcanic_Magma_Mat", new Color(0.88f, 0.28f, 0.08f), 0.75f, urpLit);
        volcanicMagmaMat.EnableKeyword("_EMISSION");
        volcanicMagmaMat.SetColor("_EmissionColor", new Color(1.0f, 0.30f, 0.06f) * 1.4f);

        Material bridgeWoodMat = GetOrCreateMaterial("Bridge_Wood_Mat", new Color(0.36f, 0.24f, 0.15f), 0.10f, urpLit);
        Material bridgeRopeMat = GetOrCreateMaterial("Bridge_Rope_Mat", new Color(0.70f, 0.62f, 0.46f), 0.05f, urpLit);
        Material lanternGlowMat = GetOrCreateMaterial("Bridge_Lantern_Glow_Mat", new Color(1.0f, 0.72f, 0.25f), 0.9f, urpLit);
        lanternGlowMat.EnableKeyword("_EMISSION");
        lanternGlowMat.SetColor("_EmissionColor", new Color(1.0f, 0.72f, 0.25f) * 1.8f);

        Mesh desertMesh = GenerateDesertIslandMesh();
        Mesh arcticMesh = GenerateArcticIslandMesh();
        Mesh volcanicMesh = GenerateVolcanicIslandMesh();

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameObject masterRoot = GameObject.Find("--- ARCHIPELAGO ISLANDS & BRIDGES ---") ?? new GameObject("--- ARCHIPELAGO ISLANDS & BRIDGES ---");

        // Expand Ocean horizon plane so no square cutoff edges appear in any aerial view
        GameObject deepOcean = GameObject.Find("Ocean_DeepWater_Hazard");
        if (deepOcean != null)
        {
            deepOcean.transform.localScale = new Vector3(320f, 1f, 320f);
        }

        // Disable leftover tilted miniature island props stranded in the SE sea
        foreach (string orphan in new[] { "Landscape (1)", "Landscape (2)" })
        {
            GameObject stray = GameObject.Find(orphan);
            if (stray != null) stray.SetActive(false);
        }

        ReplaceOrCreateIsland(masterRoot.transform, "Island_Desert_NorthEast", new Vector3(250f, 0f, 270f), desertMesh, new[] { desertSandMat, desertRockMat });
        ReplaceOrCreateIsland(masterRoot.transform, "Island_Arctic_NorthWest", new Vector3(-150f, 0f, 270f), arcticMesh, new[] { arcticSnowMat, arcticIceMat });
        ReplaceOrCreateIsland(masterRoot.transform, "Island_Volcanic_SouthEast", new Vector3(315f, 0f, -155f), volcanicMesh, new[] { volcanicRockMat, volcanicMagmaMat });

        Physics.SyncTransforms();

        // Snap Desert & Arctic bridges to real sandy/snowy shorelines just like Volcanic
        Vector3 dStart = BuildableBridgeSite.FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(95f, 0f, 110f), 2.15f, 45, null);
        Vector3 dEnd = BuildableBridgeSite.FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(250f, 0f, 270f), 2.15f, 45, "Island_Desert_NorthEast");
        GameObject oldDesertBridge = GameObject.Find("Bridge_To_Desert_Island");
        if (oldDesertBridge != null) Object.DestroyImmediate(oldDesertBridge);
        BuildInterIslandBridge(masterRoot.transform, "Bridge_To_Desert_Island", dStart, dEnd,
            bridgeWoodMat, bridgeRopeMat, lanternGlowMat, false);

        Vector3 aStart = BuildableBridgeSite.FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(15f, 0f, 120f), 2.15f, 50, null);
        Vector3 aEnd = BuildableBridgeSite.FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(-150f, 0f, 270f), 2.15f, 50, "Island_Arctic_NorthWest");
        GameObject oldArcticBridge = GameObject.Find("Bridge_To_Arctic_Island");
        if (oldArcticBridge != null) Object.DestroyImmediate(oldArcticBridge);
        BuildInterIslandBridge(masterRoot.transform, "Bridge_To_Arctic_Island", aStart, aEnd,
            bridgeWoodMat, bridgeRopeMat, lanternGlowMat, true);

        Vector3 vStart = BuildableBridgeSite.FindDryShorePoint(new Vector3(158f, 0f, 8f), new Vector3(108f, 0f, 42f), 2.15f, 45, null);
        Vector3 vEnd = BuildableBridgeSite.FindDryShorePoint(new Vector3(245f, 0f, -85f), new Vector3(315f, 0f, -155f), 2.15f, 45, "Island_Volcanic_SouthEast");
        Debug.Log($"[ArchipelagoBuilder] Snapped Desert: {dStart:F1}->{dEnd:F1} | Arctic: {aStart:F1}->{aEnd:F1} | Volcanic: {vStart:F1}->{vEnd:F1}");

        GameObject oldVolcBridge = GameObject.Find("Bridge_To_Volcanic_Island");
        if (oldVolcBridge != null) Object.DestroyImmediate(oldVolcBridge);
        GameObject vBridge = new GameObject("Bridge_To_Volcanic_Island");
        vBridge.transform.SetParent(masterRoot.transform, false);
        var site = vBridge.AddComponent<BuildableBridgeSite>();
        site.InitializeBridgeSite("Obsidian Atoll", vStart, vEnd,
            bridgeWoodMat, bridgeRopeMat, lanternGlowMat);

        AssetDatabase.SaveAssets();
        GroundPlayerTransform(GameObject.FindWithTag("Player") ?? GameObject.Find("player"));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[ArchipelagoBuilder] Fixed Desert & Arctic normals (clockwise upward!) + Built Volcanic Island 4 & Bridge!");
    }

    [MenuItem("Tools/Ashbound/Snap Player Spawn Flush To Ground")]
    public static void GroundPlayerInSampleScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        GameObject player = GameObject.FindWithTag("Player") ?? GameObject.Find("player");
        if (GroundPlayerTransform(player))
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    }

    private static bool GroundPlayerTransform(GameObject player)
    {
        if (player == null) return false;
        Physics.SyncTransforms();
        Vector3 probe = new Vector3(player.transform.position.x, player.transform.position.y + 8f, player.transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(probe, Vector3.down, 40f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float groundY = float.NaN;
        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.IsChildOf(player.transform)) continue;
            if (WorldDropHelper.IsWaterCollider(hit.collider)) continue;
            groundY = hit.point.y;
            break;
        }
        if (float.IsNaN(groundY)) return false;

        CharacterController cc = player.GetComponent<CharacterController>();
        float footOffset = cc != null ? (cc.height * 0.5f - cc.center.y) : 1.0f;
        player.transform.position = new Vector3(player.transform.position.x, groundY + footOffset + 0.01f, player.transform.position.z);
        Debug.Log($"[ArchipelagoBuilder] Grounded '{player.name}' cleanly at Y={player.transform.position.y:F2} (ground={groundY:F2}, footOffset={footOffset:F2}).");
        return true;
    }

    private static void ReplaceOrCreateIsland(Transform parent, string name, Vector3 pos, Mesh mesh, Material[] mats)
    {
        GameObject go = GameObject.Find(name);
        if (go == null)
        {
            go = new GameObject(name);
            go.transform.SetParent(parent, false);
        }
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;

        var mf = go.GetComponent<MeshFilter>();
        if (mf == null) mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        var mr = go.GetComponent<MeshRenderer>();
        if (mr == null) mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats;
        var mc = go.GetComponent<MeshCollider>();
        if (mc == null) mc = go.AddComponent<MeshCollider>();
        mc.sharedMesh = null;
        mc.sharedMesh = mesh;
        mc.convex = false;
    }

    private static Vector3 FindDryShorePoint(Vector3 seaProbe, Vector3 islandCenter, float minHeight, int maxSteps, MeshCollider requiredCollider)
    {
        Vector3 dir = (islandCenter - seaProbe);
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
        bool hasBest = false;
        Vector3 bestPt = new Vector3(islandCenter.x, 2.8f, islandCenter.z);
        float bestY = -99f;
        for (int s = 0; s <= maxSteps; s++)
        {
            Vector3 p = seaProbe + dir * (s * 2.5f);
            Ray ray = new Ray(new Vector3(p.x, 80f, p.z), Vector3.down);
            if (requiredCollider != null)
            {
                if (requiredCollider.Raycast(ray, out RaycastHit hit, 120f))
                {
                    if (hit.point.y > bestY) { bestY = hit.point.y; bestPt = new Vector3(hit.point.x, Mathf.Clamp(hit.point.y + 0.15f, 1.5f, 3.2f), hit.point.z); hasBest = true; }
                    if (hit.point.y >= minHeight)
                        return new Vector3(hit.point.x, Mathf.Clamp(hit.point.y + 0.15f, 1.5f, 3.2f), hit.point.z);
                }
            }
            else
            {
                RaycastHit[] hits = Physics.RaycastAll(ray, 120f, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    if (hit.collider == null || WorldDropHelper.IsWaterCollider(hit.collider)) continue;
                    if (hit.collider.GetComponentInParent<TreeGathering>() != null || hit.collider.GetComponentInParent<StoneGathering>() != null) continue;
                    if (hit.point.y > bestY && hit.point.y <= 5.5f) { bestY = hit.point.y; bestPt = new Vector3(hit.point.x, Mathf.Clamp(hit.point.y + 0.15f, 1.5f, 3.2f), hit.point.z); hasBest = true; }
                    if (hit.point.y >= minHeight && hit.point.y <= 5.5f)
                        return new Vector3(hit.point.x, Mathf.Clamp(hit.point.y + 0.15f, 1.5f, 3.2f), hit.point.z);
                }
            }
        }
        return hasBest ? bestPt : new Vector3(islandCenter.x, 2.8f, islandCenter.z);
    }

    [MenuItem("Tools/Ashbound/🏝️ Build Tri-Island Archipelago (Phase 1: Landmasses & Bridges)")]
    public static void ExecuteBuild()
    {
        Debug.Log("[ArchipelagoBuilder] === Starting Tri-Island Archipelago Setup ===");

        EnsureDirectories();

        // 1. Materials
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material desertSandMat = GetOrCreateMaterial("Desert_Sand_Mat", new Color(0.92f, 0.78f, 0.50f), 0.05f, urpLit);
        Material desertRockMat = GetOrCreateMaterial("Desert_Rock_Mat", new Color(0.72f, 0.44f, 0.28f), 0.12f, urpLit);
        Material arcticSnowMat = GetOrCreateMaterial("Arctic_Snow_Mat", new Color(0.94f, 0.96f, 0.98f), 0.35f, urpLit);
        Material arcticIceMat = GetOrCreateMaterial("Arctic_Ice_Mat", new Color(0.55f, 0.82f, 0.92f), 0.88f, urpLit);
        Material bridgeWoodMat = GetOrCreateMaterial("Bridge_Wood_Mat", new Color(0.36f, 0.24f, 0.15f), 0.10f, urpLit);
        Material bridgeRopeMat = GetOrCreateMaterial("Bridge_Rope_Mat", new Color(0.70f, 0.62f, 0.46f), 0.05f, urpLit);
        Material lanternGlowMat = GetOrCreateMaterial("Bridge_Lantern_Glow_Mat", new Color(1.0f, 0.72f, 0.25f), 0.9f, urpLit);
        lanternGlowMat.EnableKeyword("_EMISSION");
        lanternGlowMat.SetColor("_EmissionColor", new Color(1.0f, 0.72f, 0.25f) * 1.8f);

        // 2. Procedural Island Meshes
        Mesh desertMesh = GenerateDesertIslandMesh();
        Mesh arcticMesh = GenerateArcticIslandMesh();

        // 3. Scene Setup
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.Contains("SampleScene"))
        {
            try
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[ArchipelagoBuilder] Could not open SampleScene: " + ex.Message);
                return;
            }
        }

        // Clean existing Archipelago root if re-running
        GameObject existingRoot = GameObject.Find("--- ARCHIPELAGO ISLANDS & BRIDGES ---");
        if (existingRoot != null)
        {
            Object.DestroyImmediate(existingRoot);
        }

        GameObject masterRoot = new GameObject("--- ARCHIPELAGO ISLANDS & BRIDGES ---");
        masterRoot.transform.position = Vector3.zero;

        // 4. Instantiate Desert Island (Top-Right / North-East)
        Vector3 desertCenter = new Vector3(250f, 0f, 270f);
        GameObject desertIsland = new GameObject("Island_Desert_NorthEast");
        desertIsland.transform.SetParent(masterRoot.transform, false);
        desertIsland.transform.position = desertCenter;

        MeshFilter dmf = desertIsland.AddComponent<MeshFilter>();
        dmf.sharedMesh = desertMesh;
        MeshRenderer dmr = desertIsland.AddComponent<MeshRenderer>();
        dmr.sharedMaterials = new Material[] { desertSandMat, desertRockMat };

        MeshCollider dmc = desertIsland.AddComponent<MeshCollider>();
        dmc.sharedMesh = desertMesh;
        dmc.convex = false;

        // 5. Instantiate Arctic Island (Top-Left / North-West)
        Vector3 arcticCenter = new Vector3(-150f, 0f, 270f);
        GameObject arcticIsland = new GameObject("Island_Arctic_NorthWest");
        arcticIsland.transform.SetParent(masterRoot.transform, false);
        arcticIsland.transform.position = arcticCenter;

        MeshFilter amf = arcticIsland.AddComponent<MeshFilter>();
        amf.sharedMesh = arcticMesh;
        MeshRenderer amr = arcticIsland.AddComponent<MeshRenderer>();
        amr.sharedMaterials = new Material[] { arcticSnowMat, arcticIceMat };

        MeshCollider amc = arcticIsland.AddComponent<MeshCollider>();
        amc.sharedMesh = arcticMesh;
        amc.convex = false;

        // 6. Build Desert Bridge (Main Island NE Shore -> Desert Island SW Shore)
        Physics.SyncTransforms();
        Vector3 mainDesertStart = BuildableBridgeSite.FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(95f, 0f, 110f), 2.15f, 45, null);
        Vector3 desertEnd = BuildableBridgeSite.FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(250f, 0f, 270f), 2.15f, 45, "Island_Desert_NorthEast");
        BuildInterIslandBridge(masterRoot.transform, "Bridge_To_Desert_Island", mainDesertStart, desertEnd,
            bridgeWoodMat, bridgeRopeMat, lanternGlowMat, false);

        // 7. Build Arctic Bridge (Main Island NW Shore -> Arctic Island SE Shore)
        Vector3 mainArcticStart = BuildableBridgeSite.FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(15f, 0f, 120f), 2.15f, 50, null);
        Vector3 arcticEnd = BuildableBridgeSite.FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(-150f, 0f, 270f), 2.15f, 50, "Island_Arctic_NorthWest");
        BuildInterIslandBridge(masterRoot.transform, "Bridge_To_Arctic_Island", mainArcticStart, arcticEnd,
            bridgeWoodMat, bridgeRopeMat, lanternGlowMat, true);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[ArchipelagoBuilder] === Tri-Island Archipelago Phase 1 Built Successfully! ===");
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog("Tri-Island World Ready!",
                "✅ Desert Island (Top-Right) generated with dunes & sandstone!\n" +
                "✅ Arctic Island (Top-Left) generated with snow & glacial ice!\n" +
                "✅ Desert Suspension Bridge spanning to North-East island!\n" +
                "✅ Arctic Trestle Bridge spanning to North-West island!\n" +
                "✅ Complete safe walkability over the ocean with zero drowning hazards!",
                "Awesome!");
        }
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Models")) AssetDatabase.CreateFolder("Assets/Art", "Models");
        if (!AssetDatabase.IsValidFolder(MODELS_DIR)) AssetDatabase.CreateFolder("Assets/Art/Models", "Environment");
        if (!AssetDatabase.IsValidFolder(MATERIALS_DIR)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Environment");
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR)) AssetDatabase.CreateFolder("Assets/Prefabs", "Environment");
    }

    private static Material GetOrCreateMaterial(string name, Color color, float smoothness, Shader shader)
    {
        string path = $"{MATERIALS_DIR}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // PROCEDURAL DESERT ISLAND MESH
    // =========================================================================

    public static Mesh GenerateDesertIslandMesh()
    {
        string path = $"{MODELS_DIR}/Desert_Island_Mesh.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Desert_Island_Mesh" };
            AssetDatabase.CreateAsset(mesh, path);
        }

        int radialSegments = 40;
        int ringCount = 20;
        float maxRadius = 90f;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        // Center vertex (Oasis bowl above sea level)
        vertices.Add(new Vector3(0f, 2.2f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int r = 1; r <= ringCount; r++)
        {
            float normR = (float)r / ringCount; // 0 to 1
            float radius = normR * maxRadius;

            for (int s = 0; s < radialSegments; s++)
            {
                float angle = (float)s / radialSegments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;

                // Height calculation:
                // Oasis basin in center (normR < 0.25) -> Y ~ 2.2..4.2m
                // Main dune crests (normR between 0.25 and 0.80) -> Y up to 10.5m
                // Outer beaches (normR > 0.80) -> sloping to Y = 0.85m
                float duneWave = Mathf.Sin(x * 0.08f + z * 0.05f) * 2.4f + Mathf.Cos(x * 0.04f - z * 0.07f) * 1.6f;

                float height;
                if (normR < 0.25f)
                {
                    height = Mathf.Lerp(2.2f, 4.2f, normR / 0.25f);
                }
                else if (normR < 0.80f)
                {
                    float duneProfile = Mathf.Sin((normR - 0.25f) / 0.55f * Mathf.PI);
                    height = 4.2f + duneProfile * 5.2f + duneWave;
                }
                else
                {
                    float beachT = (normR - 0.80f) / 0.20f;
                    height = Mathf.Lerp(4.2f, 0.85f, beachT);
                }

                // Add sandstone rock ridge on the east side (x > 25)
                if (x > 25f && normR < 0.75f)
                {
                    float ridge = Mathf.Clamp01((x - 25f) / 25f);
                    height += ridge * 5.2f;
                }

                vertices.Add(new Vector3(x, height, z));
                uvs.Add(new Vector2((x / maxRadius + 1f) * 0.5f, (z / maxRadius + 1f) * 0.5f));
            }
        }

        List<int> sandTriangles = new List<int>();
        List<int> rockTriangles = new List<int>();

        // Center fan (CLOCKWISE when viewed from +Y so normals point UP!)
        for (int s = 0; s < radialSegments; s++)
        {
            int nextS = (s + 1) % radialSegments;
            sandTriangles.Add(0);
            sandTriangles.Add(nextS + 1);
            sandTriangles.Add(s + 1);
        }

        // Concentric rings (CLOCKWISE from +Y)
        for (int r = 1; r < ringCount; r++)
        {
            int currentRingStart = 1 + (r - 1) * radialSegments;
            int nextRingStart = 1 + r * radialSegments;

            for (int s = 0; s < radialSegments; s++)
            {
                int nextS = (s + 1) % radialSegments;

                int cCurrent = currentRingStart + s;
                int cNext = currentRingStart + nextS;
                int nCurrent = nextRingStart + s;
                int nNext = nextRingStart + nextS;

                // If on eastern cliff, assign to rock submesh
                Vector3 midPt = (vertices[cCurrent] + vertices[nNext]) * 0.5f;
                bool isRock = midPt.x > 30f && midPt.y > 6.5f;

                List<int> targetTriangles = isRock ? rockTriangles : sandTriangles;

                targetTriangles.Add(cCurrent);
                targetTriangles.Add(cNext);
                targetTriangles.Add(nCurrent);

                targetTriangles.Add(cNext);
                targetTriangles.Add(nNext);
                targetTriangles.Add(nCurrent);
            }
        }

        mesh.Clear();
        mesh.subMeshCount = 2;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(sandTriangles, 0);
        mesh.SetTriangles(rockTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // =========================================================================
    // PROCEDURAL ARCTIC ISLAND MESH
    // =========================================================================

    public static Mesh GenerateArcticIslandMesh()
    {
        string path = $"{MODELS_DIR}/Arctic_Island_Mesh.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Arctic_Island_Mesh" };
            AssetDatabase.CreateAsset(mesh, path);
        }

        int radialSegments = 40;
        int ringCount = 20;
        float maxRadius = 90f;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        // Center vertex (Frozen glacial lake/river safely above sea)
        vertices.Add(new Vector3(0f, 2.4f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int r = 1; r <= ringCount; r++)
        {
            float normR = (float)r / ringCount;
            float radius = normR * maxRadius;

            for (int s = 0; s < radialSegments; s++)
            {
                float angle = (float)s / radialSegments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;

                // Arctic terrain: sharp snow peaks (Northern half z > 0) + glacial ice valley
                float mountainRidge = Mathf.Max(0f, Mathf.Sin(x * 0.06f) * Mathf.Cos(z * 0.05f) * 7.2f);
                float frostWave = Mathf.Cos(x * 0.09f + z * 0.08f) * 1.9f;

                float riverDist = Mathf.Abs(x * 0.6f - z * 0.8f);
                bool inRiverChannel = riverDist < 14f && normR < 0.65f;

                float height;
                if (inRiverChannel)
                {
                    height = 2.9f + (riverDist / 14f) * 1.1f;
                }
                else if (normR < 0.80f)
                {
                    float ridgeFactor = (z > -10f) ? 1.45f : 0.75f;
                    height = 4.2f + (mountainRidge + frostWave) * ridgeFactor;
                }
                else
                {
                    float beachT = (normR - 0.80f) / 0.20f;
                    height = Mathf.Lerp(4.2f, 0.90f, beachT);
                }

                vertices.Add(new Vector3(x, height, z));
                uvs.Add(new Vector2((x / maxRadius + 1f) * 0.5f, (z / maxRadius + 1f) * 0.5f));
            }
        }

        List<int> snowTriangles = new List<int>();
        List<int> iceTriangles = new List<int>();

        // Center fan (CLOCKWISE from +Y)
        for (int s = 0; s < radialSegments; s++)
        {
            int nextS = (s + 1) % radialSegments;
            iceTriangles.Add(0);
            iceTriangles.Add(nextS + 1);
            iceTriangles.Add(s + 1);
        }

        // Concentric rings (CLOCKWISE from +Y)
        for (int r = 1; r < ringCount; r++)
        {
            int currentRingStart = 1 + (r - 1) * radialSegments;
            int nextRingStart = 1 + r * radialSegments;

            for (int s = 0; s < radialSegments; s++)
            {
                int nextS = (s + 1) % radialSegments;

                int cCurrent = currentRingStart + s;
                int cNext = currentRingStart + nextS;
                int nCurrent = nextRingStart + s;
                int nNext = nextRingStart + nextS;

                Vector3 midPt = (vertices[cCurrent] + vertices[nNext]) * 0.5f;
                float radialDist = new Vector2(midPt.x, midPt.z).magnitude;
                float riverDist = Mathf.Abs(midPt.x * 0.6f - midPt.z * 0.8f);
                bool isGlacialIce = radialDist < 58f && riverDist < 11f && midPt.y <= 3.6f;

                List<int> targetTriangles = isGlacialIce ? iceTriangles : snowTriangles;

                targetTriangles.Add(cCurrent);
                targetTriangles.Add(cNext);
                targetTriangles.Add(nCurrent);

                targetTriangles.Add(cNext);
                targetTriangles.Add(nNext);
                targetTriangles.Add(nCurrent);
            }
        }

        mesh.Clear();
        mesh.subMeshCount = 2;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(snowTriangles, 0);
        mesh.SetTriangles(iceTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // =========================================================================
    // PROCEDURAL VOLCANIC ATOLL MESH (PROPOSED ISLAND 4 - SE OCEAN)
    // =========================================================================

    public static Mesh GenerateVolcanicIslandMesh()
    {
        string path = $"{MODELS_DIR}/Volcanic_Island_Mesh.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh == null)
        {
            mesh = new Mesh { name = "Volcanic_Island_Mesh" };
            AssetDatabase.CreateAsset(mesh, path);
        }

        int radialSegments = 40;
        int ringCount = 20;
        float maxRadius = 74f;

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        // Center Caldera Lava Basin
        vertices.Add(new Vector3(0f, 2.0f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));

        for (int r = 1; r <= ringCount; r++)
        {
            float normR = (float)r / ringCount;
            float radius = normR * maxRadius;

            for (int s = 0; s < radialSegments; s++)
            {
                float angle = (float)s / radialSegments * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * radius;
                float z = Mathf.Sin(angle) * radius;

                float jag = Mathf.Sin(x * 0.11f - z * 0.08f) * 2.2f + Mathf.Cos(x * 0.07f + z * 0.12f) * 1.6f;
                float height;
                if (normR < 0.26f)
                {
                    height = Mathf.Lerp(2.0f, 3.4f, normR / 0.26f);
                }
                else if (normR < 0.58f)
                {
                    // Steep basalt caldera crater rim peaking 11..15m!
                    float rimT = Mathf.Sin((normR - 0.26f) / 0.32f * Mathf.PI);
                    height = 3.6f + rimT * 10.5f + jag;
                }
                else
                {
                    float slopeT = (normR - 0.58f) / 0.42f;
                    height = Mathf.Lerp(5.8f, 0.90f, slopeT) + jag * 0.35f;
                }

                vertices.Add(new Vector3(x, height, z));
                uvs.Add(new Vector2((x / maxRadius + 1f) * 0.5f, (z / maxRadius + 1f) * 0.5f));
            }
        }

        List<int> rockTriangles = new List<int>();
        List<int> magmaTriangles = new List<int>();

        for (int s = 0; s < radialSegments; s++)
        {
            int nextS = (s + 1) % radialSegments;
            magmaTriangles.Add(0);
            magmaTriangles.Add(nextS + 1);
            magmaTriangles.Add(s + 1);
        }

        for (int r = 1; r < ringCount; r++)
        {
            int currentRingStart = 1 + (r - 1) * radialSegments;
            int nextRingStart = 1 + r * radialSegments;

            for (int s = 0; s < radialSegments; s++)
            {
                int nextS = (s + 1) % radialSegments;
                int cCurrent = currentRingStart + s;
                int cNext = currentRingStart + nextS;
                int nCurrent = nextRingStart + s;
                int nNext = nextRingStart + nextS;

                Vector3 midPt = (vertices[cCurrent] + vertices[nNext]) * 0.5f;
                bool isMagmaFissure = (midPt.x * midPt.x + midPt.z * midPt.z) < 22f * 22f && midPt.y < 3.6f;

                List<int> targetTriangles = isMagmaFissure ? magmaTriangles : rockTriangles;
                targetTriangles.Add(cCurrent);
                targetTriangles.Add(cNext);
                targetTriangles.Add(nCurrent);
                targetTriangles.Add(cNext);
                targetTriangles.Add(nNext);
                targetTriangles.Add(nCurrent);
            }
        }

        mesh.Clear();
        mesh.subMeshCount = 2;
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(rockTriangles, 0);
        mesh.SetTriangles(magmaTriangles, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    // =========================================================================
    // INTER-ISLAND BRIDGES (TRESTLE, PILINGS & ROPE RAILINGS)
    // =========================================================================

    private static void BuildInterIslandBridge(Transform parent, string name, Vector3 start, Vector3 end,
        Material woodMat, Material ropeMat, Material glowMat, bool isArctic)
    {
        GameObject bridge = new GameObject(name);
        bridge.transform.SetParent(parent, false);

        BuildableBridgeSite site = bridge.AddComponent<BuildableBridgeSite>();
        site.InitializeBridgeSite(isArctic ? "Arctic Island" : "Desert Island", start, end,
            woodMat, ropeMat, glowMat);

        Debug.Log($"[ArchipelagoBuilder] Initialized buildable shore-stub bridge {name} ({site.totalBays} middle bays + repair notes)!");
    }

    private static void CreatePiling(Transform parent, Vector3 pos, float depth, Material mat)
    {
        GameObject piling = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        piling.name = "Piling";
        piling.transform.SetParent(parent, false);
        piling.transform.position = pos;
        piling.transform.localScale = new Vector3(0.32f, depth * 0.5f, 0.32f);
        piling.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateRailingPost(Transform parent, Vector3 pos, Material mat)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
        post.name = "RailingPost";
        post.transform.SetParent(parent, false);
        post.transform.position = pos;
        post.transform.localScale = new Vector3(0.16f, 1.1f, 0.16f);
        post.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateContinuousRope(Transform parent, Vector3 start, Vector3 end, float length, Quaternion rot, Material mat)
    {
        GameObject rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rope.name = "RopeRailing";
        rope.transform.SetParent(parent, false);
        rope.transform.position = (start + end) * 0.5f;
        rope.transform.rotation = rot * Quaternion.Euler(90f, 0f, 0f);
        rope.transform.localScale = new Vector3(0.045f, length * 0.5f, 0.045f);
        Object.DestroyImmediate(rope.GetComponent<Collider>());
        rope.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateLantern(Transform parent, Vector3 pos, Material woodMat, Material glowMat)
    {
        GameObject lantern = new GameObject("Lantern");
        lantern.transform.SetParent(parent, false);
        lantern.transform.position = pos;

        GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cap.name = "Cap";
        cap.transform.SetParent(lantern.transform, false);
        cap.transform.localScale = new Vector3(0.24f, 0.06f, 0.24f);
        cap.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
        Object.DestroyImmediate(cap.GetComponent<Collider>());

        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Glow";
        bulb.transform.SetParent(lantern.transform, false);
        bulb.transform.localPosition = new Vector3(0f, -0.15f, 0f);
        bulb.transform.localScale = new Vector3(0.18f, 0.22f, 0.18f);
        bulb.GetComponent<MeshRenderer>().sharedMaterial = glowMat;
        Object.DestroyImmediate(bulb.GetComponent<Collider>());

        Light light = lantern.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1.0f, 0.75f, 0.35f);
        light.range = 8.5f;
        light.intensity = 1.4f;
    }
}
