using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step B Generator: Sculpts 32 100% unique .obj + .mtl 3D models & drop prefabs for
/// Natural Materials, Minerals/Crystals/Fuels, 4 Biome Flowers, 4 Dye Bottles, and 6 Portable Kits,
/// binding each directly to its matching ItemData.worldDropPrefab and syncing AshboundAssetRegistry.
/// </summary>
public static class AshboundPhaseBModelsSetup
{
    private const string ObjDir = "Assets/Art/Models/Generated/Items";
    private const string PrefabDir = "Assets/Prefabs/Generated/Items";
    private const string ItemsDir = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/3D Plan Step B: Generate 32 Unique Resource, Mineral & Kit OBJ Models")]
    public static void GenerateStepBModels()
    {
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(PrefabDir);

        int built = 0;

        // B.1 Natural & Craft Materials
        built += BuildAndBind("half_log", BuildHalfLog);
        built += BuildAndBind("leaves", BuildLeaves);
        built += BuildAndBind("feather", BuildFeather);
        built += BuildAndBind("fiber", BuildFiber);
        built += BuildAndBind("rope", BuildRope);
        built += BuildAndBind("leather", BuildLeather);
        built += BuildAndBind("wool", BuildWool);
        built += BuildAndBind("herbal_bandage", BuildBandage);

        // B.2 Minerals, Ores & Fuels
        built += BuildAndBind("coal", BuildCoal);
        built += BuildAndBind("iron_ore", BuildIronOre);
        built += BuildAndBind("iron_ingot", BuildIronIngot);
        built += BuildAndBind("rare_stone", BuildRareStone);
        built += BuildAndBind("sulfur", BuildSulfur);
        built += BuildAndBind("sun_quartz", BuildSunQuartz);
        built += BuildAndBind("glacial_ice", BuildGlacialIce);
        built += BuildAndBind("frost_iron", BuildFrostIron);
        built += BuildAndBind("rare_crystal", BuildRareCrystal);
        built += BuildAndBind("oil_flask", BuildOilFlask);
        built += BuildAndBind("special_fuel", BuildSpecialFuel);

        // B.3 Biome Flowers & Dye Jars
        built += BuildAndBind("flower_red", BuildFlowerRed);
        built += BuildAndBind("flower_yellow", BuildFlowerYellow);
        built += BuildAndBind("flower_gold", BuildFlowerGold);
        built += BuildAndBind("flower_blue", BuildFlowerBlue);
        built += BuildAndBind("dye_red", m => BuildDyeJar(m, new Color(0.86f, 0.14f, 0.16f), 0));
        built += BuildAndBind("dye_yellow", m => BuildDyeJar(m, new Color(0.95f, 0.84f, 0.18f), 1));
        built += BuildAndBind("dye_gold", m => BuildDyeJar(m, new Color(0.96f, 0.62f, 0.10f), 2));
        built += BuildAndBind("dye_blue", m => BuildDyeJar(m, new Color(0.18f, 0.62f, 0.96f), 3));

        // B.4 Portable Item Kits (Dropped / Held)
        built += BuildAndBind("campfire_item", BuildCampfireKit);
        built += BuildAndBind("crafting_table", BuildWorktableKit);
        built += BuildAndBind("furnace_item", BuildFurnaceKit);
        built += BuildAndBind("purification_station_item", BuildPurifierKit);
        built += BuildAndBind("storage_chest", BuildStorageChestKit);
        built += BuildAndBind("wooden_barricade", BuildBarricadeKit);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);
        Debug.Log($"[AshboundPhaseBModelsSetup] Generated {built} unique Step B OBJ 3D models & bound ItemData prefabs!");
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

    // --- B.1 ---
    private static void BuildHalfLog(ObjMeshWriter m)
    {
        m.SetMaterial("Bark", new Color(0.32f, 0.20f, 0.11f));
        m.AddHalfCylinder(new Vector3(0f, 0.04f, 0f), 0.22f, 0.86f, 10, new Vector3(0f, 0f, 0f));
        m.SetMaterial("TimberInner", new Color(0.76f, 0.58f, 0.34f));
        m.AddTransformedBox(new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.04f, 0.84f), Vector3.zero);
        m.SetMaterial("HeartRing", new Color(0.58f, 0.40f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.06f, 0f), 0.10f, 0.10f, 0.87f, 8, new Vector3(90f, 0f, 0f));
    }

    private static void BuildLeaves(ObjMeshWriter m)
    {
        m.SetMaterial("Stem", new Color(0.36f, 0.24f, 0.12f));
        m.AddCylinder(new Vector3(0f, 0.06f, -0.18f), 0.025f, 0.02f, 0.35f, 6, new Vector3(82f, 0f, 0f));
        m.SetMaterial("LeafDark", new Color(0.18f, 0.50f, 0.20f));
        m.AddOrganicLump(new Vector3(-0.14f, 0.10f, 0.04f), new Vector3(0.12f, 0.025f, 0.24f), 11, 0.1f, new Vector3(10f, -28f, -12f));
        m.AddOrganicLump(new Vector3(0.14f, 0.10f, 0.06f), new Vector3(0.12f, 0.025f, 0.24f), 12, 0.1f, new Vector3(12f, 28f, 12f));
        m.SetMaterial("LeafBright", new Color(0.28f, 0.68f, 0.26f));
        m.AddOrganicLump(new Vector3(0f, 0.13f, 0.14f), new Vector3(0.14f, 0.03f, 0.28f), 13, 0.1f, new Vector3(15f, 0f, 0f));
    }

    private static void BuildFeather(ObjMeshWriter m)
    {
        // Crisp sculpted ~0.26m ivory plumage feather with warm amber quill shaft & rich taupe tip
        m.SetMaterial("FeatherQuill", new Color(0.58f, 0.44f, 0.24f));
        m.AddSmoothCapsule(new Vector3(0f, 0.025f, -0.125f), new Vector3(0f, 0.055f, 0.115f), 0.013f, 0.006f, 8, 2);
        m.SetMaterial("FeatherPlume", new Color(0.86f, 0.81f, 0.72f));
        m.AddOrganicLump(new Vector3(-0.018f, 0.044f, 0.005f), new Vector3(0.042f, 0.011f, 0.115f), 14, 0.06f, new Vector3(-6f, -6f, 0f));
        m.AddOrganicLump(new Vector3(0.018f, 0.044f, 0.005f), new Vector3(0.042f, 0.011f, 0.115f), 16, 0.06f, new Vector3(-6f, 6f, 0f));
        m.SetMaterial("FeatherTip", new Color(0.38f, 0.29f, 0.21f));
        m.AddOrganicLump(new Vector3(0f, 0.056f, 0.105f), new Vector3(0.036f, 0.009f, 0.045f), 15, 0.05f, new Vector3(-10f, 0f, 0f));
    }

    private static void BuildFiber(ObjMeshWriter m)
    {
        m.SetMaterial("Flax", new Color(0.74f, 0.64f, 0.34f));
        for (int i = -2; i <= 2; i++)
        {
            m.AddCylinder(new Vector3(i * 0.03f, 0.07f, 0f), 0.03f, 0.02f, 0.55f, 6, new Vector3(90f, i * 11f, 0f), 0.15f, 20 + i);
        }
        m.SetMaterial("Tie", new Color(0.45f, 0.30f, 0.16f));
        m.AddTorus(new Vector3(0f, 0.07f, 0f), 0.085f, 0.022f, 10, 6, new Vector3(90f, 0f, 0f));
    }

    private static void BuildRope(ObjMeshWriter m)
    {
        m.SetMaterial("HempRope", new Color(0.68f, 0.54f, 0.32f));
        m.AddTorus(new Vector3(0f, 0.06f, 0f), 0.18f, 0.048f, 16, 8, Vector3.zero);
        m.AddTorus(new Vector3(0f, 0.13f, 0f), 0.15f, 0.045f, 16, 8, Vector3.zero);
        m.AddCylinder(new Vector3(0.18f, 0.04f, 0.16f), 0.04f, 0.035f, 0.28f, 7, new Vector3(85f, 35f, 0f));
    }

    private static void BuildLeather(ObjMeshWriter m)
    {
        m.SetMaterial("TannedHide", new Color(0.52f, 0.30f, 0.16f));
        m.AddCylinder(new Vector3(0f, 0.11f, 0f), 0.11f, 0.11f, 0.52f, 12, new Vector3(0f, 0f, 90f));
        m.SetMaterial("HideInner", new Color(0.66f, 0.44f, 0.26f));
        m.AddTransformedBox(new Vector3(0f, 0.03f, 0.14f), new Vector3(0.46f, 0.025f, 0.20f), new Vector3(8f, 4f, 0f));
        m.SetMaterial("Strap", new Color(0.24f, 0.14f, 0.08f));
        m.AddTorus(new Vector3(0f, 0.11f, 0f), 0.118f, 0.018f, 12, 6, new Vector3(0f, 0f, 90f));
    }

    private static void BuildWool(ObjMeshWriter m)
    {
        m.SetMaterial("Fleece", new Color(0.95f, 0.94f, 0.90f));
        m.AddOrganicLump(new Vector3(0f, 0.16f, 0f), new Vector3(0.22f, 0.18f, 0.22f), 31, 0.18f);
        m.AddOrganicLump(new Vector3(0.12f, 0.14f, 0.08f), new Vector3(0.14f, 0.13f, 0.14f), 32, 0.15f);
        m.AddOrganicLump(new Vector3(-0.11f, 0.15f, -0.08f), new Vector3(0.14f, 0.13f, 0.14f), 33, 0.15f);
        m.SetMaterial("YarnTail", new Color(0.86f, 0.84f, 0.78f));
        m.AddCylinder(new Vector3(0.22f, 0.04f, 0.15f), 0.02f, 0.015f, 0.25f, 6, new Vector3(78f, 35f, 0f));
    }

    private static void BuildBandage(ObjMeshWriter m)
    {
        m.SetMaterial("Linen", new Color(0.94f, 0.91f, 0.84f));
        m.AddCylinder(new Vector3(0f, 0.11f, 0f), 0.11f, 0.11f, 0.28f, 12, new Vector3(0f, 0f, 90f));
        m.SetMaterial("HerbSeal", new Color(0.22f, 0.68f, 0.28f));
        m.AddTransformedBox(new Vector3(0f, 0.22f, 0f), new Vector3(0.12f, 0.02f, 0.16f), new Vector3(0f, 25f, 0f));
    }

    // --- B.2 ---
    private static void BuildCoal(ObjMeshWriter m)
    {
        m.SetMaterial("Anthracite", new Color(0.08f, 0.09f, 0.11f));
        m.AddOrganicLump(new Vector3(0f, 0.14f, 0f), new Vector3(0.22f, 0.16f, 0.19f), 41, 0.36f);
        m.AddCrystalSpire(new Vector3(0.08f, 0.12f, 0.06f), 0.10f, 0.22f, 5, new Vector3(22f, 15f, -20f));
    }

    private static void BuildIronOre(ObjMeshWriter m)
    {
        m.SetMaterial("OreMatrix", new Color(0.36f, 0.36f, 0.39f));
        m.AddOrganicLump(new Vector3(0f, 0.15f, 0f), new Vector3(0.24f, 0.18f, 0.22f), 51, 0.28f);
        m.SetMaterial("IronVein", new Color(0.66f, 0.44f, 0.32f));
        m.AddTransformedBox(new Vector3(0.12f, 0.22f, 0.06f), new Vector3(0.11f, 0.11f, 0.11f), new Vector3(20f, 35f, 15f));
        m.AddTransformedBox(new Vector3(-0.10f, 0.18f, -0.09f), new Vector3(0.10f, 0.10f, 0.10f), new Vector3(-25f, 15f, 40f));
    }

    private static void BuildIronIngot(ObjMeshWriter m)
    {
        m.SetMaterial("SmeltedSteel", new Color(0.68f, 0.72f, 0.76f));
        m.AddLathe(new Vector3(0f, 0.08f, 0f), new[]
        {
            new Vector2(0.01f, -0.07f), new Vector2(0.20f, -0.07f), new Vector2(0.15f, 0.07f), new Vector2(0.01f, 0.07f)
        }, 4, new Vector3(0f, 45f, 0f));
        m.AddTransformedBox(new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.13f, 0.18f), Vector3.zero);
    }

    private static void BuildRareStone(ObjMeshWriter m)
    {
        m.SetMaterial("SlateRune", new Color(0.26f, 0.34f, 0.46f));
        m.AddTransformedBox(new Vector3(0f, 0.08f, 0f), new Vector3(0.30f, 0.14f, 0.22f), new Vector3(0f, 12f, 0f));
        m.SetMaterial("EngravedSeal", new Color(0.45f, 0.78f, 0.95f), new Color(0.2f, 0.5f, 0.7f));
        m.AddCrystalSpire(new Vector3(0f, 0.14f, 0f), 0.07f, 0.10f, 4, Vector3.zero);
    }

    private static void BuildSulfur(ObjMeshWriter m)
    {
        m.SetMaterial("AshBase", new Color(0.28f, 0.24f, 0.18f));
        m.AddOrganicLump(new Vector3(0f, 0.06f, 0f), new Vector3(0.20f, 0.07f, 0.18f), 61, 0.2f);
        m.SetMaterial("SulfurCrystal", new Color(0.96f, 0.84f, 0.14f));
        m.AddCrystalSpire(new Vector3(0f, 0.08f, 0f), 0.07f, 0.32f, 6, new Vector3(5f, 0f, 4f));
        m.AddCrystalSpire(new Vector3(-0.08f, 0.07f, 0.04f), 0.055f, 0.25f, 6, new Vector3(-22f, 0f, 20f));
        m.AddCrystalSpire(new Vector3(0.08f, 0.07f, -0.05f), 0.05f, 0.23f, 6, new Vector3(18f, 0f, -24f));
    }

    private static void BuildSunQuartz(ObjMeshWriter m)
    {
        m.SetMaterial("SandstoneBase", new Color(0.76f, 0.50f, 0.28f));
        m.AddOrganicLump(new Vector3(0f, 0.07f, 0f), new Vector3(0.22f, 0.08f, 0.20f), 71, 0.22f);
        m.SetMaterial("AmberQuartz", new Color(1.0f, 0.60f, 0.12f), new Color(0.5f, 0.25f, 0.02f));
        m.AddCrystalSpire(new Vector3(0f, 0.09f, 0f), 0.075f, 0.42f, 6, Vector3.zero);
        m.AddCrystalSpire(new Vector3(0.09f, 0.08f, 0.03f), 0.055f, 0.28f, 6, new Vector3(12f, 0f, -25f));
    }

    private static void BuildGlacialIce(ObjMeshWriter m)
    {
        m.SetMaterial("GlacierCore", new Color(0.46f, 0.84f, 0.98f));
        m.AddCrystalSpire(new Vector3(0f, 0.02f, 0f), 0.13f, 0.44f, 5, new Vector3(8f, 15f, -12f));
        m.SetMaterial("FrostShard", new Color(0.80f, 0.95f, 1.0f));
        m.AddCrystalSpire(new Vector3(-0.08f, 0.02f, 0.05f), 0.08f, 0.30f, 4, new Vector3(-16f, 0f, 22f));
    }

    private static void BuildFrostIron(ObjMeshWriter m)
    {
        m.SetMaterial("PermafrostRock", new Color(0.32f, 0.38f, 0.46f));
        m.AddOrganicLump(new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.16f, 0.22f), 81, 0.28f);
        m.SetMaterial("CryoSteel", new Color(0.28f, 0.72f, 0.95f));
        m.AddCrystalSpire(new Vector3(0.05f, 0.16f, 0.02f), 0.06f, 0.26f, 4, new Vector3(10f, 20f, -18f));
        m.AddCrystalSpire(new Vector3(-0.07f, 0.14f, -0.04f), 0.05f, 0.22f, 4, new Vector3(-18f, 0f, 20f));
    }

    private static void BuildRareCrystal(ObjMeshWriter m)
    {
        m.SetMaterial("VoidCrystal", new Color(0.68f, 0.28f, 0.98f), new Color(0.45f, 0.12f, 0.75f));
        m.AddCrystalSpire(new Vector3(0f, 0.22f, 0f), 0.12f, 0.32f, 6, Vector3.zero);
        m.AddCrystalSpire(new Vector3(0f, 0.22f, 0f), 0.12f, 0.22f, 6, new Vector3(180f, 0f, 0f));
    }

    private static void BuildOilFlask(ObjMeshWriter m)
    {
        m.SetMaterial("AmberGlass", new Color(0.62f, 0.42f, 0.14f));
        m.AddLathe(new Vector3(0f, 0.14f, 0f), new[]
        {
            new Vector2(0.01f, -0.14f), new Vector2(0.15f, -0.14f), new Vector2(0.18f, -0.04f),
            new Vector2(0.07f, 0.08f), new Vector2(0.06f, 0.16f), new Vector2(0.08f, 0.18f), new Vector2(0.01f, 0.18f)
        }, 12, Vector3.zero);
        m.SetMaterial("Cork", new Color(0.55f, 0.36f, 0.20f));
        m.AddCylinder(new Vector3(0f, 0.34f, 0f), 0.048f, 0.058f, 0.09f, 10, Vector3.zero);
    }

    private static void BuildSpecialFuel(ObjMeshWriter m)
    {
        m.SetMaterial("BrassCanister", new Color(0.76f, 0.56f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.20f, 0f), 0.14f, 0.14f, 0.38f, 12, Vector3.zero);
        m.SetMaterial("FuelCoreGlow", new Color(0.22f, 0.92f, 0.48f), new Color(0.12f, 0.65f, 0.30f));
        m.AddTorus(new Vector3(0f, 0.20f, 0f), 0.145f, 0.025f, 12, 6, Vector3.zero);
        m.SetMaterial("ValveCap", new Color(0.28f, 0.30f, 0.34f));
        m.AddCylinder(new Vector3(0f, 0.41f, 0f), 0.06f, 0.04f, 0.06f, 8, Vector3.zero);
    }

    // --- B.3 Flowers & Dye Jars ---
    private static void BuildFlowerRed(ObjMeshWriter m)
    {
        m.SetMaterial("StemGreen", new Color(0.20f, 0.52f, 0.20f));
        m.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.022f, 0.018f, 0.32f, 6, Vector3.zero);
        m.SetMaterial("PoppyRed", new Color(0.92f, 0.14f, 0.16f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f;
            float r = a * Mathf.Deg2Rad;
            m.AddOrganicLump(new Vector3(Mathf.Cos(r) * 0.09f, 0.33f, Mathf.Sin(r) * 0.09f),
                new Vector3(0.11f, 0.03f, 0.11f), 90 + i, 0.08f, new Vector3(25f, a, 0f));
        }
        m.SetMaterial("PoppyCenter", new Color(0.12f, 0.10f, 0.12f));
        m.AddOrganicLump(new Vector3(0f, 0.33f, 0f), new Vector3(0.05f, 0.05f, 0.05f), 95, 0.05f);
    }

    private static void BuildFlowerYellow(ObjMeshWriter m)
    {
        m.SetMaterial("StemGreen", new Color(0.24f, 0.56f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.02f, 0.018f, 0.32f, 6, Vector3.zero);
        m.SetMaterial("DaisyPetal", new Color(0.98f, 0.88f, 0.22f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            float r = a * Mathf.Deg2Rad;
            m.AddTransformedBox(new Vector3(Mathf.Cos(r) * 0.11f, 0.33f, Mathf.Sin(r) * 0.11f),
                new Vector3(0.13f, 0.02f, 0.045f), new Vector3(0f, -a, 10f));
        }
        m.SetMaterial("DaisyPollen", new Color(0.86f, 0.48f, 0.08f));
        m.AddCylinder(new Vector3(0f, 0.33f, 0f), 0.06f, 0.05f, 0.04f, 8, Vector3.zero);
    }

    private static void BuildFlowerGold(ObjMeshWriter m)
    {
        m.SetMaterial("DesertStem", new Color(0.32f, 0.52f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.15f, 0f), 0.03f, 0.024f, 0.30f, 6, Vector3.zero);
        m.SetMaterial("MarigoldGold", new Color(1.0f, 0.62f, 0.08f));
        m.AddLathe(new Vector3(0f, 0.32f, 0f), new[]
        {
            new Vector2(0.02f, -0.05f), new Vector2(0.15f, 0.0f), new Vector2(0.11f, 0.06f), new Vector2(0.06f, 0.08f), new Vector2(0.01f, 0.06f)
        }, 10, Vector3.zero);
    }

    private static void BuildFlowerBlue(ObjMeshWriter m)
    {
        m.SetMaterial("FrostPad", new Color(0.22f, 0.44f, 0.42f));
        m.AddCylinder(new Vector3(0f, 0.02f, 0f), 0.20f, 0.20f, 0.03f, 10, Vector3.zero);
        m.SetMaterial("LotusBlue", new Color(0.28f, 0.78f, 1.0f), new Color(0.12f, 0.38f, 0.6f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            float r = a * Mathf.Deg2Rad;
            m.AddCrystalSpire(new Vector3(Mathf.Cos(r) * 0.08f, 0.04f, Mathf.Sin(r) * 0.08f),
                0.05f, 0.18f, 4, new Vector3(32f, -a, 0f));
        }
    }

    private static void BuildDyeJar(ObjMeshWriter m, Color pigmentColor, int variant)
    {
        m.SetMaterial("DyePigment", pigmentColor);
        float topW = variant == 0 ? 0.13f : (variant == 1 ? 0.10f : (variant == 2 ? 0.15f : 0.12f));
        int sides = variant == 2 ? 6 : 12;
        m.AddLathe(new Vector3(0f, 0.12f, 0f), new[]
        {
            new Vector2(0.01f, -0.12f), new Vector2(0.13f, -0.12f), new Vector2(topW, 0.03f), new Vector2(0.06f, 0.11f), new Vector2(0.01f, 0.11f)
        }, sides, Vector3.zero);
        m.SetMaterial("CorkSeal", new Color(0.56f, 0.38f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.26f, 0f), 0.05f, 0.055f, 0.07f, 8, Vector3.zero);
    }

    // --- B.4 Kits ---
    private static void BuildCampfireKit(ObjMeshWriter m)
    {
        m.SetMaterial("KitStones", new Color(0.45f, 0.45f, 0.48f));
        m.AddTorus(new Vector3(0f, 0.07f, 0f), 0.22f, 0.065f, 8, 6, Vector3.zero);
        m.SetMaterial("KitLogs", new Color(0.42f, 0.26f, 0.14f));
        m.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.06f, 0.05f, 0.42f, 7, new Vector3(72f, 25f, 0f));
        m.AddCylinder(new Vector3(0f, 0.12f, 0f), 0.06f, 0.05f, 0.42f, 7, new Vector3(72f, -35f, 0f));
    }

    private static void BuildWorktableKit(ObjMeshWriter m)
    {
        m.SetMaterial("BenchPlank", new Color(0.62f, 0.42f, 0.22f));
        m.AddTransformedBox(new Vector3(0f, 0.08f, 0f), new Vector3(0.46f, 0.14f, 0.32f), Vector3.zero);
        m.SetMaterial("BenchTools", new Color(0.52f, 0.55f, 0.60f));
        m.AddTransformedBox(new Vector3(0.06f, 0.17f, 0f), new Vector3(0.28f, 0.03f, 0.08f), new Vector3(0f, 18f, 0f));
    }

    private static void BuildFurnaceKit(ObjMeshWriter m)
    {
        m.SetMaterial("KilnStone", new Color(0.34f, 0.32f, 0.30f));
        m.AddCylinder(new Vector3(0f, 0.14f, 0f), 0.22f, 0.16f, 0.28f, 8, Vector3.zero);
        m.SetMaterial("KilnGlow", new Color(0.95f, 0.40f, 0.10f), new Color(0.6f, 0.2f, 0f));
        m.AddTransformedBox(new Vector3(0f, 0.08f, 0.16f), new Vector3(0.12f, 0.10f, 0.08f), Vector3.zero);
    }

    private static void BuildPurifierKit(ObjMeshWriter m)
    {
        m.SetMaterial("PurifierWood", new Color(0.46f, 0.30f, 0.18f));
        m.AddTransformedBox(new Vector3(0f, 0.05f, 0f), new Vector3(0.34f, 0.10f, 0.34f), Vector3.zero);
        m.SetMaterial("FilterCrystal", new Color(0.28f, 0.78f, 0.96f));
        m.AddCrystalSpire(new Vector3(0f, 0.10f, 0f), 0.09f, 0.26f, 6, Vector3.zero);
    }

    private static void BuildStorageChestKit(ObjMeshWriter m)
    {
        m.SetMaterial("ChestOak", new Color(0.52f, 0.34f, 0.18f));
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.24f, 0.28f), Vector3.zero);
        m.SetMaterial("ChestBands", new Color(0.32f, 0.34f, 0.38f));
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0.145f), new Vector3(0.08f, 0.10f, 0.03f), Vector3.zero);
    }

    private static void BuildBarricadeKit(ObjMeshWriter m)
    {
        m.SetMaterial("StakeTimber", new Color(0.48f, 0.30f, 0.16f));
        m.AddCylinder(new Vector3(-0.08f, 0.14f, 0f), 0.045f, 0.01f, 0.44f, 6, new Vector3(0f, 0f, -24f));
        m.AddCylinder(new Vector3(0.08f, 0.14f, 0f), 0.045f, 0.01f, 0.44f, 6, new Vector3(0f, 0f, 24f));
        m.AddCylinder(new Vector3(0f, 0.14f, 0.06f), 0.045f, 0.01f, 0.44f, 6, new Vector3(24f, 0f, 0f));
    }
}
