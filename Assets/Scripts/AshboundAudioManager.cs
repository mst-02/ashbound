using UnityEngine;

public enum SurfaceAudioType
{
    Grass,
    Sand,
    Snow,
    WoodBridge,
    Water,
    Stone
}

public enum ToolImpactKind
{
    WoodChop,
    RockMine,
    SwordSlash,
    BowTwang,
    FleshHit,
    BuildThud
}

public enum WildlifeCallKind
{
    ChickenCluck,
    CowMoo,
    SheepBaa,
    PigOink,
    WolfHowl,
    BirdChirp,
    SeagullCry,
    OwlHoot
}

public enum BookAudioKind
{
    Open,
    Flip,
    Close
}

/// <summary>
/// Upgraded Real-Audio Manager for Ashbound:
/// - Loads 56 curated CC0/PD recorded SFX & 44.1kHz acoustic loops from Resources/Audio/.
/// - Multi-clip variation arrays for Footsteps, Wood Chop, Rock Mine, Slash, Flesh Hit, Eat, Drink, Book, Pack & Monsters.
/// - Close, punchy mix (no distant muffled levels) + proximity-attenuated Campfire crackle & layered Forest birdsong.
/// </summary>
public class AshboundAudioManager : MonoBehaviour
{
    public static AshboundAudioManager Instance { get; private set; }

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float sfxVolume = 0.88f;
    [Range(0f, 1f)] public float ambientVolume = 0.16f;
    [Range(0f, 1f)] public float fireVolume = 0.22f;

    [Header("Optional Custom Clip Overrides")]
    public AudioClip customWoodChop;
    public AudioClip customRockMine;
    public AudioClip customFireLoop;

    private AudioSource sfxSource;
    private AudioSource[] sfxPool;
    private int sfxPoolIndex = 0;
    private AudioSource wildlife3DSource;
    private AudioSource ambientSource;
    private AudioSource birdsAmbienceSource;
    private AudioSource fireLoopSource;

    // Multi-variation real CC0 SFX banks
    private AudioClip[] stepGrassClips, stepSandClips, stepSnowClips, stepWoodClips, stepWaterClips, stepStoneClips;
    private AudioClip universalWalkClip;
    private AudioClip[] woodChopClips, rockMineClips, slashClips, fleshHitClips, buildThudClips;
    private AudioClip[] eatClips, drinkClips, monsterRoarClips;
    private AudioClip bowClip, emberWarnClip, fireLoopClip, igniteFireClip;
    private AudioClip bookOpenClip, bookFlipClip, bookCloseClip, packOpenClip, packCloseClip;
    private AudioClip uiClickClip, uiHoverClip, waterSplashClip;
    private AudioClip windForestClip, windDesertClip, windArcticClip, caveHumClip, forestBirdAmbienceClip;
    private AudioClip callChicken, callCow, callSheep, callPig, callWolf, callBird, callSeagull, callOwl;
    private AudioClip horseGallopClip, horseNeighClip, jumpClip, landClip, pickupClip, swingWhooshClip;
    private AudioClip treeFallClip, rockScrapeClip, woodCreakClip, trapSnapClip, playerHurtClip;
    private AudioClip bridgeCompleteClip, swimStrokeClip, oceanWavesClip;

    private Vector3 lastStepPos;
    private float stepDistanceAccum = 0f;
    private bool stepPosInitialized = false;

    private float nextWildlifeCallTime = 4f;
    private IslandBiome lastWindBiome = (IslandBiome)(-1);
    private bool lastInCaveWind = false;

    public static void EnsureSceneAudio()
    {
        if (Instance == null)
        {
            AshboundAudioManager existing = FindAnyObjectByType<AshboundAudioManager>();
            if (existing != null) Instance = existing;
            else
            {
                GameObject host = new GameObject("AshboundAudioManager");
                host.AddComponent<AshboundAudioManager>();
            }
        }
        if (Instance != null)
        {
            Instance.lastWindBiome = (IslandBiome)(-1);
            Instance.stepPosInitialized = false;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (Application.isPlaying) DontDestroyOnLoad(gameObject);

        SetupSources();
        LoadRealAudioBank();
        AshboundInput.EnsureInitialized();
        ApplyVolumeProfile(AshboundInput.SfxVolume, AshboundInput.NatureVolume, AshboundInput.CampfireVolume);
    }

    public void ApplyVolumeProfile(float sfx, float nature, float fire)
    {
        sfxVolume = Mathf.Clamp01(sfx);
        ambientVolume = Mathf.Clamp01(nature);
        fireVolume = Mathf.Clamp01(fire);
        if (ambientSource != null) ambientSource.volume = ambientVolume;
    }

    private void OnEnable()
    {
        Campfire.OnFireAlertChanged += HandleCampfireAlert;
    }

    private void OnDisable()
    {
        Campfire.OnFireAlertChanged -= HandleCampfireAlert;
    }

    private void SetupSources()
    {
        sfxPool = new AudioSource[4];
        for (int i = 0; i < sfxPool.Length; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            sfxPool[i] = s;
        }
        sfxSource = sfxPool[0];

        GameObject w3d = new GameObject("Wildlife_3D_Voice");
        w3d.transform.SetParent(transform, false);
        wildlife3DSource = w3d.AddComponent<AudioSource>();
        wildlife3DSource.playOnAwake = false;
        wildlife3DSource.spatialBlend = 1.0f;
        wildlife3DSource.rolloffMode = AudioRolloffMode.Logarithmic;
        wildlife3DSource.minDistance = 4.0f;
        wildlife3DSource.maxDistance = 26.0f;

        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.playOnAwake = false;
        ambientSource.loop = true;
        ambientSource.spatialBlend = 0f;
        ambientSource.volume = ambientVolume;

        birdsAmbienceSource = gameObject.AddComponent<AudioSource>();
        birdsAmbienceSource.playOnAwake = false;
        birdsAmbienceSource.loop = true;
        birdsAmbienceSource.spatialBlend = 0f;
        birdsAmbienceSource.volume = 0f;

        fireLoopSource = gameObject.AddComponent<AudioSource>();
        fireLoopSource.playOnAwake = false;
        fireLoopSource.loop = true;
        fireLoopSource.spatialBlend = 0f;
        fireLoopSource.volume = 0f;
    }

    private static AudioClip LoadClip(string fileBase)
    {
        return Resources.Load<AudioClip>("Audio/" + fileBase);
    }

    private static AudioClip[] LoadClipSet(params string[] names)
    {
        var list = new System.Collections.Generic.List<AudioClip>();
        for (int i = 0; i < names.Length; i++)
        {
            AudioClip c = LoadClip(names[i]);
            if (c != null) list.Add(c);
        }
        return list.ToArray();
    }

    private void LoadRealAudioBank()
    {
        stepGrassClips = LoadClipSet("step_grass_0", "step_grass_1", "step_grass_2");
        stepSandClips = LoadClipSet("step_sand_0", "step_sand_1");
        stepSnowClips = LoadClipSet("step_snow_0", "step_snow_1");
        stepWoodClips = LoadClipSet("step_wood_0", "step_wood_1");
        stepWaterClips = LoadClipSet("step_water_0");
        stepStoneClips = LoadClipSet("step_stone_0", "step_stone_1");
        universalWalkClip = LoadClip("step_walk") ?? LoadClip("walk");

        woodChopClips = LoadClipSet("chop_wood_0", "chop_wood_1", "chop_wood_2");
        rockMineClips = LoadClipSet("mine_rock_0", "mine_rock_1", "mine_rock_2");
        slashClips = LoadClipSet("slash_0", "slash_1");
        fleshHitClips = LoadClipSet("flesh_hit_0", "flesh_hit_1");
        buildThudClips = LoadClipSet("build_thud_0", "build_thud_1");

        eatClips = LoadClipSet("eat_crunch", "eat_bite_0", "eat_bite_1");
        drinkClips = LoadClipSet("drink_gulp", "drink_bottle");
        monsterRoarClips = LoadClipSet("monster_roar_0", "monster_roar_1");

        bowClip = LoadClip("bow_twang");
        emberWarnClip = LoadClip("ember_warn");
        fireLoopClip = LoadClip("fire_crackle_loop");
        igniteFireClip = LoadClip("ignite_fire");

        bookOpenClip = LoadClip("book_open");
        bookFlipClip = LoadClip("book_flip");
        bookCloseClip = LoadClip("book_close");
        packOpenClip = LoadClip("pack_open");
        packCloseClip = LoadClip("pack_close");

        uiClickClip = LoadClip("ui_click");
        uiHoverClip = LoadClip("ui_hover");
        waterSplashClip = LoadClip("water_splash");

        windForestClip = LoadClip("wind_forest");
        windDesertClip = LoadClip("wind_desert");
        windArcticClip = LoadClip("wind_arctic");
        caveHumClip = LoadClip("cave_hum");
        forestBirdAmbienceClip = LoadClip("bird_garden");

        callChicken = LoadClip("chicken_cluck");
        callCow = LoadClip("call_cow");
        callSheep = LoadClip("sheep_baa");
        callPig = LoadClip("call_pig");
        callWolf = LoadClip("wolf_howl");
        callBird = LoadClip("bird_chirp");
        callSeagull = LoadClip("call_seagull");
        callOwl = LoadClip("call_owl");

        horseGallopClip = LoadClip("horse_gallop");
        horseNeighClip = LoadClip("horse_neigh");
        jumpClip = LoadClip("player_jump");
        landClip = LoadClip("player_land");
        pickupClip = LoadClip("item_pickup");
        swingWhooshClip = LoadClip("swing_whoosh");
        treeFallClip = LoadClip("tree_fall");
        rockScrapeClip = LoadClip("rock_shatter");
        woodCreakClip = LoadClip("wood_creak");
        trapSnapClip = LoadClip("trap_snap");
        playerHurtClip = LoadClip("player_hurt");
        bridgeCompleteClip = LoadClip("bridge_complete");
        swimStrokeClip = LoadClip("swim_stroke");
        oceanWavesClip = LoadClip("ocean_waves_loop");

        // Graceful fallback only if Resources/Audio is stripped in test harnesses
        if (stepGrassClips.Length == 0) stepGrassClips = new[] { MakeNoiseBurst("Step_Grass", 0.10f, 180f, 0.35f, 0.75f) };
        if (woodChopClips.Length == 0) woodChopClips = new[] { MakeToneDrop("Impact_WoodChop", 0.14f, 165f, 70f, 0.90f, 0.35f) };
        if (rockMineClips.Length == 0) rockMineClips = new[] { MakeNoiseBurst("Impact_RockMine", 0.18f, 450f, 0.45f, 0.5f) };
        if (fireLoopClip == null) fireLoopClip = MakeNoiseBurst("Fire_Fallback", 1.0f, 0f, 0f, 0.35f);
    }

    private void Update()
    {
        PlayerStats ps = PlayerStats.LocalPlayer;
        if (ps == null)
        {
            UpdateMainMenuAmbience();
            return;
        }

        Vector3 pos = ps.transform.position;
        UpdateFootsteps(ps, pos);
        UpdateFireCrackle(pos);
        UpdateBiomeWindAndAmbience(pos);
        UpdateAmbientWildlifeCalls(pos);
    }

    private void UpdateMainMenuAmbience()
    {
        AudioClip menuSurf = oceanWavesClip != null ? oceanWavesClip : windForestClip;
        if (ambientSource != null && menuSurf != null)
        {
            if (ambientSource.clip != menuSurf)
            {
                ambientSource.clip = menuSurf;
                ambientSource.Play();
            }
            else if (!ambientSource.isPlaying)
            {
                ambientSource.Play();
            }
            ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, Mathf.Max(0.10f, ambientVolume), Time.deltaTime * 0.4f);
        }

        if (fireLoopSource != null && fireLoopClip != null)
        {
            if (!fireLoopSource.isPlaying)
            {
                fireLoopSource.clip = fireLoopClip;
                fireLoopSource.Play();
            }
            fireLoopSource.volume = Mathf.MoveTowards(fireLoopSource.volume, Mathf.Max(0.08f, fireVolume * 0.45f), Time.deltaTime * 0.4f);
        }
    }

    private void UpdateFootsteps(PlayerStats ps, Vector3 pos)
    {
        if (ps.lifeState == PlayerLifeState.Dead)
        {
            stepDistanceAccum = 0f;
            lastStepPos = pos;
            return;
        }

        if (!stepPosInitialized)
        {
            lastStepPos = pos;
            stepPosInitialized = true;
            return;
        }

        Vector3 delta = pos - lastStepPos;
        delta.y = 0f;
        float moved = delta.magnitude;
        lastStepPos = pos;

        if (moved > 8f) return;

        stepDistanceAccum += moved;
        bool swimming = WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming;
        float strideLength = swimming ? 2.25f : (PlayerMovement.ActiveMount != null ? 1.55f : 2.05f);
        if (stepDistanceAccum >= strideLength)
        {
            stepDistanceAccum = 0f;
            if (swimming)
            {
                PlaySwimStrokeSound();
            }
            else
            {
                SurfaceAudioType surface = DetectSurfaceAt(pos);
                PlayFootstep(surface, PlayerMovement.ActiveMount != null);
            }
        }
    }

    private static SurfaceAudioType DetectSurfaceAt(Vector3 pos)
    {
        if (WaterHazard.Instance != null && (WaterHazard.Instance.IsInShallowWater || WaterHazard.Instance.IsSwimming))
        {
            return SurfaceAudioType.Water;
        }

        if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null)
            {
                string n = hit.collider.name.ToLowerInvariant();
                if (n.Contains("bridge") || n.Contains("deck") || n.Contains("plank") || n.Contains("ship") || n.Contains("wood"))
                    return SurfaceAudioType.WoodBridge;
                if (n.Contains("cave") || n.Contains("vault"))
                    return SurfaceAudioType.Stone;
                if (hit.point.y >= 16f && hit.normal.y < 0.86f)
                    return SurfaceAudioType.Stone;
            }
        }

        IslandBiome biome = BiomeAtmosphereAndSurvival.DetermineBiome(pos);
        return biome switch
        {
            IslandBiome.Arctic => SurfaceAudioType.Snow,
            IslandBiome.Desert => SurfaceAudioType.Sand,
            IslandBiome.Volcanic => SurfaceAudioType.Stone,
            IslandBiome.Ocean => SurfaceAudioType.Water,
            _ => SurfaceAudioType.Grass
        };
    }

    private void UpdateFireCrackle(Vector3 playerPos)
    {
        if (fireLoopSource == null) return;
        Campfire nearest = Campfire.FindNearestLitCampfire(playerPos, 28f);
        if (nearest != null)
        {
            float dist = Vector3.Distance(playerPos, nearest.transform.position);
            float atten = Mathf.Clamp01(1f - (dist / 28f));
            fireLoopSource.volume = fireVolume * Mathf.Pow(atten, 1.35f);
            AudioClip desired = customFireLoop != null ? customFireLoop : fireLoopClip;
            if (!fireLoopSource.isPlaying && desired != null)
            {
                fireLoopSource.clip = desired;
                fireLoopSource.Play();
            }
        }
        else
        {
            fireLoopSource.volume = Mathf.MoveTowards(fireLoopSource.volume, 0f, Time.deltaTime * 0.8f);
        }
    }

    private void UpdateBiomeWindAndAmbience(Vector3 pos)
    {
        if (ambientSource == null) return;

        bool insideCave = false;
        if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null)
            {
                string n = hit.collider.name.ToLowerInvariant();
                insideCave = n.Contains("cave") || n.Contains("vault");
            }
        }

        IslandBiome biome = BiomeAtmosphereAndSurvival.DetermineBiome(pos);
        if (biome != lastWindBiome || insideCave != lastInCaveWind)
        {
            lastWindBiome = biome;
            lastInCaveWind = insideCave;

            AudioClip targetClip = insideCave
                ? caveHumClip
                : biome switch
                {
                    IslandBiome.Arctic => windArcticClip,
                    IslandBiome.Desert => windDesertClip,
                    IslandBiome.Volcanic => windDesertClip,
                    _ => windForestClip
                };

            if (targetClip != null && ambientSource.clip != targetClip)
            {
                ambientSource.clip = targetClip;
                ambientSource.Play();
            }
        }
        ambientSource.volume = ambientVolume;

        // Soft Forest daylight birdsong backdrop
        if (birdsAmbienceSource != null && forestBirdAmbienceClip != null)
        {
            bool playForestBirds = !insideCave && biome == IslandBiome.Forest
                && (DayNightCycle.Instance == null || DayNightCycle.Instance.isDaytime);
            if (playForestBirds)
            {
                if (!birdsAmbienceSource.isPlaying)
                {
                    birdsAmbienceSource.clip = forestBirdAmbienceClip;
                    birdsAmbienceSource.Play();
                }
                birdsAmbienceSource.volume = Mathf.MoveTowards(birdsAmbienceSource.volume, ambientVolume * 0.42f, Time.deltaTime * 0.25f);
            }
            else
            {
                birdsAmbienceSource.volume = Mathf.MoveTowards(birdsAmbienceSource.volume, 0f, Time.deltaTime * 0.4f);
            }
        }
    }

    private void UpdateAmbientWildlifeCalls(Vector3 pos)
    {
        if (Time.time < nextWildlifeCallTime) return;
        nextWildlifeCallTime = Time.time + Random.Range(4.5f, 8.5f);

        const float HearDist = 26f;
        var candidates = new System.Collections.Generic.List<(WildlifeCallKind kind, Vector3 worldPos)>();

        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            var a = FarmAnimalAI.AllLivestock[i];
            if (a == null || a.isDead || Vector3.Distance(pos, a.transform.position) > HearDist) continue;
            WildlifeCallKind? k = a.species switch
            {
                FarmAnimalSpecies.Cow => WildlifeCallKind.CowMoo,
                FarmAnimalSpecies.Sheep => WildlifeCallKind.SheepBaa,
                FarmAnimalSpecies.Pig => WildlifeCallKind.PigOink,
                FarmAnimalSpecies.Boar => WildlifeCallKind.PigOink,
                _ => null
            };
            if (k.HasValue) candidates.Add((k.Value, a.transform.position));
        }

        for (int i = 0; i < ChickenAI.AllChickens.Count; i++)
        {
            var c = ChickenAI.AllChickens[i];
            if (c != null && !c.isDead && Vector3.Distance(pos, c.transform.position) <= HearDist)
                candidates.Add((WildlifeCallKind.ChickenCluck, c.transform.position));
        }

        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            var p = WildPredatorAI.AllPredators[i];
            if (p != null && !p.isDead && Vector3.Distance(pos, p.transform.position) <= HearDist)
                candidates.Add((WildlifeCallKind.WolfHowl, p.transform.position));
        }

        for (int i = 0; i < BiomeBirdAI.AllBirds.Count; i++)
        {
            var b = BiomeBirdAI.AllBirds[i];
            if (b == null || b.isDead || Vector3.Distance(pos, b.transform.position) > HearDist) continue;
            WildlifeCallKind k = b.species == BiomeBirdSpecies.Seagull
                ? WildlifeCallKind.SeagullCry
                : (b.species == BiomeBirdSpecies.SnowOwl ? WildlifeCallKind.OwlHoot : WildlifeCallKind.BirdChirp);
            candidates.Add((k, b.transform.position));
        }

        if (candidates.Count == 0) return;
        var chosen = candidates[Random.Range(0, candidates.Count)];
        PlayWildlifeCallAt(chosen.kind, chosen.worldPos);
    }

    private void HandleCampfireAlert(FireAlertState state)
    {
        if (state == FireAlertState.Critical10 || state == FireAlertState.Embers || state == FireAlertState.Extinguished)
        {
            if (sfxSource != null && emberWarnClip != null)
            {
                sfxSource.PlayOneShot(emberWarnClip, sfxVolume * 0.72f);
            }
        }
    }

    private static AudioClip PickRandom(AudioClip[] pool)
    {
        if (pool == null || pool.Length == 0) return null;
        return pool[Random.Range(0, pool.Length)];
    }

    private static void PlayPooled(AudioClip clip, float volumeScale, float pitchMin = 1f, float pitchMax = 1f)
    {
        if (Instance == null || clip == null) return;
        AudioSource src = null;
        if (Instance.sfxPool != null && Instance.sfxPool.Length > 0)
        {
            src = Instance.sfxPool[Instance.sfxPoolIndex % Instance.sfxPool.Length];
            Instance.sfxPoolIndex++;
        }
        else
        {
            src = Instance.sfxSource;
        }
        if (src == null) return;
        src.pitch = (pitchMin == pitchMax) ? pitchMin : Random.Range(pitchMin, pitchMax);
        src.PlayOneShot(clip, Instance.sfxVolume * volumeScale);
    }

    public static void PlayFootstep(SurfaceAudioType surface, bool mountedHoof = false)
    {
        if (Instance == null) return;
        if (mountedHoof && Instance.horseGallopClip != null)
        {
            PlayPooled(Instance.horseGallopClip, 0.72f, 0.92f, 1.08f);
            return;
        }
        if (!mountedHoof && Instance.universalWalkClip != null)
        {
            PlayPooled(Instance.universalWalkClip, 0.48f, 0.94f, 1.06f);
            return;
        }
        AudioClip clip = surface switch
        {
            SurfaceAudioType.Sand => PickRandom(Instance.stepSandClips),
            SurfaceAudioType.Snow => PickRandom(Instance.stepSnowClips),
            SurfaceAudioType.WoodBridge => PickRandom(Instance.stepWoodClips),
            SurfaceAudioType.Water => PickRandom(Instance.stepWaterClips),
            SurfaceAudioType.Stone => PickRandom(Instance.stepStoneClips),
            _ => PickRandom(Instance.stepGrassClips)
        };
        PlayPooled(clip, mountedHoof ? 0.72f : 0.36f, mountedHoof ? 0.76f : 0.92f, mountedHoof ? 0.88f : 1.08f);
    }

    public static void PlayToolImpact(ToolImpactKind kind)
    {
        if (Instance == null) return;
        AudioClip clip = kind switch
        {
            ToolImpactKind.WoodChop => Instance.customWoodChop != null ? Instance.customWoodChop : PickRandom(Instance.woodChopClips),
            ToolImpactKind.RockMine => Instance.customRockMine != null ? Instance.customRockMine : PickRandom(Instance.rockMineClips),
            ToolImpactKind.BowTwang => Instance.bowClip,
            ToolImpactKind.FleshHit => PickRandom(Instance.fleshHitClips),
            ToolImpactKind.BuildThud => PickRandom(Instance.buildThudClips),
            _ => PickRandom(Instance.slashClips)
        };
        PlayPooled(clip, 0.92f, 0.92f, 1.08f);
    }

    public static void PlayEatSound()
    {
        if (Instance == null) return;
        AudioClip clip = Instance.eatClips != null && Instance.eatClips.Length > 0 ? PickRandom(Instance.eatClips) : null;
        PlayPooled(clip, 0.92f, 0.95f, 1.06f);
    }

    public static void PlayDrinkSound()
    {
        if (Instance == null) return;
        AudioClip clip = Instance.drinkClips != null && Instance.drinkClips.Length > 0 ? PickRandom(Instance.drinkClips) : null;
        PlayPooled(clip, 0.92f, 0.95f, 1.05f);
    }

    public static void PlayBookSound(BookAudioKind kind)
    {
        if (Instance == null) return;
        AudioClip clip = kind switch
        {
            BookAudioKind.Open => Instance.bookOpenClip,
            BookAudioKind.Flip => Instance.bookFlipClip,
            _ => Instance.bookCloseClip
        };
        PlayPooled(clip, 0.85f);
    }

    public static void PlayBackpackSound(bool open)
    {
        if (Instance == null) return;
        AudioClip clip = open ? Instance.packOpenClip : Instance.packCloseClip;
        PlayPooled(clip, 0.85f);
    }

    public static void PlayIgniteSound()
    {
        if (Instance == null) return;
        PlayPooled(Instance.igniteFireClip, 0.90f);
    }

    public static void PlayIgniteFireSound() => PlayIgniteSound();

    public static void PlayWaterSplash()
    {
        if (Instance == null) return;
        PlayPooled(Instance.waterSplashClip, 0.80f);
    }

    public static void PlayMonsterRoar()
    {
        if (Instance == null) return;
        PlayPooled(PickRandom(Instance.monsterRoarClips), 0.78f, 0.92f, 1.06f);
    }

    public static void PlayUIClick()
    {
        if (Instance == null) return;
        PlayPooled(Instance.uiClickClip, 0.75f);
    }

    public static void PlayJumpSound() => PlayPooled(Instance?.jumpClip, 0.72f, 0.95f, 1.06f);
    public static void PlayLandSound() => PlayPooled(Instance?.landClip, 0.82f, 0.92f, 1.06f);
    public static void PlayPickupSound() => PlayPooled(Instance?.pickupClip, 0.78f, 0.96f, 1.08f);
    public static void PlaySwingWhooshSound() => PlayPooled(Instance?.swingWhooshClip, 0.65f, 0.92f, 1.08f);
    public static void PlayTreeFallSound() => PlayPooled(Instance?.treeFallClip, 0.90f, 0.94f, 1.04f);
    public static void PlayRockScrapeSound() => PlayPooled(Instance?.rockScrapeClip, 0.85f, 0.92f, 1.06f);
    public static void PlayWoodCreakSound() => PlayPooled(Instance?.woodCreakClip, 0.82f, 0.95f, 1.05f);
    public static void PlayTrapSnapSound() => PlayPooled(Instance?.trapSnapClip, 0.85f, 0.96f, 1.05f);
    public static void PlayPlayerHurtSound() => PlayPooled(Instance?.playerHurtClip, 0.88f, 0.94f, 1.04f);
    public static void PlayBridgeCompleteSound() => PlayPooled(Instance?.bridgeCompleteClip, 0.90f);
    public static void PlayMountNeighSound() => PlayPooled(Instance?.horseNeighClip, 0.82f, 0.95f, 1.05f);
    public static void PlaySwimStrokeSound() => PlayPooled(Instance?.swimStrokeClip ?? Instance?.stepWaterClips?[0], 0.70f, 0.92f, 1.08f);

    public static void PlayWildlifeCall(WildlifeCallKind kind)
    {
        Vector3 p = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform.position : Vector3.zero;
        PlayWildlifeCallAt(kind, p);
    }

    public static void PlayWildlifeCallAt(WildlifeCallKind kind, Vector3 worldPos)
    {
        if (Instance == null) return;
        AudioSource src = Instance.wildlife3DSource != null ? Instance.wildlife3DSource : Instance.sfxSource;
        if (src == null) return;
        AudioClip clip = kind switch
        {
            WildlifeCallKind.ChickenCluck => Instance.callChicken,
            WildlifeCallKind.CowMoo => Instance.callCow,
            WildlifeCallKind.SheepBaa => Instance.callSheep,
            WildlifeCallKind.PigOink => Instance.callPig,
            WildlifeCallKind.WolfHowl => Instance.callWolf,
            WildlifeCallKind.SeagullCry => Instance.callSeagull,
            WildlifeCallKind.OwlHoot => Instance.callOwl,
            _ => Instance.callBird
        };
        if (clip == null) return;
        src.transform.position = worldPos;
        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(clip, Instance.ambientVolume * 0.85f);
        src.pitch = 1f;
    }

    private static AudioClip MakeNoiseBurst(string name, float dur, float toneHz, float toneMix, float noiseMix)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Exp(-6f * (i / (float)len));
            float n = (Random.value * 2f - 1f) * noiseMix;
            float s = toneHz > 0f ? Mathf.Sin(2f * Mathf.PI * toneHz * t) * toneMix : 0f;
            data[i] = Mathf.Clamp((n + s) * env * 0.55f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeToneDrop(string name, float dur, float startHz, float endHz, float gain, float grit)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float p = i / (float)len;
            float hz = Mathf.Lerp(startHz, endHz, p);
            phase += 2f * Mathf.PI * hz / sr;
            float env = Mathf.Sin(Mathf.Min(1f, p * 6f) * Mathf.PI * 0.5f) * Mathf.Exp(-3.5f * p);
            float sample = Mathf.Sin(phase) + (Random.value * 2f - 1f) * grit;
            data[i] = Mathf.Clamp(sample * env * gain, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }
}
