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
        RefreshCampfireAndLighters();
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
            clockText.text = $"DAY {day} - {(DayNightCycle.Instance.isDaytime ? "DAYLIGHT" : "NIGHT")}";
        }
    }

    private void HandleTimeUpdated(float normalized, string formatted)
    {
        if (clockText == null || DayNightCycle.Instance == null) return;
        string phaseIcon = DayNightCycle.Instance.isDaytime ? "☼" : "☾";
        clockText.text = $"DAY {DayNightCycle.Instance.currentDay}  •  {formatted} {phaseIcon}";
    }

    private void RefreshCampfireAndLighters()
    {
        Campfire fire = Campfire.Instance ?? (Campfire.AllCampfires.Count > 0 ? Campfire.AllCampfires[0] : null);

        if (clockText != null && DayNightCycle.Instance != null)
        {
            float virtualHours = (6f + DayNightCycle.Instance.NormalizedTime * 24f) % 24f;
            int hours = Mathf.FloorToInt(virtualHours);
            int minutes = Mathf.FloorToInt((virtualHours - hours) * 60f);
            string icon = DayNightCycle.Instance.isDaytime ? "☼" : "☾";
            clockText.text = $"DAY {DayNightCycle.Instance.currentDay}  •  {hours:00}:{minutes:00}  {icon}";
        }

        // Campfire Ember Gauge (hidden cleanly when unbuilt so zero fake stuck 08:20 orange bars appear!)
        if (fireText != null && fireFillBar != null)
        {
            Transform barBgTr = fireFillBar.transform.parent;
            if (fire == null)
            {
                if (barBgTr != null) barBgTr.gameObject.SetActive(false);
                fireText.text = "Fire: Not Built";
                fireText.color = new Color(0.75f, 0.78f, 0.85f);
            }
            else
            {
                if (barBgTr != null) barBgTr.gameObject.SetActive(true);
                float pct = fire.isBurning ? Mathf.Clamp01(fire.FuelPercentage) : 0f;
                fireFillBar.fillAmount = pct;
                if (!fire.isBurning)
                {
                    fireText.text = "Fire: Unlit";
                    fireText.color = new Color(1f, 0.42f, 0.38f);
                    fireFillBar.color = new Color(0.65f, 0.20f, 0.18f);
                }
                else
                {
                    fireText.text = pct <= 0.15f ? $"Fire Low: {pct * 100f:F0}%!" : $"Fire: {pct * 100f:F0}%";
                    fireText.color = pct <= 0.15f ? new Color(1f, 0.55f, 0.25f) : new Color(0.98f, 0.88f, 0.65f);
                    fireFillBar.color = pct <= 0.15f ? new Color(1f, 0.35f, 0.12f) : new Color(0.96f, 0.62f, 0.18f);
                }
            }
        }

        // Lighter Counter
        if (lighterText != null && Inventory.Instance != null)
        {
            ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
            int count = lighterItem != null ? Inventory.Instance.GetTotalItemCount(lighterItem) : 0;
            bool hasPack = PlayerStats.LocalPlayer != null && PlayerStats.LocalPlayer.hasPackedCampfireState;
            lighterText.text = hasPack ? $"Lighters: {count}/3  (Fire Packed)" : $"Lighters: {count}/3";
        }

        // Sync live Thirst bar in Top-Left Vitals alongside Health, Hunger & Stamina
        if (waterFillBar != null && PlayerStats.LocalPlayer != null)
        {
            float wpct = Mathf.Clamp01(PlayerStats.LocalPlayer.currentThirst / Mathf.Max(1f, PlayerStats.LocalPlayer.maxThirst));
            waterFillBar.fillAmount = wpct;
            if (waterText != null)
            {
                waterText.text = $"{Mathf.RoundToInt(wpct * 100f)}%";
            }
        }

        // Sync numeric % badges on all legacy vital bars if created
        SyncVitalPercentText();

        // Quest Card initialization + dynamic story progression tracking when hints are enabled
        if (AshboundGameModeManager.AreHintsEnabled && UIManager.Instance != null)
        {
            UpdateLiveStoryQuest();
            if (UIManager.Instance.questTitleText != null && UIManager.Instance.questTitleText.transform.parent != null)
            {
                RectTransform qrt = UIManager.Instance.questTitleText.transform.parent.GetComponent<RectTransform>();
                if (qrt != null)
                {
                    qrt.anchorMin = new Vector2(1f, 1f);
                    qrt.anchorMax = new Vector2(1f, 1f);
                    qrt.pivot = new Vector2(1f, 1f);
                    qrt.sizeDelta = new Vector2(360f, 114f);
                    qrt.anchoredPosition = new Vector2(-18f, -112f);
                }
                RectTransform tRt = UIManager.Instance.questTitleText.rectTransform;
                tRt.anchorMin = new Vector2(0f, 1f);
                tRt.anchorMax = new Vector2(1f, 1f);
                tRt.pivot = new Vector2(0.5f, 1f);
                tRt.anchoredPosition = new Vector2(0f, -10f);
                tRt.sizeDelta = new Vector2(-24f, 24f);
                UIManager.Instance.questTitleText.alignment = TextAnchor.UpperLeft;
                UIManager.Instance.questTitleText.fontSize = 14;
                UIManager.Instance.questTitleText.fontStyle = FontStyle.Bold;

                if (UIManager.Instance.questDescText != null)
                {
                    RectTransform dRt = UIManager.Instance.questDescText.rectTransform;
                    dRt.anchorMin = new Vector2(0f, 1f);
                    dRt.anchorMax = new Vector2(1f, 1f);
                    dRt.pivot = new Vector2(0.5f, 1f);
                    dRt.anchoredPosition = new Vector2(0f, -38f);
                    dRt.sizeDelta = new Vector2(-24f, 68f);
                    UIManager.Instance.questDescText.alignment = TextAnchor.UpperLeft;
                    UIManager.Instance.questDescText.horizontalOverflow = HorizontalWrapMode.Wrap;
                    UIManager.Instance.questDescText.verticalOverflow = VerticalWrapMode.Overflow;
                    UIManager.Instance.questDescText.resizeTextForBestFit = false;
                    UIManager.Instance.questDescText.fontSize = 12;
                }
            }
        }
        else if (!AshboundGameModeManager.AreHintsEnabled && UIManager.Instance != null)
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

    private void SyncVitalPercentText()
    {
        if (PlayerStats.LocalPlayer == null) return;
        var ps = PlayerStats.LocalPlayer;
        if (hpValTxt != null) hpValTxt.text = $"{Mathf.RoundToInt((ps.currentHealth / Mathf.Max(1f, ps.maxHealth)) * 100f)}%";
        if (hungerValTxt != null) hungerValTxt.text = $"{Mathf.RoundToInt((ps.currentHunger / Mathf.Max(1f, ps.maxHunger)) * 100f)}%";
        if (stamValTxt != null) stamValTxt.text = $"{Mathf.RoundToInt((ps.currentStamina / Mathf.Max(1f, ps.maxStamina)) * 100f)}%";
    }

    private Text hpValTxt, hungerValTxt, stamValTxt;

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

        hudRoot = new GameObject("CleanHUDRoot", typeof(RectTransform));
        hudRoot.transform.SetParent(canvasGo.transform, false);
        RectTransform rootRt = hudRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // 1. Clean SINGLE Top-Center Day & Clock Pill (replaces messy orange 08:20 bar + yellow box + duplicate Day widget!)
        GameObject topPill = new GameObject("TopCenterClockPill", typeof(RectTransform));
        topPill.transform.SetParent(hudRoot.transform, false);
        RectTransform tpRt = topPill.GetComponent<RectTransform>();
        tpRt.anchorMin = new Vector2(0.5f, 1f);
        tpRt.anchorMax = new Vector2(0.5f, 1f);
        tpRt.pivot = new Vector2(0.5f, 1f);
        tpRt.anchoredPosition = new Vector2(0f, -16f);
        tpRt.sizeDelta = new Vector2(236f, 40f);
        AshboundUITheme.StyleGlassPanel(topPill, AshboundUITheme.PanelGlass, AshboundUITheme.BorderSubtle, 1.0f);

        clockText = AddLabel(topPill.transform, uiFont, "ClockTxt", Vector2.zero, new Vector2(216f, 28f),
            "DAY 1  •  06:00  ☼", 14, FontStyle.Bold, AshboundUITheme.TextPrimary);
        clockText.alignment = TextAnchor.MiddleCenter;

        // 2. Compact Clean Top-Right Card (ONLY Lighters + Fire Status — zero clutter, zero overlap with QuestCard below!)
        GameObject rightCard = new GameObject("TopRightTelemetryCard", typeof(RectTransform));
        rightCard.transform.SetParent(hudRoot.transform, false);
        RectTransform rt = rightCard.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-18f, -18f);
        rt.sizeDelta = new Vector2(252f, 78f);
        AshboundUITheme.StyleGlassPanel(rightCard, AshboundUITheme.PanelGlass, AshboundUITheme.BorderSubtle, 1.0f);

        lighterText = AddLabel(rightCard.transform, uiFont, "LighterTxt", new Vector2(0f, 18f), new Vector2(226f, 22f),
            "Lighters: 0/3", 14, FontStyle.Bold, AshboundUITheme.EmberGold);
        fireText = AddLabel(rightCard.transform, uiFont, "FireTxt", new Vector2(0f, -6f), new Vector2(226f, 20f),
            "Fire: Not Built", 12, FontStyle.Bold, new Color(0.75f, 0.78f, 0.85f));

        GameObject barBg = new GameObject("FireBarBG", typeof(RectTransform), typeof(Image));
        barBg.transform.SetParent(rightCard.transform, false);
        RectTransform brt = barBg.GetComponent<RectTransform>();
        brt.anchoredPosition = new Vector2(0f, -24f);
        brt.sizeDelta = new Vector2(224f, 8f);
        barBg.GetComponent<Image>().color = new Color(0.14f, 0.17f, 0.23f, 0.95f);

        GameObject barFill = new GameObject("FireBarFill", typeof(RectTransform), typeof(Image));
        barFill.transform.SetParent(barBg.transform, false);
        RectTransform frt = barFill.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
        fireFillBar = barFill.GetComponent<Image>();
        fireFillBar.sprite = AshboundUITheme.GetPillSprite();
        fireFillBar.type = Image.Type.Filled;
        fireFillBar.fillMethod = Image.FillMethod.Horizontal;
        fireFillBar.color = AshboundUITheme.EmberGold;
        barBg.SetActive(false);

        RefreshDynamicControlHints();
    }

    public void ApplyModernThemeToLegacyUIManager()
    {
        if (legacyThemeApplied || UIManager.Instance == null) return;
        legacyThemeApplied = true;
        UIManager um = UIManager.Instance;

        // 1. Hide messy legacy TopCenter_Widgets (fake orange 08:20 campfire oval, yellow icon, duplicate Day_Widget)
        GameObject oldTopCenter = GameObject.Find("TopCenter_Widgets");
        if (oldTopCenter != null) oldTopCenter.SetActive(false);

        // 2. Clean up Top-Left Vitals_Group: crisp non-sliced bars, valid labels (HP / FOOD / WATER / STAM), and working 4th Water/Thirst bar!
        GameObject vitalsGroup = GameObject.Find("Vitals_Group");
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 14);
        if (vitalsGroup != null)
        {
            RectTransform vgRt = vitalsGroup.GetComponent<RectTransform>();
            if (vgRt != null)
            {
                vgRt.anchoredPosition = new Vector2(22f, -18f);
                vgRt.sizeDelta = new Vector2(290f, 136f);
            }
            VerticalLayoutGroup vlg = vitalsGroup.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) vlg.spacing = 6f;

            ConfigureCleanVitalRow(vitalsGroup.transform.Find("HealthRow"), um.healthSlider, uiFont, "HP", new Color(0.86f, 0.24f, 0.24f), out hpValTxt);
            ConfigureCleanVitalRow(vitalsGroup.transform.Find("HungerRow"), um.hungerSlider, uiFont, "FOOD", new Color(0.92f, 0.56f, 0.16f), out hungerValTxt);

            // Insert 4th Thirst / Water bar cleanly right beside Hunger & Stamina (before StaminaRow)
            Transform existingWater = vitalsGroup.transform.Find("ThirstRow");
            if (existingWater == null)
            {
                GameObject wRow = CreateCleanVitalRow(vitalsGroup.transform, "ThirstRow", uiFont, "WATER", AshboundUITheme.FrostCyan, out Slider tSlider, out waterFillBar, out waterText);
                Transform stamRow = vitalsGroup.transform.Find("StaminaRow");
                if (stamRow != null) wRow.transform.SetSiblingIndex(stamRow.GetSiblingIndex());
                um.thirstSlider = tSlider;
            }

            ConfigureCleanVitalRow(vitalsGroup.transform.Find("StaminaRow"), um.staminaSlider, uiFont, "STAM", new Color(0.24f, 0.80f, 0.48f), out stamValTxt);
        }

        StyleModalHierarchy(um.inventoryModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.pauseModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.settingsModal, AshboundUITheme.BorderSubtle);
        StyleModalHierarchy(um.survivalBookModal, AshboundUITheme.BorderGold);
        StyleModalHierarchy(um.deathModal, AshboundUITheme.CrimsonDanger);
        StyleModalHierarchy(um.downedPanel, AshboundUITheme.EmberFlame);
        StyleModalHierarchy(um.victoryPanel, AshboundUITheme.EmberGold);

        if (um.hotbarContainer != null) StyleSlotGrid(um.hotbarContainer);
        if (um.inventorySlotsContainer != null) StyleSlotGrid(um.inventorySlotsContainer);

        // Add clean Solo vs Co-Op pause status badge cleanly ABOVE Pause_Panel (zero overlap!)
        if (um.pauseModal != null && um.pauseModal.transform.Find("ModeStatusBanner") == null)
        {
            bool online = NetworkGameBridge.IsOnlineSession;
            Text badge = AddLabel(um.pauseModal.transform, uiFont, "ModeStatusBanner", new Vector2(0f, 250f), new Vector2(360f, 28f),
                online ? "CO-OP LIVE SESSION" : "PAUSED  •  TIME FROZEN",
                13, FontStyle.Bold, online ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberGold);
            badge.alignment = TextAnchor.MiddleCenter;
            AshboundUITheme.StyleModernText(badge);
        }
    }

    private static void ConfigureCleanVitalRow(Transform row, Slider slider, Font font, string labelText, Color barColor, out Text pctTxt)
    {
        pctTxt = null;
        if (row == null) return;
        EnsureRowContrastPill(row);
        Transform iconTr = row.Find("Icon");
        if (iconTr != null)
        {
            Text it = iconTr.GetComponent<Text>();
            if (it != null)
            {
                it.text = labelText;
                it.fontSize = 11;
                it.fontStyle = FontStyle.Bold;
                it.color = barColor;
                it.alignment = TextAnchor.MiddleLeft;
                AshboundUITheme.StyleModernText(it);
                RectTransform irt = it.GetComponent<RectTransform>();
                irt.sizeDelta = new Vector2(48f, 22f);
            }
        }
        if (slider != null)
        {
            slider.minValue = 0f;
            slider.maxValue = 1f;
            Image bg = slider.GetComponent<Image>() ?? slider.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = AshboundUITheme.GetRoundedCardSprite();
                bg.type = Image.Type.Sliced;
                bg.color = new Color(0.10f, 0.13f, 0.18f, 0.90f);
            }
            if (slider.fillRect != null)
            {
                Image fi = slider.fillRect.GetComponent<Image>();
                if (fi != null)
                {
                    // Simple non-sliced rect fill prevents pill stretching/collapse when low!
                    fi.sprite = null;
                    fi.type = Image.Type.Simple;
                    fi.color = barColor;
                }
            }
            Transform pctTr = slider.transform.Find("PctLabel");
            if (pctTr == null)
            {
                pctTxt = AddLabel(slider.transform, font, "PctLabel", Vector2.zero, new Vector2(190f, 20f), "100%", 11, FontStyle.Bold, Color.white);
                pctTxt.alignment = TextAnchor.MiddleRight;
                AshboundUITheme.StyleModernText(pctTxt);
            }
            else
            {
                pctTxt = pctTr.GetComponent<Text>();
            }
        }
    }

    private static GameObject CreateCleanVitalRow(Transform parent, string name, Font font, string badge, Color barColor, out Slider slider, out Image fillImg, out Text pctTxt)
    {
        GameObject row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 28f);
        EnsureRowContrastPill(row.transform);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.padding = new RectOffset(8, 6, 3, 3);
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        Text ic = AddLabel(row.transform, font, "Icon", Vector2.zero, new Vector2(48f, 22f), badge, 11, FontStyle.Bold, barColor);
        ic.alignment = TextAnchor.MiddleLeft;
        AshboundUITheme.StyleModernText(ic);

        GameObject sliderObj = new GameObject("Bar", typeof(RectTransform));
        sliderObj.transform.SetParent(row.transform, false);
        sliderObj.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 20f);
        slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgr = bgObj.GetComponent<RectTransform>();
        bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.sizeDelta = Vector2.zero;
        Image bgi = bgObj.GetComponent<Image>();
        bgi.sprite = AshboundUITheme.GetRoundedCardSprite();
        bgi.type = Image.Type.Sliced;
        bgi.color = new Color(0.10f, 0.13f, 0.18f, 0.90f);

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(sliderObj.transform, false);
        RectTransform frt = fillObj.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.sizeDelta = Vector2.zero;
        fillImg = fillObj.GetComponent<Image>();
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.color = barColor;
        slider.targetGraphic = bgi;
        slider.fillRect = frt;

        pctTxt = AddLabel(sliderObj.transform, font, "PctLabel", Vector2.zero, new Vector2(190f, 20f), "100%", 11, FontStyle.Bold, Color.white);
        pctTxt.alignment = TextAnchor.MiddleRight;
        AshboundUITheme.StyleModernText(pctTxt);
        return row;
    }

    private static void EnsureRowContrastPill(Transform row)
    {
        if (row == null) return;
        Image pill = row.GetComponent<Image>() ?? row.gameObject.AddComponent<Image>();
        pill.sprite = AshboundUITheme.GetRoundedCardSprite();
        pill.type = Image.Type.Sliced;
        pill.color = new Color(0.06f, 0.08f, 0.12f, 0.62f);
        pill.raycastTarget = false;
        HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null) hlg.padding = new RectOffset(8, 6, 3, 3);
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

    private string lastQuestKey = "";

    private void UpdateLiveStoryQuest()
    {
        UIManager um = UIManager.Instance;
        if (um == null || Inventory.Instance == null) return;

        var ship = BuildableEscapeShip.Instance;
        if (ship != null && ship.isCompleted)
        {
            SetQuestIfChanged("ch6_sail", "Final: Sail Escape Ship", "The Escape Ship is ready! Press [E] at Arctic Cove to sail to freedom.");
            return;
        }

        bool hasC1 = (ship != null && ship.hasCore1) || HasItemOrDiscovered("ship_core_1");
        bool hasC2 = (ship != null && ship.hasCore2) || HasItemOrDiscovered("ship_core_2");
        bool hasC3 = (ship != null && ship.hasCore3) || HasItemOrDiscovered("ship_core_3");
        bool hasC4 = (ship != null && ship.hasCore4) || HasItemOrDiscovered("ship_core_4");
        int count = (hasC1 ? 1 : 0) + (hasC2 ? 1 : 0) + (hasC3 ? 1 : 0) + (hasC4 ? 1 : 0);

        if (count >= 4)
        {
            SetQuestIfChanged("ch6_build", "Escape Ship (4/4 Cores)", "Bring Cores #1-#4, Half-Logs, Rope & Iron Nails to Northern Arctic Cove [E]!");
            return;
        }

        if (!hasC1)
        {
            bool hasLighter = Inventory.Instance.GetTotalItemCount(AshboundAssetRegistry.GetItem("lighter")) > 0 || AshboundDiscoveryManager.HasDiscovered("wood");
            if (!Campfire.IsAnyCampfireBurning && !hasLighter)
                SetQuestIfChanged("ch1_wreck", "Ch 1: Washed Ashore", "Search the Wreck Chest [E] for Lighter #1, chop Wood & light a Campfire.");
            else
                SetQuestIfChanged("ch2_core1", $"Ch 2: Heartwood Core ({count}/4)", "Break/dig Home Caves for Iron, Crop Seeds & Ship Core #1 (South Peaks).");
        }
        else if (!hasC2)
        {
            SetQuestIfChanged("ch3_core2", $"Ch 3: Desert Core ({count}/4)", "Rebuild NE Bridge (Half-Logs + Rope) & recover Solar Core #2 on Desert Ridge.");
        }
        else if (!hasC4)
        {
            SetQuestIfChanged("ch4_core4", $"Ch 4: Obsidian Core ({count}/4)", "Cross SE Volcanic Piers to Cave #4 and claim the Obsidian Thermal Core #4.");
        }
        else if (!hasC3)
        {
            SetQuestIfChanged("ch5_core3", $"Ch 5: Arctic Rune Vault ({count}/4)", "Cross NW Arctic Bridge & solve Flame -> Frost -> Sun in Cave #3 for Core #3.");
        }
    }

    private void SetQuestIfChanged(string key, string title, string desc)
    {
        if (lastQuestKey == key && UIManager.Instance.questTitleText != null && !string.IsNullOrWhiteSpace(UIManager.Instance.questTitleText.text))
            return;
        lastQuestKey = key;
        UIManager.Instance?.SetQuest(title, desc);
    }

    private static bool HasItemOrDiscovered(string itemId)
    {
        ItemData it = AshboundAssetRegistry.GetItem(itemId);
        return it != null && Inventory.Instance != null && Inventory.Instance.GetTotalItemCount(it) > 0;
    }
}
