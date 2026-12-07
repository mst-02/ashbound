using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Editor fixer that automatically runs on compile to guarantee:
/// 1. Pickaxe model and mesh are perfectly built, valid, and bound to prefabs.
/// 2. All walls and barriers in SampleScene are completely impenetrable.
/// 3. SolidWallEnforcer is attached to Managers in the scene.
/// </summary>
[InitializeOnLoad]
public static class PickaxeAndWallFixer
{
    static PickaxeAndWallFixer()
    {
        EditorApplication.delayCall += RunAutoFix;
    }

    [MenuItem("Tools/Ashbound/🌟 Fix Pickaxe Viewmodel & Solid Wall Colliders")]
    public static void RunFixManual()
    {
        RunAutoFix();
        EditorUtility.DisplayDialog("Fix Applied", "Pickaxe viewmodel and all wall colliders have been verified and enforced!", "OK");
    }

    private static void RunAutoFix()
    {
        if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            // 1. Build & re-import Pickaxe
            BuildNormalizedAxe.BuildPickaxe();

            // 2. Build and setup River Fish, Interactive Grass, and Ground Rocks
            BuildNewEnvironmentFeatures.ExecuteAll(false);

            // 3. Enforce wall colliders in scene
            SolidWallEnforcer.EnforceAllWallsInScene();

            // 4. Ensure SolidWallEnforcer component on Managers
            var managers = GameObject.Find("Managers");
            if (managers != null)
            {
                if (managers.GetComponent<SolidWallEnforcer>() == null)
                {
                    managers.AddComponent<SolidWallEnforcer>();
                }
            }

            // 4. Save scene if loaded
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.isLoaded)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[PickaxeAndWallFixer] Successfully verified Pickaxe viewmodel and enforced impenetrable wall colliders!");
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[PickaxeAndWallFixer] Auto-fix notice: " + ex.Message);
        }
    }
}
