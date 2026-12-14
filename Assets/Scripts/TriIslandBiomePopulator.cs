using UnityEngine;

/// <summary>
/// Populates the North-East Desert Island and North-West Arctic Island on scene load:
/// - Desert: Palm Trees, Cacti, Sun-Quartz nodes, Scorpions, Sailor's Lighter #2, Ship Core #2.
/// - Arctic: Frost Pines, Glacial Ice, Frost-Iron veins, Penguins, Polar Bears, Arctic Wolves,
///   and the Arctic Cove Escape Ship Wreck Site.
/// </summary>
public class TriIslandBiomePopulator : MonoBehaviour
{
    public static TriIslandBiomePopulator Instance { get; private set; }

    private static readonly Vector2 DesertCenter = new Vector2(250f, 270f);
    private static readonly Vector2 ArcticCenter = new Vector2(-150f, 270f);
    private static readonly Vector2 VolcanicCenter = new Vector2(315f, -155f);

    private bool hasPopulated = false;

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null)
        {
            Instance.PopulateAllIslandsNow();
            return;
        }
        TriIslandBiomePopulator existing = FindAnyObjectByType<TriIslandBiomePopulator>();
        if (existing != null)
        {
            Instance = existing;
            existing.PopulateAllIslandsNow();
            return;
        }
        GameObject host = new GameObject("TriIslandBiomePopulator");
        host.AddComponent<TriIslandBiomePopulator>();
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
        PopulateAllIslandsNow();
    }

    public void PopulateAllIslandsNow()
    {
        if (hasPopulated) return;
        hasPopulated = true;
        PopulateDesertIsland();
        PopulateArcticIsland();
        PopulateVolcanicIsland();
    }

    private void PopulateDesertIsland()
    {
        if (GameObject.Find("Island_Desert_NorthEast") == null) return;

        // Palms, Cacti, Sun-Quartz Sandstone nodes
        SpawnNodes(BiomeNodeKind.PalmTree, DesertCenter, 10f, 68f, 18, IslandBiome.Desert);
        SpawnNodes(BiomeNodeKind.Cactus, DesertCenter, 12f, 68f, 14, IslandBiome.Desert);
        SpawnNodes(BiomeNodeKind.SunQuartzRock, DesertCenter, 18f, 66f, 9, IslandBiome.Desert);

        // Desert Scorpions
        SpawnBiomeCreatures(BiomeCreatureKind.Scorpion, DesertCenter, 16f, 62f, 5);

        // Desert Oasis Pool + Rim
        Vector3 oasisPos = SnapToIslandGround(new Vector3(DesertCenter.x, 40f, DesertCenter.y));
        BuildPoolVisual("Desert_OasisPool", oasisPos, 7.5f, new Color(0.14f, 0.72f, 0.78f), new Color(0.76f, 0.68f, 0.48f), isLava: false);

        // Oasis Explorer Story Board
        SpawnBiomeStoryBoard("Desert_Oasis_Log",
            SnapToIslandGround(new Vector3(244f, 40f, 263f)), 35f,
            "DESERT OASIS LOG",
            "Fresh water beside the sandstone ridge keeps heatstroke at bay.\n\nMine Sun-Quartz and enter Brimstone Grotto (SE of the dunes) for Coal and Sulfur, or cross the SE piers toward the smoking Obsidian Atoll.");

        // Lighter #2 near the Oasis shrine
        Vector3 lighterPos = SnapToIslandGround(new Vector3(256f, 35f, 274f));
        SpawnLighterPickup(lighterPos, 2, "Found Sailor's Lighter #2 beside the Desert Oasis! Keep it safe for a Campfire.");

        // Ship Core #2 atop Eastern Sandstone Ridge
        Vector3 corePos = SnapToIslandGround(new Vector3(286f, 40f, 270f));
        SpawnShipCore(corePos, "ship_core_2", "Solar Dynamo Ship Core #2");
    }

    private void PopulateArcticIsland()
    {
        if (GameObject.Find("Island_Arctic_NorthWest") == null) return;

        // Frost Pines, Glacial Ice, Frost-Iron veins
        SpawnNodes(BiomeNodeKind.FrostPine, ArcticCenter, 14f, 66f, 20, IslandBiome.Arctic);
        SpawnNodes(BiomeNodeKind.GlacialIce, ArcticCenter, 10f, 58f, 9, IslandBiome.Arctic);
        SpawnNodes(BiomeNodeKind.FrostIronVein, ArcticCenter, 18f, 64f, 8, IslandBiome.Arctic);

        // Penguins, Polar Bears & Arctic Wolves
        SpawnBiomeCreatures(BiomeCreatureKind.Penguin, ArcticCenter, 8f, 52f, 6);
        SpawnBiomeCreatures(BiomeCreatureKind.PolarBear, ArcticCenter, 22f, 60f, 3);

        for (int i = 0; i < 4; i++)
        {
            if (TryFindDryPoint(ArcticCenter, 18f, 56f, out Vector3 wolfPos))
            {
                GameObject w = new GameObject($"ArcticWolf_{i}");
                w.SetActive(false);
                w.transform.SetParent(transform);
                w.transform.position = wolfPos;
                w.AddComponent<CapsuleCollider>();
                WildPredatorAI ai = w.AddComponent<WildPredatorAI>();
                ai.species = PredatorSpecies.Wolf;
                w.SetActive(true);
            }
        }

        // Escape Ship Wreck Site at Northern Arctic Cove + Rescue Beacon + Story Board
        Vector3 covePos = SnapToIslandGround(new Vector3(-150f, 40f, 342f));
        BuildEscapeShipWreckSite(covePos);
        BuildTorchCairn("Arctic_RescueBeacon", SnapToIslandGround(covePos + new Vector3(4.5f, 0f, -3.5f)), new Color(0.40f, 0.85f, 1.0f));
        SpawnBiomeStoryBoard("Arctic_Escape_Log",
            SnapToIslandGround(covePos + new Vector3(-4.2f, 0f, -4.0f)), 155f,
            "ARCTIC ESCAPE COVE LOG",
            "The half-frozen hull needs 4 Ship Cores + Wood, Rope & Iron Nails to break through the Arctic pack ice:\n- Heartwood Core #1 (Home Island Cave)\n- Solar Dynamo #2 (Desert Ridge)\n- Cryo-Core #3 (Arctic Rune Vault)\n- Obsidian Thermal Core #4 (SE Volcanic Cave #4).");
    }

    private void PopulateVolcanicIsland()
    {
        if (GameObject.Find("Island_Volcanic_SouthEast") == null) return;

        // Glowing Obsidian & Thermal Quartz rocks on Volcanic plateau
        SpawnNodes(BiomeNodeKind.SunQuartzRock, VolcanicCenter, 16f, 60f, 9, IslandBiome.Volcanic);

        // Central Glowing Caldera Magma Pool
        Vector3 calderaPos = SnapToIslandGround(new Vector3(VolcanicCenter.x, 45f, VolcanicCenter.y));
        BuildPoolVisual("Volcanic_CalderaLavaPool", calderaPos, 8.2f, new Color(1.0f, 0.34f, 0.06f), new Color(0.14f, 0.12f, 0.13f), isLava: true);

        // Basalt Torch Cairns lighting bridge approach & caldera edge
        Vector2[] cairnOffsets = {
            new Vector2(-26f, 26f),
            new Vector2(20f, 18f),
            new Vector2(-18f, -24f),
            new Vector2(22f, -14f)
        };
        for (int i = 0; i < cairnOffsets.Length; i++)
        {
            Vector3 cPos = SnapToIslandGround(new Vector3(VolcanicCenter.x + cairnOffsets[i].x, 45f, VolcanicCenter.y + cairnOffsets[i].y));
            BuildTorchCairn($"Volcanic_TorchCairn_{i}", cPos, new Color(1.0f, 0.48f, 0.14f));
        }

        // Scorpions + Obsidian Predators
        SpawnBiomeCreatures(BiomeCreatureKind.Scorpion, VolcanicCenter, 15f, 54f, 3);
        for (int i = 0; i < 2; i++)
        {
            if (TryFindDryPoint(VolcanicCenter, 18f, 52f, out Vector3 wolfPos))
            {
                GameObject w = new GameObject($"VolcanicAlphaWolf_{i}");
                w.SetActive(false);
                w.transform.SetParent(transform);
                w.transform.position = wolfPos;
                w.AddComponent<CapsuleCollider>();
                WildPredatorAI ai = w.AddComponent<WildPredatorAI>();
                ai.species = PredatorSpecies.Wolf;
                w.SetActive(true);
            }
        }

        // Captain's Storm Secret Story Board facing bridge arrival
        Vector3 logPos = SnapToIslandGround(new Vector3(VolcanicCenter.x - 24f, 45f, VolcanicCenter.y + 22f));
        SpawnBiomeStoryBoard("Volcanic_Captain_Log", logPos, 145f,
            "THE OBSIDIAN CALDERA SECRET",
            "Capt. Vance's Final Entry: The basalt furnace inside Cave #4 (SE Rim) holds pure Sulfur and Rare Crystals.\n\nWatch your warmth meter near the caldera — and don't fall off the obsidian rim!");
    }

    private void SpawnBiomeStoryBoard(string name, Vector3 pos, float yaw, string title, string body)
    {
        if (GameObject.Find(name) != null) return;
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var lb = go.AddComponent<IslandLoreBoard>();
        lb.boardTitle = title;
        lb.boardBody = body;
        lb.EnsureBoardColliderAndVisual();
    }

    private void BuildPoolVisual(string poolName, Vector3 pos, float radius, Color liquidColor, Color rimColor, bool isLava)
    {
        GameObject pool = new GameObject(poolName);
        pool.transform.SetParent(transform);
        pool.transform.position = pos;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material liquidMat = new Material(shader) { color = liquidColor };
        if (isLava)
        {
            liquidMat.EnableKeyword("_EMISSION");
            liquidMat.SetColor("_EmissionColor", liquidColor * 2.1f);
        }
        Material rimMat = new Material(shader) { color = rimColor };

        GameObject disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disk.name = "Surface";
        disk.transform.SetParent(pool.transform, false);
        disk.transform.localPosition = new Vector3(0f, 0.14f, 0f);
        disk.transform.localScale = new Vector3(radius * 2f, 0.10f, radius * 2f);
        disk.GetComponent<Renderer>().sharedMaterial = liquidMat;

        for (int i = 0; i < 12; i++)
        {
            float ang = i * (Mathf.PI * 2f / 12f);
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rock.name = $"RimRock_{i}";
            rock.transform.SetParent(pool.transform, false);
            rock.transform.localPosition = new Vector3(Mathf.Cos(ang) * radius, 0.25f, Mathf.Sin(ang) * radius);
            rock.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), ang * Mathf.Rad2Deg, Random.Range(-10f, 10f));
            rock.transform.localScale = new Vector3(2.2f, 0.7f, 1.6f);
            rock.GetComponent<Renderer>().sharedMaterial = rimMat;
        }

        if (isLava)
        {
            GameObject lg = new GameObject("LavaGlow");
            lg.transform.SetParent(pool.transform, false);
            lg.transform.localPosition = new Vector3(0f, 2.2f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1.0f, 0.42f, 0.12f);
            l.range = 24f;
            l.intensity = 3.2f;

            // Towering Volcanic Caldera Smoke & Ash Plume visible from Home Island
            GameObject smokeGo = new GameObject("Volcanic_CalderaSmokePlume");
            smokeGo.transform.SetParent(pool.transform, false);
            smokeGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            smokeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem ps = smokeGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 10.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5.2f, 8.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(5.0f, 10.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.26f, 0.20f, 0.18f, 0.72f), new Color(0.58f, 0.26f, 0.14f, 0.50f));
            main.maxParticles = 85;
            main.gravityModifier = -0.06f;
            var em = ps.emission;
            em.rateOverTime = 14f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 18f;
            sh.radius = radius * 0.45f;
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (pShader != null)
            {
                Material smokeMat = new Material(pShader) { color = new Color(0.32f, 0.22f, 0.18f, 0.72f) };
                smokeMat.mainTexture = CreateSoftCircleSmokeTex();
                smokeMat.SetFloat("_Surface", 1f);
                smokeMat.SetFloat("_Blend", 0f);
                smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                smokeMat.SetFloat("_ZWrite", 0f);
                smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                smokeMat.renderQueue = 3000;
                var pr = smokeGo.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = smokeMat;
            }
        }
        else
        {
            SphereCollider sc = pool.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = radius + 1.5f;
            pool.AddComponent<OasisDrinkSpot>();
        }
    }

    private static Texture2D CreateSoftCircleSmokeTex()
    {
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x + 0.5f) / sz * 2f - 1f;
                float dy = (y + 0.5f) / sz * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    private sealed class OasisDrinkSpot : MonoBehaviour, IInteractable
    {
        public string GetInteractionPrompt() => "💧 [E] Drink Cool Oasis Water (+Hydration)";

        public void OnInteract(GameObject interactor)
        {
            PlayerStats ps = PlayerStats.LocalPlayer;
            if (ps == null) return;
            ps.Drink(100f);
            AshboundAudioManager.PlayDrinkSound();
            PlayerCombat.LocalInstance?.TriggerExternalConsumeAnimation(AshboundAssetRegistry.GetItem("coconut"));
            UIManager.Instance?.ShowTemporaryPrompt("💧 Refreshed Hydration at the Desert Oasis! (100%)", 2.2f);
        }
    }

    private void BuildTorchCairn(string name, Vector3 pos, Color flameColor)
    {
        GameObject cairn = new GameObject(name);
        cairn.transform.SetParent(transform);
        cairn.transform.position = pos;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material stoneMat = new Material(shader) { color = new Color(0.20f, 0.20f, 0.22f) };
        Material flameMat = new Material(shader) { color = flameColor };
        flameMat.EnableKeyword("_EMISSION");
        flameMat.SetColor("_EmissionColor", flameColor * 2.5f);

        GameObject baseCol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseCol.transform.SetParent(cairn.transform, false);
        baseCol.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        baseCol.transform.localScale = new Vector3(0.65f, 0.75f, 0.65f);
        baseCol.GetComponent<Renderer>().sharedMaterial = stoneMat;

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.transform.SetParent(cairn.transform, false);
        orb.transform.localPosition = new Vector3(0f, 1.65f, 0f);
        orb.transform.localScale = Vector3.one * 0.45f;
        orb.GetComponent<Renderer>().sharedMaterial = flameMat;

        GameObject lg = new GameObject("BeaconLight");
        lg.transform.SetParent(cairn.transform, false);
        lg.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        Light l = lg.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = flameColor;
        l.range = 14f;
        l.intensity = 2.0f;
    }

    private void SpawnNodes(BiomeNodeKind kind, Vector2 center, float minR, float maxR, int count, IslandBiome requiredBiome)
    {
        for (int i = 0; i < count; i++)
        {
            if (TryFindDryPoint(center, minR, maxR, out Vector3 pt))
            {
                if (BiomeAtmosphereAndSurvival.DetermineBiome(pt) != requiredBiome) continue;
                GameObject go = new GameObject($"{kind}_{i}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = pt;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                BiomeHarvestNode node = go.AddComponent<BiomeHarvestNode>();
                node.nodeKind = kind;
                go.SetActive(true);
            }
        }
    }

    private void SpawnBiomeCreatures(BiomeCreatureKind kind, Vector2 center, float minR, float maxR, int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (TryFindDryPoint(center, minR, maxR, out Vector3 pt))
            {
                GameObject go = new GameObject($"{kind}_{i}");
                go.SetActive(false);
                go.transform.SetParent(transform);
                go.transform.position = pt;
                go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                go.AddComponent<CapsuleCollider>();
                BiomeHazardCreatureAI ai = go.AddComponent<BiomeHazardCreatureAI>();
                ai.kind = kind;
                go.SetActive(true);
            }
        }
    }

    private void SpawnLighterPickup(Vector3 pos, int index, string note)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = $"LighterPickup_{index}";
        go.transform.SetParent(transform);
        go.transform.position = pos + Vector3.up * 0.25f;
        go.transform.localScale = new Vector3(0.28f, 0.42f, 0.22f);
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(0.95f, 0.70f, 0.16f);

        BoxCollider box = go.GetComponent<BoxCollider>();
        if (box != null)
        {
            box.isTrigger = true;
            box.size = new Vector3(2.8f, 3.0f, 2.8f);
        }

        Light glow = go.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.65f, 0.2f);
        glow.range = 4.5f;
        glow.intensity = 1.5f;

        LighterWorldPickup lp = go.AddComponent<LighterWorldPickup>();
        lp.lighterIndex = index;
        lp.discoveryNote = note;
    }

    private void SpawnShipCore(Vector3 pos, string itemId, string title)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = $"ShipCore_{itemId}";
        go.transform.SetParent(transform);
        go.transform.position = pos + Vector3.up * 0.45f;
        go.transform.localScale = Vector3.one * 0.65f;
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.material.color = new Color(1.0f, 0.55f, 0.12f);

        SphereCollider sc = go.GetComponent<SphereCollider>();
        if (sc != null)
        {
            sc.isTrigger = true;
            sc.radius = 2.0f;
        }

        ShipCorePickup pickup = go.AddComponent<ShipCorePickup>();
        pickup.itemId = itemId;
        pickup.coreTitle = title;
    }

    private void BuildEscapeShipWreckSite(Vector3 pos)
    {
        GameObject wreck = new GameObject("EscapeShip_WreckSite");
        wreck.transform.SetParent(transform);
        wreck.transform.position = pos;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material timberMat = new Material(shader) { color = new Color(0.30f, 0.20f, 0.12f) };
        Material sailMat = new Material(shader) { color = new Color(0.84f, 0.82f, 0.76f) };

        GameObject wreckPref = AshboundAssetRegistry.GetPrefab("Ship_WreckHull_3D");
        if (wreckPref != null)
        {
            Instantiate(wreckPref, wreck.transform);
        }
        else
        {
            CreateWreckPart(wreck.transform, "BrokenHull", new Vector3(0f, 0.65f, 0f), new Vector3(3.4f, 1.3f, 8.2f), Quaternion.Euler(0f, 22f, -12f), timberMat);
            CreateWreckPart(wreck.transform, "SnappedMast", new Vector3(0.4f, 2.2f, 0.5f), new Vector3(0.32f, 4.2f, 0.32f), Quaternion.Euler(18f, 0f, -24f), timberMat);
            CreateWreckPart(wreck.transform, "TornSail", new Vector3(0.9f, 2.8f, 0.5f), new Vector3(1.8f, 1.6f, 0.12f), Quaternion.Euler(18f, 12f, -24f), sailMat);
        }

        BoxCollider trigger = wreck.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 1.2f, 0f);
        trigger.size = new Vector3(5.5f, 3.0f, 9.5f);

        wreck.AddComponent<BuildableEscapeShip>();
    }

    private static void CreateWreckPart(Transform parent, string name, Vector3 localPos, Vector3 scale, Quaternion rot, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localRotation = rot;
        p.transform.localScale = scale;
        Renderer r = p.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private static bool TryFindDryPoint(Vector2 center, float minR, float maxR, out Vector3 point)
    {
        for (int attempt = 0; attempt < 32; attempt++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(minR, maxR);
            Vector3 probe = new Vector3(center.x + Mathf.Cos(ang) * dist, 140f, center.y + Mathf.Sin(ang) * dist);

            if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 180f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider == null || WorldDropHelper.IsWaterCollider(hit.collider) || hit.point.y < 0.9f)
                    continue;
                if (hit.collider.GetComponentInParent<BuildableStructure>() != null)
                    continue;
                point = hit.point;
                return true;
            }
        }
        point = Vector3.zero;
        return false;
    }

    private static Vector3 SnapToIslandGround(Vector3 probe)
    {
        if (Physics.Raycast(new Vector3(probe.x, 140f, probe.z), Vector3.down, out RaycastHit hit, 180f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!WorldDropHelper.IsWaterCollider(hit.collider))
            {
                return hit.point;
            }
        }
        return new Vector3(probe.x, 2f, probe.z);
    }
}
