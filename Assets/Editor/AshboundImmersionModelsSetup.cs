using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Generates sculpted 3D diegetic survival props & Island 1 natural details:
/// - Hero_Backpack_3D (back-worn explorer pack + bedroll + straps + canteen)
/// - Backpack_OpenGround_3D (unrolled ground tarp + open backpack flaps + pockets + rope)
/// - Survival_GuideBook_3D (open leather field guide with angled cream parchment pages + bookmark)
/// - Story_Board_3D (weathered shipwreck timber board with nailed parchment sheet)
/// - Forest_Fern_3D, Shipwreck_Debris_3D, Dig_SoilMound_3D, Cave_BoulderArch_3D
/// </summary>
public static class AshboundImmersionModelsSetup
{
    private const string HeroDir = "Assets/Art/Models/Generated/Hero";
    private const string HeroPrefabDir = "Assets/Prefabs/Generated/Hero";
    private const string GearDir = "Assets/Art/Models/Generated/Gear";
    private const string GearPrefabDir = "Assets/Prefabs/Generated/Gear";
    private const string WorldDir = "Assets/Art/Models/Generated/World";
    private const string WorldPrefabDir = "Assets/Prefabs/Generated/World";

    [MenuItem("Tools/Ashbound/Generate Diegetic Immersion & Island 1 3D Models")]
    public static void GenerateImmersionAndWorldModels()
    {
        Directory.CreateDirectory(HeroDir);
        Directory.CreateDirectory(HeroPrefabDir);
        Directory.CreateDirectory(GearDir);
        Directory.CreateDirectory(GearPrefabDir);
        Directory.CreateDirectory(WorldDir);
        Directory.CreateDirectory(WorldPrefabDir);

        BuildAsset($"{HeroDir}/Hero_Backpack_3D.obj", $"{HeroPrefabDir}/Hero_Backpack_3D.prefab", BuildBackWornBackpack);
        BuildAsset($"{GearDir}/Backpack_OpenGround_3D.obj", $"{GearPrefabDir}/Backpack_OpenGround_3D.prefab", BuildOpenGroundBackpack);
        BuildAsset($"{GearDir}/Survival_GuideBook_3D.obj", $"{GearPrefabDir}/Survival_GuideBook_3D.prefab", BuildOpenGuideBook);
        BuildAsset($"{WorldDir}/Story_Board_3D.obj", $"{WorldPrefabDir}/Story_Board_3D.prefab", BuildStoryBoard);
        BuildAsset($"{WorldDir}/Forest_Fern_3D.obj", $"{WorldPrefabDir}/Forest_Fern_3D.prefab", BuildForestFern);
        BuildAsset($"{WorldDir}/Dig_SoilMound_3D.obj", $"{WorldPrefabDir}/Dig_SoilMound_3D.prefab", BuildDigSoilMound);
        BuildAsset($"{WorldDir}/Cave_BoulderArch_3D.obj", $"{WorldPrefabDir}/Cave_BoulderArch_3D.prefab", BuildCaveBoulderArch);
        BuildAsset($"{WorldDir}/Shipwreck_Debris_3D.obj", $"{WorldPrefabDir}/Shipwreck_Debris_3D.prefab", BuildShipwreckDebris);

        AssetDatabase.SaveAssets();
        AshboundRegistryBuilder.SyncRegistry(silent: true);
        Debug.Log("[AshboundImmersionModelsSetup] Generated Backpack, GuideBook, StoryBoard, Fern, SoilMound, CaveArch & Shipwreck 3D models!");
    }

    private static void BuildAsset(string objPath, string prefabPath, System.Action<ObjMeshWriter> buildAction)
    {
        var w = new ObjMeshWriter();
        buildAction(w);
        w.ExportAndCreateDropPrefab(objPath, prefabPath, colliderRadius: 0f);
    }

    // 1. Back-worn expedition backpack mounted to Survivor's Socket_Back
    private static void BuildBackWornBackpack(ObjMeshWriter m)
    {
        m.SetMaterial("CanvasOlive", new Color(0.26f, 0.30f, 0.21f));
        m.AddTransformedBox(new Vector3(0f, 0f, -0.05f), new Vector3(0.34f, 0.40f, 0.17f), Vector3.zero);
        // Top storm flap & lower sleeping compartment
        m.AddTransformedBox(new Vector3(0f, 0.17f, -0.055f), new Vector3(0.35f, 0.10f, 0.19f), new Vector3(8f, 0f, 0f));
        // Side utility pouches
        m.AddTransformedBox(new Vector3(-0.18f, -0.04f, -0.045f), new Vector3(0.06f, 0.20f, 0.12f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0.18f, -0.04f, -0.045f), new Vector3(0.06f, 0.20f, 0.12f), Vector3.zero);

        m.SetMaterial("LeatherHarness", new Color(0.28f, 0.16f, 0.09f));
        m.AddTransformedBox(new Vector3(-0.095f, 0.01f, -0.145f), new Vector3(0.036f, 0.36f, 0.016f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0.095f, 0.01f, -0.145f), new Vector3(0.036f, 0.36f, 0.016f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, -0.17f, -0.05f), new Vector3(0.34f, 0.04f, 0.18f), Vector3.zero);

        m.SetMaterial("BrassHardware", new Color(0.82f, 0.64f, 0.24f));
        m.AddTransformedBox(new Vector3(-0.095f, -0.08f, -0.155f), new Vector3(0.048f, 0.035f, 0.014f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0.095f, -0.08f, -0.155f), new Vector3(0.048f, 0.035f, 0.014f), Vector3.zero);

        // Rolled tan bedroll tied neatly on top of pack
        m.SetMaterial("BedrollTan", new Color(0.58f, 0.50f, 0.36f));
        m.AddCylinder(new Vector3(0f, 0.26f, -0.03f), 0.068f, 0.068f, 0.38f, 12, new Vector3(0f, 0f, 90f));
        m.SetMaterial("CanteenSteel", new Color(0.58f, 0.62f, 0.64f));
        m.AddCylinder(new Vector3(0.185f, 0.08f, -0.045f), 0.038f, 0.038f, 0.11f, 10, Vector3.zero);
    }

    // 2. Opened expedition backpack & canvas tarp unrolled flat on the ground for [TAB] Inventory
    private static void BuildOpenGroundBackpack(ObjMeshWriter m)
    {
        // Ground tarp mat (width 0.96m, depth 0.72m)
        m.SetMaterial("TarpCanvas", new Color(0.24f, 0.27f, 0.20f));
        m.AddTransformedBox(new Vector3(0f, 0.012f, 0f), new Vector3(0.96f, 0.022f, 0.72f), Vector3.zero);

        // Inner lighter felt craft/gear cloth area
        m.SetMaterial("GearCloth", new Color(0.34f, 0.31f, 0.24f));
        m.AddTransformedBox(new Vector3(-0.04f, 0.025f, -0.02f), new Vector3(0.68f, 0.014f, 0.52f), Vector3.zero);

        // Opened main rucksack shell propped at rear edge
        m.SetMaterial("CanvasOlive", new Color(0.28f, 0.32f, 0.22f));
        m.AddTransformedBox(new Vector3(0f, 0.11f, 0.26f), new Vector3(0.50f, 0.18f, 0.18f), new Vector3(-22f, 0f, 0f));
        m.AddTransformedBox(new Vector3(0.38f, 0.045f, 0.06f), new Vector3(0.14f, 0.07f, 0.38f), Vector3.zero);

        // Leather rim straps & buckles + coiled rope on corner
        m.SetMaterial("LeatherRim", new Color(0.30f, 0.18f, 0.10f));
        m.AddTransformedBox(new Vector3(-0.20f, 0.13f, 0.17f), new Vector3(0.04f, 0.14f, 0.03f), new Vector3(-24f, 0f, 0f));
        m.AddTransformedBox(new Vector3(0.20f, 0.13f, 0.17f), new Vector3(0.04f, 0.14f, 0.03f), new Vector3(-24f, 0f, 0f));
        m.SetMaterial("RopeCoil", new Color(0.66f, 0.54f, 0.34f));
        m.AddTorus(new Vector3(-0.36f, 0.042f, 0.24f), 0.075f, 0.020f, 14, 8, new Vector3(90f, 0f, 0f));
    }

    // 3. Sculpted Open Leather Field Journal held in hands on [B]
    private static void BuildOpenGuideBook(ObjMeshWriter m)
    {
        // Rich dark saddle-leather cover halves & stitched border rails + raised spine bands
        m.SetMaterial("LeatherCover", new Color(0.18f, 0.10f, 0.06f));
        m.AddTransformedBox(new Vector3(-0.148f, -0.015f, 0f), new Vector3(0.305f, 0.015f, 0.395f), new Vector3(0f, 0f, -12f));
        m.AddTransformedBox(new Vector3(0.148f, -0.015f, 0f), new Vector3(0.305f, 0.015f, 0.395f), new Vector3(0f, 0f, 12f));
        m.AddSmoothCapsule(new Vector3(0f, -0.036f, -0.19f), new Vector3(0f, -0.036f, 0.19f), 0.026f, 0.026f, 10, 2);

        m.SetMaterial("LeatherTrim", new Color(0.27f, 0.16f, 0.09f));
        for (int b = -1; b <= 1; b++)
            m.AddSmoothCapsule(new Vector3(-0.025f, -0.036f, b * 0.11f), new Vector3(0.025f, -0.036f, b * 0.11f), 0.010f, 0.010f, 8, 1);

        // Warm matte linen-parchment page blocks (glare-free cream ivory + layered page stack edges)
        m.SetMaterial("PageEdges", new Color(0.68f, 0.62f, 0.52f));
        m.AddTransformedBox(new Vector3(-0.142f, -0.002f, 0f), new Vector3(0.276f, 0.016f, 0.368f), new Vector3(0f, 0f, -12f));
        m.AddTransformedBox(new Vector3(0.142f, -0.002f, 0f), new Vector3(0.276f, 0.016f, 0.368f), new Vector3(0f, 0f, 12f));

        m.SetMaterial("ParchmentPages", new Color(0.82f, 0.77f, 0.68f));
        m.AddTransformedBox(new Vector3(-0.142f, 0.009f, 0f), new Vector3(0.268f, 0.014f, 0.356f), new Vector3(0f, 0f, -12f));
        m.AddTransformedBox(new Vector3(0.142f, 0.009f, 0f), new Vector3(0.268f, 0.014f, 0.356f), new Vector3(0f, 0f, 12f));

        // Subtle spine gutter crease & antique bronze corner clasps + burgundy bookmark
        m.SetMaterial("SpineCrease", new Color(0.54f, 0.47f, 0.38f));
        m.AddTransformedBox(new Vector3(0f, 0.006f, 0f), new Vector3(0.018f, 0.006f, 0.358f), Vector3.zero);

        m.SetMaterial("BrassClasp", new Color(0.72f, 0.56f, 0.22f));
        m.AddTransformedBox(new Vector3(-0.285f, 0.016f, 0.178f), new Vector3(0.032f, 0.020f, 0.044f), new Vector3(0f, 0f, -12f));
        m.AddTransformedBox(new Vector3(0.285f, 0.016f, 0.178f), new Vector3(0.032f, 0.020f, 0.044f), new Vector3(0f, 0f, 12f));
        m.AddTransformedBox(new Vector3(-0.285f, 0.016f, -0.178f), new Vector3(0.032f, 0.020f, 0.044f), new Vector3(0f, 0f, -12f));
        m.AddTransformedBox(new Vector3(0.285f, 0.016f, -0.178f), new Vector3(0.032f, 0.020f, 0.044f), new Vector3(0f, 0f, 12f));
        m.SetMaterial("BookmarkRibbon", new Color(0.58f, 0.14f, 0.14f));
        m.AddTransformedBox(new Vector3(0.012f, 0.014f, -0.175f), new Vector3(0.014f, 0.004f, 0.12f), new Vector3(4f, 0f, 0f));
    }

    // 4. Weathered wooden Story Board with nailed parchment sheet (pickable/holdable on [E])
    private static void BuildStoryBoard(ObjMeshWriter m)
    {
        m.SetMaterial("DriftwoodPlank", new Color(0.36f, 0.24f, 0.14f));
        m.AddTransformedBox(Vector3.zero, new Vector3(0.42f, 0.30f, 0.024f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.138f, 0.004f), new Vector3(0.40f, 0.026f, 0.022f), new Vector3(0f, 0f, 1.5f));
        m.AddTransformedBox(new Vector3(0f, -0.138f, 0.004f), new Vector3(0.40f, 0.026f, 0.022f), new Vector3(0f, 0f, -1.2f));

        m.SetMaterial("AgedNotePaper", new Color(0.90f, 0.83f, 0.68f));
        m.AddTransformedBox(new Vector3(0f, 0f, 0.015f), new Vector3(0.34f, 0.23f, 0.008f), new Vector3(0f, 0f, 1f));

        m.SetMaterial("IronTack", new Color(0.20f, 0.21f, 0.24f));
        m.AddCylinder(new Vector3(-0.14f, 0.09f, 0.020f), 0.009f, 0.009f, 0.010f, 6, new Vector3(90f, 0f, 0f));
        m.AddCylinder(new Vector3(0.14f, 0.09f, 0.020f), 0.009f, 0.009f, 0.010f, 6, new Vector3(90f, 0f, 0f));
    }

    // 5. Lush Island 1 Forest Fern Cluster
    private static void BuildForestFern(ObjMeshWriter m)
    {
        m.SetMaterial("FernStem", new Color(0.20f, 0.36f, 0.14f));
        m.SetMaterial("FernFrond", new Color(0.24f, 0.48f, 0.18f));
        for (int i = 0; i < 7; i++)
        {
            float yaw = i * (360f / 7f);
            float tilt = 36f + (i % 3) * 10f;
            Quaternion q = Quaternion.Euler(tilt, yaw, 0f);
            Vector3 mid = q * new Vector3(0f, 0.32f, 0.14f);
            Vector3 tip = q * new Vector3(0f, 0.48f, 0.34f);
            m.AddSmoothCapsule(Vector3.up * 0.04f, mid, 0.022f, 0.016f, 6, 1);
            m.AddTransformedBox(mid, new Vector3(0.20f, 0.016f, 0.36f), new Vector3(tilt + 12f, yaw, 0f));
            m.AddTransformedBox(tip, new Vector3(0.12f, 0.014f, 0.24f), new Vector3(tilt + 26f, yaw, 0f));
        }
    }

    // 6. Shovel-Diggable Cave Blockage Soil & Root Mound
    private static void BuildDigSoilMound(ObjMeshWriter m)
    {
        m.SetMaterial("RichSoil", new Color(0.28f, 0.19f, 0.12f));
        m.AddOrganicLump(new Vector3(0f, 0.55f, 0f), new Vector3(1.85f, 0.95f, 1.45f), 401, 0.28f);
        m.AddOrganicLump(new Vector3(-1.05f, 0.42f, 0.25f), new Vector3(1.10f, 0.72f, 1.05f), 402, 0.25f);
        m.AddOrganicLump(new Vector3(1.05f, 0.42f, -0.20f), new Vector3(1.10f, 0.72f, 1.05f), 403, 0.25f);

        m.SetMaterial("EmbeddedStone", new Color(0.42f, 0.40f, 0.38f));
        m.AddOrganicLump(new Vector3(-0.6f, 0.85f, -0.55f), new Vector3(0.45f, 0.35f, 0.40f), 404, 0.32f);
        m.AddOrganicLump(new Vector3(0.75f, 0.68f, -0.60f), new Vector3(0.38f, 0.30f, 0.35f), 405, 0.32f);

        m.SetMaterial("BrokenTimber", new Color(0.38f, 0.24f, 0.13f));
        m.AddTransformedBox(new Vector3(-0.35f, 0.95f, -0.45f), new Vector3(0.14f, 1.15f, 0.12f), new Vector3(24f, 12f, -35f));
        m.AddTransformedBox(new Vector3(0.45f, 0.78f, -0.52f), new Vector3(0.14f, 0.95f, 0.12f), new Vector3(18f, -15f, 28f));
    }

    // 7. Smooth Organic Sculpted Cave Rock Archway (clean rocky mouth nestled in mountain slopes)
    private static void BuildCaveBoulderArch(ObjMeshWriter m)
    {
        m.SetMaterial("CaveGranite", new Color(0.28f, 0.27f, 0.26f));
        m.AddOrganicLump(new Vector3(-2.65f, 1.65f, 0f), new Vector3(1.35f, 2.05f, 1.65f), 501, 0.12f);
        m.AddOrganicLump(new Vector3(2.65f, 1.65f, 0f), new Vector3(1.35f, 2.05f, 1.65f), 502, 0.12f);
        m.AddOrganicLump(new Vector3(-1.35f, 3.55f, 0.12f), new Vector3(1.55f, 1.15f, 1.75f), 503, 0.12f);
        m.AddOrganicLump(new Vector3(1.35f, 3.55f, -0.08f), new Vector3(1.55f, 1.15f, 1.75f), 504, 0.12f);
        m.AddOrganicLump(new Vector3(0f, 4.10f, 0.10f), new Vector3(1.85f, 1.10f, 1.95f), 505, 0.11f);
        m.SetMaterial("CaveMoss", new Color(0.22f, 0.34f, 0.18f));
        m.AddOrganicLump(new Vector3(-2.0f, 3.85f, -0.82f), new Vector3(0.95f, 0.40f, 0.72f), 506, 0.14f);
        m.AddOrganicLump(new Vector3(1.5f, 4.25f, -0.76f), new Vector3(1.05f, 0.38f, 0.70f), 507, 0.14f);
    }

    // 8. Realistic Broken Wooden Boat Hull, Curved Ribs, Snapped Mast & Torn Sail for Starting Cove
    private static void BuildShipwreckDebris(ObjMeshWriter m)
    {
        // Dark weathered oak hull & keel
        m.SetMaterial("WreckHullDark", new Color(0.24f, 0.15f, 0.09f));
        m.SetMaterial("WreckTimber", new Color(0.36f, 0.23f, 0.13f));
        m.SetMaterial("HullInterior", new Color(0.30f, 0.19f, 0.11f));

        // Main keel spine tilted into beach sand (pointing toward bow +Z)
        m.AddSmoothCapsule(new Vector3(0f, 0.10f, -2.1f), new Vector3(0f, 0.22f, 2.25f), 0.11f, 0.09f, 8, 2);
        // Upward curved prow / bow stem post
        m.AddSmoothCapsule(new Vector3(0f, 0.22f, 2.22f), new Vector3(0f, 1.38f, 2.68f), 0.09f, 0.055f, 8, 3);

        // Starboard (+X) & Port (-X) curved lower hull planks & upper gunwales tapering cleanly to bow
        for (int side = -1; side <= 1; side += 2)
        {
            float tiltZ = side * 24f;
            // Lower strake
            m.AddTransformedBox(new Vector3(side * 0.56f, 0.26f, -0.35f), new Vector3(0.08f, 0.42f, 3.10f), new Vector3(-4f, side * 7f, -tiltZ));
            // Upper gunwale strake curving toward bow
            m.AddTransformedBox(new Vector3(side * 0.82f, 0.52f, -0.25f), new Vector3(0.08f, 0.34f, 3.25f), new Vector3(-5f, side * 10f, -tiltZ * 0.7f));
            // Tapered bow planks meeting stem post
            m.AddTransformedBox(new Vector3(side * 0.44f, 0.54f, 1.72f), new Vector3(0.08f, 0.56f, 1.55f), new Vector3(-12f, -side * 25f, -side * 12f));
            // Upper gunwale cap rail
            m.AddSmoothCapsule(new Vector3(side * 0.90f, 0.68f, -1.75f), new Vector3(side * 0.05f, 1.25f, 2.60f), 0.055f, 0.045f, 7, 4);
        }

        // Curved U-ribs inside the boat floor
        float[] ribZs = { -1.45f, -0.65f, 0.15f, 0.95f, 1.65f };
        float[] ribWidths = { 0.86f, 0.92f, 0.88f, 0.72f, 0.44f };
        for (int r = 0; r < ribZs.Length; r++)
        {
            float w = ribWidths[r];
            float z = ribZs[r];
            m.AddSmoothCapsule(new Vector3(-w, 0.62f, z), new Vector3(-w * 0.55f, 0.20f, z), 0.045f, 0.045f, 6, 1);
            m.AddSmoothCapsule(new Vector3(-w * 0.55f, 0.20f, z), new Vector3(0f, 0.14f, z), 0.045f, 0.045f, 6, 1);
            m.AddSmoothCapsule(new Vector3(0f, 0.14f, z), new Vector3(w * 0.55f, 0.20f, z), 0.045f, 0.045f, 6, 1);
            m.AddSmoothCapsule(new Vector3(w * 0.55f, 0.20f, z), new Vector3(w, 0.62f, z), 0.045f, 0.045f, 6, 1);
        }

        // Cross-thwart wooden rowing bench + stern rudder board
        m.AddTransformedBox(new Vector3(0f, 0.46f, -0.55f), new Vector3(1.62f, 0.07f, 0.30f), Vector3.zero);
        m.AddTransformedBox(new Vector3(0f, 0.48f, -1.88f), new Vector3(1.52f, 0.46f, 0.09f), new Vector3(-10f, 0f, 0f));

        // Snapped Wooden Mast leaning crookedly with crossbar & torn canvas sail
        m.AddSmoothCapsule(new Vector3(0f, 0.18f, 0.45f), new Vector3(0.45f, 2.45f, 0.22f), 0.09f, 0.065f, 8, 2);
        m.AddSmoothCapsule(new Vector3(-0.72f, 1.95f, 0.30f), new Vector3(1.18f, 1.72f, 0.18f), 0.045f, 0.04f, 6, 1);

        m.SetMaterial("TornSailCloth", new Color(0.86f, 0.80f, 0.68f));
        m.AddTransformedBox(new Vector3(0.24f, 1.56f, 0.25f), new Vector3(1.38f, 0.72f, 0.03f), new Vector3(14f, 10f, -16f));
    }
}
