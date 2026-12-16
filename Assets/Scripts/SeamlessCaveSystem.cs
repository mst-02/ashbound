using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// Constructs the 3 seamless, walk-in 3D Caves across the Ashbound archipelago (Step 6.2):
/// - Cave #1 (Home Island): Coal + Iron + 1 Cave Monster
/// - Cave #2 (Desert Island): Sulfur + Coal + 2 Cave Monsters
/// - Cave #3 (Arctic Island): Iron + Rare Crystals + 2 Cave Monsters + Puzzle-Locked Vault (Lighter #3 & Ship Core #3)
/// Built seamlessly flush on each island with solid cave colliders, stalactites, crystal lighting, and NavMeshSurface.
/// </summary>
public class SeamlessCaveSystem : MonoBehaviour
{
    public struct CaveDryBounds
    {
        public Transform root;
        public float minX, maxX, minY, maxY, minZ, maxZ;
        public float minWorldXZFloorY;
    }

    public static readonly System.Collections.Generic.List<CaveDryBounds> DryCaveZones = new System.Collections.Generic.List<CaveDryBounds>();

    public static bool IsInsideSubterraneanCave(Vector3 worldPos)
    {
        for (int i = 0; i < DryCaveZones.Count; i++)
        {
            var z = DryCaveZones[i];
            if (z.root == null) continue;
            Vector3 lp = z.root.InverseTransformPoint(worldPos);
            if (lp.x >= z.minX && lp.x <= z.maxX &&
                lp.y >= z.minY && lp.y <= z.maxY &&
                lp.z >= z.minZ && lp.z <= z.maxZ)
                return true;
        }
        return false;
    }

    public static bool IsPointUnderCaveFootprintXZ(float worldX, float worldZ, float halfQuad = 4.5f)
    {
        bool IsDryGround(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                return !WorldDropHelper.IsWaterCollider(hit.collider) && hit.point.y >= 0.30f;
            return false;
        }

        if (!IsDryGround(worldX, worldZ)) return false;
        if (!IsDryGround(worldX - halfQuad, worldZ - halfQuad) ||
            !IsDryGround(worldX + halfQuad, worldZ - halfQuad) ||
            !IsDryGround(worldX - halfQuad, worldZ + halfQuad) ||
            !IsDryGround(worldX + halfQuad, worldZ + halfQuad))
            return false;

        Vector3 wp = new Vector3(worldX, 0f, worldZ);
        for (int i = 0; i < DryCaveZones.Count; i++)
        {
            var z = DryCaveZones[i];
            if (z.root == null) continue;
            Vector3 lp = z.root.InverseTransformPoint(wp);
            if (lp.x >= z.minX - 6f && lp.x <= z.maxX + 6f &&
                lp.z >= z.minZ + 2f && lp.z <= z.maxZ + 6f)
                return true;
        }
        return false;
    }

    public static SeamlessCaveSystem Instance { get; private set; }

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null)
        {
            Instance.EnsureAllThreeCavesExist();
            return;
        }
        SeamlessCaveSystem existing = FindAnyObjectByType<SeamlessCaveSystem>();
        if (existing != null)
        {
            Instance = existing;
            existing.EnsureAllThreeCavesExist();
            return;
        }
        GameObject host = new GameObject("SeamlessCaveSystem");
        SeamlessCaveSystem created = host.AddComponent<SeamlessCaveSystem>();
        Instance = created;
        created.EnsureAllThreeCavesExist();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        EnsureAllThreeCavesExist();
    }

    public void EnsureAllThreeCavesExist()
    {
        DryCaveZones.Clear();
        PlugMountainPassTerrainHoles();

        // Island 1 Cave #1: Deep Twin-Peak Cliffside Iron & Coal Cavern (tucked right into 30m mountain wall!)
        if (NeedsRebuild("Cave_1_IronCavern"))
        {
            BuildCave(
                "Cave_1_IronCavern",
                new Vector2(54f, -34f),
                new Vector2(44f, -10f),
                new Color(0.19f, 0.19f, 0.21f),
                new Color(0.95f, 0.65f, 0.25f),
                CaveOreKind.Iron,
                CaveOreKind.Coal,
                monsterCount: 4,
                hasPuzzleVault: false,
                shovelSealed: false,
                pickaxeSealed: true,
                descendingBurrow: true
            );
        }

        // Island 1 Cave #2: Hidden Low Subterranean Burrow raised slightly & angled toward River, sealed tightly around threshold
        if (NeedsRebuild("Cave_1B_SmugglerHollow"))
        {
            BuildCave(
                "Cave_1B_SmugglerHollow",
                new Vector2(-22f, 54f),
                new Vector2(-38f, 18f),
                new Color(0.17f, 0.20f, 0.19f),
                new Color(0.32f, 0.92f, 0.68f),
                CaveOreKind.Iron,
                CaveOreKind.RareCrystal,
                monsterCount: 4,
                hasPuzzleVault: false,
                shovelSealed: true,
                pickaxeSealed: false,
                descendingBurrow: true
            );
        }

        if (GameObject.Find("Island_Desert_NorthEast") != null && NeedsRebuild("Cave_2_BrimstoneGrotto"))
        {
            BuildCave(
                "Cave_2_BrimstoneGrotto",
                new Vector2(274f, 252f),
                new Vector2(250f, 270f),
                new Color(0.38f, 0.24f, 0.16f),
                new Color(1.0f, 0.50f, 0.14f),
                CaveOreKind.Sulfur,
                CaveOreKind.Coal,
                monsterCount: 2,
                hasPuzzleVault: false,
                shovelSealed: false
            );
        }

        if (GameObject.Find("Island_Arctic_NorthWest") != null && GameObject.Find("Cave_3_ArcticRuneVault") == null)
        {
            BuildCave(
                "Cave_3_ArcticRuneVault",
                new Vector2(-174f, 286f),
                new Vector2(-150f, 270f),
                new Color(0.22f, 0.30f, 0.38f),
                new Color(0.32f, 0.82f, 1.0f),
                CaveOreKind.RareCrystal,
                CaveOreKind.Iron,
                monsterCount: 2,
                hasPuzzleVault: true,
                shovelSealed: false
            );
        }

        if (GameObject.Find("Island_Volcanic_SouthEast") != null && GameObject.Find("Cave_4_ObsidianCaldera") == null)
        {
            BuildCave(
                "Cave_4_ObsidianCaldera",
                new Vector2(336f, -172f),
                new Vector2(315f, -155f),
                new Color(0.14f, 0.12f, 0.13f),
                new Color(1.0f, 0.36f, 0.08f),
                CaveOreKind.RareCrystal,
                CaveOreKind.Sulfur,
                monsterCount: 2,
                hasPuzzleVault: false,
                shovelSealed: false
            );
        }

        if (WaterHazard.Instance != null)
        {
            WaterHazard.Instance.RebuildOceanSurfaceForCaves();
        }
    }

    private static void PlugMountainPassTerrainHoles()
    {
        GameObject terrainObj = GameObject.Find("Terrain.001");
        MeshFilter terrainMf = terrainObj != null ? terrainObj.GetComponent<MeshFilter>() : null;
        MeshRenderer terrainMr = terrainObj != null ? terrainObj.GetComponent<MeshRenderer>() : null;
        Material patchMat = terrainMr != null && terrainMr.sharedMaterial != null ? terrainMr.sharedMaterial : null;
        if (patchMat == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            patchMat = new Material(sh) { color = new Color(0.42f, 0.52f, 0.22f) };
        }

        if (GameObject.Find("Terrain_LegacyCaveSealPatch") == null)
        {
            // Build fast world XZ -> UV lookup from intact vertices of Terrain.001 around the old river cave (-94..-38, -74..-36)
            var uvSamples = new System.Collections.Generic.List<(Vector2 xz, Vector2 uv)>();
            if (terrainMf != null && terrainMf.sharedMesh != null && terrainMf.sharedMesh.isReadable)
            {
                Mesh tm = terrainMf.sharedMesh;
                Vector3[] tVerts = tm.vertices;
                Vector2[] tUvs = tm.uv;
                Transform tTr = terrainObj.transform;
                if (tUvs != null && tUvs.Length == tVerts.Length)
                {
                    for (int i = 0; i < tVerts.Length; i++)
                    {
                        Vector3 wp = tTr.TransformPoint(tVerts[i]);
                        if (wp.x >= -96f && wp.x <= -36f && wp.z >= -76f && wp.z <= -36f)
                            uvSamples.Add((new Vector2(wp.x, wp.z), tUvs[i]));
                    }
                }
            }

            Vector2 SampleNearestTerrainUV(float wx, float wz)
            {
                float bestD2 = float.MaxValue;
                Vector2 bestUv = Vector2.zero;
                for (int i = 0; i < uvSamples.Count; i++)
                {
                    float dx = uvSamples[i].xz.x - wx;
                    float dz = uvSamples[i].xz.y - wz;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < bestD2) { bestD2 = d2; bestUv = uvSamples[i].uv; }
                }
                return bestUv;
            }

            // Sample 1.0m grid covering old river cave cutout (-88..-44, -70..-42) with corner + sub-cell center check
            const float step = 1.0f;
            const float minX = -88f, maxX = -44f;
            const float minZ = -70f, maxZ = -42f;
            int cols = Mathf.RoundToInt((maxX - minX) / step) + 1;
            int rows = Mathf.RoundToInt((maxZ - minZ) / step) + 1;

            float[,] heights = new float[cols, rows];
            bool[,] hasSolid = new bool[cols, rows];
            bool[,] needsPatchCell = new bool[cols - 1, rows - 1];

            for (int ix = 0; ix < cols; ix++)
            {
                float wx = minX + ix * step;
                for (int iz = 0; iz < rows; iz++)
                {
                    float wz = minZ + iz * step;
                    if (TryRaycastSolidTerrainOnly(wx, wz, terrainObj, out float hitY))
                    {
                        heights[ix, iz] = hitY;
                        hasSolid[ix, iz] = true;
                    }
                }
            }

            // Iteratively fill missing vertex heights via harmonic smoothing from surrounding valid terrain rim
            for (int pass = 0; pass < 45; pass++)
            {
                for (int ix = 0; ix < cols; ix++)
                {
                    for (int iz = 0; iz < rows; iz++)
                    {
                        if (hasSolid[ix, iz]) continue;

                        float sum = 0f;
                        int cnt = 0;
                        int[] dxArr = { -1, 1, 0, 0, -1, 1, -1, 1 };
                        int[] dzArr = { 0, 0, -1, 1, -1, -1, 1, 1 };
                        for (int d = 0; d < 8; d++)
                        {
                            int nx = ix + dxArr[d], nz = iz + dzArr[d];
                            if (nx >= 0 && nx < cols && nz >= 0 && nz < rows && (hasSolid[nx, nz] || heights[nx, nz] > 0.5f))
                            {
                                sum += heights[nx, nz];
                                cnt++;
                            }
                        }
                        if (cnt > 0)
                        {
                            heights[ix, iz] = (sum / cnt);
                        }
                    }
                }
            }

            int anyPatchedCells = 0;
            for (int ix = 0; ix < cols - 1; ix++)
            {
                float cx = minX + (ix + 0.5f) * step;
                for (int iz = 0; iz < rows - 1; iz++)
                {
                    float cz = minZ + (iz + 0.5f) * step;
                    bool holeDetected = !hasSolid[ix, iz] || !hasSolid[ix + 1, iz] || !hasSolid[ix, iz + 1] || !hasSolid[ix + 1, iz + 1]
                        || !TryRaycastSolidTerrainOnly(cx, cz, terrainObj, out _);
                    if (holeDetected)
                    {
                        // Expand 2-ring margin into valid rim so edges stitch tightly beneath surrounding triangles with zero hairline gaps
                        for (int ox = Mathf.Max(0, ix - 2); ox <= Mathf.Min(cols - 2, ix + 2); ox++)
                            for (int oz = Mathf.Max(0, iz - 2); oz <= Mathf.Min(rows - 2, iz + 2); oz++)
                                needsPatchCell[ox, oz] = true;
                        anyPatchedCells++;
                    }
                }
            }

            if (anyPatchedCells > 0)
            {
                var pVerts = new System.Collections.Generic.List<Vector3>();
                var pUvs = new System.Collections.Generic.List<Vector2>();
                var pTris = new System.Collections.Generic.List<int>();
                int[,] vertIndex = new int[cols, rows];
                for (int ix = 0; ix < cols; ix++)
                    for (int iz = 0; iz < rows; iz++)
                        vertIndex[ix, iz] = -1;

                int GetOrAddVert(int ix, int iz)
                {
                    if (vertIndex[ix, iz] >= 0) return vertIndex[ix, iz];
                    float wx = minX + ix * step;
                    float wz = minZ + iz * step;
                    float wy = heights[ix, iz] + (hasSolid[ix, iz] ? -0.04f : 0.02f);
                    vertIndex[ix, iz] = pVerts.Count;
                    pVerts.Add(new Vector3(wx, wy, wz));
                    pUvs.Add(SampleNearestTerrainUV(wx, wz));
                    return vertIndex[ix, iz];
                }

                for (int ix = 0; ix < cols - 1; ix++)
                {
                    for (int iz = 0; iz < rows - 1; iz++)
                    {
                        if (!needsPatchCell[ix, iz]) continue;
                        int v00 = GetOrAddVert(ix, iz);
                        int v10 = GetOrAddVert(ix + 1, iz);
                        int v01 = GetOrAddVert(ix, iz + 1);
                        int v11 = GetOrAddVert(ix + 1, iz + 1);
                        pTris.Add(v00); pTris.Add(v01); pTris.Add(v10);
                        pTris.Add(v10); pTris.Add(v01); pTris.Add(v11);
                    }
                }

                Mesh patchMesh = new Mesh { name = "Terrain_LegacyCaveSealPatch_Mesh" };
                patchMesh.SetVertices(pVerts);
                patchMesh.SetUVs(0, pUvs);
                patchMesh.SetTriangles(pTris, 0);
                patchMesh.RecalculateNormals();
                patchMesh.RecalculateBounds();

                GameObject patchGo = new GameObject("Terrain_LegacyCaveSealPatch");
                patchGo.transform.position = Vector3.zero;
                var pmf = patchGo.AddComponent<MeshFilter>();
                pmf.sharedMesh = patchMesh;
                var pmr = patchGo.AddComponent<MeshRenderer>();
                pmr.sharedMaterial = patchMat;
                var pmc = patchGo.AddComponent<MeshCollider>();
                pmc.sharedMesh = patchMesh;
                patchGo.isStatic = true;
                Physics.SyncTransforms();
                Debug.Log($"[SeamlessCaveSystem] Sealed old river cave terrain hole seamlessly ({pVerts.Count} verts, {pTris.Count / 3} tris using {patchMat.name}).");
            }
        }

        // Remove legacy huge stretched-texture vertical box barrier across the river canyon
        GameObject oldCliff = GameObject.Find("MountainPass_VerticalCliffBarrier");
        if (oldCliff != null)
        {
            if (Application.isPlaying) Destroy(oldCliff);
            else DestroyImmediate(oldCliff);
        }

        // Seal any eroded riverbed / river-mouth gaps across Home Island (-105..105) where River water has no solid ground underneath
        SealRiverMouthAndBedHoles(terrainObj, terrainMf, patchMat);
    }

    private static void SealRiverMouthAndBedHoles(GameObject terrainObj, MeshFilter terrainMf, Material patchMat)
    {
        if (GameObject.Find("RiverMouth_SeabedPatch") != null) return;

        // Collect all XZ cells where the River surface exists but solid terrain is missing or drops abruptly into a dark hole
        const float step = 2.0f;
        const float minX = -100f, maxX = 100f;
        const float minZ = -100f, maxZ = 100f;
        int cols = Mathf.RoundToInt((maxX - minX) / step) + 1;
        int rows = Mathf.RoundToInt((maxZ - minZ) / step) + 1;

        bool[,] needsBed = new bool[cols - 1, rows - 1];
        float[,] bedY = new float[cols, rows];
        bool[,] hasBedVal = new bool[cols, rows];
        int holeCount = 0;

        for (int ix = 0; ix < cols - 1; ix++)
        {
            float cx = minX + (ix + 0.5f) * step;
            for (int iz = 0; iz < rows - 1; iz++)
            {
                float cz = minZ + (iz + 0.5f) * step;
                if (!TrySampleRiverSurfaceOnly(cx, cz, out float rY)) continue;

                bool hasSolid = TryRaycastSolidTerrainOnly(cx, cz, terrainObj, out float sY);
                if (!hasSolid || sY < rY - 1.35f)
                {
                    needsBed[ix, iz] = true;
                    float targetBed = Mathf.Max(rY - 0.65f, -0.75f);
                    for (int ox = 0; ox <= 1; ox++)
                    {
                        for (int oz = 0; oz <= 1; oz++)
                        {
                            bedY[ix + ox, iz + oz] = hasBedVal[ix + ox, iz + oz]
                                ? Mathf.Lerp(bedY[ix + ox, iz + oz], targetBed, 0.5f)
                                : targetBed;
                            hasBedVal[ix + ox, iz + oz] = true;
                        }
                    }
                    holeCount++;
                }
            }
        }

        if (holeCount == 0) return;

        // Build sandy-brown dirt riverbed mesh strictly beneath eroded river mouth/channel cells so water shows earth underneath
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var tris = new System.Collections.Generic.List<int>();
        int[,] vIdx = new int[cols, rows];
        for (int ix = 0; ix < cols; ix++)
            for (int iz = 0; iz < rows; iz++)
                vIdx[ix, iz] = -1;

        int GetV(int ix, int iz)
        {
            if (vIdx[ix, iz] >= 0) return vIdx[ix, iz];
            float wx = minX + ix * step;
            float wz = minZ + iz * step;
            float wy = hasBedVal[ix, iz] ? bedY[ix, iz] : -0.65f;
            vIdx[ix, iz] = verts.Count;
            verts.Add(new Vector3(wx, wy, wz));
            uvs.Add(new Vector2(wx * 0.08f, wz * 0.08f));
            return vIdx[ix, iz];
        }

        for (int ix = 0; ix < cols - 1; ix++)
        {
            for (int iz = 0; iz < rows - 1; iz++)
            {
                if (!needsBed[ix, iz]) continue;
                int v00 = GetV(ix, iz);
                int v10 = GetV(ix + 1, iz);
                int v01 = GetV(ix, iz + 1);
                int v11 = GetV(ix + 1, iz + 1);
                tris.Add(v00); tris.Add(v01); tris.Add(v11);
                tris.Add(v00); tris.Add(v11); tris.Add(v10);
            }
        }

        GameObject bedGo = new GameObject("RiverMouth_SeabedPatch");
        Mesh m = new Mesh { name = "RiverMouth_SeabedPatch_Mesh" };
        m.SetVertices(verts);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        bedGo.AddComponent<MeshFilter>().sharedMesh = m;
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material dirtBedMat = new Material(sh) { color = new Color(0.46f, 0.39f, 0.28f) };
        dirtBedMat.SetFloat("_Smoothness", 0.04f);
        bedGo.AddComponent<MeshRenderer>().sharedMaterial = dirtBedMat;
        bedGo.AddComponent<MeshCollider>().sharedMesh = m;
        bedGo.isStatic = true;
        Physics.SyncTransforms();
        Debug.Log($"[SeamlessCaveSystem] Patched {holeCount} eroded river-bed/mouth cells seamlessly with dirt/sand riverbed.");
    }

    private static bool TrySampleRiverSurfaceOnly(float x, float z, out float riverY)
    {
        riverY = 0f;
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 60f, z), Vector3.down, 90f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            string n = c.gameObject.name.ToLowerInvariant();
            if ((n == "river" || n.Contains("river_water") || n.Contains("stream")) && !n.Contains("bed") && !n.Contains("ocean") && !n.Contains("cliff") && !n.Contains("patch"))
            {
                riverY = hits[i].point.y;
                return true;
            }
        }
        return false;
    }

    private static bool TryRaycastSolidTerrainOnly(float x, float z, GameObject terrainObj, out float hitY)
    {
        hitY = 0f;
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 110f, z), Vector3.down, 190f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            if (WorldDropHelper.IsWaterCollider(c)) continue;
            if (terrainObj != null && c.gameObject == terrainObj)
            {
                hitY = hits[i].point.y;
                return true;
            }
            string n = c.gameObject.name.ToLowerInvariant();
            if (c is TerrainCollider || n.Contains("terrain") || n.Contains("map"))
            {
                hitY = hits[i].point.y;
                return true;
            }
        }
        return false;
    }

    private static bool NeedsRebuild(string caveName)
    {
        GameObject existing = GameObject.Find(caveName);
        if (existing == null) return true;
        if (existing.transform.Find("CaveLayout_V9") != null) return false;
        existing.name = caveName + "_LegacyRemoved";
        existing.SetActive(false);
        if (Application.isPlaying) Destroy(existing);
        else DestroyImmediate(existing);
        return true;
    }

    private void BuildCave(string caveName, Vector2 portalXZ, Vector2 lookTargetXZ, Color stoneColor, Color crystalColor,
        CaveOreKind primaryOre, CaveOreKind secondaryOre, int monsterCount, bool hasPuzzleVault,
        bool shovelSealed = false, bool pickaxeSealed = false, bool descendingBurrow = false)
    {
        Vector3 groundPos = SampleGroundPoint(portalXZ);
        Vector3 faceTarget = new Vector3(lookTargetXZ.x, groundPos.y, lookTargetXZ.y);
        Vector3 outDir = (faceTarget - groundPos);
        outDir.y = 0f;
        if (outDir.sqrMagnitude < 0.01f) outDir = Vector3.forward;
        outDir.Normalize();

        GameObject root = new GameObject(caveName);
        root.transform.SetParent(transform);
        float portalLift = shovelSealed ? 0.12f : 0.04f;
        root.transform.position = groundPos + Vector3.up * portalLift;
        // Forward points INSIDE the cave (-outDir)
        root.transform.rotation = Quaternion.LookRotation(-outDir, Vector3.up);
        new GameObject("CaveLayout_V9").transform.SetParent(root.transform, false);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = new Material(shader) { color = stoneColor };
        stoneMat.SetFloat("_Smoothness", 0.06f);
        Material floorMat = new Material(shader) { color = stoneColor * 0.78f };
        floorMat.SetFloat("_Smoothness", 0.06f);
        Material crystalMat = new Material(shader) { color = crystalColor };
        crystalMat.EnableKeyword("_EMISSION");
        crystalMat.SetColor("_EmissionColor", crystalColor * 1.4f);

        // Bury Home Island descending caves strictly beneath Ocean Sea Level (roof <= -2.0m world Y -> ZERO black roof poking through hills or beaches!)
        float roofH = descendingBurrow ? 6.8f : 12.2f;
        float dropY = descendingBurrow ? -23.5f : -1.2f;
        if (descendingBurrow && (caveName == "Cave_1_IronCavern" || caveName == "Cave_1B_SmugglerHollow"))
        {
            float maxLocalTop = -2.2f - groundPos.y;
            if (dropY + roofH > maxLocalTop)
            {
                dropY = maxLocalTop - roofH;
            }
        }
        const float W = 1.75f; // width multiplier (3.06x interior floor area)
        float mainZ = descendingBurrow ? (46.0f + 14.5f * W) : 31.0f;

        if (descendingBurrow)
        {
            float hallFloorTopY = dropY + 0.40f;
            // Continuous flush threshold + wide walkable ramp + heavy hillside skirt sealing any sky gap above/beside the tunnel
            CreateSlab(root.transform, "Cave_Exterior_Threshold", new Vector3(0f, -1.30f, -5.2f), new Vector3(14.5f, 2.5f, 5.2f), Quaternion.Euler(-4.5f, 0f, 0f), floorMat);
            CreateSlab(root.transform, "Cave_MouthApron_Sill", new Vector3(0f, -1.27f, -1.8f), new Vector3(14.5f, 2.5f, 4.0f), Quaternion.identity, floorMat);
            CreateRampConnecting(root.transform, "Cave_Floor_DescentRamp", 0.0f, -0.02f, 46.5f, hallFloorTopY, 9.6f, 2.6f, floorMat, isWalkableSurface: true);

            // Wide side & upper hillside collars completely sealing any carved terrain seam on both Home Island caves
            CreateSlab(root.transform, "Cave_MouthApron_L", new Vector3(-6.8f, 0.2f, 4.8f), new Vector3(6.2f, 6.2f, 14.0f), Quaternion.Euler(14f, 8f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_MouthApron_R", new Vector3(6.8f, 0.2f, 4.8f), new Vector3(6.2f, 6.2f, 14.0f), Quaternion.Euler(14f, -8f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_Hillside_CollarRoof", new Vector3(0f, 4.85f, 7.2f), new Vector3(22.0f, 2.2f, 19.5f), Quaternion.Euler(23.5f, 0f, 0f), stoneMat);
            if (pickaxeSealed)
            {
                // Extra mountain flank buttresses sealing upper Twin-Peak hill terrain seam with zero sky/ocean gaps
                CreateSlab(root.transform, "Cave_Hillside_UpperCap", new Vector3(0f, 5.65f, 13.5f), new Vector3(26.0f, 2.6f, 16.0f), Quaternion.Euler(14f, 0f, 0f), stoneMat);
                CreateSlab(root.transform, "Cave_Hillside_BrowL", new Vector3(-8.2f, 4.2f, 6.5f), new Vector3(8.5f, 4.6f, 16.5f), Quaternion.Euler(12f, 12f, 0f), stoneMat);
                CreateSlab(root.transform, "Cave_Hillside_BrowR", new Vector3(8.2f, 4.2f, 6.5f), new Vector3(8.5f, 4.6f, 16.5f), Quaternion.Euler(12f, -12f, 0f), stoneMat);
            }
        }
        else
        {
            CreateSlab(root.transform, "Cave_Floor_Ramp", new Vector3(0f, -1.25f, -2.0f), new Vector3(12.2f, 2.6f, 7.5f), Quaternion.Euler(-6f, 0f, 0f), floorMat);
            CreateSlab(root.transform, "Cave_Exterior_Threshold", new Vector3(0f, -1.05f, -5.0f), new Vector3(14.5f, 2.6f, 7.5f), Quaternion.Euler(-3.5f, 0f, 0f), floorMat);
            CreateSlab(root.transform, "Cave_Floor_Tunnel", new Vector3(0f, -1.6f, 9.8f), new Vector3(16.5f, 3.0f, 24.0f), Quaternion.Euler(2.5f, 0f, 0f), floorMat);
            CreateSlab(root.transform, "Cave_MouthApron_L", new Vector3(-8.4f, -0.8f, 1.8f), new Vector3(9.2f, 4.8f, 11.5f), Quaternion.Euler(4f, 14f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_MouthApron_R", new Vector3(8.4f, -0.8f, 1.8f), new Vector3(9.2f, 4.8f, 11.5f), Quaternion.Euler(4f, -14f, 0f), stoneMat);
            CreateSlab(root.transform, "Cave_MouthApron_Sill", new Vector3(0f, -1.6f, 0.2f), new Vector3(19.5f, 2.4f, 10.5f), Quaternion.identity, floorMat);
        }

        // 3x Expansive Main Hall + Wide Alcove Wings + continuous sub-floor safety bedrock
        CreateSlab(root.transform, "Cave_Floor_MainHall", new Vector3(0f, dropY - 1.1f, mainZ), new Vector3(26.0f * W, 3.0f, 29.0f * W), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Floor_LeftWing", new Vector3(-16.5f * W, dropY - 1.1f, mainZ), new Vector3(15.0f * W, 3.0f, 16.0f * W), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Floor_RightWing", new Vector3(16.5f * W, dropY - 1.1f, mainZ + 2.0f * W), new Vector3(15.0f * W, 3.0f, 16.0f * W), Quaternion.identity, floorMat);
        CreateSlab(root.transform, "Cave_Foundation_Bedrock", new Vector3(0f, dropY - 2.6f, mainZ + 28.0f * W), new Vector3(54.0f * W, 2.2f, 92.0f * W), Quaternion.identity, floorMat);

        // Clear any trees or grass tufts blocking the cave mouth or sticking into the granite brow
        foreach (TreeGathering tree in FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude))
        {
            if (tree == null) continue;
            float distPortal = Vector3.Distance(tree.transform.position, groundPos);
            float distApproach = Vector3.Distance(tree.transform.position, groundPos + outDir * 4.5f);
            if (distPortal < 7.2f || distApproach < 5.5f)
            {
                tree.gameObject.SetActive(false);
            }
        }
        GameObject grassContainer = GameObject.Find("--- GRASS CONTAINER ---");
        if (grassContainer != null)
        {
            foreach (Transform gt in grassContainer.transform)
            {
                if (gt == null) continue;
                Vector2 flatDelta = new Vector2(gt.position.x - groundPos.x, gt.position.z - groundPos.z);
                if (flatDelta.sqrMagnitude < 52f) // ~7.2m radius around cave mouth/walls
                {
                    gt.gameObject.SetActive(false);
                }
            }
        }

        // 2. Wide, High-Clearance Cave Boulder Archway + Non-Blocking Flanking Crags (NEVER pinch or block player entry!)
        GameObject boulderArchPref = AshboundAssetRegistry.GetPrefab("Cave_BoulderArch_3D");
        if (boulderArchPref != null)
        {
            GameObject bArch = Instantiate(boulderArchPref, root.transform);
            bArch.name = "Cave_SculptedBoulderArch";
            bArch.transform.localPosition = descendingBurrow ? new Vector3(0f, -0.25f, -0.45f) : new Vector3(0f, -0.40f, -0.35f);
            bArch.transform.localScale = descendingBurrow ? new Vector3(1.74f, 1.54f, 1.48f) : new Vector3(1.50f, 1.45f, 1.48f);
            foreach (Collider c in bArch.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            var archMod = bArch.AddComponent<NavMeshModifier>();
            archMod.ignoreFromBuild = true;
            foreach (var mr in bArch.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (mr != null)
                {
                    if (mr.gameObject.name.Contains("Granite")) mr.sharedMaterial = stoneMat;
                    else if (mr.sharedMaterial != null) mr.sharedMaterial.SetFloat("_Smoothness", 0.08f);
                }
            }
        }
        else
        {
            CreateSlab(root.transform, "Cave_PortalPillarL", new Vector3(-3.4f, 2.4f, 0f), new Vector3(1.8f, 5.0f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_PortalPillarR", new Vector3(3.4f, 2.4f, 0f), new Vector3(1.8f, 5.0f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_PortalLintel", new Vector3(0f, 4.9f, 0f), new Vector3(8.6f, 1.4f, 2.4f), Quaternion.identity, stoneMat);
        }

        // Flanking outer crag boulders kept well outside portal mouth and stripped of colliders so walking inside is 100% unobstructed
        GameObject boulderPref = AshboundAssetRegistry.GetPrefab("Rock_Boulder_Prefab") ?? AshboundAssetRegistry.GetPrefab("Ground_Rock1_Prefab");
        if (boulderPref != null)
        {
            Vector3[] flankPos = descendingBurrow
                ? new Vector3[] {
                    new(-5.8f, -0.35f, 0.8f), new(5.8f, -0.35f, 0.8f),
                    new(-6.0f, -0.25f, 4.4f), new(6.0f, -0.25f, 4.4f),
                    new(-6.2f, -0.20f, 8.2f), new(6.2f, -0.20f, 8.2f),
                    new(0f, 4.85f, 2.6f), new(0f, 4.45f, 6.8f),
                    new(-4.0f, 3.85f, 2.8f), new(4.0f, 3.85f, 2.8f)
                }
                : new Vector3[] { new(-5.4f, -0.35f, 0.6f), new(5.4f, -0.35f, 0.6f), new(-6.2f, 0.6f, 5.5f), new(6.2f, 0.6f, 5.5f), new(0f, 5.2f, 5.6f), new(-3.8f, 4.2f, 3.6f), new(3.8f, 4.2f, 3.6f) };
            Vector3[] flankScale = descendingBurrow
                ? new Vector3[] {
                    new(1.8f, 2.1f, 2.0f), new(1.8f, 2.1f, 2.0f),
                    new(2.0f, 2.0f, 2.4f), new(2.0f, 2.0f, 2.4f),
                    new(2.2f, 1.9f, 2.6f), new(2.2f, 1.9f, 2.6f),
                    new(3.4f, 1.2f, 3.0f), new(3.8f, 1.2f, 3.2f),
                    new(1.8f, 1.4f, 2.0f), new(1.8f, 1.4f, 2.0f)
                }
                : new Vector3[] { new(2.0f, 2.8f, 2.4f), new(2.0f, 2.8f, 2.4f), new(2.6f, 3.1f, 3.8f), new(2.6f, 3.1f, 3.8f), new(4.4f, 2.0f, 4.4f), new(2.2f, 2.0f, 2.4f), new(2.2f, 2.0f, 2.4f) };
            for (int f = 0; f < flankPos.Length; f++)
            {
                GameObject rock = Instantiate(boulderPref, root.transform);
                rock.name = $"Cave_CragMound_{f}";
                rock.transform.localPosition = flankPos[f];
                rock.transform.localRotation = Quaternion.Euler(0f, f * 52f, 0f);
                rock.transform.localScale = flankScale[f];
                foreach (var sg in rock.GetComponentsInChildren<StoneGathering>(true))
                {
                    if (Application.isPlaying) Destroy(sg);
                    else DestroyImmediate(sg);
                }
                foreach (var rc in rock.GetComponentsInChildren<Collider>(true))
                {
                    if (Application.isPlaying) Destroy(rc);
                    else DestroyImmediate(rc);
                }
                var cragMod = rock.AddComponent<NavMeshModifier>();
                cragMod.ignoreFromBuild = true;
                foreach (var r in rock.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = stoneMat;
            }
        }

        // 3. Enclosed Deep Subterranean Cavern Corridors & Wings (wide 9.2m opening + 4.1m minimum headroom!)
        if (descendingBurrow)
        {
            CreateRampConnecting(root.transform, "Cave_Descent_Roof", 0.0f, 5.75f, 46.5f, dropY + roofH + 1.4f, 12.6f, 1.6f, stoneMat, isWalkableSurface: false);
            CreateRampConnecting(root.transform, "Cave_Descent_WallL", -0.5f, 5.2f, 46.5f, dropY + 7.2f, 3.0f, 10.6f, stoneMat, isWalkableSurface: false, xOffset: -6.2f);
            CreateRampConnecting(root.transform, "Cave_Descent_WallR", -0.5f, 5.2f, 46.5f, dropY + 7.2f, 3.0f, 10.6f, stoneMat, isWalkableSurface: false, xOffset: 6.2f);
            CreateSlab(root.transform, "Cave_MainFrontShoulderL", new Vector3(-13.8f * (W * 0.8f), dropY + 4.4f, mainZ - 14.0f * W), new Vector3(18.5f * W, 9.8f, 2.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MainFrontShoulderR", new Vector3(13.8f * (W * 0.8f), dropY + 4.4f, mainZ - 14.0f * W), new Vector3(18.5f * W, 9.8f, 2.4f), Quaternion.identity, stoneMat);
        }
        else
        {
            CreateSlab(root.transform, "Cave_Wall_TunnelL", new Vector3(-7.8f, 3.2f, 8.2f), new Vector3(2.2f, 8.6f, 20.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_TunnelR", new Vector3(7.8f, 3.2f, 8.2f), new Vector3(2.2f, 8.6f, 20.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_FrontL", new Vector3(-5.8f, 3.0f, 1.0f), new Vector3(4.4f, 7.6f, 2.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_FrontR", new Vector3(5.8f, 3.0f, 1.0f), new Vector3(4.4f, 7.6f, 2.0f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Roof_Tunnel", new Vector3(0f, 7.2f, 8.2f), new Vector3(18.0f, 1.6f, 20.5f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MainFrontShoulderL", new Vector3(-13.5f * (W * 0.8f), dropY + 5.8f, mainZ - 14.0f * W), new Vector3(16.0f * W, 13.0f, 2.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MainFrontShoulderR", new Vector3(13.5f * (W * 0.8f), dropY + 5.8f, mainZ - 14.0f * W), new Vector3(16.0f * W, 13.0f, 2.4f), Quaternion.identity, stoneMat);
        }

        CreateSlab(root.transform, "Cave_Hall_WallL", new Vector3(-12.5f * W, dropY + 5.4f, mainZ - 11.0f * W), new Vector3(2.2f, roofH + 2.5f, 8.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_WallR", new Vector3(12.5f * W, dropY + 5.4f, mainZ - 10.0f * W), new Vector3(2.2f, roofH + 2.5f, 9.5f * W), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_BackSideL", new Vector3(-12.5f * W, dropY + 5.4f, mainZ + 11.0f * W), new Vector3(2.2f, roofH + 2.5f, 7.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_Hall_BackSideR", new Vector3(12.5f * W, dropY + 5.4f, mainZ + 12.0f * W), new Vector3(2.2f, roofH + 2.5f, 6.5f * W), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_LeftWing_Back", new Vector3(-23.5f * W, dropY + 5.2f, mainZ), new Vector3(2.2f, roofH + 2.0f, 17.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_LeftWing_Front", new Vector3(-18.0f * W, dropY + 5.2f, mainZ - 7.5f * W), new Vector3(13.0f * W, roofH + 2.0f, 2.2f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_LeftWing_Far", new Vector3(-18.0f * W, dropY + 5.2f, mainZ + 7.5f * W), new Vector3(13.0f * W, roofH + 2.0f, 2.2f), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_RightWing_Back", new Vector3(23.5f * W, dropY + 5.2f, mainZ + 2.0f * W), new Vector3(2.2f, roofH + 2.0f, 17.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_RightWing_Front", new Vector3(18.0f * W, dropY + 5.2f, mainZ - 5.5f * W), new Vector3(13.0f * W, roofH + 2.0f, 2.2f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_RightWing_Far", new Vector3(18.0f * W, dropY + 5.2f, mainZ + 9.5f * W), new Vector3(13.0f * W, roofH + 2.0f, 2.2f), Quaternion.identity, stoneMat);

        CreateSlab(root.transform, "Cave_Hall_Roof", new Vector3(0f, dropY + roofH, mainZ + 1.0f * W), new Vector3(50.0f * W, 1.8f, 34.0f * W), Quaternion.identity, stoneMat);
        // Framed wide open portal leading cleanly from MainHall into DeepChamber
        CreateSlab(root.transform, "Cave_DeepPortalL", new Vector3(-13.5f * W * 0.72f, dropY + 5.2f, mainZ + 14.0f * W), new Vector3(12.0f * W, roofH + 2.5f, 2.4f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_DeepPortalR", new Vector3(13.5f * W * 0.72f, dropY + 5.2f, mainZ + 14.0f * W), new Vector3(12.0f * W, roofH + 2.5f, 2.4f), Quaternion.identity, stoneMat);
        CreateSlab(root.transform, "Cave_DeepPortalLintel", new Vector3(0f, dropY + roofH - 1.2f, mainZ + 14.0f * W), new Vector3(16.0f * W, 2.8f, 2.4f), Quaternion.identity, stoneMat);

        if (!descendingBurrow && boulderPref != null)
        {
            for (int r = 0; r < 3; r++)
            {
                GameObject ridge = Instantiate(boulderPref, root.transform);
                ridge.name = $"Cave_RidgeHill_{r}";
                ridge.transform.localPosition = new Vector3((r - 1) * 3.4f, 4.8f, 9.5f + (r % 2) * 3.0f);
                ridge.transform.localScale = new Vector3(3.8f, 2.1f, 4.6f);
                foreach (var mr in ridge.GetComponentsInChildren<Renderer>(true)) mr.sharedMaterial = stoneMat;
            }
        }

        // Ceiling Stalactites & Crystal Clusters
        GameObject archPref = AshboundAssetRegistry.GetPrefab("Cave_Archway_3D");
        if (archPref != null)
        {
            GameObject arch = Instantiate(archPref, root.transform);
            arch.name = "Cave_Archway_Sculpt";
            arch.transform.localScale = new Vector3(1.45f, 1.35f, 1.0f);
            foreach (Collider ac in arch.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(ac);
                else DestroyImmediate(ac);
            }
        }
        GameObject stalPref = AshboundAssetRegistry.GetPrefab("Cave_Stalactite_3D");
        GameObject crysPref = AshboundAssetRegistry.GetPrefab("Cave_CrystalCluster_3D");

        for (int s = 0; s < 7; s++)
        {
            float zOff = (descendingBurrow ? 13.5f : 8.5f) + s * 4.4f;
            float xOff = (s % 2 == 0 ? -3.8f : 3.8f);
            float ceilingY = s < 2 && descendingBurrow ? 1.0f : (dropY + 5.2f);
            float floorBaseY = s < 2 && descendingBurrow ? -4.2f : dropY + 0.45f;
            if (stalPref != null)
            {
                GameObject st = Instantiate(stalPref, root.transform);
                st.name = $"Cave_Stalactite_{s}";
                foreach (Collider sc in st.GetComponentsInChildren<Collider>(true))
                {
                    if (Application.isPlaying) Destroy(sc);
                    else DestroyImmediate(sc);
                }
                st.transform.localPosition = new Vector3(xOff, ceilingY, zOff);
                st.transform.localRotation = Quaternion.Euler(0f, s * 42f, 0f);
            }
            if (crysPref != null && s >= 2)
            {
                GameObject cr = Instantiate(crysPref, root.transform);
                cr.name = $"Cave_CrystalCluster_{s}";
                cr.transform.localPosition = new Vector3(-xOff * 1.4f, floorBaseY, zOff);
                cr.transform.localRotation = Quaternion.Euler(0f, s * 55f, 0f);
                foreach (var mr in cr.GetComponentsInChildren<MeshRenderer>(true)) mr.sharedMaterial = crystalMat;
            }
        }

        // 4. Populate Rich Ore Veins throughout 3x Expanded Main Hall & Wings
        SpawnOreVein(root.transform, primaryOre, new Vector3(-17.5f * W, dropY + 0.4f, mainZ - 3.0f * W), crystalColor);
        SpawnOreVein(root.transform, primaryOre, new Vector3(-18.2f * W, dropY + 0.4f, mainZ + 3.5f * W), crystalColor);
        SpawnOreVein(root.transform, secondaryOre, new Vector3(-10.5f * W, dropY + 0.4f, mainZ - 1.5f * W), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, primaryOre, new Vector3(17.5f * W, dropY + 0.4f, mainZ - 0.5f * W), crystalColor);
        SpawnOreVein(root.transform, secondaryOre, new Vector3(18.0f * W, dropY + 0.4f, mainZ + 5.2f * W), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, secondaryOre, new Vector3(-7.2f * W, dropY + 0.4f, mainZ + 8.5f * W), new Color(0.55f, 0.58f, 0.62f));
        SpawnOreVein(root.transform, primaryOre, new Vector3(7.2f * W, dropY + 0.4f, mainZ + 9.2f * W), crystalColor);
        SpawnOreVein(root.transform, secondaryOre, new Vector3(0f, dropY + 0.4f, mainZ + 6.0f * W), new Color(0.55f, 0.58f, 0.62f));
        AddPointLight(root.transform, "MainHallLightL", new Vector3(-14.0f * W, dropY + 5.5f, mainZ), crystalColor, 34f, 2.0f);
        AddPointLight(root.transform, "MainHallLightR", new Vector3(14.0f * W, dropY + 5.5f, mainZ), crystalColor, 34f, 2.0f);
        AddPointLight(root.transform, "MainHallLightC", new Vector3(0f, dropY + 6.5f, mainZ), new Color(0.95f, 0.85f, 0.68f), 40f, 1.8f);

        // 5. Populate Aggressive Pitch-Dark Cave Creatures (Cave Stalkers + Swooping Cave Bats!)
        for (int m = 0; m < monsterCount; m++)
        {
            bool spawnBat = (m % 2 == 1);
            GameObject mon = new GameObject($"{caveName}_{(spawnBat ? "Bat" : "Stalker")}_{m}");
            mon.transform.SetParent(root.transform, false);
            float mx = (m == 0 ? -4.0f : (m == 1 ? 4.5f : (m == 2 ? -13.0f : 13.0f))) * W;
            float mz = m < 2 ? (mainZ - 4.5f * W + m * 6.5f * W) : (mainZ + 1.5f * W);
            mon.transform.localPosition = new Vector3(mx, dropY + 0.45f, mz);
            mon.AddComponent<CapsuleCollider>();
            CaveMonsterAI ai = mon.AddComponent<CaveMonsterAI>();
            ai.isBat = spawnBat;
            ai.monsterTitle = hasPuzzleVault ? "Void Vault Crawler" : (spawnBat ? "Cave Shadow Bat" : "Cavern Stalker");
            ai.maxHealth = spawnBat ? 55f : (hasPuzzleVault ? 110f : 85f);
            ai.attackDamage = spawnBat ? 9f : 12f;
            ai.moveSpeed = spawnBat ? 5.6f : 4.5f;
            ai.currentHealth = ai.maxHealth;
        }

        // 6. Back Wall OR Puzzle-Locked Vault Chamber OR Multi-Stage Crawl + Squeeze Deep Sanctuary!
        if (hasPuzzleVault)
        {
            BuildPuzzleVaultWing(root.transform, stoneMat, floorMat, crystalMat, dropY, mainZ, W);
        }
        else
        {
            float deepStart = mainZ + 14.0f * W;
            // Stage A: Low Crouch Crawl Passage (generous 1.65m crouch clearance & 4.2m wide so crouching players pass smoothly!)
            float crawlZ = deepStart + 4.8f;
            CreateSlab(root.transform, "Cave_Floor_CrawlTunnel", new Vector3(0f, dropY - 1.1f, crawlZ), new Vector3(14.0f * W, 3.0f, 11.5f), Quaternion.identity, floorMat);
            CreateSlab(root.transform, "Cave_Crawl_WallL", new Vector3(-4.9f * W, dropY + 4.4f, crawlZ), new Vector3(6.4f * W, roofH + 1.5f, 11.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Crawl_WallR", new Vector3(4.9f * W, dropY + 4.4f, crawlZ), new Vector3(6.4f * W, roofH + 1.5f, 11.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Crawl_LowCeiling", new Vector3(0f, dropY + 3.05f, crawlZ), new Vector3(5.6f * W, 1.45f, 10.4f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Crawl_UpperSeal", new Vector3(0f, dropY + 5.4f, crawlZ), new Vector3(6.2f * W, 4.6f, 10.6f), Quaternion.identity, stoneMat);
            AddPointLight(root.transform, "CrawlHintGlow", new Vector3(0f, dropY + 1.55f, deepStart - 0.6f), crystalColor, 16f, 1.8f);

            // Stage B: 3x Expanded Mid Chamber
            float midZ = deepStart + 10.0f + 7.5f * W;
            CreateSlab(root.transform, "Cave_Floor_MidChamber", new Vector3(0f, dropY - 1.1f, midZ), new Vector3(20.0f * W, 3.0f, 15.0f * W), Quaternion.identity, floorMat);
            CreateSlab(root.transform, "Cave_MidFrontShoulderL", new Vector3(-6.4f * W, dropY + 4.4f, deepStart + 10.0f), new Vector3(8.6f * W, roofH + 1.5f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MidFrontShoulderR", new Vector3(6.4f * W, dropY + 4.4f, deepStart + 10.0f), new Vector3(8.6f * W, roofH + 1.5f, 2.2f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MidWallL", new Vector3(-9.6f * W, dropY + 4.4f, midZ), new Vector3(2.2f, roofH + 1.5f, 15.0f * W), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MidWallR", new Vector3(9.6f * W, dropY + 4.4f, midZ), new Vector3(2.2f, roofH + 1.5f, 15.0f * W), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_MidRoof", new Vector3(0f, dropY + roofH, midZ), new Vector3(22.0f * W, 1.8f, 17.0f * W), Quaternion.identity, stoneMat);
            SpawnOreVein(root.transform, primaryOre, new Vector3(-5.8f * W, dropY + 0.4f, midZ - 1.5f * W), crystalColor);
            SpawnOreVein(root.transform, secondaryOre, new Vector3(5.8f * W, dropY + 0.4f, midZ + 1.5f * W), crystalColor);
            AddPointLight(root.transform, "MidChamberGlow", new Vector3(0f, dropY + 5.2f, midZ), crystalColor, 32f, 2.0f);

            // Stage C: Walkable & Squeezable Narrow Crevice Passage (never solid-blocked, 2.4m walk gap + quick [E] dash trigger)
            float squeezeZ = midZ + 7.5f * W + 1.8f;
            CreateSlab(root.transform, "Cave_Floor_Squeeze", new Vector3(0f, dropY - 1.1f, squeezeZ), new Vector3(14.0f * W, 3.0f, 5.5f), Quaternion.identity, floorMat);
            CreateSlab(root.transform, "Cave_Crevice_PinchL", new Vector3(-5.6f * W, dropY + 4.4f, squeezeZ), new Vector3(9.4f * W, roofH + 1.5f, 3.8f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Crevice_PinchR", new Vector3(5.6f * W, dropY + 4.4f, squeezeZ), new Vector3(9.4f * W, roofH + 1.5f, 3.8f), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Crevice_Roof", new Vector3(0f, dropY + roofH, squeezeZ), new Vector3(22.0f * W, 1.8f, 5.8f), Quaternion.identity, stoneMat);

            GameObject squeezeObj = new GameObject("Cave_CreviceSqueezePassage");
            squeezeObj.transform.SetParent(root.transform, false);
            squeezeObj.transform.localPosition = new Vector3(0f, dropY + 1.6f, squeezeZ);
            BoxCollider sqCol = squeezeObj.AddComponent<BoxCollider>();
            sqCol.isTrigger = true;
            sqCol.size = new Vector3(2.3f, 3.4f, 3.0f);
            CaveSqueezePassage sqPassage = squeezeObj.AddComponent<CaveSqueezePassage>();
            sqPassage.sideAWorld = root.transform.TransformPoint(new Vector3(0f, dropY + 1.45f, squeezeZ - 3.8f));
            sqPassage.sideBWorld = root.transform.TransformPoint(new Vector3(0f, dropY + 1.45f, squeezeZ + 3.8f));
            AddPointLight(root.transform, "CreviceBeckonLight", new Vector3(0f, dropY + 2.1f, squeezeZ + 2.5f), crystalColor, 20f, 2.2f);

            // Stage D: 3x Expanded Deep Sanctuary
            float sanctZ = squeezeZ + 1.8f + 9.0f * W;
            CreateSlab(root.transform, "Cave_Floor_DeepChamber", new Vector3(0f, dropY - 1.1f, sanctZ), new Vector3(20.0f * W, 3.0f, 18.0f * W), Quaternion.identity, floorMat);
            CreateSlab(root.transform, "Cave_DeepWallL", new Vector3(-9.6f * W, dropY + 4.8f, sanctZ), new Vector3(2.2f, roofH + 2.0f, 18.0f * W), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_DeepWallR", new Vector3(9.6f * W, dropY + 4.8f, sanctZ), new Vector3(2.2f, roofH + 2.0f, 18.0f * W), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_DeepRoof", new Vector3(0f, dropY + roofH, sanctZ), new Vector3(22.0f * W, 1.8f, 20.0f * W), Quaternion.identity, stoneMat);
            CreateSlab(root.transform, "Cave_Wall_Back", new Vector3(0f, dropY + 4.8f, sanctZ + 8.6f * W), new Vector3(22.0f * W, roofH + 2.0f, 2.2f), Quaternion.identity, stoneMat);
            SpawnOreVein(root.transform, primaryOre, new Vector3(-5.5f * W, dropY + 0.4f, sanctZ + 1.0f * W), crystalColor);
            SpawnOreVein(root.transform, secondaryOre, new Vector3(5.5f * W, dropY + 0.4f, sanctZ + 1.0f * W), crystalColor);
            AddPointLight(root.transform, "SanctuaryGlow", new Vector3(0f, dropY + 5.2f, sanctZ + 1.5f), crystalColor, 34f, 2.4f);

            // Sanctuary Cave Stalker Guardian
            GameObject deepMon = new GameObject($"{caveName}_SanctuaryGuardian");
            deepMon.transform.SetParent(root.transform, false);
            deepMon.transform.localPosition = new Vector3(0f, dropY + 0.45f, sanctZ - 1.5f);
            deepMon.AddComponent<CapsuleCollider>();
            CaveMonsterAI deepAi = deepMon.AddComponent<CaveMonsterAI>();
            deepAi.isBat = false;
            deepAi.monsterTitle = "Sanctuary Stalker";
            deepAi.maxHealth = 105f;
            deepAi.attackDamage = 14f;
            deepAi.moveSpeed = 4.6f;
            deepAi.currentHealth = deepAi.maxHealth;

            if (caveName == "Cave_1_IronCavern")
            {
                GameObject core1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                core1.name = "ShipCore_ship_core_1";
                core1.transform.SetParent(root.transform, false);
                core1.transform.localPosition = new Vector3(0f, dropY + 1.05f, sanctZ + 4.5f);
                core1.transform.localScale = Vector3.one * 0.62f;
                core1.GetComponent<Renderer>().material.color = new Color(0.32f, 0.90f, 0.42f);
                SphereCollider cb = core1.GetComponent<SphereCollider>();
                cb.isTrigger = true;
                cb.radius = 2.0f;
                ShipCorePickup sp1 = core1.AddComponent<ShipCorePickup>();
                sp1.itemId = "ship_core_1";
                sp1.coreTitle = "Heartwood Ship Core #1";
            }
            else if (caveName == "Cave_1B_SmugglerHollow")
            {
                GameObject ledger = new GameObject("SmugglerVault_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, sanctZ + 4.0f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "SMUGGLER'S HIDDEN LEDGER";
                lb.boardBody = "We cached the pure emerald crystals & forged iron deeper inside this hollow before the landslide trapped us.\n\nIf you dug your way in here, claim the ore veins — and watch out for the Arctic Rune Vault across the NW bridge!";
                lb.EnsureBoardColliderAndVisual();
            }
            else if (caveName == "Cave_2_BrimstoneGrotto")
            {
                GameObject ledger = new GameObject("DesertBrimstone_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, sanctZ + 4.0f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "BRIMSTONE MINERS' CHRONICLE";
                lb.boardBody = "The desert sun drove us deep into this sulfur cavern. Brimstone & black coal veins line the sandstone walls.\n\nWe spotted a smoking volcanic atoll to the far South-East — timber piers stretch toward it from the eastern shore.";
                lb.EnsureBoardColliderAndVisual();
            }
            else if (caveName == "Cave_4_ObsidianCaldera")
            {
                GameObject core4 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                core4.name = "ShipCore_ship_core_4";
                core4.transform.SetParent(root.transform, false);
                core4.transform.localPosition = new Vector3(0f, dropY + 1.05f, sanctZ + 6.0f);
                core4.transform.localScale = Vector3.one * 0.65f;
                Material core4Mat = core4.GetComponent<Renderer>().material;
                core4Mat.color = new Color(1.0f, 0.36f, 0.08f);
                core4Mat.EnableKeyword("_EMISSION");
                core4Mat.SetColor("_EmissionColor", new Color(1.0f, 0.32f, 0.05f) * 1.4f);
                SphereCollider cb4 = core4.GetComponent<SphereCollider>();
                cb4.isTrigger = true;
                cb4.radius = 2.0f;
                ShipCorePickup sp4 = core4.AddComponent<ShipCorePickup>();
                sp4.itemId = "ship_core_4";
                sp4.coreTitle = "Obsidian Thermal Core #4";

                GameObject ledger = new GameObject("VolcanicCaldera_StoryBoard");
                ledger.transform.SetParent(root.transform, false);
                ledger.transform.localPosition = new Vector3(0f, dropY + 0.35f, sanctZ + 3.2f);
                ledger.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var lb = ledger.AddComponent<IslandLoreBoard>();
                lb.boardTitle = "CAPTAIN'S STORM SECRET";
                lb.boardBody = "Only the Obsidian Thermal Core (#4) forged in this magma caldera can melt the Arctic pack ice trapping our vessel.\n\nClaim Core #4, gather Sulfur & Rare Crystals, then unite all FOUR Ship Cores at the Northern Arctic Cove!";
                lb.EnsureBoardColliderAndVisual();
            }
        }

        if (pickaxeSealed)
        {
            GameObject pSeal = new GameObject("PickaxeBreakable_BoulderSeal");
            pSeal.transform.SetParent(root.transform, false);
            pSeal.transform.localPosition = new Vector3(0f, -0.25f, 0.10f);
            var seal = pSeal.AddComponent<PickaxeCaveSeal>();
            seal.EnsureSetup();

            SpawnExteriorCaveGroundSign(root.transform, "CaveGroundSign_Pickaxe",
                new Vector3(-4.8f, 0f, -8.2f),
                "IRON CAVERN (PICKAXE)",
                "Heavy granite boulders sealed the Twin-Peak Iron Cavern.\n\nCraft or equip a Pickaxe and swing [LMB] at the blocked boulders to shatter a passage inside!");
        }

        if (shovelSealed)
        {
            GameObject sealGo = new GameObject("ShovelDiggable_LandslideSeal");
            sealGo.transform.SetParent(root.transform, false);
            sealGo.transform.localPosition = new Vector3(0f, -0.30f, -0.45f);
            var dig = sealGo.AddComponent<ShovelDiggableCaveEntrance>();
            dig.EnsureSetup();

            SpawnExteriorCaveGroundSign(root.transform, "CaveGroundSign_Shovel",
                new Vector3(-4.8f, 0f, -8.2f),
                "BURIED HOLLOW (SHOVEL)",
                "Wet mud and broken storm timbers buried this underground smuggler hollow.\n\nGrab the Shovel by the shipwreck (or craft one) and dig [LMB / E] to excavate the tunnel!");
        }

        // Register subterranean dry cave bounds for WaterHazard & ocean surface sealing
        DryCaveZones.Add(new CaveDryBounds
        {
            root = root.transform,
            minX = -26.0f * W, maxX = 26.0f * W,
            minY = dropY - 4.0f, maxY = dropY + roofH + 6.0f,
            minZ = 1.5f, maxZ = mainZ + 44.0f * W
        });

        // 6.5 Carve Terrain Holes strictly inside enclosed cave floors so subterranean caves descend below Island 1 surface cleanly
        CarveInteriorTerrainHoles(root.transform, descendingBurrow, mainZ);

        // 7. Bake NavMeshSurface for interior monster pathing
        NavMeshSurface surface = root.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
    }

    private void BuildPuzzleVaultWing(Transform caveRoot, Material stoneMat, Material floorMat, Material crystalMat, float dropY, float mainZ, float W = 1.75f)
    {
        float gateZ = mainZ + 14.0f * W;
        float vz = gateZ + 9.0f * W;
        // 3x Expanded Sealed Vault chamber aligned cleanly behind Cave_DeepPortal
        CreateSlab(caveRoot, "Vault_Floor", new Vector3(0f, dropY - 1.1f, vz), new Vector3(18.0f * W, 3.0f, 18.0f * W), Quaternion.identity, floorMat);
        CreateSlab(caveRoot, "Vault_Wall_L", new Vector3(-8.5f * W, dropY + 5.2f, vz), new Vector3(2.2f, 13.0f, 18.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Wall_R", new Vector3(8.5f * W, dropY + 5.2f, vz), new Vector3(2.2f, 13.0f, 18.0f * W), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Wall_Back", new Vector3(0f, dropY + 5.2f, vz + 8.5f * W), new Vector3(19.0f * W, 13.0f, 2.2f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "Vault_Roof", new Vector3(0f, dropY + 12.2f, vz), new Vector3(19.5f * W, 1.8f, 19.0f * W), Quaternion.identity, stoneMat);

        // Arch sides around the Vault Gate
        CreateSlab(caveRoot, "VaultFrameL", new Vector3(-5.0f * W * 0.72f, dropY + 4.8f, gateZ), new Vector3(7.0f * W, 11.2f, 2.0f), Quaternion.identity, stoneMat);
        CreateSlab(caveRoot, "VaultFrameR", new Vector3(5.0f * W * 0.72f, dropY + 4.8f, gateZ), new Vector3(7.0f * W, 11.2f, 2.0f), Quaternion.identity, stoneMat);

        // Moving Sealed Rune Gate
        GameObject gateObj = CreateSlab(caveRoot, "Cave_RunePuzzleGate", new Vector3(0f, dropY + 2.6f, gateZ),
            new Vector3(5.2f, 5.2f, 1.2f), Quaternion.identity, crystalMat);
        CaveRunePuzzleGate gate = gateObj.AddComponent<CaveRunePuzzleGate>();

        // 3 Rune Pillars scattered inside the outer 3x hall (Flame -> Frost -> Sun)
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Flame, new Vector3(-7.2f * W, dropY + 0.4f, mainZ - 6.0f * W), stoneMat);
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Frost, new Vector3(7.2f * W, dropY + 0.4f, mainZ + 2.0f * W), stoneMat);
        SpawnRunePillar(caveRoot, gate, CaveRuneKind.Sun, new Vector3(-6.8f * W, dropY + 0.4f, mainZ + 7.0f * W), stoneMat);

        // Vault Pedestal + Sailor's Lighter #3 + Cryo-Core Ship Core #3 inside locked room
        CreateSlab(caveRoot, "Vault_Altar", new Vector3(0f, dropY + 0.8f, vz + 1.5f), new Vector3(2.8f, 0.8f, 1.8f), Quaternion.identity, stoneMat);
        AddPointLight(caveRoot, "VaultGlow", new Vector3(0f, dropY + 4.8f, vz + 1.5f), new Color(1.0f, 0.85f, 0.35f), 28f, 2.8f);

        // Lighter #3
        GameObject lighter3 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lighter3.name = "LighterPickup_3";
        lighter3.transform.SetParent(caveRoot, false);
        lighter3.transform.localPosition = new Vector3(-0.55f, dropY + 1.45f, vz + 1.5f);
        lighter3.transform.localScale = new Vector3(0.28f, 0.42f, 0.22f);
        lighter3.GetComponent<Renderer>().material.color = new Color(1f, 0.72f, 0.18f);
        BoxCollider lb = lighter3.GetComponent<BoxCollider>();
        lb.isTrigger = true;
        lb.size = new Vector3(2.8f, 3.0f, 2.8f);
        LighterWorldPickup lp = lighter3.AddComponent<LighterWorldPickup>();
        lp.lighterIndex = 3;
        lp.discoveryNote = "Unlocked Sailor's Lighter #3 inside the Ancient Arctic Rune Vault!";

        // Ship Core #3
        GameObject core3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core3.name = "ShipCore_ship_core_3";
        core3.transform.SetParent(caveRoot, false);
        core3.transform.localPosition = new Vector3(0.55f, dropY + 1.55f, vz + 1.5f);
        core3.transform.localScale = Vector3.one * 0.62f;
        core3.GetComponent<Renderer>().material.color = new Color(0.28f, 0.88f, 1.0f);
        SphereCollider cb = core3.GetComponent<SphereCollider>();
        cb.isTrigger = true;
        cb.radius = 2.0f;
        ShipCorePickup sp = core3.AddComponent<ShipCorePickup>();
        sp.itemId = "ship_core_3";
        sp.coreTitle = "Cryo-Core Ship Core #3";

        GameObject vaultLog = new GameObject("ArcticVault_StoryBoard");
        vaultLog.transform.SetParent(caveRoot, false);
        vaultLog.transform.localPosition = new Vector3(0f, dropY + 0.4f, vz - 1.5f);
        vaultLog.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        var vlb = vaultLog.AddComponent<IslandLoreBoard>();
        vlb.boardTitle = "ANCIENT RUNE VAULT RECORD";
        vlb.boardBody = "Flame, Frost, and Sun align the Cryo-Core seal.\n\nCarry all three Ship Cores to the broken Escape Ship at the Northern Arctic Cove to repair the vessel and escape Ashbound!";
        vlb.EnsureBoardColliderAndVisual();
    }

    private void SpawnRunePillar(Transform parent, CaveRunePuzzleGate gate, CaveRuneKind kind, Vector3 localPos, Material stoneMat)
    {
        GameObject pillarGo = new GameObject($"RunePillar_{kind}");
        pillarGo.transform.SetParent(parent, false);
        pillarGo.transform.localPosition = localPos;

        GameObject pillarPref = AshboundAssetRegistry.GetPrefab("Cave_RunePillar_3D");
        if (pillarPref != null)
        {
            Instantiate(pillarPref, pillarGo.transform);
        }
        else
        {
            CreateSlab(pillarGo.transform, "Column", new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 1.8f, 0.85f), Quaternion.identity, stoneMat);
        }

        GameObject gem = CreateSlab(pillarGo.transform, "RuneCrystal", new Vector3(0f, 2.05f, 0f),
            new Vector3(0.45f, 0.55f, 0.45f), Quaternion.Euler(45f, 45f, 0f), new Material(stoneMat), withCollider: false);

        BoxCollider box = pillarGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = new Vector3(0f, 1.2f, 0f);
        box.size = new Vector3(1.6f, 2.5f, 1.6f);

        Light l = AddPointLight(pillarGo.transform, "RuneLight", new Vector3(0f, 2.2f, 0f), Color.white, 7f, 0.4f);

        CaveRunePillar p = pillarGo.AddComponent<CaveRunePillar>();
        p.runeKind = kind;
        p.linkedGate = gate;
        p.crystalRenderer = gem.GetComponent<Renderer>();
        p.crystalLight = l;
        gate.pillars.Add(p);
    }

    private void SpawnOreVein(Transform parent, CaveOreKind kind, Vector3 localPos, Color tint)
    {
        GameObject vein = new GameObject($"OreVein_{kind}");
        vein.transform.SetParent(parent, false);
        vein.transform.localPosition = localPos;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material baseMat = new Material(shader) { color = new Color(0.28f, 0.28f, 0.30f) };
        Material oreMat = new Material(shader)
        {
            color = kind switch
            {
                CaveOreKind.Coal => new Color(0.10f, 0.10f, 0.12f),
                CaveOreKind.Iron => new Color(0.56f, 0.48f, 0.44f),
                CaveOreKind.Sulfur => new Color(0.95f, 0.82f, 0.18f),
                CaveOreKind.RareCrystal => tint,
                _ => Color.gray
            }
        };

        string oreKey = kind switch
        {
            CaveOreKind.Coal => "Cave_OreCoal_3D",
            CaveOreKind.Iron => "Cave_OreIron_3D",
            CaveOreKind.Sulfur => "Cave_OreSulfur_3D",
            CaveOreKind.RareCrystal => "Cave_OreCrystal_3D",
            _ => null
        };
        GameObject orePref = !string.IsNullOrEmpty(oreKey) ? AshboundAssetRegistry.GetPrefab(oreKey) : null;
        if (orePref != null)
        {
            Instantiate(orePref, vein.transform);
            BoxCollider oreCol = vein.AddComponent<BoxCollider>();
            oreCol.center = new Vector3(0f, 0.55f, 0f);
            oreCol.size = new Vector3(1.4f, 1.1f, 1.3f);
        }
        else
        {
            CreateSlab(vein.transform, "RockBase", new Vector3(0f, 0.55f, 0f), new Vector3(1.4f, 1.1f, 1.3f), Quaternion.identity, baseMat);
            CreateSlab(vein.transform, "MineralChunk", new Vector3(0f, 1.05f, 0f), new Vector3(0.65f, 0.7f, 0.65f), Quaternion.Euler(20f, 30f, 15f), oreMat, withCollider: false);
        }

        CaveOreNode node = vein.AddComponent<CaveOreNode>();
        node.oreKind = kind;
    }

    private static GameObject CreateSlab(Transform parent, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot,
        Material mat, bool withCollider = true)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        if (!withCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;

        // Only walkable cave Floor & Ramp slabs should enter NavMeshSurface (prevents spiders from pathing onto roofs/walls!)
        bool isWalkableSurface = name.Contains("Floor") || name.Contains("Ramp");
        if (!isWalkableSurface)
        {
            var navMod = go.AddComponent<NavMeshModifier>();
            navMod.ignoreFromBuild = true;
        }
        return go;
    }

    private static void CreateRampConnecting(Transform parent, string name, float zStart, float yTopStart, float zEnd, float yTopEnd,
        float width, float thickness, Material mat, bool isWalkableSurface, float xOffset = 0f)
    {
        float dz = zEnd - zStart;
        float dy = yTopEnd - yTopStart;
        float len = Mathf.Sqrt(dz * dz + dy * dy);
        float pitchDeg = -Mathf.Atan2(dy, dz) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(pitchDeg, 0f, 0f);
        Vector3 midTop = new Vector3(xOffset, 0.5f * (yTopStart + yTopEnd), 0.5f * (zStart + zEnd));
        Vector3 center = midTop - (rot * Vector3.up) * (thickness * 0.5f);
        GameObject slab = CreateSlab(parent, name, center, new Vector3(width, thickness, len), rot, mat);
        if (isWalkableSurface && slab.GetComponent<NavMeshModifier>() != null)
        {
            var nm = slab.GetComponent<NavMeshModifier>();
            nm.ignoreFromBuild = false;
        }
    }

    private static Light AddPointLight(Transform parent, string name, Vector3 localPos, Color color, float range, float intensity)
    {
        GameObject lo = new GameObject(name);
        lo.transform.SetParent(parent, false);
        lo.transform.localPosition = localPos;
        Light l = lo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        // Keep interior caves genuinely pitch-dark like night (tiny eerie crystal glints only — requires Torch!)
        bool isRune = name.Contains("RuneLight");
        l.range = isRune ? range : Mathf.Min(range * 0.34f, 10.5f);
        l.intensity = isRune ? intensity : Mathf.Min(intensity * 0.16f, 0.38f);
        return l;
    }

    private static void CarveInteriorTerrainHoles(Transform caveRoot, bool descendingBurrow, float mainZ)
    {
        // 1. Cut REAL physical opening directly out of Island 1's FBX Mesh & MeshCollider (final_map3_Mesh_Hierarchy)!
        GameObject map3Root = GameObject.Find("final_map3_Mesh_Hierarchy");
        if (map3Root != null)
        {
            CarveIslandMeshOpenings(map3Root.transform, caveRoot, descendingBurrow);
        }

        // 2. Also handle Unity Terrain if present on biome islands
        Terrain terrain = Terrain.activeTerrain;
        if (terrain == null || terrain.terrainData == null) return;
        TerrainData td = terrain.terrainData;
        if (!td.name.EndsWith("(Clone)"))
        {
            td = Instantiate(td);
            td.name = terrain.terrainData.name + "(Clone)";
            terrain.terrainData = td;
            TerrainCollider tc = terrain.GetComponent<TerrainCollider>();
            if (tc != null) tc.terrainData = td;
        }

        int res = td.holesResolution;
        if (res <= 4) return;
        Vector3 tPos = terrain.transform.position;
        Vector3 tSize = td.size;

        void PunchBox(float minLX, float maxLX, float minLZ, float maxLZ)
        {
            int hx0 = int.MaxValue, hz0 = int.MaxValue, hx1 = int.MinValue, hz1 = int.MinValue;
            Vector3[] corners =
            {
                caveRoot.TransformPoint(minLX, 0f, minLZ),
                caveRoot.TransformPoint(maxLX, 0f, minLZ),
                caveRoot.TransformPoint(minLX, 0f, maxLZ),
                caveRoot.TransformPoint(maxLX, 0f, maxLZ)
            };
            foreach (Vector3 w in corners)
            {
                int hx = Mathf.Clamp(Mathf.RoundToInt(((w.x - tPos.x) / tSize.x) * (res - 1)), 0, res - 1);
                int hz = Mathf.Clamp(Mathf.RoundToInt(((w.z - tPos.z) / tSize.z) * (res - 1)), 0, res - 1);
                hx0 = Mathf.Min(hx0, hx); hx1 = Mathf.Max(hx1, hx);
                hz0 = Mathf.Min(hz0, hz); hz1 = Mathf.Max(hz1, hz);
            }
            int wCount = Mathf.Clamp(hx1 - hx0 + 1, 1, res - hx0);
            int hCount = Mathf.Clamp(hz1 - hz0 + 1, 1, res - hz0);
            bool[,] patch = td.GetHoles(hx0, hz0, wCount, hCount);
            for (int iz = 0; iz < hCount; iz++)
                for (int ix = 0; ix < wCount; ix++)
                    patch[iz, ix] = false;
            td.SetHoles(hx0, hz0, patch);
        }

        if (descendingBurrow)
        {
            PunchBox(-2.4f, 2.4f, -0.6f, 16.0f);
            PunchBox(-7.4f, 7.4f, mainZ - 9.5f, mainZ + 9.5f);
        }
        else
        {
            PunchBox(-4.2f, 4.2f, 2.2f, 16.0f);
            PunchBox(-7.4f, 7.4f, mainZ - 9.0f, mainZ + 9.5f);
        }
        td.SyncTexture(TerrainData.HolesTextureName);
    }

    private static void CarveIslandMeshOpenings(Transform islandRoot, Transform caveRoot, bool descendingBurrow)
    {
        float halfW = descendingBurrow ? 3.85f : 3.60f;
        float minLZ = descendingBurrow ? -0.15f : 0.05f;
        float maxLZ = descendingBurrow ? 11.5f : 44.0f;
        float maxRelY = descendingBurrow ? 3.85f : 12.0f;
        float minRelY = descendingBurrow ? -8.5f : -4.5f;

        bool PointInCut(Vector3 lp) =>
            lp.x >= -halfW && lp.x <= halfW &&
            lp.z >= minLZ && lp.z <= maxLZ &&
            lp.y >= minRelY && lp.y <= maxRelY;

        bool TriangleCrossesPortal(Vector3 a, Vector3 b, Vector3 c)
        {
            if (PointInCut(a) || PointInCut(b) || PointInCut(c)) return true;
            Vector3 cent = (a + b + c) / 3f;
            if (PointInCut(cent) || PointInCut((a + b) * 0.5f) || PointInCut((b + c) * 0.5f) || PointInCut((c + a) * 0.5f))
                return true;
            // Catch wide coarse hill triangles that cross right across the entrance tunnel even if all 3 vertices sit outside halfW
            Vector3 ab = (a + b) * 0.5f;
            Vector3 bc = (b + c) * 0.5f;
            Vector3 ca = (c + a) * 0.5f;
            if (PointInCut((cent + a) * 0.5f) || PointInCut((cent + b) * 0.5f) || PointInCut((cent + c) * 0.5f) ||
                PointInCut((ab + ca) * 0.5f) || PointInCut((ab + bc) * 0.5f) || PointInCut((bc + ca) * 0.5f))
                return true;
            return false;
        }

        MeshFilter[] mfs = islandRoot.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < mfs.Length; i++)
        {
            MeshFilter mf = mfs[i];
            if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;

            Mesh mesh = mf.sharedMesh;
            if (!mesh.name.EndsWith("_CaveCarved"))
            {
                mesh = Instantiate(mesh);
                mesh.name = mf.sharedMesh.name + "_CaveCarved";
                mf.sharedMesh = mesh;
            }

            Vector3[] verts = mesh.vertices;
            Vector3[] caveVerts = new Vector3[verts.Length];
            Transform tr = mf.transform;
            for (int v = 0; v < verts.Length; v++)
            {
                caveVerts[v] = caveRoot.InverseTransformPoint(tr.TransformPoint(verts[v]));
            }

            bool modified = false;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] tris = mesh.GetTriangles(s);
                var kept = new System.Collections.Generic.List<int>(tris.Length);
                for (int t = 0; t + 2 < tris.Length; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    Vector3 pa = caveVerts[a], pb = caveVerts[b], pc = caveVerts[c];

                    // Fast AABB reject in cave local coordinates
                    if (Mathf.Max(pa.x, Mathf.Max(pb.x, pc.x)) < -halfW || Mathf.Min(pa.x, Mathf.Min(pb.x, pc.x)) > halfW ||
                        Mathf.Max(pa.z, Mathf.Max(pb.z, pc.z)) < minLZ || Mathf.Min(pa.z, Mathf.Min(pb.z, pc.z)) > maxLZ ||
                        Mathf.Max(pa.y, Mathf.Max(pb.y, pc.y)) < minRelY || Mathf.Min(pa.y, Mathf.Min(pb.y, pc.y)) > maxRelY)
                    {
                        kept.Add(a); kept.Add(b); kept.Add(c);
                        continue;
                    }

                    if (TriangleCrossesPortal(pa, pb, pc))
                    {
                        modified = true;
                        continue;
                    }
                    kept.Add(a); kept.Add(b); kept.Add(c);
                }
                if (kept.Count != tris.Length)
                {
                    mesh.SetTriangles(kept, s);
                }
            }

            if (modified)
            {
                mesh.RecalculateBounds();
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (mc != null)
                {
                    mc.sharedMesh = null;
                    mc.sharedMesh = mesh;
                }
            }
        }
        Physics.SyncTransforms();
    }

    private static Vector3 SampleGroundPoint(Vector2 xz)
    {
        if (Physics.Raycast(new Vector3(xz.x, 45f, xz.y), Vector3.down, out RaycastHit hit, 75f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!WorldDropHelper.IsWaterCollider(hit.collider))
            {
                return hit.point;
            }
        }
        return new Vector3(xz.x, 2f, xz.y);
    }

    private static void SpawnExteriorCaveGroundSign(Transform caveRoot, string name, Vector3 localOffset, string title, string body)
    {
        // Standing wooden signpost planted solidly on exterior terrain outside cave stone mouth (ignoring cave apron meshes)
        Vector3 worldProbe = caveRoot.TransformPoint(localOffset);
        Vector3 groundPos = SampleGroundPointIgnoring(new Vector2(worldProbe.x, worldProbe.z), caveRoot);

        GameObject signGo = new GameObject(name);
        signGo.transform.SetParent(caveRoot, false);
        signGo.transform.position = groundPos;
        // Face directly outward along the player's approach path (-Z local is readable front -> point +Z into caveRoot.forward!)
        Vector3 lookInside = caveRoot.forward;
        lookInside.y = 0f;
        if (lookInside.sqrMagnitude > 0.01f)
            signGo.transform.rotation = Quaternion.LookRotation(lookInside.normalized, Vector3.up);

        var lb = signGo.AddComponent<IslandLoreBoard>();
        lb.isWallMounted = false;
        lb.boardTitle = title;
        lb.boardBody = body;
        lb.EnsureBoardColliderAndVisual();
    }

    private static Vector3 SampleGroundPointIgnoring(Vector2 xz, Transform ignoreRoot)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(xz.x, 80f, xz.y), Vector3.down, 160f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null) continue;
            if (ignoreRoot != null && c.transform.IsChildOf(ignoreRoot)) continue;
            if (WorldDropHelper.IsWaterCollider(c)) continue;
            return hits[i].point;
        }
        return SampleGroundPoint(xz);
    }
}
