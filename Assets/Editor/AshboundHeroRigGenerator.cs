using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Sculpted Smooth Articulated Hero Body Parts (Part 2):
/// Generates smooth multi-material .obj + .mtl prefabs for each anatomical segment
/// so PlayerCharacterCustomizer drives a complete 15-joint human rig with
/// realistic Idle, Walk, Run, Jump, Crouch/Sit, and Stand-Up animations.
/// </summary>
public static class AshboundHeroRigGenerator
{
    private const string ObjDir = "Assets/Art/Models/Generated/Hero";
    private const string MatDir = "Assets/Art/Materials/Generated/Hero";
    private const string PrefDir = "Assets/Prefabs/Generated/Hero";

    [MenuItem("Tools/Ashbound/Part 2: Generate Articulated Hero Body Parts")]
    public static void GenerateHeroBodyParts()
    {
        Directory.CreateDirectory(ObjDir);
        Directory.CreateDirectory(MatDir);
        Directory.CreateDirectory(PrefDir);

        Color skinCol = new Color(0.86f, 0.68f, 0.52f);
        Color shirtCol = new Color(0.22f, 0.44f, 0.72f);
        Color beltCol = new Color(0.28f, 0.16f, 0.09f);
        Color brassCol = new Color(0.88f, 0.70f, 0.22f);
        Color pantsCol = new Color(0.23f, 0.24f, 0.27f);
        Color bootCol = new Color(0.20f, 0.13f, 0.08f);
        Color soleCol = new Color(0.10f, 0.10f, 0.11f);

        // 1. Hero_Head_3D (Pivot at neck base; jaw, cranium, nose, ears)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("SkinTone", skinCol);
            // Tapered neck
            w.AddSmoothCapsule(new Vector3(0f, -0.02f, -0.005f), new Vector3(0f, 0.085f, 0f), 0.054f, 0.050f, 18, 2);
            // Clean sculpted cranium & softer jawline (facing +Z)
            w.AddOrganicLump(new Vector3(0f, 0.162f, -0.004f), new Vector3(0.114f, 0.132f, 0.122f), 11, 0.014f);
            w.AddOrganicLump(new Vector3(0f, 0.100f, 0.024f), new Vector3(0.082f, 0.064f, 0.086f), 12, 0.014f);
            // Subtle nose bridge
            w.AddSmoothCapsule(new Vector3(0f, 0.168f, 0.114f), new Vector3(0f, 0.128f, 0.128f), 0.012f, 0.016f, 12, 2);
            // Ears
            w.AddOrganicLump(new Vector3(-0.112f, 0.152f, -0.006f), new Vector3(0.020f, 0.036f, 0.024f), 13, 0.015f);
            w.AddOrganicLump(new Vector3(0.112f, 0.152f, -0.006f), new Vector3(0.020f, 0.036f, 0.024f), 14, 0.015f);
            SavePart(w, "Hero_Head_3D");
        }

        // 2. Hero_Torso_3D (Tailored explorer jacket: crisp V-lapel collar, front placket, brass buttons & flush leather chest strap)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("OutfitCloth", shirtCol);
            // Smooth athletic chest & tapered waist
            w.AddOrganicLump(new Vector3(0f, 0.275f, 0f), new Vector3(0.180f, 0.238f, 0.118f), 21, 0.008f);
            w.AddCylinder(new Vector3(0f, 0.105f, 0f), 0.146f, 0.164f, 0.19f, 20, Vector3.zero);
            // Smooth rounded deltoid shoulders wrapping ArmPivots seamlessly
            w.AddSmoothCapsule(new Vector3(-0.175f, 0.430f, 0f), new Vector3(0.175f, 0.430f, 0f), 0.066f, 0.066f, 18, 4);

            // Tailored collar, V-lapels, center front placket & crisp hem trim
            w.SetMaterial("OutfitTrim", Color.Lerp(shirtCol, Color.black, 0.26f));
            w.AddTorus(new Vector3(0f, 0.490f, 0.004f), 0.074f, 0.020f, 18, 10, Vector3.zero);
            w.AddCylinder(new Vector3(0f, 0.015f, 0f), 0.152f, 0.148f, 0.036f, 20, Vector3.zero);
            w.AddSmoothCapsule(new Vector3(0f, 0.035f, 0.142f), new Vector3(0f, 0.335f, 0.112f), 0.013f, 0.013f, 10, 2);
            w.AddSmoothCapsule(new Vector3(0f, 0.335f, 0.112f), new Vector3(-0.056f, 0.472f, 0.066f), 0.014f, 0.012f, 10, 2);
            w.AddSmoothCapsule(new Vector3(0f, 0.335f, 0.112f), new Vector3(0.056f, 0.472f, 0.066f), 0.014f, 0.012f, 10, 2);

            // Tiny flush brass jacket buttons
            w.SetMaterial("BrassBuckle", brassCol);
            for (int b = 0; b < 3; b++)
                w.AddOrganicLump(new Vector3(0f, 0.12f + b * 0.085f, 0.136f - b * 0.008f), new Vector3(0.012f, 0.012f, 0.009f), 50 + b, 0.01f);

            // Sleek diagonal leather explorer strap across torso (front + over shoulder + back, zero armpit clipping!)
            w.SetMaterial("LeatherBelt", beltCol);
            w.AddSmoothCapsule(new Vector3(-0.095f, 0.460f, 0.054f), new Vector3(0.118f, 0.065f, 0.124f), 0.016f, 0.016f, 10, 2);
            w.AddSmoothCapsule(new Vector3(-0.095f, 0.460f, 0.054f), new Vector3(-0.098f, 0.468f, -0.048f), 0.016f, 0.016f, 10, 2);
            w.AddSmoothCapsule(new Vector3(-0.098f, 0.468f, -0.048f), new Vector3(0.115f, 0.065f, -0.122f), 0.016f, 0.016f, 10, 2);
            SavePart(w, "Hero_Torso_3D");
        }

        // 3. Hero_Pelvis_3D (Tailored trousers seat + snug leather belt + crisp metallic clasp + side utility pouch)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("PantsFabric", pantsCol);
            w.AddOrganicLump(new Vector3(0f, 0.015f, 0f), new Vector3(0.160f, 0.114f, 0.114f), 31, 0.010f);
            w.SetMaterial("LeatherBelt", beltCol);
            w.AddCylinder(new Vector3(0f, 0.095f, 0f), 0.158f, 0.162f, 0.056f, 20, Vector3.zero);
            w.AddOrganicLump(new Vector3(0.154f, 0.065f, 0.018f), new Vector3(0.026f, 0.046f, 0.048f), 32, 0.02f);
            w.SetMaterial("BrassBuckle", brassCol);
            w.AddTransformedBox(new Vector3(0f, 0.095f, 0.164f), new Vector3(0.054f, 0.046f, 0.018f), Vector3.zero);
            SavePart(w, "Hero_Pelvis_3D");
        }

        // 4. Hero_UpperArm_3D (Tailored sleeve + rolled cuff + smooth forearm top)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("OutfitCloth", shirtCol);
            w.AddSmoothCapsule(new Vector3(0f, 0f, 0f), new Vector3(0f, -0.21f, 0f), 0.062f, 0.052f, 16, 4);
            w.SetMaterial("OutfitTrim", Color.Lerp(shirtCol, Color.black, 0.25f));
            w.AddTorus(new Vector3(0f, -0.205f, 0f), 0.051f, 0.012f, 16, 8, Vector3.zero);
            w.SetMaterial("SkinTone", skinCol);
            w.AddSmoothCapsule(new Vector3(0f, -0.215f, 0f), new Vector3(0f, -0.28f, 0f), 0.046f, 0.043f, 16, 3);
            SavePart(w, "Hero_UpperArm_3D");
        }

        // 5. Hero_ForearmHand_3D (Smooth wrist + sculpted palm & thumb)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("SkinTone", skinCol);
            w.AddSmoothCapsule(new Vector3(0f, 0f, 0f), new Vector3(0f, -0.24f, 0f), 0.045f, 0.035f, 16, 3);
            w.AddOrganicLump(new Vector3(0f, -0.285f, 0.008f), new Vector3(0.032f, 0.050f, 0.042f), 41, 0.015f);
            w.AddSmoothCapsule(new Vector3(0f, -0.275f, 0.022f), new Vector3(0f, -0.318f, 0.038f), 0.016f, 0.013f, 12, 2);
            SavePart(w, "Hero_ForearmHand_3D");
        }

        // 6. Hero_Thigh_3D (Clean smooth cargo trousers — uniform PantsFabric silhouette)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("PantsFabric", pantsCol);
            w.AddSmoothCapsule(new Vector3(0f, 0f, 0f), new Vector3(0f, -0.40f, 0f), 0.084f, 0.066f, 18, 4);
            SavePart(w, "Hero_Thigh_3D");
        }

        // 7. Hero_ShinBoot_3D (Clean trouser shin tucked smoothly into leather explorer boot & sole)
        {
            var w = new ObjMeshWriter();
            w.SetMaterial("PantsFabric", pantsCol);
            w.AddSmoothCapsule(new Vector3(0f, 0f, 0f), new Vector3(0f, -0.21f, 0f), 0.065f, 0.056f, 18, 3);
            w.SetMaterial("LeatherBoot", bootCol);
            w.AddCylinder(new Vector3(0f, -0.205f, 0f), 0.060f, 0.062f, 0.030f, 18, Vector3.zero);
            w.AddSmoothCapsule(new Vector3(0f, -0.215f, 0f), new Vector3(0f, -0.375f, 0f), 0.057f, 0.052f, 18, 3);
            w.AddOrganicLump(new Vector3(0f, -0.392f, 0.055f), new Vector3(0.055f, 0.038f, 0.112f), 61, 0.010f);
            w.SetMaterial("BootSole", soleCol);
            w.AddOrganicLump(new Vector3(0f, -0.422f, 0.050f), new Vector3(0.057f, 0.015f, 0.115f), 62, 0.004f);
            SavePart(w, "Hero_ShinBoot_3D");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        AshboundRegistryBuilder.SyncRegistry(silent: true);
        Debug.Log("[AshboundHeroRigGenerator] Generated all 7 smooth articulated 3D Hero body part prefabs!");
    }

    private static void SavePart(ObjMeshWriter w, string assetName)
    {
        string objPath = $"{ObjDir}/{assetName}.obj";
        string prefPath = $"{PrefDir}/{assetName}.prefab";
        GameObject root = new GameObject(assetName);
        GameObject vis = w.ExportVisualChild(objPath, MatDir);
        if (vis != null)
        {
            vis.name = "VisualModel";
            vis.transform.SetParent(root.transform, false);
        }
        PrefabUtility.SaveAsPrefabAsset(root, prefPath);
        Object.DestroyImmediate(root);
    }
}
