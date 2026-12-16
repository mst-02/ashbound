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
    OwlHoot,
    BearRoar,
    LionRoar,
    GoatBleat,
    LizardHiss
}

public enum BookAudioKind
{
    Open,
    Flip,
    Close
}

/// <summary>
/// Unified Acoustic & Movement-Synced Audio Engine for Ashbound (v1.8.0):
/// - Footsteps & mounted hoofbeats are 100% phase-locked to physical PlayerMovement/MountAI stride cycles.
/// - Immediately halts ALL movement audio when ANY modal UI opens (Backpack, Book, Map, Pause, Sleep, etc.).
/// - Real-time raycast low-pass wall/rock occlusion + dynamic Cave Acoustic Reverb for horror immersion.
/// - Warm multi-band DSP fallbacks for any missing sound slots + drop-in Assets/Resources/Audio/ support.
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

    private AudioSource footstepSource;
    private AudioReverbFilter footstepReverb;
    private AudioSource mountHoofSource;

    private AudioSource wildlife3DSource;
    private AudioLowPassFilter wildlifeLowPass;
    private AudioReverbFilter wildlifeReverb;

    private AudioSource[] spatial3DPool;
    private AudioLowPassFilter[] spatialLowPasses;
    private int spatialPoolIndex = 0;

    private AudioSource ambientSource;
    private AudioSource birdsAmbienceSource;
    private AudioSource fireLoopSource;

    // Multi-variation real CC0 SFX banks
    private AudioClip[] stepGrassClips, stepSandClips, stepSnowClips, stepWoodClips, stepWaterClips, stepStoneClips;
    private AudioClip[] woodChopClips, rockMineClips, slashClips, fleshHitClips, buildThudClips;
    private AudioClip[] eatClips, drinkClips, monsterRoarClips;
    private AudioClip bowClip, emberWarnClip, fireLoopClip, igniteFireClip;
    private AudioClip bookOpenClip, bookFlipClip, bookCloseClip, packOpenClip, packCloseClip;
    private AudioClip uiClickClip, uiHoverClip, waterSplashClip;
    private AudioClip windForestClip, windDesertClip, windArcticClip, caveHumClip, forestBirdAmbienceClip;
    private AudioClip callChicken, callCow, callSheep, callPig, callWolf, callBird, callSeagull, callOwl;
    private AudioClip callBear, callLion, callGoat, callLizard;
    private AudioClip[] horseWalkClips, horseGallopClips;
    private AudioClip horseNeighClip, jumpClip, landClip, pickupClip, swingWhooshClip;
    private AudioClip treeFallClip, rockScrapeClip, woodCreakClip, trapSnapClip, playerHurtClip;
    private AudioClip bridgeCompleteClip, swimStrokeClip, oceanWavesClip;
    private AudioClip fishCastClip, repairPingClip, discoveryChimeClip, nightStingClip;

    private int lastPlayerStrideIndex = int.MinValue;
    private int lastMountStrideIndex = int.MinValue;
    private float swimStepTimer = 0f;

    private float nextWildlifeCallTime = 4f;
    private IslandBiome lastWindBiome = (IslandBiome)(-1);
    private bool lastInCaveWind = false;
    private bool wasNightLastFrame = false;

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
            Instance.lastPlayerStrideIndex = int.MinValue;
            Instance.lastMountStrideIndex = int.MinValue;
            Instance.StopMovementAudioImmediateInternal();
        }
    }

    public static void StopAllMovementLoopsImmediate()
    {
        if (Instance != null) Instance.StopMovementAudioImmediateInternal();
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

        // Dedicated non-loop discrete stride AudioSource (can be halted instantaneously on modal open!)
        GameObject fsObj = new GameObject("Player_SyncedFootstep");
        fsObj.transform.SetParent(transform, false);
        footstepSource = fsObj.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = false;
        footstepSource.spatialBlend = 0f;
        footstepReverb = fsObj.AddComponent<AudioReverbFilter>();
        footstepReverb.reverbPreset = AudioReverbPreset.Off;

        GameObject mhObj = new GameObject("Mount_SyncedHoofstep");
        mhObj.transform.SetParent(transform, false);
        mountHoofSource = mhObj.AddComponent<AudioSource>();
        mountHoofSource.playOnAwake = false;
        mountHoofSource.loop = false;
        mountHoofSource.spatialBlend = 0.25f;

        GameObject w3d = new GameObject("Wildlife_3D_Voice");
        w3d.transform.SetParent(transform, false);
        wildlife3DSource = w3d.AddComponent<AudioSource>();
        wildlife3DSource.playOnAwake = false;
        wildlife3DSource.spatialBlend = 1.0f;
        wildlife3DSource.rolloffMode = AudioRolloffMode.Logarithmic;
        wildlife3DSource.minDistance = 4.0f;
        wildlife3DSource.maxDistance = 32.0f;
        wildlifeLowPass = w3d.AddComponent<AudioLowPassFilter>();
        wildlifeLowPass.cutoffFrequency = 22000f;
        wildlifeReverb = w3d.AddComponent<AudioReverbFilter>();
        wildlifeReverb.reverbPreset = AudioReverbPreset.Off;

        spatial3DPool = new AudioSource[4];
        spatialLowPasses = new AudioLowPassFilter[4];
        for (int i = 0; i < spatial3DPool.Length; i++)
        {
            GameObject sp = new GameObject($"SpatialSFX_3D_{i}");
            sp.transform.SetParent(transform, false);
            AudioSource src = sp.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 3.0f;
            src.maxDistance = 36.0f;
            spatial3DPool[i] = src;

            AudioLowPassFilter lpf = sp.AddComponent<AudioLowPassFilter>();
            lpf.cutoffFrequency = 22000f;
            spatialLowPasses[i] = lpf;
        }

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
        stepSandClips = new[] { MakeSandFootstep("Synth_Sand_0", 0.14f, 0.34f), MakeSandFootstep("Synth_Sand_1", 0.14f, 0.42f) };
        stepSnowClips = LoadClipSet("step_snow_0", "step_snow_1");
        stepWoodClips = LoadClipSet("step_wood_0", "step_wood_1");
        stepWaterClips = LoadClipSet("step_water_0");
        stepStoneClips = LoadClipSet("step_stone_0", "step_stone_1");

        woodChopClips = LoadClipSet("chop_wood_0", "chop_wood_1", "chop_wood_2");
        rockMineClips = LoadClipSet("mine_rock_0", "mine_rock_1", "mine_rock_2");
        slashClips = LoadClipSet("slash_0", "slash_1");
        fleshHitClips = LoadClipSet("flesh_hit_0", "flesh_hit_1");
        buildThudClips = LoadClipSet("build_thud_0", "build_thud_1");

        eatClips = LoadClipSet("eat_bite_0");
        drinkClips = LoadClipSet("drink_gulp", "drink_bottle");
        monsterRoarClips = LoadClipSet("monster_roar_0", "monster_roar_1");

        bowClip = LoadClip("bow_twang");
        emberWarnClip = LoadClip("ember_warn");
        fireLoopClip = LoadClip("fire_crackle_loop");
        igniteFireClip = LoadClip("ignite_fire");

        bookOpenClip = LoadClip("book_open");
        bookFlipClip = MakeParchmentPageFlip("Synth_ParchmentFlip");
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
        callWolf = LoadClip("wolf_growl") ?? MakeResonantGrowl("Synth_WolfGrowl", 0.36f, 118f, 64f);
        callBear = LoadClip("bear_roar") ?? MakeResonantGrowl("Synth_BearRoar", 0.55f, 82f, 44f);
        callLion = LoadClip("lion_roar") ?? MakeResonantGrowl("Synth_LionRoar", 0.52f, 108f, 52f);
        callGoat = LoadClip("goat_bleat") ?? MakeToneDrop("Synth_GoatBleat", 0.28f, 290f, 240f, 0.45f, 0.18f);
        callLizard = LoadClip("lizard_hiss") ?? MakeFilteredHiss("Synth_LizardHiss", 0.32f, 0.38f);
        callBird = LoadClip("bird_chirp");
        callSeagull = LoadClip("call_seagull");
        callOwl = LoadClip("call_owl");

        // Multi-variation acoustic hoofbeat banks (replaces sliced raw MP3 fragments that clipped/chattered)
        horseWalkClips = new[]
        {
            MakeEquineHoofbeat("Synth_HorseWalk_0", isGallop: false, seedFreq: 112f),
            MakeEquineHoofbeat("Synth_HorseWalk_1", isGallop: false, seedFreq: 124f),
            MakeEquineHoofbeat("Synth_HorseWalk_2", isGallop: false, seedFreq: 104f),
            MakeEquineHoofbeat("Synth_HorseWalk_3", isGallop: false, seedFreq: 118f)
        };
        horseGallopClips = new[]
        {
            MakeEquineHoofbeat("Synth_HorseGallop_0", isGallop: true, seedFreq: 126f),
            MakeEquineHoofbeat("Synth_HorseGallop_1", isGallop: true, seedFreq: 138f),
            MakeEquineHoofbeat("Synth_HorseGallop_2", isGallop: true, seedFreq: 118f),
            MakeEquineHoofbeat("Synth_HorseGallop_3", isGallop: true, seedFreq: 132f)
        };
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

        // Warm acoustic DSP banks for previously silent/missing sound events
        fishCastClip = LoadClip("fishing_cast") ?? MakeFilteredHiss("Synth_FishCast", 0.22f, 0.30f);
        repairPingClip = LoadClip("hammer_repair") ?? MakeAnvilChime("Synth_RepairPing", 0.26f, 920f, 1380f);
        discoveryChimeClip = LoadClip("discovery_unlock") ?? MakeAnvilChime("Synth_Discovery", 0.42f, 587f, 880f);
        nightStingClip = LoadClip("night_transform") ?? MakeResonantGrowl("Synth_NightTransform", 0.95f, 65f, 38f);

        // Graceful surface step fallbacks if stripped
        if (stepGrassClips.Length == 0) stepGrassClips = new[] { MakeNoiseBurst("Step_Grass", 0.09f, 160f, 0.28f, 0.60f) };
        if (stepStoneClips.Length == 0) stepStoneClips = new[] { MakeNoiseBurst("Step_Stone", 0.08f, 240f, 0.40f, 0.55f) };
        if (woodChopClips.Length == 0) woodChopClips = new[] { MakeToneDrop("Impact_WoodChop", 0.14f, 165f, 70f, 0.85f, 0.30f) };
        if (rockMineClips.Length == 0) rockMineClips = new[] { MakeNoiseBurst("Impact_RockMine", 0.16f, 450f, 0.40f, 0.45f) };
        if (fireLoopClip == null) fireLoopClip = MakeNoiseBurst("Fire_Fallback", 1.0f, 0f, 0f, 0.35f);
    }

    private void Update()
    {
        PlayerStats ps = PlayerStats.LocalPlayer;
        if (ps == null)
        {
            StopMovementAudioImmediateInternal();
            UpdateMainMenuAmbience();
            return;
        }

        Vector3 pos = ps.transform.position;
        UpdateFootsteps(ps, pos);
        UpdateFireCrackle(pos);
        UpdateBiomeWindAndAmbience(pos);
        UpdateAmbientWildlifeCalls(pos);
        UpdateNightTransitionCue();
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
            ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, Mathf.Max(0.10f, ambientVolume), Time.unscaledDeltaTime * 0.4f);
        }

        if (fireLoopSource != null && fireLoopClip != null)
        {
            if (!fireLoopSource.isPlaying)
            {
                fireLoopSource.clip = fireLoopClip;
                fireLoopSource.Play();
            }
            fireLoopSource.volume = Mathf.MoveTowards(fireLoopSource.volume, Mathf.Max(0.08f, fireVolume * 0.45f), Time.unscaledDeltaTime * 0.4f);
        }
    }

    private void UpdateFootsteps(PlayerStats ps, Vector3 pos)
    {
        // Strict guard: immediately halt all stride / hoof sounds when Dead OR ANY modal UI is open (Backpack, Book, Map, Pause, Sleep)
        if (ps.lifeState == PlayerLifeState.Dead || PlayerMovement.IsGameplayInputBlocked)
        {
            StopMovementAudioImmediateInternal();
            return;
        }

        bool swimming = WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming;
        MountAI mount = PlayerMovement.ActiveMount;
        PlayerMovement pm = ps.GetComponent<PlayerMovement>();

        // 1. Mounted Horse / Camel: single crisp hoofbeat locked to MountStrideIndex
        if (mount != null)
        {
            if (footstepSource != null && footstepSource.isPlaying) footstepSource.Stop();
            float mSpd = mount.CurrentMountSpeed;
            if (mSpd > 0.25f)
            {
                int idx = mount.MountStrideIndex;
                if (idx != lastMountStrideIndex)
                {
                    lastMountStrideIndex = idx;
                    AudioClip clip = mount.IsGalloping
                        ? PickRandom(horseGallopClips)
                        : PickRandom(horseWalkClips);
                    float vol = Mathf.Clamp(mSpd / 7.5f, 0.36f, 0.64f);
                    PlayHoofStep(clip, vol, mount.IsGalloping ? 1.02f : 0.96f);
                }
            }
            else
            {
                lastMountStrideIndex = int.MinValue;
            }
            lastPlayerStrideIndex = pm != null ? pm.StrideIndex : int.MinValue;
            return;
        }

        lastMountStrideIndex = int.MinValue;

        if (pm == null) return;

        // 2. Swimming: gentle timed strokes proportional to water movement speed
        if (swimming)
        {
            if (pm.HorizontalSpeed > 0.35f)
            {
                swimStepTimer += Time.deltaTime * (pm.IsSprinting ? 1.45f : 1.0f);
                if (swimStepTimer >= 0.72f)
                {
                    swimStepTimer = 0f;
                    PlaySwimStrokeSound();
                }
            }
            else
            {
                swimStepTimer = 0f;
            }
            lastPlayerStrideIndex = pm.StrideIndex;
            return;
        }

        swimStepTimer = 0f;

        // 3. On-foot surface-accurate footsteps 100% locked to PlayerMovement StrideIndex (= leg animation + camera bob!)
        if (pm.IsGrounded && pm.HorizontalSpeed > 0.35f)
        {
            int curStride = pm.StrideIndex;
            if (curStride != lastPlayerStrideIndex)
            {
                lastPlayerStrideIndex = curStride;
                SurfaceAudioType surface = DetectSurfaceAt(pos);
                PlaySyncedSurfaceFootstep(surface, pm.IsSprinting, pm.IsCrouching, pos);
            }
        }
        else
        {
            lastPlayerStrideIndex = pm.StrideIndex;
        }
    }

    private void StopMovementAudioImmediateInternal()
    {
        if (footstepSource != null && footstepSource.isPlaying) footstepSource.Stop();
        if (mountHoofSource != null && mountHoofSource.isPlaying) mountHoofSource.Stop();
        swimStepTimer = 0f;
    }

    private void PlaySyncedSurfaceFootstep(SurfaceAudioType surface, bool sprinting, bool crouching, Vector3 pos)
    {
        if (footstepSource == null) return;
        AudioClip clip = GetSurfaceStepClip(surface);
        if (clip == null) return;

        bool insideCave = SeamlessCaveSystem.IsInsideSubterraneanCave(pos);
        if (footstepReverb != null)
        {
            footstepReverb.reverbPreset = insideCave ? AudioReverbPreset.Cave : AudioReverbPreset.Off;
        }

        float volScale = crouching ? 0.38f : (sprinting ? 0.86f : 0.62f);
        if (surface == SurfaceAudioType.Grass) volScale *= 0.88f;
        float pitchBase = crouching ? 0.86f : (sprinting ? 1.08f : 0.98f);

        footstepSource.pitch = pitchBase + Random.Range(-0.05f, 0.05f);
        footstepSource.PlayOneShot(clip, sfxVolume * volScale);
    }

    private void PlayHoofStep(AudioClip clip, float volScale, float basePitch)
    {
        if (mountHoofSource == null || clip == null) return;
        mountHoofSource.pitch = basePitch + Random.Range(-0.04f, 0.05f);
        mountHoofSource.PlayOneShot(clip, sfxVolume * volScale);
    }

    private AudioClip GetSurfaceStepClip(SurfaceAudioType surface)
    {
        return surface switch
        {
            SurfaceAudioType.Sand => PickRandom(stepSandClips),
            SurfaceAudioType.Snow => PickRandom(stepSnowClips),
            SurfaceAudioType.WoodBridge => PickRandom(stepWoodClips),
            SurfaceAudioType.Water => PickRandom(stepWaterClips),
            SurfaceAudioType.Stone => PickRandom(stepStoneClips),
            _ => PickRandom(stepGrassClips)
        };
    }

    private static AudioClip ExtractSingleTransient(AudioClip src, float maxDurationSec)
    {
        if (src == null) return null;
        try
        {
            src.LoadAudioData();
            if (src.length <= maxDurationSec + 0.04f) return src;
            int ch = src.channels;
            int freq = src.frequency;
            int count = Mathf.Min(src.samples, Mathf.RoundToInt(maxDurationSec * freq));
            if (count <= 512 || ch <= 0) return src;

            float[] data = new float[count * ch];
            if (!src.GetData(data, 0)) return src;

            // Smooth fade-out on tail so discrete step cuts cleanly without any click
            int fadeOut = Mathf.Clamp(Mathf.RoundToInt(0.045f * freq), 64, count / 3);
            for (int i = 0; i < fadeOut; i++)
            {
                float gain = 1f - (i / (float)fadeOut);
                int idx = (count - fadeOut + i) * ch;
                for (int c = 0; c < ch; c++) data[idx + c] *= gain;
            }

            AudioClip clipped = AudioClip.Create($"{src.name}_Step", count, ch, freq, false);
            clipped.SetData(data, 0);
            return clipped;
        }
        catch
        {
            return src;
        }
    }

    private static SurfaceAudioType DetectSurfaceAt(Vector3 pos)
    {
        if (WaterHazard.Instance != null && (WaterHazard.Instance.IsInShallowWater || WaterHazard.Instance.IsSwimming))
        {
            return SurfaceAudioType.Water;
        }
        if (SeamlessCaveSystem.IsInsideSubterraneanCave(pos))
        {
            return SurfaceAudioType.Stone;
        }

        if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null)
            {
                string n = hit.collider.name.ToLowerInvariant();
                if (n.Contains("bridge") || n.Contains("deck") || n.Contains("plank") || n.Contains("ship") || n.Contains("wood"))
                    return SurfaceAudioType.WoodBridge;
                if (n.Contains("sand") || n.Contains("beach") || n.Contains("shore"))
                    return SurfaceAudioType.Sand;
                if (n.Contains("cave") || n.Contains("vault"))
                    return SurfaceAudioType.Stone;
                if (hit.point.y >= 16f && hit.normal.y < 0.86f)
                    return SurfaceAudioType.Stone;

                IslandBiome hitBiome = BiomeAtmosphereAndSurvival.DetermineBiome(pos);
                if ((hitBiome == IslandBiome.Forest || hitBiome == IslandBiome.Desert) &&
                    hit.point.y > -0.15f && hit.point.y < 2.25f &&
                    !n.Contains("grass") && !n.Contains("stone") && !n.Contains("rock"))
                {
                    return SurfaceAudioType.Sand;
                }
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
            bool occluded = IsPathOccludedFromListener(nearest.transform.position + Vector3.up * 0.5f);
            float occMult = occluded ? 0.52f : 1.0f;
            fireLoopSource.volume = fireVolume * Mathf.Pow(atten, 1.35f) * occMult;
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

        bool insideCave = SeamlessCaveSystem.IsInsideSubterraneanCave(pos);
        if (!insideCave && Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 3.0f, ~0, QueryTriggerInteraction.Ignore))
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
        ambientSource.volume = insideCave ? ambientVolume * 1.25f : ambientVolume;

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

    private void UpdateNightTransitionCue()
    {
        if (DayNightCycle.Instance == null) return;
        bool isNightNow = !DayNightCycle.Instance.isDaytime;
        if (isNightNow && !wasNightLastFrame && nightStingClip != null)
        {
            PlayPooled(nightStingClip, 0.48f, 0.96f, 1.04f);
        }
        wasNightLastFrame = isNightNow;
    }

    private void UpdateAmbientWildlifeCalls(Vector3 pos)
    {
        if (Time.time < nextWildlifeCallTime) return;
        nextWildlifeCallTime = Time.time + Random.Range(4.5f, 8.5f);

        const float HearDist = 28f;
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

        for (int i = 0; i < BiomeBirdAI.AllBirds.Count; i++)
        {
            var b = BiomeBirdAI.AllBirds[i];
            if (b == null || b.isDead || Vector3.Distance(pos, b.transform.position) > HearDist) continue;
            WildlifeCallKind k = b.species == BiomeBirdSpecies.Seagull
                ? WildlifeCallKind.SeagullCry
                : (b.species == BiomeBirdSpecies.SnowOwl ? WildlifeCallKind.OwlHoot : WildlifeCallKind.BirdChirp);
            candidates.Add((k, b.transform.position));
        }

        for (int i = 0; i < MissingBiomeCreatureAI.AllMissingWildlife.Count; i++)
        {
            var mw = MissingBiomeCreatureAI.AllMissingWildlife[i];
            if (mw == null || mw.isDead || Vector3.Distance(pos, mw.transform.position) > HearDist) continue;
            if (mw.kind == MissingWildlifeKind.MountainGoat) candidates.Add((WildlifeCallKind.GoatBleat, mw.transform.position));
            else if (mw.kind == MissingWildlifeKind.MagmaLizard) candidates.Add((WildlifeCallKind.LizardHiss, mw.transform.position));
        }

        if (candidates.Count == 0) return;
        var chosen = candidates[Random.Range(0, candidates.Count)];
        PlayWildlifeCallAt(chosen.kind, chosen.worldPos);
    }

    private static bool IsPathOccludedFromListener(Vector3 worldPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 ear = cam.transform.position;
        Vector3 delta = worldPos - ear;
        float dist = delta.magnitude;
        if (dist < 1.8f) return false;
        if (Physics.Raycast(ear, delta / dist, out RaycastHit hit, dist - 0.8f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider == null) return false;
            string n = hit.collider.name.ToLowerInvariant();
            return n.Contains("cave") || n.Contains("wall") || n.Contains("door") || n.Contains("rock") || hit.collider is TerrainCollider;
        }
        return false;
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

    public static void PlaySpatialWorldSound(AudioClip clip, Vector3 worldPos, float volScale = 0.85f, float pitchMin = 0.94f, float pitchMax = 1.06f)
    {
        if (Instance == null || clip == null || Instance.spatial3DPool == null || Instance.spatial3DPool.Length == 0) return;
        int idx = Instance.spatialPoolIndex % Instance.spatial3DPool.Length;
        Instance.spatialPoolIndex++;
        AudioSource src = Instance.spatial3DPool[idx];
        src.transform.position = worldPos;
        if (Instance.spatialLowPasses != null && idx < Instance.spatialLowPasses.Length && Instance.spatialLowPasses[idx] != null)
        {
            Instance.spatialLowPasses[idx].cutoffFrequency = IsPathOccludedFromListener(worldPos) ? 820f : 22000f;
        }
        src.pitch = Random.Range(pitchMin, pitchMax);
        src.PlayOneShot(clip, Instance.sfxVolume * volScale);
    }

    public static void PlayFootstep(SurfaceAudioType surface, bool mountedHoof = false)
    {
        if (Instance == null || PlayerMovement.IsGameplayInputBlocked) return;
        if (mountedHoof)
        {
            Instance.PlayHoofStep(PickRandom(Instance.horseWalkClips) ?? PickRandom(Instance.stepGrassClips), 0.48f, 0.96f);
            return;
        }
        AudioClip clip = Instance.GetSurfaceStepClip(surface);
        PlayPooled(clip, 0.56f, 0.93f, 1.07f);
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
        PlayPooled(clip, 0.90f, 0.92f, 1.08f);
    }

    public static void PlayEatSound()
    {
        if (Instance == null) return;
        PlayPooled(PickRandom(Instance.eatClips), 0.90f, 0.95f, 1.06f);
    }

    public static void PlayDrinkSound()
    {
        if (Instance == null) return;
        PlayPooled(PickRandom(Instance.drinkClips), 0.90f, 0.95f, 1.05f);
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
        PlayPooled(open ? Instance.packOpenClip : Instance.packCloseClip, 0.85f);
    }

    public static void PlayIgniteSound() => PlayPooled(Instance?.igniteFireClip, 0.90f);
    public static void PlayIgniteFireSound() => PlayIgniteSound();
    public static void PlayWaterSplash() => PlayPooled(Instance?.waterSplashClip, 0.80f);
    public static void PlayMonsterRoar() => PlayPooled(PickRandom(Instance?.monsterRoarClips), 0.78f, 0.92f, 1.06f);
    public static void PlayMonsterRoarAt(Vector3 worldPos) => PlaySpatialWorldSound(PickRandom(Instance?.monsterRoarClips), worldPos, 0.88f, 0.88f, 1.05f);
    public static void PlayNightStingSound() => PlayPooled(Instance?.nightStingClip, 0.74f, 0.98f, 1.02f);
    public static void PlayUIClick() => PlayPooled(Instance?.uiClickClip, 0.72f);
    public static void PlayUIHover() => PlayPooled(Instance?.uiHoverClip, 0.38f, 0.98f, 1.04f);
    public static void PlayJumpSound() => PlayPooled(Instance?.jumpClip, 0.68f, 0.95f, 1.06f);
    public static void PlayLandSound() => PlayPooled(Instance?.landClip, 0.80f, 0.92f, 1.06f);
    public static void PlayPickupSound() => PlayPooled(Instance?.pickupClip, 0.76f, 0.96f, 1.08f);
    public static void PlaySwingWhooshSound() => PlayPooled(Instance?.swingWhooshClip, 0.62f, 0.92f, 1.08f);
    public static void PlayTreeFallSound() => PlayPooled(Instance?.treeFallClip, 0.90f, 0.94f, 1.04f);
    public static void PlayRockScrapeSound() => PlayPooled(Instance?.rockScrapeClip, 0.85f, 0.92f, 1.06f);
    public static void PlayWoodCreakSound() => PlayPooled(Instance?.woodCreakClip, 0.82f, 0.95f, 1.05f);
    public static void PlayTrapSnapSound() => PlayPooled(Instance?.trapSnapClip, 0.85f, 0.96f, 1.05f);
    public static void PlayPlayerHurtSound() => PlayPooled(Instance?.playerHurtClip, 0.88f, 0.94f, 1.04f);
    public static void PlayBridgeCompleteSound() => PlayPooled(Instance?.bridgeCompleteClip, 0.90f);
    public static void PlayMountNeighSound() => PlayPooled(Instance?.horseNeighClip, 0.80f, 0.95f, 1.05f);
    public static void PlaySwimStrokeSound() => PlayPooled(Instance?.swimStrokeClip ?? PickRandom(Instance?.stepWaterClips), 0.70f, 0.92f, 1.08f);
    public static void PlayFishingCastSound() => PlayPooled(Instance?.fishCastClip, 0.68f, 0.95f, 1.06f);
    public static void PlayRepairPingSound() => PlayPooled(Instance?.repairPingClip, 0.78f, 0.95f, 1.05f);
    public static void PlayDiscoveryUnlockSound() => PlayPooled(Instance?.discoveryChimeClip, 0.75f, 0.98f, 1.03f);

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
            WildlifeCallKind.BearRoar => Instance.callBear,
            WildlifeCallKind.LionRoar => Instance.callLion,
            WildlifeCallKind.GoatBleat => Instance.callGoat,
            WildlifeCallKind.LizardHiss => Instance.callLizard,
            WildlifeCallKind.SeagullCry => Instance.callSeagull,
            WildlifeCallKind.OwlHoot => Instance.callOwl,
            _ => Instance.callBird
        };
        if (clip == null) return;
        src.transform.position = worldPos;
        if (Instance.wildlifeLowPass != null)
            Instance.wildlifeLowPass.cutoffFrequency = IsPathOccludedFromListener(worldPos) ? 780f : 22000f;
        if (Instance.wildlifeReverb != null)
            Instance.wildlifeReverb.reverbPreset = SeamlessCaveSystem.IsInsideSubterraneanCave(worldPos) ? AudioReverbPreset.Cave : AudioReverbPreset.Off;

        src.pitch = Random.Range(0.94f, 1.06f);
        src.PlayOneShot(clip, Instance.ambientVolume * 0.90f);
        src.pitch = 1f;
    }

    private static AudioClip MakeNoiseBurst(string name, float dur, float toneHz, float toneMix, float noiseMix)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float env = Mathf.Sin(Mathf.Min(1f, (i / (float)len) * 8f) * Mathf.PI * 0.5f) * Mathf.Exp(-6f * (i / (float)len));
            lp = Mathf.Lerp(lp, (Random.value * 2f - 1f), 0.35f);
            float n = lp * noiseMix;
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

    private static AudioClip MakeResonantGrowl(string name, float dur, float baseHz, float endHz)
    {
        const int sr = 22050;
        int len = Mathf.Max(128, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        float p1 = 0f, p2 = 0f;
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float p = i / (float)len;
            float hz = Mathf.Lerp(baseHz, endHz, p);
            p1 += 2f * Mathf.PI * hz / sr;
            p2 += 2f * Mathf.PI * (hz * 1.49f) / sr;
            float am = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 26f * (i / (float)sr));
            float raw = (Mathf.Sin(p1) * 0.55f + Mathf.Sin(p2) * 0.25f + (Random.value * 2f - 1f) * 0.22f) * am;
            lp = Mathf.Lerp(lp, raw, 0.18f);
            float env = Mathf.Sin(Mathf.Clamp01(p * 4.5f) * Mathf.PI * 0.5f) * Mathf.Exp(-2.2f * p);
            data[i] = Mathf.Clamp(lp * env * 0.65f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeAnvilChime(string name, float dur, float hz1, float hz2)
    {
        const int sr = 22050;
        int len = Mathf.Max(128, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)sr;
            float p = i / (float)len;
            float env = Mathf.Sin(Mathf.Min(1f, p * 18f) * Mathf.PI * 0.5f) * Mathf.Exp(-5.5f * p);
            float sig = Mathf.Sin(2f * Mathf.PI * hz1 * t) * 0.52f + Mathf.Sin(2f * Mathf.PI * hz2 * t) * 0.34f;
            data[i] = Mathf.Clamp(sig * env * 0.62f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeFilteredHiss(string name, float dur, float gain)
    {
        const int sr = 22050;
        int len = Mathf.Max(64, Mathf.RoundToInt(sr * dur));
        float[] data = new float[len];
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float p = i / (float)len;
            lp = Mathf.Lerp(lp, (Random.value * 2f - 1f), 0.22f);
            float env = Mathf.Sin(p * Mathf.PI);
            data[i] = Mathf.Clamp(lp * env * gain, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeSandFootstep(string name, float dur, float cutoffAlpha)
    {
        const int sr = 22050;
        int len = Mathf.Max(128, Mathf.RoundToInt(sr * Mathf.Max(dur, 0.22f)));
        float[] data = new float[len];
        float lp1 = 0f, lp2 = 0f;
        for (int i = 0; i < len; i++)
        {
            float p = i / (float)len;
            float n = (Random.value * 2f - 1f);
            lp1 = Mathf.Lerp(lp1, n, cutoffAlpha);
            lp2 = Mathf.Lerp(lp2, lp1, 0.22f);
            float grainBand = lp1 - lp2 * 0.55f;
            // Subtle heel sink + dry sandy bristle tail
            float heelPress = Mathf.Exp(-Mathf.Pow((p - 0.14f) / 0.08f, 2f)) * 0.72f;
            float sandSlide = Mathf.Exp(-Mathf.Pow((p - 0.42f) / 0.24f, 2f));
            float thud = Mathf.Sin(p * 42f * Mathf.PI) * Mathf.Exp(-p * 16f) * 0.14f;
            float env = (heelPress + sandSlide) * Mathf.Clamp01(p * 16f) * Mathf.Pow(1f - p, 1.35f);
            data[i] = Mathf.Clamp(grainBand * env * 0.46f + thud, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeParchmentPageFlip(string name)
    {
        const int sr = 22050;
        int len = Mathf.RoundToInt(sr * 0.21f);
        float[] data = new float[len];
        float lp = 0f, bpPrev = 0f;
        for (int i = 0; i < len; i++)
        {
            float p = i / (float)len;
            float n = (Random.value * 2f - 1f);
            lp = Mathf.Lerp(lp, n, 0.34f);
            float bp = lp - bpPrev * 0.62f;
            bpPrev = lp;
            // Two soft paper-fiber brushes (lift + settle), zero metallic resonance
            float sweep1 = Mathf.Exp(-Mathf.Pow((p - 0.22f) / 0.14f, 2f));
            float sweep2 = Mathf.Exp(-Mathf.Pow((p - 0.58f) / 0.20f, 2f)) * 0.72f;
            float grain = 0.75f + 0.25f * Mathf.Sin(p * 95f);
            data[i] = Mathf.Clamp(bp * (sweep1 + sweep2) * grain * 0.56f, -1f, 1f);
        }
        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }

    private static AudioClip MakeEquineHoofbeat(string name, bool isGallop, float seedFreq)
    {
        const int sr = 22050;
        float dur = isGallop ? 0.23f : 0.16f;
        int len = Mathf.RoundToInt(sr * dur);
        float[] data = new float[len];
        float lpEarth = 0f, lpShell = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = (float)i / sr;
            float p = i / (float)len;
            float n = (Random.value * 2f - 1f);

            // Primary hoof thud + soft hollow shell knock
            float mainFreq = Mathf.Lerp(seedFreq, seedFreq * 0.44f, Mathf.Pow(p, 0.55f));
            float subBody = Mathf.Sin(2f * Mathf.PI * mainFreq * t) * Mathf.Exp(-p * 9.5f);
            float shellClick = Mathf.Sin(2f * Mathf.PI * (seedFreq * 3.1f) * t) * Mathf.Exp(-p * 24f) * 0.38f;

            lpEarth = Mathf.Lerp(lpEarth, n, 0.16f);
            lpShell = Mathf.Lerp(lpShell, n, 0.48f);
            float turfBrush = (lpEarth * 0.65f + (lpShell - lpEarth) * 0.28f) * Mathf.Exp(-p * 11f);
            float primaryEnv = Mathf.Clamp01(p * 32f);
            float sample = (subBody * 0.64f + shellClick + turfBrush * 0.45f) * primaryEnv;

            // Natural close follow-up hind-hoof strike during gallop stride
            if (isGallop && t > 0.085f)
            {
                float t2 = t - 0.085f;
                float p2 = t2 / Mathf.Max(0.02f, dur - 0.085f);
                float f2 = Mathf.Lerp(seedFreq * 0.92f, seedFreq * 0.40f, Mathf.Pow(p2, 0.6f));
                float sub2 = Mathf.Sin(2f * Mathf.PI * f2 * t2) * Mathf.Exp(-p2 * 11f);
                float click2 = Mathf.Sin(2f * Mathf.PI * (seedFreq * 2.85f) * t2) * Mathf.Exp(-p2 * 26f) * 0.30f;
                sample += (sub2 * 0.48f + click2 + lpEarth * 0.25f) * Mathf.Clamp01(p2 * 28f) * 0.72f;
            }

            data[i] = Mathf.Clamp(sample * 0.58f, -1f, 1f);
        }

        AudioClip c = AudioClip.Create(name, len, 1, sr, false);
        c.SetData(data, 0);
        return c;
    }
}
