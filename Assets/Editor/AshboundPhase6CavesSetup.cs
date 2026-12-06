using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates Step 6.2 cave mineral & ship-core items:
/// - Ensures coal is marked isFuel = true (fuelValue = 35f)
/// - Creates sulfur, rare_crystal, and ship_core_3
/// - Syncs AshboundAssetRegistry
/// </summary>
[InitializeOnLoad]
public static class AshboundPhase6CavesSetup
{
    private const string ItemsDir = "Assets/ScriptableObjects/Items";

    static AshboundPhase6CavesSetup()
    {
        EditorApplication.delayCall += EnsureStep62AssetsExist;
    }

    private static void EnsureStep62AssetsExist()
    {
        if (!File.Exists($"{ItemsDir}/sulfur.asset") ||
            !File.Exists($"{ItemsDir}/rare_crystal.asset") ||
            !File.Exists($"{ItemsDir}/ship_core_3.asset"))
        {
            SetupStep62(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Setup Step 6.2 (Cave Ores, Crystals & Ship Core #3)")]
    public static void SetupStep62Menu()
    {
        SetupStep62(silent: false);
    }

    public static void SetupStep62(bool silent = false)
    {
        Directory.CreateDirectory(ItemsDir);

        ItemData coal = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/coal.asset");
        if (coal != null)
        {
            coal.isFuel = true;
            if (coal.fuelValue < 25f) coal.fuelValue = 35f;
            EditorUtility.SetDirty(coal);
        }

        UpsertItem("sulfur", "Sulfur", "Bright yellow volcanic mineral mined in Caves. Used in advanced Torch & Ship Core crafting.", ItemCategory.Resource, 50);
        UpsertItem("rare_crystal", "Ashbound Crystal", "Luminous subterranean crystal dropped by Cave Monsters or mined deep in Arctic Caves.", ItemCategory.Resource, 50);
        UpsertItem("ship_core_3", "Cryo-Core Ship Core #3", "Sealed inside the Arctic Rune Vault alongside Lighter #3. Final core for the Escape Ship!", ItemCategory.Material, 5);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        if (!silent)
        {
            Debug.Log("[AshboundPhase6CavesSetup] Cave Sulfur, Ashbound Crystal, Coal fuel, and Ship Core #3 synced!");
        }
    }

    private static void UpsertItem(string id, string title, string desc, ItemCategory cat, int maxStack)
    {
        string path = $"{ItemsDir}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }

        item.itemId = id;
        item.itemName = title;
        item.description = desc;
        item.category = cat;
        item.maxStackSize = maxStack;
        EditorUtility.SetDirty(item);
    }
}
