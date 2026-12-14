using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shared, overlap-free 4-tab survival Settings UI component used by both Main Menu and Pause Menu:
/// - Gameplay (Sensitivity, Invert Y, FOV, Camera View, Head Bob, Hints, Crouch/Sprint Hold or Click)
/// - Audio (Master, SFX, Nature, Campfire, Mute)
/// - Controls (Full Key Remapping + Crouch Hold/Click toggle + Reset Defaults)
/// - Video (Low/Med/High/Ultra, Fullscreen, VSync)
/// Uses rounded card/pill shapes, short clean survival labels, and zero overlapping typography.
/// </summary>
public class AshboundSettingsPanelUI : MonoBehaviour
{
    private static readonly KeyCode[] CapturableKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
    private static readonly string[] QualityLabels = { "Low", "Medium", "High", "Ultra" };
    private static readonly int[] FpsOptions = { 30, 60, 90, 120, 0 };
    private static readonly string[] DetailLabels = { "Simple", "Standard", "High" };
    private static readonly float[] BubbleOptions = { 100f, 150f, 220f };
    private static readonly string[] BubbleLabels = { "100m (Eco)", "150m (Med)", "220m (Far)" };

    private Font uiFont;
    private Action onCloseClicked;

    private readonly Button[] tabButtons = new Button[4];
    private readonly GameObject[] tabPanels = new GameObject[4];
    private int activeTab = 0;

    // Gameplay UI controls
    private Slider sensSlider;
    private Text sensValTxt;
    private Button invertYBtn;
    private Slider fovSlider;
    private Text fovValTxt;
    private Button bobBtn;
    private Button camDefaultBtn;
    private Button crouchModeGpBtn;
    private Button sprintModeGpBtn;
    private Button hintsBtn;

    // Audio UI controls
    private Slider masterSlider, sfxSlider, natureSlider, fireSlider;
    private Text masterValTxt, sfxValTxt, natureValTxt, fireValTxt;
    private Button muteBtn;

    // Controls UI controls
    private Button crouchModeCtrlBtn;
    private Button sprintModeCtrlBtn;
    private Text bindPromptBanner;
    private readonly Dictionary<GameAction, Button> bindButtons = new Dictionary<GameAction, Button>();
    private readonly Dictionary<GameAction, Text> bindBtnLabels = new Dictionary<GameAction, Text>();

    // Video UI controls
    private readonly Button[] qualityBtns = new Button[4];
    private Button fpsLimitBtn;
    private Button detailLevelBtn;
    private Button activeBubbleBtn;
    private Button volumetricFogBtn;
    private Button fullscreenBtn;
    private Button vsyncBtn;

    // Key capture state
    private GameAction? listeningAction = null;
    private bool listeningAllowMouse = false;
    private int listenStartFrame = -1;

    // Embedded Auto-Updater bar inside Settings
    private Text updateStatusText;
    private Button updateActionBtn;
    private Text updateActionBtnLabel;
    private RectTransform updateProgressFill;

    public static AshboundSettingsPanelUI AttachOrCreate(Transform parent, bool centeredModal, Action onClose)
    {
        GameObject root = new GameObject("Ashbound_SettingsPanel", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        if (centeredModal)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(360f, 0f);
        }
        rt.sizeDelta = new Vector2(650f, 656f);

        AshboundSettingsPanelUI ui = root.AddComponent<AshboundSettingsPanelUI>();
        ui.onCloseClicked = onClose;
        ui.BuildLayout(root.transform);
        ui.RefreshAllValues();
        ui.ShowTab(0);
        return ui;
    }

    private void OnEnable()
    {
        AshboundInput.EnsureInitialized();
        if (AshboundAutoUpdater.Instance != null)
            AshboundAutoUpdater.Instance.OnStatusChanged += RefreshUpdaterSection;
        RefreshAllValues();
        RefreshUpdaterSection();
        CancelRebindListening();
    }

    private void OnDisable()
    {
        if (AshboundAutoUpdater.Instance != null)
            AshboundAutoUpdater.Instance.OnStatusChanged -= RefreshUpdaterSection;
        CancelRebindListening();
    }

    private void Update()
    {
        if (!listeningAction.HasValue) return;
        if (Time.frameCount <= listenStartFrame) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelRebindListening();
            return;
        }

        for (int i = 0; i < CapturableKeys.Length; i++)
        {
            KeyCode kc = CapturableKeys[i];
            if (kc == KeyCode.None || kc == KeyCode.Escape) continue;
            if (kc >= KeyCode.JoystickButton0) continue;
            if (!listeningAllowMouse && kc >= KeyCode.Mouse0 && kc <= KeyCode.Mouse6) continue;

            if (Input.GetKeyDown(kc))
            {
                GameAction target = listeningAction.Value;
                listeningAction = null;
                AshboundInput.IsListeningForRebind = false;
                AshboundInput.Rebind(target, kc);
                RefreshAllValues();
                if (bindPromptBanner != null)
                {
                    bindPromptBanner.text = $"Bound to [{AshboundInput.FormatKeyName(kc)}]";
                    bindPromptBanner.color = AshboundUITheme.EmeraldOk;
                }
                AshboundAudioManager.PlayUIClick();
                return;
            }
        }
    }

    public void ShowTab(int index)
    {
        CancelRebindListening();
        activeTab = Mathf.Clamp(index, 0, 3);
        for (int i = 0; i < 4; i++)
        {
            if (tabPanels[i] != null) tabPanels[i].SetActive(i == activeTab);
            if (tabButtons[i] != null)
            {
                bool active = (i == activeTab);
                Color col = active ? AshboundUITheme.EmberFlame : new Color(0.14f, 0.16f, 0.21f, 0.94f);
                Image img = tabButtons[i].GetComponent<Image>();
                if (img != null) img.color = col;
                Outline ol = tabButtons[i].GetComponent<Outline>();
                if (ol != null) ol.effectColor = active ? AshboundUITheme.EmberGold : AshboundUITheme.BorderSubtle;
            }
        }
        RefreshAllValues();
    }

    public void CancelRebindListening()
    {
        listeningAction = null;
        AshboundInput.IsListeningForRebind = false;
        if (bindPromptBanner != null)
        {
            bindPromptBanner.text = "Click any key to rebind (ESC to cancel)";
            bindPromptBanner.color = AshboundUITheme.TextMuted;
        }
        RefreshControlBindVisuals();
        RefreshUpdaterSection();
    }

    private void BeginRebind(GameAction action, bool allowMouse)
    {
        listeningAction = action;
        listeningAllowMouse = allowMouse;
        listenStartFrame = Time.frameCount;
        AshboundInput.IsListeningForRebind = true;
        if (bindPromptBanner != null)
        {
            bindPromptBanner.text = "Press any key... (ESC cancels)";
            bindPromptBanner.color = AshboundUITheme.EmberGold;
        }
        RefreshControlBindVisuals();
        RefreshUpdaterSection();
    }

    private void BuildLayout(Transform root)
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 15);

        AshboundUITheme.StyleGlassPanel(root.gameObject, new Color(0.05f, 0.06f, 0.08f, 0.95f), AshboundUITheme.BorderGold, 1.8f);

        // 1. Header Bar
        CreateLabel("Title", root, new Vector2(-20f, 294f), new Vector2(540f, 34f),
            "SETTINGS", 22, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        // 2. Tabs Row (Gameplay | Audio | Controls | Video)
        string[] tabNames = { "Gameplay", "Audio", "Controls", "Video" };
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            float tx = -216f + i * 144f;
            Button tb = CreatePillButton($"Tab_{tabNames[i]}", root, new Vector2(tx, 246f), new Vector2(134f, 36f),
                tabNames[i], new Color(0.14f, 0.16f, 0.21f, 0.94f), () => ShowTab(idx), pill: true);
            tabButtons[i] = tb;
        }

        // 3. Content Viewport Container (fixed region so no overlap with header/tabs or updater/footer)
        GameObject bodyHost = new GameObject("BodyHost", typeof(RectTransform));
        bodyHost.transform.SetParent(root, false);
        RectTransform bhRt = bodyHost.GetComponent<RectTransform>();
        bhRt.anchoredPosition = new Vector2(0f, 16f);
        bhRt.sizeDelta = new Vector2(600f, 404f);

        tabPanels[0] = BuildGameplayTab(bodyHost.transform);
        tabPanels[1] = BuildAudioTab(bodyHost.transform);
        tabPanels[2] = BuildControlsTab(bodyHost.transform);
        tabPanels[3] = BuildVideoTab(bodyHost.transform);

        // 3b. Integrated Version & GitHub Auto-Updater Strip (inside Settings)
        BuildUpdaterStrip(root);

        // 4. Footer Bar (Defaults + Done)
        CreatePillButton("DefaultsBtn", root, new Vector2(-190f, -284f), new Vector2(180f, 42f),
            "Reset Defaults", new Color(0.24f, 0.17f, 0.14f, 0.96f), () =>
            {
                if (activeTab == 2) AshboundInput.ResetKeybindsOnly();
                else AshboundInput.ResetAllToDefaults();
                RefreshAllValues();
                if (bindPromptBanner != null)
                {
                    bindPromptBanner.text = "Defaults restored!";
                    bindPromptBanner.color = AshboundUITheme.FrostCyan;
                }
            }, pill: true);

        CreatePillButton("DoneBtn", root, new Vector2(190f, -284f), new Vector2(180f, 42f),
            "Done", AshboundUITheme.EmeraldOk, () =>
            {
                CancelRebindListening();
                onCloseClicked?.Invoke();
            }, pill: true);
    }

    private void BuildUpdaterStrip(Transform root)
    {
        GameObject card = new GameObject("SettingsUpdaterStrip", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(root, false);
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchoredPosition = new Vector2(0f, -220f);
        crt.sizeDelta = new Vector2(584f, 54f);
        AshboundUITheme.StyleGlassPanel(card, new Color(0.07f, 0.09f, 0.13f, 0.90f), AshboundUITheme.BorderSubtle, 1.0f);

        string verLabel = string.IsNullOrEmpty(Application.version) ? "1.1.0" : Application.version;
        updateStatusText = CreateLabel("UpdateStatusText", card.transform, new Vector2(-72f, 4f), new Vector2(400f, 28f),
            $"Version v{verLabel}  •  Up to date", 13, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        GameObject track = new GameObject("UpdateProgTrack", typeof(RectTransform), typeof(Image));
        track.transform.SetParent(card.transform, false);
        RectTransform trt = track.GetComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(-72f, -15f);
        trt.sizeDelta = new Vector2(400f, 4f);
        track.GetComponent<Image>().color = new Color(0.16f, 0.19f, 0.25f, 0.95f);

        GameObject fill = new GameObject("UpdateProgFill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(track.transform, false);
        updateProgressFill = fill.GetComponent<RectTransform>();
        updateProgressFill.anchorMin = Vector2.zero;
        updateProgressFill.anchorMax = new Vector2(0f, 1f);
        updateProgressFill.offsetMin = Vector2.zero;
        updateProgressFill.offsetMax = Vector2.zero;
        fill.GetComponent<Image>().color = AshboundUITheme.EmeraldOk;

        updateActionBtn = CreatePillButton("SettingsUpdateBtn", card.transform, new Vector2(210f, 0f), new Vector2(138f, 34f),
            "Check Updates", AshboundUITheme.FrostCyan, () =>
            {
                AshboundAutoUpdater up = AshboundAutoUpdater.EnsureCreated();
                if (up.State == AshboundAutoUpdater.UpdateState.UpdateAvailable)
                    up.DownloadAndApplyUpdate();
                else
                    up.CheckForUpdates();
                RefreshUpdaterSection();
            }, pill: true);
        updateActionBtnLabel = updateActionBtn.GetComponentInChildren<Text>(true);
    }

    public void RefreshUpdaterSection()
    {
        if (updateStatusText == null) return;
        AshboundAutoUpdater up = AshboundAutoUpdater.Instance;
        if (up == null)
        {
            string v = string.IsNullOrEmpty(Application.version) ? "1.1.0" : Application.version;
            updateStatusText.text = $"Ashbound v{v}";
            return;
        }

        updateStatusText.text = string.IsNullOrEmpty(up.StatusMessage) ? $"Ashbound v{up.LocalVersion}" : up.StatusMessage;
        if (updateProgressFill != null)
        {
            float p = up.State == AshboundAutoUpdater.UpdateState.Downloading ? up.DownloadProgress :
                      up.State == AshboundAutoUpdater.UpdateState.Applying ? 1f : 0f;
            updateProgressFill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
        }

        if (updateActionBtn != null && updateActionBtnLabel != null)
        {
            if (up.State == AshboundAutoUpdater.UpdateState.UpdateAvailable)
            {
                updateStatusText.color = AshboundUITheme.EmberGold;
                updateActionBtnLabel.text = "Update Now";
                updateActionBtn.interactable = true;
                AshboundUITheme.StyleModernButton(updateActionBtn, AshboundUITheme.EmeraldOk, pill: true);
            }
            else if (up.State == AshboundAutoUpdater.UpdateState.Downloading || up.State == AshboundAutoUpdater.UpdateState.Applying || up.State == AshboundAutoUpdater.UpdateState.Checking)
            {
                updateStatusText.color = AshboundUITheme.FrostCyan;
                updateActionBtnLabel.text = up.State == AshboundAutoUpdater.UpdateState.Checking ? "Checking..." : "Updating...";
                updateActionBtn.interactable = false;
            }
            else if (up.State == AshboundAutoUpdater.UpdateState.Error)
            {
                updateStatusText.color = AshboundUITheme.CrimsonDanger;
                updateActionBtnLabel.text = "Retry Check";
                updateActionBtn.interactable = true;
                AshboundUITheme.StyleModernButton(updateActionBtn, AshboundUITheme.EmberFlame, pill: true);
            }
            else
            {
                updateStatusText.color = AshboundUITheme.TextPrimary;
                updateActionBtnLabel.text = "Check Updates";
                updateActionBtn.interactable = true;
                AshboundUITheme.StyleModernButton(updateActionBtn, AshboundUITheme.FrostCyan, pill: true);
            }
        }
    }

    private GameObject BuildGameplayTab(Transform parent)
    {
        GameObject panel = CreateSimpleTabContainer("TabPanel_Gameplay", parent);

        sensSlider = CreateSliderRow(panel.transform, 168f, "Mouse Sensitivity", 20f, 260f, out sensValTxt, v =>
        {
            AshboundInput.SetMouseSensitivity(v);
            if (sensValTxt != null) sensValTxt.text = $"{Mathf.RoundToInt(v)}";
        });

        fovSlider = CreateSliderRow(panel.transform, 120f, "Field of View", 58f, 95f, out fovValTxt, v =>
        {
            AshboundInput.SetFieldOfView(v);
            if (fovValTxt != null) fovValTxt.text = $"{Mathf.RoundToInt(v)}°";
        });

        crouchModeGpBtn = CreateOptionCycleRow(panel.transform, 68f, "Crouch Mode", () =>
        {
            AshboundInput.SetCrouchToggle(!AshboundInput.CrouchIsToggle);
            RefreshAllValues();
        });

        sprintModeGpBtn = CreateOptionCycleRow(panel.transform, 20f, "Sprint Mode", () =>
        {
            AshboundInput.SetSprintToggle(!AshboundInput.SprintIsToggle);
            RefreshAllValues();
        });

        invertYBtn = CreateOptionCycleRow(panel.transform, -28f, "Invert Look Y", () =>
        {
            AshboundInput.SetInvertY(!AshboundInput.InvertY);
            RefreshAllValues();
        });

        bobBtn = CreateOptionCycleRow(panel.transform, -76f, "Head Bobbing", () =>
        {
            AshboundInput.SetHeadBob(!AshboundInput.HeadBobEnabled);
            RefreshAllValues();
        });

        camDefaultBtn = CreateOptionCycleRow(panel.transform, -124f, "Camera View", () =>
        {
            AshboundInput.SetDefaultThirdPerson(!AshboundInput.DefaultThirdPerson);
            RefreshAllValues();
        });

        hintsBtn = CreateOptionCycleRow(panel.transform, -172f, "Guides & Hints", () =>
        {
            AshboundGameMode next = AshboundGameModeManager.AreHintsEnabled ? AshboundGameMode.Survival : AshboundGameMode.Story;
            AshboundGameModeManager.CurrentMode = next;
            RefreshAllValues();
        });

        return panel;
    }

    private GameObject BuildAudioTab(Transform parent)
    {
        GameObject panel = CreateSimpleTabContainer("TabPanel_Audio", parent);

        masterSlider = CreateSliderRow(panel.transform, 152f, "Master Volume", 0f, 1f, out masterValTxt, v =>
        {
            AshboundInput.SetAudioVolumes(v, AshboundInput.SfxVolume, AshboundInput.NatureVolume, AshboundInput.CampfireVolume, AshboundInput.Muted);
            if (masterValTxt != null) masterValTxt.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        sfxSlider = CreateSliderRow(panel.transform, 96f, "SFX & Tools", 0f, 1f, out sfxValTxt, v =>
        {
            AshboundInput.SetAudioVolumes(AshboundInput.MasterVolume, v, AshboundInput.NatureVolume, AshboundInput.CampfireVolume, AshboundInput.Muted);
            if (sfxValTxt != null) sfxValTxt.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        natureSlider = CreateSliderRow(panel.transform, 40f, "Nature & Wind", 0f, 1f, out natureValTxt, v =>
        {
            AshboundInput.SetAudioVolumes(AshboundInput.MasterVolume, AshboundInput.SfxVolume, v, AshboundInput.CampfireVolume, AshboundInput.Muted);
            if (natureValTxt != null) natureValTxt.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        fireSlider = CreateSliderRow(panel.transform, -16f, "Campfire", 0f, 1f, out fireValTxt, v =>
        {
            AshboundInput.SetAudioVolumes(AshboundInput.MasterVolume, AshboundInput.SfxVolume, AshboundInput.NatureVolume, v, AshboundInput.Muted);
            if (fireValTxt != null) fireValTxt.text = $"{Mathf.RoundToInt(v * 100f)}%";
        });

        muteBtn = CreateOptionCycleRow(panel.transform, -78f, "Mute All Audio", () =>
        {
            AshboundInput.SetAudioVolumes(AshboundInput.MasterVolume, AshboundInput.SfxVolume, AshboundInput.NatureVolume, AshboundInput.CampfireVolume, !AshboundInput.Muted);
            RefreshAllValues();
        });

        return panel;
    }

    private GameObject BuildControlsTab(Transform parent)
    {
        GameObject panel = CreateSimpleTabContainer("TabPanel_Controls", parent);
        bindButtons.Clear();
        bindBtnLabels.Clear();

        // Top mode toggles (Hold vs Click) right inside Controls header so users find them immediately
        crouchModeCtrlBtn = CreateCompactModeToggle(panel.transform, new Vector2(-148f, 178f), "Crouch:", () =>
        {
            AshboundInput.SetCrouchToggle(!AshboundInput.CrouchIsToggle);
            RefreshAllValues();
        });
        sprintModeCtrlBtn = CreateCompactModeToggle(panel.transform, new Vector2(148f, 178f), "Sprint:", () =>
        {
            AshboundInput.SetSprintToggle(!AshboundInput.SprintIsToggle);
            RefreshAllValues();
        });

        bindPromptBanner = CreateLabel("BindBanner", panel.transform, new Vector2(0f, 140f), new Vector2(560f, 24f),
            "Click any key to rebind (ESC to cancel)", 13, FontStyle.Bold, AshboundUITheme.TextMuted, TextAnchor.MiddleCenter);

        // Scrollable Keybinds List (zero crowding/overlapping!)
        GameObject scrollGo = new GameObject("KeybindsScroll", typeof(RectTransform), typeof(Image), typeof(Mask));
        scrollGo.transform.SetParent(panel.transform, false);
        RectTransform srRt = scrollGo.GetComponent<RectTransform>();
        srRt.anchoredPosition = new Vector2(0f, -34f);
        srRt.sizeDelta = new Vector2(576f, 308f);
        scrollGo.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.055f, 0.80f);
        scrollGo.GetComponent<Mask>().showMaskGraphic = true;

        GameObject contentGo = new GameObject("Content", typeof(RectTransform));
        contentGo.transform.SetParent(scrollGo.transform, false);
        RectTransform cRt = contentGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);

        VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(12, 16, 10, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
        sr.viewport = srRt;
        sr.content = cRt;
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 28f;
        sr.movementType = ScrollRect.MovementType.Clamped;

        for (int i = 0; i < AshboundInput.AllActions.Length; i++)
        {
            ActionDefinition def = AshboundInput.AllActions[i];
            GameObject row = new GameObject($"BindRow_{def.action}", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(contentGo.transform, false);
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(540f, 36f);
            row.GetComponent<Image>().sprite = AshboundUITheme.GetRoundedCardSprite();
            row.GetComponent<Image>().type = Image.Type.Sliced;
            row.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.15f, 0.88f);

            CreateLabel("ActionName", row.transform, new Vector2(-88f, 0f), new Vector2(310f, 30f),
                def.label, 14, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

            GameAction capturedAction = def.action;
            bool allowMouse = def.allowMouseBind;
            Button keyBtn = CreatePillButton($"KeyBtn_{def.action}", row.transform, new Vector2(174f, 0f), new Vector2(168f, 28f),
                AshboundInput.GetKeyLabel(def.action), new Color(0.16f, 0.20f, 0.27f, 0.96f),
                () => BeginRebind(capturedAction, allowMouse), pill: true);

            bindButtons[def.action] = keyBtn;
            Text lbl = keyBtn.GetComponentInChildren<Text>(true);
            if (lbl != null) bindBtnLabels[def.action] = lbl;
        }

        return panel;
    }

    private GameObject BuildVideoTab(Transform parent)
    {
        GameObject panel = CreateSimpleTabContainer("TabPanel_Video", parent);

        CreateLabel("QualityTitle", panel.transform, new Vector2(-175f, 148f), new Vector2(190f, 30f),
            "Quality", 15, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        for (int q = 0; q < QualityLabels.Length; q++)
        {
            int tier = q;
            qualityBtns[q] = CreatePillButton($"QualityBtn_{q}", panel.transform,
                new Vector2(-28f + q * 88f, 148f), new Vector2(82f, 34f),
                QualityLabels[q], new Color(0.15f, 0.17f, 0.22f, 0.96f), () =>
                {
                    AshboundInput.SetVideoSettings(tier, AshboundInput.Fullscreen, AshboundInput.VSyncEnabled);
                    RefreshAllValues();
                }, pill: true);
        }

        fpsLimitBtn = CreateOptionCycleRow(panel.transform, 102f, "FPS Limit", () =>
        {
            int idx = System.Array.IndexOf(FpsOptions, AshboundInput.TargetFps);
            int next = FpsOptions[(idx + 1 + FpsOptions.Length) % FpsOptions.Length];
            AshboundInput.SetTargetFps(next);
            RefreshAllValues();
        });

        detailLevelBtn = CreateOptionCycleRow(panel.transform, 56f, "Model & Shadows", () =>
        {
            int next = (AshboundInput.DetailLevel + 1) % DetailLabels.Length;
            AshboundInput.SetDetailLevel(next);
            RefreshAllValues();
        });

        activeBubbleBtn = CreateOptionCycleRow(panel.transform, 10f, "Active World Bubble", () =>
        {
            int bestIdx = 1;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < BubbleOptions.Length; i++)
            {
                float d = Mathf.Abs(AshboundInput.ActiveBubbleRadius - BubbleOptions[i]);
                if (d < bestDiff) { bestDiff = d; bestIdx = i; }
            }
            AshboundInput.SetActiveBubbleRadius(BubbleOptions[(bestIdx + 1) % BubbleOptions.Length]);
            RefreshAllValues();
        });

        volumetricFogBtn = CreateOptionCycleRow(panel.transform, -36f, "Volumetric Fog", () =>
        {
            AshboundInput.SetVolumetricFogEnabled(!AshboundInput.VolumetricFogEnabled);
            RefreshAllValues();
        });

        fullscreenBtn = CreateOptionCycleRow(panel.transform, -82f, "Fullscreen", () =>
        {
            AshboundInput.SetVideoSettings(AshboundInput.QualityTier, !AshboundInput.Fullscreen, AshboundInput.VSyncEnabled);
            RefreshAllValues();
        });

        vsyncBtn = CreateOptionCycleRow(panel.transform, -128f, "VSync", () =>
        {
            AshboundInput.SetVideoSettings(AshboundInput.QualityTier, AshboundInput.Fullscreen, !AshboundInput.VSyncEnabled);
            RefreshAllValues();
        });

        return panel;
    }

    public void RefreshAllValues()
    {
        AshboundInput.EnsureInitialized();

        if (sensSlider != null) sensSlider.SetValueWithoutNotify(AshboundInput.MouseSensitivity);
        if (sensValTxt != null) sensValTxt.text = $"{Mathf.RoundToInt(AshboundInput.MouseSensitivity)}";
        if (fovSlider != null) fovSlider.SetValueWithoutNotify(AshboundInput.FieldOfView);
        if (fovValTxt != null) fovValTxt.text = $"{Mathf.RoundToInt(AshboundInput.FieldOfView)}°";

        SetButtonTextAndColor(crouchModeGpBtn, AshboundInput.CrouchIsToggle ? "Click" : "Hold",
            AshboundInput.CrouchIsToggle ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame);
        SetButtonTextAndColor(sprintModeGpBtn, AshboundInput.SprintIsToggle ? "Click" : "Hold",
            AshboundInput.SprintIsToggle ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame);
        SetButtonTextAndColor(crouchModeCtrlBtn, $"Crouch: {(AshboundInput.CrouchIsToggle ? "Click" : "Hold")}",
            AshboundInput.CrouchIsToggle ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame);
        SetButtonTextAndColor(sprintModeCtrlBtn, $"Sprint: {(AshboundInput.SprintIsToggle ? "Click" : "Hold")}",
            AshboundInput.SprintIsToggle ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame);

        SetButtonTextAndColor(invertYBtn, AshboundInput.InvertY ? "On" : "Off",
            AshboundInput.InvertY ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f));
        SetButtonTextAndColor(bobBtn, AshboundInput.HeadBobEnabled ? "On" : "Off",
            AshboundInput.HeadBobEnabled ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f));
        SetButtonTextAndColor(camDefaultBtn, AshboundInput.DefaultThirdPerson ? "3rd Person" : "1st Person",
            AshboundInput.DefaultThirdPerson ? AshboundUITheme.FrostCyan : new Color(0.20f, 0.24f, 0.30f));
        SetButtonTextAndColor(hintsBtn, AshboundGameModeManager.AreHintsEnabled ? "On" : "Off",
            AshboundGameModeManager.AreHintsEnabled ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f));

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(AshboundInput.MasterVolume);
        if (masterValTxt != null) masterValTxt.text = $"{Mathf.RoundToInt(AshboundInput.MasterVolume * 100f)}%";
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AshboundInput.SfxVolume);
        if (sfxValTxt != null) sfxValTxt.text = $"{Mathf.RoundToInt(AshboundInput.SfxVolume * 100f)}%";
        if (natureSlider != null) natureSlider.SetValueWithoutNotify(AshboundInput.NatureVolume);
        if (natureValTxt != null) natureValTxt.text = $"{Mathf.RoundToInt(AshboundInput.NatureVolume * 100f)}%";
        if (fireSlider != null) fireSlider.SetValueWithoutNotify(AshboundInput.CampfireVolume);
        if (fireValTxt != null) fireValTxt.text = $"{Mathf.RoundToInt(AshboundInput.CampfireVolume * 100f)}%";
        SetButtonTextAndColor(muteBtn, AshboundInput.Muted ? "On" : "Off",
            AshboundInput.Muted ? AshboundUITheme.CrimsonDanger : new Color(0.20f, 0.22f, 0.27f));

        for (int q = 0; q < qualityBtns.Length; q++)
        {
            if (qualityBtns[q] == null) continue;
            bool selected = (q == AshboundInput.QualityTier);
            SetButtonTextAndColor(qualityBtns[q], QualityLabels[q],
                selected ? AshboundUITheme.EmberFlame : new Color(0.14f, 0.16f, 0.21f),
                selected ? AshboundUITheme.EmberGold : AshboundUITheme.BorderSubtle);
        }

        string fpsTxt = AshboundInput.VSyncEnabled ? "VSync" : (AshboundInput.TargetFps > 0 ? $"{AshboundInput.TargetFps} FPS" : "Max FPS");
        SetButtonTextAndColor(fpsLimitBtn, fpsTxt,
            AshboundInput.TargetFps > 0 && !AshboundInput.VSyncEnabled ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberGold);

        int dIdx = Mathf.Clamp(AshboundInput.DetailLevel, 0, DetailLabels.Length - 1);
        SetButtonTextAndColor(detailLevelBtn, DetailLabels[dIdx],
            dIdx == 0 ? AshboundUITheme.EmeraldOk : (dIdx == 1 ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame));

        int bIdx = 1;
        float bDiff = float.MaxValue;
        for (int i = 0; i < BubbleOptions.Length; i++)
        {
            float d = Mathf.Abs(AshboundInput.ActiveBubbleRadius - BubbleOptions[i]);
            if (d < bDiff) { bDiff = d; bIdx = i; }
        }
        SetButtonTextAndColor(activeBubbleBtn, BubbleLabels[bIdx],
            bIdx == 0 ? AshboundUITheme.EmeraldOk : (bIdx == 1 ? AshboundUITheme.FrostCyan : AshboundUITheme.EmberFlame));

        bool lowTierBlocksVol = AshboundInput.QualityTier == 0 || AshboundInput.DetailLevel == 0;
        string volTxt = lowTierBlocksVol ? "Off (Low Tier)" : (AshboundInput.VolumetricFogEnabled ? "On" : "Off");
        Color volCol = (!lowTierBlocksVol && AshboundInput.VolumetricFogEnabled) ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f);
        SetButtonTextAndColor(volumetricFogBtn, volTxt, volCol);

        SetButtonTextAndColor(fullscreenBtn, AshboundInput.Fullscreen ? "On" : "Off",
            AshboundInput.Fullscreen ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f));
        SetButtonTextAndColor(vsyncBtn, AshboundInput.VSyncEnabled ? "On" : "Off",
            AshboundInput.VSyncEnabled ? AshboundUITheme.EmeraldOk : new Color(0.20f, 0.22f, 0.27f));

        RefreshControlBindVisuals();
        RefreshUpdaterSection();
    }

    private void RefreshControlBindVisuals()
    {
        foreach (var kv in bindBtnLabels)
        {
            bool isListening = listeningAction.HasValue && listeningAction.Value == kv.Key;
            if (kv.Value != null)
            {
                kv.Value.text = isListening ? "Press key..." : AshboundInput.GetKeyLabel(kv.Key);
                kv.Value.color = isListening ? AshboundUITheme.EmberGold : Color.white;
            }
            if (bindButtons.TryGetValue(kv.Key, out Button btn) && btn != null)
            {
                Image img = btn.GetComponent<Image>();
                if (img != null) img.color = isListening ? new Color(0.32f, 0.22f, 0.08f, 0.98f) : new Color(0.16f, 0.20f, 0.27f, 0.96f);
                Outline ol = btn.GetComponent<Outline>();
                if (ol != null) ol.effectColor = isListening ? AshboundUITheme.EmberGold : AshboundUITheme.BorderSubtle;
            }
        }
    }

    private static void SetButtonTextAndColor(Button btn, string text, Color fill, Color? border = null)
    {
        if (btn == null) return;
        Text t = btn.GetComponentInChildren<Text>(true);
        if (t != null) t.text = text;
        Image img = btn.GetComponent<Image>();
        if (img != null) img.color = fill;
        if (border.HasValue)
        {
            Outline ol = btn.GetComponent<Outline>();
            if (ol != null) ol.effectColor = border.Value;
        }
    }

    private static GameObject CreateSimpleTabContainer(string name, Transform parent)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform));
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return panel;
    }

    private Slider CreateSliderRow(Transform parent, float y, string label, float min, float max, out Text valTxt, UnityEngine.Events.UnityAction<float> onChanged)
    {
        CreateLabel($"{label}_Lbl", parent, new Vector2(-170f, y), new Vector2(215f, 28f),
            label, 15, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        valTxt = CreateLabel($"{label}_Val", parent, new Vector2(246f, y), new Vector2(68f, 28f),
            "", 14, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleRight);

        GameObject sGo = new GameObject($"{label}_Slider", typeof(RectTransform));
        sGo.transform.SetParent(parent, false);
        RectTransform rt = sGo.GetComponent<RectTransform>();
        rt.anchoredPosition = new Vector2(80f, y);
        rt.sizeDelta = new Vector2(236f, 18f);

        Image bg = sGo.AddComponent<Image>();
        bg.sprite = AshboundUITheme.GetPillSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.14f, 0.16f, 0.21f, 0.96f);

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(sGo.transform, false);
        RectTransform fRt = fill.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = Vector2.zero;
        fRt.offsetMax = Vector2.zero;
        Image fi = fill.GetComponent<Image>();
        fi.sprite = AshboundUITheme.GetPillSprite();
        fi.type = Image.Type.Sliced;
        fi.color = AshboundUITheme.EmberGold;

        Slider slider = sGo.AddComponent<Slider>();
        slider.fillRect = fRt;
        slider.minValue = min;
        slider.maxValue = max;
        slider.onValueChanged.AddListener(onChanged);
        return slider;
    }

    private Button CreateOptionCycleRow(Transform parent, float y, string label, UnityEngine.Events.UnityAction onClick)
    {
        CreateLabel($"{label}_Lbl", parent, new Vector2(-170f, y), new Vector2(230f, 30f),
            label, 15, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        return CreatePillButton($"{label}_Btn", parent, new Vector2(142f, y), new Vector2(180f, 34f),
            "Off", new Color(0.18f, 0.21f, 0.27f, 0.96f), onClick, pill: true);
    }

    private Button CreateCompactModeToggle(Transform parent, Vector2 pos, string prefix, UnityEngine.Events.UnityAction onClick)
    {
        return CreatePillButton($"Compact_{prefix}", parent, pos, new Vector2(246f, 32f),
            $"{prefix} Hold", AshboundUITheme.EmberFlame, onClick, pill: true);
    }

    private Button CreatePillButton(string name, Transform parent, Vector2 pos, Vector2 size, string label, Color bg,
        UnityEngine.Events.UnityAction onClick, bool pill)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Button btn = go.GetComponent<Button>();
        btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); onClick?.Invoke(); });

        Text t = CreateLabel("Lbl", go.transform, Vector2.zero, new Vector2(size.x - 14f, size.y),
            label, 14, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleCenter);
        AshboundUITheme.StyleModernButton(btn, bg, pill: pill);
        t.font = uiFont;
        return btn;
    }

    private Text CreateLabel(string name, Transform parent, Vector2 pos, Vector2 size, string text, int sizePx, FontStyle style, Color col, TextAnchor align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = go.GetComponent<Text>();
        t.font = uiFont;
        t.text = text;
        t.fontSize = sizePx;
        t.fontStyle = style;
        t.color = col;
        t.alignment = align;
        t.raycastTarget = false;

        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
        sh.effectDistance = new Vector2(1f, -1f);
        return t;
    }
}
