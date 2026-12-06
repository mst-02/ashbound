using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step E Master 3D Model Generator:
/// - E.1: Sculpted OBJ+MTL prefabs for Campfire (3 states + back bundle), 4 Crafting Workstations,
///        Wooden Barricade, and ALL 21 BuildableData structures (bound directly to Resources/Buildables).
/// - E.2: World Props (DeathLootBag satchel, BridgeRepairNote signpost, DeadSailor),
///        6 Biome Nodes (Palm, Cactus, SunQuartz, FrostPine, GlacialIce, FrostIron),
///        8 Cave Architecture/Ore props, and Multi-Part Escape Ship Sloop stages.
/// </summary>
public static class AshboundPhaseEWorldModelsSetup
{
    private const string StructObjDir = "Assets/Art/Models/Generated/Structures";
    private const string StructMatDir = "Assets/Art/Materials/Generated/Structures";
    private const string StructPrefDir = "Assets/Prefabs/Generated/Structures";

    private const string WorldObjDir = "Assets/Art/Models/Generated/World";
    private const string WorldMatDir = "Assets/Art/Materials/Generated/World";
    private const string WorldPrefDir = "Assets/Prefabs/Generated/World";

    private const string BuildablesPrefDir = "Assets/Prefabs/Buildables";
    private const string BuildablesDataDir = "Assets/Resources/Buildables";

    [MenuItem("Tools/Ashbound/Step E: Generate Workstations, Buildables & World 3D Models")]
    public static void GenerateStepEModels()
    {
        EnsureDirectories();

        // ─── E.1: Campfire states & Workstations ──────────────────────────────
        BuildCampfireModels();
        BuildWorkstations();

        // ─── E.1b: All 21 BuildableData 3D Prefabs ────────────────────────────
        BuildAll21BuildablePrefabs();

        // ─── E.2: Storytelling Props, Biome Nodes, Caves & Escape Ship ────────
        BuildStorytellingWorldProps();
        BuildBridgeComponents();
        BuildBiomeNodePrefabs();
        BuildCaveArchitectureAndOres();
        BuildEscapeShipStages();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        Debug.Log("[AshboundPhaseEWorldModelsSetup] Generated all Step E Workstations, 21 Buildables, Biomes, Caves & Escape Ship OBJ 3D models!");
    }

    private static void EnsureDirectories()
    {
        Directory.CreateDirectory(StructObjDir);
        Directory.CreateDirectory(StructMatDir);
        Directory.CreateDirectory(StructPrefDir);
        Directory.CreateDirectory(WorldObjDir);
        Directory.CreateDirectory(WorldMatDir);
        Directory.CreateDirectory(WorldPrefDir);
        Directory.CreateDirectory(BuildablesPrefDir);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // E.1 : CAMPFIRE STATES & WORKSTATIONS
    // ═══════════════════════════════════════════════════════════════════════════

    private static void BuildCampfireModels()
    {
        // 1. Campfire Extinguished Model (Stone ring + dark ash bed + charred logs)
        var w = new ObjMeshWriter();
        AddStoneHearthRing(w, 0.72f, 10, new Color(0.32f, 0.32f, 0.34f));
        w.SetMaterial("AshBed", new Color(0.16f, 0.16f, 0.17f));
        w.AddCylinder(new Vector3(0f, 0.04f, 0f), 0.52f, 0.45f, 0.08f, 12, Vector3.zero, 0.08f, 51);
        w.SetMaterial("CharredLog", new Color(0.12f, 0.10f, 0.09f));
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f + 22f;
            float r = ang * Mathf.Deg2Rad;
            w.AddCylinder(new Vector3(Mathf.Cos(r) * 0.16f, 0.12f, Mathf.Sin(r) * 0.16f), 0.06f, 0.05f, 0.62f, 7,
                new Vector3(72f, ang, 0f), 0.06f, 100 + i);
        }
        SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Campfire_Extinguished_Model", withCollider: false);

        // 2. Campfire Embers Model (Glowing crackled coal bed + smoldering logs)
        w = new ObjMeshWriter();
        AddStoneHearthRing(w, 0.72f, 10, new Color(0.38f, 0.34f, 0.32f));
        w.SetMaterial("GlowingEmbers", new Color(0.95f, 0.30f, 0.06f), new Color(1.0f, 0.32f, 0.05f) * 1.4f);
        w.AddCylinder(new Vector3(0f, 0.05f, 0f), 0.48f, 0.40f, 0.10f, 12, Vector3.zero, 0.12f, 61);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            w.AddOrganicLump(new Vector3(Mathf.Cos(a) * 0.22f, 0.09f, Mathf.Sin(a) * 0.22f), new Vector3(0.11f, 0.06f, 0.10f), 70 + i, 0.28f);
        }
        w.SetMaterial("SmolderingLog", new Color(0.24f, 0.14f, 0.09f));
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f + 15f;
            float r = ang * Mathf.Deg2Rad;
            w.AddCylinder(new Vector3(Mathf.Cos(r) * 0.15f, 0.16f, Mathf.Sin(r) * 0.15f), 0.065f, 0.055f, 0.68f, 7,
                new Vector3(64f, ang, 0f), 0.05f, 120 + i);
        }
        SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Campfire_Embers_Model", withCollider: false);

        // 3. Campfire Burning Model (Teepee seasoned split logs + glowing core stones + iron grate)
        w = new ObjMeshWriter();
        AddStoneHearthRing(w, 0.78f, 12, new Color(0.42f, 0.40f, 0.38f));
        w.SetMaterial("HotCoalCore", new Color(1.0f, 0.45f, 0.10f), new Color(1.0f, 0.42f, 0.08f) * 1.6f);
        w.AddCylinder(new Vector3(0f, 0.06f, 0f), 0.46f, 0.38f, 0.11f, 12, Vector3.zero, 0.1f, 81);
        w.SetMaterial("FirewoodBark", new Color(0.44f, 0.26f, 0.14f));
        for (int i = 0; i < 6; i++)
        {
            float ang = i * 60f;
            float r = ang * Mathf.Deg2Rad;
            w.AddCylinder(new Vector3(Mathf.Cos(r) * 0.22f, 0.28f, Mathf.Sin(r) * 0.22f), 0.065f, 0.05f, 0.74f, 7,
                new Vector3(52f, ang, 0f), 0.05f, 140 + i);
        }
        w.SetMaterial("IronGrate", new Color(0.20f, 0.22f, 0.25f));
        for (int i = -1; i <= 1; i++)
        {
            w.AddTransformedBox(new Vector3(i * 0.18f, 0.36f, 0f), new Vector3(0.03f, 0.03f, 0.80f), Vector3.zero);
        }
        SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Campfire_Burning_Model", withCollider: false);

        // 4. Campfire Back-Carried Bundle Prefab (Ashwood bundle strapped in leather harness)
        w = new ObjMeshWriter();
        w.SetMaterial("BundleWood", new Color(0.32f, 0.22f, 0.14f));
        w.AddCylinder(new Vector3(-0.10f, 0.02f, 0f), 0.085f, 0.080f, 0.56f, 8, new Vector3(0f, 0f, 90f), 0.04f, 11);
        w.AddCylinder(new Vector3(0.10f, 0.02f, 0f), 0.085f, 0.080f, 0.56f, 8, new Vector3(0f, 0f, 90f), 0.04f, 12);
        w.AddCylinder(new Vector3(0f, 0.14f, 0f), 0.085f, 0.080f, 0.54f, 8, new Vector3(0f, 0f, 90f), 0.04f, 13);
        w.SetMaterial("CharredEnd", new Color(0.14f, 0.13f, 0.13f));
        w.AddCylinder(new Vector3(0f, -0.08f, 0.08f), 0.14f, 0.11f, 0.18f, 8, Vector3.zero, 0.08f, 14);
        w.SetMaterial("LeatherHarness", new Color(0.45f, 0.26f, 0.14f));
        w.AddTransformedBox(new Vector3(-0.14f, 0.06f, 0f), new Vector3(0.05f, 0.34f, 0.22f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0.14f, 0.06f, 0f), new Vector3(0.05f, 0.34f, 0.22f), Vector3.zero);
        w.SetMaterial("BrassBuckle", new Color(0.84f, 0.66f, 0.24f));
        w.AddTransformedBox(new Vector3(-0.14f, 0.08f, 0.12f), new Vector3(0.06f, 0.06f, 0.02f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0.14f, 0.08f, 0.12f), new Vector3(0.06f, 0.06f, 0.02f), Vector3.zero);
        SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Campfire_BackBundle_Prefab", withCollider: false);
    }

    private static void BuildWorkstations()
    {
        // 1. Worktable Station Prefab (Carpenter joinery table, vise, mallet, hand saw, ruler)
        var w = new ObjMeshWriter();
        w.SetMaterial("OakPlank", new Color(0.54f, 0.36f, 0.20f));
        for (int i = -1; i <= 1; i++)
            w.AddTransformedBox(new Vector3(0f, 0.78f, i * 0.30f), new Vector3(1.85f, 0.10f, 0.28f), Vector3.zero);
        w.SetMaterial("TimberLeg", new Color(0.38f, 0.24f, 0.13f));
        Vector3[] legs = { new(-0.78f, 0.37f, 0.36f), new(0.78f, 0.37f, 0.36f), new(-0.78f, 0.37f, -0.36f), new(0.78f, 0.37f, -0.36f) };
        foreach (var l in legs) w.AddTransformedBox(l, new Vector3(0.12f, 0.74f, 0.12f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.56f, 0.06f, 0.65f), Vector3.zero); // Lower tool shelf
        w.AddTransformedBox(new Vector3(-0.96f, 0.76f, 0.18f), new Vector3(0.08f, 0.14f, 0.36f), Vector3.zero); // Vise jaw
        w.SetMaterial("IronHardware", new Color(0.28f, 0.31f, 0.35f));
        w.AddCylinder(new Vector3(-1.02f, 0.76f, 0.18f), 0.03f, 0.03f, 0.22f, 8, new Vector3(0f, 0f, 90f));
        w.AddTransformedBox(new Vector3(-0.35f, 0.85f, -0.10f), new Vector3(0.46f, 0.02f, 0.14f), new Vector3(0f, 18f, 0f)); // Saw blade
        w.SetMaterial("MalletHead", new Color(0.66f, 0.48f, 0.26f));
        w.AddCylinder(new Vector3(0.42f, 0.88f, 0.12f), 0.07f, 0.07f, 0.16f, 8, new Vector3(0f, -25f, 90f));
        w.AddCylinder(new Vector3(0.32f, 0.86f, -0.04f), 0.025f, 0.025f, 0.26f, 8, new Vector3(90f, 20f, 0f));
        w.SetMaterial("BrassRuler", new Color(0.84f, 0.68f, 0.28f));
        w.AddTransformedBox(new Vector3(0.05f, 0.84f, 0.28f), new Vector3(0.55f, 0.015f, 0.06f), new Vector3(0f, -8f, 0f));

        GameObject workPref = SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Worktable_Station_Prefab", true, new Vector3(0f, 0.45f, 0f), new Vector3(1.95f, 0.90f, 1.05f));
        AddStationComponent(workPref, CraftingStationType.CraftingTable, "Worktable");

        // 2. Furnace Station Prefab (Domed stone kiln, arched mouth, glowing coals, stone chimney)
        w = new ObjMeshWriter();
        w.SetMaterial("KilnStone", new Color(0.36f, 0.35f, 0.34f));
        w.AddCylinder(new Vector3(0f, 0.14f, 0f), 0.78f, 0.76f, 0.28f, 12, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 0.58f, 0f), 0.74f, 0.52f, 0.60f, 12, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 1.04f, 0f), 0.52f, 0.24f, 0.32f, 12, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 1.48f, -0.08f), 0.22f, 0.20f, 0.65f, 10, Vector3.zero);
        w.SetMaterial("BrickArch", new Color(0.54f, 0.26f, 0.18f));
        w.AddCylinder(new Vector3(0f, 1.82f, -0.08f), 0.25f, 0.25f, 0.08f, 10, Vector3.zero);
        w.AddHalfCylinder(new Vector3(0f, 0.36f, 0.66f), 0.30f, 0.22f, 10, Vector3.zero);
        w.SetMaterial("KilnGlow", new Color(1.0f, 0.42f, 0.08f), new Color(1.0f, 0.36f, 0.05f) * 1.8f);
        w.AddTransformedBox(new Vector3(0f, 0.28f, 0.56f), new Vector3(0.38f, 0.26f, 0.16f), Vector3.zero);
        w.SetMaterial("IronFlueDoor", new Color(0.18f, 0.19f, 0.22f));
        w.AddTransformedBox(new Vector3(0.24f, 0.30f, 0.68f), new Vector3(0.06f, 0.32f, 0.14f), new Vector3(0f, -25f, 0f));

        GameObject furnPref = SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Furnace_Station_Prefab", true, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 1.7f, 1.5f));
        AddStationComponent(furnPref, CraftingStationType.Furnace, "Furnace");

        // 3. Purification Station Prefab (Timber frame, quartz crystal filter funnel, copper pipes, stone basin + pure water)
        w = new ObjMeshWriter();
        w.SetMaterial("TimberFrame", new Color(0.46f, 0.30f, 0.18f));
        w.AddTransformedBox(new Vector3(-0.55f, 0.72f, 0f), new Vector3(0.12f, 1.44f, 0.12f), new Vector3(0f, 0f, -10f));
        w.AddTransformedBox(new Vector3(0.55f, 0.72f, 0f), new Vector3(0.12f, 1.44f, 0.12f), new Vector3(0f, 0f, 10f));
        w.AddTransformedBox(new Vector3(0f, 1.38f, 0f), new Vector3(1.10f, 0.12f, 0.16f), Vector3.zero);
        w.SetMaterial("CarvedBasin", new Color(0.45f, 0.48f, 0.52f));
        w.AddCylinder(new Vector3(0f, 0.26f, 0f), 0.48f, 0.54f, 0.42f, 12, Vector3.zero);
        w.SetMaterial("PureWater", new Color(0.25f, 0.78f, 0.96f), new Color(0.12f, 0.52f, 0.74f) * 0.6f);
        w.AddCylinder(new Vector3(0f, 0.42f, 0f), 0.44f, 0.44f, 0.08f, 12, Vector3.zero);
        w.SetMaterial("CrystalFilter", new Color(0.75f, 0.95f, 1.0f), new Color(0.35f, 0.78f, 0.95f) * 0.7f);
        w.AddCylinder(new Vector3(0f, 1.04f, 0f), 0.08f, 0.34f, 0.52f, 10, Vector3.zero);
        w.SetMaterial("CopperCoil", new Color(0.78f, 0.42f, 0.22f));
        w.AddTorus(new Vector3(0f, 0.78f, 0f), 0.16f, 0.03f, 12, 6, Vector3.zero);
        w.AddTorus(new Vector3(0f, 0.68f, 0f), 0.18f, 0.03f, 12, 6, Vector3.zero);

        GameObject purPref = SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "Purification_Station_Prefab", true, new Vector3(0f, 0.72f, 0f), new Vector3(1.35f, 1.45f, 1.15f));
        AddStationComponent(purPref, CraftingStationType.PurificationStation, "Purification Station");

        // 4. Fuel Processor Station Prefab (Riveted copper boiler drum, pressure gauge, pipes & spigot)
        w = new ObjMeshWriter();
        w.SetMaterial("IronStand", new Color(0.22f, 0.24f, 0.27f));
        w.AddTransformedBox(new Vector3(-0.46f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.76f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0.46f, 0.22f, 0f), new Vector3(0.10f, 0.44f, 0.76f), Vector3.zero);
        w.SetMaterial("CopperBoiler", new Color(0.76f, 0.42f, 0.20f));
        w.AddCylinder(new Vector3(0f, 0.66f, 0f), 0.38f, 0.38f, 1.05f, 14, new Vector3(0f, 0f, 90f));
        w.SetMaterial("BoilerBands", new Color(0.32f, 0.34f, 0.38f));
        w.AddCylinder(new Vector3(-0.28f, 0.66f, 0f), 0.40f, 0.40f, 0.06f, 14, new Vector3(0f, 0f, 90f));
        w.AddCylinder(new Vector3(0.28f, 0.66f, 0f), 0.40f, 0.40f, 0.06f, 14, new Vector3(0f, 0f, 90f));
        w.AddCylinder(new Vector3(-0.22f, 1.24f, 0f), 0.10f, 0.08f, 0.56f, 10, Vector3.zero); // Chimney pipe
        w.SetMaterial("BrassGauge", new Color(0.92f, 0.76f, 0.28f));
        w.AddCylinder(new Vector3(0.18f, 1.06f, 0.26f), 0.11f, 0.11f, 0.05f, 10, new Vector3(90f, 0f, 0f));
        w.AddCylinder(new Vector3(0.58f, 0.56f, 0f), 0.04f, 0.03f, 0.20f, 8, new Vector3(0f, 0f, 90f)); // Tap

        GameObject fuelPref = SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "FuelProcessor_Station_Prefab", true, new Vector3(0f, 0.72f, 0f), new Vector3(1.45f, 1.45f, 1.15f));
        AddStationComponent(fuelPref, CraftingStationType.FuelProcessor, "Fuel Processor");

        // 5. Wooden Barricade Placed Prefab (Angled sharpened defense stakes)
        w = new ObjMeshWriter();
        w.SetMaterial("BarricadeLog", new Color(0.45f, 0.29f, 0.16f));
        w.AddTransformedBox(new Vector3(0f, 0.22f, 0f), new Vector3(2.20f, 0.18f, 0.26f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0f, 0.54f, 0.10f), new Vector3(2.15f, 0.14f, 0.14f), Vector3.zero);
        for (int i = -2; i <= 2; i++)
        {
            w.AddCylinder(new Vector3(i * 0.44f, 0.58f, -0.05f), 0.09f, 0.01f, 1.38f, 7, new Vector3(32f, 0f, 0f));
            w.AddCylinder(new Vector3(i * 0.44f, 0.44f, 0.26f), 0.07f, 0.07f, 0.85f, 7, new Vector3(-34f, 0f, 0f));
        }
        w.SetMaterial("IronBands", new Color(0.24f, 0.26f, 0.30f));
        w.AddTransformedBox(new Vector3(-0.75f, 0.22f, 0f), new Vector3(0.08f, 0.22f, 0.29f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0.75f, 0.22f, 0f), new Vector3(0.08f, 0.22f, 0.29f), Vector3.zero);
        SaveStaticModelPrefab(w, StructObjDir, StructMatDir, StructPrefDir, "WoodenBarricade_Prefab", true, new Vector3(0f, 0.55f, 0f), new Vector3(2.3f, 1.1f, 1.1f));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // E.1b : ALL 21 BUILDABLEDATA PREFABS
    // ═══════════════════════════════════════════════════════════════════════════

    private static void BuildAll21BuildablePrefabs()
    {
        Color oakWood = new Color(0.50f, 0.33f, 0.18f);
        Color darkWood = new Color(0.36f, 0.22f, 0.12f);
        Color ironCol = new Color(0.22f, 0.24f, 0.28f);
        Color ropeCol = new Color(0.76f, 0.65f, 0.46f);

        // 1. Cooking Pot
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("TripodWood", darkWood);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                float r = a * Mathf.Deg2Rad;
                w.AddCylinder(new Vector3(Mathf.Cos(r) * 0.24f, 0.62f, Mathf.Sin(r) * 0.24f), 0.04f, 0.03f, 1.38f, 7,
                    new Vector3(Mathf.Sin(r) * 18f, 0f, -Mathf.Cos(r) * 18f));
            }
            w.SetMaterial("RopeLashing", ropeCol);
            w.AddTorus(new Vector3(0f, 1.18f, 0f), 0.08f, 0.03f, 10, 6, Vector3.zero);
            w.SetMaterial("CastIron", ironCol);
            w.AddLathe(new Vector3(0f, 0.20f, 0f), new Vector2[] {
                new(0f,0f), new(0.20f,0f), new(0.32f,0.12f), new(0.34f,0.30f),
                new(0.29f,0.40f), new(0.33f,0.43f), new(0.26f,0.43f), new(0.27f,0.16f), new(0f,0.06f)
            }, 14, Vector3.zero);
            w.AddCylinder(new Vector3(0f, 0.90f, 0f), 0.015f, 0.015f, 0.56f, 6, Vector3.zero); // Hook chain
            w.SetMaterial("SimmerBroth", new Color(0.86f, 0.54f, 0.18f));
            w.AddCylinder(new Vector3(0f, 0.54f, 0f), 0.26f, 0.26f, 0.04f, 12, Vector3.zero);

            BuildAndBindBuildable("cooking_pot", "Cooking_Pot_Prefab", w, new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 1.1f, 0.95f), false, 0.05f,
                root => EnsureComponent<CookingPot>(root));
        }

        // 2. Drying Rack (True crossed A-frame joints, crossbar cradled at top crotch, forged J-hooks with pointed tips!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("FrameWood", darkWood);
            // Left & right crossed A-frame legs (exact endpoints so top tips cross neatly around crossbar at y=1.62)
            w.AddSmoothCapsule(new Vector3(-0.92f, 0.04f, 0.48f), new Vector3(-0.92f, 1.74f, -0.05f), 0.058f, 0.046f, 12, 2);
            w.AddSmoothCapsule(new Vector3(-0.92f, 0.04f, -0.48f), new Vector3(-0.92f, 1.74f, 0.05f), 0.058f, 0.046f, 12, 2);
            w.AddSmoothCapsule(new Vector3(0.92f, 0.04f, 0.48f), new Vector3(0.92f, 1.74f, -0.05f), 0.058f, 0.046f, 12, 2);
            w.AddSmoothCapsule(new Vector3(0.92f, 0.04f, -0.48f), new Vector3(0.92f, 1.74f, 0.05f), 0.058f, 0.046f, 12, 2);
            // Horizontal A-frame side braces + rear stabilizer bar
            w.AddSmoothCapsule(new Vector3(-0.92f, 0.54f, -0.34f), new Vector3(-0.92f, 0.54f, 0.34f), 0.040f, 0.040f, 10, 2);
            w.AddSmoothCapsule(new Vector3(0.92f, 0.54f, -0.34f), new Vector3(0.92f, 0.54f, 0.34f), 0.040f, 0.040f, 10, 2);
            w.AddSmoothCapsule(new Vector3(-0.92f, 0.28f, -0.41f), new Vector3(0.92f, 0.28f, -0.41f), 0.036f, 0.036f, 10, 2);
            // Main horizontal oak crossbar seated solidly inside the A-frame apex (y=1.62)
            w.SetMaterial("CrossbarOak", oakWood);
            w.AddSmoothCapsule(new Vector3(-1.14f, 1.62f, 0f), new Vector3(1.14f, 1.62f, 0f), 0.052f, 0.052f, 14, 2);

            // Rope lashings tightly binding both A-frame joints and hook collars (no floating mid-air cords!)
            w.SetMaterial("DryingRope", ropeCol);
            w.AddTorus(new Vector3(-0.92f, 1.62f, 0f), 0.072f, 0.018f, 12, 6, new Vector3(0f, 0f, 90f));
            w.AddTorus(new Vector3(-0.92f, 1.62f, 0f), 0.072f, 0.018f, 12, 6, new Vector3(45f, 0f, 0f));
            w.AddTorus(new Vector3(0.92f, 1.62f, 0f), 0.072f, 0.018f, 12, 6, new Vector3(0f, 0f, 90f));
            w.AddTorus(new Vector3(0.92f, 1.62f, 0f), 0.072f, 0.018f, 12, 6, new Vector3(-45f, 0f, 0f));

            // 3 Forged Iron J-Hooks wrapped around the crossbar with curved cradle and upturned pointed tip (y=1.43, z=0.082)
            w.SetMaterial("IronHook", ironCol);
            for (int i = -1; i <= 1; i++)
            {
                float hx = i * 0.55f;
                w.AddTorus(new Vector3(hx, 1.62f, 0f), 0.056f, 0.013f, 14, 7, new Vector3(0f, 0f, 90f));
                w.AddSmoothCapsule(new Vector3(hx, 1.57f, 0f), new Vector3(hx, 1.38f, 0f), 0.015f, 0.014f, 10, 2);
                w.AddSmoothCapsule(new Vector3(hx, 1.38f, 0f), new Vector3(hx, 1.31f, 0.045f), 0.014f, 0.014f, 10, 2);
                w.AddSmoothCapsule(new Vector3(hx, 1.31f, 0.045f), new Vector3(hx, 1.34f, 0.095f), 0.014f, 0.012f, 10, 2);
                // Tapered pointed hook tip ("bouz") pointing upward-inward where meat hangs!
                w.AddSmoothCapsule(new Vector3(hx, 1.34f, 0.095f), new Vector3(hx, 1.43f, 0.082f), 0.012f, 0.004f, 10, 2);
            }

            BuildAndBindBuildable("drying_rack", "Drying_Rack_Prefab", w, new Vector3(0f, 0.90f, 0f), new Vector3(2.2f, 1.8f, 1.15f), false, 0.05f,
                root => { MeatDryingRack mdr = EnsureComponent<MeatDryingRack>(root); SetupDryingRackHooks(root, mdr); });
        }

        // 3. Storage Chest
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("ChestOak", oakWood);
            w.AddTransformedBox(new Vector3(0f, 0.28f, 0f), new Vector3(1.22f, 0.56f, 0.74f), Vector3.zero);
            w.AddHalfCylinder(new Vector3(0f, 0.56f, 0f), 0.37f, 1.22f, 12, new Vector3(0f, 90f, 0f));
            w.SetMaterial("IronStraps", ironCol);
            for (int i = -1; i <= 1; i++)
            {
                w.AddTransformedBox(new Vector3(i * 0.44f, 0.28f, 0f), new Vector3(0.08f, 0.58f, 0.78f), Vector3.zero);
                w.AddHalfCylinder(new Vector3(i * 0.44f, 0.56f, 0f), 0.385f, 0.08f, 12, new Vector3(0f, 90f, 0f));
            }
            w.SetMaterial("BrassLock", new Color(0.88f, 0.70f, 0.24f));
            w.AddTransformedBox(new Vector3(0f, 0.52f, 0.39f), new Vector3(0.16f, 0.20f, 0.04f), Vector3.zero);
            BuildAndBindBuildable("storage_chest", "Storage_Chest_Prefab", w, new Vector3(0f, 0.44f, 0f), new Vector3(1.3f, 0.88f, 0.85f), false, 0.05f,
                root => EnsureComponent<StorageChestInteractable>(root));
        }

        // 4. Wooden Bed
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("BedOak", darkWood);
            w.AddTransformedBox(new Vector3(0f, 0.24f, 0f), new Vector3(1.26f, 0.16f, 2.24f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.60f, -1.06f), new Vector3(1.28f, 0.72f, 0.12f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.42f, 1.06f), new Vector3(1.28f, 0.42f, 0.10f), Vector3.zero);
            Vector3[] posts = { new(-0.59f,0.52f,-1.06f), new(0.59f,0.52f,-1.06f), new(-0.59f,0.36f,1.06f), new(0.59f,0.36f,1.06f) };
            foreach (var p in posts) w.AddCylinder(p, 0.06f, 0.055f, 0.95f, 8, Vector3.zero);
            w.SetMaterial("MattressLinen", new Color(0.93f, 0.91f, 0.86f));
            w.AddTransformedBox(new Vector3(0f, 0.42f, 0.02f), new Vector3(1.12f, 0.20f, 2.00f), Vector3.zero);
            w.AddOrganicLump(new Vector3(0f, 0.56f, -0.74f), new Vector3(0.42f, 0.09f, 0.22f), 55, 0.08f);
            w.SetMaterial("QuiltWarm", new Color(0.68f, 0.22f, 0.22f));
            w.AddTransformedBox(new Vector3(0f, 0.46f, 0.34f), new Vector3(1.16f, 0.17f, 1.38f), Vector3.zero);

            BuildAndBindBuildable("wooden_bed", "Wooden_Bed_Prefab", w, new Vector3(0f, 0.45f, 0f), new Vector3(1.35f, 0.90f, 2.35f), false, 0.05f,
                root => EnsureComponent<SleepBed>(root));
        }

        // 5. Wooden Barrel (Hollow open-top barrel for BarrelStorage item stacking!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("BarrelOak", oakWood);
            w.AddLathe(Vector3.zero, new Vector2[] {
                new(0f,0f), new(0.36f,0f), new(0.46f,0.44f), new(0.38f,0.88f),
                new(0.32f,0.88f), new(0.38f,0.44f), new(0.31f,0.08f), new(0f,0.08f)
            }, 14, Vector3.zero);
            w.SetMaterial("IronHoops", ironCol);
            w.AddTorus(new Vector3(0f, 0.14f, 0f), 0.385f, 0.022f, 14, 5, Vector3.zero);
            w.AddTorus(new Vector3(0f, 0.44f, 0f), 0.460f, 0.022f, 14, 5, Vector3.zero);
            w.AddTorus(new Vector3(0f, 0.78f, 0f), 0.395f, 0.022f, 14, 5, Vector3.zero);

            BuildAndBindBuildable("wooden_barrel", "Wooden_Barrel_Prefab", w, new Vector3(0f, 0.45f, 0f), new Vector3(0.95f, 0.90f, 0.95f), false, 0.05f,
                root => EnsureComponent<BarrelStorage>(root));
        }

        // 6. Wooden Wall
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("WallStoneFoot", new Color(0.42f, 0.42f, 0.44f));
            w.AddTransformedBox(new Vector3(0f, 0.14f, 0f), new Vector3(2.60f, 0.28f, 0.56f), Vector3.zero);
            w.SetMaterial("WallTimber", oakWood);
            for (int i = -3; i <= 3; i++)
                w.AddCylinder(new Vector3(i * 0.36f, 1.32f, 0f), 0.17f, 0.02f, 2.28f, 8, Vector3.zero);
            w.SetMaterial("WallBrace", darkWood);
            w.AddTransformedBox(new Vector3(0f, 0.72f, 0.18f), new Vector3(2.58f, 0.16f, 0.12f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 1.72f, 0.18f), new Vector3(2.58f, 0.16f, 0.12f), Vector3.zero);
            BuildAndBindBuildable("wooden_wall", "Wooden_Wall_Prefab", w, new Vector3(0f, 1.2f, 0f), new Vector3(2.6f, 2.4f, 0.55f), false, 0.05f);
        }

        // 7. Wooden Fence
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("FenceWood", oakWood);
            w.AddCylinder(new Vector3(-1.05f, 0.62f, 0f), 0.10f, 0.04f, 1.24f, 6, Vector3.zero);
            w.AddCylinder(new Vector3(1.05f, 0.62f, 0f), 0.10f, 0.04f, 1.24f, 6, Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.42f, 0f), new Vector3(2.30f, 0.12f, 0.09f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.88f, 0f), new Vector3(2.30f, 0.12f, 0.09f), Vector3.zero);
            BuildAndBindBuildable("wooden_fence", "Wooden_Fence_Prefab", w, new Vector3(0f, 0.60f, 0f), new Vector3(2.4f, 1.2f, 0.4f), false, 0.05f);
        }

        // 8. Wooden Gate (Animated GatePivot preserved!)
        {
            var wPosts = new ObjMeshWriter();
            wPosts.SetMaterial("GatePost", darkWood);
            wPosts.AddCylinder(new Vector3(-1.12f, 0.68f, 0f), 0.12f, 0.10f, 1.36f, 8, Vector3.zero);
            wPosts.AddCylinder(new Vector3(1.12f, 0.68f, 0f), 0.12f, 0.10f, 1.36f, 8, Vector3.zero);
            wPosts.SetMaterial("GateCrossBeam", oakWood);
            wPosts.AddTransformedBox(new Vector3(0f, 1.36f, 0f), new Vector3(2.48f, 0.14f, 0.18f), Vector3.zero);

            var wLeaf = new ObjMeshWriter();
            wLeaf.SetMaterial("GateLeafWood", oakWood);
            wLeaf.AddTransformedBox(new Vector3(1.02f, 0.92f, 0f), new Vector3(2.04f, 0.14f, 0.11f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(1.02f, 0.44f, 0f), new Vector3(2.04f, 0.14f, 0.11f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(1.02f, 0.68f, 0f), new Vector3(0.14f, 0.86f, 0.12f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(1.02f, 0.68f, 0f), new Vector3(2.05f, 0.11f, 0.11f), new Vector3(0f, 0f, 22f));
            wLeaf.SetMaterial("GateIron", ironCol);
            wLeaf.AddTransformedBox(new Vector3(0.16f, 0.92f, 0f), new Vector3(0.32f, 0.16f, 0.14f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(1.94f, 0.68f, 0.08f), new Vector3(0.18f, 0.08f, 0.06f), Vector3.zero);

            GameObject gateRoot = new GameObject("Wooden_Gate_Prefab");
            AttachObjVisual(wPosts, StructObjDir, StructMatDir, "Wooden_Gate_Posts", gateRoot.transform, "VisualPosts");
            GameObject pivot = new GameObject("GatePivot");
            pivot.transform.SetParent(gateRoot.transform, false);
            pivot.transform.localPosition = new Vector3(-1.02f, 0f, 0f);
            AttachObjVisual(wLeaf, StructObjDir, StructMatDir, "Wooden_Gate_Leaf", pivot.transform, "VisualLeaf");

            BoxCollider bc = gateRoot.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.70f, 0f);
            bc.size = new Vector3(2.4f, 1.4f, 0.45f);
            FarmGate fg = gateRoot.AddComponent<FarmGate>();
            fg.doorPivot = pivot.transform;
            SaveAndBindBuildableGameObject(gateRoot, "wooden_gate", "Wooden_Gate_Prefab", false, 0.05f);
        }

        // 9. Wooden Door (Hinged swinging leaf via FarmGate!)
        {
            var wFrame = new ObjMeshWriter();
            wFrame.SetMaterial("DoorFrame", darkWood);
            wFrame.AddTransformedBox(new Vector3(-0.74f, 1.15f, 0f), new Vector3(0.18f, 2.30f, 0.24f), Vector3.zero);
            wFrame.AddTransformedBox(new Vector3(0.74f, 1.15f, 0f), new Vector3(0.18f, 2.30f, 0.24f), Vector3.zero);
            wFrame.AddTransformedBox(new Vector3(0f, 2.24f, 0f), new Vector3(1.66f, 0.20f, 0.26f), Vector3.zero);

            var wLeaf = new ObjMeshWriter();
            wLeaf.SetMaterial("DoorPlanks", oakWood);
            for (int i = 0; i < 3; i++)
                wLeaf.AddTransformedBox(new Vector3(0.25f + i * 0.40f, 1.08f, 0f), new Vector3(0.38f, 2.08f, 0.11f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(0.65f, 1.10f, 0.075f), new Vector3(1.26f, 0.14f, 0.06f), new Vector3(0f, 0f, 34f));
            wLeaf.SetMaterial("DoorIron", ironCol);
            wLeaf.AddTransformedBox(new Vector3(0.12f, 1.72f, 0f), new Vector3(0.22f, 0.12f, 0.13f), Vector3.zero);
            wLeaf.AddTransformedBox(new Vector3(0.12f, 0.44f, 0f), new Vector3(0.22f, 0.12f, 0.13f), Vector3.zero);
            wLeaf.AddTorus(new Vector3(1.06f, 1.05f, 0.10f), 0.07f, 0.018f, 12, 6, new Vector3(90f, 0f, 0f));

            GameObject doorRoot = new GameObject("Wooden_Door_Prefab");
            AttachObjVisual(wFrame, StructObjDir, StructMatDir, "Wooden_Door_Frame", doorRoot.transform, "VisualFrame");
            GameObject doorPivot = new GameObject("DoorPivot");
            doorPivot.transform.SetParent(doorRoot.transform, false);
            doorPivot.transform.localPosition = new Vector3(-0.65f, 0f, 0f);
            AttachObjVisual(wLeaf, StructObjDir, StructMatDir, "Wooden_Door_Leaf", doorPivot.transform, "VisualLeaf");

            BoxCollider bc = doorRoot.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 1.15f, 0f);
            bc.size = new Vector3(1.65f, 2.30f, 0.40f);
            FarmGate fg = doorRoot.AddComponent<FarmGate>();
            fg.doorPivot = doorPivot.transform;
            fg.openAngle = 92f;
            SaveAndBindBuildableGameObject(doorRoot, "wooden_door", "Wooden_Door_Prefab", false, 0.05f);
        }

        // 10. Feeding Trough (Preserves FarmEnclosure + FeedFill sculpted hay mound!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("TroughWood", oakWood);
            w.AddTransformedBox(new Vector3(0f, 0.24f, 0f), new Vector3(1.74f, 0.10f, 0.72f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.42f, 0.36f), new Vector3(1.78f, 0.34f, 0.09f), new Vector3(-12f, 0f, 0f));
            w.AddTransformedBox(new Vector3(0f, 0.42f, -0.36f), new Vector3(1.78f, 0.34f, 0.09f), new Vector3(12f, 0f, 0f));
            w.AddTransformedBox(new Vector3(-0.84f, 0.42f, 0f), new Vector3(0.09f, 0.34f, 0.78f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0.84f, 0.42f, 0f), new Vector3(0.09f, 0.34f, 0.78f), Vector3.zero);
            w.AddTransformedBox(new Vector3(-0.68f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.76f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0.68f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.76f), Vector3.zero);

            var wGrain = new ObjMeshWriter();
            wGrain.SetMaterial("GoldenHay", new Color(0.86f, 0.72f, 0.24f));
            wGrain.AddOrganicLump(new Vector3(-0.35f, 0.42f, 0f), new Vector3(0.42f, 0.14f, 0.26f), 21, 0.22f);
            wGrain.AddOrganicLump(new Vector3(0.35f, 0.42f, 0f), new Vector3(0.42f, 0.14f, 0.26f), 22, 0.22f);
            wGrain.AddOrganicLump(new Vector3(0f, 0.45f, 0f), new Vector3(0.38f, 0.15f, 0.28f), 23, 0.22f);

            GameObject trough = new GameObject("Feeding_Trough_Prefab");
            AttachObjVisual(w, StructObjDir, StructMatDir, "Feeding_Trough_Mesh", trough.transform, "VisualModel");
            GameObject fill = AttachObjVisual(wGrain, StructObjDir, StructMatDir, "Feeding_Trough_Grain", trough.transform, "FeedFill");
            fill.SetActive(false);

            BoxCollider bc = trough.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.35f, 0f);
            bc.size = new Vector3(1.85f, 0.70f, 0.90f);
            trough.AddComponent<FarmEnclosure>();
            SaveAndBindBuildableGameObject(trough, "feeding_trough", "Feeding_Trough_Prefab", false, 0.05f);
        }

        // 11. Flag Post
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("CairnStone", new Color(0.46f, 0.46f, 0.48f));
            w.AddCylinder(new Vector3(0f, 0.18f, 0f), 0.46f, 0.34f, 0.36f, 8, Vector3.zero, 0.14f, 99);
            w.SetMaterial("MastPole", darkWood);
            w.AddCylinder(new Vector3(0f, 1.72f, 0f), 0.075f, 0.05f, 3.10f, 8, Vector3.zero);
            w.SetMaterial("BrassFinial", new Color(0.90f, 0.72f, 0.24f));
            w.AddCrystalSpire(new Vector3(0f, 3.34f, 0f), 0.06f, 0.22f, 6, Vector3.zero);
            w.SetMaterial("CrimsonPennant", new Color(0.84f, 0.18f, 0.16f));
            w.AddTransformedBox(new Vector3(0.36f, 2.92f, 0f), new Vector3(0.68f, 0.44f, 0.03f), new Vector3(0f, 8f, 0f));
            w.AddTransformedBox(new Vector3(0.86f, 2.90f, 0.06f), new Vector3(0.42f, 0.28f, 0.025f), new Vector3(0f, -10f, 0f));
            BuildAndBindBuildable("flag_post", "Flag_Post_Prefab", w, new Vector3(0f, 1.6f, 0f), new Vector3(0.75f, 3.2f, 0.75f), false, 0.05f,
                root => EnsureComponent<FlagPostBeacon>(root));
        }

        // 12. Watchtower (Open walkthrough stilts + upper floor deck collider + climbable LadderTrigger!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("TowerTimber", darkWood);
            Vector3[] stilts = { new(-1.15f,2.0f,-1.15f), new(1.15f,2.0f,-1.15f), new(-1.15f,2.0f,1.15f), new(1.15f,2.0f,1.15f) };
            foreach (var s in stilts) w.AddCylinder(s, 0.14f, 0.11f, 4.10f, 8, Vector3.zero);
            w.SetMaterial("TowerPlanks", oakWood);
            for (int i = -2; i <= 2; i++)
                w.AddTransformedBox(new Vector3(i * 0.56f, 3.45f, 0f), new Vector3(0.52f, 0.14f, 2.75f), Vector3.zero);
            // Perimeter railing (open gap on ladder side -Z for smooth climb access)
            w.AddTransformedBox(new Vector3(0f, 4.10f, 1.28f), new Vector3(2.60f, 0.12f, 0.12f), Vector3.zero);
            w.AddTransformedBox(new Vector3(-1.28f, 4.10f, 0f), new Vector3(0.12f, 0.12f, 2.60f), Vector3.zero);
            w.AddTransformedBox(new Vector3(1.28f, 4.10f, 0f), new Vector3(0.12f, 0.12f, 2.60f), Vector3.zero);
            w.AddTransformedBox(new Vector3(-0.84f, 4.10f, -1.28f), new Vector3(0.82f, 0.12f, 0.12f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0.84f, 4.10f, -1.28f), new Vector3(0.82f, 0.12f, 0.12f), Vector3.zero);
            // Ladder stringers + rungs
            w.AddCylinder(new Vector3(-0.38f, 1.85f, -1.28f), 0.045f, 0.045f, 3.70f, 6, Vector3.zero);
            w.AddCylinder(new Vector3(0.38f, 1.85f, -1.28f), 0.045f, 0.045f, 3.70f, 6, Vector3.zero);
            for (int r = 0; r < 6; r++)
                w.AddTransformedBox(new Vector3(0f, 0.52f + r * 0.52f, -1.28f), new Vector3(0.76f, 0.08f, 0.08f), Vector3.zero);

            GameObject tower = new GameObject("Watchtower_Prefab");
            AttachObjVisual(w, StructObjDir, StructMatDir, "Watchtower_Prefab", tower.transform, "VisualModel");

            // 4 separate post colliders (player walks freely beneath!) + deck floor + safety rails
            for (int p = 0; p < stilts.Length; p++)
            {
                GameObject postCol = new GameObject($"StiltCollider_{p}");
                postCol.transform.SetParent(tower.transform, false);
                BoxCollider pbc = postCol.AddComponent<BoxCollider>();
                pbc.center = new Vector3(stilts[p].x, 1.80f, stilts[p].z);
                pbc.size = new Vector3(0.32f, 3.60f, 0.32f);
            }
            GameObject deckCol = new GameObject("DeckCollider");
            deckCol.transform.SetParent(tower.transform, false);
            BoxCollider dbc = deckCol.AddComponent<BoxCollider>();
            dbc.center = new Vector3(0f, 3.45f, 0f);
            dbc.size = new Vector3(2.80f, 0.22f, 2.80f);

            GameObject ladderTrig = new GameObject("LadderTrigger");
            ladderTrig.transform.SetParent(tower.transform, false);
            BoxCollider lbc = ladderTrig.AddComponent<BoxCollider>();
            lbc.isTrigger = true;
            lbc.center = new Vector3(0f, 1.80f, -1.32f);
            lbc.size = new Vector3(0.95f, 3.60f, 0.70f);
            EnsureComponent<WatchtowerClimbInteractable>(ladderTrig);

            SaveAndBindBuildableGameObject(tower, "watchtower", "Watchtower_Prefab", false, 0.08f);
        }

        // 13. Rain Collector (Animated rising RainWaterLevel + drink thirst on [E]!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("RainBarrelWood", oakWood);
            w.AddLathe(Vector3.zero, new Vector2[] {
                new(0f,0f), new(0.42f,0f), new(0.50f,0.42f), new(0.44f,0.84f),
                new(0.38f,0.84f), new(0.40f,0.10f), new(0f,0.10f)
            }, 14, Vector3.zero);
            w.SetMaterial("CopperFunnel", new Color(0.78f, 0.45f, 0.22f));
            w.AddLathe(new Vector3(0f, 0.84f, 0f), new Vector2[] {
                new(0.24f,0f), new(0.68f,0.42f), new(0.64f,0.44f), new(0.20f,0.02f)
            }, 14, Vector3.zero);

            var wWater = new ObjMeshWriter();
            wWater.SetMaterial("PureRainWater", new Color(0.24f, 0.72f, 0.94f));
            wWater.AddCylinder(Vector3.zero, 0.36f, 0.36f, 0.045f, 14, Vector3.zero);

            GameObject rc = new GameObject("Rain_Collector_Prefab");
            AttachObjVisual(w, StructObjDir, StructMatDir, "Rain_Collector_Mesh", rc.transform, "VisualModel");
            GameObject water = AttachObjVisual(wWater, StructObjDir, StructMatDir, "Rain_Collector_Water", rc.transform, "RainWaterLevel");
            water.transform.localPosition = new Vector3(0f, 0.45f, 0f);

            BoxCollider bc = rc.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.65f, 0f);
            bc.size = new Vector3(1.35f, 1.3f, 1.35f);
            EnsureComponent<RainCollectorInteractable>(rc);
            SaveAndBindBuildableGameObject(rc, "rain_collector", "Rain_Collector_Prefab", false, 0.05f);
        }

        // 14. Weapon Rack
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("RackTimber", oakWood);
            w.AddCylinder(new Vector3(-0.74f, 0.76f, 0f), 0.07f, 0.06f, 1.60f, 7, new Vector3(14f, 0f, 0f));
            w.AddCylinder(new Vector3(0.74f, 0.76f, 0f), 0.07f, 0.06f, 1.60f, 7, new Vector3(14f, 0f, 0f));
            w.AddTransformedBox(new Vector3(0f, 0.10f, 0.14f), new Vector3(1.72f, 0.14f, 0.42f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.68f, 0.08f), new Vector3(1.66f, 0.10f, 0.14f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 1.24f, 0.16f), new Vector3(1.66f, 0.10f, 0.14f), Vector3.zero);
            w.SetMaterial("IronPegs", ironCol);
            for (int i = -1; i <= 1; i++)
                w.AddCylinder(new Vector3(i * 0.45f, 1.26f, 0.25f), 0.025f, 0.025f, 0.16f, 6, new Vector3(90f, 0f, 0f));
            BuildAndBindBuildable("weapon_rack", "Weapon_Rack_Prefab", w, new Vector3(0f, 0.78f, 0f), new Vector3(1.8f, 1.56f, 0.75f), false, 0.05f,
                root => EnsureComponent<WeaponRackStandInteractable>(root).isBowStand = false);
        }

        // 15. Bow Stand (Archery Workstation + carved recurve bow stave resting cleanly on horn pegs!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("StandWood", darkWood);
            w.AddCylinder(new Vector3(0f, 0.08f, 0f), 0.36f, 0.32f, 0.16f, 8, Vector3.zero);
            w.AddCylinder(new Vector3(0f, 0.76f, 0f), 0.065f, 0.05f, 1.44f, 8, Vector3.zero);
            w.SetMaterial("HornRest", new Color(0.86f, 0.80f, 0.66f));
            w.AddCylinder(new Vector3(-0.14f, 1.32f, 0.08f), 0.028f, 0.015f, 0.28f, 6, new Vector3(45f, -20f, 25f));
            w.AddCylinder(new Vector3(0.14f, 1.32f, 0.08f), 0.028f, 0.015f, 0.28f, 6, new Vector3(45f, 20f, -25f));
            w.SetMaterial("QuiverCup", new Color(0.46f, 0.26f, 0.14f));
            w.AddCylinder(new Vector3(0.24f, 0.32f, 0.14f), 0.09f, 0.11f, 0.42f, 10, Vector3.zero);
            // Display bow stave + arrows in quiver so stand silhouette reads immediately as Archery station
            w.SetMaterial("BowStaveWood", oakWood);
            w.AddSmoothCapsule(new Vector3(-0.22f, 1.38f, 0.14f), new Vector3(0.22f, 1.38f, 0.14f), 0.024f, 0.024f, 8, 2);
            w.AddSmoothCapsule(new Vector3(-0.22f, 1.38f, 0.14f), new Vector3(-0.44f, 1.24f, 0.06f), 0.024f, 0.014f, 8, 2);
            w.AddSmoothCapsule(new Vector3(0.22f, 1.38f, 0.14f), new Vector3(0.44f, 1.24f, 0.06f), 0.024f, 0.014f, 8, 2);
            w.SetMaterial("ArrowFletching", new Color(0.84f, 0.22f, 0.20f));
            for (int a = 0; a < 3; a++)
                w.AddSmoothCapsule(new Vector3(0.21f + a * 0.03f, 0.44f, 0.13f), new Vector3(0.24f + a * 0.03f, 0.72f, 0.15f), 0.010f, 0.016f, 6, 1);

            BuildAndBindBuildable("bow_stand", "Bow_Stand_Prefab", w, new Vector3(0f, 0.75f, 0f), new Vector3(0.85f, 1.5f, 0.75f), false, 0.05f,
                root => EnsureComponent<WeaponRackStandInteractable>(root).isBowStand = true);
        }

        // 16. Torch Post (Includes warm PointLight!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("PostTimber", darkWood);
            w.AddCylinder(new Vector3(0f, 1.05f, 0f), 0.12f, 0.09f, 2.10f, 8, Vector3.zero);
            w.SetMaterial("BrazierIron", ironCol);
            w.AddCylinder(new Vector3(0f, 2.12f, 0f), 0.16f, 0.24f, 0.22f, 8, Vector3.zero);
            w.SetMaterial("FlameCoals", new Color(1.0f, 0.48f, 0.10f), new Color(1.0f, 0.45f, 0.10f) * 2.0f);
            w.AddCrystalSpire(new Vector3(0f, 2.28f, 0f), 0.13f, 0.34f, 6, Vector3.zero);

            BuildAndBindBuildable("torch_post", "Torch_Post_Prefab", w, new Vector3(0f, 1.15f, 0f), new Vector3(0.55f, 2.3f, 0.55f), false, 0.05f,
                torch =>
                {
                    GameObject lightObj = new GameObject("Torch_Flame_Light");
                    lightObj.transform.SetParent(torch.transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 2.38f, 0f);
                    Light pl = lightObj.AddComponent<Light>();
                    pl.type = LightType.Point;
                    pl.color = new Color(1f, 0.65f, 0.28f);
                    pl.range = 14f;
                    pl.intensity = 1.6f;
                    pl.shadows = LightShadows.Soft;
                });
        }

        // 17. Alarm Trap (slope aligned + ringing BellPivot + AnimalTrapRuntime!)
        {
            var wBase = new ObjMeshWriter();
            wBase.SetMaterial("StakeWood", oakWood);
            wBase.AddCylinder(new Vector3(-0.82f, 0.30f, 0f), 0.05f, 0.02f, 0.62f, 6, Vector3.zero);
            wBase.AddCylinder(new Vector3(0.82f, 0.30f, 0f), 0.05f, 0.02f, 0.62f, 6, Vector3.zero);
            wBase.SetMaterial("BrassTripwire", new Color(0.88f, 0.70f, 0.24f));
            wBase.AddCylinder(new Vector3(0f, 0.40f, 0f), 0.012f, 0.012f, 1.64f, 6, new Vector3(0f, 0f, 90f));

            var wBell = new ObjMeshWriter();
            wBell.SetMaterial("BrassBell", new Color(0.90f, 0.72f, 0.22f));
            wBell.AddLathe(new Vector3(0f, -0.18f, 0f), new Vector2[] {
                new(0.11f,0f), new(0.08f,0.12f), new(0.03f,0.17f), new(0f,0.18f)
            }, 12, Vector3.zero);

            GameObject alarm = new GameObject("Alarm_Trap_Prefab");
            AttachObjVisual(wBase, StructObjDir, StructMatDir, "Alarm_Trap_Base", alarm.transform, "VisualModel");
            GameObject bellPivot = new GameObject("BellPivot");
            bellPivot.transform.SetParent(alarm.transform, false);
            bellPivot.transform.localPosition = new Vector3(0.76f, 0.54f, 0f);
            AttachObjVisual(wBell, StructObjDir, StructMatDir, "Alarm_Trap_Bell", bellPivot.transform, "VisualBell");

            BoxCollider bc = alarm.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.3f, 0f);
            bc.size = new Vector3(1.9f, 0.6f, 0.4f);
            bc.isTrigger = true;
            AnimalTrapRuntime atr = EnsureComponent<AnimalTrapRuntime>(alarm);
            atr.trapKind = TrapKind.AlarmTrap;
            atr.triggerRadius = 1.25f;
            atr.damageAmount = 0f;
            SaveAndBindBuildableGameObject(alarm, "alarm_trap", "Alarm_Trap_Prefab", true, 0.03f);
        }

        // 18. Bear Trap (slope aligned + articulated JawLPivot / JawRPivot + AnimalTrapRuntime!)
        {
            var wBase = new ObjMeshWriter();
            wBase.SetMaterial("TrapSteel", ironCol);
            wBase.AddCylinder(new Vector3(0f, 0.04f, 0f), 0.56f, 0.54f, 0.08f, 14, Vector3.zero);
            wBase.AddTransformedBox(new Vector3(0f, 0.045f, 0f), new Vector3(1.18f, 0.05f, 0.14f), Vector3.zero);
            wBase.SetMaterial("TriggerPan", new Color(0.62f, 0.24f, 0.16f));
            wBase.AddCylinder(new Vector3(0f, 0.095f, 0f), 0.20f, 0.19f, 0.04f, 12, Vector3.zero);

            var wJawL = new ObjMeshWriter();
            wJawL.SetMaterial("SerratedJaws", new Color(0.72f, 0.76f, 0.82f));
            wJawL.AddSmoothCapsule(new Vector3(0f, 0.01f, -0.34f), new Vector3(-0.28f, 0.02f, -0.22f), 0.028f, 0.028f, 8, 2);
            wJawL.AddSmoothCapsule(new Vector3(-0.28f, 0.02f, -0.22f), new Vector3(-0.28f, 0.02f, 0.22f), 0.028f, 0.028f, 8, 2);
            wJawL.AddSmoothCapsule(new Vector3(-0.28f, 0.02f, 0.22f), new Vector3(0f, 0.01f, 0.34f), 0.028f, 0.028f, 8, 2);
            for (int t = -2; t <= 2; t++)
                wJawL.AddCrystalSpire(new Vector3(-0.27f, 0.04f, t * 0.11f), 0.024f, 0.09f, 4, Vector3.zero);

            var wJawR = new ObjMeshWriter();
            wJawR.SetMaterial("SerratedJaws", new Color(0.72f, 0.76f, 0.82f));
            wJawR.AddSmoothCapsule(new Vector3(0f, 0.01f, -0.34f), new Vector3(0.28f, 0.02f, -0.22f), 0.028f, 0.028f, 8, 2);
            wJawR.AddSmoothCapsule(new Vector3(0.28f, 0.02f, -0.22f), new Vector3(0.28f, 0.02f, 0.22f), 0.028f, 0.028f, 8, 2);
            wJawR.AddSmoothCapsule(new Vector3(0.28f, 0.02f, 0.22f), new Vector3(0f, 0.01f, 0.34f), 0.028f, 0.028f, 8, 2);
            for (int t = -2; t <= 2; t++)
                wJawR.AddCrystalSpire(new Vector3(0.27f, 0.04f, t * 0.11f), 0.024f, 0.09f, 4, Vector3.zero);

            GameObject bearTrap = new GameObject("Bear_Trap_Prefab");
            AttachObjVisual(wBase, StructObjDir, StructMatDir, "Bear_Trap_Base", bearTrap.transform, "VisualModel");
            GameObject jl = new GameObject("JawLPivot");
            jl.transform.SetParent(bearTrap.transform, false);
            jl.transform.localPosition = new Vector3(-0.18f, 0.09f, 0f);
            AttachObjVisual(wJawL, StructObjDir, StructMatDir, "Bear_Trap_JawL", jl.transform, "VisualJawL");

            GameObject jr = new GameObject("JawRPivot");
            jr.transform.SetParent(bearTrap.transform, false);
            jr.transform.localPosition = new Vector3(0.18f, 0.09f, 0f);
            AttachObjVisual(wJawR, StructObjDir, StructMatDir, "Bear_Trap_JawR", jr.transform, "VisualJawR");

            BoxCollider bc = bearTrap.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.18f, 0f);
            bc.size = new Vector3(1.35f, 0.36f, 1.35f);
            bc.isTrigger = true;
            AnimalTrapRuntime atr = EnsureComponent<AnimalTrapRuntime>(bearTrap);
            atr.trapKind = TrapKind.BearTrap;
            atr.triggerRadius = 1.15f;
            atr.damageAmount = 65f;
            atr.lureRadius = 12f;
            SaveAndBindBuildableGameObject(bearTrap, "bear_trap", "Bear_Trap_Prefab", true, 0.03f);
        }

        // 19. Pit Trap (slope aligned + dark recessed interior + breakaway PitCamoCanopy + AnimalTrapRuntime!)
        {
            var wBase = new ObjMeshWriter();
            wBase.SetMaterial("PitFrame", darkWood);
            wBase.AddTransformedBox(new Vector3(0f, 0.08f, 0.85f), new Vector3(1.84f, 0.16f, 0.16f), Vector3.zero);
            wBase.AddTransformedBox(new Vector3(0f, 0.08f, -0.85f), new Vector3(1.84f, 0.16f, 0.16f), Vector3.zero);
            wBase.AddTransformedBox(new Vector3(0.85f, 0.08f, 0f), new Vector3(0.16f, 0.16f, 1.84f), Vector3.zero);
            wBase.AddTransformedBox(new Vector3(-0.85f, 0.08f, 0f), new Vector3(0.16f, 0.16f, 1.84f), Vector3.zero);
            wBase.SetMaterial("PitDarkAbyss", new Color(0.05f, 0.04f, 0.03f));
            wBase.AddTransformedBox(new Vector3(0f, 0.025f, 0f), new Vector3(1.56f, 0.04f, 1.56f), Vector3.zero);
            wBase.SetMaterial("PitStakes", new Color(0.45f, 0.32f, 0.18f));
            for (int px = -1; px <= 1; px++)
                for (int pz = -1; pz <= 1; pz++)
                    wBase.AddCrystalSpire(new Vector3(px * 0.42f, 0.03f, pz * 0.42f), 0.03f, 0.14f, 4, Vector3.zero);

            var wCamo = new ObjMeshWriter();
            wCamo.SetMaterial("CamoSticks", new Color(0.56f, 0.44f, 0.24f));
            for (int i = -3; i <= 3; i++)
            {
                wCamo.AddCylinder(new Vector3(i * 0.22f, 0.11f, 0f), 0.018f, 0.018f, 1.64f, 5, new Vector3(90f, 0f, 0f));
                wCamo.AddCylinder(new Vector3(0f, 0.13f, i * 0.22f), 0.018f, 0.018f, 1.64f, 5, new Vector3(0f, 0f, 90f));
            }
            wCamo.SetMaterial("CamoLeaves", new Color(0.38f, 0.44f, 0.18f));
            for (int l = 0; l < 6; l++)
                wCamo.AddOrganicLump(new Vector3((l % 3 - 1) * 0.45f, 0.145f, (l / 3 == 0 ? -0.32f : 0.32f)), new Vector3(0.28f, 0.035f, 0.22f), 70 + l, 0.22f);

            GameObject pitTrap = new GameObject("Pit_Trap_Prefab");
            AttachObjVisual(wBase, StructObjDir, StructMatDir, "Pit_Trap_Base", pitTrap.transform, "VisualModel");
            AttachObjVisual(wCamo, StructObjDir, StructMatDir, "Pit_Trap_Camo", pitTrap.transform, "PitCamoCanopy");

            BoxCollider bc = pitTrap.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.10f, 0f);
            bc.size = new Vector3(1.8f, 0.25f, 1.8f);
            bc.isTrigger = true;
            AnimalTrapRuntime atr = EnsureComponent<AnimalTrapRuntime>(pitTrap);
            atr.trapKind = TrapKind.PitTrap;
            atr.triggerRadius = 1.25f;
            atr.damageAmount = 55f;
            atr.lureRadius = 12f;
            SaveAndBindBuildableGameObject(pitTrap, "pit_trap", "Pit_Trap_Prefab", true, 0.03f);
        }

        // 20. Snare Trap (slope aligned + articulated SaplingPivot whip pole + open noose + AnimalTrapRuntime!)
        {
            var wBase = new ObjMeshWriter();
            wBase.SetMaterial("AnchorStone", new Color(0.44f, 0.44f, 0.46f));
            wBase.AddOrganicLump(new Vector3(-0.46f, 0.12f, 0.06f), new Vector3(0.24f, 0.15f, 0.22f), 41, 0.26f);
            wBase.SetMaterial("TriggerPeg", darkWood);
            wBase.AddSmoothCapsule(new Vector3(0.18f, 0.0f, 0f), new Vector3(0.18f, 0.26f, 0f), 0.025f, 0.015f, 6, 1);

            var wSapling = new ObjMeshWriter();
            wSapling.SetMaterial("BentSapling", new Color(0.42f, 0.34f, 0.18f));
            wSapling.AddSmoothCapsule(Vector3.zero, new Vector3(0.22f, 0.72f, 0f), 0.042f, 0.028f, 8, 2);
            wSapling.AddSmoothCapsule(new Vector3(0.22f, 0.72f, 0f), new Vector3(0.68f, 0.92f, 0f), 0.028f, 0.018f, 8, 2);
            wSapling.SetMaterial("NooseRope", ropeCol);
            wSapling.AddSmoothCapsule(new Vector3(0.66f, 0.91f, 0f), new Vector3(0.66f, 0.04f, 0f), 0.012f, 0.012f, 6, 1);
            wSapling.AddTorus(new Vector3(0.66f, 0.03f, 0f), 0.30f, 0.015f, 14, 5, Vector3.zero);

            GameObject snareTrap = new GameObject("Snare_Trap_Prefab");
            AttachObjVisual(wBase, StructObjDir, StructMatDir, "Snare_Trap_Base", snareTrap.transform, "VisualModel");
            GameObject sapPivot = new GameObject("SaplingPivot");
            sapPivot.transform.SetParent(snareTrap.transform, false);
            sapPivot.transform.localPosition = new Vector3(-0.46f, 0.04f, 0f);
            AttachObjVisual(wSapling, StructObjDir, StructMatDir, "Snare_Trap_Sapling", sapPivot.transform, "VisualSapling");

            BoxCollider bc = snareTrap.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.25f, 0f);
            bc.size = new Vector3(1.35f, 0.55f, 1.35f);
            bc.isTrigger = true;
            AnimalTrapRuntime atr = EnsureComponent<AnimalTrapRuntime>(snareTrap);
            atr.trapKind = TrapKind.SnareTrap;
            atr.triggerRadius = 1.25f;
            atr.damageAmount = 40f;
            atr.lureRadius = 15f;
            SaveAndBindBuildableGameObject(snareTrap, "snare_trap", "Snare_Trap_Prefab", true, 0.03f);
        }

        // 21. Spike Trap (slope aligned + AnimalTrapRuntime!)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("SpikeSleeper", darkWood);
            w.AddTransformedBox(new Vector3(0f, 0.08f, 0.74f), new Vector3(1.75f, 0.14f, 0.16f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.08f, -0.74f), new Vector3(1.75f, 0.14f, 0.16f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.08f, 0f), new Vector3(1.75f, 0.12f, 0.20f), Vector3.zero);
            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    w.SetMaterial("StakeShaft", oakWood);
                    w.AddCylinder(new Vector3(x * 0.48f, 0.36f, z * 0.48f), 0.06f, 0.025f, 0.62f, 6, new Vector3(z * 14f, 0f, -x * 12f));
                    w.SetMaterial("IronTip", new Color(0.68f, 0.70f, 0.75f));
                    w.AddCrystalSpire(new Vector3(x * 0.48f, 0.66f, z * 0.48f), 0.035f, 0.16f, 5, Vector3.zero);
                }
            }
            BuildAndBindBuildable("spike_trap", "Spike_Trap_Prefab", w, new Vector3(0f, 0.30f, 0f), new Vector3(1.8f, 0.65f, 1.8f), true, 0.03f,
                root =>
                {
                    BoxCollider bc = root.GetComponent<BoxCollider>();
                    if (bc != null) bc.isTrigger = true;
                    AnimalTrapRuntime atr = EnsureComponent<AnimalTrapRuntime>(root);
                    atr.trapKind = TrapKind.SpikeTrap;
                    atr.triggerRadius = 1.25f;
                    atr.damageAmount = 60f;
                });
        }

        // 22. Wooden Floor (Completes cabin floor/shelter building!)
        {
            EnsureBuildableDataAsset("wooden_floor", "Wooden Floor", BuildableCategory.Buildings,
                "A flat timber plank floor platform for building cabins and elevated camps.",
                new[] { ("wood", 4), ("stick", 2) });
            var w = new ObjMeshWriter();
            w.SetMaterial("FloorBeams", darkWood);
            w.AddTransformedBox(new Vector3(0f, 0.06f, -1.05f), new Vector3(2.60f, 0.12f, 0.18f), Vector3.zero);
            w.AddTransformedBox(new Vector3(0f, 0.06f, 1.05f), new Vector3(2.60f, 0.12f, 0.18f), Vector3.zero);
            w.SetMaterial("FloorPlanks", oakWood);
            for (int i = -3; i <= 3; i++)
                w.AddTransformedBox(new Vector3(0f, 0.15f, i * 0.36f), new Vector3(2.64f, 0.08f, 0.33f), Vector3.zero);
            BuildAndBindBuildable("wooden_floor", "Wooden_Floor_Prefab", w, new Vector3(0f, 0.10f, 0f), new Vector3(2.65f, 0.20f, 2.65f), false, 0.02f);
        }

        // 23. Wooden Roof (Pitched timber shelter roof!)
        {
            EnsureBuildableDataAsset("wooden_roof", "Wooden Roof", BuildableCategory.Buildings,
                "A pitched timber gable roof with sturdy rafters to shelter against rain and night chills.",
                new[] { ("wood", 6), ("stick", 4) });
            var w = new ObjMeshWriter();
            w.SetMaterial("RoofRafters", darkWood);
            w.AddTransformedBox(new Vector3(0f, 2.40f, 0f), new Vector3(0.22f, 0.24f, 2.84f), Vector3.zero);
            w.AddTransformedBox(new Vector3(-1.32f, 1.82f, 0f), new Vector3(0.16f, 0.16f, 2.76f), Vector3.zero);
            w.AddTransformedBox(new Vector3(1.32f, 1.82f, 0f), new Vector3(0.16f, 0.16f, 2.76f), Vector3.zero);
            w.SetMaterial("RoofShingles", oakWood);
            w.AddTransformedBox(new Vector3(-0.74f, 2.12f, 0f), new Vector3(1.66f, 0.12f, 2.86f), new Vector3(0f, 0f, 23f));
            w.AddTransformedBox(new Vector3(0.74f, 2.12f, 0f), new Vector3(1.66f, 0.12f, 2.86f), new Vector3(0f, 0f, -23f));
            BuildAndBindBuildable("wooden_roof", "Wooden_Roof_Prefab", w, new Vector3(0f, 2.10f, 0f), new Vector3(2.85f, 0.72f, 2.85f), false, 0.02f);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // E.2 : WORLD STORYTELLING, BIOME NODES, CAVES & ESCAPE SHIP SLOOP
    // ═══════════════════════════════════════════════════════════════════════════

    private static void BuildStorytellingWorldProps()
    {
        // 1. Death Loot Bag (Leather expedition satchel + buckled flap + brass studs + bone charm)
        var w = new ObjMeshWriter();
        w.SetMaterial("SatchelLeather", new Color(0.46f, 0.26f, 0.14f));
        w.AddOrganicLump(new Vector3(0f, 0.20f, 0f), new Vector3(0.32f, 0.22f, 0.24f), 81, 0.12f);
        w.AddTransformedBox(new Vector3(0f, 0.28f, 0.12f), new Vector3(0.46f, 0.22f, 0.14f), new Vector3(-22f, 0f, 0f)); // Flap
        w.SetMaterial("BedrollCloth", new Color(0.64f, 0.60f, 0.50f));
        w.AddCylinder(new Vector3(0f, 0.44f, -0.06f), 0.10f, 0.10f, 0.52f, 10, new Vector3(0f, 0f, 90f));
        w.SetMaterial("BrassClasp", new Color(0.90f, 0.72f, 0.25f));
        w.AddTransformedBox(new Vector3(-0.14f, 0.20f, 0.22f), new Vector3(0.06f, 0.08f, 0.03f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0.14f, 0.20f, 0.22f), new Vector3(0.06f, 0.08f, 0.03f), Vector3.zero);
        w.SetMaterial("BoneCharm", new Color(0.94f, 0.91f, 0.84f));
        w.AddOrganicLump(new Vector3(0.28f, 0.22f, 0.16f), new Vector3(0.06f, 0.07f, 0.05f), 82, 0.15f);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "DeathLootBag_Prefab", withCollider: false);

        // 2. Bridge Repair Note Signpost (Timber post + angled notice plank + parchment scroll)
        w = new ObjMeshWriter();
        w.SetMaterial("SignPostWood", new Color(0.42f, 0.27f, 0.15f));
        w.AddCylinder(new Vector3(0f, 0.48f, 0f), 0.06f, 0.05f, 0.96f, 7, Vector3.zero);
        w.AddTransformedBox(new Vector3(0f, 0.88f, 0.04f), new Vector3(0.64f, 0.42f, 0.07f), new Vector3(-18f, 0f, 0f));
        w.SetMaterial("Parchment", new Color(0.92f, 0.85f, 0.66f));
        w.AddTransformedBox(new Vector3(0f, 0.89f, 0.085f), new Vector3(0.46f, 0.30f, 0.02f), new Vector3(-18f, 0f, 3f));
        w.SetMaterial("RedWaxSeal", new Color(0.80f, 0.18f, 0.16f));
        w.AddCylinder(new Vector3(0.14f, 0.80f, 0.10f), 0.04f, 0.04f, 0.02f, 8, new Vector3(72f, 0f, 0f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "BridgeRepairNote_Prefab", withCollider: false);

        // 3. Dead Sailor Corpse & Driftwood Crate (Starting-beach landmark)
        w = new ObjMeshWriter();
        w.SetMaterial("WeatheredCoat", new Color(0.20f, 0.28f, 0.36f));
        w.AddCylinder(new Vector3(0f, 0.22f, 0f), 0.24f, 0.22f, 0.68f, 10, new Vector3(78f, 0f, 0f));
        w.AddCylinder(new Vector3(-0.24f, 0.26f, 0.14f), 0.07f, 0.06f, 0.48f, 7, new Vector3(68f, 28f, 0f));
        w.AddCylinder(new Vector3(0.24f, 0.22f, 0.16f), 0.07f, 0.06f, 0.48f, 7, new Vector3(84f, -24f, 0f));
        w.SetMaterial("SailorBoots", new Color(0.18f, 0.13f, 0.10f));
        w.AddCylinder(new Vector3(-0.12f, 0.12f, -0.46f), 0.08f, 0.07f, 0.42f, 8, new Vector3(85f, 8f, 0f));
        w.AddCylinder(new Vector3(0.12f, 0.12f, -0.46f), 0.08f, 0.07f, 0.42f, 8, new Vector3(85f, -8f, 0f));
        w.SetMaterial("CaptainHat", new Color(0.16f, 0.15f, 0.18f));
        w.AddCylinder(new Vector3(0.04f, 0.32f, 0.42f), 0.24f, 0.14f, 0.14f, 8, new Vector3(25f, 15f, 0f));
        w.SetMaterial("DriftwoodCrate", new Color(0.46f, 0.32f, 0.18f));
        w.AddTransformedBox(new Vector3(-0.55f, 0.22f, 0.25f), new Vector3(0.48f, 0.42f, 0.48f), new Vector3(0f, 24f, -8f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "DeadSailor_Prefab", withCollider: false);
    }

    private static void BuildBiomeNodePrefabs()
    {
        // 1. Palm Tree (Curved segmented trunk, crown + 6 arching fronds + coconuts)
        var w = new ObjMeshWriter();
        w.SetMaterial("PalmTrunk", new Color(0.48f, 0.33f, 0.19f));
        w.AddCylinder(new Vector3(0f, 0.9f, 0f), 0.26f, 0.22f, 1.85f, 8, new Vector3(8f, 0f, 0f));
        w.AddCylinder(new Vector3(0f, 2.5f, 0.26f), 0.21f, 0.17f, 1.75f, 8, new Vector3(14f, 0f, 0f));
        w.AddCylinder(new Vector3(0f, 4.0f, 0.56f), 0.16f, 0.12f, 1.50f, 8, new Vector3(6f, 0f, 0f));
        w.SetMaterial("Coconut", new Color(0.34f, 0.20f, 0.10f));
        for (int c = 0; c < 3; c++)
        {
            float a = c * 120f * Mathf.Deg2Rad;
            w.AddOrganicLump(new Vector3(Mathf.Cos(a) * 0.22f, 4.45f, 0.62f + Mathf.Sin(a) * 0.22f), new Vector3(0.14f, 0.16f, 0.14f), 200 + c, 0.10f);
        }
        w.SetMaterial("PalmFrond", new Color(0.24f, 0.58f, 0.22f));
        for (int f = 0; f < 6; f++)
        {
            float a = f * 60f;
            float r = a * Mathf.Deg2Rad;
            w.AddTransformedBox(new Vector3(Mathf.Cos(r) * 1.15f, 4.72f, 0.62f + Mathf.Sin(r) * 1.15f),
                new Vector3(0.55f, 0.08f, 2.20f), new Vector3(18f, -a + 90f, 0f));
        }
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_PalmTree_3D", withCollider: false);

        // 2. Saguaro Cactus (Fluted column + curved L/R arms + red cactus fruits)
        w = new ObjMeshWriter();
        w.SetMaterial("CactusSkin", new Color(0.22f, 0.56f, 0.24f));
        w.AddCylinder(new Vector3(0f, 1.15f, 0f), 0.24f, 0.22f, 2.30f, 10, Vector3.zero);
        w.AddCylinder(new Vector3(-0.34f, 1.18f, 0f), 0.13f, 0.13f, 0.48f, 8, new Vector3(0f, 0f, 90f));
        w.AddCylinder(new Vector3(-0.52f, 1.56f, 0f), 0.13f, 0.11f, 0.78f, 8, Vector3.zero);
        w.AddCylinder(new Vector3(0.32f, 0.96f, 0f), 0.12f, 0.12f, 0.44f, 8, new Vector3(0f, 0f, 90f));
        w.AddCylinder(new Vector3(0.48f, 1.30f, 0f), 0.12f, 0.10f, 0.70f, 8, Vector3.zero);
        w.SetMaterial("CactusFruit", new Color(0.92f, 0.22f, 0.34f));
        w.AddOrganicLump(new Vector3(0f, 2.35f, 0f), new Vector3(0.11f, 0.13f, 0.11f), 210, 0.12f);
        w.AddOrganicLump(new Vector3(-0.52f, 1.98f, 0f), new Vector3(0.09f, 0.11f, 0.09f), 211, 0.12f);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_Cactus_3D", withCollider: false);

        // 3. Sun-Quartz Sandstone Deposit
        w = new ObjMeshWriter();
        w.SetMaterial("DesertSandstone", new Color(0.76f, 0.50f, 0.28f));
        w.AddOrganicLump(new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 0.65f, 0.85f), 220, 0.30f);
        w.SetMaterial("SunQuartzGlow", new Color(0.98f, 0.68f, 0.18f), new Color(0.96f, 0.58f, 0.10f) * 1.1f);
        w.AddCrystalSpire(new Vector3(0.15f, 0.92f, 0.08f), 0.22f, 1.15f, 6, new Vector3(12f, 15f, -8f));
        w.AddCrystalSpire(new Vector3(-0.22f, 0.82f, -0.10f), 0.17f, 0.82f, 6, new Vector3(-16f, 40f, 14f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_SunQuartzRock_3D", withCollider: false);

        // 4. Frost Pine (Trunk + 4 tiered pine boughs + snow caps)
        w = new ObjMeshWriter();
        w.SetMaterial("PineTrunk", new Color(0.32f, 0.21f, 0.14f));
        w.AddCylinder(new Vector3(0f, 1.6f, 0f), 0.26f, 0.14f, 3.20f, 8, Vector3.zero);
        for (int t = 0; t < 4; t++)
        {
            float y = 1.65f + t * 0.82f;
            float rad = 1.48f - t * 0.30f;
            w.SetMaterial("FrostNeedle", new Color(0.15f, 0.35f, 0.27f));
            w.AddCrystalSpire(new Vector3(0f, y, 0f), rad, 1.05f, 8, Vector3.zero);
            w.SetMaterial("SnowCap", new Color(0.94f, 0.97f, 1.0f));
            w.AddCrystalSpire(new Vector3(0f, y + 0.18f, 0f), rad * 0.86f, 0.84f, 8, Vector3.zero);
        }
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_FrostPine_3D", withCollider: false);

        // 5. Glacial Ice Spire
        w = new ObjMeshWriter();
        w.SetMaterial("GlacierBase", new Color(0.56f, 0.84f, 0.96f), new Color(0.20f, 0.56f, 0.80f) * 0.6f);
        w.AddCrystalSpire(new Vector3(0f, 0.1f, 0f), 0.72f, 2.15f, 6, new Vector3(4f, 10f, -6f));
        w.SetMaterial("GlacierShard", new Color(0.76f, 0.94f, 1.0f), new Color(0.32f, 0.68f, 0.92f) * 0.7f);
        w.AddCrystalSpire(new Vector3(0.45f, 0.05f, 0.24f), 0.42f, 1.45f, 6, new Vector3(-14f, 32f, 18f));
        w.AddCrystalSpire(new Vector3(-0.42f, 0.05f, -0.18f), 0.38f, 1.25f, 6, new Vector3(15f, -20f, -15f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_GlacialIce_3D", withCollider: false);

        // 6. Frost-Iron Vein
        w = new ObjMeshWriter();
        w.SetMaterial("BasaltBoulder", new Color(0.38f, 0.44f, 0.52f));
        w.AddOrganicLump(new Vector3(0f, 0.55f, 0f), new Vector3(0.92f, 0.64f, 0.88f), 230, 0.32f);
        w.SetMaterial("FrostIronCrystal", new Color(0.32f, 0.72f, 0.96f), new Color(0.18f, 0.55f, 0.88f) * 1.1f);
        w.AddCrystalSpire(new Vector3(-0.18f, 0.88f, 0.12f), 0.20f, 0.78f, 6, new Vector3(-12f, 0f, -18f));
        w.AddCrystalSpire(new Vector3(0.24f, 0.78f, -0.14f), 0.16f, 0.62f, 6, new Vector3(16f, 35f, 14f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Biome_FrostIronVein_3D", withCollider: false);
    }

    private static void BuildCaveArchitectureAndOres()
    {
        // 1. Cave Archway Portal
        var w = new ObjMeshWriter();
        w.SetMaterial("CaveStone", new Color(0.26f, 0.27f, 0.30f));
        w.AddOrganicLump(new Vector3(-2.6f, 1.4f, 0f), new Vector3(1.1f, 1.6f, 1.2f), 301, 0.24f);
        w.AddOrganicLump(new Vector3(2.6f, 1.4f, 0f), new Vector3(1.1f, 1.6f, 1.2f), 302, 0.24f);
        w.AddOrganicLump(new Vector3(0f, 4.0f, 0f), new Vector3(3.4f, 1.1f, 1.3f), 303, 0.26f);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Cave_Archway_3D", withCollider: false);

        // 2. Cave Stalactite
        w = new ObjMeshWriter();
        w.SetMaterial("StalactiteRock", new Color(0.30f, 0.31f, 0.34f));
        w.AddCrystalSpire(new Vector3(0f, 0f, 0f), 0.34f, 1.50f, 7, new Vector3(180f, 0f, 0f));
        w.AddCrystalSpire(new Vector3(0.22f, 0.12f, 0.14f), 0.20f, 0.95f, 6, new Vector3(175f, 20f, 8f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Cave_Stalactite_3D", withCollider: false);

        // 3. Cave Crystal Cluster
        w = new ObjMeshWriter();
        w.SetMaterial("CaveCrystal", new Color(0.36f, 0.86f, 1.0f), new Color(0.26f, 0.72f, 0.96f) * 1.4f);
        w.AddCrystalSpire(Vector3.zero, 0.18f, 0.95f, 6, new Vector3(8f, 0f, -6f));
        w.AddCrystalSpire(new Vector3(0.22f, 0f, 0.12f), 0.14f, 0.68f, 6, new Vector3(-16f, 35f, 18f));
        w.AddCrystalSpire(new Vector3(-0.18f, 0f, -0.10f), 0.12f, 0.55f, 6, new Vector3(14f, -25f, -20f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Cave_CrystalCluster_3D", withCollider: false);

        // 4. Cave Rune Pillar
        w = new ObjMeshWriter();
        w.SetMaterial("RunePlinth", new Color(0.25f, 0.31f, 0.38f));
        w.AddCylinder(new Vector3(0f, 0.18f, 0f), 0.62f, 0.52f, 0.36f, 8, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 1.02f, 0f), 0.38f, 0.30f, 1.38f, 8, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 1.74f, 0f), 0.44f, 0.36f, 0.16f, 8, Vector3.zero);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Cave_RunePillar_3D", withCollider: false);

        // 5-8. Cave Ore Veins (Coal, Iron, Sulfur, RareCrystal)
        BuildCaveOre("Cave_OreCoal_3D", new Color(0.11f, 0.11f, 0.13f), Color.black, 310);
        BuildCaveOre("Cave_OreIron_3D", new Color(0.58f, 0.49f, 0.44f), Color.black, 320);
        BuildCaveOre("Cave_OreSulfur_3D", new Color(0.95f, 0.82f, 0.16f), new Color(0.60f, 0.48f, 0.05f), 330);
        BuildCaveOre("Cave_OreCrystal_3D", new Color(0.32f, 0.85f, 1.0f), new Color(0.24f, 0.72f, 0.96f) * 1.3f, 340);
    }

    private static void BuildCaveOre(string name, Color oreCol, Color emission, int seed)
    {
        var w = new ObjMeshWriter();
        w.SetMaterial("OreMatrixRock", new Color(0.28f, 0.28f, 0.31f));
        w.AddOrganicLump(new Vector3(0f, 0.46f, 0f), new Vector3(0.76f, 0.56f, 0.72f), seed, 0.30f);
        w.SetMaterial("OreMineral", oreCol, emission == Color.black ? null : (Color?)emission);
        w.AddCrystalSpire(new Vector3(0f, 0.76f, 0f), 0.20f, 0.56f, 6, new Vector3(12f, 20f, -10f));
        w.AddCrystalSpire(new Vector3(-0.24f, 0.62f, 0.18f), 0.15f, 0.44f, 5, new Vector3(-22f, 0f, -24f));
        w.AddCrystalSpire(new Vector3(0.22f, 0.66f, -0.14f), 0.16f, 0.48f, 5, new Vector3(18f, 40f, 22f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, name, withCollider: false);
    }

    private static void BuildEscapeShipStages()
    {
        Color darkHull = new Color(0.32f, 0.20f, 0.12f);
        Color deckPlank = new Color(0.48f, 0.32f, 0.18f);
        Color canvasSail = new Color(0.95f, 0.93f, 0.87f);

        // 0. Ship Wreck Site (Broken sloop hull + snapped mast + torn sail)
        var w = new ObjMeshWriter();
        w.SetMaterial("WreckTimber", darkHull);
        w.AddTransformedBox(new Vector3(0f, 0.55f, 0f), new Vector3(3.10f, 1.05f, 7.60f), new Vector3(0f, 18f, -11f));
        w.AddCylinder(new Vector3(0.35f, 2.10f, 0.50f), 0.18f, 0.12f, 3.80f, 8, new Vector3(18f, 0f, -22f));
        w.SetMaterial("TornCanvas", new Color(0.82f, 0.80f, 0.74f));
        w.AddTransformedBox(new Vector3(0.85f, 2.70f, 0.50f), new Vector3(1.80f, 1.50f, 0.08f), new Vector3(18f, 12f, -22f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Ship_WreckHull_3D", withCollider: false);

        // 1. Stage 1 Hull Repair (Curved sloop hull, keel, bowsprit, cabin & rail ribs)
        w = new ObjMeshWriter();
        w.SetMaterial("SloopHullDark", darkHull);
        w.AddTransformedBox(new Vector3(0f, 0.85f, 0f), new Vector3(3.30f, 0.95f, 7.20f), Vector3.zero);
        w.AddCylinder(new Vector3(0f, 0.88f, 4.40f), 1.60f, 0.14f, 2.40f, 6, new Vector3(90f, 0f, 0f)); // Pointed bow
        w.AddCylinder(new Vector3(0f, 1.75f, 5.20f), 0.12f, 0.05f, 3.20f, 8, new Vector3(72f, 0f, 0f)); // Bowsprit
        w.SetMaterial("SloopDeck", deckPlank);
        w.AddTransformedBox(new Vector3(0f, 1.42f, 0f), new Vector3(3.40f, 0.22f, 8.20f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0f, 2.16f, -2.55f), new Vector3(2.90f, 1.32f, 2.30f), Vector3.zero); // Stern cabin
        w.SetMaterial("GunwaleRail", new Color(0.62f, 0.44f, 0.22f));
        w.AddTransformedBox(new Vector3(-1.68f, 1.78f, 0f), new Vector3(0.16f, 0.52f, 7.80f), Vector3.zero);
        w.AddTransformedBox(new Vector3(1.68f, 1.78f, 0f), new Vector3(0.16f, 0.52f, 7.80f), Vector3.zero);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Ship_Stage1_Hull_3D", withCollider: false);

        // 2. Stage 2 Mast & Rigging (Main mast, fore mast, cross-yards & crow's nest)
        w = new ObjMeshWriter();
        w.SetMaterial("MastTimber", darkHull);
        w.AddCylinder(new Vector3(0f, 4.85f, 0.40f), 0.20f, 0.12f, 6.90f, 10, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 4.10f, 2.75f), 0.15f, 0.09f, 5.10f, 8, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 6.10f, 0.40f), 0.11f, 0.08f, 4.60f, 8, new Vector3(0f, 0f, 90f)); // Main yard
        w.AddCylinder(new Vector3(0f, 4.95f, 2.75f), 0.09f, 0.07f, 3.20f, 8, new Vector3(0f, 0f, 90f)); // Fore yard
        w.AddCylinder(new Vector3(0f, 7.15f, 0.40f), 0.52f, 0.44f, 0.42f, 10, Vector3.zero); // Crow's nest
        w.SetMaterial("RiggingShroud", new Color(0.72f, 0.62f, 0.44f));
        w.AddCylinder(new Vector3(-0.85f, 4.10f, 0.40f), 0.02f, 0.02f, 5.20f, 5, new Vector3(0f, 0f, -17f));
        w.AddCylinder(new Vector3(0.85f, 4.10f, 0.40f), 0.02f, 0.02f, 5.20f, 5, new Vector3(0f, 0f, 17f));
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Ship_Stage2_Masts_3D", withCollider: false);

        // 3. Stage 3 Sails & Core Reactor Beacon (Billowing canvas sails + 3 glowing Engine Core pedestals)
        w = new ObjMeshWriter();
        w.SetMaterial("SailCanvas", canvasSail);
        w.AddTransformedBox(new Vector3(0f, 4.70f, 0.72f), new Vector3(4.10f, 2.85f, 0.14f), new Vector3(-12f, 0f, 0f));
        w.AddTransformedBox(new Vector3(0f, 3.70f, 2.98f), new Vector3(2.85f, 2.15f, 0.12f), new Vector3(-14f, 0f, 0f));
        w.SetMaterial("CoreGold", new Color(0.95f, 0.72f, 0.20f), new Color(0.95f, 0.68f, 0.16f) * 1.4f);
        w.AddCrystalSpire(new Vector3(-0.75f, 2.30f, -1.10f), 0.22f, 0.68f, 6, Vector3.zero);
        w.SetMaterial("CoreHeartwood", new Color(0.88f, 0.42f, 0.14f), new Color(0.86f, 0.36f, 0.12f) * 1.4f);
        w.AddCrystalSpire(new Vector3(0f, 2.40f, -1.10f), 0.24f, 0.76f, 6, Vector3.zero);
        w.SetMaterial("CoreCryo", new Color(0.28f, 0.88f, 1.0f), new Color(0.22f, 0.82f, 1.0f) * 1.6f);
        w.AddCrystalSpire(new Vector3(0.75f, 2.30f, -1.10f), 0.22f, 0.68f, 6, Vector3.zero);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Ship_Stage3_SailsCores_3D", withCollider: false);
    }

    private static void BuildBridgeComponents()
    {
        Color deckOak = new Color(0.56f, 0.37f, 0.20f);
        Color darkBeam = new Color(0.35f, 0.22f, 0.12f);
        Color ironCol = new Color(0.24f, 0.26f, 0.30f);
        Color ropeCol = new Color(0.76f, 0.64f, 0.42f);

        // 1. Bridge_DeckSegment_3D (Heavy twin longitudinal stringers + 5 beveled weathered planks + iron bolts)
        var w = new ObjMeshWriter();
        w.SetMaterial("StringerBeam", darkBeam);
        w.AddTransformedBox(new Vector3(-1.42f, -0.10f, 0f), new Vector3(0.24f, 0.24f, 3.08f), Vector3.zero);
        w.AddTransformedBox(new Vector3(1.42f, -0.10f, 0f), new Vector3(0.24f, 0.24f, 3.08f), Vector3.zero);
        w.AddTransformedBox(new Vector3(0f, -0.12f, 0f), new Vector3(0.20f, 0.20f, 3.06f), Vector3.zero);
        w.SetMaterial("CurbTimber", darkBeam);
        w.AddTransformedBox(new Vector3(-1.72f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 3.06f), Vector3.zero);
        w.AddTransformedBox(new Vector3(1.72f, 0.14f, 0f), new Vector3(0.14f, 0.14f, 3.06f), Vector3.zero);
        w.SetMaterial("DeckPlanks", deckOak);
        for (int p = -2; p <= 2; p++)
        {
            float zOff = p * 0.60f;
            float yawJitter = (p % 2 == 0 ? 0.6f : -0.5f);
            w.AddTransformedBox(new Vector3(0f, 0.05f, zOff), new Vector3(3.56f, 0.11f, 0.54f), new Vector3(0f, yawJitter, 0f));
        }
        w.SetMaterial("IronRivets", ironCol);
        for (int p = -2; p <= 2; p++)
        {
            float zOff = p * 0.60f;
            w.AddCylinder(new Vector3(-1.42f, 0.11f, zOff), 0.032f, 0.032f, 0.04f, 8, Vector3.zero);
            w.AddCylinder(new Vector3(1.42f, 0.11f, zOff), 0.032f, 0.032f, 0.04f, 8, Vector3.zero);
        }
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Bridge_DeckSegment_3D", withCollider: false);

        // 2. Bridge_PostAndBrace_3D (Chamfered balustrade post with pyramidal finial + rope collar)
        w = new ObjMeshWriter();
        w.SetMaterial("PostTimber", darkBeam);
        w.AddCylinder(new Vector3(0f, 0.56f, 0f), 0.11f, 0.095f, 1.12f, 8, Vector3.zero);
        w.AddCrystalSpire(new Vector3(0f, 1.12f, 0f), 0.11f, 0.14f, 6, Vector3.zero);
        w.SetMaterial("RopeWrap", ropeCol);
        w.AddTorus(new Vector3(0f, 0.98f, 0f), 0.105f, 0.025f, 14, 8, Vector3.zero);
        w.SetMaterial("IronStrap", ironCol);
        w.AddTorus(new Vector3(0f, 0.16f, 0f), 0.112f, 0.020f, 14, 8, Vector3.zero);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Bridge_PostAndBrace_3D", withCollider: false);

        // 3. Bridge_Lantern_3D (Hanging wrought-iron bracket + hooded warm amber lantern core)
        w = new ObjMeshWriter();
        w.SetMaterial("WroughtIron", ironCol);
        w.AddCylinder(new Vector3(0f, 0.36f, 0f), 0.035f, 0.035f, 0.68f, 10, Vector3.zero);
        w.AddCylinder(new Vector3(0f, 0.66f, 0f), 0.18f, 0.04f, 0.14f, 8, Vector3.zero); // Roof hood
        w.AddCylinder(new Vector3(0f, 0.24f, 0f), 0.14f, 0.16f, 0.05f, 8, Vector3.zero); // Base tray
        for (int c = 0; c < 4; c++)
        {
            float a = (c * 90f + 45f) * Mathf.Deg2Rad;
            w.AddCylinder(new Vector3(Mathf.Cos(a) * 0.13f, 0.44f, Mathf.Sin(a) * 0.13f), 0.015f, 0.015f, 0.36f, 6, Vector3.zero);
        }
        w.SetMaterial("AmberFlameGlass", new Color(1.0f, 0.82f, 0.36f), new Color(1.0f, 0.72f, 0.22f) * 2.1f);
        w.AddOrganicLump(new Vector3(0f, 0.44f, 0f), new Vector3(0.11f, 0.14f, 0.11f), 99, 0.02f);
        SaveStaticModelPrefab(w, WorldObjDir, WorldMatDir, WorldPrefDir, "Bridge_Lantern_3D", withCollider: false);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ═══════════════════════════════════════════════════════════════════════════

    private static void AddStoneHearthRing(ObjMeshWriter w, float radius, int count, Color col)
    {
        w.SetMaterial("HearthStones", col);
        for (int i = 0; i < count; i++)
        {
            float a = (i / (float)count) * Mathf.PI * 2f;
            w.AddOrganicLump(
                new Vector3(Mathf.Cos(a) * radius, 0.11f, Mathf.Sin(a) * radius),
                new Vector3(0.22f, 0.14f, 0.19f),
                30 + i,
                0.24f,
                new Vector3(0f, i * 37f, 0f));
        }
    }

    private static GameObject SaveStaticModelPrefab(ObjMeshWriter writer, string objDir, string matDir, string prefDir,
        string assetName, bool withCollider, Vector3 colCenter = default, Vector3 colSize = default)
    {
        string objPath = $"{objDir}/{assetName}.obj";
        string prefPath = $"{prefDir}/{assetName}.prefab";
        GameObject root = new GameObject(assetName);
        GameObject vis = writer.ExportVisualChild(objPath, matDir);
        if (vis != null)
        {
            vis.name = "VisualModel";
            vis.transform.SetParent(root.transform, false);
        }
        if (withCollider)
        {
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = colCenter;
            bc.size = colSize;
        }
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static GameObject AttachObjVisual(ObjMeshWriter writer, string objDir, string matDir, string objName, Transform parent, string childName)
    {
        string objPath = $"{objDir}/{objName}.obj";
        GameObject vis = writer.ExportVisualChild(objPath, matDir) ?? new GameObject(childName);
        vis.name = childName;
        vis.transform.SetParent(parent, false);
        return vis;
    }

    private static GameObject BuildAndBindBuildable(string buildableId, string prefabName, ObjMeshWriter writer,
        Vector3 colCenter, Vector3 colSize, bool alignToSlope, float groundClearance, System.Action<GameObject> customizeRoot = null)
    {
        GameObject root = new GameObject(prefabName);
        AttachObjVisual(writer, StructObjDir, StructMatDir, prefabName, root.transform, "VisualModel");
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = colCenter;
        bc.size = colSize;
        customizeRoot?.Invoke(root);
        return SaveAndBindBuildableGameObject(root, buildableId, prefabName, alignToSlope, groundClearance);
    }

    private static GameObject SaveAndBindBuildableGameObject(GameObject root, string buildableId, string prefabName, bool alignToSlope, float groundClearance)
    {
        string prefPath = $"{BuildablesPrefDir}/{prefabName}.prefab";
        GameObject saved = SavePrefabOverExisting(root, prefPath);

        BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>($"{BuildablesDataDir}/{buildableId}.asset");
        if (bd != null)
        {
            bd.builtPrefab = saved;
            bd.ghostPrefab = null;
            bd.alignToSlope = alignToSlope;
            bd.groundClearance = groundClearance;
            EditorUtility.SetDirty(bd);
        }
        return saved;
    }

    private static GameObject SavePrefabOverExisting(GameObject root, string prefPath)
    {
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefPath);
        Object.DestroyImmediate(root);
        return saved;
    }

    private static void AddStationComponent(GameObject prefab, CraftingStationType type, string stationName)
    {
        if (prefab == null) return;
        string path = AssetDatabase.GetAssetPath(prefab);
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        CraftingStation cs = EnsureComponent<CraftingStation>(contents);
        cs.stationType = type;
        cs.stationName = stationName;
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    private static T EnsureComponent<T>(GameObject go) where T : Component
    {
        T comp = go.GetComponent<T>();
        if (comp == null) comp = go.AddComponent<T>();
        return comp;
    }

    private static void SetupDryingRackHooks(GameObject rackRoot, MeatDryingRack mdr)
    {
        if (rackRoot == null || mdr == null) return;
        mdr.slots = new MeatDryingRack.DryingSlot[3];
        GameObject meatPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Generated/Food/Drop_raw_poultry_Prefab.prefab");
        GameObject fishPref = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Generated/Food/Drop_raw_fish_Prefab.prefab");

        for (int i = 0; i < 3; i++)
        {
            GameObject hook = new GameObject($"DryingHook_{i}");
            hook.transform.SetParent(rackRoot.transform, false);
            // Exact world coordinate of forged J-hook upturned pointed tip ("bouz"):
            hook.transform.localPosition = new Vector3((i - 1) * 0.55f, 1.43f, 0.082f);

            GameObject meatVis = CreateHookPreview(hook.transform, meatPref, "HangingMeat", isFish: false);
            GameObject fishVis = CreateHookPreview(hook.transform, fishPref, "HangingFish", isFish: true);
            meatVis.SetActive(false);
            fishVis.SetActive(false);

            mdr.slots[i] = new MeatDryingRack.DryingSlot
            {
                hookTransform = hook.transform,
                meatVisual = meatVis,
                fishVisual = fishVis,
                duration = 35f
            };
        }

        string path = AssetDatabase.GetAssetPath(rackRoot);
        if (!string.IsNullOrEmpty(path)) EditorUtility.SetDirty(rackRoot);
    }

    private static GameObject CreateHookPreview(Transform parent, GameObject srcPrefab, string childName, bool isFish)
    {
        GameObject go = srcPrefab != null
            ? (GameObject)PrefabUtility.InstantiatePrefab(srcPrefab)
            : GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = childName;
        go.transform.SetParent(parent, false);
        go.transform.localScale = Vector3.one * 0.78f;
        if (isFish)
        {
            go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            go.transform.localPosition = new Vector3(0.078f, -0.135f, 0f);
        }
        else
        {
            go.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            go.transform.localPosition = new Vector3(-0.082f, -0.10f, 0f);
        }
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var wp = go.GetComponent<WorldPickup>();
        if (wp != null) Object.DestroyImmediate(wp);
        return go;
    }

    private static void EnsureBuildableDataAsset(string id, string displayName, BuildableCategory category, string desc, (string itemId, int amt)[] reqs)
    {
        string path = $"{BuildablesDataDir}/{id}.asset";
        BuildableData bd = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
        if (bd == null)
        {
            bd = ScriptableObject.CreateInstance<BuildableData>();
            AssetDatabase.CreateAsset(bd, path);
        }
        bd.buildableId = id;
        bd.buildableName = displayName;
        bd.category = category;
        bd.description = desc;
        bd.snapToGround = true;
        bd.placementRange = 8f;
        var list = new List<ResourceRequirement>();
        foreach (var (itemId, amt) in reqs)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/ScriptableObjects/Items/{itemId}.asset");
            if (item != null) list.Add(new ResourceRequirement { item = item, amount = amt });
        }
        bd.requirements = list.ToArray();
        EditorUtility.SetDirty(bd);
    }
}
