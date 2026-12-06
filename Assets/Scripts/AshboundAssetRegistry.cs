using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central build-safe asset registry stored at Assets/Resources/AshboundAssetRegistry.asset.
/// Eliminates runtime #if UNITY_EDITOR AssetDatabase calls so all Items, Recipes, Prefabs,
/// Materials, Meshes, and Textures work identically in the Editor and standalone Builds.
/// </summary>
[CreateAssetMenu(fileName = "AshboundAssetRegistry", menuName = "Ashbound/Asset Registry")]
public class AshboundAssetRegistry : ScriptableObject
{
    public const string ResourcePath = "AshboundAssetRegistry";

    [Serializable]
    public struct PrefabEntry
    {
        public string key;
        public GameObject prefab;
    }

    [Serializable]
    public struct MaterialEntry
    {
        public string key;
        public Material material;
    }

    [Serializable]
    public struct MeshEntry
    {
        public string key;
        public Mesh mesh;
    }

    [Serializable]
    public struct TextureEntry
    {
        public string key;
        public Texture2D texture;
    }

    [Header("Core Data")]
    public List<ItemData> items = new List<ItemData>();
    public List<CraftingRecipe> recipes = new List<CraftingRecipe>();

    [Header("Prefabs, Models & VFX")]
    public List<PrefabEntry> prefabs = new List<PrefabEntry>();

    [Header("Materials, Meshes & Textures")]
    public List<MaterialEntry> materials = new List<MaterialEntry>();
    public List<MeshEntry> meshes = new List<MeshEntry>();
    public List<TextureEntry> textures = new List<TextureEntry>();

    private static AshboundAssetRegistry _instance;
    public static AshboundAssetRegistry Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<AshboundAssetRegistry>(ResourcePath);
                if (_instance != null)
                {
                    _instance.BuildLookupCaches();
                }
            }
            return _instance;
        }
    }

    public static void InvalidateCache()
    {
        if (_instance != null) _instance.BuildLookupCaches();
        _instance = null;
    }

    private Dictionary<string, ItemData> _itemLookup;
    private Dictionary<string, GameObject> _prefabLookup;
    private Dictionary<string, Material> _materialLookup;
    private Dictionary<string, Mesh> _meshLookup;
    private Dictionary<string, Texture2D> _textureLookup;

    private void OnEnable()
    {
        BuildLookupCaches();
    }

    public void BuildLookupCaches()
    {
        _itemLookup = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
        if (items != null)
        {
            foreach (var item in items)
            {
                if (item == null) continue;
                RegisterKey(_itemLookup, item.name, item);
                RegisterKey(_itemLookup, item.itemId, item);
                RegisterKey(_itemLookup, item.itemName, item);
            }
        }

        _prefabLookup = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);
        if (prefabs != null)
        {
            foreach (var entry in prefabs)
            {
                if (entry.prefab == null) continue;
                RegisterKey(_prefabLookup, entry.key, entry.prefab);
                RegisterKey(_prefabLookup, entry.prefab.name, entry.prefab);
            }
        }

        _materialLookup = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        if (materials != null)
        {
            foreach (var entry in materials)
            {
                if (entry.material == null) continue;
                RegisterKey(_materialLookup, entry.key, entry.material);
                RegisterKey(_materialLookup, entry.material.name, entry.material);
            }
        }

        _meshLookup = new Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);
        if (meshes != null)
        {
            foreach (var entry in meshes)
            {
                if (entry.mesh == null) continue;
                RegisterKey(_meshLookup, entry.key, entry.mesh);
                RegisterKey(_meshLookup, entry.mesh.name, entry.mesh);
            }
        }

        _textureLookup = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
        if (textures != null)
        {
            foreach (var entry in textures)
            {
                if (entry.texture == null) continue;
                RegisterKey(_textureLookup, entry.key, entry.texture);
                RegisterKey(_textureLookup, entry.texture.name, entry.texture);
            }
        }
    }

    private static void RegisterKey<T>(Dictionary<string, T> dict, string rawKey, T value)
    {
        if (string.IsNullOrWhiteSpace(rawKey)) return;
        string normalized = NormalizeKey(rawKey);
        if (!dict.ContainsKey(normalized))
        {
            dict[normalized] = value;
        }
    }

    private static string NormalizeKey(string rawKey)
    {
        string k = rawKey.Trim();
        int slash = k.LastIndexOf('/');
        if (slash >= 0) k = k.Substring(slash + 1);
        int dot = k.LastIndexOf('.');
        if (dot > 0) k = k.Substring(0, dot);
        return k;
    }

    public static ItemData GetItem(string keyOrId)
    {
        if (string.IsNullOrWhiteSpace(keyOrId)) return null;
        var reg = Instance;
        if (reg == null) return Resources.Load<ItemData>(keyOrId);
        if (reg._itemLookup == null) reg.BuildLookupCaches();
        reg._itemLookup.TryGetValue(NormalizeKey(keyOrId), out ItemData result);
        return result;
    }

    public static GameObject GetPrefab(string keyOrPath)
    {
        if (string.IsNullOrWhiteSpace(keyOrPath)) return null;
        var reg = Instance;
        if (reg == null) return Resources.Load<GameObject>(keyOrPath);
        if (reg._prefabLookup == null) reg.BuildLookupCaches();
        reg._prefabLookup.TryGetValue(NormalizeKey(keyOrPath), out GameObject result);
        return result;
    }

    public static Material GetMaterial(string keyOrPath)
    {
        if (string.IsNullOrWhiteSpace(keyOrPath)) return null;
        var reg = Instance;
        if (reg == null) return null;
        if (reg._materialLookup == null) reg.BuildLookupCaches();
        reg._materialLookup.TryGetValue(NormalizeKey(keyOrPath), out Material result);
        return result;
    }

    public static Mesh GetMesh(string keyOrPath)
    {
        if (string.IsNullOrWhiteSpace(keyOrPath)) return null;
        var reg = Instance;
        if (reg == null) return null;
        if (reg._meshLookup == null) reg.BuildLookupCaches();
        reg._meshLookup.TryGetValue(NormalizeKey(keyOrPath), out Mesh result);
        return result;
    }

    public static Texture2D GetTexture(string keyOrPath)
    {
        if (string.IsNullOrWhiteSpace(keyOrPath)) return null;
        var reg = Instance;
        if (reg == null) return Resources.Load<Texture2D>(keyOrPath);
        if (reg._textureLookup == null) reg.BuildLookupCaches();
        reg._textureLookup.TryGetValue(NormalizeKey(keyOrPath), out Texture2D result);
        return result;
    }

    public static IReadOnlyList<CraftingRecipe> GetAllRecipes()
    {
        var reg = Instance;
        return reg != null && reg.recipes != null ? reg.recipes : Array.Empty<CraftingRecipe>();
    }

    public static IReadOnlyList<ItemData> GetAllItems()
    {
        var reg = Instance;
        return reg != null && reg.items != null ? reg.items : Array.Empty<ItemData>();
    }
}
