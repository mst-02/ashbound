using UnityEngine;
using UnityEngine.SceneManagement;

public enum WeatherState
{
    Clear,
    Overcast,
    LightRain,
    RainShower
}

/// <summary>
/// Dynamic Rain & Weather controller for Ashbound:
/// - Smoothly cycles Clear -> Overcast -> LightRain -> RainShower with realistic ambient lighting shifts.
/// - Drives a lightweight rain ParticleSystem box following the local player camera.
/// - Plays a soft soothing rain loop audio (loads Resources/Audio/rain_loop if provided, else generates gentle filtered rain).
/// - Accelerates RainCollectorInteractable filling automatically while raining!
/// </summary>
public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance { get; private set; }
    public static bool IsRaining => Instance != null && (Instance.currentState == WeatherState.LightRain || Instance.currentState == WeatherState.RainShower);
    public static float RainIntensity => Instance != null ? Instance.currentRainIntensity : 0f;

    [Header("Weather Cycle")]
    public WeatherState currentState = WeatherState.Clear;
    public float stateDurationMin = 75f;
    public float stateDurationMax = 150f;

    private float stateTimer = 95f;
    private float targetRainIntensity = 0f;
    private float currentRainIntensity = 0f;

    private ParticleSystem rainParticles;
    private ParticleSystem.EmissionModule rainEmission;
    private AudioSource rainAudioSource;
    private Light sunLight;
    private float baseSunIntensity = 1.15f;
    private Transform followTarget;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null || FindAnyObjectByType<WeatherManager>() != null) return;
        GameObject go = new GameObject("WeatherManager");
        go.AddComponent<WeatherManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        SetupRainParticles();
        SetupRainAudio();
        CacheSun();
        stateTimer = Random.Range(stateDurationMin, stateDurationMax);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void CacheSun()
    {
        sunLight = RenderSettings.sun;
        if (sunLight == null)
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (l != null && l.type == LightType.Directional)
                {
                    sunLight = l;
                    break;
                }
            }
        }
        if (sunLight != null) baseSunIntensity = sunLight.intensity > 0.2f ? sunLight.intensity : 1.15f;
    }

    private void SetupRainParticles()
    {
        GameObject pGo = new GameObject("Rain_Particles");
        pGo.transform.SetParent(transform, false);
        rainParticles = pGo.AddComponent<ParticleSystem>();

        var main = rainParticles.main;
        main.loop = true;
        main.startLifetime = 1.15f;
        main.startSpeed = 24f;
        main.startSize = 0.055f;
        main.maxParticles = 1400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.76f, 0.86f, 0.96f, 0.48f);

        var shape = rainParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(36f, 0.5f, 36f);
        pGo.transform.rotation = Quaternion.Euler(90f, 8f, 0f);

        var renderer = pGo.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 6.5f;
        renderer.velocityScale = 0.08f;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
        renderer.sharedMaterial = new Material(sh) { color = new Color(0.78f, 0.88f, 0.98f, 0.42f) };

        rainEmission = rainParticles.emission;
        rainEmission.rateOverTime = 0f;
        rainParticles.Play();
    }

    private void SetupRainAudio()
    {
        rainAudioSource = gameObject.AddComponent<AudioSource>();
        rainAudioSource.playOnAwake = false;
        rainAudioSource.loop = true;
        rainAudioSource.spatialBlend = 0f;
        rainAudioSource.volume = 0f;

        AudioClip custom = Resources.Load<AudioClip>("Audio/rain_loop");
        rainAudioSource.clip = custom != null ? custom : CreateProceduralRainClip();
    }

    private static AudioClip CreateProceduralRainClip()
    {
        const int freq = 22050;
        const int samples = freq * 4;
        float[] data = new float[samples];
        System.Random rng = new System.Random(1337);
        float lp = 0f;
        float lp2 = 0f;
        for (int i = 0; i < samples; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            // Soft filtered pink-ish patter + subtle droplet pops
            lp = lp * 0.82f + white * 0.18f;
            lp2 = lp2 * 0.96f + lp * 0.04f;
            float drop = rng.NextDouble() > 0.9992 ? (float)(rng.NextDouble() * 0.25) : 0f;
            float sample = (lp - lp2) * 0.55f + drop * 0.35f;
            data[i] = Mathf.Clamp(sample, -0.7f, 0.7f);
        }

        // Crossfade end into start for seamless 4-second rain loop
        int fade = 2200;
        for (int i = 0; i < fade; i++)
        {
            float t = i / (float)fade;
            data[samples - fade + i] = Mathf.Lerp(data[samples - fade + i], data[i], t);
        }

        AudioClip clip = AudioClip.Create("Ashbound_Rain_Procedural", samples, 1, freq, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Update()
    {
        if (followTarget == null)
        {
            if (PlayerStats.LocalPlayer != null) followTarget = PlayerStats.LocalPlayer.transform;
            else if (Camera.main != null) followTarget = Camera.main.transform;
        }

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            AdvanceWeather();
        }

        targetRainIntensity = currentState switch
        {
            WeatherState.LightRain => 0.45f,
            WeatherState.RainShower => 1.0f,
            _ => 0f
        };

        currentRainIntensity = Mathf.MoveTowards(currentRainIntensity, targetRainIntensity, Time.deltaTime * 0.14f);

        bool insideCave = SeamlessCaveSystem.Instance != null && followTarget != null && followTarget.position.y < -2.2f;

        if (rainParticles != null && followTarget != null)
        {
            rainParticles.transform.position = followTarget.position + Vector3.up * 16f;
            rainEmission.rateOverTime = insideCave ? 0f : (currentRainIntensity * 900f);
        }

        if (rainAudioSource != null && rainAudioSource.clip != null)
        {
            float masterVol = AshboundInput.Muted ? 0f : AshboundInput.MasterVolume * AshboundInput.NatureVolume;
            float volTarget = insideCave ? (currentRainIntensity * 0.08f * masterVol) : (currentRainIntensity * 0.68f * masterVol);
            if (volTarget > 0.01f && !rainAudioSource.isPlaying) rainAudioSource.Play();
            rainAudioSource.volume = Mathf.MoveTowards(rainAudioSource.volume, volTarget, Time.deltaTime * 0.45f);
            if (rainAudioSource.volume <= 0.005f && rainAudioSource.isPlaying && targetRainIntensity <= 0f)
                rainAudioSource.Pause();
        }

        if (sunLight != null && (DayNightCycle.Instance == null || DayNightCycle.Instance.isDaytime))
        {
            float overcastDim = currentState == WeatherState.Overcast ? 0.80f :
                (currentState == WeatherState.LightRain ? 0.68f :
                (currentState == WeatherState.RainShower ? 0.54f : 1.0f));
            sunLight.intensity = Mathf.Lerp(sunLight.intensity, baseSunIntensity * overcastDim, Time.deltaTime * 0.25f);
        }
    }

    private void AdvanceWeather()
    {
        float r = Random.value;
        currentState = currentState switch
        {
            WeatherState.Clear => r < 0.55f ? WeatherState.Overcast : (r < 0.85f ? WeatherState.LightRain : WeatherState.RainShower),
            WeatherState.Overcast => r < 0.45f ? WeatherState.LightRain : (r < 0.72f ? WeatherState.RainShower : WeatherState.Clear),
            WeatherState.LightRain => r < 0.45f ? WeatherState.RainShower : WeatherState.Clear,
            _ => r < 0.5f ? WeatherState.LightRain : WeatherState.Overcast
        };

        stateTimer = currentState == WeatherState.Clear
            ? Random.Range(stateDurationMin, stateDurationMax)
            : Random.Range(40f, 85f);

        if (currentState == WeatherState.LightRain)
            UIManager.Instance?.ShowTemporaryPrompt("🌧️ A light rain begins falling (Rain Collectors filling fast!).", 3.2f);
        else if (currentState == WeatherState.RainShower)
            UIManager.Instance?.ShowTemporaryPrompt("⛈️ Heavy rain shower! Stay warm near Campfires.", 3.2f);
    }
}
