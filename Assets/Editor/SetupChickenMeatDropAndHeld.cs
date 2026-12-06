using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class SetupChickenMeatDropAndHeld
{
    private const string MEAT_FBX_PATH = "Assets/Art/Models/Environment/chicken_meat.fbx";
    private const string FEATHER_FBX_PATH = "Assets/Art/Models/Environment/feather.fbx";
    private const string MEAT_PALETTE_PATH = "Assets/Art/Textures/Environment/Chicken_Meat_Palette.png";
    private const string MEAT_MAT_PATH = "Assets/Art/Materials/Environment/Chicken_Meat.mat";
    private const string PART_MEAT_MAT_PATH = "Assets/Art/Materials/Environment/Part_Meat.mat";
    private const string PART_BONE_MAT_PATH = "Assets/Art/Materials/Environment/Part_Bone.mat";
    private const string FEATHER_TEX_PATH = "Assets/Art/Textures/Environment/Chicken_Feather_Texture.png";
    private const string FEATHER_MAT_PATH = "Assets/Art/Materials/Environment/Chicken_Feather.mat";
    private const string FEATHER_WHITE_MAT_PATH = "Assets/Art/Materials/Environment/Chicken_FeatherWhite.mat";
    private const string FEATHER_WHITE_TEX_PATH = "Assets/Art/Textures/Environment/Chicken_FeatherWhite_Texture.png";
    
    private const string HELD_MESH_PATH = "Assets/Art/Models/Environment/Chicken_Meat_Held_Mesh.asset";
    private const string GROUND_MESH_PATH = "Assets/Art/Models/Environment/Chicken_Meat_Ground_Mesh.asset";
    private const string FEATHER_MESH_PATH = "Assets/Art/Models/Environment/Feather_Normalized_Mesh.asset";

    private const string DROP_PREFAB_PATH = "Assets/Prefabs/Environment/ChickenMeat_Drop.prefab";
    private const string HELD_PREFAB_PATH = "Assets/Prefabs/Items/ChickenMeat_Held_Prefab.prefab";
    private const string FEATHER_PREFAB_PATH = "Assets/Prefabs/Environment/FeatherBurst_Prefab.prefab";
    private const string FEATHER_WHITE_PREFAB_PATH = "Assets/Prefabs/Environment/FeatherBurstWhite_Prefab.prefab";
    private const string CLEAN_MEAT_ITEM_PATH = "Assets/ScriptableObjects/Items/clean_meat.asset";

    static SetupChickenMeatDropAndHeld()
    {
        EditorApplication.delayCall += AutoExecute;
    }

    private static void AutoExecute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        ExecuteBuild();
    }

    [MenuItem("Tools/Ashbound/🍗 Build Normalized Chicken Meat & Drops")]
    public static void ExecuteBuildManual()
    {
        ExecuteBuild();
    }

    public static void ExecuteBuild()
    {
        Debug.Log("[ChickenMeatBuilder] === Starting Asset Build & Normalization ===");

        // 1. Texture Configuration
        TextureImporter ti = AssetImporter.GetAtPath(MEAT_PALETTE_PATH) as TextureImporter;
        if (ti != null)
        {
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.sRGBTexture = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        // 2. Material Configuration
        Material meatMat = AssetDatabase.LoadAssetAtPath<Material>(MEAT_MAT_PATH);
        if (meatMat == null)
        {
            meatMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(meatMat, MEAT_MAT_PATH);
        }
        Texture2D palette = AssetDatabase.LoadAssetAtPath<Texture2D>(MEAT_PALETTE_PATH);
        if (palette != null)
        {
            meatMat.SetTexture("_BaseMap", palette);
            meatMat.SetColor("_BaseColor", Color.white);
        }
        meatMat.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(meatMat);

        // Feather Texture & Material Configuration
        TextureImporter fti = AssetImporter.GetAtPath(FEATHER_TEX_PATH) as TextureImporter;
        if (fti != null)
        {
            fti.filterMode = FilterMode.Bilinear;
            fti.wrapMode = TextureWrapMode.Clamp;
            fti.alphaIsTransparency = true;
            fti.sRGBTexture = true;
            fti.SaveAndReimport();
        }

        Material featherMat = AssetDatabase.LoadAssetAtPath<Material>(FEATHER_MAT_PATH);
        if (featherMat == null)
        {
            featherMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            AssetDatabase.CreateAsset(featherMat, FEATHER_MAT_PATH);
        }
        Texture2D featherTex = AssetDatabase.LoadAssetAtPath<Texture2D>(FEATHER_TEX_PATH);
        if (featherTex != null)
        {
            featherMat.SetTexture("_BaseMap", featherTex);
            featherMat.SetTexture("_MainTex", featherTex);
            featherMat.SetColor("_BaseColor", Color.white);
        }
        featherMat.SetFloat("_AlphaClip", 1f);
        featherMat.SetFloat("_Cutoff", 0.15f);
        featherMat.SetFloat("_Cull", 0f); // Double-sided rendering
        featherMat.SetFloat("_Smoothness", 0.25f);
        featherMat.EnableKeyword("_ALPHATEST_ON");
        featherMat.renderQueue = 2450;
        EditorUtility.SetDirty(featherMat);

        // 3. Extract Raw FBX Mesh
        Mesh rawMeatMesh = null;
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(MEAT_FBX_PATH);
        foreach (var a in subAssets)
        {
            if (a is Mesh m)
            {
                rawMeatMesh = m;
                break;
            }
        }

        if (rawMeatMesh == null)
        {
            Debug.LogError($"[ChickenMeatBuilder] Could not find Mesh inside {MEAT_FBX_PATH}!");
            return;
        }

        // 4. Build Ground Mesh:
        // Lies horizontally flat on the ground. Lowest Y vertex is 0. Centered on X and Z.
        // Target length = 0.46m
        Mesh groundMesh = BuildGroundMeatMesh(rawMeatMesh, 0.46f);
        AssetDatabase.CreateAsset(groundMesh, GROUND_MESH_PATH);

        // 5. Build Held Mesh:
        // Bone grip is at (0, 0, 0). Drumstick body extends upward along +Y.
        // Target length = 0.38m
        Mesh heldMesh = BuildHeldMeatMesh(rawMeatMesh, 0.38f);
        AssetDatabase.CreateAsset(heldMesh, HELD_MESH_PATH);

        // 6. Build Double-Sided Realistic Curved Feather Mesh
        Mesh featherMesh = FeatherBurstEffect.GenerateProceduralFeatherMesh();
        featherMesh.name = "Feather_Normalized_Mesh";
        AssetDatabase.CreateAsset(featherMesh, FEATHER_MESH_PATH);

        AssetDatabase.SaveAssets();

        // 7. Build ChickenMeat_Drop.prefab
        Material partMeatMat = AssetDatabase.LoadAssetAtPath<Material>(PART_MEAT_MAT_PATH);
        Material partBoneMat = AssetDatabase.LoadAssetAtPath<Material>(PART_BONE_MAT_PATH);
        Material[] meatMaterials = (partMeatMat != null && partBoneMat != null) ? new Material[] { partMeatMat, partBoneMat } : new Material[] { meatMat };

        ItemData cleanMeatItem = AssetDatabase.LoadAssetAtPath<ItemData>(CLEAN_MEAT_ITEM_PATH);
        GameObject dropPrefab = BuildGroundDropPrefab(groundMesh, meatMaterials, cleanMeatItem);

        // 8. Build ChickenMeat_Held_Prefab.prefab
        GameObject heldPrefab = BuildHeldMeatPrefab(heldMesh, meatMaterials);

        // 9. Update FeatherBurst_Prefab.prefab and FeatherBurstWhite_Prefab.prefab
        Mesh fMesh = AssetDatabase.LoadAssetAtPath<Mesh>(FEATHER_MESH_PATH);
        BuildFeatherBurstPrefab(fMesh);
        BuildFeatherBurstWhitePrefab(fMesh);

        // 10. Update Clean Meat ItemData
        if (cleanMeatItem != null && dropPrefab != null)
        {
            cleanMeatItem.worldDropPrefab = dropPrefab;
            EditorUtility.SetDirty(cleanMeatItem);
        }

        // 11. Update Chicken Prefabs (Prefab1 = Brown Spotted, Prefab2 = White Plump)
        UpdateChickenPrefab("Assets/Prefabs/Environment/Chicken_Prefab1.prefab", dropPrefab, cleanMeatItem, FEATHER_PREFAB_PATH);
        UpdateChickenPrefab("Assets/Prefabs/Environment/Chicken_Prefab2.prefab", dropPrefab, cleanMeatItem, FEATHER_WHITE_PREFAB_PATH);

        AssetDatabase.SaveAssets();
        Debug.Log("[ChickenMeatBuilder] === Build Complete Successfully! ===");
    }

    private static Mesh BuildGroundMeatMesh(Mesh src, float targetLength)
    {
        Mesh m = new Mesh();
        m.name = "Chicken_Meat_Ground_Mesh";

        Vector3[] v = src.vertices;
        Vector2[] uv = src.uv;
        int[] tris = src.triangles;

        // Find current bounds
        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].x < minX) minX = v[i].x;
            if (v[i].x > maxX) maxX = v[i].x;
            if (v[i].y < minY) minY = v[i].y;
            if (v[i].y > maxY) maxY = v[i].y;
            if (v[i].z < minZ) minZ = v[i].z;
            if (v[i].z > maxZ) maxZ = v[i].z;
        }

        float currentLen = maxX - minX;
        float s = (currentLen > 0.001f) ? (targetLength / currentLen) : 1f;

        Vector3 center = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);

        Vector3[] newV = new Vector3[v.Length];
        float lowestY = float.MaxValue;
        for (int i = 0; i < v.Length; i++)
        {
            // Center X and Z around (0, 0)
            Vector3 pos = (v[i] - center) * s;
            if (pos.y < lowestY) lowestY = pos.y;
            newV[i] = pos;
        }

        // Align baseline so lowest Y touches 0.0f exactly
        for (int i = 0; i < newV.Length; i++)
        {
            newV[i].y -= lowestY;
        }

        m.vertices = newV;
        m.uv = uv;
        m.subMeshCount = src.subMeshCount;
        for (int sm = 0; sm < src.subMeshCount; sm++)
        {
            m.SetTriangles(src.GetTriangles(sm), sm);
        }
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildHeldMeatMesh(Mesh src, float targetLength)
    {
        Mesh m = new Mesh();
        m.name = "Chicken_Meat_Held_Mesh";

        Vector3[] v = src.vertices;
        Vector2[] uv = src.uv;

        // In raw mesh, bone is at +X (max X), meat head at -X (min X).
        // For held in hand:
        // We want the bone grip at (0, 0, 0), and drumstick extending UPWARD along +Y!
        // So: new Y = (boneX - v.x) (extends upward)
        //     new X = v.y
        //     new Z = v.z
        float minX = float.MaxValue, maxX = float.MinValue;
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].x < minX) minX = v[i].x;
            if (v[i].x > maxX) maxX = v[i].x;
        }

        // Find bone center
        Vector3 boneSum = Vector3.zero;
        int boneCount = 0;
        float boneThreshold = maxX - 0.05f;
        for (int i = 0; i < v.Length; i++)
        {
            if (v[i].x >= boneThreshold)
            {
                boneSum += v[i];
                boneCount++;
            }
        }
        Vector3 boneCenter = (boneCount > 0) ? (boneSum / boneCount) : new Vector3(maxX, 0f, 0.11f);

        float currentLen = maxX - minX;
        float s = (currentLen > 0.001f) ? (targetLength / currentLen) : 1f;

        Vector3[] newV = new Vector3[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 rel = v[i] - boneCenter;
            // Orient: bone is at base Y=0, drumstick extends upward along +Y
            float y = -rel.x * s;
            float x = rel.y * s;
            float z = rel.z * s;
            newV[i] = new Vector3(x, y, z);
        }

        m.vertices = newV;
        m.uv = uv;
        m.subMeshCount = src.subMeshCount;
        for (int sm = 0; sm < src.subMeshCount; sm++)
        {
            m.SetTriangles(src.GetTriangles(sm), sm);
        }
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static Mesh BuildDoubleSidedFeatherMesh(Mesh src, float targetLength)
    {
        Mesh m = new Mesh();
        m.name = "Feather_Normalized_Mesh";

        Vector3[] origV = src.vertices;
        Vector2[] origUV = src.uv;
        int[] origTris = src.triangles;

        // Calculate size
        float maxDim = Mathf.Max(src.bounds.size.x, Mathf.Max(src.bounds.size.y, src.bounds.size.z));
        float s = (maxDim > 0.001f) ? (targetLength / maxDim) : 1f;

        Vector3 center = src.bounds.center;

        // Double-sided vertices: front + back
        int vCount = origV.Length;
        Vector3[] newV = new Vector3[vCount * 2];
        Vector2[] newUV = new Vector2[vCount * 2];

        for (int i = 0; i < vCount; i++)
        {
            Vector3 scaled = (origV[i] - center) * s;
            newV[i] = scaled;
            newV[i + vCount] = scaled;

            Vector2 u = (origUV != null && i < origUV.Length) ? origUV[i] : Vector2.zero;
            newUV[i] = u;
            newUV[i + vCount] = u;
        }

        // Triangles: front winding + back winding (reversed)
        int tCount = origTris.Length;
        int[] newTris = new int[tCount * 2];
        for (int i = 0; i < tCount; i += 3)
        {
            // Front
            newTris[i] = origTris[i];
            newTris[i + 1] = origTris[i + 1];
            newTris[i + 2] = origTris[i + 2];

            // Back (reversed order + offset by vCount)
            newTris[tCount + i] = origTris[i] + vCount;
            newTris[tCount + i + 1] = origTris[i + 2] + vCount;
            newTris[tCount + i + 2] = origTris[i + 1] + vCount;
        }

        m.vertices = newV;
        m.uv = newUV;
        m.triangles = newTris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static GameObject BuildGroundDropPrefab(Mesh groundMesh, Material[] mats, ItemData item)
    {
        GameObject root = new GameObject("ChickenMeat_Drop");
        root.tag = "Untagged";
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0) root.layer = interactLayer;

        // Visual child from FBX directly to ensure rock-solid native mesh serialization
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MEAT_FBX_PATH);
        GameObject visual = null;
        if (fbxAsset != null)
        {
            visual = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset, root.transform);
            visual.name = "VisualModel";
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            foreach (var c in visual.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            MeshRenderer mr = visual.GetComponentInChildren<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
        }
        else
        {
            visual = new GameObject("VisualModel");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            MeshFilter mf = visual.AddComponent<MeshFilter>();
            mf.sharedMesh = groundMesh;

            MeshRenderer mr = visual.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
        }

        // SphereCollider for [E] interaction
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.radius = 1.4f;
        sc.isTrigger = true;

        // WorldPickup component
        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DROP_PREFAB_PATH);
        Object.DestroyImmediate(root);
        Debug.Log($"[ChickenMeatBuilder] Saved {DROP_PREFAB_PATH}");
        return prefab;
    }

    private static GameObject BuildHeldMeatPrefab(Mesh heldMesh, Material[] mats)
    {
        GameObject root = new GameObject("ChickenMeat_Held_Prefab");
        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;

        MeshFilter mf = root.AddComponent<MeshFilter>();
        mf.sharedMesh = heldMesh;

        MeshRenderer mr = root.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HELD_PREFAB_PATH);
        Object.DestroyImmediate(root);
        Debug.Log($"[ChickenMeatBuilder] Saved {HELD_PREFAB_PATH}");
        return prefab;
    }

    private static void BuildFeatherBurstPrefab(Mesh featherMesh)
    {
        GameObject root = new GameObject("FeatherBurst_Prefab");
        FeatherBurstEffect effect = root.AddComponent<FeatherBurstEffect>();
        effect.featherCount = 18;
        effect.featherMesh = featherMesh;
        effect.featherScale = new Vector3(0.85f, 0.85f, 0.85f);
        effect.burstForceMin = 0.8f;
        effect.burstForceMax = 1.9f;
        effect.upwardForceMin = 0.6f;
        effect.upwardForceMax = 1.4f;
        effect.gravity = 2.0f;
        effect.drag = 2.8f;
        effect.flutterSpeed = 6.5f;
        effect.flutterAmount = 0.45f;
        effect.lifetime = 1.4f;

        Material featherMat = AssetDatabase.LoadAssetAtPath<Material>(FEATHER_MAT_PATH);
        if (featherMat != null)
        {
            effect.featherMaterials = new Material[] { featherMat };
        }

        PrefabUtility.SaveAsPrefabAsset(root, FEATHER_PREFAB_PATH);
        Object.DestroyImmediate(root);
        Debug.Log($"[ChickenMeatBuilder] Saved {FEATHER_PREFAB_PATH}");
    }

    private static void BuildFeatherBurstWhitePrefab(Mesh featherMesh)
    {
        GameObject root = new GameObject("FeatherBurstWhite_Prefab");
        FeatherBurstEffect effect = root.AddComponent<FeatherBurstEffect>();
        effect.featherCount = 18;
        effect.featherMesh = featherMesh;
        effect.featherScale = new Vector3(0.85f, 0.85f, 0.85f);
        effect.burstForceMin = 0.8f;
        effect.burstForceMax = 1.9f;
        effect.upwardForceMin = 0.6f;
        effect.upwardForceMax = 1.4f;
        effect.gravity = 2.0f;
        effect.drag = 2.8f;
        effect.flutterSpeed = 6.5f;
        effect.flutterAmount = 0.45f;
        effect.lifetime = 1.4f;

        Material whiteMat = AssetDatabase.LoadAssetAtPath<Material>(FEATHER_WHITE_MAT_PATH);
        if (whiteMat != null)
        {
            effect.featherMaterials = new Material[] { whiteMat };
        }

        PrefabUtility.SaveAsPrefabAsset(root, FEATHER_WHITE_PREFAB_PATH);
        Object.DestroyImmediate(root);
        Debug.Log($"[ChickenMeatBuilder] Saved {FEATHER_WHITE_PREFAB_PATH}");
    }

    private static void UpdateChickenPrefab(string path, GameObject dropPrefab, ItemData item, string featherPath)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;

        ChickenAI ai = prefab.GetComponent<ChickenAI>();
        if (ai != null)
        {
            ai.maxHits = 3;
            if (dropPrefab != null) ai.meatDropPrefab = dropPrefab;
            if (item != null) ai.meatItem = item;
            GameObject fPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(featherPath);
            if (fPrefab != null) ai.featherBurstPrefab = fPrefab;
            EditorUtility.SetDirty(prefab);
            Debug.Log($"[ChickenMeatBuilder] Updated ChickenAI on {path}");
        }
    }
}

