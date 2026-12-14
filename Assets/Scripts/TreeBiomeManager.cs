using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public enum IslandBiomeType
{
    Temperate,
    Desert,
    Arctic
}

[System.Serializable]
public class IslandBiomeZone
{
    public string zoneName;
    public IslandBiomeType biomeType = IslandBiomeType.Temperate;
    public Collider islandCollider;
    public GameObject[] nativeTreePrefabs;
    public int targetTreeCount = 35;
}

/// <summary>
/// Handles intelligent placement of 3 tree types across the 3 colored biome zones,
/// large mining boulders, ground pickups (rocks & loose stones), and interactive grass.
/// Features:
/// - Balanced tree density with configurable target tree count (avoids cluttered forests).
/// - Dynamic tree respawning across the island when trees are cut down.
/// - Strict exclusion radius around player buildings (BuildableStructure) & Campfire.
/// - Rigorous river, ocean, beach, and steep cliff avoidance so trees only grow on valid soil.
/// - Smooth sprouting animation when new trees respawn.
/// </summary>
public class TreeBiomeManager : MonoBehaviour
{
    [Header("Tree Prefabs (3 Biome Types)")]
    public GameObject treeType1Prefab; // Light green zones (TREE.fbx / Oak)
    public GameObject treeType2Prefab; // Medium green zones (TREE_1.fbx / Birch)
    public GameObject treeType3Prefab; // Dark green zones (TREE_2.fbx / Pine)

    [Header("Multi-Island Biome Zones (Step 3 & Step 5)")]
    public List<IslandBiomeZone> extraIslandZones = new List<IslandBiomeZone>();

    public void RegisterIslandZone(string zoneName, IslandBiomeType biome, Collider col, GameObject[] prefabs, int targetCount = 35)
    {
        if (col == null) return;
        for (int i = 0; i < extraIslandZones.Count; i++)
        {
            if (extraIslandZones[i].islandCollider == col)
            {
                extraIslandZones[i].biomeType = biome;
                extraIslandZones[i].nativeTreePrefabs = prefabs;
                extraIslandZones[i].targetTreeCount = targetCount;
                return;
            }
        }
        extraIslandZones.Add(new IslandBiomeZone
        {
            zoneName = zoneName,
            biomeType = biome,
            islandCollider = col,
            nativeTreePrefabs = prefabs,
            targetTreeCount = targetCount
        });
    }

    [Header("Tree Density & Tuning")]
    [Tooltip("Target number of active trees across the island (clean, balanced, non-cluttered forest).")]
    public int targetTreeCount = 112;
    [Tooltip("Max attempts when searching for valid tree positions.")]
    public int treeSpawnAttempts = 1500;
    [Tooltip("Minimum distance between trees to prevent crowding.")]
    public float minTreeDistance = 11.5f;
    [Tooltip("Minimum distance from trees to mining boulders.")]
    public float minTreeToRockDist = 5.0f;

    [Header("Exclusion Zones (Forbidden Spawning Ranges)")]
    [Tooltip("Forbidden clearance radius around any player building (BuildableStructure) to prevent trees growing on bases.")]
    public float buildingExclusionRadius = 15.0f;
    [Tooltip("Safe clearance radius around the starting campfire.")]
    public float safeCampfireRadius = 16.0f;
    [Tooltip("Buffer distance from the river channel.")]
    public float riverExclusionRadius = 7.0f;
    [Tooltip("Minimum elevation for tree placement (guarantees trees never spawn in sea, ocean waves or tide).")]
    public float waterLevelThreshold = 2.5f;

    [Header("Dynamic Tree Respawning")]
    [Tooltip("Enables dynamic respawning of cut trees across the island.")]
    public bool enableTreeRespawn = true;
    [Tooltip("Delay in seconds before a cut tree respawns in a new valid location.")]
    public float treeRespawnDelay = 75.0f;
    [Tooltip("Interval between periodic population checks to replenish missing trees up to target count.")]
    public float treePopulationCheckInterval = 15.0f;

    [Header("Rock & Pickup Prefabs")]
    public GameObject boulderPrefab;       // Large mining boulder (ground rock.fbx)
    public GameObject boulderPrefab2;      // Large mining boulder variant (ground rock1.fbx)
    public GameObject pickupRockPrefab;    // Ground small rock pickup (ROCK.fbx)
    public GameObject pickupStonePrefab;   // Ground loose stone pickup (STONE.fbx)

    [Header("Living Environment (Bushes, Logs & Sticks)")]
    public GameObject berryBushPrefab;
    public GameObject fallenLogPrefab;
    public GameObject pickupStickPrefab;

    [Header("Terrain References")]
    public Texture2D terrainColorMap;
    public MeshCollider terrainCollider;

    [Header("Hierarchy Containers")]
    public Transform treesContainer;
    public Transform bouldersContainer;
    public Transform pickupsContainer;
    public Transform grassContainer;
    public Transform bushesContainer;
    public Transform fallenLogsContainer;
    public Transform sticksContainer;

    [Header("Other Environment Tuning")]
    public int boulderSpawnAttempts = 350;
    public int pickupSpawnAttempts = 450;
    public int grassSpawnAttempts = 3500;
    public int targetGrassCount = 950;
    public int berryBushSpawnAttempts = 150;
    public int targetBerryBushCount = 40;
    public int fallenLogSpawnAttempts = 80;
    public int targetFallenLogCount = 22;
    public int stickSpawnAttempts = 200;
    public int targetStickCount = 50;
    public float minBoulderDistance = 8.5f;
    public float minPickupDistance = 3.0f;
    public float minGrassDistance = 0.95f;

    [Header("Grass Assets")]
    public Material grassMaterial;

    private Mesh cachedGrassMesh1;
    private Mesh cachedGrassMesh2;
    private Mesh cachedGrassMesh3;
    private Mesh cachedTrampledMesh;

    // Runtime state tracking for respawning
    [System.Serializable]
    private struct PendingRespawn
    {
        public float respawnTime;
        public TreeKind kind;
    }
    private readonly List<PendingRespawn> pendingRespawns = new List<PendingRespawn>();
    private float populationCheckTimer = 0f;

    public static TreeBiomeManager Instance { get; private set; }

    [Header("Runtime Refresh")]
    public bool regenerateOnStart = false;

    void Awake()
    {
        // Standalone duplicate cleanup: if this instance is on a separate "TreeBiomeManager" object and another exists on "Managers", destroy this duplicate
        if (gameObject.name.Equals("TreeBiomeManager", System.StringComparison.OrdinalIgnoreCase))
        {
            TreeBiomeManager[] allTbms = FindObjectsByType<TreeBiomeManager>(FindObjectsInactive.Include);
            foreach (var tbm in allTbms)
            {
                if (tbm != this && (tbm.gameObject.name.Equals("Managers", System.StringComparison.OrdinalIgnoreCase) || tbm.terrainCollider != null))
                {
                    Debug.LogWarning("[TreeBiomeManager] Destroying duplicate standalone TreeBiomeManager GameObject in favor of Managers.");
                    Destroy(gameObject);
                    return;
                }
            }
        }

        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[TreeBiomeManager] Duplicate TreeBiomeManager found! Disabling redundant instance on " + gameObject.name);
            enabled = false;
            return;
        }
        Instance = this;
        if (targetTreeCount < 110) targetTreeCount = 112;
    }

    void Start()
    {
        EnsureContainers();
        EnsurePrefabsAndTerrain();
        EnsureFishSpawner();

        // 1. If trees/boulders are missing, spawn them!
        if (regenerateOnStart || treesContainer == null || treesContainer.childCount == 0)
        {
            Debug.Log("[TreeBiomeManager] Trees container empty! Generating fresh trees, boulders, and pickups onto island...");
            GenerateBiomes();
        }
        else
        {
            // Prune any existing overlapping trees, rock/berry overlaps, and upper-half mountain props
            PruneOverlappingTrees(minTreeDistance);
            PruneOverlappingAndHighMountainProps();

            // 2. If trees already exist but grass is missing, spawn rich interactive grass!
            if (grassContainer == null || grassContainer.childCount == 0)
            {
                Debug.Log("[TreeBiomeManager] Preserving existing trees, spawning dense interactive grass foliage...");
                SpawnGrass();
            }
        }
    }

    void Update()
    {
        if (!Application.isPlaying || !enableTreeRespawn) return;

        // Process queued respawns when timer matures
        if (pendingRespawns.Count > 0)
        {
            for (int i = pendingRespawns.Count - 1; i >= 0; i--)
            {
                if (Time.time >= pendingRespawns[i].respawnTime)
                {
                    TreeKind kind = pendingRespawns[i].kind;
                    pendingRespawns.RemoveAt(i);
                    TryRespawnOneTree(kind);
                }
            }
        }

        // Periodic population replenishment to keep island forest alive at targetTreeCount
        populationCheckTimer += Time.deltaTime;
        if (populationCheckTimer >= treePopulationCheckInterval)
        {
            populationCheckTimer = 0f;
            int currentCount = GetActiveTreeCount();
            if (currentCount < targetTreeCount && pendingRespawns.Count == 0)
            {
                TryRespawnOneTree(TreeKind.Oak);
            }
        }
    }

    /// <summary>
    /// Called by TreeGathering when a tree is felled. Schedules a respawn at a new location after treeRespawnDelay.
    /// </summary>
    public void OnTreeChoppedDown(TreeKind kind, Vector3 position)
    {
        if (!enableTreeRespawn) return;

        pendingRespawns.Add(new PendingRespawn
        {
            respawnTime = Time.time + treeRespawnDelay,
            kind = kind
        });
        Debug.Log($"[TreeBiomeManager] 🪓 Tree felled at {position}. Respawn queued in {treeRespawnDelay:F0}s at a new location.");
    }

    /// <summary>
    /// Removes any tree immediately inside a building footprint when placed, queuing a respawn elsewhere.
    /// </summary>
    public void ClearTreesNearPoint(Vector3 point, float radius = 3.5f)
    {
        EnsureContainers();
        if (treesContainer == null) return;

        float radiusSqr = radius * radius;
        Vector2 p2 = new Vector2(point.x, point.z);

        List<GameObject> toClear = new List<GameObject>();
        for (int i = 0; i < treesContainer.childCount; i++)
        {
            Transform t = treesContainer.GetChild(i);
            if (t == null) continue;
            Vector2 t2 = new Vector2(t.position.x, t.position.z);
            if ((t2 - p2).sqrMagnitude < radiusSqr)
            {
                toClear.Add(t.gameObject);
            }
        }

        foreach (var go in toClear)
        {
            TreeGathering tg = go.GetComponent<TreeGathering>();
            TreeKind kind = tg != null ? tg.treeKind : TreeKind.Oak;
            Debug.Log($"[TreeBiomeManager] Clearing tree '{go.name}' at {go.transform.position} to make way for new player building.");
            SafeDestroy(go);

            if (Application.isPlaying && enableTreeRespawn)
            {
                pendingRespawns.Add(new PendingRespawn
                {
                    respawnTime = Time.time + treeRespawnDelay,
                    kind = kind
                });
            }
        }
    }

    /// <summary>
    /// Attempts to find a new, valid island location and respawn one tree with a gentle sprouting animation.
    /// </summary>
    public bool TryRespawnOneTree(TreeKind preferredKind = TreeKind.Oak)
    {
        if (terrainCollider == null) EnsurePrefabsAndTerrain();
        if (terrainCollider == null) return false;

        Bounds bounds = terrainCollider.bounds;

        // Try candidate locations across the island
        for (int attempt = 0; attempt < 50; attempt++)
        {
            float rx = Random.Range(bounds.min.x + 35f, bounds.max.x - 35f);
            float rz = Random.Range(bounds.min.z + 35f, bounds.max.z - 35f);
            Vector3 testPos = new Vector3(rx, 250f, rz);

            if (IsValidTreeSpawnPosition(testPos, bounds, out Vector3 surfacePoint, out GameObject chosenPrefab))
            {
                if (chosenPrefab == null)
                {
                    Color c = SampleBiomeColor(surfacePoint, bounds);
                    chosenPrefab = PickTreePrefabForColor(c, surfacePoint.y);
                }
                if (chosenPrefab == null) chosenPrefab = treeType1Prefab ?? treeType2Prefab ?? treeType3Prefab;

                if (chosenPrefab != null)
                {
                    Vector3 spawnPos = surfacePoint + Vector3.down * 0.05f;
                    Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    GameObject newTree = SpawnInstance(chosenPrefab, spawnPos, rot, treesContainer);
                    float finalScale = Random.Range(0.88f, 1.15f);

                    if (Application.isPlaying)
                    {
                        StartCoroutine(AnimateTreeSprout(newTree.transform, finalScale));
                    }
                    else
                    {
                        newTree.transform.localScale = Vector3.one * finalScale;
                    }

                    Debug.Log($"[TreeBiomeManager] 🌲 Successfully respawned tree at new location {spawnPos}. Active trees: {GetActiveTreeCount()}");
                    return true;
                }
            }
        }

        return false;
    }

    private System.Collections.IEnumerator AnimateTreeSprout(Transform treeTransform, float targetScale)
    {
        if (treeTransform == null) yield break;

        treeTransform.localScale = Vector3.one * 0.05f;
        float elapsed = 0f;
        float duration = 2.5f;

        while (elapsed < duration)
        {
            if (treeTransform == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float smoothT = Mathf.Sin(t * Mathf.PI * 0.5f);
            treeTransform.localScale = Vector3.one * Mathf.Lerp(0.05f, targetScale, smoothT);
            yield return null;
        }

        if (treeTransform != null)
        {
            treeTransform.localScale = Vector3.one * targetScale;
        }
    }

    /// <summary>
    /// Validates whether candidate point is a natural, legal, non-restricted island surface point.
    /// Checks: Terrain surface, sea level / ocean avoidance, river void avoidance,
    /// player building exclusion zone (buildingExclusionRadius), campfire clearance,
    /// distance from other trees, distance from boulders, and slope flatness.
    /// </summary>
    public bool IsValidTreeSpawnPosition(Vector3 rayOrigin, Bounds bounds, out Vector3 surfacePoint, out GameObject chosenPrefab)
    {
        surfacePoint = Vector3.zero;
        chosenPrefab = null;

        Ray ray = new Ray(new Vector3(rayOrigin.x, 250f, rayOrigin.z), Vector3.down);
        if (!RaycastTerrain(ray, out RaycastHit hit))
        {
            return false;
        }

        surfacePoint = hit.point;

        // 1. Water Level / Sea Level Check (strictly above ocean waves & high tide)
        if (surfacePoint.y < waterLevelThreshold)
        {
            return false;
        }

        // 2. Slope / Ground Flatness Check + Island 1 Mountain Peak cap (keep Twin Peaks clean!)
        if (hit.normal.y < 0.70f)
        {
            return false;
        }
        if (surfacePoint.x < 185f && surfacePoint.z < 185f && (surfacePoint.y > 14.2f || hit.normal.y < 0.78f))
        {
            return false;
        }

        // 3. Ocean / Deep Water Hazard Check via downward raycast
        if (IsPointInOceanHazard(surfacePoint))
        {
            return false;
        }

        // 4. River Channel & Riverbank Exclusion Check (strictly no trees in river or on riverbed)
        if (IsPointInOrNearRiver(surfacePoint, riverExclusionRadius))
        {
            return false;
        }

        // 5. Player Structures Exclusion Check (الرينج الممنوع)
        if (IsPointNearPlayerStructure(surfacePoint, buildingExclusionRadius))
        {
            return false;
        }

        // 6. Campfire Base Exclusion Check
        if (IsPointNearCampfire(surfacePoint, Mathf.Max(safeCampfireRadius, buildingExclusionRadius)))
        {
            return false;
        }

        // 7. Spacing check relative to other existing trees
        if (IsTooCloseToOtherTrees(surfacePoint, minTreeDistance))
        {
            return false;
        }

        // 8. Distance check relative to boulders and rock outcrops
        if (IsTooCloseToBoulders(surfacePoint, minTreeToRockDist))
        {
            return false;
        }

        // 9. Biome & Sandy Beach Check
        Color biomeColor = SampleBiomeColor(surfacePoint, bounds);
        chosenPrefab = PickTreePrefabForColor(biomeColor, surfacePoint.y);
        if (chosenPrefab == null)
        {
            return false; // Sandy beach or invalid zone
        }

        return true;
    }

    public bool IsPointInOceanHazard(Vector3 point)
    {
        Ray ray = new Ray(new Vector3(point.x, 250f, point.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 500f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        float terrainY = float.MinValue;
        float oceanY = float.MinValue;

        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            string n = h.collider.gameObject.name.ToLower();

            if (h.collider == terrainCollider || n.Contains("terrain") || n.Contains("landscape") || n.Contains("island"))
            {
                if (terrainY == float.MinValue) terrainY = h.point.y;
            }
            else if (n.Contains("ocean") || n.Contains("deepwater") || n.Contains("sea") ||
                     h.collider.GetComponentInParent<DeepWaterHazard>() != null || h.collider.GetComponentInParent<WaterHazard>() != null)
            {
                if (oceanY == float.MinValue) oceanY = h.point.y;
            }
        }

        // Point is in ocean hazard if ocean surface was hit and either terrain was not found or ocean is at/above terrain
        if (oceanY != float.MinValue && (terrainY == float.MinValue || oceanY >= terrainY - 0.1f))
        {
            return true;
        }

        return false;
    }

    public bool IsPointInOrNearRiver(Vector3 point, float bufferRadius = 5.0f)
    {
        // 1. Direct vertical raycast
        if (IsPointInRiver(point)) return true;

        // 2. Direct check with Fish river void if available
        if (Fish.SampleRiverVoid(point, out _, out _)) return true;

        // 3. Buffer perimeter checks around the point to keep trees well away from riverbank
        Vector3[] offsets = new Vector3[]
        {
            new Vector3(bufferRadius, 0f, 0f),
            new Vector3(-bufferRadius, 0f, 0f),
            new Vector3(0f, 0f, bufferRadius),
            new Vector3(0f, 0f, -bufferRadius),
        };

        foreach (var off in offsets)
        {
            Vector3 testPos = point + off;
            if (IsPointInRiver(testPos)) return true;
            if (Fish.SampleRiverVoid(testPos, out _, out _)) return true;
        }

        return false;
    }

    public bool IsPointNearPlayerStructure(Vector3 point, float radius = -1f)
    {
        float checkRadius = radius > 0f ? radius : buildingExclusionRadius;
        float checkRadiusSqr = checkRadius * checkRadius;
        Vector2 p2 = new Vector2(point.x, point.z);

        // Fast path: static list of active structures
        if (BuildableStructure.AllStructures != null && BuildableStructure.AllStructures.Count > 0)
        {
            for (int i = 0; i < BuildableStructure.AllStructures.Count; i++)
            {
                var s = BuildableStructure.AllStructures[i];
                if (s == null) continue;
                Vector2 s2 = new Vector2(s.transform.position.x, s.transform.position.z);
                if ((p2 - s2).sqrMagnitude < checkRadiusSqr) return true;
            }
        }

        // Fallback: scene query
        BuildableStructure[] sceneStructures = FindObjectsByType<BuildableStructure>(FindObjectsInactive.Exclude);
        foreach (var s in sceneStructures)
        {
            if (s == null) continue;
            Vector2 s2 = new Vector2(s.transform.position.x, s.transform.position.z);
            if ((p2 - s2).sqrMagnitude < checkRadiusSqr) return true;
        }

        // Prevent trees sprouting inside fenced Farm Enclosures or onto Bridge approaches
        Collider[] nearbyCols = Physics.OverlapSphere(point, 5.5f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < nearbyCols.Length; i++)
        {
            if (nearbyCols[i] == null) continue;
            string n = nearbyCols[i].name.ToLowerInvariant();
            string rn = nearbyCols[i].transform.root.name.ToLowerInvariant();
            if (n.Contains("fence") || n.Contains("gate") || n.Contains("pen") || n.Contains("farm") ||
                n.Contains("bridge") || n.Contains("deck") || rn.Contains("bridge"))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsPointNearCampfire(Vector3 point, float radius = -1f)
    {
        float checkRadius = radius > 0f ? radius : safeCampfireRadius;
        float radiusSqr = checkRadius * checkRadius;
        Vector2 p2 = new Vector2(point.x, point.z);

        Campfire cf = Campfire.Instance ?? FindAnyObjectByType<Campfire>();
        if (cf != null)
        {
            Vector2 c2 = new Vector2(cf.transform.position.x, cf.transform.position.z);
            if ((p2 - c2).sqrMagnitude < radiusSqr) return true;
        }
        return false;
    }

    public bool IsTooCloseToOtherTrees(Vector3 point, float minDist)
    {
        float minDistSqr = minDist * minDist;
        Vector2 p2 = new Vector2(point.x, point.z);

        EnsureContainers();
        if (treesContainer != null)
        {
            for (int i = 0; i < treesContainer.childCount; i++)
            {
                Transform t = treesContainer.GetChild(i);
                if (t == null) continue;
                Vector2 t2 = new Vector2(t.position.x, t.position.z);
                if ((p2 - t2).sqrMagnitude < minDistSqr) return true;
            }
        }

        return false;
    }

    public bool IsTooCloseToBoulders(Vector3 point, float minRockDist)
    {
        float minRockDistSqr = minRockDist * minRockDist;
        Vector2 p2 = new Vector2(point.x, point.z);

        if (bouldersContainer != null)
        {
            for (int i = 0; i < bouldersContainer.childCount; i++)
            {
                Transform b = bouldersContainer.GetChild(i);
                if (b == null) continue;
                Vector2 b2 = new Vector2(b.position.x, b.position.z);
                if ((p2 - b2).sqrMagnitude < minRockDistSqr) return true;
            }
        }

        StoneGathering[] sceneRocks = FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude);
        foreach (var r in sceneRocks)
        {
            if (r == null) continue;
            Vector2 r2 = new Vector2(r.transform.position.x, r.transform.position.z);
            if ((p2 - r2).sqrMagnitude < minRockDistSqr) return true;
        }

        return false;
    }

    public int GetActiveTreeCount()
    {
        if (treesContainer != null) return treesContainer.childCount;
        return FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude).Length;
    }

    [ContextMenu("Prune Overlapping Trees & Apply Balanced Density")]
    public void PruneOverlappingTreesContextMenu()
    {
        PruneOverlappingTrees(minTreeDistance);
    }

    private static bool IsPointTooCloseToBerryBush(Vector3 pt, float minDist)
    {
        float dSq = minDist * minDist;
        foreach (BerryBush b in FindObjectsByType<BerryBush>(FindObjectsInactive.Exclude))
        {
            if (b == null) continue;
            float dx = b.transform.position.x - pt.x;
            float dz = b.transform.position.z - pt.z;
            if (dx * dx + dz * dz < dSq) return true;
        }
        return false;
    }

    private void PruneOverlappingAndHighMountainProps()
    {
        int removedHigh = 0;
        var boulderPositions = new List<Vector3>();
        foreach (var st in FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude))
        {
            if (st == null) continue;
            Vector3 p = st.transform.position;
            if (p.x < 185f && p.z < 185f && p.y > 14.2f)
            {
                SafeDestroy(st.gameObject);
                removedHigh++;
            }
            else
            {
                boulderPositions.Add(p);
            }
        }
        foreach (var tr in FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude))
        {
            if (tr == null) continue;
            Vector3 p = tr.transform.position;
            if (p.x < 185f && p.z < 185f && p.y > 14.2f)
            {
                SafeDestroy(tr.gameObject);
                removedHigh++;
            }
        }
        int removedBushes = 0;
        foreach (var bush in FindObjectsByType<BerryBush>(FindObjectsInactive.Exclude))
        {
            if (bush == null) continue;
            Vector3 bp = bush.transform.position;
            bool high = bp.x < 185f && bp.z < 185f && bp.y > 14.2f;
            bool insideRock = false;
            for (int i = 0; i < boulderPositions.Count; i++)
            {
                float dx = bp.x - boulderPositions[i].x;
                float dz = bp.z - boulderPositions[i].z;
                if (dx * dx + dz * dz < 3.0f * 3.0f) { insideRock = true; break; }
            }
            if (high || insideRock)
            {
                SafeDestroy(bush.gameObject);
                removedBushes++;
            }
        }
        if (removedHigh > 0 || removedBushes > 0)
            Debug.Log($"[TreeBiomeManager] Pruned {removedHigh} upper-mountain props and {removedBushes} overlapping berry bushes.");
    }

    public void PruneOverlappingTrees(float minDistance = 14.0f)
    {
        EnsureContainers();
        if (treesContainer == null) return;

        List<Transform> allTrees = new List<Transform>();
        for (int i = 0; i < treesContainer.childCount; i++)
        {
            Transform tr = treesContainer.GetChild(i);
            if (tr != null) allTrees.Add(tr);
        }

        // Also include any loose TreeGathering in the scene
        TreeGathering[] looseTrees = UnityEngine.Object.FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude);
        foreach (var lt in looseTrees)
        {
            if (lt != null && lt.transform.parent != treesContainer)
            {
                lt.transform.SetParent(treesContainer, true);
                allTrees.Add(lt.transform);
            }
        }

        if (allTrees.Count == 0) return;

        HashSet<Transform> toRemove = new HashSet<Transform>();

        // 1. Water / Ocean / River / Building Check:
        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform t = allTrees[i];
            if (t == null) continue;
            Vector3 pos = t.position;

            if (pos.y < waterLevelThreshold)
            {
                toRemove.Add(t);
                continue;
            }
            if (IsPointInOceanHazard(pos))
            {
                toRemove.Add(t);
                continue;
            }
            if (IsPointInOrNearRiver(pos, riverExclusionRadius))
            {
                toRemove.Add(t);
                continue;
            }
            if (IsPointNearPlayerStructure(pos, buildingExclusionRadius))
            {
                toRemove.Add(t);
                continue;
            }
            if (IsPointNearCampfire(pos, safeCampfireRadius))
            {
                toRemove.Add(t);
                continue;
            }
        }

        // 2. Check tree-to-tree overlap (distance < minDistance)
        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform a = allTrees[i];
            if (a == null || toRemove.Contains(a)) continue;
            Vector3 posA = a.position;

            for (int j = i + 1; j < allTrees.Count; j++)
            {
                Transform b = allTrees[j];
                if (b == null || toRemove.Contains(b)) continue;
                Vector3 posB = b.position;

                float horizontalDist = Vector2.Distance(new Vector2(posA.x, posA.z), new Vector2(posB.x, posB.z));
                if (horizontalDist < minDistance)
                {
                    toRemove.Add(b);
                }
            }
        }

        // 3. Check tree-to-rock overlap
        List<Vector2> rockPositions = new List<Vector2>();
        StoneGathering[] sceneRocks = UnityEngine.Object.FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude);
        foreach (var r in sceneRocks)
        {
            if (r != null) rockPositions.Add(new Vector2(r.transform.position.x, r.transform.position.z));
        }
        if (bouldersContainer != null)
        {
            for (int k = 0; k < bouldersContainer.childCount; k++)
            {
                Transform b = bouldersContainer.GetChild(k);
                if (b != null) rockPositions.Add(new Vector2(b.position.x, b.position.z));
            }
        }

        for (int i = 0; i < allTrees.Count; i++)
        {
            Transform tree = allTrees[i];
            if (tree == null || toRemove.Contains(tree)) continue;
            Vector2 treePos = new Vector2(tree.position.x, tree.position.z);

            foreach (var rPos in rockPositions)
            {
                if (Vector2.Distance(treePos, rPos) < minTreeToRockDist)
                {
                    toRemove.Add(tree);
                    break;
                }
            }
        }

        // 4. Cap to targetTreeCount: thin out excess trees evenly to keep forest balanced
        List<Transform> survivors = new List<Transform>();
        for (int i = 0; i < allTrees.Count; i++)
        {
            if (allTrees[i] != null && !toRemove.Contains(allTrees[i]))
            {
                survivors.Add(allTrees[i]);
            }
        }

        if (survivors.Count > targetTreeCount)
        {
            int toThin = survivors.Count - targetTreeCount;
            float step = (float)survivors.Count / toThin;
            for (int k = 0; k < toThin; k++)
            {
                int index = Mathf.Clamp((int)(k * step), 0, survivors.Count - 1);
                toRemove.Add(survivors[index]);
            }
        }

        if (toRemove.Count > 0)
        {
            Debug.Log($"[TreeBiomeManager] Pruning {toRemove.Count} invalid/excess trees (water/river violations, building clearance, spacing < {minDistance}m, rock collision, or exceeding target of {targetTreeCount})...");
            foreach (var t in toRemove)
            {
                if (t != null) SafeDestroy(t.gameObject);
            }
            Debug.Log($"[TreeBiomeManager] Clean balanced trees remaining: {treesContainer.childCount}");
        }
    }

    public void EnsurePrefabsAndTerrain()
    {
        if (treeType1Prefab == null)
            treeType1Prefab = AshboundAssetRegistry.GetPrefab("Tree_Zone1_Prefab");
        if (treeType2Prefab == null)
            treeType2Prefab = AshboundAssetRegistry.GetPrefab("Tree_Zone2_Prefab");
        if (treeType3Prefab == null)
            treeType3Prefab = AshboundAssetRegistry.GetPrefab("Tree_Zone3_Prefab");
        if (boulderPrefab == null)
            boulderPrefab = AshboundAssetRegistry.GetPrefab("Ground_Rock_Prefab")
                ?? AshboundAssetRegistry.GetPrefab("Rock_Boulder_Prefab");
        if (boulderPrefab2 == null)
            boulderPrefab2 = AshboundAssetRegistry.GetPrefab("Ground_Rock1_Prefab");
        if (pickupRockPrefab == null)
            pickupRockPrefab = AshboundAssetRegistry.GetPrefab("Pickup_Rock_Prefab");
        if (pickupStonePrefab == null)
            pickupStonePrefab = AshboundAssetRegistry.GetPrefab("Pickup_Stone_Prefab");
        if (berryBushPrefab == null)
            berryBushPrefab = AshboundAssetRegistry.GetPrefab("BerryBush_Prefab");
        if (fallenLogPrefab == null)
            fallenLogPrefab = AshboundAssetRegistry.GetPrefab("FallenLog_Prefab");
        if (pickupStickPrefab == null)
            pickupStickPrefab = AshboundAssetRegistry.GetPrefab("Drop_Stick_Prefab")
                ?? AshboundAssetRegistry.GetPrefab("Drop_Stick");
        if (terrainColorMap == null)
            terrainColorMap = AshboundAssetRegistry.GetTexture("Terrain.001_Color");

        if (grassMaterial == null)
            grassMaterial = AshboundAssetRegistry.GetMaterial("Grass_Mat");

        if (cachedGrassMesh1 == null)
            cachedGrassMesh1 = LoadMeshFromRegistry("grass");
        if (cachedGrassMesh2 == null)
            cachedGrassMesh2 = LoadMeshFromRegistry("grass2");
        if (cachedGrassMesh3 == null)
            cachedGrassMesh3 = LoadMeshFromRegistry("grass3");
        if (cachedTrampledMesh == null)
            cachedTrampledMesh = LoadMeshFromRegistry("grass1");

        if (grassMaterial == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            grassMaterial = new Material(s);
            grassMaterial.SetColor("_BaseColor", new Color(0.32f, 0.58f, 0.22f));
        }

        if (terrainCollider == null)
        {
            MeshCollider[] cols = FindObjectsByType<MeshCollider>(FindObjectsInactive.Exclude);
            foreach (var c in cols)
            {
                string n = c.gameObject.name.ToLower();
                if (n.Contains("terrain") || n.Contains("landscape") || n.Contains("island"))
                {
                    terrainCollider = c;
                    break;
                }
            }

            // Fallback: automatically detect island terrain as largest MeshCollider footprint in scene
            if (terrainCollider == null)
            {
                MeshCollider largest = null;
                float maxArea = 0f;
                foreach (var mc in cols)
                {
                    float area = mc.bounds.size.x * mc.bounds.size.z;
                    if (area > maxArea)
                    {
                        maxArea = area;
                        largest = mc;
                    }
                }
                if (largest != null && maxArea > 1000f)
                {
                    terrainCollider = largest;
                    Debug.Log($"[TreeBiomeManager] Automatically identified terrain collider: '{largest.gameObject.name}' with footprint area {maxArea:F0}m²");
                }
            }
        }
    }

    private Mesh LoadMeshFromRegistry(string prefabKey)
    {
        GameObject fbx = AshboundAssetRegistry.GetPrefab(prefabKey);
        if (fbx == null) return null;
        foreach (var mf in fbx.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf != null && mf.sharedMesh != null &&
                !mf.sharedMesh.name.Contains("preview", System.StringComparison.OrdinalIgnoreCase))
            {
                return mf.sharedMesh;
            }
        }
        return null;
    }

    public void EnsureContainers()
    {
        if (treesContainer == null)
        {
            GameObject tc = GameObject.Find("--- TREES CONTAINER ---");
            if (tc != null) treesContainer = tc.transform;
            else
            {
                tc = new GameObject("--- TREES CONTAINER ---");
                treesContainer = tc.transform;
            }
        }
        treesContainer.SetParent(null);
        treesContainer.position = Vector3.zero;
        treesContainer.rotation = Quaternion.identity;
        treesContainer.localScale = Vector3.one;

        if (bouldersContainer == null)
        {
            GameObject bc = GameObject.Find("--- BOULDERS CONTAINER ---");
            if (bc != null) bouldersContainer = bc.transform;
            else
            {
                bc = new GameObject("--- BOULDERS CONTAINER ---");
                bouldersContainer = bc.transform;
            }
        }
        bouldersContainer.SetParent(null);
        bouldersContainer.position = Vector3.zero;
        bouldersContainer.rotation = Quaternion.identity;
        bouldersContainer.localScale = Vector3.one;

        if (pickupsContainer == null)
        {
            GameObject pc = GameObject.Find("--- GROUND PICKUPS CONTAINER ---");
            if (pc != null) pickupsContainer = pc.transform;
            else
            {
                pc = new GameObject("--- GROUND PICKUPS CONTAINER ---");
                pickupsContainer = pc.transform;
            }
        }
        pickupsContainer.SetParent(null);
        pickupsContainer.position = Vector3.zero;
        pickupsContainer.rotation = Quaternion.identity;
        pickupsContainer.localScale = Vector3.one;

        if (grassContainer == null)
        {
            GameObject gc = GameObject.Find("--- GRASS CONTAINER ---");
            if (gc != null) grassContainer = gc.transform;
            else
            {
                gc = new GameObject("--- GRASS CONTAINER ---");
                grassContainer = gc.transform;
            }
        }
        grassContainer.SetParent(null);
        grassContainer.position = Vector3.zero;
        grassContainer.rotation = Quaternion.identity;
        grassContainer.localScale = Vector3.one;

        EnsureContainer(ref bushesContainer, "--- BERRY BUSHES CONTAINER ---");
        EnsureContainer(ref fallenLogsContainer, "--- FALLEN LOGS CONTAINER ---");
        EnsureContainer(ref sticksContainer, "--- GROUND STICKS CONTAINER ---");
    }

    private void EnsureContainer(ref Transform container, string name)
    {
        if (container == null)
        {
            GameObject go = GameObject.Find(name);
            if (go != null) container = go.transform;
            else
            {
                go = new GameObject(name);
                container = go.transform;
            }
        }
        container.SetParent(null);
        container.position = Vector3.zero;
        container.rotation = Quaternion.identity;
        container.localScale = Vector3.one;
    }

    public void SafeDestroy(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    public void ClearContainers()
    {
        ClearContainerChildren(treesContainer);
        ClearContainerChildren(bouldersContainer);
        ClearContainerChildren(pickupsContainer);
        ClearContainerChildren(grassContainer);
        ClearContainerChildren(bushesContainer);
        ClearContainerChildren(fallenLogsContainer);
        ClearContainerChildren(sticksContainer);
    }

    private void ClearContainerChildren(Transform container)
    {
        if (container != null)
        {
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                SafeDestroy(container.GetChild(i).gameObject);
            }
        }
    }

    [ContextMenu("Generate Environment Across Island")]
    public void GenerateBiomes()
    {
        EnsureContainers();
        EnsurePrefabsAndTerrain();
        ClearContainers();
        SpawnBiomes();
    }

    public void SpawnBiomes()
    {
        if (terrainCollider == null)
        {
            EnsurePrefabsAndTerrain();
        }

        if (terrainCollider == null)
        {
            Debug.LogError("[TreeBiomeManager] Terrain MeshCollider not found! Cannot spawn biomes.");
            return;
        }

        Bounds bounds = terrainCollider.bounds;
        Vector3 campfirePos = new Vector3(80f, 0f, 40f);
        Campfire cf = FindAnyObjectByType<Campfire>();
        if (cf != null) campfirePos = cf.transform.position;

        List<Vector3> placedTreePoints = new List<Vector3>();
        List<Vector3> placedBoulderPoints = new List<Vector3>();
        List<Vector3> placedPickupPoints = new List<Vector3>();

        // 1. SPAWN TREES ACROSS 3 BIOME ZONES (Capped at targetTreeCount, spaced by minTreeDistance)
        int treesSpawned = 0;
        for (int i = 0; i < treeSpawnAttempts && treesSpawned < targetTreeCount; i++)
        {
            float rx = Random.Range(bounds.min.x + 35f, bounds.max.x - 35f);
            float rz = Random.Range(bounds.min.z + 35f, bounds.max.z - 35f);
            Vector3 testPos = new Vector3(rx, 250f, rz);

            if (IsValidTreeSpawnPosition(testPos, bounds, out Vector3 surfacePoint, out GameObject prefabToSpawn))
            {
                if (prefabToSpawn != null)
                {
                    Vector3 spawnPos = surfacePoint + Vector3.down * 0.05f; // Rooted firmly on ground surface
                    GameObject tree = SpawnInstance(prefabToSpawn, spawnPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), treesContainer);
                    float randomScale = Random.Range(0.88f, 1.15f);
                    tree.transform.localScale = Vector3.one * randomScale;
                    placedTreePoints.Add(surfacePoint);
                    treesSpawned++;
                }
            }
        }
        Debug.Log($"[TreeBiomeManager] Successfully spawned {treesSpawned} balanced trees across 3 biome zones (Target: {targetTreeCount}).");

        // 2. SPAWN LARGE MINING BOULDERS
        int bouldersSpawned = 0;
        if (boulderPrefab != null)
        {
            for (int i = 0; i < boulderSpawnAttempts; i++)
            {
                float rx = Random.Range(bounds.min.x + 20f, bounds.max.x - 20f);
                float rz = Random.Range(bounds.min.z + 20f, bounds.max.z - 20f);

                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(campfirePos.x, campfirePos.z)) < safeCampfireRadius)
                    continue;

                Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
                if (RaycastTerrain(ray, out RaycastHit hit))
                {
                    if (hit.point.y < waterLevelThreshold) continue;
                    // Keep upper half of Island 1 mountains completely clear of boulders
                    if (hit.point.x < 185f && hit.point.z < 185f && hit.point.y > 14.2f) continue;
                    if (IsPointInRiver(hit.point)) continue;
                    if (IsPointTooCloseToBerryBush(hit.point, 3.2f)) continue;

                    bool tooClose = false;
                    foreach (Vector3 p in placedBoulderPoints)
                    {
                        if (Vector3.Distance(hit.point, p) < minBoulderDistance)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    foreach (Vector3 tp in placedTreePoints)
                    {
                        if (Vector3.Distance(hit.point, tp) < minTreeToRockDist)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    GameObject chosenPrefab = (boulderPrefab2 != null && Random.value > 0.5f) ? boulderPrefab2 : (boulderPrefab ?? boulderPrefab2);
                    GameObject boulder = SpawnInstance(chosenPrefab, hit.point + Vector3.down * 0.15f, rot, bouldersContainer);
                    float randomScale = Random.Range(0.85f, 1.25f);
                    boulder.transform.localScale = Vector3.one * randomScale;
                    placedBoulderPoints.Add(hit.point);
                    bouldersSpawned++;
                }
            }
            Debug.Log($"[TreeBiomeManager] Successfully spawned {bouldersSpawned} mining boulders.");
        }

        // 3. SPAWN GROUND PICKUPS (Small Rocks & Loose Stones)
        int pickupsSpawned = 0;
        if (pickupRockPrefab != null || pickupStonePrefab != null)
        {
            for (int i = 0; i < pickupSpawnAttempts; i++)
            {
                float rx = Random.Range(bounds.min.x + 15f, bounds.max.x - 15f);
                float rz = Random.Range(bounds.min.z + 15f, bounds.max.z - 15f);

                Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
                if (RaycastTerrain(ray, out RaycastHit hit))
                {
                    if (hit.point.y < waterLevelThreshold) continue;
                    // Keep upper half of Island 1 mountains completely clear of boulders
                    if (hit.point.x < 185f && hit.point.z < 185f && hit.point.y > 14.2f) continue;
                    if (IsPointInRiver(hit.point)) continue;
                    if (IsPointTooCloseToBerryBush(hit.point, 3.2f)) continue;

                    bool tooClose = false;
                    foreach (Vector3 p in placedPickupPoints)
                    {
                        if (Vector3.Distance(hit.point, p) < minPickupDistance)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose) continue;

                    bool chooseRock = Random.value > 0.5f;
                    GameObject pickupPrefab = (chooseRock && pickupRockPrefab != null) ? pickupRockPrefab : pickupStonePrefab;
                    if (pickupPrefab == null) pickupPrefab = pickupRockPrefab;

                    if (pickupPrefab != null)
                    {
                        Quaternion alignNormal = Quaternion.FromToRotation(Vector3.up, hit.normal);
                        Quaternion randomYaw = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                        Quaternion rot = alignNormal * randomYaw;

                        Vector3 spawnPos = hit.point + Vector3.down * 0.04f;
                        GameObject pickup = SpawnInstance(pickupPrefab, spawnPos, rot, pickupsContainer);
                        float randomScale = Random.Range(0.9f, 1.15f);
                        pickup.transform.localScale = Vector3.one * randomScale;

                        int interactLayer = LayerMask.NameToLayer("Interactable");
                        if (interactLayer >= 0)
                        {
                            pickup.layer = interactLayer;
                            foreach (Transform child in pickup.transform)
                            {
                                child.gameObject.layer = interactLayer;
                            }
                        }

                        SphereCollider sc = pickup.GetComponent<SphereCollider>();
                        if (sc == null) sc = pickup.AddComponent<SphereCollider>();
                        sc.isTrigger = true;
                        if (sc.radius < 1.5f) sc.radius = 1.5f;

                        placedPickupPoints.Add(hit.point);
                        pickupsSpawned++;
                    }
                }
            }
            Debug.Log($"[TreeBiomeManager] Successfully spawned {pickupsSpawned} ground resource pickups.");
        }

        // 4. SPAWN BERRY BUSHES (Plains & Forest borders)
        int bushesSpawned = 0;
        if (berryBushPrefab != null)
        {
            for (int i = 0; i < berryBushSpawnAttempts && bushesSpawned < targetBerryBushCount; i++)
            {
                float rx = Random.Range(bounds.min.x + 30f, bounds.max.x - 30f);
                float rz = Random.Range(bounds.min.z + 30f, bounds.max.z - 30f);

                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(campfirePos.x, campfirePos.z)) < safeCampfireRadius)
                    continue;

                Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
                if (RaycastTerrain(ray, out RaycastHit hit))
                {
                    if (hit.point.y < waterLevelThreshold) continue;
                    if (hit.point.x < 185f && hit.point.z < 185f && hit.point.y > 14.2f) continue;
                    if (hit.normal.y < 0.70f) continue;
                    if (IsPointInRiver(hit.point)) continue;
                    if (IsPointNearPlayerStructure(hit.point, buildingExclusionRadius)) continue;
                    if (IsTooCloseToBoulders(hit.point, 3.4f)) continue;

                    Vector3 spawnPos = hit.point + Vector3.down * 0.02f;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    GameObject bush = SpawnInstance(berryBushPrefab, spawnPos, rot, bushesContainer);
                    bush.transform.localScale = Vector3.one * Random.Range(0.9f, 1.25f);
                    bushesSpawned++;
                }
            }
            Debug.Log($"[TreeBiomeManager] Successfully spawned {bushesSpawned} interactive berry bushes.");
        }

        // 5. SPAWN FALLEN HOLLOW LOGS (Woodlands & Forest edges)
        int logsSpawned = 0;
        if (fallenLogPrefab != null)
        {
            for (int i = 0; i < fallenLogSpawnAttempts && logsSpawned < targetFallenLogCount; i++)
            {
                float rx = Random.Range(bounds.min.x + 35f, bounds.max.x - 35f);
                float rz = Random.Range(bounds.min.z + 35f, bounds.max.z - 35f);

                if (Vector2.Distance(new Vector2(rx, rz), new Vector2(campfirePos.x, campfirePos.z)) < safeCampfireRadius)
                    continue;

                Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
                if (RaycastTerrain(ray, out RaycastHit hit))
                {
                    if (hit.point.y < waterLevelThreshold) continue;
                    if (hit.point.x < 185f && hit.point.z < 185f && hit.point.y > 14.2f) continue;
                    if (hit.normal.y < 0.75f) continue;
                    if (IsPointInRiver(hit.point)) continue;
                    if (IsPointNearPlayerStructure(hit.point, buildingExclusionRadius)) continue;
                    if (IsTooCloseToBoulders(hit.point, 3.2f)) continue;

                    Vector3 spawnPos = hit.point + Vector3.down * 0.04f;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    GameObject log = SpawnInstance(fallenLogPrefab, spawnPos, rot, fallenLogsContainer);
                    log.transform.localScale = Vector3.one * Random.Range(0.85f, 1.15f);
                    logsSpawned++;
                }
            }
            Debug.Log($"[TreeBiomeManager] Successfully spawned {logsSpawned} fallen hollow logs.");
        }

        // 6. SPAWN NATURAL GROUND STICKS (Near trees and along riverbanks)
        int sticksSpawned = 0;
        if (pickupStickPrefab != null)
        {
            for (int i = 0; i < stickSpawnAttempts && sticksSpawned < targetStickCount; i++)
            {
                float rx, rz;
                if (placedTreePoints.Count > 0 && Random.value > 0.45f)
                {
                    Vector3 treePt = placedTreePoints[Random.Range(0, placedTreePoints.Count)];
                    rx = treePt.x + Random.Range(-4.5f, 4.5f);
                    rz = treePt.z + Random.Range(-4.5f, 4.5f);
                }
                else
                {
                    rx = Random.Range(bounds.min.x + 25f, bounds.max.x - 25f);
                    rz = Random.Range(bounds.min.z + 25f, bounds.max.z - 25f);
                }

                Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
                if (RaycastTerrain(ray, out RaycastHit hit))
                {
                    if (hit.point.y < waterLevelThreshold - 0.5f) continue;
                    if (IsPointInRiver(hit.point)) continue;

                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                    Vector3 spawnPos = hit.point + Vector3.down * 0.02f;
                    GameObject stick = SpawnInstance(pickupStickPrefab, spawnPos, rot, sticksContainer);
                    stick.transform.localScale = Vector3.one * Random.Range(0.9f, 1.25f);

                    int interactLayer = LayerMask.NameToLayer("Interactable");
                    if (interactLayer >= 0)
                    {
                        stick.layer = interactLayer;
                        foreach (Transform child in stick.transform) child.gameObject.layer = interactLayer;
                    }

                    sticksSpawned++;
                }
            }
            Debug.Log($"[TreeBiomeManager] Successfully spawned {sticksSpawned} natural ground sticks.");
        }

        // 7. SPAWN INTERACTIVE GRASS ACROSS THE ISLAND
        SpawnGrass();

        // 8. Final pass: guarantee no overlapping trees
        PruneOverlappingTrees(minTreeDistance);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }
#endif
    }

    [ContextMenu("Spawn Grass Foliage Only")]
    public void SpawnGrass()
    {
        EnsureContainers();
        EnsurePrefabsAndTerrain();

        if (terrainCollider == null)
        {
            Debug.LogError("[TreeBiomeManager] Terrain MeshCollider not found! Cannot spawn grass.");
            return;
        }

        if (grassContainer != null)
        {
            for (int i = grassContainer.childCount - 1; i >= 0; i--)
            {
                SafeDestroy(grassContainer.GetChild(i).gameObject);
            }
        }

        EnsureGrassMeshesLoaded();

        Bounds bounds = terrainCollider.bounds;
        Vector3 campfirePos = new Vector3(80f, 0f, 40f);
        Campfire cf = FindAnyObjectByType<Campfire>();
        if (cf != null) campfirePos = cf.transform.position;

        List<Vector3> placedGrassPoints = new List<Vector3>();
        int grassSpawned = 0;
        int grassAttempts = grassSpawnAttempts;

        for (int i = 0; i < grassAttempts && grassSpawned < targetGrassCount; i++)
        {
            float rx = Random.Range(bounds.min.x + 15f, bounds.max.x - 15f);
            float rz = Random.Range(bounds.min.z + 15f, bounds.max.z - 15f);

            if (Vector2.Distance(new Vector2(rx, rz), new Vector2(campfirePos.x, campfirePos.z)) < safeCampfireRadius * 0.75f)
                continue;

            Ray ray = new Ray(new Vector3(rx, 250f, rz), Vector3.down);
            if (RaycastTerrain(ray, out RaycastHit hit))
            {
                if (hit.point.y < waterLevelThreshold + 0.35f) continue;
                if (Vector3.Angle(hit.normal, Vector3.up) > 35f) continue;
                if (hit.point.x < 185f && hit.point.z < 185f && (hit.point.y > 15.6f || hit.normal.y < 0.78f)) continue;
                if (IsPointInOrNearRiver(hit.point, 1.4f)) continue;

                bool tooClose = false;
                foreach (Vector3 p in placedGrassPoints)
                {
                    if (Vector3.Distance(hit.point, p) < minGrassDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                Mesh standingMesh = PickStandingGrassMesh(grassSpawned);
                if (standingMesh == null) continue;

                GameObject grassObj = new GameObject($"Grass_Patch_{grassSpawned}");
                grassObj.transform.SetParent(grassContainer, false);
                grassObj.transform.position = hit.point;
                Bounds mb = standingMesh.bounds;
                bool zUp = (mb.min.y < -0.05f && mb.max.z > 0.15f) || (mb.size.z > mb.size.y * 1.25f);
                float yaw = Random.Range(0f, 360f);
                grassObj.transform.rotation = zUp
                    ? Quaternion.Euler(-90f, yaw, 0f)
                    : Quaternion.Euler(0f, yaw, 0f);
                grassObj.transform.localScale = Vector3.one * Random.Range(0.85f, 1.3f);

                MeshFilter mf = grassObj.AddComponent<MeshFilter>();
                mf.sharedMesh = standingMesh;

                MeshRenderer mr = grassObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = grassMaterial;

                InteractiveGrass ig = grassObj.AddComponent<InteractiveGrass>();
                ig.standingMesh = standingMesh;
                ig.trampledMesh = cachedTrampledMesh ?? standingMesh;
                ig.trampleRadius = 0.95f;

#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    Undo.RegisterCreatedObjectUndo(grassObj, "Spawn Grass Patch");
                }
#endif

                placedGrassPoints.Add(hit.point);
                grassSpawned++;
            }
        }
        Debug.Log($"[TreeBiomeManager] Successfully spawned {grassSpawned} interactive grass patches across the island.");
    }

    private void EnsureGrassMeshesLoaded()
    {
        if (cachedGrassMesh1 == null) cachedGrassMesh1 = LoadMeshFromRegistry("grass");
        if (cachedGrassMesh2 == null) cachedGrassMesh2 = LoadMeshFromRegistry("grass2");
        if (cachedGrassMesh3 == null) cachedGrassMesh3 = LoadMeshFromRegistry("grass3");
        if (cachedTrampledMesh == null) cachedTrampledMesh = LoadMeshFromRegistry("grass1");
    }

    private Mesh PickStandingGrassMesh(int index)
    {
        Mesh[] variants = new Mesh[] { cachedGrassMesh1, cachedGrassMesh2, cachedGrassMesh3 };
        for (int i = 0; i < variants.Length; i++)
        {
            Mesh m = variants[(index + i) % variants.Length];
            if (m != null) return m;
        }

        if (cachedGrassMesh1 == null) cachedGrassMesh1 = CreateFallbackGrassMesh();
        return cachedGrassMesh1;
    }

    private Mesh CreateFallbackGrassMesh()
    {
        Mesh m = new Mesh();
        m.name = "Procedural_Grass_Mesh";
        Vector3[] verts = new Vector3[]
        {
            new Vector3(-0.005f, 0f, 0f), new Vector3(0.005f, 0f, 0f),
            new Vector3(-0.004f, 0.012f, 0f), new Vector3(0.004f, 0.012f, 0f),
            new Vector3(0f, 0f, -0.005f), new Vector3(0f, 0f, 0.005f),
            new Vector3(0f, 0.012f, -0.004f), new Vector3(0f, 0.012f, 0.004f)
        };
        int[] tris = new int[]
        {
            0, 2, 1, 1, 2, 3, 1, 2, 0, 3, 2, 1,
            4, 6, 5, 5, 6, 7, 5, 6, 4, 7, 6, 5
        };
        Vector2[] uvs = new Vector2[]
        {
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1),
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1)
        };
        m.vertices = verts;
        m.triangles = tris;
        m.uv = uvs;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private bool RaycastTerrain(Ray ray, out RaycastHit hit)
    {
        if (terrainCollider != null && terrainCollider.Raycast(ray, out hit, 1000f))
        {
            return true;
        }

        if (Physics.Raycast(ray, out hit, 1000f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null)
            {
                if (hit.collider == terrainCollider) return true;
                string n = hit.collider.gameObject.name.ToLower();
                if (n.Contains("terrain") || n.Contains("landscape") || n.Contains("island") || n.Contains("map") || n.Contains("ground"))
                {
                    return true;
                }
            }
        }

        hit = default;
        return false;
    }

    private GameObject SpawnInstance(GameObject prefab, Vector3 pos, Quaternion rot, Transform parent)
    {
        GameObject obj;
#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Undo.RegisterCreatedObjectUndo(obj, "Spawn Island Resource");
        }
        else
        {
            obj = Instantiate(prefab, parent);
        }
#else
        obj = Instantiate(prefab, parent);
#endif
        obj.transform.position = pos;
        obj.transform.rotation = rot;
        return obj;
    }

    private Color SampleBiomeColor(Vector3 worldPoint, Bounds bounds)
    {
        if (terrainColorMap == null) return Color.green;

        float u = Mathf.InverseLerp(bounds.min.x, bounds.max.x, worldPoint.x);
        float v = Mathf.InverseLerp(bounds.min.z, bounds.max.z, worldPoint.z);

        u = Mathf.Clamp01(u);
        v = Mathf.Clamp01(v);

        try
        {
            return terrainColorMap.GetPixelBilinear(u, v);
        }
        catch
        {
            return Color.green;
        }
    }

    private GameObject PickTreePrefabForColor(Color c, float heightY)
    {
        // 1. Sandy shore check strictly at sea level
        if (heightY <= 3.8f && (c.r > 0.78f && c.g > 0.72f && c.b > 0.52f))
        {
            return null; // Sandy beach - no trees
        }

        // Random roll for natural organic variety across the island
        float roll = Random.value;

        // 2. Highland / Peak zones (Elevation >= 15m or darker evergreen forest canopy)
        if (heightY >= 15f || c.g < 0.40f)
        {
            // 62% Pine (Tree 3), 30% Birch (Tree 2), 8% Oak (Tree 1)
            if (roll < 0.62f) return treeType3Prefab ?? treeType2Prefab ?? treeType1Prefab;
            if (roll < 0.92f) return treeType2Prefab ?? treeType3Prefab ?? treeType1Prefab;
            return treeType1Prefab ?? treeType2Prefab ?? treeType3Prefab;
        }

        // 3. Midland / Rolling Hills (Elevation 7m - 15m)
        if (heightY >= 7f || c.g < 0.56f)
        {
            // 48% Birch (Tree 2), 40% Pine (Tree 3), 12% Oak (Tree 1)
            if (roll < 0.48f) return treeType2Prefab ?? treeType3Prefab ?? treeType1Prefab;
            if (roll < 0.88f) return treeType3Prefab ?? treeType2Prefab ?? treeType1Prefab;
            return treeType1Prefab ?? treeType2Prefab ?? treeType3Prefab;
        }

        // 4. Lowland / Plains (Elevation < 7m)
        // 45% Birch (Tree 2), 33% Pine (Tree 3), 22% Oak (Tree 1)
        if (roll < 0.45f) return treeType2Prefab ?? treeType3Prefab ?? treeType1Prefab;
        if (roll < 0.78f) return treeType3Prefab ?? treeType2Prefab ?? treeType1Prefab;
        return treeType1Prefab ?? treeType2Prefab ?? treeType3Prefab;
    }

    /// <summary>
    /// Checks if a world point is physically inside the river water channel
    /// by raycasting downward. If the ray hits a river collider above or at the point,
    /// it is inside the river channel.
    /// </summary>
    public bool IsPointInRiver(Vector3 point)
    {
        Ray ray = new Ray(new Vector3(point.x, 250f, point.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 400f, ~0, QueryTriggerInteraction.Collide);
        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            string n = h.collider.gameObject.name.ToLower();
            if ((n.Contains("river") || n.Contains("stream")) && !n.Contains("ocean"))
            {
                return true;
            }
        }
        return false;
    }

    public void EnsureFishSpawner()
    {
        FishSpawner spawner = FindAnyObjectByType<FishSpawner>();
        if (spawner == null)
        {
            GameObject managers = GameObject.Find("Managers") ?? gameObject;
            spawner = managers.GetComponent<FishSpawner>() ?? managers.AddComponent<FishSpawner>();
        }
    }

    public void EnsureInteractiveGrass()
    {
        if (grassContainer == null || grassContainer.childCount == 0)
        {
            GenerateBiomes();
        }
    }
}
