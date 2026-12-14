using UnityEngine;

/// <summary>
/// Automatically populates Birds, Predators, Horses, and Camels across all 3 islands
/// (Home Forest, North-East Desert, and North-West Arctic).
/// </summary>
public class WildEcosystemSpawner : MonoBehaviour
{
    public static WildEcosystemSpawner Instance { get; private set; }

    private static readonly Vector2 HomeCenter = new Vector2(44f, 66f);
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
        // 1. Biome Birds: Forest Songbirds strictly inland in Island 1 woods; Seagulls strictly over coastal beaches & sea!
        MaintainBirds(BiomeBirdSpecies.ForestSongbird, new Vector2(-48f, 40f), 32f, 4, 6.0f);
        MaintainBirds(BiomeBirdSpecies.ForestSongbird, new Vector2(36f, 62f), 32f, 4, 6.0f);
        MaintainBirds(BiomeBirdSpecies.Seagull, new Vector2(-224f, -92f), 28f, 3, 7.5f);
        MaintainBirds(BiomeBirdSpecies.Seagull, new Vector2(106f, 128f), 28f, 2, 7.5f);
        MaintainBirds(BiomeBirdSpecies.Seagull, new Vector2(128f, -38f), 28f, 2, 7.5f);
        MaintainBirds(BiomeBirdSpecies.DesertVulture, DesertCenter, 55f, 5, 7.5f);
        MaintainBirds(BiomeBirdSpecies.SnowOwl, ArcticCenter, 55f, 5, 7.5f);
        MaintainBirds(BiomeBirdSpecies.DesertVulture, VolcanicCenter, 50f, 3, 9.0f);

        // 2. Day/Night Predators distributed across 5 separate wilderness zones around Island 1 (never bunched in one spot!)
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(-128f, 62f), 8f, 26f, 2);
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(-42f, 64f), 8f, 24f, 1);
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(34f, 94f), 8f, 24f, 1);
        MaintainPredators(PredatorSpecies.Wolf, new Vector2(82f, 14f), 8f, 24f, 2);
        MaintainPredators(PredatorSpecies.Bear, new Vector2(-34f, -18f), 8f, 22f, 1);
        MaintainPredators(PredatorSpecies.Bear, new Vector2(68f, 58f), 8f, 22f, 1);
        MaintainPredators(PredatorSpecies.DesertLion, DesertCenter, 12f, 58f, 2);
        MaintainPredators(PredatorSpecies.Hyena, DesertCenter, 16f, 65f, 4);
        MaintainPredators(PredatorSpecies.Wolf, VolcanicCenter, 18f, 54f, 2);

        // 3. Wild Desert Rabbits (strictly in Desert Biome Island 2!) + Mounts
        MaintainDesertRabbits(6);
        MaintainMounts(MountSpecies.Horse, new Vector2(-64f, 44f), 34f, 4);
        MaintainMounts(MountSpecies.Camel, DesertCenter, 52f, 4);

        // 4. Missing Biome Wildlife: Coastal Shore Crabs, Highland Goats, Volcanic Magma Lizards
        MaintainMissingWildlife(MissingWildlifeKind.ShoreCrab, new Vector2(-208f, -98f), 4f, 24f, 3, allowShoreline: true);
        MaintainMissingWildlife(MissingWildlifeKind.ShoreCrab, new Vector2(118f, -32f), 4f, 24f, 2, allowShoreline: true);
        MaintainMissingWildlife(MissingWildlifeKind.MountainGoat, new Vector2(18f, 38f), 14f, 48f, 4, allowShoreline: false);
        MaintainMissingWildlife(MissingWildlifeKind.MagmaLizard, VolcanicCenter, 14f, 54f, 3, allowShoreline: false);
    }

    private void MaintainMissingWildlife(MissingWildlifeKind kind, Vector2 center, float minR, float maxR, int cap, bool allowShoreline)
    {
        int current = 0;
        for (int i = 0; i < MissingBiomeCreatureAI.AllMissingWildlife.Count; i++)
        {
            var c = MissingBiomeCreatureAI.AllMissingWildlife[i];
            if (c == null || c.isDead || c.kind != kind) continue;
            if (Vector2.Distance(new Vector2(c.transform.position.x, c.transform.position.z), center) <= 105f)
                current++;
        }

        for (int i = current; i < cap; i++)
        {
            Vector3 pos;
            bool ok = TryFindDryGround(center, minR, maxR, out pos);
            if (!ok && allowShoreline)
            {
                Vector2 rnd = center + Random.insideUnitCircle.normalized * Random.Range(minR, maxR);
                if (WorldDropHelper.TrySampleAnimalGround(new Vector3(rnd.x, 45f, rnd.y), null, out float gy) && gy >= 0.45f && gy <= 4.5f)
                {
                    pos = new Vector3(rnd.x, gy, rnd.y);
                    ok = true;
                }
            }
            if (!ok) continue;

            GameObject go = new GameObject($"Wildlife_{kind}_{Random.Range(100, 999)}");
            go.SetActive(false);
            go.transform.SetParent(transform);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            go.AddComponent<CapsuleCollider>();
            MissingBiomeCreatureAI ai = go.AddComponent<MissingBiomeCreatureAI>();
            ai.kind = kind;
            go.SetActive(true);
        }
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
        Vector2 startCampXZ = new Vector2(-214f, -92f);
        Vector2 cave1XZ = new Vector2(54f, -34f);
        Vector2 cave1BXZ = new Vector2(-22f, 54f);
        for (int attempt = 0; attempt < 36; attempt++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minR, maxR);
            Vector2 xz = new Vector2(center.x + Mathf.Cos(ang) * dist, center.y + Mathf.Sin(ang) * dist);
            if (xz.x < 185f && xz.y < 185f)
            {
                if (Vector2.Distance(xz, startCampXZ) < 52f) continue;
                if (Vector2.Distance(xz, cave1XZ) < 16f || Vector2.Distance(xz, cave1BXZ) < 16f) continue;
            }

            Vector3 probe = new Vector3(xz.x, 140f, xz.y);
            if (WorldDropHelper.TrySampleAnimalGround(probe, null, out float gy) && gy >= 1.1f &&
                !Fish.SampleRiverVoid(new Vector3(xz.x, gy, xz.y), out _, out _))
            {
                if (xz.x < 185f && xz.y < 185f && gy > 16.5f) continue;
                Vector3 candidate = new Vector3(probe.x, gy, probe.z);
                bool crowded = false;
                for (int k = 0; k < WildPredatorAI.AllPredators.Count; k++)
                {
                    var p = WildPredatorAI.AllPredators[k];
                    if (p != null && !p.isDead && Vector3.Distance(candidate, p.transform.position) < 16f) { crowded = true; break; }
                }
                if (!crowded)
                {
                    for (int k = 0; k < MountAI.AllMounts.Count; k++)
                    {
                        var m = MountAI.AllMounts[k];
                        if (m != null && Vector3.Distance(candidate, m.transform.position) < 14f) { crowded = true; break; }
                    }
                }
                if (crowded && attempt < 28) continue;

                point = candidate;
                return true;
            }
        }

        point = Vector3.zero;
        return false;
    }
}
