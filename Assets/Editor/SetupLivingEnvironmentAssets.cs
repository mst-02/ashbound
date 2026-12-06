using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Master builder tool for Ashbound Living Environment:
/// 1. Generates 3D Procedural Models:
///    - Apple 3D Mesh (indented cleft, stem, leaf with 3 submeshes)
///    - Berry Bush 3D Mesh (foliage cloud + separable berry clusters)
///    - Fallen Hollow Log 3D Mesh (hollow horizontal trunk with cut rings & bark)
/// 2. Generates crisp stylized icons: apple_icon.png & wild_berries_icon.png
/// 3. Builds ItemData ScriptableObjects (apple.asset & wild_berries.asset)
/// 4. Builds all Prefabs (Apple_Drop, Apple_Hanging, WildBerries_Drop, BerryBush_Prefab, FallenLog_Prefab)
/// 5. Injects hanging apples onto Oak Trees (Tree_Zone1_Prefab)
/// 6. Updates TreeBiomeManager to scatter Berry Bushes, Fallen Logs, and Ground Sticks across the island.
/// Menu: Tools > Ashbound > 🍎 Build Living Environment (Apples, Berries, Hollow Logs & Sticks)
/// </summary>
public static class SetupLivingEnvironmentAssets
{
    private const string MODELS_DIR = "Assets/Art/Models/Environment";
    private const string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private const string TEXTURES_DIR = "Assets/Art/Textures/Items";
    private const string ITEMS_DIR = "Assets/ScriptableObjects/Items";
    private const string PREFABS_DIR = "Assets/Prefabs/Environment";

    [MenuItem("Tools/Ashbound/🍎 Build Living Environment & Populate Island")]
    public static void ExecuteBuildAndPopulateScene()
    {
        ExecuteBuild();

        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.Contains("SampleScene"))
        {
            try
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[LivingEnvironment] Failed to open SampleScene: " + ex.Message);
                return;
            }
        }

        TreeBiomeManager tbm = Object.FindAnyObjectByType<TreeBiomeManager>();
        if (tbm != null)
        {
            Debug.Log("[LivingEnvironment] Populating island with fresh biomes, apple trees, bushes, logs & sticks...");
            tbm.EnsureContainers();
            tbm.EnsurePrefabsAndTerrain();
            tbm.ClearContainers();
            tbm.SpawnBiomes();

            EditorUtility.SetDirty(tbm);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"[LivingEnvironment] ✅ Scene populated successfully! Active trees: {tbm.GetActiveTreeCount()}");
        }
        else
        {
            Debug.LogWarning("[LivingEnvironment] TreeBiomeManager not found in scene!");
        }
    }

    [MenuItem("Tools/Ashbound/🍎 Build Living Environment Assets")]
    public static void ExecuteBuild()
    {
        Debug.Log("[LivingEnvironment] === Starting Living Environment Assets Setup ===");

        EnsureDirectories();

        // 1. Materials
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material appleSkinMat = GetOrCreateMaterial("Apple_Skin_Mat", new Color(0.88f, 0.12f, 0.12f), 0.45f, urpLit);
        Material appleStemMat = GetOrCreateMaterial("Apple_Stem_Mat", new Color(0.24f, 0.15f, 0.08f), 0.10f, urpLit);
        Material appleLeafMat = GetOrCreateMaterial("Apple_Leaf_Mat", new Color(0.22f, 0.62f, 0.15f), 0.20f, urpLit);

        Material bushFoliageMat = GetOrCreateMaterial("Bush_Foliage_Mat", new Color(0.24f, 0.52f, 0.18f), 0.15f, urpLit);
        Material bushBerryMat = GetOrCreateMaterial("Bush_Berry_Mat", new Color(0.28f, 0.22f, 0.72f), 0.55f, urpLit);

        Material fallenLogBarkMat = GetOrCreateMaterial("Fallen_Log_Bark_Mat", new Color(0.32f, 0.20f, 0.12f), 0.08f, urpLit);
        Material fallenLogEndsMat = GetOrCreateMaterial("Fallen_Log_Ends_Mat", new Color(0.55f, 0.42f, 0.26f), 0.12f, urpLit);

        // 2. Generate 3D Meshes
        Mesh appleMesh = GenerateAppleMesh();
        Mesh bushFoliageMesh = GenerateBushFoliageMesh();
        Mesh bushBerriesMesh = GenerateBushBerriesMesh();
        Mesh fallenLogMesh = GenerateFallenHollowLogMesh();

        // 3. Generate 2D Icons
        Sprite appleIcon = GenerateAppleIcon();
        Sprite berryIcon = GenerateWildBerriesIcon();

        // 4. Create ItemData Assets
        ItemData appleItem = GetOrCreateItem("apple", "Ripe Apple",
            "A crisp, sweet apple picked from an island oak tree. Restores hunger and health.",
            appleIcon, 15f, 25f, 30);

        ItemData berryItem = GetOrCreateItem("wild_berries", "Wild Berries",
            "Juicy wild forest berries gathered from a bush. A great lightweight snack.",
            berryIcon, 8f, 12f, 50);

        // 5. Build Drop Prefabs
        GameObject appleDropPrefab = BuildAppleDropPrefab(appleMesh, appleSkinMat, appleStemMat, appleLeafMat, appleItem);
        GameObject berryDropPrefab = BuildBerryDropPrefab(bushBerryMat, berryItem);

        appleItem.worldDropPrefab = appleDropPrefab;
        berryItem.worldDropPrefab = berryDropPrefab;
        EditorUtility.SetDirty(appleItem);
        EditorUtility.SetDirty(berryItem);

        // 6. Build Hanging Apple Prefab
        GameObject appleHangingPrefab = BuildAppleHangingPrefab(appleMesh, appleSkinMat, appleStemMat, appleLeafMat, appleItem);

        // 7. Build Berry Bush Prefab
        GameObject berryBushPrefab = BuildBerryBushPrefab(bushFoliageMesh, bushBerriesMesh, bushFoliageMat, bushBerryMat, berryItem);

        // 8. Build Fallen Hollow Log Prefab
        GameObject fallenLogPrefab = BuildFallenLogPrefab(fallenLogMesh, fallenLogBarkMat, fallenLogEndsMat);

        // 9. Attach Hanging Apples to Tree_Zone1_Prefab (Oak Apple Trees)
        AttachApplesToOakTreePrefab(appleHangingPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[LivingEnvironment] === Living Environment Assets Built Successfully! ===");
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog("Living Environment Ready!",
                "✅ Stylized 3D Apple Model & Hanging Apple Prefab created!\n" +
                "✅ Hanging apples attached to Oak Trees (Tree_Zone1)!\n" +
                "✅ Interactive Berry Bush Prefab created (Harvest & Regrowth)!\n" +
                "✅ Fallen Hollow Log Prefab created (Axe wood chops)!\n" +
                "✅ Apple & Wild Berries ItemData configured with icons!\n" +
                "✅ Ready for island population!",
                "Awesome!");
        }
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Models")) AssetDatabase.CreateFolder("Assets/Art", "Models");
        if (!AssetDatabase.IsValidFolder(MODELS_DIR)) AssetDatabase.CreateFolder("Assets/Art/Models", "Environment");
        if (!AssetDatabase.IsValidFolder(MATERIALS_DIR)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Environment");
        if (!AssetDatabase.IsValidFolder(TEXTURES_DIR)) AssetDatabase.CreateFolder("Assets/Art/Textures", "Items");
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
    // 3D MESH GENERATION
    // =========================================================================

    /// <summary>
    /// Generates an authentic stylized low-poly Apple:
    /// - Indented top cleft
    /// - Upper shoulder flare
    /// - Tapered lower body
    /// - 5-lobed bottom calyx indentation
    /// - Curved woody stem (Submesh 1)
    /// - Angled green leaf (Submesh 2)
    /// </summary>
    public static Mesh GenerateAppleMesh()
    {
        string savePath = $"{MODELS_DIR}/Apple_Mesh.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(savePath);
        if (m == null)
        {
            m = new Mesh();
            m.name = "Apple_Mesh";
        }
        else
        {
            m.Clear();
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        List<int> bodyTris = new List<int>();
        List<int> stemTris = new List<int>();
        List<int> leafTris = new List<int>();

        // 1. APPLE BODY (Lathe profile with 12 radial segments and 8 vertical rings)
        int segments = 12;
        // Profile points (radius, height): classic apple silhouette
        Vector2[] profile = new Vector2[]
        {
            new Vector2(0.015f,  0.13f),  // 0: Deep top stem cleft
            new Vector2(0.06f,   0.17f),  // 1: Cleft rim
            new Vector2(0.145f,  0.175f), // 2: Upper shoulder peak
            new Vector2(0.165f,  0.11f),  // 3: Upper belly bulge
            new Vector2(0.155f,  0.03f),  // 4: Mid body
            new Vector2(0.125f, -0.07f),  // 5: Lower taper
            new Vector2(0.075f, -0.14f),  // 6: Base curve
            new Vector2(0.02f,  -0.12f)   // 7: Recessed bottom calyx indentation
        };

        int bodyStart = verts.Count;
        for (int ring = 0; ring < profile.Length; ring++)
        {
            float r = profile[ring].x;
            float y = profile[ring].y;

            for (int seg = 0; seg < segments; seg++)
            {
                float angle = (float)seg / segments * Mathf.PI * 2f;
                // Add subtle natural organic 5-point lobing
                float lobe = 1f + 0.05f * Mathf.Cos(angle * 5f);
                float x = Mathf.Cos(angle) * r * lobe;
                float z = Mathf.Sin(angle) * r * lobe;

                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2((float)seg / segments, (float)ring / (profile.Length - 1)));
            }
        }

        // Body Quads / Triangles
        for (int ring = 0; ring < profile.Length - 1; ring++)
        {
            for (int seg = 0; seg < segments; seg++)
            {
                int nextSeg = (seg + 1) % segments;
                int current = bodyStart + ring * segments + seg;
                int next = bodyStart + ring * segments + nextSeg;
                int below = bodyStart + (ring + 1) * segments + seg;
                int belowNext = bodyStart + (ring + 1) * segments + nextSeg;

                bodyTris.Add(current);
                bodyTris.Add(next);
                bodyTris.Add(below);

                bodyTris.Add(next);
                bodyTris.Add(belowNext);
                bodyTris.Add(below);
            }
        }

        // Close top and bottom centers
        int topCenter = verts.Count;
        verts.Add(new Vector3(0f, 0.11f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int seg = 0; seg < segments; seg++)
        {
            int nextSeg = (seg + 1) % segments;
            bodyTris.Add(topCenter);
            bodyTris.Add(bodyStart + nextSeg);
            bodyTris.Add(bodyStart + seg);
        }

        int bottomCenter = verts.Count;
        verts.Add(new Vector3(0f, -0.10f, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        int lastRingStart = bodyStart + (profile.Length - 1) * segments;
        for (int seg = 0; seg < segments; seg++)
        {
            int nextSeg = (seg + 1) % segments;
            bodyTris.Add(bottomCenter);
            bodyTris.Add(lastRingStart + seg);
            bodyTris.Add(lastRingStart + nextSeg);
        }

        // 2. STEM (Curved woody cylinder emerging from cleft)
        int stemStart = verts.Count;
        int stemSegs = 5;
        Vector3[] stemPath = new Vector3[]
        {
            new Vector3(0f, 0.12f, 0f),
            new Vector3(0.01f, 0.17f, 0.005f),
            new Vector3(0.025f, 0.22f, 0.015f),
            new Vector3(0.04f, 0.25f, 0.025f)
        };
        float stemRadius = 0.014f;

        for (int i = 0; i < stemPath.Length; i++)
        {
            Vector3 center = stemPath[i];
            float r = stemRadius * (1f - i * 0.15f);
            for (int s = 0; s < stemSegs; s++)
            {
                float a = (float)s / stemSegs * Mathf.PI * 2f;
                verts.Add(center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                uvs.Add(new Vector2((float)s / stemSegs, (float)i / stemPath.Length));
            }
        }

        for (int i = 0; i < stemPath.Length - 1; i++)
        {
            for (int s = 0; s < stemSegs; s++)
            {
                int nextS = (s + 1) % stemSegs;
                int c = stemStart + i * stemSegs + s;
                int n = stemStart + i * stemSegs + nextS;
                int b = stemStart + (i + 1) * stemSegs + s;
                int bn = stemStart + (i + 1) * stemSegs + nextS;

                stemTris.Add(c); stemTris.Add(n); stemTris.Add(b);
                stemTris.Add(n); stemTris.Add(bn); stemTris.Add(b);
            }
        }

        // 3. LEAF (Small angled green leaf branching off the stem)
        int leafStart = verts.Count;
        Vector3 leafBase = stemPath[1] + new Vector3(0.005f, 0f, 0f);
        Vector3 leafMid = leafBase + new Vector3(0.045f, 0.02f, 0.015f);
        Vector3 leafTip = leafBase + new Vector3(0.085f, 0.01f, 0.025f);
        Vector3 leafLeft = leafMid + new Vector3(-0.01f, 0.01f, 0.035f);
        Vector3 leafRight = leafMid + new Vector3(0.01f, -0.01f, -0.035f);

        verts.Add(leafBase);  // 0
        verts.Add(leafLeft);  // 1
        verts.Add(leafMid);   // 2
        verts.Add(leafRight); // 3
        verts.Add(leafTip);   // 4

        uvs.Add(new Vector2(0f, 0.5f));
        uvs.Add(new Vector2(0.5f, 1f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        uvs.Add(new Vector2(0.5f, 0f));
        uvs.Add(new Vector2(1f, 0.5f));

        // Two-sided leaf tris
        // Front
        leafTris.Add(leafStart + 0); leafTris.Add(leafStart + 1); leafTris.Add(leafStart + 2);
        leafTris.Add(leafStart + 0); leafTris.Add(leafStart + 2); leafTris.Add(leafStart + 3);
        leafTris.Add(leafStart + 2); leafTris.Add(leafStart + 1); leafTris.Add(leafStart + 4);
        leafTris.Add(leafStart + 2); leafTris.Add(leafStart + 4); leafTris.Add(leafStart + 3);
        // Back
        leafTris.Add(leafStart + 2); leafTris.Add(leafStart + 1); leafTris.Add(leafStart + 0);
        leafTris.Add(leafStart + 3); leafTris.Add(leafStart + 2); leafTris.Add(leafStart + 0);
        leafTris.Add(leafStart + 4); leafTris.Add(leafStart + 1); leafTris.Add(leafStart + 2);
        leafTris.Add(leafStart + 3); leafTris.Add(leafStart + 4); leafTris.Add(leafStart + 2);

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.subMeshCount = 3;
        m.SetTriangles(bodyTris, 0);
        m.SetTriangles(stemTris, 1);
        m.SetTriangles(leafTris, 2);

        m.RecalculateNormals();
        m.RecalculateBounds();

        if (AssetDatabase.Contains(m))
        {
            EditorUtility.SetDirty(m);
        }
        else
        {
            AssetDatabase.CreateAsset(m, savePath);
        }
        return m;
    }

    /// <summary>
    /// Generates stylized low-poly bush foliage (organic clump cluster).
    /// </summary>
    public static Mesh GenerateBushFoliageMesh()
    {
        string savePath = $"{MODELS_DIR}/BerryBush_Foliage_Mesh.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(savePath);
        if (m == null)
        {
            m = new Mesh();
            m.name = "BerryBush_Foliage_Mesh";
        }
        else
        {
            m.Clear();
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        // Compose bush out of 5 overlapping stylized spheres
        Vector3[] clumpCenters = new Vector3[]
        {
            new Vector3(0f, 0.45f, 0f),       // Center main
            new Vector3(0.38f, 0.35f, 0.15f),  // Right
            new Vector3(-0.35f, 0.38f, -0.1f), // Left
            new Vector3(0.1f, 0.32f, 0.38f),   // Front
            new Vector3(-0.12f, 0.36f, -0.35f) // Back
        };
        float[] clumpRadii = new float[] { 0.48f, 0.38f, 0.36f, 0.34f, 0.35f };

        for (int c = 0; c < clumpCenters.Length; c++)
        {
            AddLowPolySphere(verts, tris, uvs, clumpCenters[c], clumpRadii[c], 7, 5);
        }

        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.SetUVs(0, uvs);
        m.RecalculateNormals();
        m.RecalculateBounds();

        if (AssetDatabase.Contains(m)) EditorUtility.SetDirty(m);
        else AssetDatabase.CreateAsset(m, savePath);
        return m;
    }

    /// <summary>
    /// Generates scattered berry fruit cluster spheres that rest on the bush surface.
    /// </summary>
    public static Mesh GenerateBushBerriesMesh()
    {
        string savePath = $"{MODELS_DIR}/BerryBush_Berries_Mesh.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(savePath);
        if (m == null)
        {
            m = new Mesh();
            m.name = "BerryBush_Berries_Mesh";
        }
        else
        {
            m.Clear();
        }

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        // Positions of berries peeking out across the bush
        Vector3[] berryPositions = new Vector3[]
        {
            new Vector3(0.25f, 0.65f, 0.18f),
            new Vector3(0.20f, 0.68f, 0.22f),
            new Vector3(0.32f, 0.62f, 0.16f),

            new Vector3(-0.28f, 0.58f, 0.22f),
            new Vector3(-0.22f, 0.62f, 0.28f),

            new Vector3(0.05f, 0.78f, 0.05f),
            new Vector3(-0.04f, 0.81f, -0.02f),
            new Vector3(0.08f, 0.82f, -0.08f),

            new Vector3(-0.45f, 0.42f, -0.05f),
            new Vector3(-0.42f, 0.46f, 0.08f),

            new Vector3(0.48f, 0.44f, 0.08f),
            new Vector3(0.44f, 0.48f, -0.06f),

            new Vector3(0.02f, 0.52f, 0.48f),
            new Vector3(-0.06f, 0.55f, 0.44f),

            new Vector3(0.12f, 0.50f, -0.45f),
            new Vector3(-0.08f, 0.54f, -0.42f)
        };

        for (int i = 0; i < berryPositions.Length; i++)
        {
            AddLowPolySphere(verts, tris, uvs, berryPositions[i], 0.045f, 5, 4);
        }

        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.SetUVs(0, uvs);
        m.RecalculateNormals();
        m.RecalculateBounds();

        if (AssetDatabase.Contains(m)) EditorUtility.SetDirty(m);
        else AssetDatabase.CreateAsset(m, savePath);
        return m;
    }

    /// <summary>
    /// Generates a horizontal hollow tree log with cut end rings and bark.
    /// </summary>
    public static Mesh GenerateFallenHollowLogMesh()
    {
        string savePath = $"{MODELS_DIR}/FallenHollowLog_Mesh.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(savePath);
        if (m == null)
        {
            m = new Mesh();
            m.name = "FallenHollowLog_Mesh";
        }
        else
        {
            m.Clear();
        }

        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> barkTris = new List<int>();
        List<int> endsTris = new List<int>();

        int radialSegments = 10;
        int lengthSegments = 6;
        float outerRadius = 0.38f;
        float innerRadius = 0.20f;
        float totalLength = 2.4f;

        // 1. OUTER BARK CYLINDER
        int outerStart = verts.Count;
        for (int l = 0; l <= lengthSegments; l++)
        {
            float z = -totalLength * 0.5f + (float)l / lengthSegments * totalLength;
            for (int r = 0; r < radialSegments; r++)
            {
                float a = (float)r / radialSegments * Mathf.PI * 2f;
                // Add natural organic bark irregularity
                float bump = 1f + 0.08f * Mathf.Sin(a * 4f) + 0.05f * Mathf.Cos(z * 3f);
                float x = Mathf.Cos(a) * outerRadius * bump;
                float y = Mathf.Sin(a) * outerRadius * bump + outerRadius * 0.85f; // rest on ground

                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2((float)r / radialSegments, (float)l / lengthSegments));
            }
        }

        for (int l = 0; l < lengthSegments; l++)
        {
            for (int r = 0; r < radialSegments; r++)
            {
                int nextR = (r + 1) % radialSegments;
                int c = outerStart + l * radialSegments + r;
                int n = outerStart + l * radialSegments + nextR;
                int b = outerStart + (l + 1) * radialSegments + r;
                int bn = outerStart + (l + 1) * radialSegments + nextR;

                barkTris.Add(c); barkTris.Add(n); barkTris.Add(b);
                barkTris.Add(n); barkTris.Add(bn); barkTris.Add(b);
            }
        }

        // 2. INNER HOLLOW TUNNEL
        int innerStart = verts.Count;
        for (int l = 0; l <= lengthSegments; l++)
        {
            float z = -totalLength * 0.5f + (float)l / lengthSegments * totalLength;
            for (int r = 0; r < radialSegments; r++)
            {
                float a = (float)r / radialSegments * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * innerRadius;
                float y = Mathf.Sin(a) * innerRadius + outerRadius * 0.85f;

                verts.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2((float)r / radialSegments, (float)l / lengthSegments));
            }
        }

        for (int l = 0; l < lengthSegments; l++)
        {
            for (int r = 0; r < radialSegments; r++)
            {
                int nextR = (r + 1) % radialSegments;
                int c = innerStart + l * radialSegments + r;
                int n = innerStart + l * radialSegments + nextR;
                int b = innerStart + (l + 1) * radialSegments + r;
                int bn = innerStart + (l + 1) * radialSegments + nextR;

                // Inward facing normals
                barkTris.Add(c); barkTris.Add(b); barkTris.Add(n);
                barkTris.Add(n); barkTris.Add(b); barkTris.Add(bn);
            }
        }

        // 3. CUT END CAPS (Connecting inner and outer cylinders)
        // Front End (z = -totalLength/2)
        int frontOuter = outerStart;
        int frontInner = innerStart;
        for (int r = 0; r < radialSegments; r++)
        {
            int nextR = (r + 1) % radialSegments;
            endsTris.Add(frontOuter + r);
            endsTris.Add(frontInner + r);
            endsTris.Add(frontOuter + nextR);

            endsTris.Add(frontOuter + nextR);
            endsTris.Add(frontInner + r);
            endsTris.Add(frontInner + nextR);
        }

        // Back End (z = totalLength/2)
        int backOuter = outerStart + lengthSegments * radialSegments;
        int backInner = innerStart + lengthSegments * radialSegments;
        for (int r = 0; r < radialSegments; r++)
        {
            int nextR = (r + 1) % radialSegments;
            endsTris.Add(backOuter + r);
            endsTris.Add(backOuter + nextR);
            endsTris.Add(backInner + r);

            endsTris.Add(backOuter + nextR);
            endsTris.Add(backInner + nextR);
            endsTris.Add(backInner + r);
        }

        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.subMeshCount = 2;
        m.SetTriangles(barkTris, 0);
        m.SetTriangles(endsTris, 1);

        m.RecalculateNormals();
        m.RecalculateBounds();

        if (AssetDatabase.Contains(m)) EditorUtility.SetDirty(m);
        else AssetDatabase.CreateAsset(m, savePath);
        return m;
    }

    private static void AddLowPolySphere(List<Vector3> verts, List<int> tris, List<Vector2> uvs, Vector3 center, float radius, int lonSegs, int latSegs)
    {
        int startIndex = verts.Count;

        for (int lat = 0; lat <= latSegs; lat++)
        {
            float v = (float)lat / latSegs;
            float phi = v * Mathf.PI;
            for (int lon = 0; lon <= lonSegs; lon++)
            {
                float u = (float)lon / lonSegs;
                float theta = u * Mathf.PI * 2f;

                float x = Mathf.Sin(phi) * Mathf.Cos(theta) * radius;
                float y = Mathf.Cos(phi) * radius;
                float z = Mathf.Sin(phi) * Mathf.Sin(theta) * radius;

                verts.Add(center + new Vector3(x, y, z));
                uvs.Add(new Vector2(u, v));
            }
        }

        for (int lat = 0; lat < latSegs; lat++)
        {
            for (int lon = 0; lon < lonSegs; lon++)
            {
                int current = startIndex + lat * (lonSegs + 1) + lon;
                int next = current + (lonSegs + 1);

                tris.Add(current);
                tris.Add(current + 1);
                tris.Add(next);

                tris.Add(current + 1);
                tris.Add(next + 1);
                tris.Add(next);
            }
        }
    }

    // =========================================================================
    // 2D ICONS GENERATION
    // =========================================================================

    private static Sprite GenerateAppleIcon()
    {
        string path = $"{TEXTURES_DIR}/apple_icon.png";
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];

        Color transparent = new Color(0, 0, 0, 0);
        Color appleRed = new Color(0.88f, 0.15f, 0.15f);
        Color appleHighlight = new Color(0.98f, 0.38f, 0.32f);
        Color stemBrown = new Color(0.35f, 0.20f, 0.10f);
        Color leafGreen = new Color(0.25f, 0.72f, 0.20f);

        Vector2 center = new Vector2(64f, 52f);
        float radius = 42f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = y * size + x;
                Vector2 pt = new Vector2(x, y);

                // Stem
                if (x >= 60 && x <= 67 && y >= 82 && y <= 112)
                {
                    float curveX = 64f + (y - 82f) * 0.2f;
                    if (Mathf.Abs(x - curveX) < 4f)
                    {
                        colors[idx] = stemBrown;
                        continue;
                    }
                }

                // Leaf
                Vector2 leafCenter = new Vector2(80f, 98f);
                if (Vector2.Distance(pt, leafCenter) < 16f && (x > 66 && y > 88))
                {
                    colors[idx] = leafGreen;
                    continue;
                }

                // Apple body
                float dx = (pt.x - center.x) / radius;
                float dy = (pt.y - center.y) / radius;

                // Indentation formula for apple cleft
                float rDist = Mathf.Sqrt(dx * dx + dy * dy);
                float appleFactor = 1f - 0.2f * Mathf.Cos(Mathf.Atan2(dy, dx) * 2f);
                if (dy > 0.4f) appleFactor += 0.25f * (dy - 0.4f);

                if (rDist < appleFactor)
                {
                    // Shading
                    float distFromHighlight = Vector2.Distance(pt, new Vector2(50f, 68f));
                    if (distFromHighlight < 14f)
                    {
                        colors[idx] = Color.Lerp(appleHighlight, appleRed, distFromHighlight / 14f);
                    }
                    else
                    {
                        colors[idx] = appleRed;
                    }
                }
                else
                {
                    colors[idx] = transparent;
                }
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite GenerateWildBerriesIcon()
    {
        string path = $"{TEXTURES_DIR}/wild_berries_icon.png";
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] colors = new Color[size * size];

        Color transparent = new Color(0, 0, 0, 0);
        Color berryBlue = new Color(0.25f, 0.20f, 0.72f);
        Color berryHighlight = new Color(0.45f, 0.40f, 0.90f);
        Color leafGreen = new Color(0.20f, 0.65f, 0.18f);

        Vector2[] berryCenters = new Vector2[]
        {
            new Vector2(50f, 48f),
            new Vector2(78f, 48f),
            new Vector2(64f, 74f)
        };
        float berryRadius = 22f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int idx = y * size + x;
                Vector2 pt = new Vector2(x, y);

                // Leaf at top
                if (Vector2.Distance(pt, new Vector2(64f, 96f)) < 20f && y > 82)
                {
                    colors[idx] = leafGreen;
                    continue;
                }

                bool inBerry = false;
                for (int b = 0; b < berryCenters.Length; b++)
                {
                    float dist = Vector2.Distance(pt, berryCenters[b]);
                    if (dist < berryRadius)
                    {
                        float hDist = Vector2.Distance(pt, berryCenters[b] + new Vector2(-6f, 6f));
                        colors[idx] = (hDist < 8f) ? Color.Lerp(berryHighlight, berryBlue, hDist / 8f) : berryBlue;
                        inBerry = true;
                        break;
                    }
                }

                if (!inBerry) colors[idx] = transparent;
            }
        }

        tex.SetPixels(colors);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // =========================================================================
    // ITEM DATA CREATION
    // =========================================================================

    private static ItemData GetOrCreateItem(string id, string name, string desc, Sprite icon, float health, float hunger, int maxStack)
    {
        string path = $"{ITEMS_DIR}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = id;
        item.itemName = name;
        item.description = desc;
        item.icon = icon;
        item.category = ItemCategory.Consumable;
        item.isConsumable = true;
        item.healthRestored = health;
        item.hungerRestored = hunger;
        item.maxStackSize = maxStack;

        EditorUtility.SetDirty(item);
        return item;
    }

    // =========================================================================
    // PREFAB BUILDERS
    // =========================================================================

    private static GameObject BuildAppleDropPrefab(Mesh mesh, Material skinMat, Material stemMat, Material leafMat, ItemData item)
    {
        string path = $"{PREFABS_DIR}/Apple_Drop_Prefab.prefab";
        GameObject root = new GameObject("Apple_Drop_Prefab");
        root.transform.position = Vector3.zero;
        root.transform.localScale = Vector3.one;

        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        MeshFilter mf = visual.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { skinMat, stemMat, leafMat };

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.center = new Vector3(0f, 0.05f, 0f);
        sc.radius = 0.5f;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;

        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0)
        {
            root.layer = layer;
            visual.layer = layer;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildBerryDropPrefab(Material berryMat, ItemData item)
    {
        string path = $"{PREFABS_DIR}/WildBerries_Drop_Prefab.prefab";
        GameObject root = new GameObject("WildBerries_Drop_Prefab");
        root.transform.position = Vector3.zero;

        // Cluster of 3 small berry spheres
        for (int i = 0; i < 3; i++)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = $"Berry_{i}";
            b.transform.SetParent(root.transform, false);
            float a = (float)i / 3f * Mathf.PI * 2f;
            b.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.04f, 0.04f, Mathf.Sin(a) * 0.04f);
            b.transform.localScale = Vector3.one * 0.08f;
            b.GetComponent<MeshRenderer>().sharedMaterial = berryMat;
            Object.DestroyImmediate(b.GetComponent<Collider>());
        }

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.45f;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;

        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0) root.layer = layer;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildAppleHangingPrefab(Mesh mesh, Material skinMat, Material stemMat, Material leafMat, ItemData item)
    {
        string path = $"{PREFABS_DIR}/Apple_Hanging_Prefab.prefab";
        GameObject root = new GameObject("Apple_Hanging_Prefab");

        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        MeshFilter mf = visual.AddComponent<MeshFilter>();
        mf.sharedMesh = mesh;
        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { skinMat, stemMat, leafMat };

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.45f;

        AppleInteractable ai = root.AddComponent<AppleInteractable>();
        ai.appleItem = item;

        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0)
        {
            root.layer = layer;
            visual.layer = layer;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildBerryBushPrefab(Mesh foliageMesh, Mesh berriesMesh, Material foliageMat, Material berryMat, ItemData item)
    {
        string path = $"{PREFABS_DIR}/BerryBush_Prefab.prefab";
        GameObject root = new GameObject("BerryBush_Prefab");

        // Foliage child
        GameObject foliageObj = new GameObject("Foliage");
        foliageObj.transform.SetParent(root.transform, false);
        MeshFilter fMf = foliageObj.AddComponent<MeshFilter>();
        fMf.sharedMesh = foliageMesh;
        MeshRenderer fMr = foliageObj.AddComponent<MeshRenderer>();
        fMr.sharedMaterial = foliageMat;

        // Berries child
        GameObject berriesObj = new GameObject("BerriesCluster");
        berriesObj.transform.SetParent(root.transform, false);
        MeshFilter bMf = berriesObj.AddComponent<MeshFilter>();
        bMf.sharedMesh = berriesMesh;
        MeshRenderer bMr = berriesObj.AddComponent<MeshRenderer>();
        bMr.sharedMaterial = berryMat;

        // Solid collider for Axe hits
        SphereCollider hitCol = root.AddComponent<SphereCollider>();
        hitCol.center = new Vector3(0f, 0.45f, 0f);
        hitCol.radius = 0.65f;
        hitCol.isTrigger = false;

        // Trigger collider for [E] harvest interaction
        SphereCollider harvestCol = root.AddComponent<SphereCollider>();
        harvestCol.center = new Vector3(0f, 0.45f, 0f);
        harvestCol.radius = 1.2f;
        harvestCol.isTrigger = true;

        BerryBush bb = root.AddComponent<BerryBush>();
        bb.berryItem = item;
        bb.berriesVisual = berriesObj;

        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0)
        {
            root.layer = layer;
            foliageObj.layer = layer;
            berriesObj.layer = layer;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject BuildFallenLogPrefab(Mesh logMesh, Material barkMat, Material endsMat)
    {
        string path = $"{PREFABS_DIR}/FallenLog_Prefab.prefab";
        GameObject root = new GameObject("FallenLog_Prefab");

        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        MeshFilter mf = visual.AddComponent<MeshFilter>();
        mf.sharedMesh = logMesh;
        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new Material[] { barkMat, endsMat };

        // Accurate capsule collider along the log axis (Z)
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.direction = 2; // Z-axis
        cc.center = new Vector3(0f, 0.38f, 0f);
        cc.radius = 0.42f;
        cc.height = 2.6f;

        root.AddComponent<FallenHollowLog>();

        int layer = LayerMask.NameToLayer("Default");
        if (layer >= 0) root.layer = layer;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // =========================================================================
    // OAK TREE INTEGRATION (HANGING APPLES)
    // =========================================================================

    public static void RefreshOakApplesOnly()
    {
        GameObject appleHanging = AshboundAssetRegistry.GetPrefab("Apple_Hanging_Prefab");
        if (appleHanging == null)
        {
            string[] guids = AssetDatabase.FindAssets("Apple_Hanging t:Prefab");
            if (guids != null && guids.Length > 0)
                appleHanging = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }
        if (appleHanging != null) AttachApplesToOakTreePrefab(appleHanging);
    }

    private static void AttachApplesToOakTreePrefab(GameObject appleHangingPrefab)
    {
        if (appleHangingPrefab == null) return;

        string oakPath = "Assets/Prefabs/Environment/Tree_Zone1_Prefab.prefab";
        GameObject oakPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(oakPath);
        if (oakPrefab == null)
        {
            Debug.LogWarning("[LivingEnvironment] Tree_Zone1_Prefab not found at " + oakPath);
            return;
        }

        GameObject instance = PrefabUtility.InstantiatePrefab(oakPrefab) as GameObject;
        if (instance == null) return;

        // Clear existing hanging apples if any to prevent duplicates
        for (int i = instance.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = instance.transform.GetChild(i);
            if (child.name.StartsWith("Hanging_Apple"))
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        // Positions tucked directly into the green oak leaf crown (~6.8m - 7.8m high)
        Vector3[] appleLocalOffsets = new Vector3[]
        {
            new Vector3(1.65f,  6.95f,  1.15f),
            new Vector3(-1.45f, 7.25f,  1.55f),
            new Vector3(1.80f,  7.55f, -1.05f),
            new Vector3(-1.70f, 7.05f, -1.25f),
            new Vector3(0.55f,  7.85f,  1.85f)
        };

        for (int i = 0; i < appleLocalOffsets.Length; i++)
        {
            GameObject apple = (GameObject)PrefabUtility.InstantiatePrefab(appleHangingPrefab, instance.transform);
            apple.name = $"Hanging_Apple_{i}";
            apple.transform.localPosition = appleLocalOffsets[i];
            apple.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            apple.transform.localScale = Vector3.one * Random.Range(1.3f, 1.6f); // Visually clear from ground
        }

        PrefabUtility.SaveAsPrefabAsset(instance, oakPath);
        Object.DestroyImmediate(instance);
        Debug.Log("[LivingEnvironment] Successfully attached 5 hanging apples to Tree_Zone1_Prefab (Oak Apple Tree)!");
    }
}
