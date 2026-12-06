using UnityEngine;

/// <summary>
/// Automatically populates Birds, Predators, Horses, and Camels across all 3 islands
/// (Home Forest, North-East Desert, and North-West Arctic).
/// </summary>
public class WildEcosystemSpawner : MonoBehaviour
{
    public static WildEcosystemSpawner Instance { get; private set; }

    private static readonly Vector2 HomeCenter = new Vector2(82f, 92f);
    private static readonly Vector2 DesertCenter = new Vector2(250f, 270f);
    private static readonly Vector2 ArcticCenter = new Vector2(-150f, 270f);
    private static readonly Vector2 VolcanicCenter = new Vector2(315f, -155f);

    private float nextMaintenanceTime = 0f;

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null)
        {
            Instance.MaintainEcosystem();
            return;
        }
        WildEcosystemSpawner existing = FindAnyObjectByType<WildEcosystemSpawner>();
        if (existing != null)
        {
            Instance = existing;
            existing.MaintainEcosystem();
            return;
        }
        GameObject host = new GameObject("WildEcosystemSpawner");
        host.AddComponent<WildEcosystemSpawner>();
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
        MaintainEcosystem();
        nextMaintenanceTime = Time.time + 75f;
    }

    private void Update()
    {
        if (Time.time >= nextMaintenanceTime)
        {
            nextMaintenanceTime = Time.time + 75f;
            MaintainEcosystem();
        }
    }

    public void MaintainEcosystem()
    {
        // 1. Biome Birds (Island 1 forest + coastal, Desert Vultures, Arctic Snow Owls, Volcanic Ash Vultures)
        MaintainBirds(BiomeBirdSpecies.ForestSongbird, HomeCenter, 48f, 10, 5.5f);
        MaintainBirds(BiomeBirdSpecies.Seagull, new Vector2(88f, 118f), 55f, 7, 7.5f);
        MaintainBirds(BiomeBirdSpecies.DesertVulture, DesertCenter, 55f, 5, 7.5f);
        MaintainBirds(BiomeBirdSpecies.SnowOwl, ArcticCenter, 55f, 5, 7.5f);
        MaintainBirds(BiomeBirdSpecies.DesertVulture, VolcanicCenter, 50f, 3, 9.0f);

        // 2. Day/Night Predators isolated into dedicated wild territories AWAY from spawn & livestock!
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(-48f, 32f), 6f, 24f, 3);
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(14f, -4f), 6f, 22f, 2);
        MaintainPredators(PredatorSpecies.Bear, new Vector2(-36f, 12f), 6f, 18f, 2);
        MaintainPredators(PredatorSpecies.DesertLion, DesertCenter, 12f, 58f, 2);
        MaintainPredators(PredatorSpecies.Hyena, DesertCenter, 16f, 65f, 4);
        MaintainPredators(PredatorSpecies.Wolf, VolcanicCenter, 18f, 54f, 2);

        // 3. Wild Desert Rabbits (strictly in Desert Biome Island 2!) + Mounts
        MaintainDesertRabbits(6);
        MaintainMounts(MountSpecies.Horse, new Vector2(-12f, 66f), 42f, 4);
        MaintainMounts(MountSpecies.Camel, DesertCenter, 52f, 4);
    }

    private void MaintainDesertRabbits(int targetCap)
    {
        int current = 0;
        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            var a = FarmAnimalAI.AllLivestock[i];
            if (a != null && !a.isDead && a.species == FarmAnimalSpecies.Rabbit) current++;
        }
        for (int i = current; i < targetCap; i++)
        {
            if (TryFindDryGround(DesertCenter, 10f, 58f, out Vector3 pos))
            {
                GameObject go = new GameObject($"DesertRabbit_{Random.Range(100, 999)}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.AddComponent<CapsuleCollider>();
                FarmAnimalAI ai = go.AddComponent<FarmAnimalAI>();
                ai.species = FarmAnimalSpecies.Rabbit;
                go.SetActive(true);
            }
        }
    }

    private void MaintainBirds(BiomeBirdSpecies species, Vector2 center, float radius, int cap, float heightOffset)
    {
        int current = 0;
        for (int i = 0; i < BiomeBirdAI.AllBirds.Count; i++)
        {
            var b = BiomeBirdAI.AllBirds[i];
            if (b == null || b.isDead || b.species != species) continue;
            Vector2 bx = new Vector2(b.transform.position.x, b.transform.position.z);
            if (Vector2.Distance(bx, center) <= 115f) current++;
        }

        for (int i = current; i < cap; i++)
        {
            Vector2 rnd = Random.insideUnitCircle * radius;
            Vector3 pos = new Vector3(center.x + rnd.x, heightOffset + Random.Range(1.5f, 4.5f), center.y + rnd.y);
            GameObject go = new GameObject($"Bird_{species}_{Random.Range(100, 999)}");
            go.SetActive(false);
            go.transform.SetParent(transform);
            go.transform.position = pos;
            go.AddComponent<SphereCollider>();
            BiomeBirdAI ai = go.AddComponent<BiomeBirdAI>();
            ai.species = species;
            go.SetActive(true);
        }
    }

    private void MaintainPredators(PredatorSpecies species, Vector2 center, float minR, float maxR, int cap)
    {
        int current = 0;
        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            var p = WildPredatorAI.AllPredators[i];
            if (p == null || p.isDead || p.species != species) continue;
            Vector2 px = new Vector2(p.transform.position.x, p.transform.position.z);
            if (Vector2.Distance(px, center) <= 115f) current++;
        }

        for (int i = current; i < cap; i++)
        {
            if (TryFindDryGround(center, minR, maxR, out Vector3 pos))
            {
                GameObject go = new GameObject($"Predator_{species}_{Random.Range(100, 999)}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.AddComponent<CapsuleCollider>();
                WildPredatorAI ai = go.AddComponent<WildPredatorAI>();
                ai.species = species;
                go.SetActive(true);
            }
        }
    }

    private void MaintainMounts(MountSpecies species, Vector2 center, float radius, int cap)
    {
        int current = 0;
        for (int i = 0; i < MountAI.AllMounts.Count; i++)
        {
            var m = MountAI.AllMounts[i];
            if (m != null && m.species == species) current++;
        }

        for (int i = current; i < cap; i++)
        {
            if (TryFindDryGround(center, 12f, radius, out Vector3 pos))
            {
                GameObject go = new GameObject($"Mount_{species}_{Random.Range(100, 999)}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.AddComponent<CapsuleCollider>();
                MountAI mount = go.AddComponent<MountAI>();
                mount.species = species;
                go.SetActive(true);
            }
        }
    }

    private static bool TryFindDryGround(Vector2 center, float minR, float maxR, out Vector3 point)
    {
        Vector2 startCampXZ = new Vector2(98f, 113f);
        for (int attempt = 0; attempt < 36; attempt++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minR, maxR);
            Vector2 xz = new Vector2(center.x + Mathf.Cos(ang) * dist, center.y + Mathf.Sin(ang) * dist);
            if (xz.x < 185f && xz.y < 185f && Vector2.Distance(xz, startCampXZ) < 48f) continue;

            Vector3 probe = new Vector3(xz.x, 140f, xz.y);
            if (WorldDropHelper.TrySampleAnimalGround(probe, null, out float gy) && gy >= 1.1f &&
                !Fish.SampleRiverVoid(new Vector3(xz.x, gy, xz.y), out _, out _))
            {
                if (xz.x < 185f && xz.y < 185f && gy > 16.5f) continue;
                point = new Vector3(probe.x, gy, probe.z);
                return true;
            }
        }

        point = Vector3.zero;
        return false;
    }
}
