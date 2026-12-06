using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures original Rock & Tree FBX meshes have Read/Write Enabled (isReadable = true)
/// so StoneGathering and TreeGathering can directly subdivide and carve real wavy cracks
/// and axe V-notches into the actual original rock and tree meshes at runtime.
/// </summary>
public static class AshboundDestructibleMeshSetup
{
    private static readonly string[] DestructibleModelPaths =
    {
        "Assets/Art/Models/Environment/TREE.fbx",
        "Assets/Art/Models/Environment/TREE_1.fbx",
        "Assets/Art/Models/Environment/TREE_2.fbx",
        "Assets/Art/Models/Environment/ground rock.fbx",
        "Assets/Art/Models/Environment/ground rock1.fbx",
        "Assets/Art/Models/Environment/ROCK.fbx",
        "Assets/Art/Models/Environment/STONE.fbx"
    };

    [MenuItem("Tools/Ashbound/Enable Readable Destructible Tree & Rock Meshes")]
    public static void EnsureReadableMeshes()
    {
        int changed = 0;
        for (int i = 0; i < DestructibleModelPaths.Length; i++)
        {
            ModelImporter importer = AssetImporter.GetAtPath(DestructibleModelPaths[i]) as ModelImporter;
            if (importer == null) continue;
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
                changed++;
            }
        }
        if (changed > 0)
        {
            Debug.Log($"[AshboundDestructibleMeshSetup] Enabled isReadable on {changed} Tree/Rock FBX models.");
        }
    }
}
