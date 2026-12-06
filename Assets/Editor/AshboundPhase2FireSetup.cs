using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Creates/updates Step 2.1 ItemData assets (lighter.asset and torch.asset stack limit)
/// and syncs AshboundAssetRegistry automatically.
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase2FireSetup
{
    private const string LighterPath = "Assets/ScriptableObjects/Items/lighter.asset";
    private const string TorchPath = "Assets/ScriptableObjects/Items/torch.asset";

    static AshboundPhase2FireSetup()
    {
        EditorApplication.delayCall += EnsureFireItemsExist;
    }

    private static void EnsureFireItemsExist()
    {
        bool dirty = false;

        if (!File.Exists(LighterPath))
        {
            CreateOrUpdateLighterAsset();
            dirty = true;
        }

        ItemData torch = AssetDatabase.LoadAssetAtPath<ItemData>(TorchPath);
        if (torch != null && torch.maxStackSize != 1)
        {
            torch.maxStackSize = 1;
            EditorUtility.SetDirty(torch);
            dirty = true;
        }

        if (dirty)
        {
            AssetDatabase.SaveAssets();
            AshboundRegistryBuilder.SyncRegistry(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 2.1 (Lighter & Torch Assets)")]
    public static void SetupStep2FireMenu()
    {
        CreateOrUpdateLighterAsset();

        ItemData torch = AssetDatabase.LoadAssetAtPath<ItemData>(TorchPath);
        if (torch != null)
        {
            torch.maxStackSize = 1;
            EditorUtility.SetDirty(torch);
        }

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: false);
        Debug.Log("[AshboundPhase2FireSetup] Lighter & Torch assets configured and synced!");
    }

    private static void CreateOrUpdateLighterAsset()
    {
        if (!Directory.Exists("Assets/ScriptableObjects/Items"))
        {
            Directory.CreateDirectory("Assets/ScriptableObjects/Items");
        }

        ItemData lighter = AssetDatabase.LoadAssetAtPath<ItemData>(LighterPath);
        if (lighter == null)
        {
            lighter = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(lighter, LighterPath);
        }

        lighter.itemId = "lighter";
        lighter.itemName = "Sailor's Lighter";
        lighter.description = "Single-use flint lighter. Ignites an extinguished Campfire once, then breaks. Only 3 exist across the archipelago.";
        lighter.category = ItemCategory.Special;
        lighter.maxStackSize = 1;
        lighter.isFuel = false;
        lighter.isConsumable = false;

        EditorUtility.SetDirty(lighter);
    }
}
