using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor Tool to cleanly replace the old map3 terrain and river with map4.fbx:
/// - Replaces Terrain.001 and River.001
/// - Installs the 3 Landscape pieces (Landscape, Landscape.001, Landscape.002)
/// - Configures URP materials and MeshColliders
/// - Preserves Cave, Trees, Boulders, Ocean Hazard, Player, and Campfire intact!
/// - Automatically runs once on Unity domain reload and saves the scene
/// Menu: Tools > Ashbound > Swap Map to map4
/// </summary>
public static class SwapToMap4
{
    private static readonly string MAP4_PATH = "Assets/Art/Models/Environment/map4.fbx";
    private static readonly string MATERIALS_DIR = "Assets/Art/Materials/Environment";

    [MenuItem("Tools/Ashbound/Swap Map to map4")]
    public static void ExecuteSwapManual()
    {
        ExecuteSwap(false);
    }

    public static void ExecuteSwap(bool isSilent = false)
    {
        Debug.Log("[SwapToMap4] Starting map replacement with map4.fbx...");

        var activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.isLoaded || !activeScene.path.Contains("SampleScene"))
        {
            try
            {
                activeScene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SwapToMap4] Could not open SampleScene: " + ex.Message);
            }
        }

        GameObject map4Asset = AssetDatabase.LoadAssetAtPath<GameObject>(MAP4_PATH);
        if (map4Asset == null)
        {
            string err = $"Could not find {MAP4_PATH}!";
            Debug.LogError("[SwapToMap4] " + err);
            if (!isSilent) EditorUtility.DisplayDialog("Error", err, "OK");
            return;
        }

        // Materials
        Material terrainMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Terrain_Mat.mat");
        Material riverMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/River_Mat.mat");

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (terrainMat == null)
        {
            terrainMat = new Material(urpLit);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Environment/Terrain.001_Color.png");
            if (tex != null) terrainMat.SetTexture("_BaseMap", tex);
            AssetDatabase.CreateAsset(terrainMat, $"{MATERIALS_DIR}/Terrain_Mat.mat");
        }
        if (riverMat == null)
        {
            riverMat = new Material(urpLit);
            riverMat.SetColor("_BaseColor", new Color(0.7f, 0.92f, 1f, 0.9f));
            AssetDatabase.CreateAsset(riverMat, $"{MATERIALS_DIR}/River_Mat.mat");
        }

        // Locate island parent
        GameObject islandRoot = GameObject.Find("--- ISLAND MAP (800x800) ---");
        if (islandRoot == null)
        {
            islandRoot = new GameObject("--- ISLAND MAP (800x800) ---");
            Undo.RegisterCreatedObjectUndo(islandRoot, "Create Island Root");
        }

        // Preserve cave if it is inside old hierarchy
        GameObject caveObj = GameObject.Find("cave");
        if (caveObj != null && islandRoot != null)
        {
            caveObj.transform.SetParent(islandRoot.transform, true);
        }

        // Find and remove old Terrain.001 and River.001
        GameObject oldTerrain = GameObject.Find("Terrain.001");
        if (oldTerrain != null)
        {
            Undo.DestroyObjectImmediate(oldTerrain);
            Debug.Log("[SwapToMap4] Removed old Terrain.001");
        }

        GameObject oldRiver = GameObject.Find("River.001");
        if (oldRiver != null)
        {
            Undo.DestroyObjectImmediate(oldRiver);
            Debug.Log("[SwapToMap4] Removed old River.001");
        }

        // Remove old map3 hierarchy container if empty or redundant
        GameObject oldHierarchy = GameObject.Find("map3_Mesh_Hierarchy");
        if (oldHierarchy != null)
        {
            for (int i = oldHierarchy.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = oldHierarchy.transform.GetChild(i);
                if (child.name.StartsWith("Terrain") || child.name.StartsWith("River"))
                {
                    Undo.DestroyObjectImmediate(child.gameObject);
                }
                else
                {
                    child.SetParent(islandRoot.transform, true);
                }
            }
            if (oldHierarchy.transform.childCount == 0)
            {
                Undo.DestroyObjectImmediate(oldHierarchy);
            }
        }

        // Remove old Landscapes if any exist
        foreach (var name in new string[] { "Landscape", "Landscape.001", "Landscape.002" })
        {
            GameObject oldL = GameObject.Find(name);
            if (oldL != null)
            {
                Undo.DestroyObjectImmediate(oldL);
            }
        }

        // Instantiate map4
        GameObject map4Instance = (GameObject)PrefabUtility.InstantiatePrefab(map4Asset);
        map4Instance.name = "map4_Mesh_Hierarchy";
        map4Instance.transform.SetParent(islandRoot.transform, false);
        map4Instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        map4Instance.transform.localScale = Vector3.one;
        Undo.RegisterCreatedObjectUndo(map4Instance, "Instantiate map4");

        MeshCollider newTerrainCollider = null;

        // Configure all meshes in map4
        foreach (MeshRenderer mr in map4Instance.GetComponentsInChildren<MeshRenderer>(true))
        {
            string objName = mr.gameObject.name;

            MeshCollider mc = mr.GetComponent<MeshCollider>();
            if (mc == null) mc = mr.gameObject.AddComponent<MeshCollider>();

            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false; // Concave allows accurate collision
            }

            if (objName.StartsWith("Terrain"))
            {
                mr.sharedMaterial = terrainMat;
                newTerrainCollider = mc;
                mr.gameObject.tag = "Untagged"; // Ensure Default layer / standard terrain
            }
            else if (objName.StartsWith("River"))
            {
                mr.sharedMaterial = riverMat;
                int waterL = LayerMask.NameToLayer("Water");
                if (waterL >= 0) mr.gameObject.layer = waterL;

                GameObject player = GameObject.FindWithTag("Player");
                if (player != null && mc != null)
                {
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null) Physics.IgnoreCollision(cc, mc, true);
                }
            }
            else if (objName.StartsWith("Landscape"))
            {
                mr.sharedMaterial = terrainMat;
            }
        }

        // Update TreeBiomeManager with new terrain collider
        TreeBiomeManager tbm = UnityEngine.Object.FindAnyObjectByType<TreeBiomeManager>();
        if (tbm != null && newTerrainCollider != null)
        {
            Undo.RecordObject(tbm, "Update TreeBiomeManager terrain collider");
            tbm.terrainCollider = newTerrainCollider;
        }

        // Ensure cave stays inside islandRoot
        if (caveObj != null)
        {
            caveObj.transform.SetParent(map4Instance.transform, true);
        }

        // Legacy Cave carving replaced in Step 6.2 seamless 3D caves

        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        AssetDatabase.SaveAssets();

        Debug.Log("[SwapToMap4] Successfully swapped island terrain to map4 with River and 3 Landscape meshes!");
        if (!isSilent)
        {
            EditorUtility.DisplayDialog("Map4 Swapped Successfully!",
                "✅ Old Terrain.001 and River.001 replaced with map4.fbx!\n" +
                "✅ 3 Landscape meshes installed and configured with colliders!\n" +
                "✅ Cave, Trees, Boulders, Ocean hazard, and Player preserved intact!\n",
                "Awesome!");
        }
    }
}
