using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SetupBarrelAnd3DIcons
{
    private const string BARREL_FBX = "Assets/Art/Models/Environment/barrel.fbx";
    private const string BARREL_PALETTE_TGA = "Assets/Art/Textures/Environment/Barrel_Palette.tga";
    private const string BARREL_MAT = "Assets/Art/Materials/Environment/Barrel_Mat.mat";
    private const string BARREL_PREFAB = "Assets/Prefabs/Buildings/Barrel_Prefab.prefab";
    private const string BARREL_BUILDABLE = "Assets/Resources/Buildables/wooden_barrel.asset";

    private const string FISH_FBX = "Assets/Art/Models/Environment/fish.fbx";
    private const string FISH_PREFAB = "Assets/Prefabs/Environment/Fish_Prefab.prefab";
    private const string FISH_DROP_PREFAB = "Assets/Prefabs/Environment/Fish_Drop_Prefab.prefab";
    private const string RAW_FISH_ITEM = "Assets/ScriptableObjects/Items/raw_fish.asset";
    private const string CLEAN_MEAT_ITEM = "Assets/ScriptableObjects/Items/clean_meat.asset";

    private const string ICON_DIR = "Assets/Art/Textures/Items";

    static SetupBarrelAnd3DIcons()
    {
        EditorApplication.delayCall += AutoExecute;
    }

    private static void AutoExecute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
        ExecuteAll();
    }

    [MenuItem("Tools/Ashbound/🛢️ Setup Barrel, Fish & Generate 3D Icons")]
    public static void ExecuteAll()
    {
        Debug.Log("[SetupBarrelAnd3DIcons] === Starting Barrel Rescale, Fish Separation & 3D Icon Generation ===");

        // 1. Setup Fish Item Data & 3D Drop Prefab
        SetupFishItemAndDrop();

        // 2. Setup Barrel (Proper Human Scale 1m, Palette Material, Buildable & BarrelStorage)
        SetupBarrel();

        // 3. Render 3D Low-Poly Icons for All Core Items (including raw_fish_icon)
        RenderAll3DIcons();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[SetupBarrelAnd3DIcons] === Finished Successfully! ===");
    }

    // =========================================================================================
    // 1. FISH SEPARATION & DROP PREFAB SETUP
    // =========================================================================================
    public static void SetupFishItemAndDrop()
    {
        if (!Directory.Exists("Assets/Prefabs/Environment"))
        {
            Directory.CreateDirectory("Assets/Prefabs/Environment");
        }
        if (!Directory.Exists("Assets/ScriptableObjects/Items"))
        {
            Directory.CreateDirectory("Assets/ScriptableObjects/Items");
        }

        // 1. Create or Update raw_fish.asset ItemData
        ItemData rawFish = AssetDatabase.LoadAssetAtPath<ItemData>(RAW_FISH_ITEM);
        if (rawFish == null)
        {
            rawFish = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(rawFish, RAW_FISH_ITEM);
        }
        rawFish.itemId = "raw_fish";
        rawFish.itemName = "Raw Fish";
        rawFish.description = "Freshly caught island river fish. Can be cooked or stored in wooden barrels.";
        rawFish.category = ItemCategory.Consumable;
        rawFish.maxStackSize = 99;
        rawFish.isConsumable = true;
        rawFish.healthRestored = 15f;
        rawFish.hungerRestored = 25f;
        rawFish.thirstRestored = 0f;
        rawFish.sanityRestored = 0f;

        // 2. Update clean_meat.asset itemName to explicitly indicate Chicken Meat
        ItemData chickenMeat = AssetDatabase.LoadAssetAtPath<ItemData>(CLEAN_MEAT_ITEM);
        if (chickenMeat != null)
        {
            chickenMeat.itemName = "Chicken Meat";
            chickenMeat.description = "Raw farm-fresh chicken meat. Restores hunger and health when eaten or cooked.";
            EditorUtility.SetDirty(chickenMeat);
        }

        // 3. Build Fish Drop Prefab using actual fish.fbx model
        GameObject fishFbx = AssetDatabase.LoadAssetAtPath<GameObject>(FISH_FBX);
        if (fishFbx != null)
        {
            GameObject dropObj = new GameObject("Fish_Drop_Prefab");
            int interactLayer = LayerMask.NameToLayer("Interactable");
            if (interactLayer >= 0) dropObj.layer = interactLayer;

            SphereCollider col = dropObj.AddComponent<SphereCollider>();
            col.radius = 0.35f;
            col.isTrigger = true;

            WorldPickup wp = dropObj.AddComponent<WorldPickup>();
            wp.itemData = rawFish;
            wp.amount = 1;

            // Visual Child Model
            GameObject modelObj = new GameObject("Model");
            modelObj.transform.SetParent(dropObj.transform, false);
            modelObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            modelObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            modelObj.transform.localScale = Vector3.one * 0.18f;

            MeshFilter fbxMf = fishFbx.GetComponentInChildren<MeshFilter>(true);
            if (fbxMf != null)
            {
                MeshFilter mf = modelObj.AddComponent<MeshFilter>();
                mf.sharedMesh = fbxMf.sharedMesh;

                MeshRenderer mr = modelObj.AddComponent<MeshRenderer>();
                Material[] fishMats = new Material[]
                {
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Fish_Body_Mat.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Fish_Belly_Mat.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Fish_Fin_Mat.mat"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Environment/Fish_Eye_Mat.mat")
                };
                mr.sharedMaterials = fishMats;
            }

            GameObject savedDropPrefab = PrefabUtility.SaveAsPrefabAsset(dropObj, FISH_DROP_PREFAB);
            Object.DestroyImmediate(dropObj);

            rawFish.worldDropPrefab = savedDropPrefab;
            EditorUtility.SetDirty(rawFish);
            Debug.Log($"[SetupBarrelAnd3DIcons] Built Fish Drop Prefab: {FISH_DROP_PREFAB}");
        }

        // 4. Update Swimming Fish_Prefab.prefab to drop raw_fish.asset
        GameObject fishSwimPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FISH_PREFAB);
        if (fishSwimPrefab != null)
        {
            Fish fishComp = fishSwimPrefab.GetComponent<Fish>();
            if (fishComp != null)
            {
                fishComp.fishItemData = rawFish;
                EditorUtility.SetDirty(fishSwimPrefab);
                Debug.Log("[SetupBarrelAnd3DIcons] Updated Fish_Prefab to yield raw_fish!");
            }
        }
    }

    // =========================================================================
    // 2. BARREL SETUP (Rescale to 1.0m, Texture, Prefab & Storage)
    // =========================================================================
    public static void SetupBarrel()
    {
        if (!Directory.Exists("Assets/Prefabs/Buildings"))
        {
            Directory.CreateDirectory("Assets/Prefabs/Buildings");
        }
        if (!Directory.Exists("Assets/Resources/Buildables"))
        {
            Directory.CreateDirectory("Assets/Resources/Buildables");
        }

        // Configure Model Importer for barrel.fbx: Scale down 100x (FBX in cm -> Unity meters)
        ModelImporter mi = AssetImporter.GetAtPath(BARREL_FBX) as ModelImporter;
        if (mi != null)
        {
            mi.globalScale = 0.01f;
            mi.useFileUnits = true;
            mi.isReadable = true;
            mi.SaveAndReimport();
            Debug.Log("[SetupBarrel] Scaled barrel.fbx to globalScale 0.01 (height ~1.0m)");
        }

        // Configure Texture Importer for Palette
        if (File.Exists(BARREL_PALETTE_TGA))
        {
            TextureImporter ti = AssetImporter.GetAtPath(BARREL_PALETTE_TGA) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.filterMode = FilterMode.Point;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        // Create Barrel Material with URP Lit shader
        Texture2D paletteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BARREL_PALETTE_TGA);
        Material barrelMat = AssetDatabase.LoadAssetAtPath<Material>(BARREL_MAT);
        if (barrelMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            barrelMat = new Material(shader);
            AssetDatabase.CreateAsset(barrelMat, BARREL_MAT);
        }
        if (paletteTex != null)
        {
            barrelMat.SetTexture("_BaseMap", paletteTex);
            barrelMat.SetTexture("_MainTex", paletteTex);
        }
        barrelMat.SetColor("_BaseColor", Color.white);
        barrelMat.SetFloat("_Smoothness", 0.25f);
        barrelMat.SetFloat("_Cull", 0f); // Double-Sided / Both faces rendered
        barrelMat.doubleSidedGI = true;
        EditorUtility.SetDirty(barrelMat);

        // Load FBX Mesh
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(BARREL_FBX);
        if (fbx == null)
        {
            Debug.LogError($"[SetupBarrel] Could not find {BARREL_FBX}!");
            return;
        }

        MeshFilter fbxMf = fbx.GetComponentInChildren<MeshFilter>(true);
        if (fbxMf == null || fbxMf.sharedMesh == null)
        {
            Debug.LogError("[SetupBarrel] No MeshFilter found on barrel.fbx!");
            return;
        }

        // Build Barrel Prefab
        GameObject barrelObj = new GameObject("Barrel_Prefab");
        MeshFilter mf = barrelObj.AddComponent<MeshFilter>();
        mf.sharedMesh = fbxMf.sharedMesh;

        MeshRenderer mr = barrelObj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = barrelMat;

        // Solid Physics Collider (fits human-scale barrel: 1.0m tall, 0.45m radius)
        CapsuleCollider col = barrelObj.AddComponent<CapsuleCollider>();
        col.radius = 0.46f;
        col.height = 1.05f;
        col.center = new Vector3(0f, 0.52f, 0f);

        int bLayer = LayerMask.NameToLayer("Interactable");
        if (bLayer >= 0) barrelObj.layer = bLayer;

        // Add BuildableStructure component
        BuildableStructure bs = barrelObj.AddComponent<BuildableStructure>();

        // Add BarrelStorage component
        BarrelStorage storage = barrelObj.AddComponent<BarrelStorage>();
        storage.chickenMeatItem = AssetDatabase.LoadAssetAtPath<ItemData>(CLEAN_MEAT_ITEM);
        storage.rawFishItem = AssetDatabase.LoadAssetAtPath<ItemData>(RAW_FISH_ITEM);
        storage.maxCapacity = 30;
        storage.floorY = 0.08f;
        storage.layerHeight = 0.12f;
        storage.maxVisualPieces = 24;
        storage.enableVisualStacking = true;

        // Save Prefab
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(barrelObj, BARREL_PREFAB);
        Object.DestroyImmediate(barrelObj);
        Debug.Log($"[SetupBarrel] Successfully built and saved prefab: {BARREL_PREFAB}");

        // Create or Update BuildableData asset
        BuildableData bData = AssetDatabase.LoadAssetAtPath<BuildableData>(BARREL_BUILDABLE);
        if (bData == null)
        {
            bData = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bData, BARREL_BUILDABLE);
        }

        bData.buildableName = "Wooden Barrel";
        bData.buildableId = "wooden_barrel";
        bData.description = "A handcrafted low-poly wooden barrel reinforced with steel hoops. Dedicated food storage for Chicken Meat or Fish.";
        bData.category = BuildableCategory.Buildings;
        bData.builtPrefab = savedPrefab;
        bData.snapToGround = true;
        bData.alignToSlope = false;
        bData.groundClearance = 0.04f;
        bData.placementRange = 8f;

        // Assign resource requirements: 6 Wood + 2 Stone
        ItemData woodItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/wood.asset");
        ItemData stoneItem = AssetDatabase.LoadAssetAtPath<ItemData>("Assets/ScriptableObjects/Items/stone.asset");

        List<ResourceRequirement> reqs = new List<ResourceRequirement>();
        if (woodItem != null) reqs.Add(new ResourceRequirement { item = woodItem, amount = 6 });
        if (stoneItem != null) reqs.Add(new ResourceRequirement { item = stoneItem, amount = 2 });
        bData.requirements = reqs.ToArray();

        // Wire buildData back into prefab
        if (bs != null) bs.buildData = bData;

        EditorUtility.SetDirty(bData);
        Debug.Log($"[SetupBarrel] Successfully created BuildableData: {BARREL_BUILDABLE}");
    }

    // =========================================================================
    // 3. 3D LOW-POLY ICON RENDER STUDIO
    // =========================================================================
    public static void RenderAll3DIcons()
    {
        if (!Directory.Exists(ICON_DIR))
        {
            Directory.CreateDirectory(ICON_DIR);
        }

        // Setup Studio Scene
        GameObject studioRoot = new GameObject("__IconRenderStudio__");
        studioRoot.transform.position = new Vector3(1000f, 1000f, 1000f);

        GameObject camObj = new GameObject("StudioCamera");
        camObj.transform.SetParent(studioRoot.transform, false);
        camObj.transform.localPosition = new Vector3(0f, 0.15f, -2.4f);
        camObj.transform.localRotation = Quaternion.identity;

        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.fieldOfView = 34f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;

        // Key Directional Light
        GameObject lightObj1 = new GameObject("KeyLight");
        lightObj1.transform.SetParent(studioRoot.transform, false);
        lightObj1.transform.localRotation = Quaternion.Euler(38f, -42f, 0f);
        Light keyLight = lightObj1.AddComponent<Light>();
        keyLight.type = LightType.Directional;
        keyLight.color = new Color(1.0f, 0.98f, 0.94f);
        keyLight.intensity = 1.35f;

        // Soft Fill Light
        GameObject lightObj2 = new GameObject("FillLight");
        lightObj2.transform.SetParent(studioRoot.transform, false);
        lightObj2.transform.localRotation = Quaternion.Euler(-25f, 135f, 0f);
        Light fillLight = lightObj2.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.color = new Color(0.7f, 0.78f, 0.95f);
        fillLight.intensity = 0.65f;

        RenderTexture rt = new RenderTexture(256, 256, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 8;
        cam.targetTexture = rt;

        try
        {
            // 1. Pickaxe
            RenderModel(cam, studioRoot, "stone_pickaxe_icon.png", "Assets/Art/Models/Environment/pickaxe.fbx",
                new[] { "Assets/Art/Materials/Items/Pickaxe_Handle_Mat.mat", "Assets/Art/Materials/Items/Pickaxe_Head_Mat.mat" },
                new Vector3(0.05f, -0.05f, 0f), Quaternion.Euler(18f, -38f, -25f), 0.72f);

            RenderModel(cam, studioRoot, "iron_pickaxe_icon.png", "Assets/Art/Models/Environment/pickaxe.fbx",
                new[] { "Assets/Art/Materials/Items/Pickaxe_Handle_Mat.mat", "Assets/Art/Materials/Items/Pickaxe_Head_Mat.mat" },
                new Vector3(0.05f, -0.05f, 0f), Quaternion.Euler(18f, -38f, -25f), 0.72f);

            // 2. Axe
            RenderModel(cam, studioRoot, "stone_axe_icon.png", "Assets/Art/Models/Environment/axe.fbx",
                null, new Vector3(0.02f, -0.05f, 0f), Quaternion.Euler(20f, -40f, -22f), 0.75f);

            RenderModel(cam, studioRoot, "iron_axe_icon.png", "Assets/Art/Models/Environment/axe.fbx",
                null, new Vector3(0.02f, -0.05f, 0f), Quaternion.Euler(20f, -40f, -22f), 0.75f);

            // 3. Wood Log
            RenderModel(cam, studioRoot, "wood_icon.png", "Assets/Art/Models/Environment/wood.fbx",
                new[] { "Assets/Art/Materials/Environment/Wood_Drop_Mat.mat" },
                new Vector3(0f, 0f, 0f), Quaternion.Euler(22f, 48f, 15f), 0.78f);

            // 4. Stick Branch
            RenderModel(cam, studioRoot, "stick_icon.png", "Assets/Art/Models/Environment/Stick.fbx",
                new[] { "Assets/Art/Materials/Environment/Stick_Drop_Mat.mat" },
                new Vector3(0f, 0f, 0f), Quaternion.Euler(15f, 35f, -20f), 0.82f);

            // 5. Stone & Rock
            RenderModel(cam, studioRoot, "stone_icon.png", "Assets/Art/Models/Environment/ground rock.fbx",
                new[] { "Assets/Art/Materials/Environment/Rock_Boulder_Mat.mat" },
                new Vector3(0f, -0.05f, 0f), Quaternion.Euler(25f, -35f, 10f), 0.76f);

            RenderModel(cam, studioRoot, "rock_icon.png", "Assets/Art/Models/Environment/ground rock1.fbx",
                new[] { "Assets/Art/Materials/Environment/Rock_Boulder_Mat.mat" },
                new Vector3(0f, -0.05f, 0f), Quaternion.Euler(25f, 35f, -10f), 0.76f);

            // 6. Chicken Meat (drumstick)
            RenderModel(cam, studioRoot, "clean_meat_icon.png", "Assets/Art/Models/Environment/chicken meat.fbx",
                new[] { "Assets/Art/Materials/Environment/Part_Meat.mat", "Assets/Art/Materials/Environment/Part_Bone.mat" },
                new Vector3(0f, 0f, 0f), Quaternion.Euler(25f, -30f, 35f), 0.85f);

            RenderModel(cam, studioRoot, "cooked_meat_icon.png", "Assets/Art/Models/Environment/chicken meat.fbx",
                new[] { "Assets/Art/Materials/Environment/Part_Meat.mat", "Assets/Art/Materials/Environment/Part_Bone.mat" },
                new Vector3(0f, 0f, 0f), Quaternion.Euler(25f, -30f, 35f), 0.85f);

            // 7. Raw Fish (real 3D fish model!)
            RenderModel(cam, studioRoot, "raw_fish_icon.png", FISH_FBX,
                new[]
                {
                    "Assets/Art/Materials/Environment/Fish_Body_Mat.mat",
                    "Assets/Art/Materials/Environment/Fish_Belly_Mat.mat",
                    "Assets/Art/Materials/Environment/Fish_Fin_Mat.mat",
                    "Assets/Art/Materials/Environment/Fish_Eye_Mat.mat"
                },
                new Vector3(0f, 0f, 0f), Quaternion.Euler(75f, -35f, -20f), 0.42f);

            // 8. Barrel (human-scaled wooden barrel)
            RenderModel(cam, studioRoot, "wooden_barrel_icon.png", BARREL_FBX,
                new[] { BARREL_MAT },
                new Vector3(0f, -0.5f, 0f), Quaternion.Euler(18f, -28f, 0f), 0.78f);

            // 9. Campfire & Workstation
            RenderPrefab(cam, studioRoot, "campfire_icon.png", "Assets/Prefabs/Environment/Campfire_Prefab.prefab",
                new Vector3(0f, -0.15f, 0f), Quaternion.Euler(22f, -30f, 0f), 0.75f);

            RenderPrefab(cam, studioRoot, "crafting_table_icon.png", "Assets/Prefabs/Environment/CraftingTable_Prefab.prefab",
                new Vector3(0f, -0.1f, 0f), Quaternion.Euler(22f, -35f, 0f), 0.76f);

            RenderPrefab(cam, studioRoot, "furnace_icon.png", "Assets/Prefabs/Environment/Furnace_Prefab.prefab",
                new Vector3(0f, -0.15f, 0f), Quaternion.Euler(22f, -35f, 0f), 0.74f);
        }
        finally
        {
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(studioRoot);
        }

        // Reimport all rendered icons as Sprites with alpha transparency
        string[] allPngs = Directory.GetFiles(ICON_DIR, "*.png");
        foreach (var p in allPngs)
        {
            string assetPath = p.Replace("\\", "/");
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
        }

        // Wire icons to ItemData & BuildableData assets
        LinkItemIcon("stone_pickaxe", "stone_pickaxe_icon.png");
        LinkItemIcon("iron_pickaxe", "iron_pickaxe_icon.png");
        LinkItemIcon("stone_axe", "stone_axe_icon.png");
        LinkItemIcon("iron_axe", "iron_axe_icon.png");
        LinkItemIcon("wood", "wood_icon.png");
        LinkItemIcon("stick", "stick_icon.png");
        LinkItemIcon("stone", "stone_icon.png");
        LinkItemIcon("rock", "rock_icon.png");
        LinkItemIcon("clean_meat", "clean_meat_icon.png");
        LinkItemIcon("cooked_meat", "cooked_meat_icon.png");
        LinkItemIcon("raw_fish", "raw_fish_icon.png");

        // Wire barrel icon to BuildableData
        BuildableData barrelData = AssetDatabase.LoadAssetAtPath<BuildableData>(BARREL_BUILDABLE);
        if (barrelData != null)
        {
            Sprite barrelSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ICON_DIR}/wooden_barrel_icon.png");
            if (barrelSprite != null)
            {
                barrelData.icon = barrelSprite;
                EditorUtility.SetDirty(barrelData);
            }
        }
    }

    private static void RenderModel(Camera cam, GameObject parent, string outputName, string fbxPath, string[] matPaths, Vector3 offset, Quaternion rot, float scale)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            Debug.LogWarning($"[RenderModel] Could not find {fbxPath}");
            return;
        }

        GameObject inst = Object.Instantiate(fbx, parent.transform);
        inst.transform.localPosition = offset;
        inst.transform.localRotation = rot;
        inst.transform.localScale = Vector3.one * scale;

        // Apply materials if specified
        if (matPaths != null && matPaths.Length > 0)
        {
            MeshRenderer[] mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
            Material[] mats = new Material[matPaths.Length];
            for (int i = 0; i < matPaths.Length; i++)
            {
                mats[i] = AssetDatabase.LoadAssetAtPath<Material>(matPaths[i]);
            }
            foreach (var mr in mrs)
            {
                mr.sharedMaterials = mats;
            }
        }

        SaveCameraRender(cam, outputName);
        Object.DestroyImmediate(inst);
    }

    private static void RenderPrefab(Camera cam, GameObject parent, string outputName, string prefabPath, Vector3 offset, Quaternion rot, float scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) return;

        GameObject inst = Object.Instantiate(prefab, parent.transform);
        inst.transform.localPosition = offset;
        inst.transform.localRotation = rot;
        inst.transform.localScale = Vector3.one * scale;

        SaveCameraRender(cam, outputName);
        Object.DestroyImmediate(inst);
    }

    private static void SaveCameraRender(Camera cam, string fileName)
    {
        RenderTexture curRT = RenderTexture.active;
        RenderTexture.active = cam.targetTexture;

        cam.Render();

        Texture2D tex = new Texture2D(cam.targetTexture.width, cam.targetTexture.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, cam.targetTexture.width, cam.targetTexture.height), 0, 0);
        tex.Apply();

        RenderTexture.active = curRT;

        byte[] pngData = tex.EncodeToPNG();
        Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(ICON_DIR, fileName);
        File.WriteAllBytes(fullPath, pngData);
        Debug.Log($"[SetupBarrelAnd3DIcons] Rendered 3D low-poly icon: {fileName}");
    }

    private static void LinkItemIcon(string itemId, string iconName)
    {
        string itemPath = $"Assets/ScriptableObjects/Items/{itemId}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(itemPath);
        if (item == null) return;

        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ICON_DIR}/{iconName}");
        if (sp != null)
        {
            item.icon = sp;
            EditorUtility.SetDirty(item);
        }
    }
}
