using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically populates Assets/Resources/AshboundAssetRegistry.asset so runtime scripts
/// never rely on #if UNITY_EDITOR AssetDatabase calls.
/// </summary>
[InitializeOnLoad]
public static class AshboundRegistryBuilder
{
    private const string RegistryAssetPath = "Assets/Resources/AshboundAssetRegistry.asset";

    static AshboundRegistryBuilder()
    {
        EditorApplication.delayCall += EnsureRegistryExists;
    }

    private static void EnsureRegistryExists()
    {
        var existing = AssetDatabase.LoadAssetAtPath<AshboundAssetRegistry>(RegistryAssetPath);
        if (existing == null || existing.items == null || existing.items.Count == 0)
        {
            SyncRegistry(silent: true);
        }
    }

    [MenuItem("Tools/Ashbound/Sync Asset Registry (Build Safe)")]
    public static void SyncRegistryMenu()
    {
        SyncRegistry(silent: false);
    }

    public static void SyncRegistry(bool silent = false)
    {
        if (!Directory.Exists("Assets/Resources"))
        {
            Directory.CreateDirectory("Assets/Resources");
        }

        var registry = AssetDatabase.LoadAssetAtPath<AshboundAssetRegistry>(RegistryAssetPath);
        if (registry == null)
        {
            registry = ScriptableObject.CreateInstance<AshboundAssetRegistry>();
            AssetDatabase.CreateAsset(registry, RegistryAssetPath);
        }

        // 1. Items
        registry.items = LoadAllAssetsOfType<ItemData>(new[] { "Assets/ScriptableObjects/Items" });

        // 2. Recipes
        registry.recipes = LoadAllAssetsOfType<CraftingRecipe>(new[] { "Assets/ScriptableObjects/Recipes" });

        // 3. Prefabs & Key FBX Models
        var prefabsList = new List<AshboundAssetRegistry.PrefabEntry>();
        var seenPrefabs = new HashSet<string>();

        AddAssetsAsPrefabs(prefabsList, seenPrefabs, new[]
        {
            "Assets/Prefabs",
            "Assets/Resources/DropPrefabs",
            "Assets/Resources/HeldModels",
            "Assets/SimpleFire/Prefabs/SimpleFire_URP"
        });

        // Specific FBX / model prefabs referenced at runtime
        string[] extraModelPaths =
        {
            "Assets/Art/Models/Environment/chicken_meat.fbx",
            "Assets/Art/Models/Environment/chicken meat.fbx",
            "Assets/Art/Models/Environment/fish.fbx",
            "Assets/Art/Models/Environment/feather.fbx",
            "Assets/Art/Models/Environment/pickaxe.fbx",
            "Assets/Art/Models/Environment/ground rock.fbx",
            "Assets/Art/Models/Environment/chicken1.fbx",
            "Assets/Art/Models/Environment/chicken2.fbx",
            "Assets/Art/Models/Environment/chicken 2.fbx",
            "Assets/Art/Models/Environment/Chicken1.fbx",
            "Assets/Art/Models/Environment/Chicken2.fbx",
            "Assets/Art/Models/Environment/BrownEgg.fbx",
            "Assets/Art/Models/Environment/WhiteEgg.fbx",
            "Assets/Art/Models/Environment/brown egg.fbx",
            "Assets/Art/Models/Environment/white egg.fbx",
            "Assets/Art/Models/Environment/grass.fbx",
            "Assets/Art/Models/Environment/grass1.fbx",
            "Assets/Art/Models/Environment/grass2.fbx",
            "Assets/Art/Models/Environment/grass3.fbx",
            "Assets/Art/Models/Environment/CHARACTER.fbx",
            "Assets/SimpleFire/Models/Wood.FBX"
        };
        foreach (string path in extraModelPaths)
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go != null)
            {
                string key = Path.GetFileNameWithoutExtension(path);
                if (seenPrefabs.Add(key.ToLowerInvariant()))
                {
                    prefabsList.Add(new AshboundAssetRegistry.PrefabEntry { key = key, prefab = go });
                }
            }
        }
        registry.prefabs = prefabsList;

        // 4. Materials
        var matList = new List<AshboundAssetRegistry.MaterialEntry>();
        var seenMats = new HashSet<string>();
        foreach (var mat in LoadAllAssetsOfType<Material>(new[]
        {
            "Assets/Art/Materials",
            "Assets/SimpleFire/Materials/URP"
        }))
        {
            if (mat != null && seenMats.Add(mat.name.ToLowerInvariant()))
            {
                matList.Add(new AshboundAssetRegistry.MaterialEntry { key = mat.name, material = mat });
            }
        }
        registry.materials = matList;

        // 5. Meshes
        var meshList = new List<AshboundAssetRegistry.MeshEntry>();
        var seenMeshes = new HashSet<string>();
        foreach (var mesh in LoadAllAssetsOfType<Mesh>(new[] { "Assets/Art/Models/Environment" }))
        {
            if (mesh != null && seenMeshes.Add(mesh.name.ToLowerInvariant()))
            {
                meshList.Add(new AshboundAssetRegistry.MeshEntry { key = mesh.name, mesh = mesh });
            }
        }
        registry.meshes = meshList;

        // 6. Textures
        var texList = new List<AshboundAssetRegistry.TextureEntry>();
        string[] extraTexPaths =
        {
            "Assets/Art/Textures/Environment/Terrain.001_Color.png"
        };
        foreach (string path in extraTexPaths)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null)
            {
                texList.Add(new AshboundAssetRegistry.TextureEntry { key = tex.name, texture = tex });
            }
        }
        Texture2D featherTex = Resources.Load<Texture2D>("Chicken_Feather_Texture");
        if (featherTex != null)
        {
            texList.Add(new AshboundAssetRegistry.TextureEntry { key = "Chicken_Feather_Texture", texture = featherTex });
        }
        registry.textures = texList;

        registry.BuildLookupCaches();
        EditorUtility.SetDirty(registry);
        AssetDatabase.SaveAssets();
        AshboundAssetRegistry.InvalidateCache();

        if (!silent)
        {
            Debug.Log($"[AshboundRegistryBuilder] Synced {registry.items.Count} items, {registry.recipes.Count} recipes, {registry.prefabs.Count} prefabs, {registry.materials.Count} materials, {registry.meshes.Count} meshes.");
        }
    }

    private static List<T> LoadAllAssetsOfType<T>(string[] searchFolders) where T : Object
    {
        var list = new List<T>();
        var existingFolders = new List<string>();
        foreach (string folder in searchFolders)
        {
            if (AssetDatabase.IsValidFolder(folder)) existingFolders.Add(folder);
        }
        if (existingFolders.Count == 0) return list;

        string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", existingFolders.ToArray());
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null && !list.Contains(asset))
            {
                list.Add(asset);
            }
        }
        return list;
    }

    private static void AddAssetsAsPrefabs(List<AshboundAssetRegistry.PrefabEntry> list, HashSet<string> seen, string[] searchFolders)
    {
        foreach (var go in LoadAllAssetsOfType<GameObject>(searchFolders))
        {
            if (go == null) continue;
            string key = go.name;
            if (seen.Add(key.ToLowerInvariant()))
            {
                list.Add(new AshboundAssetRegistry.PrefabEntry { key = key, prefab = go });
            }
        }
    }
}
