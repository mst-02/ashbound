using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step D Generator: Sculpts 22 100% unique .obj + .mtl 3D models & prefabs for
/// Lighter, Torch, Bow, Arrows, Spear, Sword, Shovel, Shields, Stone/Iron Tools,
/// 5 Armor Pieces, and 3 Island Ship Cores — bound cleanly to ItemData.worldDropPrefab.
/// </summary>
public static class AshboundPhaseDModelsSetup
{
    private const string ObjDir = "Assets/Art/Models/Generated/Gear";
    private const string PrefabDir = "Assets/Prefabs/Generated/Gear";
    private const string ItemsDir = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/3D Plan Step D: Generate 22 Unique Weapon, Tool, Armor & Core OBJ Models")]
    public static void GenerateStepDModels()
    {
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(PrefabDir);

        int built = 0;

        // D.1 Survival, Tools & Weapons
        built += BuildAndBind("lighter", BuildLighter);
        built += BuildAndBind("torch", BuildTorch);
        built += BuildAndBind("wooden_bow", BuildWoodenBow);
        built += BuildAndBind("wooden_arrow", m => BuildArrow(m, poisoned: false));
        built += BuildAndBind("poison_arrow", m => BuildArrow(m, poisoned: true));
        built += BuildAndBind("wooden_spear", BuildWoodenSpear);
        built += BuildAndBind("iron_sword", BuildIronSword);
        built += BuildAndBind("shovel", BuildShovel);
        built += BuildAndBind("wooden_shield", BuildWoodenShield);
        built += BuildAndBind("iron_shield", BuildIronShield);
        built += BuildAndBind("stone_axe", m => BuildAxe(m, isIron: false));
        built += BuildAndBind("iron_axe", m => BuildAxe(m, isIron: true));
        built += BuildAndBind("stone_pickaxe", m => BuildPickaxe(m, isIron: false));
        built += BuildAndBind("iron_pickaxe", m => BuildPickaxe(m, isIron: true));

        // D.2 Armor & 3 Island Ship Cores
        built += BuildAndBind("bone_helmet", BuildBoneHelmet);
        built += BuildAndBind("iron_helmet", BuildIronHelmet);
        built += BuildAndBind("leather_chest", BuildLeatherChest);
        built += BuildAndBind("iron_chest", BuildIronChest);
        built += BuildAndBind("fur_cloak", BuildFurCloak);
        built += BuildAndBind("ship_core_1", BuildShipCore1);
        built += BuildAndBind("ship_core_2", BuildShipCore2);
        built += BuildAndBind("ship_core_3", BuildShipCore3);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);
        Debug.Log($"[AshboundPhaseDModelsSetup] Generated {built} unique Step D Weapon/Armor/Core OBJ 3D models!");
    }

    private static int BuildAndBind(string itemId, System.Action<ObjMeshWriter> buildAction)
    {
        var w = new ObjMeshWriter();
        buildAction(w);
        string objPath = $"{ObjDir}/{itemId}_Model.obj";
        string prefabPath = $"{PrefabDir}/Drop_{itemId}_Prefab.prefab";
        GameObject prefab = w.ExportAndCreateDropPrefab(objPath, prefabPath, colliderRadius: 0.75f);
        if (prefab == null) return 0;

        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{itemId}.asset");
        if (item != null)
        {
            item.worldDropPrefab = prefab;
            EditorUtility.SetDirty(item);
        }
        return 1;
    }

    // --- D.1 ---
    private static void BuildLighter(ObjMeshWriter m)
    {
        m.SetMaterial("BrassCase", new Color(0.84f, 0.64f, 0.22f));
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0f), new Vector3(0.16f, 0.22f, 0.08f), Vector3.zero);
        // Flip-top lid open at 115 degrees
        m.AddTransformedBox(new Vector3(-0.08f, 0.27f, 0f), new Vector3(0.15f, 0.08f, 0.08f), new Vector3(0f, 0f, 55f));
        m.SetMaterial("SteelGuard", new Color(0.76f, 0.78f, 0.82f));
        m.AddCylinder(new Vector3(0.02f, 0.25f, 0f), 0.032f, 0.032f, 0.07f, 8, Vector3.zero);
        m.AddCylinder(new Vector3(0.055f, 0.25f, 0f), 0.024f, 0.024f, 0.028f, 10, new Vector3(90f, 0f, 0f));
        m.SetMaterial("WickEmber", new Color(0.95f, 0.45f, 0.10f), new Color(0.6f, 0.22f, 0.02f));
        m.AddCylinder(new Vector3(0.02f, 0.295f, 0f), 0.012f, 0.012f, 0.03f, 6, Vector3.zero);
    }

    private static void BuildTorch(ObjMeshWriter m)
    {
        m.SetMaterial("TorchWood", new Color(0.42f, 0.26f, 0.14f));
        m.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.030f, 0.045f, 0.48f, 10, Vector3.zero);
        m.SetMaterial("IronCollar", new Color(0.28f, 0.30f, 0.34f));
        m.AddTorus(new Vector3(0f, 0.44f, 0f), 0.048f, 0.012f, 10, 6, Vector3.zero);
        m.SetMaterial("OilRag", new Color(0.26f, 0.20f, 0.15f));
        m.AddOrganicLump(new Vector3(0f, 0.52f, 0f), new Vector3(0.075f, 0.095f, 0.075f), 201, 0.16f);
    }

    private static void BuildWoodenBow(ObjMeshWriter m)
    {
        m.SetMaterial("RecurveOak", new Color(0.48f, 0.28f, 0.14f));
        // Smooth sculpted recurve stave via connected capsules
        m.AddSmoothCapsule(new Vector3(0f, 0.23f, 0.05f), new Vector3(0f, 0.47f, 0.05f), 0.028f, 0.028f, 14, 3);
        m.AddSmoothCapsule(new Vector3(0f, 0.47f, 0.05f), new Vector3(0f, 0.63f, -0.01f), 0.026f, 0.019f, 14, 2);
        m.AddSmoothCapsule(new Vector3(0f, 0.63f, -0.01f), new Vector3(0f, 0.72f, -0.11f), 0.019f, 0.012f, 12, 2);
        m.AddSmoothCapsule(new Vector3(0f, 0.23f, 0.05f), new Vector3(0f, 0.07f, -0.01f), 0.026f, 0.019f, 14, 2);
        m.AddSmoothCapsule(new Vector3(0f, 0.07f, -0.01f), new Vector3(0f, -0.02f, -0.11f), 0.019f, 0.012f, 12, 2);
        m.SetMaterial("LeatherRiser", new Color(0.28f, 0.16f, 0.08f));
        m.AddCylinder(new Vector3(0f, 0.35f, 0.055f), 0.034f, 0.034f, 0.14f, 14, Vector3.zero);
        m.SetMaterial("BowString", new Color(0.90f, 0.87f, 0.78f));
        m.AddCylinder(new Vector3(0f, 0.35f, -0.11f), 0.006f, 0.006f, 0.72f, 8, Vector3.zero);
        // Nocked wooden arrow resting cleanly across the riser
        m.AddCylinder(new Vector3(0.025f, 0.37f, 0.05f), 0.009f, 0.009f, 0.56f, 8, new Vector3(90f, 0f, 0f));
        m.SetMaterial("ArrowTip", new Color(0.72f, 0.76f, 0.80f));
        m.AddCrystalSpire(new Vector3(0.025f, 0.37f, 0.34f), 0.022f, 0.08f, 4, new Vector3(90f, 0f, 0f));
    }

    private static void BuildArrow(ObjMeshWriter m, bool poisoned)
    {
        m.SetMaterial("Shaft", poisoned ? new Color(0.20f, 0.22f, 0.18f) : new Color(0.60f, 0.42f, 0.22f));
        m.AddCylinder(new Vector3(0f, 0.04f, 0f), 0.014f, 0.014f, 0.62f, 6, new Vector3(90f, 0f, 0f));
        m.SetMaterial("ArrowHead", poisoned ? new Color(0.20f, 0.90f, 0.26f) : new Color(0.55f, 0.58f, 0.62f),
            poisoned ? new Color(0.08f, 0.42f, 0.10f) : null);
        m.AddCrystalSpire(new Vector3(0f, 0.04f, 0.31f), 0.032f, 0.10f, 4, new Vector3(90f, 0f, 0f));
        m.SetMaterial("Fletch", poisoned ? new Color(0.24f, 0.78f, 0.24f) : new Color(0.88f, 0.22f, 0.20f));
        m.AddTransformedBox(new Vector3(0f, 0.04f, -0.26f), new Vector3(0.055f, 0.008f, 0.11f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.04f, -0.26f), new Vector3(0.008f, 0.055f, 0.11f), Vector3.zero);
    }

    private static void BuildWoodenSpear(ObjMeshWriter m)
    {
        m.SetMaterial("SpearShaft", new Color(0.45f, 0.28f, 0.14f));
        m.AddCylinder(new Vector3(0f, 0.45f, 0f), 0.025f, 0.022f, 0.95f, 8, Vector3.zero);
        m.SetMaterial("RawhideWrap", new Color(0.68f, 0.52f, 0.30f));
        m.AddTorus(new Vector3(0f, 0.88f, 0f), 0.030f, 0.012f, 8, 6, Vector3.zero);
        m.SetMaterial("FlintSpearhead", new Color(0.54f, 0.56f, 0.60f));
        m.AddCrystalSpire(new Vector3(0f, 0.90f, 0f), 0.052f, 0.24f, 4, new Vector3(0f, 45f, 0f));
    }

    private static void BuildIronSword(ObjMeshWriter m)
    {
        m.SetMaterial("BladeSteel", new Color(0.82f, 0.86f, 0.90f));
        m.AddCrystalSpire(new Vector3(0f, 0.24f, 0f), 0.055f, 0.62f, 4, new Vector3(0f, 45f, 0f));
        m.SetMaterial("CrossguardIron", new Color(0.32f, 0.34f, 0.38f));
        m.AddTransformedBox(new Vector3(0f, 0.23f, 0f), new Vector3(0.24f, 0.042f, 0.055f), Vector3.zero);
        m.SetMaterial("LeatherGrip", new Color(0.28f, 0.14f, 0.08f));
        m.AddCylinder(new Vector3(0f, 0.13f, 0f), 0.026f, 0.028f, 0.18f, 8, Vector3.zero);
        m.SetMaterial("PommelBrass", new Color(0.82f, 0.64f, 0.22f));
        m.AddOrganicLump(new Vector3(0f, 0.04f, 0f), new Vector3(0.045f, 0.040f, 0.045f), 210, 0.05f);
    }

    private static void BuildShovel(ObjMeshWriter m)
    {
        m.SetMaterial("AshShaft", new Color(0.55f, 0.38f, 0.20f));
        m.AddSmoothCapsule(new Vector3(0f, 0.16f, 0f), new Vector3(0f, 0.76f, 0f), 0.022f, 0.024f, 12, 3);
        m.SetMaterial("GripWrap", new Color(0.28f, 0.16f, 0.09f));
        m.AddSmoothCapsule(new Vector3(-0.07f, 0.78f, 0f), new Vector3(0.07f, 0.78f, 0f), 0.020f, 0.020f, 10, 2);
        m.SetMaterial("SpadeSteel", new Color(0.66f, 0.70f, 0.75f));
        m.AddHalfCylinder(new Vector3(0f, 0.08f, 0.01f), 0.115f, 0.21f, 12, new Vector3(90f, 0f, 0f));
        m.AddCrystalSpire(new Vector3(0f, -0.02f, 0.02f), 0.095f, 0.11f, 4, new Vector3(175f, 0f, 0f));
    }

    private static void BuildWoodenShield(ObjMeshWriter m)
    {
        m.SetMaterial("OakPlanks", new Color(0.52f, 0.34f, 0.18f));
        m.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.28f, 0.28f, 0.05f, 14, new Vector3(90f, 0f, 0f));
        m.SetMaterial("IronRim", new Color(0.32f, 0.34f, 0.38f));
        m.AddTorus(new Vector3(0f, 0.24f, 0f), 0.285f, 0.025f, 14, 6, new Vector3(90f, 0f, 0f));
        m.AddOrganicLump(new Vector3(0f, 0.24f, 0.04f), new Vector3(0.08f, 0.08f, 0.05f), 220, 0.05f);
    }

    private static void BuildIronShield(ObjMeshWriter m)
    {
        m.SetMaterial("SteelPlate", new Color(0.66f, 0.70f, 0.76f));
        m.AddTransformedBox(new Vector3(0f, 0.28f, 0f), new Vector3(0.44f, 0.56f, 0.055f), Vector3.zero);
        m.SetMaterial("BronzeTrim", new Color(0.80f, 0.58f, 0.20f));
        m.AddTransformedBox(new Vector3(0f, 0.28f, 0.032f), new Vector3(0.06f, 0.48f, 0.02f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.34f, 0.032f), new Vector3(0.36f, 0.06f, 0.02f), Vector3.zero);
    }

    private static void BuildAxe(ObjMeshWriter m, bool isIron)
    {
        // Curved contoured wooden haft with flared pommel swell & leather handle wrap
        m.SetMaterial("AxeHaft", isIron ? new Color(0.38f, 0.22f, 0.12f) : new Color(0.56f, 0.39f, 0.21f));
        m.AddSmoothCapsule(new Vector3(0f, 0.02f, -0.01f), new Vector3(0f, 0.36f, 0f), 0.027f, 0.024f, 14, 3);
        m.AddSmoothCapsule(new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0.68f, 0.015f), 0.024f, 0.029f, 14, 3);
        m.SetMaterial("LeatherGrip", new Color(0.26f, 0.14f, 0.08f));
        m.AddCylinder(new Vector3(0f, 0.14f, -0.005f), 0.029f, 0.027f, 0.16f, 14, Vector3.zero);

        // Forged/knapped poll & sweeping flared cutting edge pointing forward (+Z)
        m.SetMaterial("AxeHead", isIron ? new Color(0.64f, 0.68f, 0.74f) : new Color(0.46f, 0.48f, 0.50f));
        m.AddSmoothCapsule(new Vector3(0f, 0.60f, -0.04f), new Vector3(0f, 0.60f, 0.06f), 0.036f, 0.030f, 12, 3); // Poll socket
        m.AddCrystalSpire(new Vector3(0f, 0.60f, 0.02f), 0.062f, 0.16f, 4, new Vector3(90f, 45f, 0f));
        m.SetMaterial("AxeEdge", isIron ? new Color(0.86f, 0.90f, 0.95f) : new Color(0.58f, 0.60f, 0.63f));
        m.AddCrystalSpire(new Vector3(0f, 0.64f, 0.06f), 0.055f, 0.15f, 4, new Vector3(72f, 45f, 0f));
        m.AddCrystalSpire(new Vector3(0f, 0.56f, 0.06f), 0.055f, 0.15f, 4, new Vector3(108f, 45f, 0f));
        m.SetMaterial("Binding", isIron ? new Color(0.84f, 0.64f, 0.22f) : new Color(0.68f, 0.52f, 0.30f));
        m.AddTorus(new Vector3(0f, 0.60f, 0.01f), 0.038f, 0.013f, 14, 8, Vector3.zero);
    }

    private static void BuildPickaxe(ObjMeshWriter m, bool isIron)
    {
        m.SetMaterial("PickHaft", isIron ? new Color(0.36f, 0.21f, 0.12f) : new Color(0.56f, 0.39f, 0.21f));
        m.AddSmoothCapsule(new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.68f, 0f), 0.027f, 0.030f, 14, 3);
        m.SetMaterial("LeatherGrip", new Color(0.26f, 0.14f, 0.08f));
        m.AddCylinder(new Vector3(0f, 0.14f, 0f), 0.030f, 0.028f, 0.16f, 14, Vector3.zero);

        m.SetMaterial("PickHead", isIron ? new Color(0.76f, 0.80f, 0.86f) : new Color(0.48f, 0.50f, 0.54f));
        m.AddSmoothCapsule(new Vector3(0f, 0.61f, -0.05f), new Vector3(0f, 0.61f, 0.05f), 0.038f, 0.038f, 12, 3);
        // Forward & rear arched tapered pick tines along Z axis
        m.AddSmoothCapsule(new Vector3(0f, 0.61f, 0.04f), new Vector3(0f, 0.57f, 0.24f), 0.032f, 0.008f, 10, 2);
        m.AddSmoothCapsule(new Vector3(0f, 0.61f, -0.04f), new Vector3(0f, 0.58f, -0.20f), 0.030f, 0.008f, 10, 2);
        m.SetMaterial("Binding", isIron ? new Color(0.84f, 0.64f, 0.22f) : new Color(0.68f, 0.52f, 0.30f));
        m.AddTorus(new Vector3(0f, 0.61f, 0f), 0.039f, 0.013f, 14, 8, Vector3.zero);
    }

    // --- D.2 Armor & Cores ---
    private static void BuildBoneHelmet(ObjMeshWriter m)
    {
        m.SetMaterial("SkullBone", new Color(0.92f, 0.88f, 0.78f));
        m.AddOrganicLump(new Vector3(0f, 0.16f, 0f), new Vector3(0.19f, 0.16f, 0.21f), 230, 0.08f);
        m.SetMaterial("HornIvory", new Color(0.82f, 0.74f, 0.54f));
        m.AddCrystalSpire(new Vector3(-0.18f, 0.20f, 0.04f), 0.045f, 0.18f, 6, new Vector3(15f, 0f, 42f));
        m.AddCrystalSpire(new Vector3(0.18f, 0.20f, 0.04f), 0.045f, 0.18f, 6, new Vector3(15f, 0f, -42f));
    }

    private static void BuildIronHelmet(ObjMeshWriter m)
    {
        m.SetMaterial("KnightSteel", new Color(0.70f, 0.74f, 0.80f));
        m.AddCylinder(new Vector3(0f, 0.16f, 0f), 0.18f, 0.16f, 0.30f, 12, Vector3.zero);
        m.AddOrganicLump(new Vector3(0f, 0.29f, 0f), new Vector3(0.16f, 0.08f, 0.18f), 235, 0.04f);
        m.SetMaterial("VisorSlit", new Color(0.12f, 0.13f, 0.16f));
        m.AddTransformedBox(new Vector3(0f, 0.18f, 0.17f), new Vector3(0.20f, 0.04f, 0.04f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0.17f), new Vector3(0.04f, 0.12f, 0.04f), Vector3.zero);
    }

    private static void BuildLeatherChest(ObjMeshWriter m)
    {
        m.SetMaterial("LeatherCuirass", new Color(0.52f, 0.30f, 0.15f));
        m.AddOrganicLump(new Vector3(0f, 0.20f, 0f), new Vector3(0.21f, 0.21f, 0.13f), 237, 0.04f);
        m.AddSmoothCapsule(new Vector3(-0.14f, 0.34f, -0.02f), new Vector3(-0.15f, 0.34f, 0.06f), 0.055f, 0.050f, 12, 2);
        m.AddSmoothCapsule(new Vector3(0.14f, 0.34f, -0.02f), new Vector3(0.15f, 0.34f, 0.06f), 0.055f, 0.050f, 12, 2);
        m.SetMaterial("BuckleBrass", new Color(0.84f, 0.66f, 0.24f));
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0.115f), new Vector3(0.30f, 0.055f, 0.025f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.12f, 0.132f), new Vector3(0.08f, 0.075f, 0.02f), Vector3.zero);
    }

    private static void BuildIronChest(ObjMeshWriter m)
    {
        m.SetMaterial("PlateCuirass", new Color(0.68f, 0.72f, 0.78f));
        m.AddOrganicLump(new Vector3(0f, 0.21f, 0f), new Vector3(0.22f, 0.22f, 0.145f), 238, 0.03f);
        m.AddOrganicLump(new Vector3(-0.23f, 0.34f, 0f), new Vector3(0.095f, 0.085f, 0.14f), 240, 0.04f);
        m.AddOrganicLump(new Vector3(0.23f, 0.34f, 0f), new Vector3(0.095f, 0.085f, 0.14f), 241, 0.04f);
        m.SetMaterial("TrimGold", new Color(0.84f, 0.66f, 0.24f));
        m.AddTransformedBox(new Vector3(0f, 0.27f, 0.138f), new Vector3(0.16f, 0.16f, 0.02f), new Vector3(0f, 0f, 45f));
    }

    private static void BuildFurCloak(ObjMeshWriter m)
    {
        m.SetMaterial("ArcticWoolCloth", new Color(0.26f, 0.36f, 0.48f));
        m.AddOrganicLump(new Vector3(0f, 0.20f, -0.02f), new Vector3(0.24f, 0.23f, 0.12f), 242, 0.04f, new Vector3(8f, 0f, 0f));
        m.SetMaterial("PlushWolfFur", new Color(0.92f, 0.94f, 0.96f));
        m.AddTorus(new Vector3(0f, 0.38f, 0f), 0.16f, 0.078f, 18, 10, Vector3.zero);
    }

    private static void BuildShipCore1(ObjMeshWriter m)
    {
        m.SetMaterial("HeartwoodRing", new Color(0.46f, 0.28f, 0.14f));
        m.AddTorus(new Vector3(0f, 0.24f, 0f), 0.20f, 0.05f, 14, 7, new Vector3(90f, 0f, 0f));
        m.SetMaterial("EmeraldHeart", new Color(0.22f, 0.90f, 0.42f), new Color(0.10f, 0.55f, 0.22f));
        m.AddCrystalSpire(new Vector3(0f, 0.14f, 0f), 0.09f, 0.22f, 6, Vector3.zero);
    }

    private static void BuildShipCore2(ObjMeshWriter m)
    {
        m.SetMaterial("SolarBrass", new Color(0.88f, 0.66f, 0.20f));
        m.AddTorus(new Vector3(0f, 0.24f, 0f), 0.21f, 0.045f, 14, 6, Vector3.zero);
        m.AddTorus(new Vector3(0f, 0.24f, 0f), 0.21f, 0.045f, 14, 6, new Vector3(90f, 0f, 0f));
        m.SetMaterial("SolarDynamo", new Color(1.0f, 0.58f, 0.12f), new Color(0.75f, 0.32f, 0.04f));
        m.AddOrganicLump(new Vector3(0f, 0.24f, 0f), new Vector3(0.11f, 0.11f, 0.11f), 250, 0.05f);
    }

    private static void BuildShipCore3(ObjMeshWriter m)
    {
        m.SetMaterial("CryoFrame", new Color(0.32f, 0.42f, 0.56f));
        m.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.20f, 0.20f, 0.12f, 8, Vector3.zero);
        m.SetMaterial("CryoCrystal", new Color(0.26f, 0.88f, 1.0f), new Color(0.12f, 0.58f, 0.85f));
        m.AddCrystalSpire(new Vector3(0f, 0.24f, 0f), 0.10f, 0.26f, 6, Vector3.zero);
        m.AddCrystalSpire(new Vector3(0f, 0.24f, 0f), 0.10f, 0.22f, 6, new Vector3(180f, 0f, 0f));
    }
}
