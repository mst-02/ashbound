using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;

public static class InspectNewEnvironmentAssets
{
    private static readonly string LogFile = "Temp/NewAssetsInspection.txt";

    [InitializeOnLoadMethod]
    public static void RunInspection()
    {
        EditorApplication.delayCall += Inspect;
    }

    [MenuItem("Tools/Ashbound/Inspect New Environment Assets (Fish, Grass, Rocks)")]
    public static void InspectManual()
    {
        Inspect();
    }

    public static void Inspect()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"=== NEW ENVIRONMENT ASSETS INSPECTION AT {DateTime.Now} ===");

        string[] paths = new string[]
        {
            "Assets/Art/Models/Environment/fish.fbx",
            "Assets/Art/Models/Environment/grass.fbx",
            "Assets/Art/Models/Environment/grass1.fbx",
            "Assets/Art/Models/Environment/grass2.fbx",
            "Assets/Art/Models/Environment/grass3.fbx",
            "Assets/Art/Models/Environment/ground rock.fbx",
            "Assets/Art/Models/Environment/ground rock1.fbx"
        };

        foreach (var p in paths)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (fbx == null)
            {
                sb.AppendLine($"MISSING: {p}");
                continue;
            }

            sb.AppendLine($"\n=== {Path.GetFileName(p)} ===");
            MeshFilter[] mfs = fbx.GetComponentsInChildren<MeshFilter>(true);
            MeshRenderer[] mrs = fbx.GetComponentsInChildren<MeshRenderer>(true);

            sb.AppendLine($"  Children: {fbx.transform.childCount}, MeshFilters: {mfs.Length}, Renderers: {mrs.Length}");
            for (int i = 0; i < mfs.Length; i++)
            {
                var mf = mfs[i];
                Mesh m = mf.sharedMesh;
                sb.AppendLine($"  MF[{i}] on '{mf.gameObject.name}':");
                if (m != null)
                {
                    sb.AppendLine($"    Mesh Name: {m.name}, Verts: {m.vertexCount}, Submeshes: {m.subMeshCount}");
                    sb.AppendLine($"    Bounds Size: {m.bounds.size}, Center: {m.bounds.center}, Min: {m.bounds.min}, Max: {m.bounds.max}");
                }
                if (i < mrs.Length && mrs[i] != null)
                {
                    var mats = mrs[i].sharedMaterials;
                    sb.AppendLine($"    Materials ({mats.Length}):");
                    foreach (var mat in mats)
                    {
                        sb.AppendLine($"      {(mat != null ? mat.name + " (" + (mat.shader != null ? mat.shader.name : "null shader") + ")" : "NULL")}");
                    }
                }
            }
        }

        // Scene search for river
        sb.AppendLine("\n=== SCENE RIVER OBJECTS ===");
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
        foreach (var r in renderers)
        {
            if (r == null) continue;
            string n = r.gameObject.name.ToLower();
            if (n.Contains("river") || n.Contains("water") || n.Contains("stream"))
            {
                sb.AppendLine($"Found: '{r.gameObject.name}' (Active: {r.gameObject.activeInHierarchy})");
                sb.AppendLine($"  Pos: {r.transform.position}, Bounds: {r.bounds}, Layer: {LayerMask.LayerToName(r.gameObject.layer)}");
            }
        }

        Directory.CreateDirectory("Temp");
        File.WriteAllText(LogFile, sb.ToString());
        Debug.Log($"[InspectNewEnvironmentAssets] Inspection finished! Log saved to {LogFile}");
    }
}
