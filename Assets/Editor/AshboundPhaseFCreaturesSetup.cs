using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Step F Master 3D Creature Generator:
/// Generates 18 genuinely unique sculpted anatomical multi-part OBJ+MTL creature rigs
/// structured cleanly under VisualModel -> Body / Head / LegFL / LegFR / LegBL / LegBR (plus WoolCoat / WingL / WingR)
/// so ProceduralAnimationRig, Sheep Shearing, Bird Wing Flapping, and NightMutationController all articulate seamlessly!
/// </summary>
public static class AshboundPhaseFCreaturesSetup
{
    private const string ObjDir = "Assets/Art/Models/Generated/Creatures";
    private const string MatDir = "Assets/Art/Materials/Generated/Creatures";
    private const string PrefDir = "Assets/Prefabs/Generated/Creatures";

    [MenuItem("Tools/Ashbound/Step F: Generate Sculpted 3D Creature Rigs")]
    public static void GenerateStepFCreatures()
    {
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(MatDir);
        Directory.CreateDirectory(PrefDir);

        // F.1: Farm & Rideable Livestock + Wild Forest Prey (8 rigs)
        BuildCowRig();
        BuildSheepRig();
        BuildPigRig();
        BuildBoarRig();
        BuildDeerRig();
        BuildRabbitRig();
        BuildHorseRig();
        BuildCamelRig();

        // F.2: Wild Predators, Biome Hazards, Birds & Cave Horrors (12 rigs)
        BuildWolfRig();
        BuildBearRig("Creature_Bear_3D", new Color(0.34f, 0.21f, 0.12f), new Color(0.24f, 0.15f, 0.09f), 1.0f);
        BuildBearRig("Creature_PolarBear_3D", new Color(0.94f, 0.96f, 0.99f), new Color(0.84f, 0.89f, 0.95f), 1.08f);
        BuildDesertLionRig();
        BuildHyenaRig();
        BuildScorpionRig();
        BuildPenguinRig();

        BuildBirdRig("Creature_Songbird_3D", new Color(0.32f, 0.58f, 0.86f), new Color(0.92f, 0.72f, 0.24f), new Color(0.20f, 0.42f, 0.70f), 0.85f);
        BuildBirdRig("Creature_Seagull_3D", new Color(0.96f, 0.96f, 0.98f), new Color(0.92f, 0.62f, 0.16f), new Color(0.72f, 0.76f, 0.82f), 1.15f);
        BuildBirdRig("Creature_Vulture_3D", new Color(0.24f, 0.18f, 0.14f), new Color(0.68f, 0.42f, 0.36f), new Color(0.15f, 0.11f, 0.09f), 1.55f);
        BuildBirdRig("Creature_SnowOwl_3D", new Color(0.95f, 0.97f, 1.00f), new Color(0.30f, 0.32f, 0.36f), new Color(0.85f, 0.89f, 0.95f), 1.25f);

        BuildCaveStalkerRig();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AshboundRegistryBuilder.SyncRegistry(silent: true);

        Debug.Log("[AshboundPhaseFCreaturesSetup] Generated 20 unique multi-part Creature 3D OBJ+MTL rigs!");
    }

    // ─── F.1 : LIVESTOCK & MOUNTS ─────────────────────────────────────────────

    private static void BuildCowRig()
    {
        Color cream = new Color(0.95f, 0.92f, 0.87f);
        Color spot = new Color(0.20f, 0.14f, 0.10f);
        Color hoof = new Color(0.18f, 0.15f, 0.13f);
        Color muzzlePink = new Color(0.92f, 0.68f, 0.70f);

        var body = new ObjMeshWriter();
        body.SetMaterial("CowHide", cream);
        // Sculpted bovine barrel chest, spine, belly & broad haunches
        body.AddOrganicLump(new Vector3(0f, 0.86f, 0.02f), new Vector3(0.36f, 0.36f, 0.74f), 401, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 0.88f, 0.38f), new Vector3(0.34f, 0.34f, 0.32f), 402, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 0.86f, -0.44f), new Vector3(0.33f, 0.33f, 0.30f), 403, 0.03f);
        // Muscular upper shoulders & hip sockets smoothly embracing legs (no gap!)
        body.AddOrganicLump(new Vector3(-0.22f, 0.64f, 0.42f), new Vector3(0.12f, 0.18f, 0.14f), 404, 0.02f);
        body.AddOrganicLump(new Vector3(0.22f, 0.64f, 0.42f), new Vector3(0.12f, 0.18f, 0.14f), 405, 0.02f);
        body.AddOrganicLump(new Vector3(-0.22f, 0.64f, -0.42f), new Vector3(0.13f, 0.20f, 0.15f), 406, 0.02f);
        body.AddOrganicLump(new Vector3(0.22f, 0.64f, -0.42f), new Vector3(0.13f, 0.20f, 0.15f), 407, 0.02f);
        // Thick muscular neck bridging torso to head seamlessly (no extra dewlap lump)
        body.AddSmoothCapsule(new Vector3(0f, 0.90f, 0.48f), new Vector3(0f, 1.00f, 0.78f), 0.19f, 0.15f, 14, 3);

        // Flush organic hide patches hugging flanks & rump
        body.SetMaterial("CowSpot", spot);
        body.AddOrganicLump(new Vector3(0.25f, 0.92f, 0.16f), new Vector3(0.14f, 0.21f, 0.26f), 409, 0.04f);
        body.AddOrganicLump(new Vector3(-0.24f, 0.90f, -0.22f), new Vector3(0.14f, 0.22f, 0.25f), 410, 0.04f);
        body.AddOrganicLump(new Vector3(0.12f, 1.02f, -0.42f), new Vector3(0.20f, 0.14f, 0.18f), 411, 0.04f);

        // Pink udder underneath rear belly
        body.SetMaterial("CowUdder", muzzlePink);
        body.AddOrganicLump(new Vector3(0f, 0.50f, -0.26f), new Vector3(0.16f, 0.10f, 0.18f), 412, 0.04f);

        // Curved articulated tail tucked cleanly out of rump + fluffy dark switch tuft
        body.SetMaterial("CowHide", cream);
        body.AddSmoothCapsule(new Vector3(0f, 0.96f, -0.68f), new Vector3(0f, 0.84f, -0.82f), 0.036f, 0.026f, 10, 2);
        body.AddSmoothCapsule(new Vector3(0f, 0.84f, -0.82f), new Vector3(0f, 0.52f, -0.86f), 0.026f, 0.020f, 10, 2);
        body.SetMaterial("CowSpot", spot);
        body.AddOrganicLump(new Vector3(0f, 0.46f, -0.87f), new Vector3(0.055f, 0.095f, 0.055f), 413, 0.06f);

        var head = new ObjMeshWriter();
        head.SetMaterial("CowHead", cream);
        head.AddOrganicLump(new Vector3(0f, 0.02f, 0.04f), new Vector3(0.20f, 0.21f, 0.25f), 414, 0.03f);
        // Sculpted cow ears sticking warmly out sides below horns
        head.AddOrganicLump(new Vector3(-0.22f, 0.06f, -0.02f), new Vector3(0.11f, 0.045f, 0.065f), 415, 0.02f, new Vector3(0f, 10f, 18f));
        head.AddOrganicLump(new Vector3(0.22f, 0.06f, -0.02f), new Vector3(0.11f, 0.045f, 0.065f), 416, 0.02f, new Vector3(0f, -10f, -18f));
        head.SetMaterial("CowHeadSpot", spot);
        head.AddOrganicLump(new Vector3(-0.08f, 0.09f, 0.08f), new Vector3(0.10f, 0.10f, 0.12f), 417, 0.02f);

        // Broad soft pink muzzle + crisp nostrils
        head.SetMaterial("CowMuzzle", muzzlePink);
        head.AddOrganicLump(new Vector3(0f, -0.07f, 0.24f), new Vector3(0.16f, 0.11f, 0.12f), 418, 0.03f);
        head.SetMaterial("CowNostrils", hoof);
        head.AddOrganicLump(new Vector3(-0.055f, -0.05f, 0.34f), new Vector3(0.024f, 0.020f, 0.018f), 419, 0.01f);
        head.AddOrganicLump(new Vector3(0.055f, -0.05f, 0.34f), new Vector3(0.024f, 0.020f, 0.018f), 420, 0.01f);

        // Curved cream horns
        head.SetMaterial("CowHorns", new Color(0.86f, 0.80f, 0.62f));
        head.AddSmoothCapsule(new Vector3(-0.14f, 0.16f, 0.02f), new Vector3(-0.26f, 0.27f, 0.07f), 0.042f, 0.016f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.14f, 0.16f, 0.02f), new Vector3(0.26f, 0.27f, 0.07f), 0.042f, 0.016f, 10, 2);

        // Proud clear white-and-black Cow eyes!
        AddDetailedEyes(head, new Vector3(-0.155f, 0.06f, 0.18f), new Vector3(0.155f, 0.06f, 0.18f), 0.042f, Color.black);

        SaveQuadrupedRig("Creature_Cow_3D", body, head, new Vector3(0f, 1.02f, 0.78f),
            0.22f, 0.42f, 0.56f, 0.088f, cream, hoof);
    }

    private static void BuildSheepRig()
    {
        Color fleece = new Color(0.96f, 0.95f, 0.91f);
        Color darkWool = new Color(0.22f, 0.20f, 0.20f);

        var body = new ObjMeshWriter();
        body.SetMaterial("SheepCore", new Color(0.84f, 0.82f, 0.78f));
        body.AddOrganicLump(new Vector3(0f, 0.66f, 0f), new Vector3(0.32f, 0.28f, 0.52f), 411, 0.08f);

        var wool = new ObjMeshWriter();
        wool.SetMaterial("SheepFleece", fleece);
        wool.AddOrganicLump(Vector3.zero, new Vector3(0.46f, 0.38f, 0.62f), 412, 0.18f);
        wool.AddOrganicLump(new Vector3(0.18f, 0.12f, 0.16f), new Vector3(0.28f, 0.25f, 0.30f), 413, 0.20f);
        wool.AddOrganicLump(new Vector3(-0.18f, 0.12f, -0.16f), new Vector3(0.28f, 0.25f, 0.30f), 414, 0.20f);

        var head = new ObjMeshWriter();
        head.SetMaterial("SheepFace", darkWool);
        head.AddOrganicLump(new Vector3(0f, 0f, 0.05f), new Vector3(0.18f, 0.18f, 0.24f), 415, 0.05f);
        head.SetMaterial("SheepFlopEar", darkWool);
        head.AddOrganicLump(new Vector3(-0.20f, 0.01f, -0.02f), new Vector3(0.09f, 0.038f, 0.055f), 417, 0.04f, new Vector3(0f, 0f, 24f));
        head.AddOrganicLump(new Vector3(0.20f, 0.01f, -0.02f), new Vector3(0.09f, 0.038f, 0.055f), 418, 0.04f, new Vector3(0f, 0f, -24f));
        head.SetMaterial("WoolTop", fleece);
        head.AddOrganicLump(new Vector3(0f, 0.14f, -0.02f), new Vector3(0.16f, 0.10f, 0.18f), 416, 0.12f);
        AddEyes(head, new Vector3(-0.13f, 0.04f, 0.16f), new Vector3(0.13f, 0.04f, 0.16f), 0.032f, new Color(0.95f, 0.85f, 0.35f));

        GameObject root = BuildQuadrupedBase("Creature_Sheep_3D", body, head, new Vector3(0f, 0.82f, 0.64f),
            0.25f, 0.38f, 0.42f, 0.068f, darkWool, darkWool);

        Transform vm = root.transform.Find("VisualModel");
        AttachCreaturePart(wool, "Creature_Sheep_WoolCoat", vm, "WoolCoat", new Vector3(0f, 0.68f, 0f));
        FinalizeCreaturePrefab(root, "Creature_Sheep_3D");
    }

    private static void BuildPigRig()
    {
        Color pink = new Color(0.95f, 0.69f, 0.71f);
        Color pinkBelly = new Color(0.98f, 0.78f, 0.79f);
        Color snoutCol = new Color(0.88f, 0.50f, 0.56f);
        Color hoof = new Color(0.24f, 0.18f, 0.16f);

        var body = new ObjMeshWriter();
        body.SetMaterial("PigBody", pink);
        // Sculpted plump pig barrel, shoulders, hams & connected leg sockets
        body.AddOrganicLump(new Vector3(0f, 0.54f, 0.02f), new Vector3(0.36f, 0.30f, 0.58f), 421, 0.025f);
        body.AddOrganicLump(new Vector3(0f, 0.55f, 0.34f), new Vector3(0.32f, 0.28f, 0.24f), 425, 0.02f);
        body.AddOrganicLump(new Vector3(0f, 0.54f, -0.36f), new Vector3(0.33f, 0.29f, 0.25f), 426, 0.02f);
        // Smooth shoulder & ham cuffs embracing short legs
        body.AddOrganicLump(new Vector3(-0.21f, 0.40f, 0.34f), new Vector3(0.11f, 0.14f, 0.12f), 427, 0.02f);
        body.AddOrganicLump(new Vector3(0.21f, 0.40f, 0.34f), new Vector3(0.11f, 0.14f, 0.12f), 428, 0.02f);
        body.AddOrganicLump(new Vector3(-0.21f, 0.40f, -0.34f), new Vector3(0.12f, 0.15f, 0.13f), 429, 0.02f);
        body.AddOrganicLump(new Vector3(0.21f, 0.40f, -0.34f), new Vector3(0.12f, 0.15f, 0.13f), 430, 0.02f);
        // Thick short neck bridging torso to pig head seamlessly
        body.AddSmoothCapsule(new Vector3(0f, 0.54f, 0.40f), new Vector3(0f, 0.60f, 0.60f), 0.20f, 0.17f, 14, 3);
        body.SetMaterial("PigBelly", pinkBelly);
        body.AddOrganicLump(new Vector3(0f, 0.38f, 0.0f), new Vector3(0.26f, 0.12f, 0.42f), 433, 0.02f);
        // Curly coiled tail on rump
        body.SetMaterial("PigBody", pink);
        body.AddTorus(new Vector3(0f, 0.62f, -0.60f), 0.055f, 0.018f, 10, 6, new Vector3(90f, 0f, 0f));

        var head = new ObjMeshWriter();
        head.SetMaterial("PigHead", pink);
        head.AddOrganicLump(new Vector3(0f, 0.01f, 0.04f), new Vector3(0.22f, 0.21f, 0.23f), 422, 0.025f);
        // Plump pig jowls
        head.AddOrganicLump(new Vector3(-0.14f, -0.05f, 0.08f), new Vector3(0.09f, 0.08f, 0.09f), 434, 0.02f);
        head.AddOrganicLump(new Vector3(0.14f, -0.05f, 0.08f), new Vector3(0.09f, 0.08f, 0.09f), 435, 0.02f);
        // Floppy forward-tilted pig ears
        head.AddSmoothCapsule(new Vector3(-0.14f, 0.14f, -0.02f), new Vector3(-0.22f, 0.18f, 0.11f), 0.058f, 0.022f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.14f, 0.14f, -0.02f), new Vector3(0.22f, 0.18f, 0.11f), 0.058f, 0.022f, 10, 2);
        // Sculpted flat pink snout disk + dark nostrils
        head.SetMaterial("PigSnout", snoutCol);
        head.AddSmoothCapsule(new Vector3(0f, -0.04f, 0.18f), new Vector3(0f, -0.05f, 0.31f), 0.115f, 0.098f, 16, 3);
        head.SetMaterial("PigNostrils", hoof);
        head.AddOrganicLump(new Vector3(-0.040f, -0.045f, 0.355f), new Vector3(0.022f, 0.024f, 0.016f), 436, 0.008f);
        head.AddOrganicLump(new Vector3(0.040f, -0.045f, 0.355f), new Vector3(0.022f, 0.024f, 0.016f), 437, 0.008f);
        // Proud crisp white-and-black Pig eyes!
        AddDetailedEyes(head, new Vector3(-0.155f, 0.055f, 0.17f), new Vector3(0.155f, 0.055f, 0.17f), 0.036f, Color.black);

        SaveQuadrupedRig("Creature_Pig_3D", body, head, new Vector3(0f, 0.62f, 0.60f),
            0.22f, 0.34f, 0.36f, 0.066f, pink, hoof);
    }

    private static void BuildBoarRig()
    {
        Color bristle = new Color(0.27f, 0.19f, 0.14f);
        Color crest = new Color(0.15f, 0.11f, 0.09f);
        Color tusk = new Color(0.95f, 0.90f, 0.78f);
        Color snoutCol = new Color(0.42f, 0.29f, 0.25f);

        var body = new ObjMeshWriter();
        body.SetMaterial("BoarHide", bristle);
        // Muscular thick wild boar front-heavy barrel, hams & connected leg cuffs
        body.AddOrganicLump(new Vector3(0f, 0.63f, 0.02f), new Vector3(0.38f, 0.33f, 0.64f), 431, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 0.68f, 0.36f), new Vector3(0.38f, 0.35f, 0.30f), 438, 0.03f); // Heavy muscular shoulders
        body.AddOrganicLump(new Vector3(0f, 0.60f, -0.40f), new Vector3(0.32f, 0.28f, 0.26f), 439, 0.025f);
        body.AddOrganicLump(new Vector3(-0.23f, 0.46f, 0.38f), new Vector3(0.12f, 0.16f, 0.14f), 440, 0.02f);
        body.AddOrganicLump(new Vector3(0.23f, 0.46f, 0.38f), new Vector3(0.12f, 0.16f, 0.14f), 441, 0.02f);
        body.AddOrganicLump(new Vector3(-0.22f, 0.46f, -0.38f), new Vector3(0.12f, 0.16f, 0.14f), 442, 0.02f);
        body.AddOrganicLump(new Vector3(0.22f, 0.46f, -0.38f), new Vector3(0.12f, 0.16f, 0.14f), 443, 0.02f);
        // Thick muscular boar neck bridging chest to head
        body.AddSmoothCapsule(new Vector3(0f, 0.65f, 0.44f), new Vector3(0f, 0.70f, 0.68f), 0.23f, 0.20f, 14, 3);
        // Sleek sculpted dark coarse hair crest along spine (NO jagged spikes!) & tufted tail
        body.SetMaterial("BoarRidge", crest);
        body.AddSmoothCapsule(new Vector3(0f, 0.96f, 0.48f), new Vector3(0f, 0.92f, 0.02f), 0.075f, 0.055f, 10, 3);
        body.AddSmoothCapsule(new Vector3(0f, 0.90f, 0.02f), new Vector3(0f, 0.80f, -0.42f), 0.052f, 0.028f, 10, 2);
        body.AddSmoothCapsule(new Vector3(0f, 0.68f, -0.62f), new Vector3(0f, 0.42f, -0.74f), 0.028f, 0.018f, 8, 2);
        body.AddOrganicLump(new Vector3(0f, 0.38f, -0.76f), new Vector3(0.048f, 0.072f, 0.048f), 444, 0.04f);

        var head = new ObjMeshWriter();
        head.SetMaterial("BoarHead", bristle);
        head.AddOrganicLump(new Vector3(0f, 0.01f, 0.04f), new Vector3(0.24f, 0.22f, 0.26f), 432, 0.03f);
        head.AddOrganicLump(new Vector3(-0.15f, -0.05f, 0.08f), new Vector3(0.10f, 0.09f, 0.10f), 445, 0.025f);
        head.AddOrganicLump(new Vector3(0.15f, -0.05f, 0.08f), new Vector3(0.10f, 0.09f, 0.10f), 446, 0.025f);
        // Tufted boar ears
        head.AddSmoothCapsule(new Vector3(-0.15f, 0.16f, -0.03f), new Vector3(-0.22f, 0.28f, 0.02f), 0.052f, 0.018f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.15f, 0.16f, -0.03f), new Vector3(0.22f, 0.28f, 0.02f), 0.052f, 0.018f, 10, 2);
        // Broad wild snout + nostrils
        head.SetMaterial("BoarSnout", snoutCol);
        head.AddSmoothCapsule(new Vector3(0f, -0.04f, 0.18f), new Vector3(0f, -0.06f, 0.35f), 0.125f, 0.096f, 14, 3);
        head.SetMaterial("BoarRidge", crest);
        head.AddOrganicLump(new Vector3(-0.042f, -0.055f, 0.39f), new Vector3(0.022f, 0.024f, 0.018f), 447, 0.01f);
        head.AddOrganicLump(new Vector3(0.042f, -0.055f, 0.39f), new Vector3(0.022f, 0.024f, 0.018f), 448, 0.01f);
        // Sculpted curved ivory tusks arching up from lower snout!
        head.SetMaterial("BoarTusks", tusk);
        head.AddSmoothCapsule(new Vector3(-0.11f, -0.08f, 0.25f), new Vector3(-0.18f, 0.02f, 0.33f), 0.030f, 0.020f, 8, 2);
        head.AddSmoothCapsule(new Vector3(-0.18f, 0.02f, 0.33f), new Vector3(-0.16f, 0.14f, 0.31f), 0.020f, 0.008f, 8, 2);
        head.AddSmoothCapsule(new Vector3(0.11f, -0.08f, 0.25f), new Vector3(0.18f, 0.02f, 0.33f), 0.030f, 0.020f, 8, 2);
        head.AddSmoothCapsule(new Vector3(0.18f, 0.02f, 0.33f), new Vector3(0.16f, 0.14f, 0.31f), 0.020f, 0.008f, 8, 2);
        // Fierce white + crimson Boar eyes!
        AddDetailedEyes(head, new Vector3(-0.165f, 0.065f, 0.18f), new Vector3(0.165f, 0.065f, 0.18f), 0.036f, new Color(0.85f, 0.18f, 0.14f));

        SaveQuadrupedRig("Creature_Boar_3D", body, head, new Vector3(0f, 0.72f, 0.70f),
            0.24f, 0.40f, 0.42f, 0.078f, bristle, crest);
    }

    private static void BuildDeerRig()
    {
        Color russet = new Color(0.64f, 0.39f, 0.21f);
        Color russetDark = new Color(0.46f, 0.27f, 0.14f);
        Color cream = new Color(0.94f, 0.89f, 0.78f);
        Color antler = new Color(0.86f, 0.80f, 0.65f);
        Color hoof = new Color(0.16f, 0.13f, 0.11f);

        var body = new ObjMeshWriter();
        body.SetMaterial("DeerCoat", russet);
        // Sculpted stag chest, slender waist, arched spine & rounded hindquarters (~1.14m back height)
        body.AddOrganicLump(new Vector3(0f, 1.04f, 0.04f), new Vector3(0.28f, 0.29f, 0.76f), 435, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 1.08f, 0.44f), new Vector3(0.26f, 0.28f, 0.30f), 436, 0.02f);
        body.AddOrganicLump(new Vector3(0f, 1.05f, -0.46f), new Vector3(0.25f, 0.26f, 0.28f), 437, 0.02f);
        // Muscular shoulders & haunches embracing slender legs (zero floating gap)
        body.AddOrganicLump(new Vector3(-0.18f, 0.84f, 0.48f), new Vector3(0.10f, 0.18f, 0.13f), 438, 0.02f);
        body.AddOrganicLump(new Vector3(0.18f, 0.84f, 0.48f), new Vector3(0.10f, 0.18f, 0.13f), 439, 0.02f);
        body.AddOrganicLump(new Vector3(-0.18f, 0.84f, -0.48f), new Vector3(0.11f, 0.20f, 0.14f), 440, 0.02f);
        body.AddOrganicLump(new Vector3(0.18f, 0.84f, -0.48f), new Vector3(0.11f, 0.20f, 0.14f), 441, 0.02f);
        // Graceful arched deer neck bridging chest to head
        body.AddSmoothCapsule(new Vector3(0f, 1.08f, 0.50f), new Vector3(0f, 1.56f, 0.80f), 0.14f, 0.095f, 14, 3);
        body.SetMaterial("DeerCoatDark", russetDark);
        body.AddOrganicLump(new Vector3(0f, 1.24f, 0.02f), new Vector3(0.16f, 0.08f, 0.56f), 442, 0.03f);
        // Cream chest, belly & signature fluffy white deer tail
        body.SetMaterial("DeerBelly", cream);
        body.AddOrganicLump(new Vector3(0f, 0.90f, 0.56f), new Vector3(0.18f, 0.18f, 0.18f), 443, 0.02f);
        body.AddOrganicLump(new Vector3(0f, 0.82f, -0.02f), new Vector3(0.20f, 0.11f, 0.52f), 444, 0.03f);
        body.AddSmoothCapsule(new Vector3(0f, 1.12f, -0.70f), new Vector3(0f, 1.22f, -0.82f), 0.065f, 0.028f, 10, 2);

        var head = new ObjMeshWriter();
        head.SetMaterial("DeerHead", russet);
        head.AddOrganicLump(new Vector3(0f, 0.02f, 0.04f), new Vector3(0.145f, 0.145f, 0.22f), 445, 0.02f);
        // Tapered bridge muzzle + pale underside chin
        head.AddSmoothCapsule(new Vector3(0f, -0.01f, 0.10f), new Vector3(0f, -0.055f, 0.30f), 0.088f, 0.052f, 12, 3);
        head.SetMaterial("DeerBelly", cream);
        head.AddOrganicLump(new Vector3(0f, -0.075f, 0.20f), new Vector3(0.062f, 0.036f, 0.10f), 446, 0.015f);
        head.SetMaterial("DeerNose", hoof);
        head.AddOrganicLump(new Vector3(0f, -0.045f, 0.335f), new Vector3(0.045f, 0.036f, 0.042f), 447, 0.015f);
        // Sculpted upright cupped ears (tan outside, warm pink inside)
        head.SetMaterial("DeerCoat", russet);
        head.AddSmoothCapsule(new Vector3(-0.11f, 0.11f, -0.06f), new Vector3(-0.22f, 0.28f, -0.10f), 0.048f, 0.018f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.11f, 0.11f, -0.06f), new Vector3(0.22f, 0.28f, -0.10f), 0.048f, 0.018f, 10, 2);
        // Multi-tine noble stag antlers
        head.SetMaterial("DeerAntlers", antler);
        head.AddSmoothCapsule(new Vector3(-0.08f, 0.15f, 0.0f), new Vector3(-0.20f, 0.46f, -0.04f), 0.026f, 0.014f, 8, 2);
        head.AddSmoothCapsule(new Vector3(0.08f, 0.15f, 0.0f), new Vector3(0.20f, 0.46f, -0.04f), 0.026f, 0.014f, 8, 2);
        head.AddSmoothCapsule(new Vector3(-0.14f, 0.28f, -0.01f), new Vector3(-0.24f, 0.42f, 0.12f), 0.018f, 0.008f, 7, 2);
        head.AddSmoothCapsule(new Vector3(0.14f, 0.28f, -0.01f), new Vector3(0.24f, 0.42f, 0.12f), 0.018f, 0.008f, 7, 2);
        head.AddSmoothCapsule(new Vector3(-0.18f, 0.38f, -0.03f), new Vector3(-0.30f, 0.54f, 0.02f), 0.015f, 0.007f, 7, 2);
        head.AddSmoothCapsule(new Vector3(0.18f, 0.38f, -0.03f), new Vector3(0.30f, 0.54f, 0.02f), 0.015f, 0.007f, 7, 2);
        // Proud crisp white-and-black Deer eyes!
        AddDetailedEyes(head, new Vector3(-0.125f, 0.052f, 0.145f), new Vector3(0.125f, 0.052f, 0.145f), 0.034f, Color.black);

        SaveQuadrupedRig("Creature_Deer_3D", body, head, new Vector3(0f, 1.60f, 0.86f),
            0.185f, 0.48f, 0.80f, 0.054f, russet, hoof);
    }

    private static void BuildRabbitRig()
    {
        // Warm sandy Desert Hare / Cottontail palette matching Desert Island Biome
        Color fur = new Color(0.78f, 0.65f, 0.46f);
        Color belly = new Color(0.96f, 0.94f, 0.89f);
        Color earInner = new Color(0.90f, 0.62f, 0.65f);

        var body = new ObjMeshWriter();
        body.SetMaterial("RabbitFur", fur);
        body.AddOrganicLump(new Vector3(0f, 0.24f, 0.02f), new Vector3(0.17f, 0.16f, 0.27f), 446, 0.04f);
        // Rounded desert hare hind haunches
        body.AddOrganicLump(new Vector3(-0.10f, 0.20f, -0.14f), new Vector3(0.08f, 0.11f, 0.12f), 447, 0.03f);
        body.AddOrganicLump(new Vector3(0.10f, 0.20f, -0.14f), new Vector3(0.08f, 0.11f, 0.12f), 448, 0.03f);
        body.SetMaterial("RabbitCotton", belly);
        body.AddOrganicLump(new Vector3(0f, 0.26f, -0.28f), new Vector3(0.088f, 0.088f, 0.088f), 449, 0.06f);
        body.AddOrganicLump(new Vector3(0f, 0.17f, 0.08f), new Vector3(0.12f, 0.09f, 0.18f), 450, 0.03f);

        var head = new ObjMeshWriter();
        head.SetMaterial("RabbitHead", fur);
        head.AddOrganicLump(new Vector3(0f, 0f, 0.02f), new Vector3(0.12f, 0.11f, 0.135f), 451, 0.03f);
        // Fluffy rabbit cheeks
        head.AddOrganicLump(new Vector3(-0.075f, -0.025f, 0.075f), new Vector3(0.055f, 0.048f, 0.055f), 452, 0.02f);
        head.AddOrganicLump(new Vector3(0.075f, -0.025f, 0.075f), new Vector3(0.055f, 0.048f, 0.055f), 453, 0.02f);
        // Long tan outer ears framing pink inner ears cleanly!
        head.AddSmoothCapsule(new Vector3(-0.058f, 0.09f, -0.03f), new Vector3(-0.095f, 0.36f, -0.09f), 0.042f, 0.022f, 12, 3);
        head.AddSmoothCapsule(new Vector3(0.058f, 0.09f, -0.03f), new Vector3(0.095f, 0.36f, -0.09f), 0.042f, 0.022f, 12, 3);

        head.SetMaterial("RabbitEarInner", earInner);
        head.AddSmoothCapsule(new Vector3(-0.055f, 0.11f, -0.006f), new Vector3(-0.090f, 0.34f, -0.065f), 0.024f, 0.014f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.055f, 0.11f, -0.006f), new Vector3(0.090f, 0.34f, -0.065f), 0.024f, 0.014f, 10, 2);

        head.SetMaterial("RabbitNose", earInner);
        head.AddOrganicLump(new Vector3(0f, -0.015f, 0.145f), new Vector3(0.028f, 0.022f, 0.025f), 454, 0.02f);
        // Proud unmistakable dark Rabbit Eyes + white sclera catchlight!
        AddDetailedEyes(head, new Vector3(-0.095f, 0.038f, 0.088f), new Vector3(0.095f, 0.038f, 0.088f), 0.028f, new Color(0.08f, 0.06f, 0.06f));

        SaveQuadrupedRig("Creature_Rabbit_3D", body, head, new Vector3(0f, 0.36f, 0.24f),
            0.105f, 0.15f, 0.16f, 0.038f, fur, belly);
    }

    private static void BuildHorseRig()
    {
        Color chestnut = new Color(0.50f, 0.29f, 0.15f);
        Color chestnutLight = new Color(0.62f, 0.38f, 0.20f);
        Color mane = new Color(0.12f, 0.08f, 0.06f);
        Color leather = new Color(0.30f, 0.16f, 0.08f);
        Color brass = new Color(0.84f, 0.68f, 0.22f);

        var body = new ObjMeshWriter();
        body.SetMaterial("HorseCoat", chestnut);
        // Sculpted muscular equine torso, broad chest, high withers, smooth barrel & croup (~1.48m back)
        body.AddOrganicLump(new Vector3(0f, 1.16f, 0.02f), new Vector3(0.37f, 0.37f, 0.94f), 441, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 1.24f, 0.50f), new Vector3(0.35f, 0.36f, 0.36f), 462, 0.025f);
        body.AddOrganicLump(new Vector3(0f, 1.20f, -0.52f), new Vector3(0.34f, 0.34f, 0.36f), 463, 0.025f);
        // Muscular shoulder & stifle joints smoothly embracing legs
        body.AddOrganicLump(new Vector3(-0.24f, 0.94f, 0.58f), new Vector3(0.13f, 0.24f, 0.16f), 464, 0.02f);
        body.AddOrganicLump(new Vector3(0.24f, 0.94f, 0.58f), new Vector3(0.13f, 0.24f, 0.16f), 465, 0.02f);
        body.AddOrganicLump(new Vector3(-0.24f, 0.94f, -0.58f), new Vector3(0.14f, 0.26f, 0.18f), 466, 0.02f);
        body.AddOrganicLump(new Vector3(0.24f, 0.94f, -0.58f), new Vector3(0.14f, 0.26f, 0.18f), 467, 0.02f);
        // Muscular curved equine neck rising to poll
        body.AddSmoothCapsule(new Vector3(0f, 1.28f, 0.58f), new Vector3(0f, 1.88f, 0.98f), 0.21f, 0.14f, 16, 4);
        // Flowing mane along neck crest
        body.SetMaterial("HorseMane", mane);
        for (int m = 0; m < 5; m++)
        {
            float t = m / 4f;
            body.AddOrganicLump(new Vector3(0f, Mathf.Lerp(1.46f, 1.94f, t), Mathf.Lerp(0.46f, 0.88f, t)),
                new Vector3(0.065f, 0.12f, 0.13f), 444 + m, 0.06f);
        }
        // Thick flowing dark tail from croup
        body.AddSmoothCapsule(new Vector3(0f, 1.26f, -0.84f), new Vector3(0f, 1.06f, -1.04f), 0.068f, 0.055f, 12, 2);
        body.AddSmoothCapsule(new Vector3(0f, 1.06f, -1.04f), new Vector3(0f, 0.52f, -1.14f), 0.062f, 0.024f, 12, 3);
        // Crafted Leather Riding Saddle + girth + side stirrup straps!
        body.SetMaterial("HorseSaddle", leather);
        body.AddOrganicLump(new Vector3(0f, 1.50f, 0.02f), new Vector3(0.32f, 0.09f, 0.34f), 443, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 1.56f, -0.20f), new Vector3(0.26f, 0.08f, 0.10f), 468, 0.02f); // Cantle
        body.AddOrganicLump(new Vector3(0f, 1.56f, 0.22f), new Vector3(0.24f, 0.07f, 0.09f), 469, 0.02f);  // Pommel
        body.AddSmoothCapsule(new Vector3(-0.34f, 1.42f, 0.02f), new Vector3(-0.39f, 0.96f, 0.05f), 0.022f, 0.018f, 8, 2);
        body.AddSmoothCapsule(new Vector3(0.34f, 1.42f, 0.02f), new Vector3(0.39f, 0.96f, 0.05f), 0.022f, 0.018f, 8, 2);
        body.SetMaterial("HorseBrass", brass);
        body.AddTransformedBox(new Vector3(-0.39f, 0.93f, 0.05f), new Vector3(0.06f, 0.07f, 0.11f), Vector3.zero);
        body.AddTransformedBox(new Vector3(0.39f, 0.93f, 0.05f), new Vector3(0.06f, 0.07f, 0.11f), Vector3.zero);

        var head = new ObjMeshWriter();
        head.SetMaterial("HorseHead", chestnut);
        head.AddOrganicLump(new Vector3(0f, 0.02f, 0.04f), new Vector3(0.17f, 0.18f, 0.24f), 442, 0.03f);
        head.AddSmoothCapsule(new Vector3(0f, -0.02f, 0.10f), new Vector3(0f, -0.14f, 0.38f), 0.125f, 0.082f, 14, 3);
        head.SetMaterial("HorseBlaze", chestnutLight);
        head.AddOrganicLump(new Vector3(0f, 0.04f, 0.18f), new Vector3(0.048f, 0.06f, 0.16f), 470, 0.015f);
        // Dark equine muzzle & nostrils
        head.SetMaterial("HorseMane", mane);
        head.AddOrganicLump(new Vector3(-0.045f, -0.12f, 0.41f), new Vector3(0.022f, 0.020f, 0.020f), 471, 0.01f);
        head.AddOrganicLump(new Vector3(0.045f, -0.12f, 0.41f), new Vector3(0.022f, 0.020f, 0.020f), 472, 0.01f);
        head.AddOrganicLump(new Vector3(0f, 0.16f, -0.04f), new Vector3(0.065f, 0.08f, 0.10f), 473, 0.04f); // Forelock
        // Alert upright horse ears
        head.SetMaterial("HorseHead", chestnut);
        head.AddSmoothCapsule(new Vector3(-0.10f, 0.15f, -0.06f), new Vector3(-0.13f, 0.32f, -0.05f), 0.042f, 0.014f, 10, 2);
        head.AddSmoothCapsule(new Vector3(0.10f, 0.15f, -0.06f), new Vector3(0.13f, 0.32f, -0.05f), 0.042f, 0.014f, 10, 2);
        // Leather bridle straps
        head.SetMaterial("HorseBridle", leather);
        head.AddSmoothCapsule(new Vector3(-0.13f, -0.06f, 0.18f), new Vector3(0.13f, -0.06f, 0.18f), 0.018f, 0.018f, 8, 2);
        head.AddSmoothCapsule(new Vector3(-0.11f, -0.11f, 0.30f), new Vector3(0.11f, -0.11f, 0.30f), 0.016f, 0.016f, 8, 2);
        // Clear detailed eyes!
        AddDetailedEyes(head, new Vector3(-0.145f, 0.05f, 0.12f), new Vector3(0.145f, 0.05f, 0.12f), 0.036f, Color.black);

        SaveQuadrupedRig("Creature_Horse_3D", body, head, new Vector3(0f, 1.92f, 1.06f),
            0.25f, 0.60f, 0.90f, 0.076f, chestnut, mane);
    }

    private static void BuildCamelRig()
    {
        Color sand = new Color(0.79f, 0.65f, 0.41f);
        Color bag = new Color(0.44f, 0.27f, 0.14f);

        var body = new ObjMeshWriter();
        body.SetMaterial("CamelSand", sand);
        body.AddOrganicLump(new Vector3(0f, 1.18f, 0f), new Vector3(0.40f, 0.36f, 0.92f), 451, 0.05f);
        body.AddOrganicLump(new Vector3(0f, 1.64f, -0.06f), new Vector3(0.28f, 0.28f, 0.38f), 452, 0.08f); // Hump
        body.AddSmoothCapsule(new Vector3(0f, 1.24f, 0.62f), new Vector3(0f, 1.78f, 0.96f), 0.15f, 0.105f, 14, 3); // Neck
        body.SetMaterial("CargoBags", bag);
        body.AddOrganicLump(new Vector3(-0.46f, 1.24f, -0.18f), new Vector3(0.14f, 0.22f, 0.28f), 454, 0.06f);
        body.AddOrganicLump(new Vector3(0.46f, 1.24f, -0.18f), new Vector3(0.14f, 0.22f, 0.28f), 455, 0.06f);

        var head = new ObjMeshWriter();
        head.SetMaterial("CamelHead", sand);
        head.AddOrganicLump(new Vector3(0f, 0f, 0.06f), new Vector3(0.17f, 0.16f, 0.29f), 453, 0.05f);
        head.SetMaterial("Bridle", bag);
        head.AddTransformedBox(new Vector3(0f, -0.01f, 0.14f), new Vector3(0.24f, 0.06f, 0.10f), Vector3.zero);
        AddEyes(head, new Vector3(-0.12f, 0.04f, 0.08f), new Vector3(0.12f, 0.04f, 0.08f), 0.032f, Color.black);

        SaveQuadrupedRig("Creature_Camel_3D", body, head, new Vector3(0f, 1.84f, 1.08f),
            0.26f, 0.64f, 0.94f, 0.085f, sand, bag);
    }

    // ─── F.2 : PREDATORS, BIOME HAZARDS, BIRDS & CAVE HORROR ─────────────────

    private static void BuildWolfRig()
    {
        Color fur = new Color(0.50f, 0.52f, 0.57f);
        Color chestFur = new Color(0.76f, 0.78f, 0.82f);
        Color dark = new Color(0.24f, 0.26f, 0.30f);
        Color noseDark = new Color(0.11f, 0.10f, 0.12f);

        var body = new ObjMeshWriter();
        body.SetMaterial("WolfFur", fur);
        // Sculpted lean timber wolf chest, spine, tucked belly & strong haunches (~0.82m back height)
        body.AddOrganicLump(new Vector3(0f, 0.72f, 0.04f), new Vector3(0.24f, 0.23f, 0.66f), 461, 0.03f);
        body.AddOrganicLump(new Vector3(0f, 0.76f, 0.40f), new Vector3(0.25f, 0.25f, 0.28f), 474, 0.025f);
        body.AddOrganicLump(new Vector3(0f, 0.73f, -0.42f), new Vector3(0.22f, 0.22f, 0.26f), 475, 0.025f);
        // Muscular shoulders & hips smoothly connecting legs (zero floating!)
        body.AddOrganicLump(new Vector3(-0.16f, 0.58f, 0.42f), new Vector3(0.095f, 0.16f, 0.12f), 476, 0.02f);
        body.AddOrganicLump(new Vector3(0.16f, 0.58f, 0.42f), new Vector3(0.095f, 0.16f, 0.12f), 477, 0.02f);
        body.AddOrganicLump(new Vector3(-0.16f, 0.58f, -0.42f), new Vector3(0.105f, 0.17f, 0.13f), 478, 0.02f);
        body.AddOrganicLump(new Vector3(0.16f, 0.58f, -0.42f), new Vector3(0.105f, 0.17f, 0.13f), 479, 0.02f);
        // Thick muscular wolf neck bridging to head + pale chest ruff
        body.AddSmoothCapsule(new Vector3(0f, 0.76f, 0.46f), new Vector3(0f, 0.94f, 0.74f), 0.165f, 0.13f, 14, 3);
        body.SetMaterial("WolfChestRuff", chestFur);
        body.AddOrganicLump(new Vector3(0f, 0.72f, 0.62f), new Vector3(0.18f, 0.18f, 0.16f), 480, 0.03f);
        // Dark saddle stripe + lush curved bushy wolf tail
        body.SetMaterial("WolfDark", dark);
        body.AddOrganicLump(new Vector3(0f, 0.92f, 0.02f), new Vector3(0.14f, 0.07f, 0.50f), 485, 0.03f);
        body.AddSmoothCapsule(new Vector3(0f, 0.74f, -0.64f), new Vector3(0f, 0.60f, -0.92f), 0.075f, 0.055f, 10, 2);
        body.AddSmoothCapsule(new Vector3(0f, 0.60f, -0.92f), new Vector3(0f, 0.40f, -1.06f), 0.058f, 0.022f, 10, 2);

        var head = new ObjMeshWriter();
        head.SetMaterial("WolfHead", fur);
        head.AddOrganicLump(new Vector3(0f, 0.02f, 0.02f), new Vector3(0.17f, 0.16f, 0.21f), 462, 0.025f);
        // Cheeks & tapered predatory muzzle
        head.AddOrganicLump(new Vector3(-0.11f, -0.02f, 0.06f), new Vector3(0.08f, 0.07f, 0.09f), 486, 0.02f);
        head.AddOrganicLump(new Vector3(0.11f, -0.02f, 0.06f), new Vector3(0.08f, 0.07f, 0.09f), 487, 0.02f);
        head.AddSmoothCapsule(new Vector3(0f, -0.02f, 0.10f), new Vector3(0f, -0.05f, 0.30f), 0.095f, 0.052f, 12, 3);
        head.SetMaterial("WolfChestRuff", chestFur);
        head.AddOrganicLump(new Vector3(0f, -0.068f, 0.20f), new Vector3(0.065f, 0.032f, 0.10f), 488, 0.015f);
        head.SetMaterial("WolfNose", noseDark);
        head.AddOrganicLump(new Vector3(0f, -0.04f, 0.34f), new Vector3(0.042f, 0.032f, 0.040f), 489, 0.015f);
        // Alert pointed wolf ears
        head.SetMaterial("WolfDark", dark);
        head.AddSmoothCapsule(new Vector3(-0.10f, 0.13f, -0.04f), new Vector3(-0.14f, 0.29f, -0.03f), 0.045f, 0.012f, 8, 2);
        head.AddSmoothCapsule(new Vector3(0.10f, 0.13f, -0.04f), new Vector3(0.14f, 0.29f, -0.03f), 0.045f, 0.012f, 8, 2);
        // Proud crisp amber-white Wolf eyes cleanly outside skull!
        AddDetailedEyes(head, new Vector3(-0.12f, 0.048f, 0.14f), new Vector3(0.12f, 0.048f, 0.14f), 0.032f, new Color(0.95f, 0.70f, 0.12f));

        SaveQuadrupedRig("Creature_Wolf_3D", body, head, new Vector3(0f, 0.96f, 0.78f),
            0.165f, 0.44f, 0.56f, 0.054f, fur, dark);
    }

    private static void BuildBearRig(string assetName, Color coat, Color trim, float scaleMul)
    {
        Color muzzleCoat = Color.Lerp(coat, new Color(0.76f, 0.64f, 0.50f), 0.42f);
        Color noseDark = new Color(0.11f, 0.10f, 0.11f);

        var body = new ObjMeshWriter();
        body.SetMaterial("BearFur", coat);
        // Massive anatomical bear torso, signature shoulder hump, broad rump & muscular leg cuffs (zero gaps!)
        body.AddOrganicLump(new Vector3(0f, 0.96f, 0f), new Vector3(0.54f * scaleMul, 0.48f * scaleMul, 0.88f * scaleMul), 471, 0.04f);
        body.AddOrganicLump(new Vector3(0f, 1.12f, 0.46f * scaleMul), new Vector3(0.46f * scaleMul, 0.40f * scaleMul, 0.42f * scaleMul), 472, 0.04f);
        body.AddOrganicLump(new Vector3(0f, 0.96f, -0.52f * scaleMul), new Vector3(0.48f * scaleMul, 0.44f * scaleMul, 0.40f * scaleMul), 490, 0.04f);
        // Thick bear shoulder & hip cuffs connecting heavy legs cleanly to body
        body.AddOrganicLump(new Vector3(-0.34f * scaleMul, 0.68f, 0.54f * scaleMul), new Vector3(0.19f * scaleMul, 0.26f, 0.21f * scaleMul), 491, 0.03f);
        body.AddOrganicLump(new Vector3(0.34f * scaleMul, 0.68f, 0.54f * scaleMul), new Vector3(0.19f * scaleMul, 0.26f, 0.21f * scaleMul), 492, 0.03f);
        body.AddOrganicLump(new Vector3(-0.34f * scaleMul, 0.68f, -0.54f * scaleMul), new Vector3(0.20f * scaleMul, 0.27f, 0.22f * scaleMul), 493, 0.03f);
        body.AddOrganicLump(new Vector3(0.34f * scaleMul, 0.68f, -0.54f * scaleMul), new Vector3(0.20f * scaleMul, 0.27f, 0.22f * scaleMul), 494, 0.03f);
        // Massive neck bridging shoulder hump cleanly to bear skull
        body.AddSmoothCapsule(new Vector3(0f, 1.06f, 0.56f * scaleMul), new Vector3(0f, 1.16f, 0.90f * scaleMul), 0.30f * scaleMul, 0.25f * scaleMul, 16, 3);
        body.SetMaterial("BearTail", trim);
        body.AddOrganicLump(new Vector3(0f, 0.98f, -0.88f * scaleMul), new Vector3(0.13f, 0.13f, 0.13f), 473, 0.05f);

        var head = new ObjMeshWriter();
        head.SetMaterial("BearHead", coat);
        head.AddOrganicLump(new Vector3(0f, 0.02f, 0.04f), new Vector3(0.31f * scaleMul, 0.29f * scaleMul, 0.31f * scaleMul), 474, 0.03f);
        head.AddOrganicLump(new Vector3(-0.18f * scaleMul, -0.04f, 0.08f), new Vector3(0.13f * scaleMul, 0.12f * scaleMul, 0.13f * scaleMul), 495, 0.025f);
        head.AddOrganicLump(new Vector3(0.18f * scaleMul, -0.04f, 0.08f), new Vector3(0.13f * scaleMul, 0.12f * scaleMul, 0.13f * scaleMul), 496, 0.025f);
        // Fuzzy rounded bear ears
        head.AddOrganicLump(new Vector3(-0.22f * scaleMul, 0.24f, -0.04f), new Vector3(0.085f, 0.085f, 0.055f), 475, 0.03f);
        head.AddOrganicLump(new Vector3(0.22f * scaleMul, 0.24f, -0.04f), new Vector3(0.085f, 0.085f, 0.055f), 476, 0.03f);
        // Sculpted bear muzzle + nostrils
        head.SetMaterial("BearMuzzle", muzzleCoat);
        head.AddSmoothCapsule(new Vector3(0f, -0.04f, 0.14f), new Vector3(0f, -0.06f, 0.34f * scaleMul), 0.16f * scaleMul, 0.11f * scaleMul, 14, 3);
        head.SetMaterial("BearNose", noseDark);
        head.AddOrganicLump(new Vector3(0f, -0.03f, 0.40f * scaleMul), new Vector3(0.072f, 0.055f, 0.055f), 477, 0.02f);
        // Proud crisp white-and-black Bear eyes cleanly outside skull!
        AddDetailedEyes(head, new Vector3(-0.19f * scaleMul, 0.075f, 0.22f * scaleMul), new Vector3(0.19f * scaleMul, 0.075f, 0.22f * scaleMul), 0.040f, Color.black);

        SaveQuadrupedRig(assetName, body, head, new Vector3(0f, 1.18f, 0.94f * scaleMul),
            0.35f * scaleMul, 0.56f * scaleMul, 0.58f * scaleMul, 0.125f * scaleMul, coat, trim);
    }

    private static void BuildDesertLionRig()
    {
        Color tawny = new Color(0.84f, 0.65f, 0.30f);
        Color mane = new Color(0.46f, 0.26f, 0.11f);

        var body = new ObjMeshWriter();
        body.SetMaterial("LionCoat", tawny);
        body.AddOrganicLump(new Vector3(0f, 0.70f, 0f), new Vector3(0.32f, 0.28f, 0.72f), 481, 0.06f);
        body.AddCylinder(new Vector3(0f, 0.66f, -0.82f), 0.03f, 0.02f, 0.64f, 6, new Vector3(-54f, 0f, 0f));
        body.SetMaterial("LionMane", mane);
        body.AddOrganicLump(new Vector3(0f, 0.84f, 0.56f), new Vector3(0.38f, 0.36f, 0.26f), 482, 0.18f);

        var head = new ObjMeshWriter();
        head.SetMaterial("LionHead", tawny);
        head.AddOrganicLump(new Vector3(0f, 0f, 0.04f), new Vector3(0.22f, 0.20f, 0.24f), 483, 0.06f);
        head.SetMaterial("LionManeRing", mane);
        head.AddOrganicLump(new Vector3(0f, 0.02f, -0.10f), new Vector3(0.30f, 0.30f, 0.16f), 484, 0.20f);
        AddEyes(head, new Vector3(-0.12f, 0.04f, 0.18f), new Vector3(0.12f, 0.04f, 0.18f), 0.034f, new Color(0.95f, 0.68f, 0.12f));

        SaveQuadrupedRig("Creature_DesertLion_3D", body, head, new Vector3(0f, 0.86f, 0.80f),
            0.22f, 0.52f, 0.48f, 0.075f, tawny, mane);
    }

    private static void BuildHyenaRig()
    {
        Color coat = new Color(0.66f, 0.54f, 0.35f);
        Color spot = new Color(0.24f, 0.18f, 0.12f);

        var body = new ObjMeshWriter();
        body.SetMaterial("HyenaHide", coat);
        body.AddOrganicLump(new Vector3(0f, 0.56f, 0f), new Vector3(0.23f, 0.22f, 0.56f), 491, 0.08f, new Vector3(8f, 0f, 0f));
        body.SetMaterial("HyenaSpot", spot);
        body.AddOrganicLump(new Vector3(0.18f, 0.58f, 0.10f), new Vector3(0.06f, 0.09f, 0.10f), 492, 0.1f);
        body.AddOrganicLump(new Vector3(-0.18f, 0.56f, -0.14f), new Vector3(0.06f, 0.09f, 0.10f), 493, 0.1f);

        var head = new ObjMeshWriter();
        head.SetMaterial("HyenaHead", spot);
        head.AddOrganicLump(new Vector3(0f, 0f, 0.02f), new Vector3(0.18f, 0.17f, 0.22f), 494, 0.06f);
        head.AddCylinder(new Vector3(-0.11f, 0.14f, -0.02f), 0.055f, 0.04f, 0.12f, 6, Vector3.zero);
        head.AddCylinder(new Vector3(0.11f, 0.14f, -0.02f), 0.055f, 0.04f, 0.12f, 6, Vector3.zero);
        AddEyes(head, new Vector3(-0.10f, 0.04f, 0.14f), new Vector3(0.10f, 0.04f, 0.14f), 0.030f, new Color(0.95f, 0.58f, 0.15f));

        SaveQuadrupedRig("Creature_Hyena_3D", body, head, new Vector3(0f, 0.70f, 0.62f),
            0.15f, 0.40f, 0.38f, 0.055f, coat, spot);
    }

    private static void BuildScorpionRig()
    {
        Color chitin = new Color(0.29f, 0.14f, 0.08f);
        Color stingerCol = new Color(0.84f, 0.20f, 0.12f);

        var body = new ObjMeshWriter();
        body.SetMaterial("ChitinArmor", chitin);
        body.AddOrganicLump(new Vector3(0f, 0.24f, 0f), new Vector3(0.28f, 0.14f, 0.44f), 501, 0.10f);
        // Giant twin pincer claws
        body.AddCylinder(new Vector3(-0.34f, 0.24f, 0.44f), 0.07f, 0.04f, 0.42f, 6, new Vector3(78f, -24f, 0f));
        body.AddCylinder(new Vector3(0.34f, 0.24f, 0.44f), 0.07f, 0.04f, 0.42f, 6, new Vector3(78f, 24f, 0f));
        // Segmented curving scorpion tail arch
        body.AddCylinder(new Vector3(0f, 0.38f, -0.44f), 0.09f, 0.07f, 0.30f, 7, new Vector3(-35f, 0f, 0f));
        body.AddCylinder(new Vector3(0f, 0.62f, -0.46f), 0.07f, 0.06f, 0.30f, 7, new Vector3(15f, 0f, 0f));
        body.AddCylinder(new Vector3(0f, 0.80f, -0.30f), 0.06f, 0.05f, 0.28f, 7, new Vector3(62f, 0f, 0f));
        body.SetMaterial("VenomStinger", stingerCol, stingerCol * 0.6f);
        body.AddCrystalSpire(new Vector3(0f, 0.80f, -0.14f), 0.05f, 0.20f, 5, new Vector3(110f, 0f, 0f));

        var head = new ObjMeshWriter();
        head.SetMaterial("ChitinHead", chitin);
        head.AddOrganicLump(new Vector3(0f, 0f, 0f), new Vector3(0.18f, 0.10f, 0.14f), 502, 0.08f);
        AddEyes(head, new Vector3(-0.08f, 0.03f, 0.10f), new Vector3(0.08f, 0.03f, 0.10f), 0.025f, stingerCol);

        SaveQuadrupedRig("Creature_Scorpion_3D", body, head, new Vector3(0f, 0.24f, 0.38f),
            0.34f, 0.26f, 0.28f, 0.042f, chitin, stingerCol);
    }

    private static void BuildPenguinRig()
    {
        Color black = new Color(0.12f, 0.14f, 0.18f);
        Color white = new Color(0.95f, 0.96f, 0.98f);
        Color orange = new Color(0.94f, 0.56f, 0.12f);

        var body = new ObjMeshWriter();
        body.SetMaterial("PenguinCoat", black);
        body.AddOrganicLump(new Vector3(0f, 0.42f, 0f), new Vector3(0.22f, 0.34f, 0.20f), 511, 0.06f);
        body.SetMaterial("PenguinBelly", white);
        body.AddOrganicLump(new Vector3(0f, 0.39f, 0.10f), new Vector3(0.16f, 0.27f, 0.13f), 512, 0.05f);
        body.SetMaterial("PenguinFlippers", black);
        body.AddOrganicLump(new Vector3(-0.24f, 0.44f, 0f), new Vector3(0.036f, 0.16f, 0.075f), 514, 0.03f, new Vector3(0f, 0f, -16f));
        body.AddOrganicLump(new Vector3(0.24f, 0.44f, 0f), new Vector3(0.036f, 0.16f, 0.075f), 515, 0.03f, new Vector3(0f, 0f, 16f));
        body.SetMaterial("PenguinFeet", orange);
        body.AddOrganicLump(new Vector3(-0.10f, 0.04f, 0.08f), new Vector3(0.065f, 0.028f, 0.10f), 516, 0.04f);
        body.AddOrganicLump(new Vector3(0.10f, 0.04f, 0.08f), new Vector3(0.065f, 0.028f, 0.10f), 517, 0.04f);

        var head = new ObjMeshWriter();
        head.SetMaterial("PenguinHead", black);
        head.AddOrganicLump(Vector3.zero, new Vector3(0.16f, 0.15f, 0.16f), 513, 0.04f);
        head.SetMaterial("PenguinBeak", orange);
        head.AddCrystalSpire(new Vector3(0f, -0.02f, 0.14f), 0.045f, 0.16f, 5, new Vector3(95f, 0f, 0f));
        AddEyes(head, new Vector3(-0.08f, 0.03f, 0.11f), new Vector3(0.08f, 0.03f, 0.11f), 0.026f, Color.white);

        GameObject root = new GameObject("Creature_Penguin_3D");
        GameObject vis = new GameObject("VisualModel");
        vis.transform.SetParent(root.transform, false);
        AttachCreaturePart(body, "Creature_Penguin_Body", vis.transform, "Body", Vector3.zero);
        AttachCreaturePart(head, "Creature_Penguin_Head", vis.transform, "Head", new Vector3(0f, 0.72f, 0.02f));
        FinalizeCreaturePrefab(root, "Creature_Penguin_3D");
    }

    private static void BuildBirdRig(string assetName, Color bodyCol, Color beakCol, Color wingCol, float scale)
    {
        var body = new ObjMeshWriter();
        body.SetMaterial("AvianBody", bodyCol);
        body.AddOrganicLump(Vector3.zero, new Vector3(0.14f * scale, 0.11f * scale, 0.28f * scale), 521, 0.04f);
        body.AddOrganicLump(new Vector3(0f, 0.02f * scale, -0.32f * scale), new Vector3(0.11f * scale, 0.018f * scale, 0.12f * scale), 523, 0.04f, new Vector3(12f, 0f, 0f));

        var head = new ObjMeshWriter();
        head.SetMaterial("AvianHead", bodyCol);
        head.AddOrganicLump(Vector3.zero, new Vector3(0.10f * scale, 0.10f * scale, 0.12f * scale), 522, 0.04f);
        head.SetMaterial("AvianBeak", beakCol);
        head.AddCrystalSpire(new Vector3(0f, -0.01f * scale, 0.10f * scale), 0.035f * scale, 0.12f * scale, 5, new Vector3(95f, 0f, 0f));
        AddEyes(head, new Vector3(-0.06f * scale, 0.02f * scale, 0.06f * scale), new Vector3(0.06f * scale, 0.02f * scale, 0.06f * scale), 0.018f * scale, Color.black);

        var wingL = new ObjMeshWriter();
        wingL.SetMaterial("AvianWing", wingCol);
        wingL.AddOrganicLump(new Vector3(-0.28f * scale, 0f, -0.02f * scale), new Vector3(0.30f * scale, 0.022f * scale, 0.14f * scale), 524, 0.04f, new Vector3(0f, 10f, 0f));
        wingL.AddOrganicLump(new Vector3(-0.56f * scale, 0f, -0.08f * scale), new Vector3(0.20f * scale, 0.016f * scale, 0.09f * scale), 525, 0.04f, new Vector3(0f, 18f, 0f));

        var wingR = new ObjMeshWriter();
        wingR.SetMaterial("AvianWingR", wingCol);
        wingR.AddOrganicLump(new Vector3(0.28f * scale, 0f, -0.02f * scale), new Vector3(0.30f * scale, 0.022f * scale, 0.14f * scale), 526, 0.04f, new Vector3(0f, -10f, 0f));
        wingR.AddOrganicLump(new Vector3(0.56f * scale, 0f, -0.08f * scale), new Vector3(0.20f * scale, 0.016f * scale, 0.09f * scale), 527, 0.04f, new Vector3(0f, -18f, 0f));

        GameObject root = new GameObject(assetName);
        GameObject vis = new GameObject("VisualModel");
        vis.transform.SetParent(root.transform, false);
        AttachCreaturePart(body, $"{assetName}_Body", vis.transform, "Body", Vector3.zero);
        AttachCreaturePart(head, $"{assetName}_Head", vis.transform, "Head", new Vector3(0f, 0.08f * scale, 0.28f * scale));
        AttachCreaturePart(wingL, $"{assetName}_WingL", vis.transform, "WingL", new Vector3(-0.12f * scale, 0.04f * scale, 0f));
        AttachCreaturePart(wingR, $"{assetName}_WingR", vis.transform, "WingR", new Vector3(0.12f * scale, 0.04f * scale, 0f));
        FinalizeCreaturePrefab(root, assetName);
    }

    private static void BuildCaveStalkerRig()
    {
        Color carapace = new Color(0.15f, 0.12f, 0.20f);
        Color glowRed = new Color(1.0f, 0.16f, 0.20f);

        var body = new ObjMeshWriter();
        body.SetMaterial("CaveCarapace", carapace);
        body.AddOrganicLump(new Vector3(0f, 0.80f, 0f), new Vector3(0.40f, 0.32f, 0.62f), 531, 0.16f);
        for (int s = -1; s <= 1; s++)
            body.AddCrystalSpire(new Vector3(0f, 1.05f, s * 0.26f), 0.09f, 0.34f, 5, new Vector3(-16f, 0f, 0f));
        // Scythe forearms
        body.AddCylinder(new Vector3(-0.52f, 0.68f, 0.42f), 0.08f, 0.03f, 0.68f, 6, new Vector3(48f, -18f, 0f));
        body.AddCylinder(new Vector3(0.52f, 0.68f, 0.42f), 0.08f, 0.03f, 0.68f, 6, new Vector3(48f, 18f, 0f));

        var head = new ObjMeshWriter();
        head.SetMaterial("CaveSkull", carapace);
        head.AddOrganicLump(Vector3.zero, new Vector3(0.24f, 0.22f, 0.26f), 532, 0.14f);
        head.AddCrystalSpire(new Vector3(-0.14f, 0.18f, -0.02f), 0.05f, 0.22f, 5, new Vector3(-22f, 0f, 24f));
        head.AddCrystalSpire(new Vector3(0.14f, 0.18f, -0.02f), 0.05f, 0.22f, 5, new Vector3(-22f, 0f, -24f));
        AddEyes(head, new Vector3(-0.12f, 0.04f, 0.20f), new Vector3(0.12f, 0.04f, 0.20f), 0.044f, glowRed, emit: true);

        SaveQuadrupedRig("Creature_CaveStalker_3D", body, head, new Vector3(0f, 0.94f, 0.68f),
            0.28f, 0.42f, 0.56f, 0.075f, carapace, glowRed);
    }

    // ─── HELPER BUILDERS ─────────────────────────────────────────────────────

    private static void AddEyes(ObjMeshWriter head, Vector3 leftPos, Vector3 rightPos, float radius, Color col, bool emit = false)
    {
        head.SetMaterial("Eyes", col, emit ? (Color?)(col * 1.6f) : null);
        head.AddOrganicLump(leftPos, new Vector3(radius, radius, radius), 901, 0.02f);
        head.AddOrganicLump(rightPos, new Vector3(radius, radius, radius), 902, 0.02f);
    }

    private static void AddDetailedEyes(ObjMeshWriter head, Vector3 leftPos, Vector3 rightPos, float scleraRadius, Color pupilCol)
    {
        head.SetMaterial("EyeSclera", new Color(0.97f, 0.97f, 0.96f));
        head.AddOrganicLump(leftPos, new Vector3(scleraRadius, scleraRadius * 0.92f, scleraRadius * 0.72f), 903, 0.01f);
        head.AddOrganicLump(rightPos, new Vector3(scleraRadius, scleraRadius * 0.92f, scleraRadius * 0.72f), 904, 0.01f);

        float pupilR = scleraRadius * 0.62f;
        Vector3 lDir = new Vector3(Mathf.Sign(leftPos.x) * scleraRadius * 0.35f, 0f, scleraRadius * 0.42f);
        Vector3 rDir = new Vector3(Mathf.Sign(rightPos.x) * scleraRadius * 0.35f, 0f, scleraRadius * 0.42f);
        head.SetMaterial("Eyes", pupilCol);
        head.AddOrganicLump(leftPos + lDir, new Vector3(pupilR, pupilR, pupilR * 0.75f), 905, 0.01f);
        head.AddOrganicLump(rightPos + rDir, new Vector3(pupilR, pupilR, pupilR * 0.75f), 906, 0.01f);
    }

    private static void SaveQuadrupedRig(string assetName, ObjMeshWriter body, ObjMeshWriter head, Vector3 headLocalPos,
        float legX, float legZ, float legHeight, float legRadius, Color legCol, Color hoofCol)
    {
        GameObject root = BuildQuadrupedBase(assetName, body, head, headLocalPos, legX, legZ, legHeight, legRadius, legCol, hoofCol);
        FinalizeCreaturePrefab(root, assetName);
    }

    private static GameObject BuildQuadrupedBase(string assetName, ObjMeshWriter body, ObjMeshWriter head, Vector3 headLocalPos,
        float legX, float legZ, float legHeight, float legRadius, Color legCol, Color hoofCol)
    {
        GameObject root = new GameObject(assetName);
        GameObject vis = new GameObject("VisualModel");
        vis.transform.SetParent(root.transform, false);

        AttachCreaturePart(body, $"{assetName}_Body", vis.transform, "Body", Vector3.zero);
        AttachCreaturePart(head, $"{assetName}_Head", vis.transform, "Head", headLocalPos);

        // Shared sculpted limb OBJ for this creature's 4 legs, articulated independently at hip/shoulder pivots
        var limb = new ObjMeshWriter();
        limb.SetMaterial("LimbUpper", legCol);
        limb.AddSmoothCapsule(new Vector3(0f, -legHeight * 0.06f, 0f), new Vector3(0f, -legHeight * 0.80f, 0f), legRadius * 1.12f, legRadius * 0.82f, 14, 3);
        limb.SetMaterial("LimbHoof", hoofCol);
        limb.AddCylinder(new Vector3(0f, -legHeight * 0.90f, 0f), legRadius * 1.06f, legRadius * 0.84f, legHeight * 0.18f, 14, Vector3.zero);

        string legObjPath = $"{ObjDir}/{assetName}_Leg.obj";
        GameObject legSample = limb.ExportVisualChild(legObjPath, MatDir);

        CreateLegPivot(legSample, vis.transform, "LegFL", new Vector3(-legX, legHeight, legZ));
        CreateLegPivot(legSample, vis.transform, "LegFR", new Vector3(legX, legHeight, legZ));
        CreateLegPivot(legSample, vis.transform, "LegBL", new Vector3(-legX, legHeight, -legZ));
        CreateLegPivot(legSample, vis.transform, "LegBR", new Vector3(legX, legHeight, -legZ));

        if (legSample != null) Object.DestroyImmediate(legSample);
        return root;
    }

    private static void CreateLegPivot(GameObject legTemplate, Transform parent, string pivotName, Vector3 pivotLocalPos)
    {
        if (legTemplate == null) return;
        GameObject clone = Object.Instantiate(legTemplate, parent);
        clone.name = pivotName;
        clone.transform.localPosition = pivotLocalPos;
    }

    private static GameObject AttachCreaturePart(ObjMeshWriter writer, string objName, Transform parent, string childName, Vector3 localPos)
    {
        string objPath = $"{ObjDir}/{objName}.obj";
        GameObject vis = writer.ExportVisualChild(objPath, MatDir) ?? new GameObject(childName);
        vis.name = childName;
        vis.transform.SetParent(parent, false);
        vis.transform.localPosition = localPos;
        return vis;
    }

    private static void FinalizeCreaturePrefab(GameObject root, string assetName)
    {
        string prefPath = $"{PrefDir}/{assetName}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefPath);
        Object.DestroyImmediate(root);
    }
}
