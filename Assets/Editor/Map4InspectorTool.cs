using UnityEngine;
using UnityEditor;
using System.IO;

[InitializeOnLoad]
public static class FinalMapInspectorTool
{
    static FinalMapInspectorTool()
    {
        EditorApplication.delayCall += Inspect;
    }

    private static void Inspect()
    {
        InspectFile("Assets/Art/Models/Environment/final_map3.fbx", "final_map3_nodes.txt");
    }

    private static void InspectFile(string path, string outTxt)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (fbx == null)
        {
            File.WriteAllText(outTxt, "FBX NOT FOUND: " + path);
            return;
        }

        using (StreamWriter sw = new StreamWriter(outTxt))
        {
            sw.WriteLine($"=== ROOT: {fbx.name} ===");
            DumpHierarchy(fbx.transform, sw, 0);
        }
    }

    private static void DumpHierarchy(Transform t, StreamWriter sw, int depth)
    {
        string indent = new string(' ', depth * 2);
        MeshFilter mf = t.GetComponent<MeshFilter>();
        MeshRenderer mr = t.GetComponent<MeshRenderer>();
        string meshName = mf != null && mf.sharedMesh != null ? $" [Mesh: {mf.sharedMesh.name}, Verts: {mf.sharedMesh.vertexCount}]" : "";
        string matName = mr != null && mr.sharedMaterial != null ? $" [Mat: {mr.sharedMaterial.name}]" : "";
        sw.WriteLine($"{indent}- {t.name}{meshName}{matName}");

        for (int i = 0; i < t.childCount; i++)
        {
            DumpHierarchy(t.GetChild(i), sw, depth + 1);
        }
    }
}
