using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BarrelInspector
{
    static BarrelInspector()
    {
        EditorApplication.delayCall += RunInspect;
    }

    [MenuItem("Tools/Ashbound/Inspect Barrel Details")]
    public static void RunInspect()
    {
        string logPath = "barrel_info.txt";
        using (StreamWriter sw = new StreamWriter(logPath, false))
        {
            sw.WriteLine("=== BARREL.FBX INSPECTION ===");
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Environment/barrel.fbx");
            if (fbx == null)
            {
                sw.WriteLine("ERROR: barrel.fbx could not be loaded via AssetDatabase!");
                return;
            }

            sw.WriteLine($"Root GameObject: {fbx.name}");
            Transform[] allTransforms = fbx.GetComponentsInChildren<Transform>(true);
            sw.WriteLine($"Total Transforms in hierarchy: {allTransforms.Length}");
            foreach (var tr in allTransforms)
            {
                sw.WriteLine($"Transform: {tr.name}");
                MeshFilter mf = tr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    Mesh m = mf.sharedMesh;
                    sw.WriteLine($"  -> Mesh: {m.name}, Vertices: {m.vertexCount}, SubMeshes: {m.subMeshCount}, Bounds: {m.bounds}");
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        var desc = m.GetSubMesh(s);
                        sw.WriteLine($"     SubMesh {s}: topology = {desc.topology}, indexCount = {desc.indexCount}");
                    }
                }
                Renderer r = tr.GetComponent<Renderer>();
                if (r != null)
                {
                    sw.WriteLine($"  -> Renderer: {r.GetType().Name}, Materials count: {r.sharedMaterials.Length}");
                    for (int mi = 0; mi < r.sharedMaterials.Length; mi++)
                    {
                        sw.WriteLine($"     Material slot {mi}: {r.sharedMaterials[mi]?.name ?? "null"}");
                    }
                }
            }
        }
    }
}
