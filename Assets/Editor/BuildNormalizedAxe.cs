using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor Tool to:
/// 1. Build and normalize Axe with authentic palette texture (color palette60x60.png)
/// 2. Build and normalize Pickaxe from pickaxe.fbx with custom handle and pick head materials
/// 3. Automatically ensure all Caves in the scene have solid concave MeshColliders
/// Menu: Tools > Ashbound > 🌟 Build 3D Tools (Axe & Pickaxe) & Fix Caves
/// </summary>
public static class BuildNormalizedAxe
{
    [MenuItem("Tools/Ashbound/🌟 Build 3D Tools (Axe & Pickaxe) & Fix Caves")]
    public static void BuildAll()
    {
        Debug.Log("[BuildNormalizedTools] Starting complete build of Axe, Pickaxe, and Cave colliders...");
        BuildAxe();
        BuildPickaxe();
        ConfigureAllCavesInScene();
        Debug.Log("[BuildNormalizedTools] Completed Axe, Pickaxe, and Cave collider configuration!");
    }

    [MenuItem("Tools/Ashbound/Build Normalized Axe Prefab")]
    public static GameObject Build() => BuildAxe();

    public static GameObject BuildAxe()
    {
        string fbxPath = "Assets/Art/Models/Environment/axe.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogError("[BuildNormalizedTools] axe.fbx not found at " + fbxPath);
            return null;
        }

        // Configure palette texture
        string texPath = "Assets/Art/Textures/Items/color palette60x60.png";
        TextureImporter ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
        if (ti != null)
        {
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }

        // Palette Material for Axe
        string matDir = "Assets/Art/Materials/Items";
        if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);

        string axeMatPath = $"{matDir}/Axe_Palette_Mat.mat";
        Material axeMat = AssetDatabase.LoadAssetAtPath<Material>(axeMatPath);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (axeMat == null)
        {
            axeMat = new Material(urpLit);
            axeMat.name = "Axe_Palette_Mat";
            Texture2D palTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (palTex != null) axeMat.SetTexture("_BaseMap", palTex);
            axeMat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(axeMat, axeMatPath);
        }
        else
        {
            Texture2D palTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (palTex != null) axeMat.SetTexture("_BaseMap", palTex);
            axeMat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(axeMat);
        }

        // Ensure FBX is readable
        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer != null && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }

        GameObject temp = UnityEngine.Object.Instantiate(fbx);
        temp.name = "Temp_Axe";
        temp.transform.position = Vector3.zero;
        temp.transform.rotation = Quaternion.identity;
        temp.transform.localScale = Vector3.one;

        MeshFilter[] mfs = temp.GetComponentsInChildren<MeshFilter>(true);
        if (mfs.Length == 0 || mfs[0].sharedMesh == null)
        {
            Debug.LogError("[BuildNormalizedTools] No MeshFilter found in axe.fbx");
            UnityEngine.Object.DestroyImmediate(temp);
            return null;
        }

        MeshFilter srcMf = mfs[0];
        Mesh srcMesh = srcMf.sharedMesh;
        Transform srcTrans = srcMf.transform;

        Vector3[] srcVerts = srcMesh.vertices;
        Vector3[] worldVerts = new Vector3[srcVerts.Length];
        Vector3[] srcNormals = srcMesh.normals;
        Vector3[] worldNormals = (srcNormals != null && srcNormals.Length == srcVerts.Length) ? new Vector3[srcNormals.Length] : null;

        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (int i = 0; i < srcVerts.Length; i++)
        {
            Vector3 w = srcTrans.TransformPoint(srcVerts[i]);
            worldVerts[i] = w;
            min = Vector3.Min(min, w);
            max = Vector3.Max(max, w);

            if (worldNormals != null)
            {
                worldNormals[i] = srcTrans.TransformDirection(srcNormals[i]);
            }
        }

        Vector3 size = max - min;
        int handleAxis = 1;
        if (size.z > size.y && size.z > size.x) handleAxis = 2;
        else if (size.x > size.y && size.x > size.z) handleAxis = 0;

        int bladeAxis = 0;
        if (handleAxis == 1) bladeAxis = (size.z > size.x) ? 2 : 0;
        else if (handleAxis == 2) bladeAxis = (size.y > size.x) ? 1 : 0;
        else bladeAxis = (size.y > size.z) ? 1 : 2;

        int thickAxis = 3 - handleAxis - bladeAxis;

        float handleMin = (handleAxis == 0) ? min.x : (handleAxis == 1 ? min.y : min.z);
        float handleMax = (handleAxis == 0) ? max.x : (handleAxis == 1 ? max.y : max.z);
        float handleLen = handleMax - handleMin;

        Vector3 gripSum = Vector3.zero;
        int gripCount = 0;
        float gripThreshold = handleMin + handleLen * 0.12f;

        for (int i = 0; i < worldVerts.Length; i++)
        {
            float val = (handleAxis == 0) ? worldVerts[i].x : (handleAxis == 1 ? worldVerts[i].y : worldVerts[i].z);
            if (val <= gripThreshold)
            {
                gripSum += worldVerts[i];
                gripCount++;
            }
        }

        Vector3 gripCenter = (gripCount > 0) ? (gripSum / gripCount) : ((min + max) * 0.5f);
        if (handleAxis == 0) gripCenter.x = handleMin;
        else if (handleAxis == 1) gripCenter.y = handleMin;
        else gripCenter.z = handleMin;

        float targetLength = 0.55f;
        float scale = (handleLen > 0.0001f) ? (targetLength / handleLen) : 1f;

        Mesh normMesh = new Mesh();
        normMesh.name = "Axe_Normalized_Mesh";

        Vector3[] normVerts = new Vector3[worldVerts.Length];
        Vector3[] normNormals = (worldNormals != null) ? new Vector3[worldNormals.Length] : null;

        for (int i = 0; i < worldVerts.Length; i++)
        {
            Vector3 rel = worldVerts[i] - gripCenter;

            float x = (thickAxis == 0) ? rel.x : (thickAxis == 1 ? rel.y : rel.z);
            float y = (handleAxis == 0) ? rel.x : (handleAxis == 1 ? rel.y : rel.z);
            float z = (bladeAxis == 0) ? rel.x : (bladeAxis == 1 ? rel.y : rel.z);

            normVerts[i] = new Vector3(x, y, z) * scale;

            if (worldNormals != null)
            {
                Vector3 n = worldNormals[i];
                float nx = (thickAxis == 0) ? n.x : (thickAxis == 1 ? n.y : n.z);
                float ny = (handleAxis == 0) ? n.x : (handleAxis == 1 ? n.y : n.z);
                float nz = (bladeAxis == 0) ? n.x : (bladeAxis == 1 ? n.y : n.z);
                normNormals[i] = new Vector3(nx, ny, nz).normalized;
            }
        }

        normMesh.vertices = normVerts;
        if (normNormals != null) normMesh.normals = normNormals;
        normMesh.uv = srcMesh.uv;
        normMesh.uv2 = srcMesh.uv2;
        normMesh.tangents = srcMesh.tangents;
        normMesh.subMeshCount = srcMesh.subMeshCount;

        for (int s = 0; s < srcMesh.subMeshCount; s++)
        {
            normMesh.SetTriangles(srcMesh.GetTriangles(s), s);
        }

        normMesh.RecalculateBounds();
        if (normNormals == null) normMesh.RecalculateNormals();

        string meshPath = "Assets/Art/Models/Environment/Axe_Normalized_Mesh.asset";
        AssetDatabase.CreateAsset(normMesh, meshPath);

        // Build clean Axe_Held_Prefab
        GameObject prefabRoot = new GameObject("Axe_Held_Prefab");
        prefabRoot.transform.position = Vector3.zero;
        prefabRoot.transform.rotation = Quaternion.identity;
        prefabRoot.transform.localScale = Vector3.one;

        MeshFilter mfOut = prefabRoot.AddComponent<MeshFilter>();
        mfOut.sharedMesh = normMesh;

        MeshRenderer mrOut = prefabRoot.AddComponent<MeshRenderer>();
        mrOut.sharedMaterial = axeMat;

        if (!Directory.Exists("Assets/Prefabs/Items")) Directory.CreateDirectory("Assets/Prefabs/Items");
        if (!Directory.Exists("Assets/Resources/HeldModels")) Directory.CreateDirectory("Assets/Resources/HeldModels");

        string prefabPath1 = "Assets/Prefabs/Items/Axe_Held_Prefab.prefab";
        string prefabPath2 = "Assets/Resources/HeldModels/Axe.prefab";

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath1);
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath2);
        Debug.Log($"[BuildNormalizedTools] Saved Axe_Held_Prefab with authentic palette material to {prefabPath1} and {prefabPath2}");

        UnityEngine.Object.DestroyImmediate(prefabRoot);
        UnityEngine.Object.DestroyImmediate(temp);

        AssetDatabase.SaveAssets();
        return savedPrefab;
    }

    [MenuItem("Tools/Ashbound/Build Normalized Pickaxe Prefab")]
    [InitializeOnLoadMethod]
    public static GameObject BuildPickaxe()
    {
        string fbxPath = "Assets/Art/Models/Environment/pickaxe.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogError("[BuildNormalizedTools] pickaxe.fbx not found at " + fbxPath);
            return null;
        }

        ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer != null && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.SaveAndReimport();
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }

        GameObject temp = UnityEngine.Object.Instantiate(fbx);
        temp.name = "Temp_Pickaxe";
        temp.transform.position = Vector3.zero;
        temp.transform.rotation = Quaternion.identity;
        temp.transform.localScale = Vector3.one;

        MeshFilter[] mfs = temp.GetComponentsInChildren<MeshFilter>(true);
        if (mfs.Length == 0 || mfs[0].sharedMesh == null)
        {
            Debug.LogError("[BuildNormalizedTools] No MeshFilter found in pickaxe.fbx");
            UnityEngine.Object.DestroyImmediate(temp);
            return null;
        }

        Mesh srcMesh = mfs[0].sharedMesh;
        Transform srcTrans = mfs[0].transform;

        Vector3[] srcVerts = srcMesh.vertices;
        Vector3[] worldVerts = new Vector3[srcVerts.Length];
        Vector3[] srcNormals = srcMesh.normals;
        Vector3[] worldNormals = (srcNormals != null && srcNormals.Length == srcVerts.Length) ? new Vector3[srcNormals.Length] : null;

        for (int i = 0; i < srcVerts.Length; i++)
        {
            worldVerts[i] = srcTrans.TransformPoint(srcVerts[i]);
            if (worldNormals != null) worldNormals[i] = srcTrans.TransformDirection(srcNormals[i]);
        }

        Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

        for (int i = 0; i < srcVerts.Length; i++)
        {
            Vector3 w = srcTrans.TransformPoint(srcVerts[i]);
            worldVerts[i] = w;
            min = Vector3.Min(min, w);
            max = Vector3.Max(max, w);

            if (worldNormals != null)
            {
                worldNormals[i] = srcTrans.TransformDirection(srcNormals[i]);
            }
        }

        Vector3 size = max - min;
        int handleAxis = 1;
        if (size.z > size.y && size.z > size.x) handleAxis = 2;
        else if (size.x > size.y && size.x > size.z) handleAxis = 0;

        int bladeAxis = 0;
        if (handleAxis == 1) bladeAxis = (size.z > size.x) ? 2 : 0;
        else if (handleAxis == 2) bladeAxis = (size.y > size.x) ? 1 : 0;
        else bladeAxis = (size.y > size.z) ? 1 : 2;

        int thickAxis = 3 - handleAxis - bladeAxis;

        float handleMin = (handleAxis == 0) ? min.x : (handleAxis == 1 ? min.y : min.z);
        float handleMax = (handleAxis == 0) ? max.x : (handleAxis == 1 ? max.y : max.z);
        float handleLen = handleMax - handleMin;

        // Check which side of handleAxis has the head (larger bladeAxis spread)
        float handleMid = (handleMin + handleMax) * 0.5f;
        float lowSideBladeSpread = 0f;
        float highSideBladeSpread = 0f;

        for (int i = 0; i < worldVerts.Length; i++)
        {
            float hVal = (handleAxis == 0) ? worldVerts[i].x : (handleAxis == 1 ? worldVerts[i].y : worldVerts[i].z);
            float bVal = Mathf.Abs((bladeAxis == 0) ? worldVerts[i].x : (bladeAxis == 1 ? worldVerts[i].y : worldVerts[i].z));
            if (hVal < handleMid) lowSideBladeSpread = Mathf.Max(lowSideBladeSpread, bVal);
            else highSideBladeSpread = Mathf.Max(highSideBladeSpread, bVal);
        }

        bool gripAtMin = (lowSideBladeSpread <= highSideBladeSpread);

        float thickCenter = (thickAxis == 0) ? (min.x + max.x) * 0.5f : ((thickAxis == 1) ? (min.y + max.y) * 0.5f : (min.z + max.z) * 0.5f);
        float bladeCenter = (bladeAxis == 0) ? (min.x + max.x) * 0.5f : ((bladeAxis == 1) ? (min.y + max.y) * 0.5f : (min.z + max.z) * 0.5f);

        float targetLength = 0.58f;
        float scale = (handleLen > 0.0001f) ? (targetLength / handleLen) : 1f;

        Mesh normMesh = new Mesh();
        normMesh.name = "Pickaxe_Normalized_Mesh";

        Vector3[] normVerts = new Vector3[worldVerts.Length];
        Vector3[] normNormals = (worldNormals != null) ? new Vector3[worldNormals.Length] : null;

        for (int i = 0; i < worldVerts.Length; i++)
        {
            float rawT = (thickAxis == 0) ? worldVerts[i].x : ((thickAxis == 1) ? worldVerts[i].y : worldVerts[i].z);
            float rawH = (handleAxis == 0) ? worldVerts[i].x : ((handleAxis == 1) ? worldVerts[i].y : worldVerts[i].z);
            float rawB = (bladeAxis == 0) ? worldVerts[i].x : ((bladeAxis == 1) ? worldVerts[i].y : worldVerts[i].z);

            float x = (rawT - thickCenter) * scale;
            float y = (gripAtMin ? (rawH - handleMin) : (handleMax - rawH)) * scale;
            float z = (rawB - bladeCenter) * scale;

            normVerts[i] = new Vector3(x, y, z);

            if (worldNormals != null)
            {
                Vector3 n = worldNormals[i];
                float nx = (thickAxis == 0) ? n.x : ((thickAxis == 1) ? n.y : n.z);
                float ny = (handleAxis == 0) ? n.x : ((handleAxis == 1) ? n.y : n.z);
                if (!gripAtMin) ny = -ny;
                float nz = (bladeAxis == 0) ? n.x : ((bladeAxis == 1) ? n.y : n.z);
                normNormals[i] = new Vector3(nx, ny, nz).normalized;
            }
        }

        normMesh.vertices = normVerts;
        if (normNormals != null) normMesh.normals = normNormals;
        normMesh.uv = srcMesh.uv;
        normMesh.uv2 = srcMesh.uv2;
        normMesh.tangents = srcMesh.tangents;
        normMesh.subMeshCount = srcMesh.subMeshCount;

        for (int s = 0; s < srcMesh.subMeshCount; s++)
        {
            normMesh.SetTriangles(srcMesh.GetTriangles(s), s);
        }

        normMesh.RecalculateBounds();
        if (normNormals == null) normMesh.RecalculateNormals();

        string meshPath = "Assets/Art/Models/Environment/Pickaxe_Normalized_Mesh.asset";
        AssetDatabase.CreateAsset(normMesh, meshPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(meshPath, ImportAssetOptions.ForceUpdate);
        normMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

        // Build Pickaxe_Held_Prefab
        GameObject prefabRoot = new GameObject("Pickaxe_Held_Prefab");
        prefabRoot.transform.position = Vector3.zero;
        prefabRoot.transform.rotation = Quaternion.identity;
        prefabRoot.transform.localScale = Vector3.one;

        MeshFilter mfOut = prefabRoot.AddComponent<MeshFilter>();
        mfOut.sharedMesh = normMesh;

        MeshRenderer mrOut = prefabRoot.AddComponent<MeshRenderer>();

        // Materials: Handle and Head
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        string matDir = "Assets/Art/Materials/Items";
        if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);

        Material woodMat = AssetDatabase.LoadAssetAtPath<Material>($"{matDir}/Pickaxe_Handle_Mat.mat");
        if (woodMat == null)
        {
            woodMat = new Material(urpLit);
            woodMat.name = "Pickaxe_Handle_Mat";
            woodMat.SetColor("_BaseColor", new Color(0.40f, 0.25f, 0.14f));
            woodMat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(woodMat, $"{matDir}/Pickaxe_Handle_Mat.mat");
        }

        Material headMat = AssetDatabase.LoadAssetAtPath<Material>($"{matDir}/Pickaxe_Head_Mat.mat");
        if (headMat == null)
        {
            headMat = new Material(urpLit);
            headMat.name = "Pickaxe_Head_Mat";
            headMat.SetColor("_BaseColor", new Color(0.45f, 0.48f, 0.52f));
            headMat.SetFloat("_Metallic", 0.70f);
            headMat.SetFloat("_Smoothness", 0.55f);
            AssetDatabase.CreateAsset(headMat, $"{matDir}/Pickaxe_Head_Mat.mat");
        }

        int headSubmesh = -1;
        for (int s = 0; s < srcMesh.subMeshCount; s++)
        {
            int[] tris = srcMesh.GetTriangles(s);
            float maxZSpread = 0f;
            for (int t = 0; t < tris.Length; t++)
            {
                int vi = tris[t];
                maxZSpread = Mathf.Max(maxZSpread, Mathf.Abs(normVerts[vi].z));
            }
            if (maxZSpread > 0.10f) headSubmesh = s;
        }

        Material[] pickMats = new Material[normMesh.subMeshCount];
        for (int s = 0; s < pickMats.Length; s++)
        {
            pickMats[s] = (s == headSubmesh) ? headMat : woodMat;
        }
        mrOut.sharedMaterials = pickMats;

        if (!Directory.Exists("Assets/Prefabs/Items")) Directory.CreateDirectory("Assets/Prefabs/Items");
        if (!Directory.Exists("Assets/Resources/HeldModels")) Directory.CreateDirectory("Assets/Resources/HeldModels");

        string prefabPath1 = "Assets/Prefabs/Items/Pickaxe_Held_Prefab.prefab";
        string prefabPath2 = "Assets/Resources/HeldModels/Pickaxe.prefab";

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath1);
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath2);
        Debug.Log($"[BuildNormalizedTools] Saved Pickaxe_Held_Prefab to {prefabPath1} and {prefabPath2}");

        UnityEngine.Object.DestroyImmediate(prefabRoot);
        UnityEngine.Object.DestroyImmediate(temp);

        AssetDatabase.SaveAssets();
        return savedPrefab;
    }

    [MenuItem("Tools/Ashbound/Configure All Caves in Scene")]
    public static void ConfigureAllCavesInScene()
    {
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.isLoaded) return;

        Debug.Log($"[BuildNormalizedTools] Scanning active scene '{activeScene.name}' for all caves...");
        GameObject[] allRoots = activeScene.GetRootGameObjects();
        int cavesFound = 0;

        foreach (var root in allRoots)
        {
            foreach (var trans in root.GetComponentsInChildren<Transform>(true))
            {
                string name = trans.gameObject.name.ToLower();
                bool isCaveObj = name.Contains("cave") || name.Contains("mountain") || name.Contains("formation");
                if (isCaveObj && trans.GetComponent<MeshFilter>() != null)
                {
                    GameObject target = trans.parent != null && trans.parent.name.ToLower().Contains("cave") ? trans.parent.gameObject : trans.gameObject;
                    MeshCollider mc = target.GetComponent<MeshCollider>();
                    if (mc == null)
                    {
                        mc = target.AddComponent<MeshCollider>();
                    }
                    mc.convex = false;
                    cavesFound++;
                }
            }
        }

        Debug.Log($"[BuildNormalizedTools] Configured solid MeshColliders on {cavesFound} cave elements in scene.");
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
    }
}
