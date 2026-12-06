using UnityEditor;
using UnityEngine;

public static class RunEnvironmentRegeneration
{
    [MenuItem("Tools/Ashbound/🌟 1-Click Fix: Cave Entrance & All 3D Buildings")]
    public static void RunCaveAndBuildablesFix()
    {
        Debug.Log("[RunEnvironmentRegeneration] Applying complete fix for Cave Entrance and 3D Buildables...");
        try
        {
            BuildablePrefabsGenerator.GenerateAndBindAll();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[RunEnvironmentRegeneration] Error generating buildable prefabs: " + ex.Message);
        }

        Debug.Log("[RunEnvironmentRegeneration] Legacy CaveAndTerrainManager replaced by Step 6 seamless 3D caves.");
    }

    [MenuItem("Tools/Ashbound/Regenerate Island Environment Now")]
    public static void Run()
    {
        Debug.Log("[RunEnvironmentRegeneration] Setting up environment prefabs and scattering island...");
        EnvironmentAssetsSetup.SetupPrefabsAndScatterIsland();
        InspectEnvironmentPrefabs.InspectAndLog();
        Debug.Log("[RunEnvironmentRegeneration] Done scattering environment and logged inspection!");
    }
}
