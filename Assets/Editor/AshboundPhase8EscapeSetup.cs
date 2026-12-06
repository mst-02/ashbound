using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 8.1 ship_core_1 (Ancient Heartwood Ship Core #1) and syncs AshboundAssetRegistry.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase8EscapeSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";

    static AshboundPhase8EscapeSetup()
    {
        EditorApplication.delayCall += EnsureStep81AssetsExist;
    }

    private static void EnsureStep81AssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/ship_core_1.asset"))
        {
            SetupStep81(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 8.1 (Escape Ship Core #1)")]
    public static void SetupStep81Menu()
    {
        SetupStep81(silent: false);
    }

    public static void SetupStep81(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);
        string path = $"{ItemsDir}/ship_core_1.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = "ship_core_1";
        item.itemName = "Heartwood Ship Core #1";
        item.description = "Forged nautical core recovered inside the Home Island Iron Cavern. Needed to rebuild the Escape Ship.";
        item.category = ItemCategory.Material;
        item.maxStackSize = 5;
        EditorUtility.SetDirty(item);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase8EscapeSetup] ship_core_1 synced to AshboundAssetRegistry!");
        }
    }
}
