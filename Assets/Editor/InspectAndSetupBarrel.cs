using UnityEngine;
using UnityEditor;

public static class InspectAndSetupBarrel
{
    [MenuItem("Tools/Ashbound/Inspect Barrel Model")]
    public static void InspectBarrel()
    {
        string path = "Assets/Art/Models/Environment/barrel.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (fbx == null)
        {
            Debug.LogError($"[InspectBarrel] Could not load {path}!");
            return;
        }

        Debug.Log($"[InspectBarrel] Successfully loaded {fbx.name}");
        MeshFilter[] mfs = fbx.GetComponentsInChildren<MeshFilter>(true);
        SkinnedMeshRenderer[] smrs = fbx.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        MeshRenderer[] mrs = fbx.GetComponentsInChildren<MeshRenderer>(true);

        Debug.Log($"MeshFilters count: {mfs.Length}, MeshRenderers count: {mrs.Length}, SkinnedMeshRenderers count: {smrs.Length}");
        foreach (var mf in mfs)
        {
            Debug.Log($"MeshFilter on {mf.gameObject.name}: mesh = {mf.sharedMesh?.name}, subMeshCount = {mf.sharedMesh?.subMeshCount}, vertices = {mf.sharedMesh?.vertexCount}");
        }
        foreach (var mr in mrs)
        {
            Debug.Log($"MeshRenderer on {mr.gameObject.name}: materials count = {mr.sharedMaterials.Length}");
            for (int i = 0; i < mr.sharedMaterials.Length; i++)
            {
                Debug.Log($"  Material [{i}] = {mr.sharedMaterials[i]?.name}");
            }
        }
    }
}
