using System;
using UnityEngine;

/// <summary>
/// Runtime and Editor Enforcer that guarantees all 'wall' objects (including cave mouth barriers,
/// stalagmite teeth, and cave exits) have thick, solid 3D BoxColliders and MeshColliders that
/// CANNOT be penetrated or tunneled through by CharacterController under any circumstances.
/// </summary>
public class SolidWallEnforcer : MonoBehaviour
{
    private static int enforcementFrames = 0;

    public static void InitializeOnSceneLoad()
    {
        EnforceAllWallsInScene();
    }

    void Awake()
    {
        EnforceAllWallsInScene();
    }

    void Start()
    {
        EnforceAllWallsInScene();
    }

    void Update()
    {
        // Continuously enforce during first 60 frames to catch any late-instantiated assets
        if (enforcementFrames < 60)
        {
            enforcementFrames++;
            if (enforcementFrames % 15 == 0)
            {
                EnforceAllWallsInScene();
            }
        }
    }

    public static void EnforceAllWallsInScene()
    {
        var allObjs = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
        int wallCount = 0;

        foreach (var go in allObjs)
        {
            if (go == null) continue;
            string name = go.name.ToLower();

            bool isWall = name == "wall" || name.StartsWith("wall_") || name.StartsWith("wall ") ||
                          name.StartsWith("wall(") || name.EndsWith("wall") || name.Contains("cave_wall") ||
                          name.Contains("barrier") || name.Contains("blocker") || name.Contains("stalagmite");

            if (isWall)
            {
                MeshFilter mf = go.GetComponent<MeshFilter>();
                Renderer r = go.GetComponent<Renderer>();

                // 1. Maintain accurate surface collision via MeshCollider
                if (mf != null && mf.sharedMesh != null)
                {
                    MeshCollider mc = go.GetComponent<MeshCollider>();
                    if (mc == null) mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                    mc.isTrigger = false;
                    mc.enabled = true;
                }

                // 2. Add impenetrable 3D BoxCollider with world-scale compensation
                BoxCollider bc = go.GetComponent<BoxCollider>();
                if (bc == null)
                {
                    bc = go.AddComponent<BoxCollider>();
                }

                Vector3 localSize = new Vector3(3.0f, 6.0f, 3.0f);
                Vector3 localCenter = Vector3.zero;

                if (mf != null && mf.sharedMesh != null)
                {
                    localSize = mf.sharedMesh.bounds.size;
                    localCenter = mf.sharedMesh.bounds.center;
                }
                else if (r != null)
                {
                    localSize = r.bounds.size;
                }

                // World-space scale compensation: ensure the collider has at least 4.0m thickness
                // and 10.0m height in REAL WORLD meters regardless of FBX transform scale (e.g. scale 0.01)
                Vector3 lossy = go.transform.lossyScale;
                float sx = Mathf.Abs(lossy.x) > 0.0001f ? Mathf.Abs(lossy.x) : 1f;
                float sy = Mathf.Abs(lossy.y) > 0.0001f ? Mathf.Abs(lossy.y) : 1f;
                float sz = Mathf.Abs(lossy.z) > 0.0001f ? Mathf.Abs(lossy.z) : 1f;

                float minWorldThickness = 4.0f;
                float minWorldHeight = 10.0f;

                localSize.x = Mathf.Max(localSize.x, minWorldThickness / sx);
                localSize.y = Mathf.Max(localSize.y, minWorldHeight / sy);
                localSize.z = Mathf.Max(localSize.z, minWorldThickness / sz);

                bc.size = localSize;
                bc.center = localCenter;
                bc.isTrigger = false;
                bc.enabled = true;

                // Ensure it's on Default layer so player always physically collides with it
                if (go.layer != LayerMask.NameToLayer("Default"))
                {
                    go.layer = LayerMask.NameToLayer("Default");
                }

                wallCount++;
            }
        }
    }
}
