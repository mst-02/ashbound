using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Stylized top-right HUD telemetry strip for Ashbound (Step 7.3.2):
/// Displays live Day & Clock, Sacred Campfire Ember/Fuel gauge, Lighter count (X/3),
/// and clean keybind hints without cluttering existing Health/Stamina/Hotbar panels.
/// </summary>
public class AshboundHUDPolish : MonoBehaviour
{
    public static AshboundHUDPolish Instance { get; private set; }

    private GameObject hudRoot;
    private Text clockText;
    private Text fireText;
    private Image fireFillBar;
    private Text waterText;
    private Image waterFillBar;
    private Text lighterText;
    private Text sessionBadgeText;
    private float nextPollTime = 0f;
    private bool legacyThemeApplied = false;
    private int lastHotbarIdx = -1;

    public static void EnsureCreatedRuntime()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu") return;
        if (Instance != null) return;

        AshboundHUDPolish existing = FindAnyObjectByType<AshboundHUDPolish>();
        if (existing != null)
        {
            Instance = existing;
            return;
        }
        GameObject host = new GameObject("AshboundHUDPolish");
        host.AddComponent<AshboundHUDPolish>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildHUD();
    }

    private void Start()
    {
        ApplyModernThemeToLegacyUIManager();
    }

    private Text hintsText;

    private void OnEnable()
    {
        DayNightCycle.OnTimeUpdated += HandleTimeUpdated;
        DayNightCycle.OnDayChanged += HandleDayChanged;
        AshboundInput.OnSettingsChanged += RefreshDynamicControlHints;
    }

    private void OnDisable()
    {
        DayNightCycle.OnTimeUpdated -= HandleTimeUpdated;
        DayNightCycle.OnDayChanged -= HandleDayChanged;
        AshboundInput.OnSettingsChanged -= RefreshDynamicControlHints;
    }

    private void RefreshDynamicControlHints()
    {
        if (hintsText == null) return;
        string cam = AshboundInput.GetKeyLabel(GameAction.CameraToggle);
        string cr = AshboundInput.GetKeyLabel(GameAction.Crouch);
        if (AshboundGameModeManager.AreHintsEnabled)
        {
            string bag = AshboundInput.GetKeyLabel(GameAction.Inventory);
            string bk = AshboundInput.GetKeyLabel(GameAction.Book);
            string mp = AshboundInput.GetKeyLabel(GameAction.Map);
            hintsText.text = $"[{bag}] Bag  [{bk}] Book  [{mp}] Map  [{cam}] Cam  [{cr}] Crouch";
        }
        else
        {
            hintsText.text = $"[{cam}] Camera   [{cr}] Crouch";
        }
    }

    private void Update()
    {
        if (hudRoot == null) return;
        bool hideOnMenuOrModal = SceneManager.GetActiveScene().name == "MainMenu";
        if (hudRoot.activeSelf == hideOnMenuOrModal) hudRoot.SetActive(!hideOnMenuOrModal);
        if (hideOnMenuOrModal) return;

        if (Time.unscaledTime >= nextPollTime)
        {
            nextPollTime = Time.unscaledTime + 0.25f;
            RefreshCampfireAndLighters();
        }

        // Tactile hotbar slot selection punch
        if (Inventory.Instance != null && UIManager.Instance != null && UIManager.Instance.hotbarContainer != null)
        {
            int idx = Inventory.Instance.activeHotbarIndex;
            if (idx != lastHotbarIdx)
            {
                lastHotbarIdx = idx;
                Transform container = UIManager.Instance.hotbarContainer;
                if (idx >= 0 && idx < container.childCount)
                {
                    AshboundUITheme.PlayPanelOpenPop(this, container.GetChild(idx));
                }
            }
        }
    }

    private void HandleDayChanged(int day)
    {
        if (clockText != null && DayNightCycle.Instance != null)
        {
            clockText.text = $"DAY {day}  •  {(DayNightCycle.Instance.isDaytime ? "☀️ DAY" : "🌙 NIGHT")}";
        }
    }

    private void HandleTimeUpdated(float normalized, string formatted)
    {
        if (clockText == null || DayNightCycle.Instance == null) return;
        string phaseIcon = DayNightCycle.Instance.isDaytime ? "☀️" : "🌙";
        clockText.text = $"DAY {DayNightCycle.Instance.currentDay}  •  {formatted} {phaseIcon}";
    }

    private void RefreshCampfireAndLighters()
    {
        // Campfire Ember Gauge (handles unbuilt start gracefully)
        Campfire fire = Campfire.Instance ?? (Campfire.AllCampfires.Count > 0 ? Campfire.AllCampfires[0] : null);
        if (fireText != null && fireFillBar != null)
        {
            if (fire == null)
            {
                fireFillBar.fillAmount = 0f;
                fireText.text = "🔥 Fire: NOT BUILT";
                fireText.color = new Color(0.75f, 0.78f, 0.85f);
                fireFillBar.color = new Color(0.32f, 0.34f, 0.40f);
            }
            else
            {
                float pct = fire.isBurning ? Mathf.Clamp01(fire.FuelPercentage) : 0f;
                fireFillBar.fillAmount = pct;
                if (!fire.isBurning)
                {
                    fireText.text = "🔥 Fire: UNLIT";
                    fireText.color = new Color(1f, 0.42f, 0.38f);
                    fireFillBar.color = new Color(0.65f, 0.20f, 0.18f);
                }
                else if (pct <= 0.15f)
                {
                    fireText.text = $"🔥 Embers: {pct * 100f:F0}%!";
                    fireText.color = new Color(1f, 0.55f, 0.25f);
                    fireFillBar.color = new Color(1f, 0.35f, 0.12f);
                }
                else
                {
                    fireText.text = $"🔥 Fire: {pct * 100f:F0}%";
                    fireText.color = new Color(0.98f, 0.88f, 0.65f);
                    fireFillBar.color = new Color(0.96f, 0.62f, 0.18f);
                }
            }
        }

        // Hydration Gauge
        if (waterText != null && waterFillBar != null && PlayerStats.LocalPlayer != null)
        {
            float wpct = Mathf.Clamp01(PlayerStats.LocalPlayer.currentThirst / Mathf.Max(1f, PlayerStats.LocalPlayer.maxThirst));
            waterFillBar.fillAmount = wpct;
            waterText.text = wpct <= 0.25f ? $"💧 Thirst: {wpct * 100f:F0}%!" : $"💧 Water: {wpct * 100f:F0}%";
            waterText.color = wpct <= 0.25f ? new Color(1f, 0.42f, 0.35f) : AshboundUITheme.FrostCyan;
            waterFillBar.color = wpct <= 0.25f ? new Color(0.92f, 0.34f, 0.24f) : AshboundUITheme.FrostCyan;
        }

        // Lighter Counter & Co-Op Badge
        if (lighterText != null && Inventory.Instance != null)
        {
            ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
            int count = lighterItem != null ? Inventory.Instance.GetTotalItemCount(lighterItem) : 0;
            bool hasPack = PlayerStats.LocalPlayer != null && PlayerStats.LocalPlayer.hasPackedCampfireState;
            lighterText.text = hasPack ? $"🔥 Lighters: {count}/3  •  🎒 Fire Packed" : $"🔥 Lighters Held: {count}/3";
        }
        if (sessionBadgeText != null)
        {
            bool online = NetworkGameBridge.IsOnlineSession;
            string modeTag = AshboundGameModeManager.ModeDisplayName;
            sessionBadgeText.text = online ? $"ONLINE CO-OP  •  {modeTag}" : $"{modeTag}  •  [ESC] MENU";
            sessionBadgeText.color = AshboundGameModeManager.IsHardcore
                ? AshboundUITheme.CrimsonDanger
                : (online ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberGold);
        }

        // Position Quest Banner neatly below TopRightTelemetryCard so it NEVER overlaps!
        if (UIManager.Instance != null && UIManager.Instance.questTitleText != null && UIManager.Instance.questTitleText.transform.parent != null)
        {
            RectTransform qrt = UIManager.Instance.questTitleText.transform.parent.GetComponent<RectTransform>();
            if (qrt != null)
            {
                qrt.anchorMin = new Vector2(1f, 1f);
                qrt.anchorMax = new Vector2(1f, 1f);
                qrt.pivot = new Vector2(1f, 1f);
                qrt.anchoredPosition = new Vector2(-18f, -234f);
            }
        }

        // Enforce No-Hints mode cleanly by hiding Quest Banner / Hint Box in Survival & Hardcore
        if (!AshboundGameModeManager.AreHintsEnabled && UIManager.Instance != null)
        {
            if (UIManager.Instance.questTitleText != null)
            {
                UIManager.Instance.questTitleText.text = "";
                if (UIManager.Instance.questTitleText.transform.parent != null && UIManager.Instance.questTitleText.transform.parent.name.ToLower().Contains("quest"))
                    UIManager.Instance.questTitleText.transform.parent.gameObject.SetActive(false);
            }
            if (UIManager.Instance.questDescText != null) UIManager.Instance.questDescText.text = "";
        }
    }

    private void BuildHUD()
    {
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 15);

        GameObject canvasGo = new GameObject("Ashbound_PolishedHUDCanvas");
        canvasGo.transform.SetParent(transform, false);
        Canvas c = canvasGo.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 45;

        CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;

        hudRoot = new GameObject("TopRightTelemetryCard", typeof(RectTransform));
        hudRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = hudRoot.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-18f, -48f);
        rt.sizeDelta = new Vector2(272f, 174f);

        AshboundUITheme.StyleGlassPanel(hudRoot, AshboundUITheme.PanelGlass, AshboundUITheme.BorderSubtle, 1.0f);

        clockText = AddLabel(hudRoot.transform, uiFont, "ClockTxt", new Vector2(0f, 64f), new Vector2(246f, 24f),
            "DAY 1  •  06:00", 14, FontStyle.Bold, AshboundUITheme.TextPrimary);

        fireText = AddLabel(hudRoot.transform, uiFont, "FireTxt", new Vector2(0f, 40f), new Vector2(246f, 20f),
            "CAMPFIRE: 70%", 12, FontStyle.Bold, AshboundUITheme.EmberGold);

        // Campfire Gauge BG + Fill
        GameObject barBg = new GameObject("FireBarBG", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(hudRoot.transform, false);
        RectTransform brt = barBg.GetComponent<RectTransform>();
        brt.anchoredPosition = new Vector2(0f, 23f);
        brt.sizeDelta = new Vector2(244f, 9f);
        barBg.GetComponent<Image>().sprite = AshboundUITheme.GetPillSprite();
        barBg.GetComponent<Image>().type = Image.Type.Sliced;
        barBg.GetComponent<Image>().color = new Color(0.14f, 0.17f, 0.23f, 0.95f);

        GameObject barFill = new GameObject("FireBarFill", typeof(RectTransform), typeof(Image));
        barFill.transform.SetParent(barBg.transform, false);
        RectTransform frt = barFill.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero;
        frt.offsetMax = Vector2.zero;
        fireFillBar = barFill.GetComponent<Image>();
        fireFillBar.sprite = AshboundUITheme.GetPillSprite();
        fireFillBar.type = Image.Type.Filled;
        fireFillBar.fillMethod = Image.FillMethod.Horizontal;
        fireFillBar.fillAmount = 0.7f;
        fireFillBar.color = AshboundUITheme.EmberGold;

        // Hydration Gauge
        waterText = AddLabel(hudRoot.transform, uiFont, "WaterTxt", new Vector2(0f, 4f), new Vector2(246f, 20f),
            "💧 Water: 100%", 12, FontStyle.Bold, AshboundUITheme.FrostCyan);

        GameObject wBg = new GameObject("WaterBarBG", typeof(RectTransform), typeof(Image));
        wBg.transform.SetParent(hudRoot.transform, false);
        RectTransform wrt = wBg.GetComponent<RectTransform>();
        wrt.anchoredPosition = new Vector2(0f, -12f);
        wrt.sizeDelta = new Vector2(244f, 9f);
        wBg.GetComponent<Image>().sprite = AshboundUITheme.GetPillSprite();
        wBg.GetComponent<Image>().type = Image.Type.Sliced;
        wBg.GetComponent<Image>().color = new Color(0.14f, 0.17f, 0.23f, 0.95f);

        GameObject wFill = new GameObject("WaterBarFill", typeof(RectTransform), typeof(Image));
        wFill.transform.SetParent(wBg.transform, false);
        RectTransform wfrt = wFill.GetComponent<RectTransform>();
        wfrt.anchorMin = Vector2.zero;
        wfrt.anchorMax = Vector2.one;
        wfrt.offsetMin = Vector2.zero;
        wfrt.offsetMax = Vector2.zero;
        waterFillBar = wFill.GetComponent<Image>();
        waterFillBar.sprite = AshboundUITheme.GetPillSprite();
        waterFillBar.type = Image.Type.Filled;
        waterFillBar.fillMethod = Image.FillMethod.Horizontal;
        waterFillBar.fillAmount = 1f;
        waterFillBar.color = AshboundUITheme.FrostCyan;

        lighterText = AddLabel(hudRoot.transform, uiFont, "LighterTxt", new Vector2(0f, -33f), new Vector2(246f, 20f),
            "🔥 Lighters Held: 0/3", 13, FontStyle.Normal, AshboundUITheme.FrostCyan);

        sessionBadgeText = AddLabel(hudRoot.transform, uiFont, "SessionTxt", new Vector2(0f, -53f), new Vector2(246f, 18f),
            "SOLO  •  [ESC] Pause", 11, FontStyle.Bold, AshboundUITheme.EmberGold);

        hintsText = AddLabel(hudRoot.transform, uiFont, "HintsTxt", new Vector2(0f, -72f), new Vector2(252f, 18f),
            "", 10, FontStyle.Normal, AshboundUITheme.TextMuted);
        RefreshDynamicControlHints();
    }

    public void ApplyModernThemeToLegacyUIManager()
    {
        if (legacyThemeApplied || UIManager.Instance == null) return;
        legacyThemeApplied = true;
        UIManager um = UIManager.Instance;

        StyleModalHierarchy(um.inventoryModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.pauseModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.settingsModal, AshboundUITheme.BorderSubtle);
        StyleModalHierarchy(um.survivalBookModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.deathModal, AshboundUITheme.CrimsonDanger);
        StyleModalHierarchy(um.downedPanel, AshboundUITheme.EmberFlame);
        StyleModalHierarchy(um.victoryPanel, AshboundUITheme.EmberGold);

        if (um.hotbarContainer != null) StyleSlotGrid(um.hotbarContainer);
        if (um.inventorySlotsContainer != null) StyleSlotGrid(um.inventorySlotsContainer);

        AshboundUITheme.StyleSlider(um.healthSlider, new Color(0.84f, 0.24f, 0.24f));
        AshboundUITheme.StyleSlider(um.hungerSlider, new Color(0.90f, 0.56f, 0.16f));
        AshboundUITheme.StyleSlider(um.staminaSlider, new Color(0.24f, 0.78f, 0.48f));
        AshboundUITheme.StyleSlider(um.campfireSlider, AshboundUITheme.EmberGold);

        // Add clean Solo vs Co-Op pause status badge cleanly ABOVE Pause_Panel (zero overlap!)
        if (um.pauseModal != null && um.pauseModal.transform.Find("ModeStatusBanner") == null)
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 14);
            bool online = NetworkGameBridge.IsOnlineSession;
            Text badge = AddLabel(um.pauseModal.transform, f, "ModeStatusBanner", new Vector2(0f, 250f), new Vector2(360f, 28f),
                online ? "CO-OP LIVE SESSION" : "PAUSED  •  TIME FROZEN",
                13, FontStyle.Bold, online ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberGold);
            badge.alignment = TextAnchor.MiddleCenter;
            AshboundUITheme.StyleModernText(badge);
        }
    }

    private static void StyleModalHierarchy(GameObject modal, Color borderCol)
    {
        if (modal == null) return;
        AshboundUITheme.StyleGlassPanel(modal, AshboundUITheme.PanelGlass, borderCol, 1.5f);

        foreach (Image img in modal.GetComponentsInChildren<Image>(true))
        {
            if (img.gameObject == modal) continue;
            string n = img.gameObject.name.ToLowerInvariant();
            if (img.GetComponent<Button>() != null) continue;
            if (n.Contains("icon") || n.Contains("preview") || n.Contains("fill") || n.Contains("handle")) continue;
            if (n.Contains("panel") || n.Contains("card") || n.Contains("box") || n.Contains("container") || n.Contains("bg"))
            {
                AshboundUITheme.StyleGlassPanel(img.gameObject, AshboundUITheme.CardGlass, AshboundUITheme.BorderSubtle, 1.0f);
            }
        }

        foreach (Button btn in modal.GetComponentsInChildren<Button>(true))
        {
            string n = btn.gameObject.name.ToLowerInvariant();
            Color fill = n.Contains("quit") || n.Contains("close")
                ? new Color(0.46f, 0.18f, 0.18f)
                : (n.Contains("build") || n.Contains("resume") || n.Contains("respawn")
                    ? AshboundUITheme.EmberFlame
                    : new Color(0.18f, 0.22f, 0.30f));
            AshboundUITheme.StyleModernButton(btn, fill);
        }

        foreach (Text t in modal.GetComponentsInChildren<Text>(true))
        {
            AshboundUITheme.StyleModernText(t);
        }
    }

    private static void StyleSlotGrid(Transform container)
    {
        for (int i = 0; i < container.childCount; i++)
        {
            Transform slot = container.GetChild(i);
            AshboundUITheme.StyleGlassSlot(slot.gameObject, selected: false);
        }
    }

    private static Text AddLabel(Transform parent, Font font, string name, Vector2 pos, Vector2 size,
        string content, int fontSize, FontStyle style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.AddComponent<Text>();
        t.font = font;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleLeft;
        t.raycastTarget = false;
        return t;
    }
}
