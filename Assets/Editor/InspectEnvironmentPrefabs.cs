using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;

public static class InspectEnvironmentPrefabs
{
    private static readonly string LogFile = "Temp/InspectResult.txt";

    [MenuItem("Tools/Ashbound/Inspect & Log Prefabs & FBXs")]
    public static void InspectAndLog()
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"=== PREFAB & FBX INSPECTION AT {DateTime.Now} ===");

        string[] fbxPaths = new string[]
        {
            "Assets/Art/Models/Environment/TREE.fbx",
            "Assets/Art/Models/Environment/TREE_1.fbx",
            "Assets/Art/Models/Environment/TREE_2.fbx",
            "Assets/Art/Models/Environment/ROCK.fbx",
            "Assets/Art/Models/Environment/STONE.fbx",
            "Assets/Art/Models/Environment/wood.fbx",
            "Assets/Art/Models/Environment/Stick.fbx",
            "Assets/Art/Models/Environment/axe.fbx"
        };

        sb.AppendLine("\n--- 1. RAW FBX INSPECTION ---");
        foreach (string path in fbxPaths)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (fbx == null)
            {
                sb.AppendLine($"FBX NOT FOUND: {path}");
                continue;
            }
            sb.AppendLine($"\nFBX: {fbx.name} (Path: {path})");
            sb.AppendLine($"  Root localEuler: {fbx.transform.localEulerAngles}, localScale: {fbx.transform.localScale}, children: {fbx.transform.childCount}");
            
            MeshFilter[] mfs = fbx.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in mfs)
            {
                Mesh m = mf.sharedMesh;
                if (m != null)
                {
                    sb.AppendLine($"  Child '{mf.gameObject.name}': localEuler={mf.transform.localEulerAngles}, localScale={mf.transform.localScale}");
                    sb.AppendLine($"    Mesh '{m.name}': vertexCount={m.vertexCount}, subMeshCount={m.subMeshCount}");
                    sb.AppendLine($"    Bounds: min={m.bounds.min}, max={m.bounds.max}, size={m.bounds.size}, center={m.bounds.center}");
                    sb.AppendLine($"    Largest Axis: {(m.bounds.size.y > m.bounds.size.z ? (m.bounds.size.y > m.bounds.size.x ? "Y (Upright)" : "X") : (m.bounds.size.z > m.bounds.size.x ? "Z (Lying flat if Blender Z-up)" : "X"))}");
                }
            }
        }

        string[] prefabPaths = new string[]
        {
            "Assets/Prefabs/Environment/Tree_Zone1_Prefab.prefab",
            "Assets/Prefabs/Environment/Tree_Zone2_Prefab.prefab",
            "Assets/Prefabs/Environment/Tree_Zone3_Prefab.prefab",
            "Assets/Prefabs/Environment/Rock_Boulder_Prefab.prefab",
            "Assets/Prefabs/Environment/Pickup_Rock_Prefab.prefab",
            "Assets/Prefabs/Environment/Pickup_Stone_Prefab.prefab",
            "Assets/Prefabs/Environment/Drop_Wood_Prefab.prefab",
            "Assets/Prefabs/Environment/Drop_Stick_Prefab.prefab",
            "Assets/Prefabs/Items/Axe_Held_Prefab.prefab"
        };

        sb.AppendLine("\n--- 2. PREFABS INSPECTION ---");
        foreach (string path in prefabPaths)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                sb.AppendLine($"PREFAB NOT FOUND: {path}");
                continue;
            }

            sb.AppendLine($"\nPREFAB: {prefab.name}");
            Transform visual = prefab.transform.Find("VisualModel");
            if (visual == null)
            {
                sb.AppendLine($"  NO 'VisualModel' child! Child count = {prefab.transform.childCount}");
                for (int i = 0; i < prefab.transform.childCount; i++)
                {
                    Transform c = prefab.transform.GetChild(i);
                    sb.AppendLine($"    Child {i}: '{c.name}', rot={c.localEulerAngles}, scale={c.localScale}");
                }
            }
            else
            {
                sb.AppendLine($"  VisualModel: rot={visual.localEulerAngles}, scale={visual.localScale}, pos={visual.localPosition}, active={visual.gameObject.activeSelf}");
                for (int i = 0; i < visual.childCount; i++)
                {
                    Transform c = visual.GetChild(i);
                    sb.AppendLine($"    Visual Child {i}: '{c.name}', rot={c.localEulerAngles}, scale={c.localScale}");
                }
            }

            MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            sb.AppendLine($"  MeshRenderers count: {renderers.Length}");
            foreach (var r in renderers)
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh m = mf != null ? mf.sharedMesh : null;
                string mName = m != null ? m.name : "NULL";
                string mBounds = m != null ? $"size={m.bounds.size}, center={m.bounds.center}" : "N/A";
                sb.AppendLine($"    Renderer on '{r.gameObject.name}': enabled={r.enabled}, mats={r.sharedMaterials.Length}, mesh={mName}, {mBounds}");
                for (int mi = 0; mi < r.sharedMaterials.Length; mi++)
                {
                    Material mat = r.sharedMaterials[mi];
                    sb.AppendLine($"      Mat[{mi}]: {(mat != null ? mat.name : "NULL")}");
                }
            }

            Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
            sb.AppendLine($"  Colliders count: {colliders.Length}");
            foreach (var c in colliders)
            {
                sb.AppendLine($"    Collider {c.GetType().Name} on '{c.gameObject.name}': enabled={c.enabled}, isTrigger={c.isTrigger}, bounds={c.bounds}");
            }
        }

        sb.AppendLine("\n--- 3. ACTIVE SCENE CHECK ---");
        GameObject tc = GameObject.Find("--- TREES CONTAINER ---");
        sb.AppendLine($"TREES CONTAINER exists: {(tc != null)}");
        if (tc != null)
        {
            sb.AppendLine($"  Children: {tc.transform.childCount}");
            if (tc.transform.childCount > 0)
            {
                Transform first = tc.transform.GetChild(0);
                sb.AppendLine($"  First tree: '{first.name}', pos={first.position}, rot={first.eulerAngles}, scale={first.localScale}");
                MeshRenderer[] mr = first.GetComponentsInChildren<MeshRenderer>(true);
                sb.AppendLine($"  First tree renderers: {mr.Length}");
                foreach (var r in mr)
                {
                    sb.AppendLine($"    Renderer on '{r.gameObject.name}': enabled={r.enabled}, activeInHierarchy={r.gameObject.activeInHierarchy}");
                }
            }
        }

        GameObject bc = GameObject.Find("--- BOULDERS CONTAINER ---");
        sb.AppendLine($"BOULDERS CONTAINER exists: {(bc != null)}");
        if (bc != null)
        {
            sb.AppendLine($"  Children: {bc.transform.childCount}");
        }

        try
        {
            File.WriteAllText(LogFile, sb.ToString());
            Debug.Log($"[InspectEnvironmentPrefabs] Wrote inspection report to {LogFile}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[InspectEnvironmentPrefabs] Failed to write log: {ex.Message}");
        }
    }
}
