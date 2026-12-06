using UnityEngine;
using UnityEngine.UI;

public enum IslandBiome
{
    Forest,
    Desert,
    Arctic,
    Volcanic,
    Ocean
}

/// <summary>
/// Manages strict Tri-Island Biome boundaries, Arctic Cold Temperature warmth mechanics,
/// and cross-biome species validation (Step 5.2.2 & 5.2.3).
/// </summary>
public class BiomeAtmosphereAndSurvival : MonoBehaviour
{
    public static BiomeAtmosphereAndSurvival Instance { get; private set; }

    private static readonly Vector2 HomeCenterXZ = new Vector2(70f, 70f);
    private static readonly Vector2 DesertCenterXZ = new Vector2(250f, 270f);
    private static readonly Vector2 ArcticCenterXZ = new Vector2(-150f, 270f);
    private static readonly Vector2 VolcanicCenterXZ = new Vector2(315f, -155f);

    [Header("Arctic Cold Mechanics")]
    public float maxWarmth = 100f;
    public float currentWarmth = 100f;
    public float coldDrainPerSecond = 3.4f;
    public float freezeDamagePerSecond = 2.6f;

    public IslandBiome CurrentPlayerBiome { get; private set; } = IslandBiome.Forest;
    public static float CurrentThirstMultiplier { get; private set; } = 1.0f;

    private Text warmthText;
    private GameObject warmthBadge;
    private float nextWarningTime = 0f;

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;
        if (Instance != null) return;
        BiomeAtmosphereAndSurvival existing = FindAnyObjectByType<BiomeAtmosphereAndSurvival>();
        if (existing != null)
        {
            Instance = existing;
            return;
        }
        GameObject host = new GameObject("BiomeAtmosphereAndSurvival");
        host.AddComponent<BiomeAtmosphereAndSurvival>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        currentWarmth = maxWarmth;
        BuildWarmthHUD();
    }

    private void Update()
    {
        PlayerStats ps = PlayerStats.LocalPlayer;
        if (ps == null || ps.lifeState == PlayerLifeState.Dead)
        {
            if (warmthBadge != null) warmthBadge.SetActive(false);
            return;
        }

        Vector3 pos = ps.transform.position;
        CurrentPlayerBiome = DetermineBiome(pos);

        if (CurrentPlayerBiome == IslandBiome.Volcanic)
        {
            CurrentThirstMultiplier = 3.2f;
            currentWarmth = Mathf.Min(maxWarmth, currentWarmth + 22f * Time.deltaTime);
            if (ps.currentThirst < 20f && Time.time >= nextWarningTime)
            {
                nextWarningTime = Time.time + 6.0f;
                UIManager.Instance?.ShowTemporaryPrompt("🔥 VOLCANIC HEAT! Dehydrating fast — eat Coconut/Cactus or cool down off-atoll!", 2.8f);
            }
        }
        else if (CurrentPlayerBiome == IslandBiome.Desert)
        {
            bool nearOasis = Vector2.Distance(new Vector2(pos.x, pos.z), DesertCenterXZ) <= 12f;
            CurrentThirstMultiplier = nearOasis ? 0.6f : 2.6f;
            currentWarmth = Mathf.Min(maxWarmth, currentWarmth + 20f * Time.deltaTime);
            if (ps.currentThirst < 20f && Time.time >= nextWarningTime)
            {
                nextWarningTime = Time.time + 6.0f;
                UIManager.Instance?.ShowTemporaryPrompt("☀️ DESERT HEAT! Drink at the central Oasis or eat Cactus Fruit!", 2.8f);
            }
        }
        else if (CurrentPlayerBiome == IslandBiome.Arctic)
        {
            CurrentThirstMultiplier = 0.85f;
            Campfire litFire = Campfire.FindNearestLitCampfire(pos, 18f);
            bool nearLitFire = litFire != null && Vector3.Distance(pos, litFire.transform.position) <= litFire.lightRadius;
            bool holdingLitTorch = PlayerCombat.IsLocalPlayerHoldingLitTorch;
            bool wearingColdGear = IsWearingColdProtection();

            if (nearLitFire)
            {
                currentWarmth = Mathf.Min(maxWarmth, currentWarmth + 24f * Time.deltaTime);
            }
            else if (holdingLitTorch)
            {
                currentWarmth = Mathf.Min(maxWarmth, currentWarmth + 2.0f * Time.deltaTime);
            }
            else
            {
                float drain = wearingColdGear ? coldDrainPerSecond * 0.25f : coldDrainPerSecond;
                currentWarmth = Mathf.Max(0f, currentWarmth - drain * Time.deltaTime);

                if (currentWarmth <= 0f)
                {
                    ps.ApplyEnvironmentalDamage(freezeDamagePerSecond * Time.deltaTime, "Arctic Freezing");
                    if (Time.time >= nextWarningTime)
                    {
                        nextWarningTime = Time.time + 5.0f;
                        UIManager.Instance?.ShowTemporaryPrompt("❄️ FREEZING! Light a Campfire, hold a Lit Torch, or wear a Fur Cloak!", 2.8f);
                    }
                }
            }
        }
        else
        {
            CurrentThirstMultiplier = 1.0f;
            currentWarmth = Mathf.Min(maxWarmth, currentWarmth + 18f * Time.deltaTime);
        }

        UpdateWarmthHUD();
        UpdateCaveDarkness(pos);
    }

    private void UpdateCaveDarkness(Vector3 pos)
    {
        bool insideCave = false;
        if (Physics.Raycast(pos + Vector3.up * 0.6f, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null)
            {
                string n = hit.collider.name.ToLowerInvariant();
                insideCave = n.Contains("cave_") || n.Contains("vault_");
            }
        }

        Light sun = RenderSettings.sun;
        if (insideCave)
        {
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, new Color(0.02f, 0.02f, 0.03f), Time.deltaTime * 6f);
            RenderSettings.ambientIntensity = Mathf.Lerp(RenderSettings.ambientIntensity, 0.04f, Time.deltaTime * 6f);
            if (sun != null) sun.intensity = Mathf.Lerp(sun.intensity, 0.02f, Time.deltaTime * 6f);
        }
        else
        {
            RenderSettings.ambientIntensity = Mathf.Lerp(RenderSettings.ambientIntensity, 1.0f, Time.deltaTime * 4f);
        }
    }

    public static IslandBiome DetermineBiome(Vector3 pos)
    {
        Vector2 xz = new Vector2(pos.x, pos.z);
        if (Vector2.Distance(xz, DesertCenterXZ) <= 105f) return IslandBiome.Desert;
        if (Vector2.Distance(xz, ArcticCenterXZ) <= 105f) return IslandBiome.Arctic;
        if (Vector2.Distance(xz, VolcanicCenterXZ) <= 88f) return IslandBiome.Volcanic;
        // Main Forest Island spans X[-80..140], Z[-80..145] -> check ground collider so Twin-Peak mountains never read as Ocean!
        if (pos.x >= -90f && pos.x <= 155f && pos.z >= -90f && pos.z <= 170f)
        {
            if (WorldDropHelper.TrySampleSolidGround(new Vector3(pos.x, Mathf.Max(pos.y + 4f, 95f), pos.z), null, out Vector3 ground) && ground.y > 0.55f)
            {
                return IslandBiome.Forest;
            }
        }
        if (Vector2.Distance(xz, new Vector2(36f, 36f)) <= 122f) return IslandBiome.Forest;
        return IslandBiome.Ocean;
    }

    public static bool IsCrossBiomeForbidden(BiomeCreatureKind kind, IslandBiome biome)
    {
        return kind switch
        {
            BiomeCreatureKind.Scorpion => biome != IslandBiome.Desert && biome != IslandBiome.Volcanic,
            BiomeCreatureKind.Penguin => biome != IslandBiome.Arctic,
            BiomeCreatureKind.PolarBear => biome != IslandBiome.Arctic,
            _ => false
        };
    }

    private static bool IsWearingColdProtection()
    {
        if (Inventory.Instance == null) return false;
        ItemData chest = Inventory.Instance.equippedChest;
        if (chest == null || string.IsNullOrEmpty(chest.itemId)) return false;
        string id = chest.itemId.ToLowerInvariant();
        return id.Contains("fur") || id.Contains("cloak") || id.Contains("arctic") || id.Contains("wool");
    }

    private void BuildWarmthHUD()
    {
        GameObject canvasGo = new GameObject("ArcticWarmthHUD");
        canvasGo.transform.SetParent(transform, false);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 40;

        warmthBadge = new GameObject("WarmthBadge", typeof(RectTransform));
        warmthBadge.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = warmthBadge.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(18f, -18f);
        rt.sizeDelta = new Vector2(210f, 34f);

        Image bg = warmthBadge.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.14f, 0.25f, 0.78f);

        GameObject txtGo = new GameObject("WarmthText", typeof(RectTransform));
        txtGo.transform.SetParent(warmthBadge.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(10f, 0f);
        trt.offsetMax = new Vector2(-10f, 0f);

        warmthText = txtGo.AddComponent<Text>();
        warmthText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        warmthText.fontSize = 15;
        warmthText.fontStyle = FontStyle.Bold;
        warmthText.alignment = TextAnchor.MiddleLeft;
        warmthText.color = new Color(0.72f, 0.92f, 1f);

        warmthBadge.SetActive(false);
    }

    private void UpdateWarmthHUD()
    {
        if (warmthBadge == null || warmthText == null) return;
        bool show = CurrentPlayerBiome == IslandBiome.Arctic || CurrentPlayerBiome == IslandBiome.Desert
            || CurrentPlayerBiome == IslandBiome.Volcanic || currentWarmth < 99f;
        warmthBadge.SetActive(show);
        if (!show) return;

        if (CurrentPlayerBiome == IslandBiome.Volcanic)
        {
            warmthText.text = "🔥 Volcanic Heat  (3.2x Thirst)";
            warmthText.color = new Color(1f, 0.58f, 0.24f);
        }
        else if (CurrentPlayerBiome == IslandBiome.Desert)
        {
            warmthText.text = "☀️ Desert Sun  (2.6x Thirst)";
            warmthText.color = new Color(1f, 0.82f, 0.36f);
        }
        else
        {
            warmthText.text = $"❄️ Warmth: {currentWarmth:F0}%";
            warmthText.color = currentWarmth <= 25f
                ? new Color(1f, 0.35f, 0.35f)
                : new Color(0.72f, 0.92f, 1f);
        }
    }
}
