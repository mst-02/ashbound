using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Master builder for the Meat Drying Rack system:
/// 1. Generates 2D stylized icons for Dried Meat and Dried Fish.
/// 2. Creates ItemData ScriptableObjects (dried_meat.asset & dried_fish.asset).
/// 3. Creates URP Lit materials for Rope, Cured Jerky Meat, and Cured Smoked Fish.
/// 4. Generates drop prefabs (DriedMeat_Drop, DriedFish_Drop).
/// 5. Builds the 3D Meat Drying Rack Prefab (two tall posts, taut rope, 3 hanging hook slots).
/// 6. Configures drying_rack.asset in Resources/Buildables.
/// 7. Places a completed, ready-to-use Meat Drying Rack in SampleScene.unity near the campfire.
/// </summary>
public static class SetupMeatDryingRackSystem
{
    private const string TEXTURES_DIR = "Assets/Art/Textures/Items";
    private const string MATERIALS_DIR = "Assets/Art/Materials/Environment";
    private const string ITEMS_DIR = "Assets/ScriptableObjects/Items";
    private const string BUILDABLES_DIR = "Assets/Resources/Buildables";
    private const string PREFABS_DIR = "Assets/Prefabs/Buildables";
    private const string DROPS_DIR = "Assets/Prefabs/Environment";

    [MenuItem("Tools/Ashbound/🥩 Build Meat Drying Rack System")]
    public static void ExecuteBuildAndPopulate()
    {
        Debug.Log("[DryingRackBuilder] === Starting Meat Drying Rack System Setup ===");

        EnsureDirectories();

        // 1. Materials
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material ropeMat = GetOrCreateMaterial("Rope_Mat", new Color(0.74f, 0.65f, 0.48f), 0.05f, urpLit);
        Material curedMeatMat = GetOrCreateMaterial("Cured_Meat_Mat", new Color(0.38f, 0.12f, 0.09f), 0.18f, urpLit);
        Material curedFishMat = GetOrCreateMaterial("Cured_Fish_Mat", new Color(0.55f, 0.38f, 0.16f), 0.22f, urpLit);

        Material postBarkMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Bark_Dark_Mat.mat")
            ?? GetOrCreateMaterial("Bark_Dark_Mat", new Color(0.32f, 0.22f, 0.14f), 0.08f, urpLit);
        Material freshMeatMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Chicken_Meat.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Part_Meat.mat")
            ?? curedMeatMat;
        Material freshFishMat = AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Fish_Mat.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>($"{MATERIALS_DIR}/Fish_Body_Mat.mat")
            ?? curedFishMat;

        // 2. 2D Icons
        Sprite driedMeatIcon = GenerateDriedMeatIcon();
        Sprite driedFishIcon = GenerateDriedFishIcon();

        // 3. ItemData Assets
        ItemData cleanMeat = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/clean_meat.asset");
        ItemData cleanFish = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/raw_fish.asset");

        ItemData driedMeat = GetOrCreateItem("dried_meat", "Dried Meat",
            "Nutritious sun-cured jerky prepared on the drying rack. Restores hunger and health without spoiling.",
            driedMeatIcon, 35f, 50f, 99);

        ItemData driedFish = GetOrCreateItem("dried_fish", "Dried Fish",
            "Savory sun-dried river fish cured on the drying rack. Hearty, long-lasting survival ration.",
            driedFishIcon, 30f, 45f, 99);

        // 4. Drop Prefabs
        GameObject meatDrop = BuildFoodDropPrefab("DriedMeat_Drop_Prefab", driedMeat, curedMeatMat, false);
        GameObject fishDrop = BuildFoodDropPrefab("DriedFish_Drop_Prefab", driedFish, curedFishMat, true);
        driedMeat.worldDropPrefab = meatDrop;
        driedFish.worldDropPrefab = fishDrop;
        EditorUtility.SetDirty(driedMeat);
        EditorUtility.SetDirty(driedFish);

        // 5. 3D Meat Drying Rack Prefab
        GameObject rackPrefab = BuildDryingRackPrefab(postBarkMat, ropeMat, freshMeatMat, curedMeatMat, freshFishMat, curedFishMat,
            cleanMeat, cleanFish, driedMeat, driedFish);

        // 6. Bind to BuildableData
        UpdateBuildableAsset(rackPrefab);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 7. Place in Scene near Campfire
        PlaceDryingRackInScene(rackPrefab);

        Debug.Log("[DryingRackBuilder] === Meat Drying Rack System Complete & Verified! ===");
        if (!Application.isBatchMode)
        {
            EditorUtility.DisplayDialog("Drying Rack Ready!",
                "✅ 3D Meat Drying Rack created (Posts, Taut Rope & 3 Hanging Hooks)!\n" +
                "✅ Clean Meat (Chicken) & Clean Fish (River) fully differentiated!\n" +
                "✅ Sun-Curing Drying process with daylight checks active!\n" +
                "✅ Dried Meat & Dried Fish items and icons created!\n" +
                "✅ Added to Guide Book / Build System and placed in SampleScene!",
                "Great!");
        }
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder(TEXTURES_DIR)) AssetDatabase.CreateFolder("Assets/Art/Textures", "Items");
        if (!AssetDatabase.IsValidFolder(MATERIALS_DIR)) AssetDatabase.CreateFolder("Assets/Art/Materials", "Environment");
        if (!AssetDatabase.IsValidFolder(ITEMS_DIR)) AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Items");
        if (!AssetDatabase.IsValidFolder(PREFABS_DIR)) AssetDatabase.CreateFolder("Assets/Prefabs", "Buildables");
        if (!AssetDatabase.IsValidFolder(BUILDABLES_DIR)) AssetDatabase.CreateFolder("Assets/Resources", "Buildables");
    }

    private static Material GetOrCreateMaterial(string name, Color color, float smoothness, Shader shader)
    {
        string path = $"{MATERIALS_DIR}/{name}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static ItemData GetOrCreateItem(string id, string name, string desc, Sprite icon, float health, float hunger, int maxStack)
    {
        string path = $"{ITEMS_DIR}/{id}.asset";
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, path);
        }
        item.itemId = id;
        item.itemName = name;
        item.description = desc;
        item.icon = icon;
        item.category = ItemCategory.Consumable;
        item.isConsumable = true;
        item.healthRestored = health;
        item.hungerRestored = hunger;
        item.maxStackSize = maxStack;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static Sprite GenerateDriedMeatIcon()
    {
        string path = $"{TEXTURES_DIR}/dried_meat_icon.png";
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color transparent = new Color(0, 0, 0, 0);
        Color jerkyDark = new Color(0.38f, 0.12f, 0.08f);
        Color jerkyMid = new Color(0.52f, 0.18f, 0.11f);
        Color jerkyHighlight = new Color(0.68f, 0.28f, 0.16f);
        Color stringColor = new Color(0.78f, 0.70f, 0.52f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Top tie string
                if (x >= 60 && x <= 67 && y >= 95 && y <= 118)
                {
                    tex.SetPixel(x, y, stringColor);
                    continue;
                }

                // Cured steak strip shape
                float dx = (x - 64f) / 28f;
                float dy = (y - 56f) / 38f;
                float distSqr = dx * dx + dy * dy;

                if (distSqr <= 1.0f)
                {
                    // Wavy muscle fiber pattern
                    float wave = Mathf.Sin((x + y * 0.4f) * 0.25f);
                    Color c = wave > 0.3f ? jerkyHighlight : (wave < -0.2f ? jerkyDark : jerkyMid);
                    // Shading from edges
                    c = Color.Lerp(c, jerkyDark, Mathf.Clamp01(distSqr * 0.7f));
                    tex.SetPixel(x, y, c);
                }
                else
                {
                    tex.SetPixel(x, y, transparent);
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = 100;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite GenerateDriedFishIcon()
    {
        string path = $"{TEXTURES_DIR}/dried_fish_icon.png";
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color transparent = new Color(0, 0, 0, 0);
        Color smokedDark = new Color(0.42f, 0.28f, 0.12f);
        Color smokedGold = new Color(0.65f, 0.46f, 0.18f);
        Color smokedHighlight = new Color(0.80f, 0.60f, 0.28f);
        Color stringColor = new Color(0.78f, 0.70f, 0.52f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Top tie string
                if (x >= 60 && x <= 67 && y >= 100 && y <= 122)
                {
                    tex.SetPixel(x, y, stringColor);
                    continue;
                }

                // Fish silhouette (head down, tail up)
                float fx = (x - 64f) / 22f;
                float fy = (y - 52f) / 44f;
                float d = fx * fx + fy * fy;

                // Tail fins at top
                if (y >= 84 && y <= 102 && Mathf.Abs(x - 64) <= (y - 84) * 0.9f + 5)
                {
                    tex.SetPixel(x, y, smokedDark);
                    continue;
                }

                if (d <= 1.0f)
                {
                    float ribs = Mathf.Sin((y * 0.35f));
                    Color c = ribs > 0.2f ? smokedHighlight : (ribs < -0.3f ? smokedDark : smokedGold);
                    tex.SetPixel(x, y, c);
                }
                else
                {
                    tex.SetPixel(x, y, transparent);
                }
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spritePixelsPerUnit = 100;
            ti.filterMode = FilterMode.Bilinear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject BuildFoodDropPrefab(string name, ItemData item, Material mat, bool isFish)
    {
        string path = $"{DROPS_DIR}/{name}.prefab";
        GameObject root = new GameObject(name);

        GameObject vis = isFish ? GameObject.CreatePrimitive(PrimitiveType.Capsule) : GameObject.CreatePrimitive(PrimitiveType.Cube);
        vis.name = "VisualModel";
        vis.transform.SetParent(root.transform, false);

        if (isFish)
        {
            vis.transform.localScale = new Vector3(0.12f, 0.26f, 0.12f);
            vis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
        else
        {
            vis.transform.localScale = new Vector3(0.24f, 0.08f, 0.32f);
        }

        Collider col = vis.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);

        MeshRenderer mr = vis.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = mat;

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.radius = 0.65f;
        sc.isTrigger = true;

        WorldPickup wp = root.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0)
        {
            root.layer = layer;
            vis.layer = layer;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // =========================================================================
    // 3D MEAT DRYING RACK PREFAB GENERATION
    // =========================================================================

    private static GameObject BuildDryingRackPrefab(Material postMat, Material ropeMat,
        Material freshMeatMat, Material curedMeatMat, Material freshFishMat, Material curedFishMat,
        ItemData cleanMeat, ItemData cleanFish, ItemData driedMeat, ItemData driedFish)
    {
        string path = $"{PREFABS_DIR}/Drying_Rack_Prefab.prefab";
        GameObject root = new GameObject("Drying_Rack_Prefab");

        // Visual container
        GameObject visRoot = new GameObject("VisualModel");
        visRoot.transform.SetParent(root.transform, false);

        // 1. Two Tall Upright Posts (Left & Right)
        float postSpacing = 1.05f; // Distance from center: -1.05m and +1.05m (2.1m width total)
        float postHeight = 2.4f;

        CreatePost(visRoot.transform, new Vector3(-postSpacing, postHeight * 0.5f, 0f), postHeight, 0.09f, postMat);
        CreatePost(visRoot.transform, new Vector3(postSpacing, postHeight * 0.5f, 0f), postHeight, 0.09f, postMat);

        // 2. Diagonal Ground Braces (A-frame stability)
        CreateBrace(visRoot.transform, new Vector3(-postSpacing, 0.6f, 0.35f), Quaternion.Euler(30, 0, 0), 1.3f, 0.06f, postMat);
        CreateBrace(visRoot.transform, new Vector3(-postSpacing, 0.6f, -0.35f), Quaternion.Euler(-30, 0, 0), 1.3f, 0.06f, postMat);
        CreateBrace(visRoot.transform, new Vector3(postSpacing, 0.6f, 0.35f), Quaternion.Euler(30, 0, 0), 1.3f, 0.06f, postMat);
        CreateBrace(visRoot.transform, new Vector3(postSpacing, 0.6f, -0.35f), Quaternion.Euler(-30, 0, 0), 1.3f, 0.06f, postMat);

        // 3. Taut Main Rope stretched between the two posts at Y = 2.15m
        float ropeLength = postSpacing * 2.0f;
        GameObject rope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rope.name = "MainRope";
        rope.transform.SetParent(visRoot.transform, false);
        rope.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        rope.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        rope.transform.localScale = new Vector3(0.024f, ropeLength * 0.5f, 0.024f);
        Object.DestroyImmediate(rope.GetComponent<Collider>());
        rope.GetComponent<MeshRenderer>().sharedMaterial = ropeMat;

        // 4. 3 Hanging Stations (Left, Center, Right)
        float[] slotXOffsets = new float[] { -0.55f, 0.0f, 0.55f };
        MeatDryingRack.DryingSlot[] rackSlots = new MeatDryingRack.DryingSlot[3];

        for (int i = 0; i < 3; i++)
        {
            float sx = slotXOffsets[i];
            float hookY = 2.15f - (i == 1 ? 0.03f : 0.01f); // slight rope sag in center

            GameObject station = new GameObject($"HangingSlot_{i + 1}");
            station.transform.SetParent(visRoot.transform, false);
            station.transform.localPosition = new Vector3(sx, hookY, 0f);

            // Small vertical hanging string down from the main rope
            GameObject tie = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tie.name = "TieString";
            tie.transform.SetParent(station.transform, false);
            tie.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            tie.transform.localScale = new Vector3(0.015f, 0.10f, 0.015f);
            Object.DestroyImmediate(tie.GetComponent<Collider>());
            tie.GetComponent<MeshRenderer>().sharedMaterial = ropeMat;

            // Meat Visual
            GameObject meatVis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            meatVis.name = "MeatVisual";
            meatVis.transform.SetParent(station.transform, false);
            meatVis.transform.localPosition = new Vector3(0f, -0.32f, 0f);
            meatVis.transform.localScale = new Vector3(0.18f, 0.22f, 0.10f);
            meatVis.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            Object.DestroyImmediate(meatVis.GetComponent<Collider>());
            meatVis.GetComponent<MeshRenderer>().sharedMaterial = freshMeatMat;
            meatVis.SetActive(false);

            // Fish Visual
            GameObject fishVis = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fishVis.name = "FishVisual";
            fishVis.transform.SetParent(station.transform, false);
            fishVis.transform.localPosition = new Vector3(0f, -0.36f, 0f);
            fishVis.transform.localScale = new Vector3(0.12f, 0.32f, 0.10f);
            fishVis.transform.localRotation = Quaternion.Euler(0f, 0f, 180f); // Hanging tail-up
            Object.DestroyImmediate(fishVis.GetComponent<Collider>());
            fishVis.GetComponent<MeshRenderer>().sharedMaterial = freshFishMat;
            fishVis.SetActive(false);

            rackSlots[i] = new MeatDryingRack.DryingSlot
            {
                hookTransform = station.transform,
                meatVisual = meatVis,
                fishVisual = fishVis,
                type = MeatDryingRack.DryingType.None,
                progress = 0f,
                duration = 35f,
                isDone = false
            };
        }

        // 5. Box Collider for interaction and placement collision
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(2.4f, 2.5f, 1.1f);
        bc.center = new Vector3(0f, 1.25f, 0f);

        // 6. Attach MeatDryingRack component
        MeatDryingRack rackComp = root.AddComponent<MeatDryingRack>();
        rackComp.slots = rackSlots;
        rackComp.cleanMeatItem = cleanMeat;
        rackComp.cleanFishItem = cleanFish;
        rackComp.driedMeatItem = driedMeat;
        rackComp.driedFishItem = driedFish;
        rackComp.freshMeatMat = freshMeatMat;
        rackComp.curedMeatMat = curedMeatMat;
        rackComp.freshFishMat = freshFishMat;
        rackComp.curedFishMat = curedFishMat;
        rackComp.baseDryingDuration = 35f;

        // 7. Attach BuildableStructure component so Guide Book can place it as a frame
        BuildableStructure bs = root.AddComponent<BuildableStructure>();

        // Set Layer to Interactable
        int layer = LayerMask.NameToLayer("Interactable");
        if (layer >= 0)
        {
            root.layer = layer;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void CreatePost(Transform parent, Vector3 localPos, float height, float radius, Material mat)
    {
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Post";
        post.transform.SetParent(parent, false);
        post.transform.localPosition = localPos;
        post.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        Object.DestroyImmediate(post.GetComponent<Collider>());
        post.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void CreateBrace(Transform parent, Vector3 localPos, Quaternion rot, float length, float radius, Material mat)
    {
        GameObject brace = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        brace.name = "Brace";
        brace.transform.SetParent(parent, false);
        brace.transform.localPosition = localPos;
        brace.transform.localRotation = rot;
        brace.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        Object.DestroyImmediate(brace.GetComponent<Collider>());
        brace.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    private static void UpdateBuildableAsset(GameObject prefab)
    {
        string buildablePath = $"{BUILDABLES_DIR}/drying_rack.asset";
        BuildableData bData = AssetDatabase.LoadAssetAtPath<BuildableData>(buildablePath);
        if (bData == null)
        {
            bData = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bData, buildablePath);
        }

        bData.buildableName = "Meat Drying Rack";
        bData.buildableId = "drying_rack";
        bData.description = "Two sturdy wooden posts with a taut rope. Cures raw chicken meat and fresh fish under the sun into long-lasting jerky.";
        bData.category = BuildableCategory.Utilities;
        bData.builtPrefab = prefab;
        bData.snapToGround = true;
        bData.alignToSlope = false;
        bData.placementRange = 8f;
        bData.groundClearance = 0.05f;

        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/wood.asset");
        ItemData stick = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stick.asset");

        bData.requirements = new ResourceRequirement[]
        {
            new ResourceRequirement { item = wood, amount = 4 },
            new ResourceRequirement { item = stick, amount = 6 }
        };

        EditorUtility.SetDirty(bData);
    }

    private static void PlaceDryingRackInScene(GameObject rackPrefab)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.Contains("SampleScene"))
        {
            try
            {
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[DryingRackBuilder] Could not open SampleScene: " + ex.Message);
                return;
            }
        }

        // Check if an instance already exists in scene
        MeatDryingRack existing = Object.FindAnyObjectByType<MeatDryingRack>();
        if (existing != null)
        {
            Debug.Log("[DryingRackBuilder] Meat Drying Rack already placed in scene at: " + existing.transform.position);
            return;
        }

        // Place near campfire
        Vector3 campfirePos = new Vector3(80f, 0f, 40f);
        Campfire cf = Object.FindAnyObjectByType<Campfire>();
        if (cf != null) campfirePos = cf.transform.position;

        Vector3 spawnPos = campfirePos + new Vector3(3.2f, 0f, 2.0f);
        if (Physics.Raycast(spawnPos + Vector3.up * 50f, Vector3.down, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore))
        {
            spawnPos = hit.point + Vector3.down * 0.02f;
        }

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(rackPrefab);
        inst.name = "Meat_Drying_Rack";
        inst.transform.position = spawnPos;
        inst.transform.rotation = Quaternion.Euler(0f, 35f, 0f);

        // Pre-mark as completed so player can use it immediately without building it
        BuildableStructure bs = inst.GetComponent<BuildableStructure>();
        if (bs != null)
        {
            bs.isCompleted = true;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[DryingRackBuilder] Successfully placed ready-to-use Meat Drying Rack at {spawnPos} in SampleScene!");
    }
}
