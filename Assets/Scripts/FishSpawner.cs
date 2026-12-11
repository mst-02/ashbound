using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns and manages fish in the island river.
/// Maintains 4 active fish swimming in the water void between riverbed (ground) and river plane.
/// Respawns 1 fish every 5 minutes (300s) when caught so river stays alive.
/// </summary>
public class FishSpawner : MonoBehaviour
{
    public static FishSpawner Instance { get; private set; }

    [Header("Fish Prefab & Data")]
    public GameObject fishPrefab;
    public ItemData fishItemData;

    [Header("Spawner Tuning")]
    [Tooltip("Target active fish in the river (8 to 12).")]
    public int targetFishCount = 10;
    [Tooltip("Maximum active fish simultaneously.")]
    public int maxFish = 12;
    [Tooltip("Interval between respawns in seconds (90s).")]
    public float respawnInterval = 90f;

    [Header("Hierarchy")]
    public Transform fishContainer;

    private List<Fish> activeFish = new List<Fish>();
    private MeshFilter riverMeshFilter;
    private float respawnTimer = 0f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        EnsureContainer();
        EnsureRiverMesh();
        EnsurePrefabs();
        InitialSpawn();
    }

    void Update()
    {
        activeFish.RemoveAll(f => f == null);

        // Respawn timer when fish have been caught
        if (activeFish.Count < targetFishCount)
        {
            respawnTimer += Time.deltaTime;
            if (respawnTimer >= respawnInterval)
            {
                respawnTimer = 0f;
                SpawnOneFish();
            }
        }
        else
        {
            respawnTimer = 0f;
        }
    }

    private void EnsureContainer()
    {
        if (fishContainer == null)
        {
            GameObject fc = GameObject.Find("--- RIVER FISH CONTAINER ---");
            if (fc != null) fishContainer = fc.transform;
            else
            {
                fc = new GameObject("--- RIVER FISH CONTAINER ---");
                fishContainer = fc.transform;
            }
        }
    }

    public void EnsureRiverMesh()
    {
        if (riverMeshFilter != null && riverMeshFilter.sharedMesh != null) return;

        MeshFilter[] allMfs = FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var mf in allMfs)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            string n = mf.gameObject.name.ToLower();
            string mn = mf.sharedMesh.name.ToLower();
            if (((n.Contains("river") || n.Contains("stream") || mn.Contains("river") || mn.Contains("stream")) && !n.Contains("ocean"))
                || (n.Contains("water") && !n.Contains("ocean") && !n.Contains("deep")))
            {
                riverMeshFilter = mf;

                // Ensure river is on Water layer
                int waterLayer = LayerMask.NameToLayer("Water");
                if (waterLayer >= 0) mf.gameObject.layer = waterLayer;

                // Ensure river has concave MeshCollider so raycasts against river surface succeed
                MeshCollider mc = mf.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = false;

                // Ignore collision with Player so player sinks/wades down through water to riverbed
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null)
                {
                    CharacterController cc = player.GetComponent<CharacterController>();
                    if (cc != null) Physics.IgnoreCollision(cc, mc, true);
                    Collider playerCol = player.GetComponent<Collider>();
                    if (playerCol != null) Physics.IgnoreCollision(playerCol, mc, true);
                }

                break;
            }
        }

        if (riverMeshFilter != null)
        {
            Debug.Log($"[FishSpawner] Found River Mesh on '{riverMeshFilter.gameObject.name}' with {riverMeshFilter.sharedMesh.vertexCount} vertices.");
        }
        else
        {
            Debug.Log("[FishSpawner] No dedicated River mesh in current terrain; skipping river fish spawn cleanly.");
        }
    }

    public void FindRiverZones() => EnsureRiverMesh();

    private void EnsurePrefabs()
    {
        if (fishPrefab == null)
        {
            fishPrefab = AshboundAssetRegistry.GetPrefab("Fish_Prefab");
        }
        if (fishItemData == null)
        {
            fishItemData = AshboundAssetRegistry.GetItem("raw_fish");
        }
    }

    private void InitialSpawn()
    {
        EnsureRiverMesh();
        EnsurePrefabs();

        // Clear any old/dead fish in container if restarting
        if (fishContainer != null && fishContainer.childCount > 0)
        {
            activeFish.Clear();
            for (int i = 0; i < fishContainer.childCount; i++)
            {
                Fish existing = fishContainer.GetChild(i).GetComponent<Fish>();
                if (existing != null) activeFish.Add(existing);
            }
        }

        while (activeFish.Count < targetFishCount)
        {
            if (!SpawnOneFish()) break;
        }

        Debug.Log($"[FishSpawner] Initialized {activeFish.Count} fish swimming in the river water void.");
    }

    public bool TryGetRandomRiverVoidPoint(out Vector3 voidPoint, out float waterY, out float bedY)
    {
        voidPoint = Vector3.zero;
        waterY = 0f;
        bedY = 0f;

        EnsureRiverMesh();
        if (riverMeshFilter == null) return false;

        Renderer rRenderer = riverMeshFilter.GetComponent<Renderer>();
        if (rRenderer == null) return false;

        Bounds b = rRenderer.bounds;

        for (int attempt = 0; attempt < 100; attempt++)
        {
            float rx = Random.Range(b.min.x, b.max.x);
            float rz = Random.Range(b.min.z, b.max.z);
            Vector3 testXZ = new Vector3(rx, 0f, rz);

            if (Fish.SampleRiverVoid(testXZ, out float wY, out float bY))
            {
                float depth = wY - bY;
                if (depth >= 0.20f)
                {
                    waterY = wY;
                    bedY = bY;
                    // Spawn fish submerged in the water void comfortably under the river surface
                    float submergedY = Mathf.Lerp(bY + 0.15f, wY - 0.28f, 0.40f);
                    voidPoint = new Vector3(rx, submergedY, rz);
                    return true;
                }
            }
        }

        return false;
    }

    public bool SpawnOneFish()
    {
        EnsureRiverMesh();
        EnsurePrefabs();

        if (!TryGetRandomRiverVoidPoint(out Vector3 spawnPos, out float waterY, out float bedY))
        {
            Debug.LogWarning("[FishSpawner] Could not find valid river void point for fish spawn.");
            return false;
        }

        Quaternion spawnRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject fishObj;
        if (fishPrefab != null)
        {
            fishObj = Instantiate(fishPrefab, spawnPos, spawnRot, fishContainer);
            fishObj.name = $"Island_Fish_{activeFish.Count + 1}";
        }
        else
        {
            fishObj = new GameObject($"Island_Fish_{activeFish.Count + 1}");
            fishObj.transform.SetParent(fishContainer, false);
            fishObj.transform.position = spawnPos;
            fishObj.transform.rotation = spawnRot;
        }

        Fish fish = fishObj.GetComponent<Fish>();
        if (fish == null) fish = fishObj.AddComponent<Fish>();
        fish.Initialize(this, fishItemData);

        // Ensure layer is Interactable
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            fishObj.layer = interactLayer;
            foreach (Transform c in fishObj.transform) c.gameObject.layer = interactLayer;
        }

        activeFish.Add(fish);
        return true;
    }

    public void OnFishCaught(Fish fish)
    {
        activeFish.Remove(fish);
    }
}
