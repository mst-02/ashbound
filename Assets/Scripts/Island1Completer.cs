using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Completes Island 1 ("Emerald Cove & Twin Peaks") landmarks, story boards, shipwreck shore,
/// trail cairns, coastal rocks, lush forest undergrowth ferns, and starting tools on SampleScene load.
/// Safe against duplicate spawning and runs cleanly even if invoked from EditMode visual QA.
/// </summary>
public class Island1Completer : MonoBehaviour
{
    public static Island1Completer Instance { get; private set; }

    public static Island1Completer EnsureIsland1Built()
    {
        if (Instance != null) return Instance;
        Island1Completer existing = FindAnyObjectByType<Island1Completer>();
        if (existing != null)
        {
            existing.BuildAllIsland1Details();
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("Island1Completer");
        Island1Completer comp = go.AddComponent<Island1Completer>();
        comp.BuildAllIsland1Details();
        return comp;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying) Destroy(this);
            else DestroyImmediate(this);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        BuildAllIsland1Details();
    }

    public void BuildAllIsland1Details()
    {
        if (GameObject.Find("Island1_Enrichment_Root") != null) return;

        GameObject root = new GameObject("Island1_Enrichment_Root");
        root.transform.SetParent(transform, false);

        BuildDeadSailorWreckBeach(root.transform);
        PlaceIsland1StoryBoards(root.transform);
        PlaceTrailLanternsToTwinPeakPass(root.transform);
        ScatterIsland1UndergrowthAndRocks(root.transform);
        CleanAndEnrichIsland1Environment(root.transform);
    }

    private void BuildDeadSailorWreckBeach(Transform parent)
    {
        // Starting shipwreck beach cove right near Campfire (93.8, 3.9, 114.4)
        Vector3 wreckPos = SnapToGround(new Vector3(84.5f, 25f, 121.0f));
        GameObject wreckSite = new GameObject("DeadSailor_WreckSite");
        wreckSite.transform.SetParent(parent, false);
        wreckSite.transform.position = wreckPos;

        GameObject debrisPref = AshboundAssetRegistry.GetPrefab("Shipwreck_Debris_3D");
        if (debrisPref != null)
        {
            GameObject debris = Instantiate(debrisPref, wreckSite.transform);
            debris.name = "Wreck_TimberHull";
            debris.transform.localPosition = Vector3.zero;
            debris.transform.localRotation = Quaternion.Euler(0f, 24f, 0f);
            debris.transform.localScale = Vector3.one * 1.18f;

            // Physical hull colliders so the player collides with planks & can step inside/onto the boat cleanly
            AddHullBoxCollider(debris.transform, "HullCol_Floor", new Vector3(0f, 0.16f, 0.05f), new Vector3(1.48f, 0.22f, 3.65f));
            AddHullBoxCollider(debris.transform, "HullCol_PortWall", new Vector3(-0.76f, 0.44f, -0.15f), new Vector3(0.22f, 0.62f, 3.45f));
            AddHullBoxCollider(debris.transform, "HullCol_StarboardWall", new Vector3(0.76f, 0.44f, -0.15f), new Vector3(0.22f, 0.62f, 3.45f));
            AddHullBoxCollider(debris.transform, "HullCol_Stern", new Vector3(0f, 0.44f, -1.85f), new Vector3(1.56f, 0.58f, 0.24f));
            AddHullBoxCollider(debris.transform, "HullCol_BowProw", new Vector3(0f, 0.58f, 2.05f), new Vector3(0.95f, 0.85f, 1.15f));
            AddHullBoxCollider(debris.transform, "HullCol_Mast", new Vector3(0.14f, 1.25f, 0.36f), new Vector3(0.24f, 2.25f, 0.24f));
        }

        // Openable Shipwreck Supply Chest beside the hull containing Lighter #1 + Sailor's Survival Note
        if (FindAnyObjectByType<WreckChestInteractable>() == null)
        {
            Vector3 chestPos = SnapToGround(new Vector3(86.1f, 25f, 120.3f));
            GameObject chestGo = new GameObject("Wreck_SupplyChest");
            chestGo.transform.SetParent(wreckSite.transform, false);
            chestGo.transform.position = chestPos;
            chestGo.transform.rotation = Quaternion.Euler(0f, 140f, 0f);
            chestGo.AddComponent<WreckChestInteractable>().EnsureVisualAndCollider();
        }

        // Non-interactive Dead Sailor corpse washed ashore beside the wreck
        if (FindAnyObjectByType<SailorIntroNote>() == null)
        {
            Vector3 sailorPos = SnapToGround(new Vector3(86.6f, 25f, 118.6f));
            GameObject sailorGo = new GameObject("DeadSailor_Intro");
            sailorGo.transform.SetParent(wreckSite.transform, false);
            sailorGo.transform.position = sailorPos;
            sailorGo.transform.rotation = Quaternion.Euler(0f, 145f, 0f);

            BoxCollider col = sailorGo.AddComponent<BoxCollider>();
            col.isTrigger = false;
            col.center = new Vector3(0f, 0.22f, 0.30f);
            col.size = new Vector3(0.75f, 0.36f, 1.65f);

            sailorGo.AddComponent<SailorIntroNote>();
        }

        // Spawn pickable Shovel next to the wreck cargo crate so players can excavate Cave #2
        ItemData shovelItem = AshboundAssetRegistry.GetItem("shovel");
        if (shovelItem != null && shovelItem.worldDropPrefab != null)
        {
            Vector3 shPos = SnapToGround(new Vector3(83.2f, 25f, 119.8f));
            GameObject shGo = Instantiate(shovelItem.worldDropPrefab, wreckSite.transform);
            shGo.name = "Pickup_Wreck_Shovel";
            shGo.transform.position = shPos + Vector3.up * 0.16f;
            shGo.transform.rotation = Quaternion.Euler(78f, 35f, 12f);

            WorldPickup wp = shGo.GetComponent<WorldPickup>() ?? shGo.AddComponent<WorldPickup>();
            wp.itemData = shovelItem;
            wp.amount = 1;
        }

        // Soft warm Wreck Lantern so players spot the corpse & boards easily at dusk/night
        GameObject lightGo = new GameObject("WreckSite_LanternLight");
        lightGo.transform.SetParent(wreckSite.transform, false);
        lightGo.transform.localPosition = new Vector3(0.4f, 1.2f, -0.6f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.72f, 0.34f);
        l.intensity = 2.0f;
        l.range = 9f;
    }

    private static void AddHullBoxCollider(Transform parent, string name, Vector3 localPos, Vector3 size)
    {
        GameObject colGo = new GameObject(name);
        colGo.transform.SetParent(parent, false);
        colGo.transform.localPosition = localPos;
        BoxCollider bc = colGo.AddComponent<BoxCollider>();
        bc.size = size;
    }

    private void PlaceIsland1StoryBoards(Transform parent)
    {
        // Note: Shore Survival Note now lives inside Wreck_SupplyChest (zero loose notes lying on ground!).
        // Trail Signpost at Twin-Peaks Gorge Approach (tall standing wooden signpost with zoom-in reading)
        SpawnLoreBoard(parent, "StoryBoard_TwinPeakGorge",
            SnapToGround(new Vector3(49f, 45f, 8f)), 180f,
            "TWIN-PEAKS PASS",
            "Gorge Entry — Heading south between the West Summit (43m) and East Ridge (31m).\n\nBring a Pickaxe to break the sealed Iron Cavern entrance straight ahead, and keep a Torch or Axe ready for Cavern Stalkers guarding Heartwood Ship Core #1!",
            "Claim Heartwood Ship Core #1", "Bring a Pickaxe to the Twin-Peak Iron Cavern south between the mountains.");
    }

    private static void SpawnLoreBoard(Transform parent, string name, Vector3 pos, float yawDeg,
        string title, string body, string questTitle, string questDesc)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos + Vector3.up * 0.04f;
        go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

        IslandLoreBoard board = go.AddComponent<IslandLoreBoard>();
        board.boardTitle = title;
        board.boardBody = body;
        board.questTitleIfStory = questTitle;
        board.questDescIfStory = questDesc;
        board.EnsureBoardColliderAndVisual();
    }

    private void PlaceTrailLanternsToTwinPeakPass(Transform parent)
    {
        // Wooden marker cairns guiding cleanly from Spawn Camp (93, 114) -> Ridge Saddle -> Twin-Peak Cave (48, -30)
        Vector2[] guideXZ = { new(82f, 88f), new(68f, 60f), new(54f, 32f), new(48f, -12f) };
        GameObject lanternPref = AshboundAssetRegistry.GetPrefab("Bridge_Lantern_3D");
        GameObject postPref = AshboundAssetRegistry.GetPrefab("Torch_Post_Prefab");

        for (int i = 0; i < guideXZ.Length; i++)
        {
            Vector3 p = SnapToGround(new Vector3(guideXZ[i].x, 55f, guideXZ[i].y));
            GameObject marker = new GameObject($"TrailGuidePost_{i}");
            marker.transform.SetParent(parent, false);
            marker.transform.position = p;

            GameObject sourcePref = postPref ?? lanternPref;
            if (sourcePref != null)
            {
                GameObject inst = Instantiate(sourcePref, marker.transform);
                inst.transform.localPosition = Vector3.zero;
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                {
                    if (Application.isPlaying) Destroy(c);
                    else DestroyImmediate(c);
                }
            }
            GameObject lGo = new GameObject("TrailGlow");
            lGo.transform.SetParent(marker.transform, false);
            lGo.transform.localPosition = Vector3.up * 1.4f;
            Light l = lGo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.72f, 0.30f);
            l.intensity = 1.3f;
            l.range = 7.5f;
        }
    }

    private void ScatterIsland1UndergrowthAndRocks(Transform parent)
    {
        // Built-in Grass_Patch clumps already look natural — do not scatter artificial flat Forest_Fern_3D quads.
        GameObject rockPref = AshboundAssetRegistry.GetPrefab("Ground_Rock1_Prefab") ?? AshboundAssetRegistry.GetPrefab("Rock_Boulder_Prefab");

        if (rockPref != null)
        {
            Vector2[] shoreRocks =
            {
                new(114f, 130f), new(102f, 126f), new(42f, 132f), new(22f, 128f),
                new(60f, -18f), new(36f, -22f), new(54f, -34f), new(42f, -36f),
                new(-25f, 48f), new(-14f, 50f), new(78f, 108f), new(106f, 104f)
            };
            for (int i = 0; i < shoreRocks.Length; i++)
            {
                Vector3 rp = SnapToGround(new Vector3(shoreRocks[i].x, 60f, shoreRocks[i].y));
                if (IsForbiddenIsland1Spot(rp, 1.8f, 15.8f, 0.78f)) continue;
                GameObject r = Instantiate(rockPref, parent);
                r.name = $"Island1_RockCluster_{i}";
                r.transform.position = rp - Vector3.up * 0.08f;
                r.transform.rotation = Quaternion.Euler(0f, i * 47f, 0f);
                r.transform.localScale = Vector3.one * (0.65f + (i % 3) * 0.25f);
            }
        }
    }

    private void CleanAndEnrichIsland1Environment(Transform fallbackParent)
    {
        int removedTrees = PruneContainerOnIsland1("--- TREES CONTAINER ---", 2.2f, 15.6f, 0.78f);
        int removedGrass = PruneContainerOnIsland1("--- GRASS CONTAINER ---", 1.4f, 15.5f, 0.78f);
        int removedRocks = PruneContainerOnIsland1("--- BOULDERS CONTAINER ---", 1.8f, 15.8f, 0.76f);
        PruneContainerOnIsland1("--- BERRY BUSHES CONTAINER ---", 1.6f, 15.6f, 0.78f);
        PruneContainerOnIsland1("--- FALLEN LOGS CONTAINER ---", 1.6f, 15.6f, 0.78f);
        PruneContainerOnIsland1("--- GROUND STICKS CONTAINER ---", 1.4f, 15.6f, 0.78f);

        // Also catch loose Island 1 rocks outside container (strictly sparing caves, ore veins & Islands 2/3/4!)
        StoneGathering[] allRocks = FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude);
        for (int i = 0; i < allRocks.Length; i++)
        {
            StoneGathering sg = allRocks[i];
            if (sg == null) continue;
            Vector3 p = sg.transform.position;
            if (!IsOnIsland1(p)) continue;
            string lowName = sg.gameObject.name.ToLowerInvariant();
            string parName = sg.transform.parent != null ? sg.transform.parent.name.ToLowerInvariant() : "";
            if (lowName.Contains("ore") || lowName.Contains("cave") || parName.Contains("cave") || parName.Contains("cavern") || p.y < 0.8f)
                continue;
            if (IsForbiddenIsland1Spot(p, 1.8f, 15.8f, 0.76f))
            {
                SafeDestroy(sg.gameObject);
                removedRocks++;
            }
        }

        // Enrich Island 1 forest clearings with +34 lush trees strictly on dry lowland flats!
        GameObject treeContainerGo = GameObject.Find("--- TREES CONTAINER ---");
        Transform treeParent = treeContainerGo != null ? treeContainerGo.transform : fallbackParent;

        var existingTreeXZ = new List<Vector2>();
        TreeGathering[] currentTrees = FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude);
        for (int i = 0; i < currentTrees.Length; i++)
        {
            var t = currentTrees[i];
            if (t != null && IsOnIsland1(t.transform.position))
                existingTreeXZ.Add(new Vector2(t.transform.position.x, t.transform.position.z));
        }

        GameObject[] prefabs =
        {
            AshboundAssetRegistry.GetPrefab("Tree_Zone1_Prefab"),
            AshboundAssetRegistry.GetPrefab("Tree_Zone2_Prefab"),
            AshboundAssetRegistry.GetPrefab("Tree_Zone3_Prefab")
        };

        var validPrefabs = new List<GameObject>();
        foreach (var pf in prefabs) if (pf != null) validPrefabs.Add(pf);

        int addedTrees = 0;
        if (validPrefabs.Count > 0)
        {
            System.Random rng = new System.Random(20261206);
            Vector2 spawnCamp = new Vector2(98f, 113f);
            Vector2 wreckSite = new Vector2(85f, 120f);
            Vector2 cavePortal = new Vector2(48f, -30f);
            Vector2 twinGorge = new Vector2(49f, 8f);

            int targetAdd = 34;
            for (int attempt = 0; attempt < 420 && addedTrees < targetAdd; attempt++)
            {
                float px = -64f + (float)rng.NextDouble() * 180f;
                float pz = -14f + (float)rng.NextDouble() * 136f;
                Vector2 xz = new Vector2(px, pz);

                if (Vector2.Distance(xz, spawnCamp) < 16f) continue;
                if (Vector2.Distance(xz, wreckSite) < 14f) continue;
                if (Vector2.Distance(xz, cavePortal) < 15f) continue;
                if (Vector2.Distance(xz, twinGorge) < 11f) continue;

                if (!TrySampleTerrainSurface(px, pz, out Vector3 hitPos, out Vector3 hitNormal)) continue;
                if (hitPos.y < 2.5f || hitPos.y > 14.5f || hitNormal.y < 0.84f) continue;
                if (IsForbiddenIsland1Spot(hitPos, 2.8f, 15.6f, 0.80f)) continue;

                bool tooClose = false;
                for (int e = 0; e < existingTreeXZ.Count; e++)
                {
                    if (Vector2.Distance(xz, existingTreeXZ[e]) < 6.8f) { tooClose = true; break; }
                }
                if (tooClose) continue;

                // Keep away from placed BuildableStructures
                bool nearBuilding = false;
                foreach (var bs in BuildableStructure.AllStructures)
                {
                    if (bs != null && Vector2.Distance(xz, new Vector2(bs.transform.position.x, bs.transform.position.z)) < 7.5f)
                    {
                        nearBuilding = true;
                        break;
                    }
                }
                if (nearBuilding) continue;

                GameObject chosen = validPrefabs[rng.Next(validPrefabs.Count)];
                GameObject newTree = Instantiate(chosen, treeParent);
                newTree.name = $"Island1_BonusTree_{addedTrees}";
                newTree.transform.position = hitPos - Vector3.up * 0.08f;
                newTree.transform.rotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float sc = 0.88f + (float)rng.NextDouble() * 0.30f;
                newTree.transform.localScale = Vector3.one * sc;

                existingTreeXZ.Add(xz);
                addedTrees++;
            }
        }

        Debug.Log($"[Island1Completer] Island 1 cleaned (Trees:{removedTrees}, Grass:{removedGrass}, Rocks:{removedRocks} removed from river/peaks) & enriched (+{addedTrees} healthy lowland trees).");
    }

    private static int PruneContainerOnIsland1(string containerName, float riverPad, float maxAlt, float minNormalY)
    {
        GameObject container = GameObject.Find(containerName);
        if (container == null) return 0;

        int removed = 0;
        for (int i = container.transform.childCount - 1; i >= 0; i--)
        {
            Transform child = container.transform.GetChild(i);
            if (child == null) continue;
            Vector3 p = child.position;
            if (!IsOnIsland1(p)) continue; // STRICT: Never touch Desert / Arctic / Volcanic islands!
            if (IsForbiddenIsland1Spot(p, riverPad, maxAlt, minNormalY))
            {
                SafeDestroy(child.gameObject);
                removed++;
            }
        }
        return removed;
    }

    private static bool IsOnIsland1(Vector3 p) => p.x < 185f && p.z < 185f;

    public static bool IsForbiddenIsland1Spot(Vector3 worldPos, float riverPad = 1.6f, float maxAlt = 15.8f, float minNormalY = 0.78f)
    {
        if (!IsOnIsland1(worldPos)) return false;
        if (worldPos.y < 1.85f || worldPos.y > maxAlt) return true;
        if (Fish.SampleRiverVoid(worldPos, out _, out _)) return true;

        if (riverPad > 0f)
        {
            if (Fish.SampleRiverVoid(worldPos + new Vector3(riverPad, 0f, 0f), out _, out _) ||
                Fish.SampleRiverVoid(worldPos + new Vector3(-riverPad, 0f, 0f), out _, out _) ||
                Fish.SampleRiverVoid(worldPos + new Vector3(0f, 0f, riverPad), out _, out _) ||
                Fish.SampleRiverVoid(worldPos + new Vector3(0f, 0f, -riverPad), out _, out _))
            {
                return true;
            }
        }

        if (TrySampleTerrainSurface(worldPos.x, worldPos.z, out Vector3 tHit, out Vector3 tNorm))
        {
            if (tNorm.y < minNormalY || tHit.y > maxAlt || tHit.y < 1.85f) return true;
        }
        return false;
    }

    private static bool TrySampleTerrainSurface(float x, float z, out Vector3 hitPoint, out Vector3 hitNormal)
    {
        hitPoint = Vector3.zero;
        hitNormal = Vector3.up;
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 120f, z), Vector3.down, 180f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            string n = col.gameObject.name.ToLowerInvariant();
            if (col is TerrainCollider || n.Contains("terrain") || n.Contains("island") || n.Contains("landscape") || n.Contains("map"))
            {
                hitPoint = hits[i].point;
                hitNormal = hits[i].normal;
                return true;
            }
        }
        return false;
    }

    private static void SafeDestroy(GameObject go)
    {
        if (go == null) return;
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    private static Vector3 SnapToGround(Vector3 probe)
    {
        if (Physics.Raycast(new Vector3(probe.x, 90f, probe.z), Vector3.down, out RaycastHit hit, 160f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && !WorldDropHelper.IsWaterCollider(hit.collider))
            {
                return hit.point;
            }
        }
        return new Vector3(probe.x, 4.0f, probe.z);
    }
}
