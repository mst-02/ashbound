using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class ApplySimpleFireAndPopulateEnvironment
{
    private static readonly string LOG_PATH = "Temp/SimpleFireSetupLog.txt";

    [MenuItem("Tools/Ashbound/🔥 Setup SimpleFire & Repopulate Island")]
    public static void RunManual()
    {
        Run();
    }

    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[ApplySimpleFire] Skipping editor setup during play mode.");
            return;
        }

        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.Contains("SampleScene"))
        {
            try
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ApplySimpleFire] Could not open scene: " + ex.Message);
            }
        }

        string report = $"=== SIMPLEFIRE & ENVIRONMENT REPOPULATION AT {DateTime.Now} ===\n";

        // 1. Remove duplicate TreeBiomeManager GameObjects (keep only on Managers)
        TreeBiomeManager[] allTbms = UnityEngine.Object.FindObjectsByType<TreeBiomeManager>(FindObjectsInactive.Include);
        foreach (var tbm in allTbms)
        {
            if (tbm.gameObject.name.Equals("TreeBiomeManager", StringComparison.OrdinalIgnoreCase))
            {
                report += $"Destroyed duplicate standalone TreeBiomeManager on '{tbm.gameObject.name}' (ID: {tbm.gameObject.GetInstanceID()})\n";
                Undo.DestroyObjectImmediate(tbm.gameObject);
            }
        }

        // 2. Setup Campfire with SimpleFire
        Campfire cf = UnityEngine.Object.FindAnyObjectByType<Campfire>();
        if (cf != null)
        {
            cf.transform.localScale = Vector3.one;

            // Remove any old procedural primitive visual child
            Transform oldVisual = cf.transform.Find("Campfire_Structure_Visual");
            if (oldVisual != null) Undo.DestroyObjectImmediate(oldVisual.gameObject);
            Transform oldFlame = cf.transform.Find("Flame_Particles");
            if (oldFlame != null) Undo.DestroyObjectImmediate(oldFlame.gameObject);

            // Assign SimpleFire prefabs
            cf.firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleFire/Prefabs/SimpleFire_URP/Fire1.prefab");
            cf.woodModelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SimpleFire/Models/Wood.FBX");

            cf.SnapToGround();
            cf.EnsureFireVFXAndVisuals();

            report += $"Campfire configured with SimpleFire Fire1 & Wood.FBX at {cf.transform.position}\n";
        }

        // 3. Populate Island Environment via primary TreeBiomeManager
        TreeBiomeManager mainTbm = UnityEngine.Object.FindAnyObjectByType<TreeBiomeManager>();
        if (mainTbm != null)
        {
            mainTbm.EnsureContainers();
            mainTbm.EnsurePrefabsAndTerrain();
            mainTbm.GenerateBiomes();

            int treesCount = mainTbm.treesContainer != null ? mainTbm.treesContainer.childCount : 0;
            int bouldersCount = mainTbm.bouldersContainer != null ? mainTbm.bouldersContainer.childCount : 0;
            int pickupsCount = mainTbm.pickupsContainer != null ? mainTbm.pickupsContainer.childCount : 0;
            int grassCount = mainTbm.grassContainer != null ? mainTbm.grassContainer.childCount : 0;

            report += $"Island Population Success:\n";
            report += $"  Trees: {treesCount}\n";
            report += $"  Boulders: {bouldersCount}\n";
            report += $"  Ground Pickups: {pickupsCount}\n";
            report += $"  Interactive Grass: {grassCount}\n";
        }
        else
        {
            report += "ERROR: No TreeBiomeManager found in scene!\n";
        }

        // Save scene
        if (scene.isLoaded && !EditorApplication.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            report += "SampleScene saved successfully.\n";
        }

        Directory.CreateDirectory("Temp");
        File.WriteAllText(LOG_PATH, report);
        Debug.Log("[ApplySimpleFire] Completed! Log written to " + LOG_PATH);
    }
}
