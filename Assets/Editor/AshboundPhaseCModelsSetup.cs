using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step C Generator: Sculpts 28 completely distinct .obj + .mtl 3D models & drop prefabs:
/// - All 16 Meat Species x State combinations (zero shared meshes or tint clones)
/// - 12 Produce, Dairy, Eggs & Cookware Meals (Bowls/Plates/Jug/Fruits)
/// </summary>
public static class AshboundPhaseCModelsSetup
{
    private const string ObjDir = "Assets/Art/Models/Generated/Food";
    private const string PrefabDir = "Assets/Prefabs/Generated/Food";
    private const string ItemsDir = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/3D Plan Step C: Generate 28 Unique Meats, Food & Meal OBJ Models")]
    public static void GenerateStepCModels()
    {
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(PrefabDir);

        int built = 0;

        // C.1 Poultry (4 distinct shapes)
        built += BuildAndBind("raw_poultry", BuildRawPoultry);
        built += BuildAndBind("cooked_poultry", BuildCookedPoultry);
        built += BuildAndBind("dried_poultry", BuildDriedPoultry);
        built += BuildAndBind("corrupted_poultry", BuildCorruptedPoultry);

        // C.2 Fish (4 distinct shapes)
        built += BuildAndBind("raw_fish", BuildRawFish);
        built += BuildAndBind("cooked_fish", BuildCookedFish);
        built += BuildAndBind("dried_fish", BuildDriedFish);
        built += BuildAndBind("corrupted_fish", BuildCorruptedFish);

        // C.3 Beef (4 distinct shapes)
        built += BuildAndBind("raw_beef", BuildRawBeef);
        built += BuildAndBind("cooked_beef", BuildCookedBeef);
        built += BuildAndBind("dried_beef", BuildDriedBeef);
        built += BuildAndBind("corrupted_beef", BuildCorruptedBeef);

        // C.4 Game Meat (4 distinct shapes)
        built += BuildAndBind("raw_game", BuildRawGame);
        built += BuildAndBind("cooked_game", BuildCookedGame);
        built += BuildAndBind("dried_game", BuildDriedGame);
        built += BuildAndBind("corrupted_game", BuildCorruptedGame);

        // C.5 Produce, Milk, Eggs & Cookware Meals (12 distinct shapes)
        built += BuildAndBindApple3Part();
        built += BuildAndBind("wild_berries", BuildWildBerries);
        built += BuildAndBind("coconut", BuildCoconut);
        built += BuildAndBind("cactus_fruit", BuildCactusFruit);
        built += BuildAndBind("fresh_milk", BuildFreshMilk);
        built += BuildAndBind("brown_egg", m => BuildNestEgg(m, new Color(0.64f, 0.39f, 0.22f)));
        built += BuildAndBind("white_egg", m => BuildNestEgg(m, new Color(0.96f, 0.95f, 0.91f)));
        built += BuildAndBind("soup_poultry", BuildSoupPoultry);
        built += BuildAndBind("soup_fish", BuildSoupFish);
        built += BuildAndBind("stew_beef", BuildStewBeef);
        built += BuildAndBind("stew_game", BuildStewGame);
        built += BuildAndBind("egg_omelet", BuildBerryOmelet);

        // Ensure Half-Log & legacy Meat IDs bind to clean distinct 3D prefabs matching AshboundIconStudio
        void BindItemPrefab(string itemId, string prefPath)
        {
            ItemData it = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{itemId}.asset");
            GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefPath);
            if (it != null && pf != null)
            {
                it.worldDropPrefab = pf;
                EditorUtility.SetDirty(it);
            }
        }
        BindItemPrefab("half_log", "Assets/Prefabs/Generated/Items/Drop_half_log_Prefab.prefab");
        BindItemPrefab("clean_meat", "Assets/Prefabs/Generated/Food/Drop_raw_poultry_Prefab.prefab");
        BindItemPrefab("cooked_meat", "Assets/Prefabs/Generated/Food/Drop_cooked_game_Prefab.prefab");
        BindItemPrefab("dried_meat", "Assets/Prefabs/Generated/Food/Drop_dried_game_Prefab.prefab");
        BindItemPrefab("corrupted_meat", "Assets/Prefabs/Generated/Food/Drop_corrupted_game_Prefab.prefab");

        // Ensure legacy Environment Apple prefabs match the vibrant Red Apple material
        Material redSkinMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_skin_Model_AppleSkin.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_Model_AppleSkin.mat");
        Material stemMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_stem_Model_Stem.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_Model_Stem.mat");
        Material leafMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_leaf_Model_Leaf.mat")
            ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Generated/apple_Model_Leaf.mat");
        if (redSkinMat != null)
        {
            foreach (string envApplePath in new[] { "Assets/Prefabs/Environment/Apple_Drop_Prefab.prefab", "Assets/Prefabs/Environment/Apple_Hanging_Prefab.prefab" })
            {
                GameObject envApple = AssetDatabase.LoadAssetAtPath<GameObject>(envApplePath);
                if (envApple == null) continue;
                foreach (MeshRenderer mr in envApple.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr != null && mr.sharedMaterials != null && mr.sharedMaterials.Length >= 3)
                        mr.sharedMaterials = new[] { redSkinMat, stemMat ?? mr.sharedMaterials[1], leafMat ?? mr.sharedMaterials[2] };
                }
                EditorUtility.SetDirty(envApple);
            }
        }

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);
        Debug.Log($"[AshboundPhaseCModelsSetup] Generated {built} unique Step C Food/Meat OBJ 3D models & bound ItemData prefabs!");
    }

    private static int BuildAndBind(string itemId, System.Action<ObjMeshWriter> buildAction)
    {
        var w = new ObjMeshWriter();
        buildAction(w);
        string objPath = $"{ObjDir}/{itemId}_Model.obj";
        string prefabPath = $"{PrefabDir}/Drop_{itemId}_Prefab.prefab";
        GameObject prefab = w.ExportAndCreateDropPrefab(objPath, prefabPath, colliderRadius: 0.72f);
        if (prefab == null) return 0;

        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{itemId}.asset");
        if (item != null)
        {
            item.worldDropPrefab = prefab;
            EditorUtility.SetDirty(item);
        }
        return 1;
    }

    // --- C.1 POULTRY (4 Distinct Geometries) ---
    private static void BuildRawPoultry(ObjMeshWriter m)
    {
        m.SetMaterial("RawSkinPink", new Color(0.95f, 0.68f, 0.68f));
        m.AddOrganicLump(new Vector3(0.06f, 0.11f, 0f), new Vector3(0.18f, 0.11f, 0.13f), 101, 0.12f);
        m.SetMaterial("BoneWhite", new Color(0.94f, 0.91f, 0.84f));
        m.AddCylinder(new Vector3(-0.14f, 0.10f, 0f), 0.035f, 0.032f, 0.22f, 8, new Vector3(0f, 0f, 90f));
        m.AddOrganicLump(new Vector3(-0.25f, 0.10f, 0f), new Vector3(0.055f, 0.055f, 0.055f), 102, 0.08f);
    }

    private static void BuildCookedPoultry(ObjMeshWriter m)
    {
        // Warm honey-roasted golden chicken drumstick (unmistakably cooked poultry, never dark wood)
        m.SetMaterial("RoastedGold", new Color(0.84f, 0.44f, 0.12f));
        m.AddOrganicLump(new Vector3(0.06f, 0.12f, 0f), new Vector3(0.20f, 0.13f, 0.14f), 103, 0.10f);
        m.SetMaterial("SearCrust", new Color(0.50f, 0.22f, 0.06f));
        m.AddOrganicLump(new Vector3(0.07f, 0.18f, 0f), new Vector3(0.14f, 0.045f, 0.10f), 106, 0.12f);
        m.SetMaterial("RoastedBone", new Color(0.95f, 0.91f, 0.80f));
        m.AddCylinder(new Vector3(-0.15f, 0.11f, 0f), 0.034f, 0.028f, 0.24f, 8, new Vector3(0f, 0f, 90f));
        m.AddOrganicLump(new Vector3(-0.26f, 0.11f, 0f), new Vector3(0.052f, 0.052f, 0.052f), 107, 0.08f);
    }

    private static void BuildDriedPoultry(ObjMeshWriter m)
    {
        // Sculpted pale sun-cured chicken drumstick silhouette (desaturated dehydrated meat + bone)
        m.SetMaterial("DriedPoultryFlesh", new Color(0.68f, 0.60f, 0.48f));
        m.AddOrganicLump(new Vector3(0.05f, 0.10f, 0f), new Vector3(0.15f, 0.085f, 0.095f), 108, 0.14f);
        m.SetMaterial("DriedCrust", new Color(0.54f, 0.47f, 0.37f));
        m.AddOrganicLump(new Vector3(0.06f, 0.135f, 0f), new Vector3(0.11f, 0.032f, 0.072f), 109, 0.12f);
        m.SetMaterial("DriedBone", new Color(0.86f, 0.84f, 0.76f));
        m.AddCylinder(new Vector3(-0.14f, 0.095f, 0f), 0.026f, 0.022f, 0.22f, 8, new Vector3(0f, 0f, 90f));
        m.AddOrganicLump(new Vector3(-0.24f, 0.095f, 0f), new Vector3(0.045f, 0.045f, 0.045f), 119, 0.07f);
    }

    private static void BuildCorruptedPoultry(ObjMeshWriter m)
    {
        m.SetMaterial("TaintedFlesh", new Color(0.30f, 0.14f, 0.36f));
        m.AddOrganicLump(new Vector3(0.04f, 0.10f, 0f), new Vector3(0.17f, 0.10f, 0.14f), 104, 0.35f);
        m.SetMaterial("VenomPustule", new Color(0.82f, 0.14f, 0.32f), new Color(0.5f, 0.05f, 0.15f));
        m.AddCrystalSpire(new Vector3(0.08f, 0.14f, 0.04f), 0.04f, 0.14f, 5, new Vector3(25f, 0f, -20f));
        m.SetMaterial("CharredBone", new Color(0.35f, 0.32f, 0.34f));
        m.AddCylinder(new Vector3(-0.15f, 0.09f, 0f), 0.032f, 0.026f, 0.22f, 6, new Vector3(0f, 0f, 82f));
    }

    // --- C.2 FISH (4 Distinct Whole-Fish Geometries matching River Orange Koi/Trout) ---
    private static void BuildWholeFishShape(ObjMeshWriter m, Color bodyCol, Color bellyCol, Color finCol, int seed, float plump = 1.0f, bool searMarks = false)
    {
        m.SetMaterial("FishBody", bodyCol);
        m.AddOrganicLump(new Vector3(0.02f, 0.10f, 0f), new Vector3(0.26f, 0.085f * plump, 0.115f * plump), seed, 0.05f);
        m.AddOrganicLump(new Vector3(0.20f, 0.098f, 0f), new Vector3(0.08f, 0.065f * plump, 0.078f * plump), seed + 1, 0.04f); // Snout
        m.SetMaterial("FishBelly", bellyCol);
        m.AddOrganicLump(new Vector3(0.02f, 0.062f, 0f), new Vector3(0.19f, 0.040f * plump, 0.082f * plump), seed + 2, 0.04f);
        m.SetMaterial("FishFins", finCol);
        // Forked tail fin
        m.AddCrystalSpire(new Vector3(-0.22f, 0.135f, 0f), 0.042f, 0.15f, 4, new Vector3(0f, 0f, 52f));
        m.AddCrystalSpire(new Vector3(-0.22f, 0.065f, 0f), 0.042f, 0.15f, 4, new Vector3(0f, 0f, 128f));
        // Dorsal & pectoral fins
        m.AddCrystalSpire(new Vector3(0.0f, 0.17f, 0f), 0.045f, 0.11f, 4, new Vector3(0f, 0f, 20f));
        m.SetMaterial("FishEye", new Color(0.06f, 0.06f, 0.08f));
        m.AddOrganicLump(new Vector3(0.19f, 0.115f, 0.062f), new Vector3(0.020f, 0.020f, 0.015f), seed + 3, 0.02f);
        m.AddOrganicLump(new Vector3(0.19f, 0.115f, -0.062f), new Vector3(0.020f, 0.020f, 0.015f), seed + 4, 0.02f);

        if (searMarks)
        {
            m.SetMaterial("GrillChar", new Color(0.16f, 0.07f, 0.03f));
            for (int i = -1; i <= 1; i++)
            {
                m.AddSmoothCapsule(new Vector3(i * 0.075f, 0.162f, -0.06f), new Vector3(i * 0.075f + 0.02f, 0.162f, 0.06f), 0.011f, 0.011f, 6, 1);
            }
        }
    }

    private static void BuildRawFish(ObjMeshWriter m)
    {
        // Matches River Fish_Prefab exactly: Vibrant Coral-Orange, Cream Belly, Golden-Amber Fins
        BuildWholeFishShape(m,
            new Color(0.96f, 0.46f, 0.12f),
            new Color(0.92f, 0.94f, 0.95f),
            new Color(0.98f, 0.68f, 0.25f),
            seed: 110, plump: 1.0f, searMarks: false);
    }

    private static void BuildCookedFish(ObjMeshWriter m)
    {
        // Golden pan-seared fish with crisp amber skin, creamy cooked belly & distinct charcoal grill marks
        BuildWholeFishShape(m,
            new Color(0.86f, 0.48f, 0.14f),
            new Color(0.96f, 0.88f, 0.70f),
            new Color(0.68f, 0.34f, 0.08f),
            seed: 112, plump: 0.98f, searMarks: true);
    }

    private static void BuildDriedFish(ObjMeshWriter m)
    {
        // Whole sun-dried pale muted beige-tan fish (never a wood skewer)
        BuildWholeFishShape(m,
            new Color(0.70f, 0.63f, 0.51f),
            new Color(0.84f, 0.80f, 0.72f),
            new Color(0.56f, 0.50f, 0.40f),
            seed: 114, plump: 0.76f, searMarks: false);
    }

    private static void BuildCorruptedFish(ObjMeshWriter m)
    {
        m.SetMaterial("CursedScale", new Color(0.22f, 0.12f, 0.28f));
        m.AddOrganicLump(new Vector3(0f, 0.10f, 0f), new Vector3(0.26f, 0.09f, 0.11f), 114, 0.30f);
        m.SetMaterial("ToxicSpine", new Color(0.75f, 0.16f, 0.45f), new Color(0.45f, 0.06f, 0.22f));
        for (int i = -1; i <= 1; i++)
        {
            m.AddCrystalSpire(new Vector3(i * 0.08f, 0.14f, 0f), 0.028f, 0.12f, 4, new Vector3(0f, 0f, i * 18f));
        }
    }

    // --- C.3 BEEF (4 Distinct Geometries) ---
    private static void BuildRawBeef(ObjMeshWriter m)
    {
        m.SetMaterial("RawRedMeat", new Color(0.78f, 0.16f, 0.18f));
        m.AddOrganicLump(new Vector3(0f, 0.06f, 0f), new Vector3(0.22f, 0.06f, 0.17f), 120, 0.14f);
        m.SetMaterial("MarblingFat", new Color(0.96f, 0.90f, 0.86f));
        // Classic T-bone ridge
        m.AddTransformedBox(new Vector3(-0.04f, 0.065f, 0f), new Vector3(0.26f, 0.068f, 0.045f), new Vector3(0f, 15f, 0f));
        m.AddTransformedBox(new Vector3(-0.14f, 0.065f, 0f), new Vector3(0.045f, 0.068f, 0.16f), new Vector3(0f, 15f, 0f));
    }

    private static void BuildCookedBeef(ObjMeshWriter m)
    {
        m.SetMaterial("SearedSteak", new Color(0.42f, 0.20f, 0.10f));
        m.AddCylinder(new Vector3(0f, 0.065f, 0f), 0.20f, 0.19f, 0.11f, 10, Vector3.zero, 0.12f, 121);
        m.SetMaterial("CharLines", new Color(0.18f, 0.08f, 0.04f));
        for (int i = -1; i <= 1; i++)
        {
            m.AddTransformedBox(new Vector3(i * 0.08f, 0.122f, 0f), new Vector3(0.028f, 0.014f, 0.26f), new Vector3(0f, 35f, 0f));
        }
    }

    private static void BuildDriedBeef(ObjMeshWriter m)
    {
        m.SetMaterial("Biltong", new Color(0.36f, 0.11f, 0.09f));
        for (int i = 0; i < 4; i++)
        {
            m.AddTransformedBox(new Vector3((i - 1.5f) * 0.07f, 0.04f + i * 0.015f, 0f),
                new Vector3(0.08f, 0.025f, 0.34f), new Vector3(0f, (i - 1.5f) * 12f, 5f));
        }
    }

    private static void BuildCorruptedBeef(ObjMeshWriter m)
    {
        m.SetMaterial("RottenObsidian", new Color(0.20f, 0.08f, 0.20f));
        m.AddOrganicLump(new Vector3(0f, 0.08f, 0f), new Vector3(0.22f, 0.08f, 0.18f), 124, 0.38f);
        m.SetMaterial("BlightCrack", new Color(0.92f, 0.14f, 0.26f), new Color(0.6f, 0.05f, 0.12f));
        m.AddTransformedBox(new Vector3(0f, 0.11f, 0f), new Vector3(0.24f, 0.03f, 0.04f), new Vector3(0f, 35f, 0f));
    }

    // --- C.4 GAME MEAT (4 Distinct Geometries) ---
    private static void BuildRawGame(ObjMeshWriter m)
    {
        m.SetMaterial("VenisonRed", new Color(0.58f, 0.13f, 0.16f));
        m.AddLathe(new Vector3(0f, 0.09f, 0f), new[]
        {
            new Vector2(0.01f, -0.07f), new Vector2(0.20f, -0.04f), new Vector2(0.14f, 0.06f), new Vector2(0.02f, 0.08f)
        }, 7, new Vector3(0f, 0f, 8f));
        m.SetMaterial("JointBone", new Color(0.92f, 0.88f, 0.80f));
        m.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.035f, 0.035f, 0.20f, 7, Vector3.zero);
    }

    private static void BuildCookedGame(ObjMeshWriter m)
    {
        m.SetMaterial("RoastJoint", new Color(0.54f, 0.28f, 0.12f));
        m.AddCylinder(new Vector3(0f, 0.10f, 0f), 0.14f, 0.17f, 0.30f, 9, new Vector3(0f, 0f, 82f), 0.10f, 131);
        m.SetMaterial("HerbSprig", new Color(0.24f, 0.60f, 0.22f));
        m.AddTransformedBox(new Vector3(0f, 0.23f, 0f), new Vector3(0.16f, 0.03f, 0.06f), new Vector3(0f, 25f, 0f));
    }

    private static void BuildDriedGame(ObjMeshWriter m)
    {
        m.SetMaterial("SmokedGame", new Color(0.32f, 0.16f, 0.10f));
        m.AddCylinder(new Vector3(-0.06f, 0.06f, 0f), 0.035f, 0.025f, 0.36f, 6, new Vector3(85f, 15f, 0f));
        m.AddCylinder(new Vector3(0.06f, 0.06f, 0f), 0.035f, 0.025f, 0.36f, 6, new Vector3(85f, -15f, 0f));
        m.SetMaterial("SinewTie", new Color(0.75f, 0.65f, 0.45f));
        m.AddTorus(new Vector3(0f, 0.06f, -0.12f), 0.06f, 0.015f, 8, 6, new Vector3(90f, 0f, 0f));
    }

    private static void BuildCorruptedGame(ObjMeshWriter m)
    {
        m.SetMaterial("CursedVenison", new Color(0.24f, 0.10f, 0.22f));
        m.AddOrganicLump(new Vector3(0f, 0.10f, 0f), new Vector3(0.19f, 0.11f, 0.15f), 134, 0.35f);
        m.SetMaterial("CurseSpines", new Color(0.62f, 0.12f, 0.72f), new Color(0.35f, 0.05f, 0.45f));
        m.AddCrystalSpire(new Vector3(0f, 0.15f, 0f), 0.045f, 0.18f, 4, new Vector3(15f, 0f, 15f));
    }

    // --- C.5 PRODUCE, MILK, EGGS & MEALS ---
    private static int BuildAndBindApple3Part()
    {
        var skinWriter = new ObjMeshWriter();
        skinWriter.SetMaterial("AppleSkin", new Color(0.92f, 0.10f, 0.10f));
        skinWriter.AddOrganicLump(new Vector3(0f, 0.135f, 0f), new Vector3(0.155f, 0.135f, 0.155f), 134, 0.03f);
        skinWriter.AddOrganicLump(new Vector3(0.02f, 0.115f, 0.015f), new Vector3(0.135f, 0.115f, 0.135f), 135, 0.03f);
        GameObject skinVis = skinWriter.ExportVisualChild($"{ObjDir}/apple_skin_Model.obj");

        var stemWriter = new ObjMeshWriter();
        stemWriter.SetMaterial("Stem", new Color(0.36f, 0.22f, 0.10f));
        stemWriter.AddCylinder(new Vector3(0f, 0.265f, 0f), 0.015f, 0.019f, 0.085f, 8, new Vector3(0f, 0f, 12f));
        GameObject stemVis = stemWriter.ExportVisualChild($"{ObjDir}/apple_stem_Model.obj");

        var leafWriter = new ObjMeshWriter();
        leafWriter.SetMaterial("Leaf", new Color(0.18f, 0.66f, 0.18f));
        leafWriter.AddOrganicLump(new Vector3(0.062f, 0.275f, 0f), new Vector3(0.056f, 0.011f, 0.028f), 137, 0.04f, new Vector3(0f, 18f, 20f));
        GameObject leafVis = leafWriter.ExportVisualChild($"{ObjDir}/apple_leaf_Model.obj");

        GameObject root = new GameObject("Drop_apple_Prefab");
        if (skinVis != null) { skinVis.name = "AppleSkin_Part"; skinVis.transform.SetParent(root.transform, false); }
        if (stemVis != null) { stemVis.name = "AppleStem_Part"; stemVis.transform.SetParent(root.transform, false); }
        if (leafVis != null) { leafVis.name = "AppleLeaf_Part"; leafVis.transform.SetParent(root.transform, false); }

        SphereCollider sc = root.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 0.72f;

        string prefabPath = $"{PrefabDir}/Drop_apple_Prefab.prefab";
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        UnityEngine.Object.DestroyImmediate(root);

        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/apple.asset");
        if (item != null && savedPrefab != null)
        {
            item.worldDropPrefab = savedPrefab;
            EditorUtility.SetDirty(item);
        }
        return savedPrefab != null ? 1 : 0;
    }

    private static void BuildApple(ObjMeshWriter m)
    {
        // Solid double-lobe crimson red apple using guaranteed outward AddOrganicLump + crisp side leaf
        m.SetMaterial("AppleSkin", new Color(0.90f, 0.11f, 0.11f));
        m.AddOrganicLump(new Vector3(0f, 0.135f, 0f), new Vector3(0.155f, 0.135f, 0.155f), 134, 0.03f);
        m.AddOrganicLump(new Vector3(0.02f, 0.115f, 0.015f), new Vector3(0.135f, 0.115f, 0.135f), 135, 0.03f);
        m.SetMaterial("Stem", new Color(0.38f, 0.23f, 0.11f));
        m.AddCylinder(new Vector3(0f, 0.265f, 0f), 0.015f, 0.019f, 0.085f, 8, new Vector3(0f, 0f, 12f));
        m.SetMaterial("Leaf", new Color(0.20f, 0.60f, 0.19f));
        m.AddOrganicLump(new Vector3(0.062f, 0.275f, 0f), new Vector3(0.056f, 0.011f, 0.028f), 137, 0.04f, new Vector3(0f, 18f, 20f));
    }

    private static void BuildWildBerries(ObjMeshWriter m)
    {
        m.SetMaterial("Twig", new Color(0.38f, 0.24f, 0.12f));
        m.AddCylinder(new Vector3(0f, 0.06f, 0f), 0.018f, 0.014f, 0.28f, 10, new Vector3(80f, 0f, 0f));
        m.SetMaterial("BerryViolet", new Color(0.45f, 0.12f, 0.56f));
        Vector3[] bPts = { new(-0.07f, 0.10f, 0.04f), new(0.07f, 0.11f, 0.05f), new(0f, 0.13f, 0.12f), new(-0.05f, 0.09f, -0.06f), new(0.06f, 0.09f, -0.05f) };
        for (int i = 0; i < bPts.Length; i++) m.AddOrganicLump(bPts[i], new Vector3(0.06f, 0.06f, 0.06f), 140 + i, 0.04f);
        m.SetMaterial("BerryLeaf", new Color(0.22f, 0.58f, 0.22f));
        m.AddOrganicLump(new Vector3(0f, 0.14f, -0.10f), new Vector3(0.075f, 0.014f, 0.045f), 146, 0.04f, new Vector3(18f, 0f, 0f));
    }

    private static void BuildCoconut(ObjMeshWriter m)
    {
        m.SetMaterial("CoconutShell", new Color(0.36f, 0.22f, 0.12f));
        m.AddOrganicLump(new Vector3(0f, 0.15f, 0f), new Vector3(0.16f, 0.18f, 0.16f), 150, 0.08f);
        m.SetMaterial("CoconutEyes", new Color(0.16f, 0.10f, 0.06f));
        m.AddCylinder(new Vector3(0.04f, 0.29f, 0.04f), 0.028f, 0.028f, 0.04f, 6, Vector3.zero);
        m.AddCylinder(new Vector3(-0.04f, 0.29f, 0.04f), 0.028f, 0.028f, 0.04f, 6, Vector3.zero);
    }

    private static void BuildCactusFruit(ObjMeshWriter m)
    {
        m.SetMaterial("PricklyPear", new Color(0.86f, 0.18f, 0.36f));
        m.AddLathe(new Vector3(0f, 0.13f, 0f), new[]
        {
            new Vector2(0.01f, -0.12f), new Vector2(0.08f, -0.06f), new Vector2(0.12f, 0.04f), new Vector2(0.08f, 0.12f), new Vector2(0.01f, 0.11f)
        }, 10, Vector3.zero);
        m.SetMaterial("GreenBase", new Color(0.24f, 0.56f, 0.24f));
        m.AddCylinder(new Vector3(0f, 0.02f, 0f), 0.06f, 0.04f, 0.05f, 8, Vector3.zero);
    }

    private static void BuildFreshMilk(ObjMeshWriter m)
    {
        m.SetMaterial("MilkCeramic", new Color(0.96f, 0.96f, 0.94f));
        m.AddLathe(new Vector3(0f, 0.16f, 0f), new[]
        {
            new Vector2(0.01f, -0.16f), new Vector2(0.14f, -0.16f), new Vector2(0.15f, 0.02f),
            new Vector2(0.07f, 0.11f), new Vector2(0.09f, 0.16f), new Vector2(0.01f, 0.16f)
        }, 12, Vector3.zero);
        m.SetMaterial("JugCap", new Color(0.28f, 0.52f, 0.84f));
        m.AddCylinder(new Vector3(0f, 0.33f, 0f), 0.065f, 0.065f, 0.05f, 10, Vector3.zero);
    }

    private static void BuildNestEgg(ObjMeshWriter m, Color shellColor)
    {
        m.SetMaterial("StrawNest", new Color(0.76f, 0.62f, 0.28f));
        m.AddTorus(new Vector3(0f, 0.03f, 0f), 0.12f, 0.032f, 12, 6, Vector3.zero);
        m.SetMaterial("EggShell", shellColor);
        m.AddLathe(new Vector3(0f, 0.12f, 0f), new[]
        {
            new Vector2(0.01f, -0.10f), new Vector2(0.09f, -0.05f), new Vector2(0.09f, 0.02f),
            new Vector2(0.06f, 0.09f), new Vector2(0.01f, 0.12f)
        }, 12, Vector3.zero);
    }

    private static void BuildBowlBase(ObjMeshWriter m, Color bowlColor, Color brothColor)
    {
        m.SetMaterial("Bowl", bowlColor);
        m.AddLathe(new Vector3(0f, 0.08f, 0f), new[]
        {
            new Vector2(0.01f, -0.08f), new Vector2(0.12f, -0.08f), new Vector2(0.22f, 0.05f),
            new Vector2(0.20f, 0.06f), new Vector2(0.12f, -0.02f), new Vector2(0.01f, -0.02f)
        }, 14, Vector3.zero);
        m.SetMaterial("Broth", brothColor);
        m.AddCylinder(new Vector3(0f, 0.10f, 0f), 0.185f, 0.185f, 0.03f, 12, Vector3.zero);
    }

    private static void BuildSoupPoultry(ObjMeshWriter m)
    {
        BuildBowlBase(m, new Color(0.48f, 0.30f, 0.16f), new Color(0.92f, 0.72f, 0.24f));
        m.SetMaterial("PoultryChunk", new Color(0.95f, 0.84f, 0.68f));
        m.AddTransformedBox(new Vector3(-0.05f, 0.12f, 0.03f), new Vector3(0.07f, 0.04f, 0.07f), new Vector3(0f, 20f, 0f));
        m.AddTransformedBox(new Vector3(0.06f, 0.12f, -0.04f), new Vector3(0.07f, 0.04f, 0.06f), new Vector3(0f, -15f, 0f));
        m.SetMaterial("HerbGarnish", new Color(0.24f, 0.68f, 0.22f));
        m.AddTransformedBox(new Vector3(0f, 0.13f, 0f), new Vector3(0.08f, 0.015f, 0.04f), Vector3.zero);
    }

    private static void BuildSoupFish(ObjMeshWriter m)
    {
        BuildBowlBase(m, new Color(0.32f, 0.34f, 0.38f), new Color(0.94f, 0.90f, 0.78f));
        m.SetMaterial("FishFillet", new Color(0.92f, 0.56f, 0.42f));
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0f), new Vector3(0.11f, 0.04f, 0.08f), new Vector3(0f, 30f, 0f));
        m.SetMaterial("Chives", new Color(0.22f, 0.65f, 0.26f));
        m.AddCylinder(new Vector3(-0.06f, 0.12f, 0.04f), 0.025f, 0.025f, 0.02f, 6, Vector3.zero);
    }

    private static void BuildStewBeef(ObjMeshWriter m)
    {
        BuildBowlBase(m, new Color(0.42f, 0.24f, 0.12f), new Color(0.38f, 0.18f, 0.08f));
        m.SetMaterial("BeefCube", new Color(0.48f, 0.22f, 0.12f));
        m.AddTransformedBox(new Vector3(-0.05f, 0.125f, -0.03f), new Vector3(0.08f, 0.05f, 0.08f), new Vector3(10f, 25f, 0f));
        m.AddTransformedBox(new Vector3(0.06f, 0.125f, 0.04f), new Vector3(0.07f, 0.05f, 0.07f), new Vector3(-12f, 10f, 0f));
        m.SetMaterial("AppleSlice", new Color(0.94f, 0.84f, 0.52f));
        m.AddTransformedBox(new Vector3(0f, 0.13f, -0.06f), new Vector3(0.06f, 0.03f, 0.04f), Vector3.zero);
    }

    private static void BuildStewGame(ObjMeshWriter m)
    {
        BuildBowlBase(m, new Color(0.30f, 0.20f, 0.14f), new Color(0.44f, 0.16f, 0.14f));
        m.SetMaterial("GameCube", new Color(0.36f, 0.14f, 0.12f));
        m.AddOrganicLump(new Vector3(0.04f, 0.13f, 0f), new Vector3(0.06f, 0.04f, 0.06f), 160, 0.2f);
        m.SetMaterial("BoiledEgg", new Color(0.96f, 0.84f, 0.26f));
        m.AddCylinder(new Vector3(-0.06f, 0.12f, 0.03f), 0.045f, 0.045f, 0.025f, 8, Vector3.zero);
    }

    private static void BuildBerryOmelet(ObjMeshWriter m)
    {
        m.SetMaterial("WoodenPlate", new Color(0.56f, 0.38f, 0.20f));
        m.AddCylinder(new Vector3(0f, 0.025f, 0f), 0.24f, 0.26f, 0.045f, 14, Vector3.zero);
        m.SetMaterial("OmeletEgg", new Color(0.98f, 0.80f, 0.20f));
        m.AddHalfCylinder(new Vector3(0f, 0.05f, 0f), 0.14f, 0.28f, 8, new Vector3(0f, 45f, 0f));
        m.SetMaterial("BerryTopping", new Color(0.75f, 0.14f, 0.36f));
        m.AddOrganicLump(new Vector3(0f, 0.18f, 0f), new Vector3(0.04f, 0.035f, 0.04f), 165, 0.1f);
        m.AddOrganicLump(new Vector3(0.05f, 0.16f, 0.04f), new Vector3(0.035f, 0.035f, 0.035f), 166, 0.1f);
    }
}
