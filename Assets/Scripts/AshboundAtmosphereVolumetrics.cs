using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime Volumetric Fog & Horror Light-Shafts Controller (powered by MIT Unity-URP-Volumetric-Light).
/// - Automatically ensures URP Post-Processing on Main Camera and creates a global Volume with VolumetricFogVolumeComponent.
/// - Adapts density, scatter tint, height falloff, and step quality dynamically per Biome, Day/Night, Rain, and Subterranean Caves.
/// - Attaches VolumetricAdditionalLight to Lit Campfires & Player Torches for localized warm glow cones in caves/fog.
/// - Automatically disables itself on Low / Simple performance tiers for budget PCs.
/// </summary>
public class AshboundAtmosphereVolumetrics : MonoBehaviour
{
    public static AshboundAtmosphereVolumetrics Instance { get; private set; }

    private Volume globalVolume;
    private VolumeProfile runtimeProfile;
    private VolumetricFogVolumeComponent fogComp;

    private float lightScanTimer = 0f;
    private float currentDensity = 0.08f;
    private float currentDistance = 95f;
    private float currentScattering = 0.20f;
    private Color currentTint = new Color(0.84f, 0.90f, 0.96f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (Instance != null) return;
        AshboundAtmosphereVolumetrics existing = FindAnyObjectByType<AshboundAtmosphereVolumetrics>();
        if (existing != null)
        {
            Instance = existing;
            return;
        }
        GameObject go = new GameObject("AshboundAtmosphereVolumetrics");
        go.AddComponent<AshboundAtmosphereVolumetrics>();
    }

    public static void NotifySettingsChanged()
    {
        EnsureCreated();
        if (Instance != null) Instance.ApplyQualityAndToggleState();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SetupGlobalVolumetricVolume();
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ApplyQualityAndToggleState();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (runtimeProfile != null) Destroy(runtimeProfile);
        if (Instance == this) Instance = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureCameraPostProcessing();
        lightScanTimer = 0f;
        ApplyQualityAndToggleState();
    }

    private void SetupGlobalVolumetricVolume()
    {
        runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        runtimeProfile.name = "Ashbound_RuntimeVolumetricFogProfile";

        fogComp = runtimeProfile.Add<VolumetricFogVolumeComponent>(true);
        fogComp.enabled.overrideState = true;
        fogComp.enabled.value = true;

        fogComp.distance.overrideState = true;
        fogComp.baseHeight.overrideState = true;
        fogComp.maximumHeight.overrideState = true;
        fogComp.enableGround.overrideState = true;
        fogComp.groundHeight.overrideState = true;
        fogComp.density.overrideState = true;
        fogComp.attenuationDistance.overrideState = true;

        fogComp.enableMainLightContribution.overrideState = true;
        fogComp.enableMainLightContribution.value = true;
        fogComp.anisotropy.overrideState = true;
        fogComp.scattering.overrideState = true;
        fogComp.tint.overrideState = true;

        fogComp.enableAdditionalLightsContribution.overrideState = true;
        fogComp.enableAdditionalLightsContribution.value = true;

        fogComp.maxSteps.overrideState = true;
        fogComp.blurIterations.overrideState = true;

        fogComp.baseHeight.value = 0f;
        fogComp.maximumHeight.value = 54f;
        fogComp.enableGround.value = true;
        fogComp.groundHeight.value = -18f;
        fogComp.attenuationDistance.value = 96f;
        fogComp.anisotropy.value = 0.42f;

        globalVolume = gameObject.AddComponent<Volume>();
        globalVolume.isGlobal = true;
        globalVolume.priority = 25f;
        globalVolume.weight = 1f;
        globalVolume.sharedProfile = runtimeProfile;

        EnsureCameraPostProcessing();
    }

    private static void EnsureCameraPostProcessing()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        UniversalAdditionalCameraData uac = cam.GetUniversalAdditionalCameraData();
        if (uac != null && !uac.renderPostProcessing)
        {
            uac.renderPostProcessing = true;
        }
    }

    private void ApplyQualityAndToggleState()
    {
        if (fogComp == null) return;
        AshboundInput.EnsureInitialized();

        bool isMenu = string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        bool allowVolumetrics = !isMenu
            && AshboundInput.VolumetricFogEnabled
            && AshboundInput.QualityTier >= 1
            && AshboundInput.DetailLevel >= 1;

        fogComp.enabled.value = allowVolumetrics;
        if (globalVolume != null) globalVolume.enabled = allowVolumetrics;
        if (!allowVolumetrics) return;

        int tier = AshboundInput.QualityTier;
        fogComp.maxSteps.value = tier >= 3 ? 88 : (tier == 2 ? 56 : 32);
        fogComp.blurIterations.value = tier >= 2 ? 2 : 1;
        fogComp.enableAdditionalLightsContribution.value = tier >= 1;
    }

    private void Update()
    {
        if (fogComp == null || !fogComp.enabled.value) return;

        EnsureCameraPostProcessing();

        bool isMenu = string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase);
        if (isMenu)
        {
            if (fogComp.enabled.value) fogComp.enabled.value = false;
            if (globalVolume != null && globalVolume.enabled) globalVolume.enabled = false;
            return;
        }
        float targetDensity = 0.09f;
        float targetDistance = 105f;
        float targetScattering = 0.18f;
        float targetMaxH = 54f;
        float targetBaseH = 0f;
        Color targetTint = new Color(0.86f, 0.92f, 0.98f, 1f);

        {
            Vector3 refPos = PlayerStats.LocalPlayer != null
                ? PlayerStats.LocalPlayer.transform.position
                : (Camera.main != null ? Camera.main.transform.position : Vector3.zero);

            bool insideCave = SeamlessCaveSystem.IsInsideSubterraneanCave(refPos);
            bool raining = WeatherManager.IsRaining;
            TimePhase phase = DayNightCycle.Instance != null ? DayNightCycle.Instance.CurrentPhase : TimePhase.ClearDay;
            IslandBiome biome = BiomeAtmosphereAndSurvival.DetermineBiome(refPos);

            if (insideCave)
            {
                targetDensity = 0.30f;
                targetDistance = 48f;
                targetScattering = 0.34f;
                targetBaseH = -28f;
                targetMaxH = 22f;
                targetTint = new Color(0.32f, 0.38f, 0.46f, 1f);
            }
            else if (phase == TimePhase.DarkNight)
            {
                targetDensity = 0.21f;
                targetDistance = 82f;
                targetScattering = 0.24f;
                targetMaxH = 30f;
                targetTint = new Color(0.34f, 0.42f, 0.58f, 1f);
            }
            else if (phase == TimePhase.Sunset || phase == TimePhase.Sunrise)
            {
                targetDensity = 0.13f;
                targetDistance = 96f;
                targetScattering = 0.26f;
                targetMaxH = 44f;
                targetTint = new Color(0.95f, 0.72f, 0.56f, 1f);
            }
            else
            {
                switch (biome)
                {
                    case IslandBiome.Arctic:
                        targetDensity = 0.13f;
                        targetDistance = 95f;
                        targetScattering = 0.20f;
                        targetTint = new Color(0.84f, 0.93f, 1.00f, 1f);
                        break;
                    case IslandBiome.Desert:
                        targetDensity = 0.09f;
                        targetDistance = 112f;
                        targetScattering = 0.22f;
                        targetTint = new Color(1.00f, 0.90f, 0.74f, 1f);
                        break;
                    case IslandBiome.Volcanic:
                        targetDensity = 0.18f;
                        targetDistance = 86f;
                        targetScattering = 0.24f;
                        targetTint = new Color(0.86f, 0.46f, 0.36f, 1f);
                        break;
                    default:
                        targetDensity = 0.08f;
                        targetDistance = 110f;
                        targetScattering = 0.20f;
                        targetTint = new Color(0.86f, 0.93f, 0.88f, 1f);
                        break;
                }
            }

            if (raining && !insideCave)
            {
                targetDensity = Mathf.Min(0.36f, targetDensity + 0.10f);
                targetDistance = Mathf.Min(targetDistance, 76f);
                targetTint = Color.Lerp(targetTint, new Color(0.56f, 0.64f, 0.74f, 1f), 0.45f);
            }
        }

        float dt = Time.unscaledDeltaTime * 2.2f;
        currentDensity = Mathf.Lerp(currentDensity, targetDensity, dt);
        currentDistance = Mathf.Lerp(currentDistance, targetDistance, dt);
        currentScattering = Mathf.Lerp(currentScattering, targetScattering, dt);
        currentTint = Color.Lerp(currentTint, targetTint, dt);

        fogComp.density.value = currentDensity;
        fogComp.distance.value = currentDistance;
        fogComp.scattering.value = currentScattering;
        fogComp.tint.value = currentTint;
        fogComp.baseHeight.value = Mathf.Lerp(fogComp.baseHeight.value, targetBaseH, dt);
        fogComp.maximumHeight.value = Mathf.Lerp(fogComp.maximumHeight.value, targetMaxH, dt);

        lightScanTimer -= Time.unscaledDeltaTime;
        if (lightScanTimer <= 0f)
        {
            lightScanTimer = 1.6f;
            AttachVolumetricHintsToKeyLights(isMenu);
        }
    }

    private static void AttachVolumetricHintsToKeyLights(bool isMenu)
    {
        for (int i = 0; i < Campfire.AllCampfires.Count; i++)
        {
            Campfire cf = Campfire.AllCampfires[i];
            if (cf != null && cf.fireLight != null)
            {
                EnsureVolumetricLight(cf.fireLight, anisotropy: 0.28f, scattering: 1.35f, radius: 0.26f);
            }
        }

        if (PlayerStats.LocalPlayer != null)
        {
            Light[] playerLights = PlayerStats.LocalPlayer.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < playerLights.Length; i++)
            {
                if (playerLights[i] != null && playerLights[i].type == LightType.Point)
                {
                    EnsureVolumetricLight(playerLights[i], anisotropy: 0.34f, scattering: 1.55f, radius: 0.22f);
                }
            }
        }

        if (isMenu)
        {
            Light[] menuLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude);
            for (int i = 0; i < menuLights.Length; i++)
            {
                Light l = menuLights[i];
                if (l != null && l.type == LightType.Point)
                {
                    EnsureVolumetricLight(l, anisotropy: 0.30f, scattering: 1.40f, radius: 0.28f);
                }
            }
        }
    }

    private static void EnsureVolumetricLight(Light l, float anisotropy, float scattering, float radius)
    {
        if (l == null) return;
        UniversalAdditionalLightData uld = l.GetComponent<UniversalAdditionalLightData>()
            ?? l.gameObject.AddComponent<UniversalAdditionalLightData>();
        VolumetricAdditionalLight vl = l.GetComponent<VolumetricAdditionalLight>();
        if (vl == null)
        {
            vl = l.gameObject.AddComponent<VolumetricAdditionalLight>();
            vl.Anisotropy = anisotropy;
            vl.Scattering = scattering;
            vl.Radius = radius;
        }
        if (uld == null) return;
    }
}
