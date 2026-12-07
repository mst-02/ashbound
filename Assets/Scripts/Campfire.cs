using System;
using System.Collections.Generic;
using UnityEngine;

public enum FireAlertState
{
    Normal,
    Warning30,
    Warning20,
    Critical10,
    Embers,
    Extinguished
}

[System.Serializable]
public struct LevelUpgradeCost
{
    public ItemData item;
    public int amount;
}

[System.Serializable]
public class CampfireLevelConfig
{
    public int level;
    public float maxFuel;
    [Tooltip("Fuel consumed per real-time minute.")]
    public float burnRatePerMinute;
    public float protectionRadius;
    public List<LevelUpgradeCost> upgradeCosts;

    public float BurnRatePerSecond => burnRatePerMinute / 60f;
}

public class Campfire : MonoBehaviour, IInteractable, IUpgradable
{
    public static Campfire Instance { get; private set; }

    [Header("Current Level & State")]
    public int currentLevel = 1;
    public float maxFuel = 100f;
    public float currentFuel = 70f;
    public float burnRate = 0.2f; // In fuel units per second
    public bool isBurning = true;

    [Header("Protection Radius")]
    public float lightRadius = 20f;
    public float maxLightRadius = 20f;

    [Header("Level Configurations (GDD Progression)")]
    public List<CampfireLevelConfig> levelConfigs = new List<CampfireLevelConfig>();

    [Header("Visual Components")]
    public GameObject firePrefab; // SimpleFire URP animated fire prefab
    public GameObject woodModelPrefab; // SimpleFire Wood.FBX logs
    public ParticleSystem fireParticles;
    public Light fireLight;
    public float maxLightIntensity = 5f;

    [Header("Audio Components")]
    public AudioSource fireAudioSource;
    public AudioClip normalCrackleClip;
    public AudioClip warningClip;

    [Header("Runtime Alert State")]
    [SerializeField] private FireAlertState alertState = FireAlertState.Normal;

    // Decoupled C# Events
    public static event Action<FireAlertState> OnFireAlertChanged;
    public static event Action<int> OnCampfireUpgraded;
    public static event Action<float, float, float> OnCampfireFuelUpdated; // current, max, remainingSeconds

    private PlayerStats cachedPlayerStats;
    private float flickerTimer;
    private GameObject stateBurningVisual;
    private GameObject stateEmbersVisual;
    private GameObject stateExtinguishedVisual;

    public static readonly List<Campfire> AllCampfires = new List<Campfire>();

    public static bool IsAnyCampfireBurning
    {
        get
        {
            for (int i = 0; i < AllCampfires.Count; i++)
            {
                if (AllCampfires[i] != null && AllCampfires[i].isBurning) return true;
            }
            return Instance != null && Instance.isBurning;
        }
    }

    public static Campfire FindNearestLitCampfire(Vector3 pos, float maxDistance)
    {
        Campfire best = null;
        float bestDist = maxDistance;
        for (int i = 0; i < AllCampfires.Count; i++)
        {
            var cf = AllCampfires[i];
            if (cf == null || !cf.isBurning) continue;
            float d = Vector3.Distance(pos, cf.transform.position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = cf;
            }
        }
        if (best == null && Instance != null && Instance.isBurning && Vector3.Distance(pos, Instance.transform.position) <= maxDistance)
        {
            return Instance;
        }
        return best;
    }

    public FireAlertState AlertState => alertState;
    public float FuelPercentage => maxFuel > 0 ? currentFuel / maxFuel : 0f;
    public float RemainingSurvivalSeconds => burnRate > 0 ? currentFuel / burnRate : 0f;

    void OnEnable()
    {
        if (!AllCampfires.Contains(this)) AllCampfires.Add(this);
    }

    void OnDisable()
    {
        AllCampfires.Remove(this);
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        // On fresh Play startup, remove pre-baked starter "Campfire" so player gathers Wood/Stone and lights their own Campfire!
        if (Application.isPlaying && gameObject.name == "Campfire")
        {
            Destroy(gameObject);
            return;
        }

        SetupDefaultLevelConfigs();
        ApplyLevelConfig(currentLevel);
        SnapToGround();
        EnsureFireVFXAndVisuals();
    }

    void Start()
    {
        SnapToGround();
        EnsureFireVFXAndVisuals();
        cachedPlayerStats = FindAnyObjectByType<PlayerStats>();
        if (fireAudioSource != null && normalCrackleClip != null && !fireAudioSource.isPlaying)
        {
            fireAudioSource.clip = normalCrackleClip;
            fireAudioSource.loop = true;
            fireAudioSource.Play();
        }
    }

    public void SnapToGround()
    {
        // Temporarily disable own colliders so we don't raycast against ourselves
        Collider[] colls = GetComponentsInChildren<Collider>();
        bool[] states = new bool[colls.Length];
        for (int i = 0; i < colls.Length; i++)
        {
            states[i] = colls[i].enabled;
            colls[i].enabled = false;
        }

        // Raycast down to place campfire firmly and securely on the island terrain surface
        if (Physics.Raycast(transform.position + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 45f, ~0, QueryTriggerInteraction.Ignore))
        {
            transform.position = new Vector3(transform.position.x, hit.point.y + 0.02f, transform.position.z);
        }

        // Restore colliders
        for (int i = 0; i < colls.Length; i++)
        {
            if (colls[i] != null) colls[i].enabled = states[i];
        }
    }

    public void EnsureFireVFXAndVisuals()
    {
        // Clean up any previous or legacy wood planks from SampleScene so sculpted hearth & teepee logs show cleanly
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform ch = transform.GetChild(i);
            if (ch == null) continue;
            string n = ch.name;
            if (n.StartsWith("Campfire_State_") || n == "Campfire_Light" || n == "SimpleFire_Instance") continue;
            if (Application.isPlaying) Destroy(ch.gameObject);
            else DestroyImmediate(ch.gameObject);
        }

        // Hide legacy cube mesh renderer on root
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        transform.localScale = Vector3.one;

        if (firePrefab == null)
        {
            firePrefab = AshboundAssetRegistry.GetPrefab("Fire1") ?? AshboundAssetRegistry.GetPrefab("Fire2");
        }
        if (woodModelPrefab == null)
        {
            woodModelPrefab = AshboundAssetRegistry.GetPrefab("Wood");
        }

        // Sculpted 3-state Campfire Models (Burning -> Embers -> Extinguished)
        SetupThreeStateModels();
        EnsureLayeredFlameCluster();

        // 3. Instantiate SimpleFire animated fire VFX (ParticleSystem only — hide legacy star planks)
        Transform fireChild = transform.Find("SimpleFire_Instance");
        if (fireChild == null && firePrefab != null)
        {
            GameObject fireObj = Instantiate(firePrefab, transform);
            fireObj.name = "SimpleFire_Instance";
            fireObj.transform.localPosition = Vector3.up * 0.15f;
            fireObj.transform.localRotation = Quaternion.identity;
            fireObj.transform.localScale = Vector3.one * 1.15f;

            foreach (MeshRenderer legacyMr in fireObj.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (legacyMr != null) legacyMr.enabled = false;
            }
            fireParticles = fireObj.GetComponentInChildren<ParticleSystem>();
        }

        if (fireChild != null)
        {
            foreach (MeshRenderer legacyMr in fireChild.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (legacyMr != null) legacyMr.enabled = false;
            }
            if (fireParticles == null) fireParticles = fireChild.GetComponentInChildren<ParticleSystem>();
        }

        // 4. Ensure Point Light for atmospheric glow
        if (fireLight == null)
        {
            fireLight = GetComponentInChildren<Light>();
            if (fireLight == null)
            {
                GameObject lightObj = new GameObject("Campfire_Light");
                lightObj.transform.SetParent(transform, false);
                lightObj.transform.localPosition = Vector3.up * 0.75f;
                fireLight = lightObj.AddComponent<Light>();
                fireLight.type = LightType.Point;
                fireLight.color = new Color(1.0f, 0.58f, 0.20f);
                fireLight.intensity = maxLightIntensity;
                fireLight.range = maxLightRadius;
                fireLight.shadows = LightShadows.Soft;
            }
        }
    }

    private readonly List<Transform> flamePlumes = new List<Transform>();

    private void EnsureLayeredFlameCluster()
    {
        Transform parent = stateBurningVisual != null ? stateBurningVisual.transform : transform;
        if (parent.Find("Campfire_Flames_Cluster") != null) return;

        flamePlumes.Clear();
        CreateStyledFlameCluster(parent, new Vector3(0f, 0.14f, 0f), out fireParticles, out _);
    }

    public static GameObject CreateStyledFlameCluster(Transform parent, Vector3 localPos, out ParticleSystem firePs, out ParticleSystem sparkPs)
    {
        GameObject cluster = new GameObject("Campfire_Flames_Cluster");
        cluster.transform.SetParent(parent, false);
        cluster.transform.localPosition = localPos;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");

        // 1. Warm glowing ember & coal bed tucked directly under firewood
        GameObject coalBed = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        coalBed.name = "Campfire_CoalGlowBed";
        coalBed.transform.SetParent(cluster.transform, false);
        coalBed.transform.localPosition = new Vector3(0f, -0.02f, 0f);
        coalBed.transform.localScale = new Vector3(0.56f, 0.11f, 0.56f);
        Collider bedCol = coalBed.GetComponent<Collider>();
        if (bedCol != null) { if (Application.isPlaying) Destroy(bedCol); else DestroyImmediate(bedCol); }
        Material coalMat = new Material(sh) { color = new Color(0.92f, 0.28f, 0.04f) };
        coalMat.EnableKeyword("_EMISSION");
        coalMat.SetColor("_EmissionColor", new Color(1.0f, 0.36f, 0.05f) * 2.1f);
        coalBed.GetComponent<Renderer>().sharedMaterial = coalMat;

        // Soft radial particle textures (flame + soft puff) so zero hard square/capsule artifacts appear
        Texture2D radialTex = CreateSoftRadialParticleTex(isFlame: true);
        Texture2D sparkTex = CreateSoftRadialParticleTex(isFlame: false);

        // 2. Layered Rich Animated Fire Plume ParticleSystem (tapering cream-gold core -> amber-orange -> crimson tips)
        GameObject fireGo = new GameObject("Campfire_RichFireParticles");
        fireGo.transform.SetParent(cluster.transform, false);
        fireGo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        fireGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem fps = fireGo.AddComponent<ParticleSystem>();
        var fm = fps.main;
        fm.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.92f);
        fm.startSpeed = new ParticleSystem.MinMaxCurve(0.75f, 1.35f);
        fm.startSize = new ParticleSystem.MinMaxCurve(0.44f, 0.72f);
        fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.84f, 0.36f, 0.92f), new Color(1f, 0.48f, 0.10f, 0.90f));
        fm.maxParticles = 42;
        var fe = fps.emission;
        fe.rateOverTime = 28f;
        var fs = fps.shape;
        fs.shapeType = ParticleSystemShapeType.Cone;
        fs.angle = 11f;
        fs.radius = 0.16f;
        var fsol = fps.sizeOverLifetime;
        fsol.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.65f),
            new Keyframe(0.28f, 1.0f),
            new Keyframe(1f, 0.10f));
        fsol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);
        var fcol = fps.colorOverLifetime;
        fcol.enabled = true;
        Gradient fg = new Gradient();
        fg.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1.0f, 0.96f, 0.72f), 0.0f),
                new GradientColorKey(new Color(1.0f, 0.62f, 0.16f), 0.42f),
                new GradientColorKey(new Color(0.88f, 0.22f, 0.04f), 0.82f),
                new GradientColorKey(new Color(0.28f, 0.12f, 0.08f), 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.0f, 0.0f),
                new GradientAlphaKey(0.95f, 0.18f),
                new GradientAlphaKey(0.75f, 0.68f),
                new GradientAlphaKey(0.0f, 1.0f)
            });
        fcol.color = fg;
        if (pShader != null)
        {
            Material fireMat = new Material(pShader) { color = Color.white, mainTexture = radialTex };
            fireMat.SetFloat("_Surface", 1f);
            fireMat.SetFloat("_Blend", 1f); // Additive glow
            fireMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            fireMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            fireMat.SetFloat("_ZWrite", 0f);
            fireMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            fireMat.renderQueue = 3000;
            fireGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = fireMat;
        }
        firePs = fps;

        // 3. Soft curling campfire woodsmoke rising calmly above flames
        GameObject smokeGo = new GameObject("Campfire_WoodSmoke");
        smokeGo.transform.SetParent(cluster.transform, false);
        smokeGo.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        smokeGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem smokePs = smokeGo.AddComponent<ParticleSystem>();
        var wsm = smokePs.main;
        wsm.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.8f);
        wsm.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
        wsm.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.50f);
        wsm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.50f, 0.46f, 0.24f), new Color(0.38f, 0.36f, 0.34f, 0.16f));
        wsm.maxParticles = 24;
        var wse = smokePs.emission;
        wse.rateOverTime = 7f;
        var wss = smokePs.shape;
        wss.shapeType = ParticleSystemShapeType.Cone;
        wss.angle = 14f;
        wss.radius = 0.14f;
        if (pShader != null)
        {
            Material smokeMat = new Material(pShader) { color = new Color(0.65f, 0.60f, 0.56f, 0.32f), mainTexture = sparkTex };
            smokeMat.SetFloat("_Surface", 1f);
            smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMat.SetFloat("_ZWrite", 0f);
            smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMat.renderQueue = 3000;
            smokeGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMat;
        }

        // 4. Fine rising Campfire ember sparks
        GameObject sparkGo = new GameObject("Campfire_EmberSparks");
        sparkGo.transform.SetParent(cluster.transform, false);
        sparkGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        sparkGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        sparkPs = sparkGo.AddComponent<ParticleSystem>();
        var sm = sparkPs.main;
        sm.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
        sm.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.15f);
        sm.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.062f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.62f, 0.16f), new Color(1f, 0.92f, 0.42f));
        sm.gravityModifier = -0.10f;
        sm.maxParticles = 26;
        var se = sparkPs.emission;
        se.rateOverTime = 9f;
        var ss = sparkPs.shape;
        ss.shapeType = ParticleSystemShapeType.Cone;
        ss.angle = 18f;
        ss.radius = 0.20f;
        if (pShader != null)
        {
            Material sparkMat = new Material(pShader) { color = new Color(1f, 0.78f, 0.28f, 1f), mainTexture = sparkTex };
            sparkMat.SetFloat("_Surface", 1f);
            sparkMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            sparkMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            sparkMat.SetFloat("_ZWrite", 0f);
            sparkMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            sparkMat.renderQueue = 3001;
            sparkGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = sparkMat;
        }

        return cluster;
    }

    private static Texture2D CreateSoftRadialParticleTex(bool isFlame)
    {
        const int sz = 64;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float u = (x + 0.5f) / sz * 2f - 1f;
                float v = (y + 0.5f) / sz * 2f - 1f;
                if (isFlame)
                {
                    // Narrow teardrop flame silhouette tapering toward top (+v)
                    float taper = Mathf.Lerp(1.05f, 0.35f, Mathf.Clamp01((v + 1f) * 0.5f));
                    u /= Mathf.Max(0.25f, taper);
                    v = (v + 0.18f) * 0.88f;
                }
                float r = Mathf.Sqrt(u * u + v * v);
                float a = Mathf.Clamp01(1f - r);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    void Update()
    {
        if (isBurning)
        {
            if (NetworkGameBridge.IsAuthority)
            {
                ConsumeFuel();
            }
            EvaluateAlertState();
            UpdateVisuals();
            UpdateAudio();
            CheckPlayerProximity();
        }
    }

    public void ApplyNetworkState(float fuel, float maxF, int level, bool burning)
    {
        if (level != currentLevel)
        {
            currentLevel = level;
            ApplyLevelConfig(currentLevel);
            OnCampfireUpgraded?.Invoke(currentLevel);
        }

        maxFuel = maxF > 0f ? maxF : maxFuel;
        currentFuel = fuel;

        if (burning && !isBurning) Ignite();
        else if (!burning && isBurning) Extinguish();

        EvaluateAlertState();
        UpdateVisuals();
        OnCampfireFuelUpdated?.Invoke(currentFuel, maxFuel, RemainingSurvivalSeconds);
    }

    public void ApplyAuthorityUpgrade()
    {
        if (currentLevel >= levelConfigs.Count) return;
        currentLevel++;
        ApplyLevelConfig(currentLevel);
        OnCampfireUpgraded?.Invoke(currentLevel);
    }

    void ConsumeFuel()
    {
        currentFuel -= burnRate * AshboundGameModeManager.CampfireBurnMultiplier * Time.deltaTime;

        if (currentFuel <= 0f)
        {
            currentFuel = 0f;
            if (isBurning)
            {
                Extinguish();
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("THE SACRED FLAME HAS EXTINGUISHED! Feed wood [E] to re-ignite!", 4.0f);
                }
            }
        }

        OnCampfireFuelUpdated?.Invoke(currentFuel, maxFuel, RemainingSurvivalSeconds);
    }

    public void AddFuel(float amount)
    {
        currentFuel = Mathf.Clamp(currentFuel + amount, 0f, maxFuel);

        // STRICT RULE: Adding fuel to an extinguished Campfire NEVER auto-ignites it.
        // Player must strike a single-use Lighter to ignite an extinguished Campfire.
        if (isBurning)
        {
            EvaluateAlertState();
            UpdateVisuals();
            AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.45f, Vector3.up,
                new Color(1f, 0.56f, 0.12f), new Color(1f, 0.25f, 0.05f), 7, 2.6f, 0.055f);
        }
        OnCampfireFuelUpdated?.Invoke(currentFuel, maxFuel, RemainingSurvivalSeconds);
    }

    public void SetExtinguishedInitialState(float savedFuel, int savedLevel)
    {
        currentLevel = Mathf.Clamp(savedLevel, 1, Mathf.Max(1, levelConfigs.Count));
        ApplyLevelConfig(currentLevel);
        currentFuel = Mathf.Clamp(savedFuel, 0f, maxFuel);
        Extinguish();
        OnCampfireFuelUpdated?.Invoke(currentFuel, maxFuel, RemainingSurvivalSeconds);
    }

    public bool TryIgniteWithLighter(Inventory inv)
    {
        if (isBurning) return false;
        if (inv == null) return false;

        ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
        if (lighterItem == null || !inv.HasItem(lighterItem, 1))
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("Campfire is OUT! Needs a Sailor's Lighter to ignite.", 2.4f);
            }
            return false;
        }

        if (currentFuel < 10f)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("Feed Wood/Sticks first (needs at least 10 Fuel) before striking Lighter!", 2.4f);
            }
            return false;
        }

        if (!inv.RemoveItem(lighterItem, 1)) return false;

        Ignite();
        AshboundAudioManager.PlayIgniteSound();
        EvaluateAlertState();
        UpdateVisuals();
        OnCampfireFuelUpdated?.Invoke(currentFuel, maxFuel, RemainingSurvivalSeconds);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🔥 Struck Lighter & Ignited the Sacred Campfire! (Lighter consumed)", 2.8f);
        }
        return true;
    }

    public bool PackOntoBack()
    {
        if (isBurning)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Cannot carry a burning Campfire! Only extinguished Campfires can be packed.", 2.4f);
            }
            return false;
        }

        ItemData campfireItem = AshboundAssetRegistry.GetItem("campfire_item");
        if (Inventory.Instance == null || campfireItem == null) return false;

        int added = Inventory.Instance.AddItemReturningAdded(campfireItem, 1);
        if (added <= 0)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear 1 slot to pack Campfire onto your back.", 2.2f);
            }
            return false;
        }

        if (PlayerStats.LocalPlayer != null)
        {
            PlayerStats.LocalPlayer.hasPackedCampfireState = true;
            PlayerStats.LocalPlayer.packedCampfireFuel = currentFuel;
            PlayerStats.LocalPlayer.packedCampfireLevel = currentLevel;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🎒 Packed Extinguished Campfire! Carry it to any island and right-click to place.", 2.8f);
        }

        Destroy(gameObject);
        return true;
    }

    void Ignite()
    {
        isBurning = true;
        lightRadius = maxLightRadius;
        if (fireParticles != null) fireParticles.Play();
        if (fireLight != null) fireLight.enabled = true;
        if (fireAudioSource != null) fireAudioSource.Play();
    }

    void Extinguish()
    {
        isBurning = false;
        lightRadius = 0f;
        alertState = FireAlertState.Extinguished;
        OnFireAlertChanged?.Invoke(alertState);

        if (fireParticles != null) fireParticles.Stop();
        if (fireLight != null) fireLight.enabled = false;
        if (fireAudioSource != null) fireAudioSource.Stop();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateCampfireSlider(0f);
        }
        RefreshStateVisualModels();
    }

    void EvaluateAlertState()
    {
        float ratio = FuelPercentage;
        FireAlertState newState = FireAlertState.Normal;

        if (ratio <= 0.001f)
        {
            newState = FireAlertState.Extinguished;
        }
        else if (ratio <= 0.08f)
        {
            newState = FireAlertState.Embers;
        }
        else if (ratio <= 0.14f)
        {
            newState = FireAlertState.Critical10;
        }
        else if (ratio <= 0.22f)
        {
            newState = FireAlertState.Warning20;
        }
        else if (ratio <= 0.30f)
        {
            newState = FireAlertState.Warning30;
        }
        else
        {
            newState = FireAlertState.Normal;
        }

        if (newState != alertState)
        {
            alertState = newState;
            Debug.Log($"[Campfire] Alert state changed: {alertState} ({ratio * 100f:F1}% remaining)");
            if (alertState == FireAlertState.Embers && UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("EMBERS DYING! Feed Wood/Fuel NOW before the fire dies!", 3.2f);
            }
            OnFireAlertChanged?.Invoke(alertState);
        }
    }

    void UpdateVisuals()
    {
        float fuelRatio = FuelPercentage;

        if (isBurning)
        {
            lightRadius = alertState == FireAlertState.Embers
                ? maxLightRadius * 0.45f
                : maxLightRadius * Mathf.Lerp(0.65f, 1f, fuelRatio);
        }

        if (fireLight != null)
        {
            float targetIntensity = alertState == FireAlertState.Embers
                ? 0.55f
                : Mathf.Lerp(0.9f, maxLightIntensity, fuelRatio);

            fireLight.color = alertState == FireAlertState.Embers
                ? new Color(1.0f, 0.28f, 0.08f)
                : new Color(1.0f, 0.58f, 0.20f);

            // Warning visual pulse/flicker at Embers, 20%, and 10%
            if (alertState == FireAlertState.Embers)
            {
                flickerTimer += Time.deltaTime * 11f;
                targetIntensity += Mathf.Sin(flickerTimer) * 0.22f;
            }
            else if (alertState == FireAlertState.Critical10)
            {
                flickerTimer += Time.deltaTime * 8f;
                targetIntensity += Mathf.Sin(flickerTimer) * 0.7f;
            }
            else if (alertState == FireAlertState.Warning20)
            {
                flickerTimer += Time.deltaTime * 4f;
                targetIntensity += Mathf.Sin(flickerTimer) * 0.35f;
            }

            fireLight.intensity = Mathf.Max(0.1f, targetIntensity);
            fireLight.range = lightRadius;
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateCampfireSlider(fuelRatio);
        }
        RefreshStateVisualModels();
    }

    private bool SetupThreeStateModels()
    {
        GameObject burnPref = AshboundAssetRegistry.GetPrefab("Campfire_Burning_Model");
        GameObject embPref = AshboundAssetRegistry.GetPrefab("Campfire_Embers_Model");
        GameObject extPref = AshboundAssetRegistry.GetPrefab("Campfire_Extinguished_Model");
        if (burnPref == null && embPref == null && extPref == null) return false;

        if (stateBurningVisual == null && burnPref != null)
        {
            stateBurningVisual = Instantiate(burnPref, transform);
            stateBurningVisual.name = "Campfire_State_Burning";
        }
        if (stateEmbersVisual == null && embPref != null)
        {
            stateEmbersVisual = Instantiate(embPref, transform);
            stateEmbersVisual.name = "Campfire_State_Embers";
        }
        if (stateExtinguishedVisual == null && extPref != null)
        {
            stateExtinguishedVisual = Instantiate(extPref, transform);
            stateExtinguishedVisual.name = "Campfire_State_Extinguished";
        }

        RefreshStateVisualModels();
        return true;
    }

    private void RefreshStateVisualModels()
    {
        bool showExtinguished = !isBurning || alertState == FireAlertState.Extinguished;
        bool showEmbers = !showExtinguished && alertState == FireAlertState.Embers;
        bool showBurning = !showExtinguished && !showEmbers;

        if (stateBurningVisual != null) stateBurningVisual.SetActive(showBurning);
        if (stateEmbersVisual != null) stateEmbersVisual.SetActive(showEmbers);
        if (stateExtinguishedVisual != null) stateExtinguishedVisual.SetActive(showExtinguished);

        if (showBurning && flamePlumes.Count > 0)
        {
            float baseH = Mathf.Clamp(FuelPercentage, 0.35f, 1.15f);
            float t = Time.time;
            for (int i = 0; i < flamePlumes.Count; i++)
            {
                Transform f = flamePlumes[i];
                if (f == null) continue;
                float pulse = 0.85f + Mathf.Sin(t * (7.5f + i * 1.4f) + i * 1.7f) * 0.22f;
                Vector3 ls = f.localScale;
                float targetY = (i == 0 ? 0.44f : (i == 5 ? 0.38f : 0.28f)) * baseH * pulse;
                f.localScale = new Vector3(ls.x, targetY, ls.z);
                f.localRotation = Quaternion.Euler(Mathf.Sin(t * 5.2f + i) * 7f, i * 52f, Mathf.Cos(t * 4.8f + i) * 7f);
            }
        }
    }

    void UpdateAudio()
    {
        if (fireAudioSource == null) return;

        // Subtle audio crackle adjustments based on fuel percentage
        if (alertState == FireAlertState.Critical10)
        {
            fireAudioSource.pitch = 0.75f;
            fireAudioSource.volume = 0.4f;
        }
        else if (alertState == FireAlertState.Warning20)
        {
            fireAudioSource.pitch = 0.85f;
            fireAudioSource.volume = 0.6f;
        }
        else if (alertState == FireAlertState.Warning30)
        {
            fireAudioSource.pitch = 0.95f;
            fireAudioSource.volume = 0.8f;
        }
        else
        {
            fireAudioSource.pitch = 1.0f;
            fireAudioSource.volume = 1.0f;
        }
    }

    void CheckPlayerProximity()
    {
        // Campfire proximity logic
    }

    // Campfire upgrades intentionally removed per survival redesign; [F] packs extinguished fire only
    public bool CanUpgrade() => false;

    public void TryUpgrade()
    {
        if (!isBurning)
        {
            PackOntoBack();
            return;
        }
        TryCookOneOnCampfire();
    }

    private bool TryFindCookableFood(Inventory inv, out ItemData rawItem, out ItemData cookedItem)
    {
        rawItem = null;
        cookedItem = null;
        if (inv == null) return false;

        bool TryResolve(ItemData candidate, out ItemData resCooked)
        {
            resCooked = null;
            if (candidate == null) return false;
            if (!MeatDataHelper.ResolveMeatInfo(candidate, out MeatSpecies sp, out MeatState st)) return false;
            if (st != MeatState.Raw || sp == MeatSpecies.None) return false;
            resCooked = MeatDataHelper.GetMeatItem(sp, MeatState.Cooked);
            return resCooked != null;
        }

        ItemData active = inv.GetActiveHotbarItem();
        if (TryResolve(active, out cookedItem))
        {
            rawItem = active;
            return true;
        }

        var slots = inv.GetAllSlots();
        for (int i = 0; i < slots.Count; i++)
        {
            var s = slots[i];
            if (s != null && s.quantity > 0 && TryResolve(s.item, out cookedItem))
            {
                rawItem = s.item;
                return true;
            }
        }
        return false;
    }

    private bool TryCookOneOnCampfire()
    {
        if (!isBurning || Inventory.Instance == null) return false;
        if (!TryFindCookableFood(Inventory.Instance, out ItemData rawItem, out ItemData cookedItem))
        {
            UIManager.Instance?.ShowTemporaryPrompt("Need Raw Poultry, Fish, Beef, or Game Meat to cook.", 2.0f);
            return false;
        }

        int added = Inventory.Instance.AddItemReturningAdded(cookedItem, 1);
        if (added <= 0)
        {
            UIManager.Instance?.ShowTemporaryPrompt("Inventory Full! Clear 1 slot to cook food.", 2.0f);
            return false;
        }

        if (!Inventory.Instance.RemoveItem(rawItem, 1))
        {
            Inventory.Instance.RemoveItem(cookedItem, added);
            return false;
        }

        AshboundAudioManager.PlayIgniteFireSound();
        UIManager.Instance?.ShowTemporaryPrompt($"Cooked {cookedItem.itemName} over the Campfire!", 2.2f);
        Debug.Log($"[Campfire] Cooked {rawItem.itemId} -> {cookedItem.itemId}");
        return true;
    }

    void ApplyLevelConfig(int level)
    {
        maxFuel = 120f;
        burnRate = 0.14f;
        maxLightRadius = 24f;
        lightRadius = maxLightRadius;
        currentFuel = Mathf.Clamp(currentFuel, 0f, maxFuel);
    }

    void SetupDefaultLevelConfigs()
    {
        levelConfigs = new List<CampfireLevelConfig>
        {
            new CampfireLevelConfig
            {
                level = 1,
                maxFuel = 120f,
                burnRatePerMinute = 8.4f,
                protectionRadius = 24f,
                upgradeCosts = new List<LevelUpgradeCost>()
            }
        };
    }

    // --- Interaction Prompts ---
    public string GetInteractionPrompt()
    {
        if (!isBurning)
        {
            ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
            bool hasLighter = lighterItem != null && Inventory.Instance != null && Inventory.Instance.HasItem(lighterItem, 1);

            if (currentFuel < 10f && Inventory.Instance != null)
            {
                var fuels = Inventory.Instance.GetFuelSlots();
                if ((fuels != null && fuels.Count > 0) || Inventory.Instance.HasWood(1))
                    return "[E] Load Fuel first (Needs 10+ Fuel before Lighter)";
                return "Extinguished! Add Wood/Sticks & use a Lighter";
            }

            if (hasLighter)
                return "[E] Strike Lighter to Ignite Campfire (Consumes Lighter)";

            return "Campfire EXTINGUISHED! Needs a Lighter to ignite";
        }

        if (Inventory.Instance != null)
        {
            ItemData active = Inventory.Instance.GetActiveHotbarItem();
            if (active != null && TryFindCookableFood(Inventory.Instance, out ItemData heldRaw, out ItemData heldCooked) && heldRaw == active)
            {
                return $"[E] Cook {heldRaw.itemName} (-> {heldCooked.itemName})";
            }

            var fuels = Inventory.Instance.GetFuelSlots();
            if (fuels != null && fuels.Count > 0)
            {
                ItemData bestFuel = fuels[0].item;
                return $"[E] Add Fuel ({bestFuel.itemName} +{bestFuel.fuelValue})";
            }
            if (Inventory.Instance.HasWood(1))
            {
                return "[E] Add Fuel (1 Wood +15)";
            }
        }
        return "Need Fuel (Wood, Leaves, Sticks, Coal)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (Inventory.Instance == null) return;

        // If extinguished: load fuel until >=10f, then require a single-use Lighter to ignite!
        if (!isBurning)
        {
            if (currentFuel < 10f)
            {
                var preFuels = Inventory.Instance.GetFuelSlots();
                if (preFuels != null && preFuels.Count > 0)
                {
                    ItemData f = preFuels[0].item;
                    if (Inventory.Instance.RemoveItem(f, 1))
                    {
                        AddFuel(f.fuelValue);
                        return;
                    }
                }
                else if (Inventory.Instance.HasWood(1))
                {
                    Inventory.Instance.RemoveWood(1);
                    AddFuel(15f);
                    return;
                }
            }

            TryIgniteWithLighter(Inventory.Instance);
            return;
        }

        // If holding raw cookable meat/fish in active hotbar slot, cook directly on [E]
        ItemData active = Inventory.Instance.GetActiveHotbarItem();
        if (active != null && TryFindCookableFood(Inventory.Instance, out ItemData rawItem, out _) && rawItem == active)
        {
            TryCookOneOnCampfire();
            return;
        }

        var fuels = Inventory.Instance.GetFuelSlots();
        if (fuels != null && fuels.Count > 0)
        {
            ItemData fuelItem = fuels[0].item;
            if (Inventory.Instance.RemoveItem(fuelItem, 1))
            {
                if (!NetworkGameBridge.IsAuthority && NetworkWorldState.Instance != null)
                {
                    NetworkWorldState.Instance.RequestAddFuelServerRpc(fuelItem.fuelValue);
                }
                else
                {
                    AddFuel(fuelItem.fuelValue);
                }
                Debug.Log($"[Campfire] Added {fuelItem.itemName} (+{fuelItem.fuelValue} fuel). Fuel: {currentFuel:F1}/{maxFuel:F1}");
                return;
            }
        }

        if (Inventory.Instance.HasWood(1))
        {
            Inventory.Instance.RemoveWood(1);
            if (!NetworkGameBridge.IsAuthority && NetworkWorldState.Instance != null)
            {
                NetworkWorldState.Instance.RequestAddFuelServerRpc(15f);
            }
            else
            {
                AddFuel(15f);
            }
            Debug.Log($"[Campfire] Added wood (+15 fuel). Fuel: {currentFuel:F1}/{maxFuel:F1}");
        }
    }

    public string GetUpgradePrompt()
    {
        if (!isBurning)
        {
            return "[F] Pack Extinguished Campfire onto Back";
        }
        if (Inventory.Instance != null && TryFindCookableFood(Inventory.Instance, out ItemData rawItem, out ItemData cookedItem))
        {
            return $"[F] Cook {rawItem.itemName} (-> {cookedItem.itemName})";
        }
        return "";
    }

    // --- Developer Context Menu Shortcuts ---
    [ContextMenu("Debug: Add 50 Fuel")]
    public void DebugAddFuel()
    {
        AddFuel(50f);
    }

    [ContextMenu("Debug: Drop to 25% (Warning 30)")]
    public void DebugDropTo25()
    {
        currentFuel = maxFuel * 0.25f;
        EvaluateAlertState();
    }

    [ContextMenu("Debug: Drop to 15% (Warning 20)")]
    public void DebugDropTo15()
    {
        currentFuel = maxFuel * 0.15f;
        EvaluateAlertState();
    }

    [ContextMenu("Debug: Drop to 5% (Critical 10)")]
    public void DebugDropTo5()
    {
        currentFuel = maxFuel * 0.05f;
        EvaluateAlertState();
    }

    [ContextMenu("Debug: Upgrade Level")]
    public void DebugUpgradeLevel()
    {
        if (currentLevel < levelConfigs.Count)
        {
            currentLevel++;
            ApplyLevelConfig(currentLevel);
            OnCampfireUpgraded?.Invoke(currentLevel);
        }
    }
}
