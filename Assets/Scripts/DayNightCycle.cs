using System;
using UnityEngine;

public enum TimePhase
{
    ClearDay,
    Sunset,
    DarkNight,
    Sunrise
}

public class DayNightCycle : MonoBehaviour
{
    public static DayNightCycle Instance { get; private set; }

    [Header("Cycle Configuration")]
    [Tooltip("Total cycle length in real-time minutes. Design specification: 24 minutes.")]
    public float totalCycleMinutes = 24f;

    [Tooltip("Debug time multiplier. 1 = real time, 10 = 10x faster for testing.")]
    [Range(0.1f, 100f)]
    public float timeScaleMultiplier = 1f;

    [Header("Phase Durations (Minutes)")]
    public float clearDayMinutes = 9f;
    public float sunsetMinutes = 3f;
    public float darkNightMinutes = 9f;
    public float sunriseMinutes = 3f;

    [Header("Day Progression")]
    public int currentDay = 1;
    public int maxDays = 10;

    [Header("Lighting & Visuals")]
    public Light directionalLight; // Sun / Moon
    public Gradient sunColor;
    public AnimationCurve sunIntensity;

    [Header("Current Runtime State (Read Only)")]
    [SerializeField] private TimePhase currentPhase = TimePhase.ClearDay;
    [SerializeField] private float currentTimeInCycle; // In seconds
    public bool isDaytime = true; // Preserved for backward compatibility

    // Public Events for other systems to subscribe to (decoupled architecture)
    public static event Action<TimePhase> OnPhaseChanged;
    public static event Action<int> OnDayChanged;
    public static event Action<float, string> OnTimeUpdated; // Normalized (0-1), Formatted "HH:MM"
    public static event Action OnSleptUntilMorning;

    private PlayerStats cachedPlayerStats;
    private float totalCycleSeconds;
    private float clearDaySeconds;
    private float sunsetEndSeconds;
    private float darkNightEndSeconds;

    public TimePhase CurrentPhase => currentPhase;
    public float CurrentTimeInCycle => currentTimeInCycle;
    public float NormalizedTime => totalCycleSeconds > 0 ? currentTimeInCycle / totalCycleSeconds : 0f;
    public bool CanSleepNow => currentPhase == TimePhase.Sunset || currentPhase == TimePhase.DarkNight || currentPhase == TimePhase.Sunrise;

    public bool IsSleepingTransition { get; private set; } = false;

    public void BeginAnimatedSleepToMorning(float durationSeconds = 4.5f, System.Action<float, string> onProgress = null, System.Action onFinished = null)
    {
        if (!NetworkGameBridge.IsAuthority || IsSleepingTransition) return;
        StartCoroutine(AnimatedSleepRoutine(Mathf.Max(1.5f, durationSeconds), onProgress, onFinished));
    }

    private System.Collections.IEnumerator AnimatedSleepRoutine(float durationSeconds, System.Action<float, string> onProgress, System.Action onFinished)
    {
        IsSleepingTransition = true;
        float startCycle = currentTimeInCycle;
        float endCycle = totalCycleSeconds > 0f ? totalCycleSeconds : 1440f;
        if (startCycle >= endCycle) startCycle = endCycle * 0.5f;

        float elapsed = 0f;
        while (elapsed < durationSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / durationSeconds);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            currentTimeInCycle = Mathf.Lerp(startCycle, endCycle, eased);

            float normalized = totalCycleSeconds > 0f ? currentTimeInCycle / totalCycleSeconds : 0f;
            float virtualHours = (6f + normalized * 24f) % 24f;
            int hours = Mathf.FloorToInt(virtualHours);
            int minutes = Mathf.FloorToInt((virtualHours - hours) * 60f);
            string formattedTime = string.Format("{0:00}:{1:00}", hours, minutes);

            UpdateLighting();
            OnTimeUpdated?.Invoke(normalized, formattedTime);
            onProgress?.Invoke(t, formattedTime);
            yield return null;
        }

        IsSleepingTransition = false;
        AdvanceToMorning();
        onFinished?.Invoke();
    }

    public void AdvanceToMorning()
    {
        if (!NetworkGameBridge.IsAuthority) return;

        currentTimeInCycle = 0.05f;
        AdvanceDay();

        currentPhase = TimePhase.ClearDay;
        isDaytime = true;
        NotifyPhaseChange(TimePhase.ClearDay);

        if (totalCycleSeconds > 0f)
        {
            float normalized = currentTimeInCycle / totalCycleSeconds;
            OnTimeUpdated?.Invoke(normalized, "06:00");
        }

        NotifyMorningSlept();
    }

    public static void NotifyMorningSlept()
    {
        OnSleptUntilMorning?.Invoke();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        RecalculateDurations();
        SetupDefaultGradients();
    }

    void Start()
    {
        cachedPlayerStats = FindAnyObjectByType<PlayerStats>();
        NotifyPhaseChange(currentPhase);
        OnDayChanged?.Invoke(currentDay);
    }

    void Update()
    {
        if (NetworkGameBridge.IsAuthority)
        {
            AdvanceTime();
            UpdatePhase();
        }
        UpdateLighting();
    }

    public void ApplyNetworkState(int day, float cycleTime, TimePhase phase)
    {
        bool dayChanged = day != currentDay;
        bool phaseChanged = phase != currentPhase;

        currentDay = day;
        currentTimeInCycle = cycleTime;
        currentPhase = phase;
        isDaytime = (phase == TimePhase.ClearDay || phase == TimePhase.Sunset);

        if (dayChanged) OnDayChanged?.Invoke(currentDay);
        if (phaseChanged) NotifyPhaseChange(currentPhase);

        if (totalCycleSeconds > 0f)
        {
            float normalized = currentTimeInCycle / totalCycleSeconds;
            float virtualHours = (6f + normalized * 24f) % 24f;
            int hours = Mathf.FloorToInt(virtualHours);
            int minutes = Mathf.FloorToInt((virtualHours - hours) * 60f);
            OnTimeUpdated?.Invoke(normalized, string.Format("{0:00}:{1:00}", hours, minutes));
        }
    }

    public void RestoreSavedTime(int day, float cycleTime)
    {
        RecalculateDurations();
        float clampedTime = totalCycleSeconds > 0f ? Mathf.Repeat(cycleTime, totalCycleSeconds) : 0f;
        TimePhase resolvedPhase = clampedTime < clearDaySeconds ? TimePhase.ClearDay
            : clampedTime < sunsetEndSeconds ? TimePhase.Sunset
            : clampedTime < darkNightEndSeconds ? TimePhase.DarkNight
            : TimePhase.Sunrise;
        ApplyNetworkState(Mathf.Max(1, day), clampedTime, resolvedPhase);
    }

    void RecalculateDurations()
    {
        totalCycleMinutes = clearDayMinutes + sunsetMinutes + darkNightMinutes + sunriseMinutes;
        totalCycleSeconds = totalCycleMinutes * 60f;

        clearDaySeconds = clearDayMinutes * 60f;
        sunsetEndSeconds = clearDaySeconds + (sunsetMinutes * 60f);
        darkNightEndSeconds = sunsetEndSeconds + (darkNightMinutes * 60f);
    }

    void AdvanceTime()
    {
        currentTimeInCycle += Time.deltaTime * timeScaleMultiplier;

        if (currentTimeInCycle >= totalCycleSeconds)
        {
            currentTimeInCycle -= totalCycleSeconds;
            AdvanceDay();
        }

        // Calculate a 24-hour clock representation (Day starts at 06:00 AM)
        float normalized = currentTimeInCycle / totalCycleSeconds;
        float virtualHours = (6f + normalized * 24f) % 24f;
        int hours = Mathf.FloorToInt(virtualHours);
        int minutes = Mathf.FloorToInt((virtualHours - hours) * 60f);
        string formattedTime = string.Format("{0:00}:{1:00}", hours, minutes);

        OnTimeUpdated?.Invoke(normalized, formattedTime);
    }

    void UpdatePhase()
    {
        TimePhase newPhase;

        if (currentTimeInCycle < clearDaySeconds)
        {
            newPhase = TimePhase.ClearDay;
            isDaytime = true;
        }
        else if (currentTimeInCycle < sunsetEndSeconds)
        {
            newPhase = TimePhase.Sunset;
            isDaytime = true; // Sunset is considered the twilight edge of the day
        }
        else if (currentTimeInCycle < darkNightEndSeconds)
        {
            newPhase = TimePhase.DarkNight;
            isDaytime = false;
        }
        else
        {
            newPhase = TimePhase.Sunrise;
            isDaytime = false; // Sunrise transitions into day
        }

        if (newPhase != currentPhase)
        {
            currentPhase = newPhase;
            NotifyPhaseChange(currentPhase);
        }
    }

    void NotifyPhaseChange(TimePhase phase)
    {
        Debug.Log($"[DayNightCycle] Phase transitioned to: {phase} on Day {currentDay}");
        OnPhaseChanged?.Invoke(phase);
    }

    void AdvanceDay()
    {
        currentDay++;
        Debug.Log($"[DayNightCycle] A new day has dawned! Day {currentDay}/{maxDays}");
        OnDayChanged?.Invoke(currentDay);

        if (currentDay > maxDays)
        {
            Debug.Log("[DayNightCycle] Reached Day 10 threshold! Escape ship arriving!");
            // Stage 8 will hook directly into this condition
        }
    }

    void UpdateLighting()
    {
        if (directionalLight == null)
        {
            directionalLight = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
            if (directionalLight == null) return;
        }

        float normalized = currentTimeInCycle / totalCycleSeconds;

        // Realistic Sun Arc across the sky
        // Daytime (ClearDay + Sunset): normalized 0.0 to 0.5 -> Arc from 20° up to 75° down to 5°
        // Nighttime (DarkNight + Sunrise): normalized 0.5 to 1.0 -> Below horizon with low ambient moonlight
        float angleX;
        float targetIntensity;
        Color ambientCol;

        if (normalized < 0.5f)
        {
            // Day Arc (0.0 to 0.5)
            float dayProgress = normalized / 0.5f; // 0 to 1
            angleX = Mathf.Sin(dayProgress * Mathf.PI) * 65f + 15f; // 15° -> 80° -> 15°
            
            if (currentPhase == TimePhase.Sunset)
            {
                targetIntensity = Mathf.Lerp(1.1f, 0.45f, (normalized - clearDaySeconds / totalCycleSeconds) / (sunsetMinutes * 60f / totalCycleSeconds));
                ambientCol = new Color(0.40f, 0.30f, 0.25f);
            }
            else
            {
                targetIntensity = 1.15f;
                ambientCol = new Color(0.45f, 0.45f, 0.50f);
            }
        }
        else
        {
            // Night Arc (0.5 to 1.0): Moody semi-darkness so close shapes stay readable while far beasts lurk in mist
            angleX = -35f; // Pointed away beneath horizon
            targetIntensity = currentPhase == TimePhase.Sunrise ? 0.45f : 0.12f;
            ambientCol = currentPhase == TimePhase.Sunrise
                ? new Color(0.24f, 0.22f, 0.28f)
                : new Color(0.11f, 0.13f, 0.18f);
        }

        directionalLight.transform.rotation = Quaternion.Euler(angleX, 160f, 0f);

        // Color evaluation
        if (sunColor != null)
        {
            directionalLight.color = sunColor.Evaluate(normalized);
        }

        directionalLight.intensity = targetIntensity;

        // Configure Ambient Lighting so terrain is bright and crisp during the day
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientCol;

        // Short-range atmospheric night mist/fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        if (currentPhase == TimePhase.DarkNight)
        {
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.10f);
            RenderSettings.fogDensity = 0.032f;
        }
        else if (currentPhase == TimePhase.Sunset || currentPhase == TimePhase.Sunrise)
        {
            RenderSettings.fogColor = new Color(0.28f, 0.20f, 0.22f);
            RenderSettings.fogDensity = 0.009f;
        }
        else
        {
            RenderSettings.fogColor = new Color(0.62f, 0.74f, 0.82f);
            RenderSettings.fogDensity = 0.0022f;
        }
    }


    void SetupDefaultGradients()
    {
        // Setup sensible default Gradient if not set in Inspector
        if (sunColor == null || sunColor.colorKeys.Length == 0)
        {
            sunColor = new Gradient();
            GradientColorKey[] colorKeys = new GradientColorKey[5];
            colorKeys[0] = new GradientColorKey(new Color(1f, 0.95f, 0.85f), 0.0f);   // Midday clear warm sun
            colorKeys[1] = new GradientColorKey(new Color(1f, 0.5f, 0.2f), 0.375f);  // Sunset golden/orange
            colorKeys[2] = new GradientColorKey(new Color(0.1f, 0.15f, 0.3f), 0.5f);  // Deep blue night
            colorKeys[3] = new GradientColorKey(new Color(0.1f, 0.15f, 0.3f), 0.875f); // End of night
            colorKeys[4] = new GradientColorKey(new Color(1f, 0.75f, 0.5f), 1.0f);   // Sunrise warm dawn

            GradientAlphaKey[] alphaKeys = new GradientAlphaKey[2];
            alphaKeys[0] = new GradientAlphaKey(1f, 0.0f);
            alphaKeys[1] = new GradientAlphaKey(1f, 1.0f);

            sunColor.SetKeys(colorKeys, alphaKeys);
        }

        // Setup default Intensity Curve if not set in Inspector
        if (sunIntensity == null || sunIntensity.length == 0)
        {
            sunIntensity = new AnimationCurve();
            sunIntensity.AddKey(0.0f, 1.1f);    // Clear Day Peak
            sunIntensity.AddKey(0.375f, 0.8f);  // Sunset start
            sunIntensity.AddKey(0.5f, 0.05f);   // Dark Night start
            sunIntensity.AddKey(0.875f, 0.05f); // Sunrise start
            sunIntensity.AddKey(1.0f, 0.7f);    // Sunrise end
        }
    }

    // --- Developer Testing Context Menu Shortcuts ---
    [ContextMenu("Debug: Skip to Sunset")]
    public void DebugSkipToSunset()
    {
        currentTimeInCycle = clearDaySeconds + 1f;
        UpdatePhase();
    }

    [ContextMenu("Debug: Skip to Dark Night")]
    public void DebugSkipToDarkNight()
    {
        currentTimeInCycle = sunsetEndSeconds + 1f;
        UpdatePhase();
    }

    [ContextMenu("Debug: Skip to Sunrise")]
    public void DebugSkipToSunrise()
    {
        currentTimeInCycle = darkNightEndSeconds + 1f;
        UpdatePhase();
    }

    [ContextMenu("Debug: Skip to Clear Day")]
    public void DebugSkipToClearDay()
    {
        currentTimeInCycle = 0f;
        UpdatePhase();
    }

    [ContextMenu("Debug: Advance 1 Day")]
    public void DebugAdvanceOneDay()
    {
        AdvanceDay();
    }
}
