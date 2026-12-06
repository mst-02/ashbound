using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class SetupDropPrefabs
{
    private const string PREFABS_DIR = "Assets/Prefabs/Environment";
    private const string ITEMS_DIR = "Assets/ScriptableObjects/Items";

    static SetupDropPrefabs()
    {
        EditorApplication.delayCall += BuildAndLinkAll;
    }

    [MenuItem("Tools/Ashbound/🔨 Build Tool Drop Prefabs & Link All Items")]
    public static void BuildAndLinkAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;

        BuildAxeDropPrefab();
        BuildPickaxeDropPrefab();

        LinkAllItemPrefabs();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SetupDropPrefabs] All Drop Prefabs built and linked successfully!");
    }

    private static void BuildAxeDropPrefab()
    {
        string prefabPath = $"{PREFABS_DIR}/Drop_Axe_Prefab.prefab";
        Mesh axeMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Models/Environment/Axe_Normalized_Mesh.asset");
        Material axeMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Items/Axe_Palette_Mat.mat");
        ItemData axeItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stone_axe.asset");

        if (axeMesh == null || axeMat == null)
        {
            Debug.LogWarning("[SetupDropPrefabs] Could not find Axe mesh or material!");
            return;
        }

        GameObject root = new GameObject("Drop_Axe_Prefab");
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.center = new Vector3(0f, 0.2f, 0f);
        sc.radius = 1.4f;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = axeItem;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        visual.transform.localScale = Vector3.one * 0.85f;

        MeshFilter mf = visual.AddComponent<MeshFilter>();
        mf.sharedMesh = axeMesh;
        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterial = axeMat;

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[SetupDropPrefabs] Saved {prefabPath}");
    }

    private static void BuildPickaxeDropPrefab()
    {
        string prefabPath = $"{PREFABS_DIR}/Drop_Pickaxe_Prefab.prefab";
        Mesh pickMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Art/Models/Environment/Pickaxe_Normalized_Mesh.asset");
        Material handleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Items/Pickaxe_Handle_Mat.mat");
        Material headMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Items/Pickaxe_Head_Mat.mat");
        ItemData pickItem = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stone_pickaxe.asset");

        if (pickMesh == null)
        {
            Debug.LogWarning("[SetupDropPrefabs] Could not find Pickaxe mesh!");
            return;
        }

        GameObject root = new GameObject("Drop_Pickaxe_Prefab");
        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.center = new Vector3(0f, 0.2f, 0f);
        sc.radius = 1.4f;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = pickItem;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        GameObject visual = new GameObject("VisualModel");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        visual.transform.localScale = Vector3.one * 0.85f;

        MeshFilter mf = visual.AddComponent<MeshFilter>();
        mf.sharedMesh = pickMesh;
        MeshRenderer mr = visual.AddComponent<MeshRenderer>();
        if (handleMat != null && headMat != null)
        {
            mr.sharedMaterials = new Material[] { handleMat, headMat };
        }
        else if (handleMat != null)
        {
            mr.sharedMaterial = handleMat;
        }

        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        Debug.Log($"[SetupDropPrefabs] Saved {prefabPath}");
    }

    private static void LinkAllItemPrefabs()
    {
        LinkItem("stone_axe", $"{PREFABS_DIR}/Drop_Axe_Prefab.prefab");
        LinkItem("iron_axe", $"{PREFABS_DIR}/Drop_Axe_Prefab.prefab");
        LinkItem("stone_pickaxe", $"{PREFABS_DIR}/Drop_Pickaxe_Prefab.prefab");
        LinkItem("iron_pickaxe", $"{PREFABS_DIR}/Drop_Pickaxe_Prefab.prefab");
        LinkItem("wood", $"{PREFABS_DIR}/Drop_Wood_Prefab.prefab");
        LinkItem("stick", $"{PREFABS_DIR}/Drop_Stick_Prefab.prefab");
        LinkItem("stone", $"{PREFABS_DIR}/Pickup_Stone_Prefab.prefab");
        LinkItem("rock", $"{PREFABS_DIR}/Pickup_Rock_Prefab.prefab");
        LinkItem("clean_meat", $"{PREFABS_DIR}/ChickenMeat_Drop.prefab");
        LinkItem("cooked_meat", $"{PREFABS_DIR}/ChickenMeat_Drop.prefab");
        LinkItem("corrupted_meat", $"{PREFABS_DIR}/ChickenMeat_Drop.prefab");
        LinkItem("white_egg", $"{PREFABS_DIR}/WhiteEgg_Drop.prefab");
        LinkItem("brown_egg", $"{PREFABS_DIR}/BrownEgg_Drop.prefab");
    }

    private static void LinkItem(string itemName, string prefabPath)
    {
        string assetPath = $"{ITEMS_DIR}/{itemName}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
        if (item == null) return;

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;

        if (item.worldDropPrefab != prefab)
        {
            item.worldDropPrefab = prefab;
            EditorUtility.SetDirty(item);
            Debug.Log($"[SetupDropPrefabs] Linked {itemName}.asset -> {prefabPath}");
        }
    }
}

