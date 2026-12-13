using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Automatically populates and maintains Cows, Sheep, Pigs, and Wild Boars
/// across the Home Forest Island pastures without requiring manual scene wiring.
/// </summary>
public class FarmAnimalSpawner : MonoBehaviour
{
    public static FarmAnimalSpawner Instance { get; private set; }

    [Header("Population Caps")]
    public int targetCows = 5;
    public int targetSheep = 6;
    public int targetPigs = 5;
    public int targetBoars = 4;
    public int targetDeer = 5;
    // Rabbits now live natively in the Desert Biome (Island 2), not Home Forest Island 1!
    public int targetRabbits = 0;
    public float respawnCheckInterval = 60f;

    // Widely distributed across ALL Central, Northern, Eastern, and Southern Island 1 clearings — far from Western Spawn (-96, 116)!
    private static readonly Vector2[] PastureCenters = new Vector2[]
    {
        new Vector2(-10f, 96f),   // N Woods
        new Vector2(36f, 108f),   // North-Central Shore
        new Vector2(92f, 108f),   // NE Meadow
        new Vector2(4f, 62f),     // Central Clearing
        new Vector2(56f, 70f),    // East Slope
        new Vector2(86f, 44f),    // SE Forest
        new Vector2(28f, 36f),    // South Foothills
        new Vector2(-24f, 24f),   // South-Central Woods
        new Vector2(68f, 14f),    // Mountain Trail
        new Vector2(102f, 78f)    // East Coast
    };

    private float nextCheckTime = 0f;
    private int anchorCursor = 0;

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null)
        {
            Instance.MaintainPopulation();
            return;
        }
        FarmAnimalSpawner existing = FindAnyObjectByType<FarmAnimalSpawner>();
        if (existing != null)
        {
            Instance = existing;
            existing.MaintainPopulation();
            return;
        }

        GameObject host = new GameObject("FarmAnimalSpawner");
        host.AddComponent<FarmAnimalSpawner>();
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
        MaintainPopulation();
        nextCheckTime = Time.time + respawnCheckInterval;
    }

    private void Update()
    {
        if (Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + respawnCheckInterval;
            MaintainPopulation();
        }
    }

    public void MaintainPopulation()
    {
        SpawnMissingForSpecies(FarmAnimalSpecies.Cow, targetCows);
        SpawnMissingForSpecies(FarmAnimalSpecies.Sheep, targetSheep);
        SpawnMissingForSpecies(FarmAnimalSpecies.Pig, targetPigs);
        SpawnMissingForSpecies(FarmAnimalSpecies.Boar, targetBoars);
        SpawnMissingForSpecies(FarmAnimalSpecies.Deer, targetDeer);
        SpawnMissingForSpecies(FarmAnimalSpecies.Rabbit, targetRabbits);
    }

    private void SpawnMissingForSpecies(FarmAnimalSpecies species, int targetCount)
    {
        int current = 0;
        List<FarmAnimalAI> all = FarmAnimalAI.AllLivestock;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && !all[i].isDead && all[i].species == species)
            {
                current++;
            }
        }

        int needed = targetCount - current;
        for (int i = 0; i < needed; i++)
        {
            if (TryFindDryPasturePoint(out Vector3 spawnPos))
            {
                GameObject go = new GameObject($"{species}_{Random.Range(100, 999)}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = spawnPos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.AddComponent<CapsuleCollider>();
                FarmAnimalAI ai = go.AddComponent<FarmAnimalAI>();
                ai.species = species;
                go.SetActive(true);
            }
        }
    }

    private static readonly Vector2 StartCampXZ = new Vector2(-214f, -92f);

    private bool TryFindDryPasturePoint(out Vector3 point)
    {
        for (int attempt = 0; attempt < 36; attempt++)
        {
            Vector2 center = PastureCenters[(anchorCursor + attempt) % PastureCenters.Length];
            if (attempt == 0) anchorCursor = (anchorCursor + 1) % PastureCenters.Length;
            Vector2 offset = Random.insideUnitCircle * 14f;
            Vector2 xz = center + offset;
            if (Vector2.Distance(xz, StartCampXZ) < 55f) continue;

            Vector3 probe = new Vector3(xz.x, 140f, xz.y);
            if (WorldDropHelper.TrySampleAnimalGround(probe, null, out float gy) && gy >= 1.15f && gy <= 16.0f &&
                !Fish.SampleRiverVoid(new Vector3(xz.x, gy, xz.y), out _, out _))
            {
                Vector3 candidate = new Vector3(probe.x, gy, probe.z);
                bool tooCloseToOther = false;
                for (int k = 0; k < FarmAnimalAI.AllLivestock.Count; k++)
                {
                    var other = FarmAnimalAI.AllLivestock[k];
                    if (other != null && !other.isDead && Vector3.Distance(candidate, other.transform.position) < 14f)
                    {
                        tooCloseToOther = true;
                        break;
                    }
                }
                if (tooCloseToOther && attempt < 28) continue;

                point = candidate;
                return true;
            }
        }

        point = Vector3.zero;
        return false;
    }
}
