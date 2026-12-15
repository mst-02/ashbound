using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Player Stats Sliders")]
    public Slider healthSlider;
    public Slider hungerSlider;
    public Slider thirstSlider;
    public Slider staminaSlider;
    public Slider sanitySlider;

    [Header("Campfire UI")]
    public Slider campfireSlider;
    public Image campfireFillImage;
    public Text campfireLevelText;
    public Text campfireTimeText;

    [Header("Downed & Revive UI (Optional)")]
    public GameObject downedPanel;
    public Text downedStatusText;
    public Text downedTimerText;

    [Header("Day 10 Victory UI (Optional)")]
    public GameObject victoryPanel;
    public Text victorySummaryText;

    [Header("Interaction Prompt UI")]
    public Text interactionPromptText;

    [Header("Day & Night UI (Optional)")]
    public Text dayText;
    public Text timeText;
    public Text phaseText;
    public RectTransform clockDialNeedle;
    public Text clockPhaseIconText;

    [Header("Inventory UI (Optional)")]
    public Text woodText;

    [Header("Inventory & Crafting Window")]
    public GameObject inventoryModal;
    public Text craftingStationTitleText;
    public Transform recipeListContainer;
    public Transform inventorySlotsContainer;
    public Transform hotbarContainer;

    [Header("Crosshair / Aim UI")]
    public GameObject crosshairContainer;

    [Header("Equipment Slots UI")]
    public Image headSlotIcon;
    public Text headSlotText;
    public Image chestSlotIcon;
    public Text chestSlotText;
    public Image mainHandSlotIcon;
    public Text mainHandSlotText;
    public Image offHandSlotIcon;
    public Text offHandSlotText;
    public Text equipmentDefenseStatText;
    public Text equipmentAttackStatText;

    [Header("Paperdoll / Character Preview UI")]
    public Image characterPreviewImage;
    public Image headGearOverlay;
    public Image chestGearOverlay;
    public Image weaponGearOverlay;
    public Image shieldGearOverlay;

    [Header("Damage Flash FX")]
    public Image damageFlashImage;
    private Coroutine damageFlashCoroutine;

    [Header("Pause Menu UI")]
    public GameObject pauseModal;
    public Button resumeButton;
    public Button openSettingsButton;
    public Button pauseQuitButton;

    [Header("Settings UI")]
    public GameObject settingsModal;
    public Dropdown qualityDropdown;
    public Toggle fullscreenToggle;
    public Slider volumeSlider;
    public Slider mouseSensitivitySlider;
    public Text volumeValueText;
    public Text sensitivityValueText;
    public Button closeSettingsButton;

    [Header("Settings Tabs")]
    public GameObject gameplayTabPanel;
    public GameObject graphicsTabPanel;
    public GameObject audioTabPanel;
    public GameObject controlsTabPanel;
    public Button gameplayTabButton;
    public Button graphicsTabButton;
    public Button audioTabButton;
    public Button controlsTabButton;

    [Header("Drag & Drop Ghost UI")]
    public GameObject dragGhostObject;
    public Text dragGhostText;

    [Header("Survival Guide Book [B]")]
    public GameObject survivalBookModal;
    public Text bookPageTitleText;
    public Text bookPageContentText;
    public Button closeBookButton;
    public Button bookTopicBtnCampfire;
    public Button bookTopicBtnGathering;
    public Button bookTopicBtnTools;
    public Button bookTopicBtnStations;
    public Button bookTopicBtnTides;

    [Header("Death / Game Over UI")]
    public GameObject deathModal;
    public Text deathReasonText;
    public Text deathDaysSurvivedText;
    public Button deathRespawnButton;
    public Button deathRestartButton;
    public Button deathQuitButton;

    private CraftingStationType currentStation = CraftingStationType.HandCrafting;
    private string currentCategoryFilter = "ALL";
    private bool isPaused = false;

    [Header("Slot Selection & Item Dropping [Q]")]
    public DragSourceType selectedSlotType = DragSourceType.HotbarSlot;
    public int selectedSlotIndex = -1;
    private UIDragHandler hoveredSlot = null;
    private bool wasDropHandled = false;
    private RectTransform hoverTooltipRt;
    private Text hoverTooltipTitle;
    private Text hoverTooltipBody;
    private Text equipmentHealthStatText;
    private bool equipmentLayoutUpgraded = false;

    public bool IsAnyModalOpen => 
        isPaused ||
        (pauseModal != null && pauseModal.activeSelf) ||
        (settingsModal != null && settingsModal.activeSelf) ||
        (inventoryModal != null && inventoryModal.activeSelf) ||
        (survivalBookModal != null && survivalBookModal.activeSelf) ||
        (victoryPanel != null && victoryPanel.activeSelf) ||
        DiegeticBookController.IsOpen ||
        DiegeticStoryBoardReader.IsOpen ||
        DiegeticBackpackController.IsOpen ||
        (deathModal != null && deathModal.activeSelf) ||
        (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) ||
        (GameManager.Instance != null && (GameManager.Instance.isGameOver || GameManager.Instance.isVictory)) ||
        (BuildableEscapeShip.Instance != null && BuildableEscapeShip.Instance.isSailingCutsceneActive);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        AutoDiscoverHUDReferences();

        if (interactionPromptText != null)
        {
            interactionPromptText.gameObject.SetActive(false);
        }

        if (downedPanel != null)
        {
            downedPanel.SetActive(false);
        }

        if (inventoryModal != null)
        {
            inventoryModal.SetActive(false);
        }

        if (pauseModal != null)
        {
            pauseModal.SetActive(false);
        }

        if (survivalBookModal != null)
        {
            survivalBookModal.SetActive(false);
        }

        if (settingsModal != null)
        {
            settingsModal.SetActive(false);
        }

        if (deathModal != null)
        {
            deathModal.SetActive(false);
        }

        if (damageFlashImage != null)
        {
            damageFlashImage.color = new Color(0.85f, 0.05f, 0.05f, 0f);
            damageFlashImage.raycastTarget = false;
        }

        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (openSettingsButton != null) openSettingsButton.onClick.AddListener(OpenSettings);
        if (pauseQuitButton != null) pauseQuitButton.onClick.AddListener(QuitGame);
        if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(CloseSettings);

        if (gameplayTabButton != null) gameplayTabButton.onClick.AddListener(() => ShowSettingsTab(0));
        if (graphicsTabButton != null) graphicsTabButton.onClick.AddListener(() => ShowSettingsTab(1));
        if (audioTabButton != null) audioTabButton.onClick.AddListener(() => ShowSettingsTab(2));
        if (controlsTabButton != null) controlsTabButton.onClick.AddListener(() => ShowSettingsTab(3));

        if (deathRespawnButton != null) deathRespawnButton.onClick.AddListener(OnDeathRespawnClicked);
        if (deathRestartButton != null) deathRestartButton.onClick.AddListener(OnDeathRestartClicked);
        if (deathQuitButton != null) deathQuitButton.onClick.AddListener(QuitGame);
    }

    private void EnsureCrosshairUI(Transform searchRoot)
    {
        if (crosshairContainer == null)
        {
            Transform existing = FindChildRecursive(searchRoot, "Crosshair_Container");
            if (existing != null)
            {
                crosshairContainer = existing.gameObject;
            }
            else
            {
                crosshairContainer = CreateCrosshairUI(searchRoot);
            }
        }
    }

    private GameObject CreateCrosshairUI(Transform parent)
    {
        GameObject container = new GameObject("Crosshair_Container");
        container.transform.SetParent(parent, false);

        RectTransform rt = container.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(36f, 36f);

        Color crosshairColor = new Color(1f, 1f, 1f, 0.92f);
        Color shadowColor = new Color(0f, 0f, 0f, 0.80f);

        // 4 Tactical Ticks forming a hollow '+' crosshair with a clean center gap for precision aiming
        // Top tick
        CreateCrosshairTick(container.transform, "Crosshair_Top", new Vector2(2f, 7f), new Vector2(0f, 7.5f), crosshairColor, shadowColor);
        // Bottom tick
        CreateCrosshairTick(container.transform, "Crosshair_Bottom", new Vector2(2f, 7f), new Vector2(0f, -7.5f), crosshairColor, shadowColor);
        // Left tick
        CreateCrosshairTick(container.transform, "Crosshair_Left", new Vector2(7f, 2f), new Vector2(-7.5f, 0f), crosshairColor, shadowColor);
        // Right tick
        CreateCrosshairTick(container.transform, "Crosshair_Right", new Vector2(7f, 2f), new Vector2(7.5f, 0f), crosshairColor, shadowColor);

        return container;
    }

    private void CreateCrosshairTick(Transform parent, string name, Vector2 size, Vector2 pos, Color col, Color shadow)
    {
        GameObject tick = new GameObject(name);
        tick.transform.SetParent(parent, false);

        RectTransform rt = tick.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = tick.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;

        Outline outline = tick.AddComponent<Outline>();
        outline.effectColor = shadow;
        outline.effectDistance = new Vector2(1f, -1f);
    }

    public void AutoDiscoverHUDReferences()
    {
        Transform searchRoot = null;
        GameObject hudRoot = GameObject.Find("Ashbound_HUD_Root");
        if (hudRoot != null) searchRoot = hudRoot.transform;

        if (searchRoot == null)
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas != null) searchRoot = canvas.transform;
        }

        if (searchRoot == null) return;

        if (pauseModal == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Pause_Modal");
            if (t != null) pauseModal = t.gameObject;
        }
        if (settingsModal == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Settings_Modal");
            if (t != null) settingsModal = t.gameObject;
        }
        if (survivalBookModal == null)
        {
            Transform t = FindChildRecursive(searchRoot, "SurvivalBook_Modal");
            if (t != null) survivalBookModal = t.gameObject;
        }
        if (inventoryModal == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Inventory_Crafting_Modal");
            if (t != null) inventoryModal = t.gameObject;
        }
        if (deathModal == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Death_Modal");
            if (t != null) deathModal = t.gameObject;
        }
        if (hotbarContainer == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Hotbar");
            if (t != null) hotbarContainer = t;
        }
        if (inventorySlotsContainer == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Slots_Grid");
            if (t != null) inventorySlotsContainer = t;
        }
        if (recipeListContainer == null)
        {
            Transform t = FindChildRecursive(searchRoot, "RecipeList_Content") ?? FindChildRecursive(searchRoot, "Recipe_List");
            if (t != null) recipeListContainer = t;
        }
        if (healthSlider == null)
        {
            Transform t = FindChildRecursive(searchRoot, "HealthRow") ?? FindChildRecursive(searchRoot, "Health_Vital");
            if (t != null) healthSlider = t.GetComponentInChildren<Slider>();
        }
        if (hungerSlider == null)
        {
            Transform t = FindChildRecursive(searchRoot, "HungerRow") ?? FindChildRecursive(searchRoot, "Hunger_Vital");
            if (t != null) hungerSlider = t.GetComponentInChildren<Slider>();
        }
        if (thirstSlider == null)
        {
            Transform t = FindChildRecursive(searchRoot, "ThirstRow") ?? FindChildRecursive(searchRoot, "Thirst_Vital");
            if (t != null) thirstSlider = t.GetComponentInChildren<Slider>();
        }
        if (staminaSlider == null)
        {
            Transform t = FindChildRecursive(searchRoot, "StaminaRow") ?? FindChildRecursive(searchRoot, "Stamina_Vital");
            if (t != null) staminaSlider = t.GetComponentInChildren<Slider>();
        }
        if (campfireSlider == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Campfire_Bar");
            if (t != null) campfireSlider = t.GetComponent<Slider>();
        }
        if (damageFlashImage == null)
        {
            Transform t = FindChildRecursive(searchRoot, "DamageFlash_Overlay");
            if (t != null) damageFlashImage = t.GetComponent<Image>();
        }

        if (interactionPromptText == null)
        {
            Transform t = FindChildRecursive(searchRoot, "Interaction_Prompt");
            if (t != null) interactionPromptText = t.GetComponent<Text>();
            if (interactionPromptText == null)
            {
                // Create crisp white interaction prompt text centered below crosshair
                GameObject promptObj = new GameObject("Interaction_Prompt");
                promptObj.transform.SetParent(searchRoot, false);
                RectTransform rt = promptObj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, -85f);
                rt.sizeDelta = new Vector2(550f, 40f);

                Text txt = promptObj.AddComponent<Text>();
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                txt.fontSize = 18;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Color.white;
                txt.raycastTarget = false;

                // Dark outline for clear contrast over bright terrain, sky, and sand
                Outline outline = promptObj.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                interactionPromptText = txt;
                promptObj.SetActive(false);
            }
        }

        EnsureCrosshairUI(searchRoot);

        // Modals buttons auto-binding
        if (pauseModal != null)
        {
            if (resumeButton == null)
            {
                Transform t = FindChildRecursive(pauseModal.transform, "Resume_Button");
                if (t != null) { resumeButton = t.GetComponent<Button>(); resumeButton.onClick.RemoveAllListeners(); resumeButton.onClick.AddListener(ResumeGame); }
            }
            if (openSettingsButton == null)
            {
                Transform t = FindChildRecursive(pauseModal.transform, "Settings_Button");
                if (t != null) { openSettingsButton = t.GetComponent<Button>(); openSettingsButton.onClick.RemoveAllListeners(); openSettingsButton.onClick.AddListener(OpenSettings); }
            }
            if (pauseQuitButton == null)
            {
                Transform t = FindChildRecursive(pauseModal.transform, "Quit_Button");
                if (t != null) { pauseQuitButton = t.GetComponent<Button>(); pauseQuitButton.onClick.RemoveAllListeners(); pauseQuitButton.onClick.AddListener(QuitGame); }
            }
            EnsurePauseSaveButtons();
        }

        if (settingsModal != null)
        {
            if (closeSettingsButton == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "CloseSettings_Button");
                if (t != null) { closeSettingsButton = t.GetComponent<Button>(); closeSettingsButton.onClick.RemoveAllListeners(); closeSettingsButton.onClick.AddListener(CloseSettings); }
            }
            if (gameplayTabButton == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Tab_Gameplay");
                if (t != null) { gameplayTabButton = t.GetComponent<Button>(); gameplayTabButton.onClick.RemoveAllListeners(); gameplayTabButton.onClick.AddListener(() => ShowSettingsTab(0)); }
            }
            if (graphicsTabButton == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Tab_Graphics");
                if (t != null) { graphicsTabButton = t.GetComponent<Button>(); graphicsTabButton.onClick.RemoveAllListeners(); graphicsTabButton.onClick.AddListener(() => ShowSettingsTab(1)); }
            }
            if (audioTabButton == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Tab_Audio");
                if (t != null) { audioTabButton = t.GetComponent<Button>(); audioTabButton.onClick.RemoveAllListeners(); audioTabButton.onClick.AddListener(() => ShowSettingsTab(2)); }
            }
            if (controlsTabButton == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Tab_Controls");
                if (t != null) { controlsTabButton = t.GetComponent<Button>(); controlsTabButton.onClick.RemoveAllListeners(); controlsTabButton.onClick.AddListener(() => ShowSettingsTab(3)); }
            }
            if (gameplayTabPanel == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Gameplay_Panel");
                if (t != null) gameplayTabPanel = t.gameObject;
            }
            if (graphicsTabPanel == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Graphics_Panel");
                if (t != null) graphicsTabPanel = t.gameObject;
            }
            if (audioTabPanel == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Audio_Panel");
                if (t != null) audioTabPanel = t.gameObject;
            }
            if (controlsTabPanel == null)
            {
                Transform t = FindChildRecursive(settingsModal.transform, "Controls_Panel");
                if (t != null) controlsTabPanel = t.gameObject;
            }
        }

        if (survivalBookModal != null)
        {
            if (closeBookButton == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "CloseBook_Btn");
                if (t != null) { closeBookButton = t.GetComponent<Button>(); closeBookButton.onClick.RemoveAllListeners(); closeBookButton.onClick.AddListener(CloseSurvivalBookUI); }
            }
            if (bookPageTitleText == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "BookTitle");
                if (t != null) bookPageTitleText = t.GetComponent<Text>();
            }
            if (bookPageContentText == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "BookContent");
                if (t != null) bookPageContentText = t.GetComponent<Text>();
            }
            if (bookTopicBtnCampfire == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "Topic_0");
                if (t != null) { bookTopicBtnCampfire = t.GetComponent<Button>(); bookTopicBtnCampfire.onClick.RemoveAllListeners(); bookTopicBtnCampfire.onClick.AddListener(() => ShowBookTopic(0)); }
            }
            if (bookTopicBtnGathering == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "Topic_1");
                if (t != null) { bookTopicBtnGathering = t.GetComponent<Button>(); bookTopicBtnGathering.onClick.RemoveAllListeners(); bookTopicBtnGathering.onClick.AddListener(() => ShowBookTopic(1)); }
            }
            if (bookTopicBtnTools == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "Topic_2");
                if (t != null) { bookTopicBtnTools = t.GetComponent<Button>(); bookTopicBtnTools.onClick.RemoveAllListeners(); bookTopicBtnTools.onClick.AddListener(() => ShowBookTopic(2)); }
            }
            if (bookTopicBtnStations == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "Topic_3");
                if (t != null) { bookTopicBtnStations = t.GetComponent<Button>(); bookTopicBtnStations.onClick.RemoveAllListeners(); bookTopicBtnStations.onClick.AddListener(() => ShowBookTopic(3)); }
            }
            if (bookTopicBtnTides == null)
            {
                Transform t = FindChildRecursive(survivalBookModal.transform, "Topic_4");
                if (t != null) { bookTopicBtnTides = t.GetComponent<Button>(); bookTopicBtnTides.onClick.RemoveAllListeners(); bookTopicBtnTides.onClick.AddListener(() => ShowBookTopic(4)); }
            }
        }
    }

    private Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent == null) return null;
        if (parent.name == childName) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), childName);
            if (found != null) return found;
        }
        return null;
    }

    void Start()
    {
        AutoDiscoverHUDReferences();
        InitSettingsUI();
        ShowSettingsTab(0);
        RefreshHotbarUI();

        if (closeBookButton != null) closeBookButton.onClick.AddListener(CloseSurvivalBookUI);
        if (bookTopicBtnCampfire != null) bookTopicBtnCampfire.onClick.AddListener(() => ShowBookTopic(0));
        if (bookTopicBtnGathering != null) bookTopicBtnGathering.onClick.AddListener(() => ShowBookTopic(1));
        if (bookTopicBtnTools != null) bookTopicBtnTools.onClick.AddListener(() => ShowBookTopic(2));
        if (bookTopicBtnStations != null) bookTopicBtnStations.onClick.AddListener(() => ShowBookTopic(3));
        if (bookTopicBtnTides != null) bookTopicBtnTides.onClick.AddListener(() => ShowBookTopic(4));
    }

    void OnEnable()
    {
        DayNightCycle.OnDayChanged += HandleDayChanged;
        DayNightCycle.OnTimeUpdated += HandleTimeUpdated;
        DayNightCycle.OnPhaseChanged += HandlePhaseChanged;

        Campfire.OnCampfireFuelUpdated += HandleCampfireFuelUpdated;
        Campfire.OnCampfireUpgraded += HandleCampfireUpgraded;
        Campfire.OnFireAlertChanged += HandleFireAlertChanged;

        PlayerStats.OnLifeStateChanged += HandleLifeStateChanged;
        PlayerStats.OnDownedTimerUpdated += HandleDownedTimerUpdated;

        TideSystem.OnTideStateChanged += HandleTideStateChanged;

        Day10EscapeManager.OnDay10ClimaxStarted += HandleDay10ClimaxStarted;
        Day10EscapeManager.OnDefenseTimerUpdated += HandleDay10DefenseTimerUpdated;
        Day10EscapeManager.OnRescueShipArrived += HandleRescueShipArrived;
        Day10EscapeManager.OnEscapeSuccessful += HandleEscapeSuccessful;

        Inventory.OnInventoryUpdated += RefreshInventoryUI;
        Inventory.OnHotbarChanged += RefreshHotbarUI;
        Inventory.OnTorchDurabilityTicked += HandleTorchDurabilityTicked;
        Inventory.OnEquipmentChanged += RefreshEquipmentUI;
        CraftingManager.OnCraftingStationOpened += HandleCraftingStationOpened;
        CraftingManager.OnRecipeCrafted += HandleRecipeCrafted;
    }

    void OnDisable()
    {
        DayNightCycle.OnDayChanged -= HandleDayChanged;
        DayNightCycle.OnTimeUpdated -= HandleTimeUpdated;
        DayNightCycle.OnPhaseChanged -= HandlePhaseChanged;

        Campfire.OnCampfireFuelUpdated -= HandleCampfireFuelUpdated;
        Campfire.OnCampfireUpgraded -= HandleCampfireUpgraded;
        Campfire.OnFireAlertChanged -= HandleFireAlertChanged;

        PlayerStats.OnLifeStateChanged -= HandleLifeStateChanged;
        PlayerStats.OnDownedTimerUpdated -= HandleDownedTimerUpdated;

        TideSystem.OnTideStateChanged -= HandleTideStateChanged;

        Day10EscapeManager.OnDay10ClimaxStarted -= HandleDay10ClimaxStarted;
        Day10EscapeManager.OnDefenseTimerUpdated -= HandleDay10DefenseTimerUpdated;
        Day10EscapeManager.OnRescueShipArrived -= HandleRescueShipArrived;
        Day10EscapeManager.OnEscapeSuccessful -= HandleEscapeSuccessful;

        Inventory.OnInventoryUpdated -= RefreshInventoryUI;
        Inventory.OnHotbarChanged -= RefreshHotbarUI;
        Inventory.OnTorchDurabilityTicked -= HandleTorchDurabilityTicked;
        Inventory.OnEquipmentChanged -= RefreshEquipmentUI;
        CraftingManager.OnCraftingStationOpened -= HandleCraftingStationOpened;
        CraftingManager.OnRecipeCrafted -= HandleRecipeCrafted;
    }

    void Update()
    {
        if (crosshairContainer != null)
        {
            bool showCrosshair = !IsAnyModalOpen && Cursor.lockState == CursorLockMode.Locked;
            if (crosshairContainer.activeSelf != showCrosshair)
            {
                crosshairContainer.SetActive(showCrosshair);
            }
        }

        UpdateHoverTooltip();

        if (deathModal != null && deathModal.activeSelf)
        {
            return;
        }

        if (AshboundInput.IsListeningForRebind)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsModal != null && settingsModal.activeSelf)
            {
                CloseSettings();
            }
            else if (DiegeticStoryBoardReader.IsOpen)
            {
                DiegeticStoryBoardReader.CloseBoard();
            }
            else if (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen)
            {
                WorldMapUI.Instance.CloseMap();
            }
            else if (DiegeticBookController.IsOpen || (survivalBookModal != null && survivalBookModal.activeSelf))
            {
                CloseSurvivalBookUI();
            }
            else if (DiegeticBackpackController.IsOpen || (inventoryModal != null && inventoryModal.activeSelf))
            {
                CloseInventoryUI();
            }
            else if (BuildingPlacement.Instance != null && BuildingPlacement.Instance.IsPlacing)
            {
                BuildingPlacement.Instance.CancelPlacement();
            }
            else
            {
                TogglePauseMenu();
            }
        }
        else if (AshboundInput.GetActionDown(GameAction.Map))
        {
            if (!isPaused)
            {
                if (BuildingPlacement.Instance != null && BuildingPlacement.Instance.IsPlacing)
                {
                    BuildingPlacement.Instance.CancelPlacement();
                }

                if (inventoryModal != null && inventoryModal.activeSelf) CloseInventoryUI();
                if (survivalBookModal != null && survivalBookModal.activeSelf) CloseSurvivalBookUI();

                WorldMapUI.EnsureExists().ToggleMap();
            }
        }
        else if (AshboundInput.GetActionDown(GameAction.Inventory))
        {
            if (!isPaused)
            {
                if (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) WorldMapUI.Instance.CloseMap();
                ToggleInventoryUI();
            }
        }
        else if (AshboundInput.GetActionDown(GameAction.Book))
        {
            if (!isPaused)
            {
                // Cancel building placement if active
                if (BuildingPlacement.Instance != null && BuildingPlacement.Instance.IsPlacing)
                {
                    BuildingPlacement.Instance.CancelPlacement();
                }
                if (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) WorldMapUI.Instance.CloseMap();

                ToggleSurvivalBookUI();
            }
        }
        else if (AshboundInput.GetActionDown(GameAction.DropItem))
        {
            HandleDropInput();
        }
    }

    private void HandleDay10ClimaxStarted()
    {
        ShowInteractionPrompt("[DAY 10 REACHED] DEFEND THE CAMPFIRE! The Rescue Ship is approaching!");
    }

    private void HandleDay10DefenseTimerUpdated(float remaining)
    {
        ShowInteractionPrompt($"[DAY 10 DEFENSE] Hold out! Rescue Ship docks in: {remaining:F0}s");
    }

    private void HandleRescueShipArrived()
    {
        ShowInteractionPrompt("[RESCUE SHIP DOCKED AT BEACH] Run to the ship and press [E] to board!");
    }

    private void HandleEscapeSuccessful()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victorySummaryText != null)
            {
                victorySummaryText.text = "ASHBOUND SURVIVED!\nYou protected the fire for 10 days and successfully escaped the island!";
            }
        }
        else
        {
            ShowInteractionPrompt("VICTORY! YOU HAVE ESCAPED ASHBOUND!");
        }
    }

    private void HandleTideStateChanged(TideState state)
    {
        if (state == TideState.RisingTide)
        {
            ShowInteractionPrompt("[WARNING] The Tide is rising! Coastal passages are flooding!");
        }
        else if (state == TideState.LowTide)
        {
            ShowInteractionPrompt("[LOW TIDE] Coastal passages and caves are now accessible!");
        }
    }

    // --- Downed & Revive Handlers ---
    private void HandleLifeStateChanged(PlayerLifeState state)
    {
        if (downedPanel != null)
        {
            downedPanel.SetActive(state == PlayerLifeState.Downed);
        }

        if (state == PlayerLifeState.Alive)
        {
            HideInteractionPrompt();
        }
        else if (state == PlayerLifeState.Dead)
        {
            if (downedPanel != null) downedPanel.SetActive(false);
            ShowInteractionPrompt("PLAYER HAS DIED");
        }
    }

    private void HandleDownedTimerUpdated(float remaining, bool nearCampfire)
    {
        string status = nearCampfire ? "DOWNED NEAR FIRE (Rescue Window Active)" : "DOWNED IN DARKNESS (Requires Rare Revive Stone)";
        string timerStr = $"{Mathf.Max(0f, remaining):F1}s";

        if (downedStatusText != null) downedStatusText.text = status;
        if (downedTimerText != null) downedTimerText.text = timerStr;

        if (downedPanel == null)
        {
            // Fallback to interactionPromptText if dedicated downedPanel is not created
            string prompt = nearCampfire ? $"[DOWNED] Rescue Window: {timerStr} | Press [Space] to recover" : $"[DOWNED] Requires Rare Revive Stone | Press [Space] to use stone / respawn";
            ShowInteractionPrompt(prompt);
        }
    }

    // --- Interaction Prompts ---
    public void ShowInteractionPrompt(string prompt)
    {
        if (interactionPromptText != null)
        {
            interactionPromptText.text = prompt;
            if (!interactionPromptText.gameObject.activeSelf)
                interactionPromptText.gameObject.SetActive(true);
        }
    }

    public void HideInteractionPrompt()
    {
        if (interactionPromptText != null && interactionPromptText.gameObject.activeSelf)
        {
            interactionPromptText.gameObject.SetActive(false);
        }
    }

    private Coroutine promptCoroutine;

    public void ShowTemporaryPrompt(string message, float duration = 2f)
    {
        if (interactionPromptText == null) return;
        if (promptCoroutine != null) StopCoroutine(promptCoroutine);
        promptCoroutine = StartCoroutine(TemporaryPromptRoutine(message, duration));
    }

    private System.Collections.IEnumerator TemporaryPromptRoutine(string msg, float dur)
    {
        ShowInteractionPrompt(msg);
        yield return new WaitForSeconds(dur);
        HideInteractionPrompt();
        promptCoroutine = null;
    }

    // --- Quest Banner UI ---
    [Header("Quest Banner UI")]
    public Text questTitleText;
    public Text questDescText;

    public void SetQuest(string title, string description)
    {
        if (questTitleText == null)
        {
            var t = GameObject.Find("QuestTitle");
            if (t != null) questTitleText = t.GetComponent<Text>();
        }
        if (questDescText == null)
        {
            var d = GameObject.Find("QuestDesc");
            if (d != null) questDescText = d.GetComponent<Text>();
        }

        if (!AshboundGameModeManager.AreHintsEnabled)
        {
            if (questTitleText != null) questTitleText.text = "";
            if (questDescText != null) questDescText.text = "";
            if (questTitleText != null && questTitleText.transform.parent != null && questTitleText.transform.parent.name.ToLower().Contains("quest"))
                questTitleText.transform.parent.gameObject.SetActive(false);
            return;
        }

        if (questTitleText != null && questTitleText.transform.parent != null && questTitleText.transform.parent.name.ToLower().Contains("quest"))
            questTitleText.transform.parent.gameObject.SetActive(true);

        if (questTitleText != null) questTitleText.text = title;
        if (questDescText != null) questDescText.text = description;
    }

    // --- Campfire UI Handlers ---
    private void HandleCampfireFuelUpdated(float current, float max, float remainingSeconds)
    {
        if (campfireSlider != null && max > 0f)
        {
            campfireSlider.value = current / max;
        }

        if (campfireTimeText != null)
        {
            int mins = Mathf.FloorToInt(remainingSeconds / 60f);
            int secs = Mathf.FloorToInt(remainingSeconds % 60f);
            campfireTimeText.text = $"{mins:00}:{secs:00}";
        }
    }

    private void HandleCampfireUpgraded(int newLevel)
    {
        if (campfireLevelText != null)
        {
            campfireLevelText.text = "SACRED CAMPFIRE";
        }
    }

    private void HandleFireAlertChanged(FireAlertState state)
    {
        if (campfireFillImage == null) return;

        switch (state)
        {
            case FireAlertState.Normal:
            case FireAlertState.Warning30:
                campfireFillImage.color = new Color(1f, 0.6f, 0f);
                break;
            case FireAlertState.Warning20:
                campfireFillImage.color = new Color(1f, 0.3f, 0f);
                break;
            case FireAlertState.Critical10:
                campfireFillImage.color = new Color(0.9f, 0.1f, 0.1f);
                break;
            case FireAlertState.Extinguished:
                campfireFillImage.color = Color.gray;
                break;
        }
    }

    // --- Day & Night UI Handlers ---
    private void HandleDayChanged(int day)
    {
        if (dayText != null)
        {
            dayText.text = $"DAY {day:00} / 10";
        }
    }

    private void HandleTimeUpdated(float normalized, string clockString)
    {
        if (timeText != null)
        {
            timeText.text = clockString;
        }

        if (clockDialNeedle != null)
        {
            clockDialNeedle.localRotation = Quaternion.Euler(0f, 0f, -normalized * 360f);
        }
    }

    private void HandlePhaseChanged(TimePhase phase)
    {
        if (phaseText != null)
        {
            switch (phase)
            {
                case TimePhase.ClearDay:
                    phaseText.text = "Clear Day";
                    break;
                case TimePhase.Sunset:
                    phaseText.text = "Sunset (Danger Rising)";
                    break;
                case TimePhase.DarkNight:
                    phaseText.text = "Dark Night (Monsters Active)";
                    break;
                case TimePhase.Sunrise:
                    phaseText.text = "Sunrise (Animals Calming)";
                    break;
            }
        }

        if (clockPhaseIconText != null)
        {
            switch (phase)
            {
                case TimePhase.ClearDay:
                    clockPhaseIconText.text = "☀️";
                    clockPhaseIconText.color = new Color(1f, 0.85f, 0.2f);
                    break;
                case TimePhase.Sunset:
                    clockPhaseIconText.text = "🌅";
                    clockPhaseIconText.color = new Color(1f, 0.5f, 0.15f);
                    break;
                case TimePhase.DarkNight:
                    clockPhaseIconText.text = "🌙";
                    clockPhaseIconText.color = new Color(0.55f, 0.7f, 1f);
                    break;
                case TimePhase.Sunrise:
                    clockPhaseIconText.text = "🌄";
                    clockPhaseIconText.color = new Color(1f, 0.75f, 0.3f);
                    break;
            }
        }
    }

    public void UpdatePlayerStats(float health, float hunger, float stamina)
    {
        if (healthSlider != null) healthSlider.value = health;
        if (hungerSlider != null) hungerSlider.value = hunger;
        if (staminaSlider != null) staminaSlider.value = stamina;
    }

    public void UpdatePlayerStats(float health, float hunger, float thirst, float stamina, float sanity)
    {
        if (healthSlider != null) healthSlider.value = health;
        if (hungerSlider != null) hungerSlider.value = hunger;
        if (thirstSlider != null) thirstSlider.value = thirst;
        if (staminaSlider != null) staminaSlider.value = stamina;
        if (sanitySlider != null) sanitySlider.value = sanity;
    }

    public void UpdateCampfireSlider(float fuelPercentage)
    {
        if (campfireSlider != null)
        {
            campfireSlider.value = fuelPercentage;
        }
    }

    public void UpdateInventoryUI(int woodCount)
    {
        if (woodText != null)
        {
            woodText.text = "Wood: " + woodCount;
        }
    }

    // --- Inventory & Crafting UI Logic ---
    public void ToggleInventoryUI()
    {
        if (inventoryModal == null) AutoDiscoverHUDReferences();
        if (inventoryModal == null) return;
        if (inventoryModal.activeSelf)
        {
            CloseInventoryUI();
        }
        else
        {
            OpenInventoryUI(CraftingStationType.HandCrafting);
        }
    }

    public void OpenInventoryUI(CraftingStationType station)
    {
        if (inventoryModal == null) AutoDiscoverHUDReferences();
        if (inventoryModal == null) return;
        currentStation = station;
        inventoryModal.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (craftingStationTitleText != null)
        {
            craftingStationTitleText.text = station switch
            {
                CraftingStationType.HandCrafting => "BACKPACK CRAFTING",
                CraftingStationType.CraftingTable => "BACKPACK CRAFTING",
                CraftingStationType.Campfire => "CAMPFIRE COOKING",
                CraftingStationType.Furnace => "SMELTING FURNACE",
                CraftingStationType.PurificationStation => "PURIFICATION",
                CraftingStationType.FuelProcessor => "FUEL PROCESSOR",
                _ => "BACKPACK CRAFTING"
            };
        }

        if (DiegeticBookController.IsOpen) DiegeticBookController.Instance?.CloseBook();
        if (DiegeticStoryBoardReader.IsOpen) DiegeticStoryBoardReader.CloseBoard();
        DiegeticBackpackController.OpenBackpack(gameObject);

        EnsureLeftEquipmentPanelLayout();
        Transform craftTabGuide = inventoryModal.transform.Find("Crafting_Panel/Category_Tabs/Tab_GUIDE");
        if (craftTabGuide != null) craftTabGuide.gameObject.SetActive(false);

        EnsureCategoryTabsBound();
        RefreshCategoryTabHighlights();

        RectTransform invRt = inventoryModal.GetComponent<RectTransform>();
        if (invRt != null)
        {
            float uiScale = Mathf.Clamp(Mathf.Min(Screen.width / 1500f, Screen.height / 760f), 0.72f, 1f);
            invRt.localScale = Vector3.one * uiScale;
            invRt.anchoredPosition = new Vector2(0f, 12f);
        }

        RefreshRecipeList();
        RefreshEquipmentUI();
        RefreshInventoryUI();
    }

    private void EnsureCategoryTabsBound()
    {
        if (inventoryModal == null) return;
        Transform tabsRoot = inventoryModal.transform.Find("Crafting_Panel/Category_Tabs");
        if (tabsRoot == null) return;

        string[] cats = { "ALL", "TOOLS", "SURVIVAL", "BUILDING" };
        foreach (string c in cats)
        {
            Transform tab = tabsRoot.Find($"Tab_{c}");
            if (tab == null) continue;
            Button btn = tab.GetComponent<Button>();
            if (btn != null)
            {
                string captured = c;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SetCategoryFilter(captured));
            }
        }
    }

    private void RefreshCategoryTabHighlights()
    {
        if (inventoryModal == null) return;
        Transform tabsRoot = inventoryModal.transform.Find("Crafting_Panel/Category_Tabs");
        if (tabsRoot == null) return;

        string[] cats = { "ALL", "TOOLS", "SURVIVAL", "BUILDING" };
        foreach (string c in cats)
        {
            Transform tab = tabsRoot.Find($"Tab_{c}");
            if (tab == null) continue;
            bool active = string.Equals(currentCategoryFilter, c, System.StringComparison.OrdinalIgnoreCase);
            Image img = tab.GetComponent<Image>();
            if (img != null)
                img.color = active ? AshboundUITheme.EmberFlame : new Color(0.16f, 0.19f, 0.25f, 0.95f);
            Text txt = tab.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.fontSize = 13;
                txt.color = active ? Color.white : new Color(0.78f, 0.82f, 0.88f);
            }
        }
    }

    private void EnsureLeftEquipmentPanelLayout()
    {
        if (inventoryModal == null) return;

        Transform invTitle = inventoryModal.transform.Find("Inventory_Panel/Title");
        if (invTitle != null)
        {
            Text t = invTitle.GetComponent<Text>();
            if (t != null) t.text = "🎒 EXPEDITION BACKPACK";
        }

        if (equipmentLayoutUpgraded)
        {
            Transform existingEq = inventoryModal.transform.Find("Equipment_Section");
            if (existingEq != null && !existingEq.gameObject.activeSelf) existingEq.gameObject.SetActive(true);
            return;
        }

        Transform eqSec = inventoryModal.transform.Find("Equipment_Section") ?? inventoryModal.transform.Find("Inventory_Panel/Equipment_Section");
        if (eqSec == null) return;
        equipmentLayoutUpgraded = true;

        eqSec.gameObject.SetActive(true);
        eqSec.SetParent(inventoryModal.transform, false);
        eqSec.SetAsFirstSibling();

        Transform invPanel = inventoryModal.transform.Find("Inventory_Panel");
        Transform craftPanel = inventoryModal.transform.Find("Crafting_Panel");
        if (invPanel != null) invPanel.SetSiblingIndex(1);
        if (craftPanel != null) craftPanel.SetSiblingIndex(2);

        // Bind Equipment & Paperdoll references safely if not wired in scene
        if (headSlotIcon == null) headSlotIcon = FindChildRecursive(eqSec, "Head_Slot")?.GetComponent<Image>();
        if (headSlotText == null) headSlotText = headSlotIcon != null ? headSlotIcon.transform.Find("Label")?.GetComponent<Text>() : null;
        if (chestSlotIcon == null) chestSlotIcon = FindChildRecursive(eqSec, "Chest_Slot")?.GetComponent<Image>();
        if (chestSlotText == null) chestSlotText = chestSlotIcon != null ? chestSlotIcon.transform.Find("Label")?.GetComponent<Text>() : null;
        if (mainHandSlotIcon == null) mainHandSlotIcon = FindChildRecursive(eqSec, "MainHand_Slot")?.GetComponent<Image>();
        if (mainHandSlotText == null) mainHandSlotText = mainHandSlotIcon != null ? mainHandSlotIcon.transform.Find("Label")?.GetComponent<Text>() : null;
        if (offHandSlotIcon == null) offHandSlotIcon = FindChildRecursive(eqSec, "OffHand_Slot")?.GetComponent<Image>();
        if (offHandSlotText == null) offHandSlotText = offHandSlotIcon != null ? offHandSlotIcon.transform.Find("Label")?.GetComponent<Text>() : null;
        if (characterPreviewImage == null) characterPreviewImage = FindChildRecursive(eqSec, "Character_Image")?.GetComponent<Image>();
        if (headGearOverlay == null) headGearOverlay = FindChildRecursive(eqSec, "HeadGear_Overlay")?.GetComponent<Image>();
        if (chestGearOverlay == null) chestGearOverlay = FindChildRecursive(eqSec, "ChestGear_Overlay")?.GetComponent<Image>();
        if (weaponGearOverlay == null) weaponGearOverlay = FindChildRecursive(eqSec, "WeaponGear_Overlay")?.GetComponent<Image>();
        if (shieldGearOverlay == null) shieldGearOverlay = FindChildRecursive(eqSec, "ShieldGear_Overlay")?.GetComponent<Image>();
        if (equipmentDefenseStatText == null) equipmentDefenseStatText = FindChildRecursive(eqSec, "DefenseStat")?.GetComponent<Text>();
        if (equipmentAttackStatText == null) equipmentAttackStatText = FindChildRecursive(eqSec, "AttackStat")?.GetComponent<Text>();

        // 1. Upgrade Modal Horizontal Spacing & Panel Proportions: [Gear LEFT | Backpack CENTER | Craft RIGHT]
        RectTransform modalRt = inventoryModal.GetComponent<RectTransform>();
        if (modalRt != null) modalRt.sizeDelta = new Vector2(1380f, 650f);
        HorizontalLayoutGroup modalHlg = inventoryModal.GetComponent<HorizontalLayoutGroup>();
        if (modalHlg != null)
        {
            modalHlg.spacing = 14f;
            modalHlg.childAlignment = TextAnchor.MiddleCenter;
        }

        // 2. Style Left Equipment Panel as a dedicated tall card matching Inventory & Crafting panels
        RectTransform eqRt = eqSec.GetComponent<RectTransform>();
        if (eqRt != null) eqRt.sizeDelta = new Vector2(330f, 630f);
        Image eqBg = eqSec.GetComponent<Image>();
        if (eqBg != null)
        {
            eqBg.sprite = AshboundUITheme.GetRoundedCardSprite();
            eqBg.type = Image.Type.Sliced;
            eqBg.color = new Color(0.10f, 0.12f, 0.16f, 0.97f);
        }

        HorizontalLayoutGroup oldEqHlg = eqSec.GetComponent<HorizontalLayoutGroup>();
        if (oldEqHlg != null) DestroyImmediate(oldEqHlg);
        VerticalLayoutGroup eqVlg = eqSec.GetComponent<VerticalLayoutGroup>() ?? eqSec.gameObject.AddComponent<VerticalLayoutGroup>();
        eqVlg.padding = new RectOffset(14, 14, 16, 14);
        eqVlg.spacing = 12f;
        eqVlg.childAlignment = TextAnchor.UpperCenter;
        eqVlg.childControlWidth = false;
        eqVlg.childControlHeight = false;

        Transform armorCol = eqSec.Find("Armor_Column");
        Transform paperCol = eqSec.Find("Paperdoll_Column");
        Transform weaponCol = eqSec.Find("Weapon_Column");
        Transform charFrame = paperCol != null ? paperCol.Find("Character_Preview_Frame") : FindChildRecursive(eqSec, "Character_Preview_Frame");
        Transform liveStats = paperCol != null ? paperCol.Find("Live_Stats") : FindChildRecursive(eqSec, "Live_Stats");

        Transform eqTitleTr = eqSec.Find("GearTitle");
        if (eqTitleTr == null)
        {
            GameObject titleGo = new GameObject("GearTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(eqSec, false);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 28f);
            Text gt = titleGo.GetComponent<Text>();
            gt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 16);
            gt.fontSize = 18;
            gt.fontStyle = FontStyle.Bold;
            gt.alignment = TextAnchor.MiddleCenter;
            gt.color = new Color(1f, 0.84f, 0.36f);
            gt.text = "🛡️ GEAR & STATS";
        }

        // Paperdoll Row inside Left Gear Panel: [Armor Slots L | Character Silhouette Center | Weapon Slots R]
        Transform gearRow = eqSec.Find("GearPaperdollRow");
        if (gearRow == null)
        {
            GameObject rowGo = new GameObject("GearPaperdollRow", typeof(RectTransform));
            rowGo.transform.SetParent(eqSec, false);
            rowGo.GetComponent<RectTransform>().sizeDelta = new Vector2(304f, 280f);
            HorizontalLayoutGroup rowHlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            rowHlg.spacing = 8f;
            rowHlg.childAlignment = TextAnchor.MiddleCenter;
            rowHlg.childControlWidth = false;
            rowHlg.childControlHeight = false;
            gearRow = rowGo.transform;
        }

        if (armorCol != null)
        {
            armorCol.SetParent(gearRow, false);
            armorCol.SetSiblingIndex(0);
            armorCol.GetComponent<RectTransform>().sizeDelta = new Vector2(78f, 260f);
            VerticalLayoutGroup al = armorCol.GetComponent<VerticalLayoutGroup>();
            if (al != null) { al.spacing = 14f; al.childAlignment = TextAnchor.MiddleCenter; }
            ResizeEquipSlot(armorCol.Find("Head_Slot"), 76f, 84f);
            ResizeEquipSlot(armorCol.Find("Chest_Slot"), 76f, 84f);
        }

        if (charFrame != null)
        {
            charFrame.SetParent(gearRow, false);
            charFrame.SetSiblingIndex(1);
            charFrame.GetComponent<RectTransform>().sizeDelta = new Vector2(130f, 230f);
            Transform ci = charFrame.Find("Character_Image");
            if (ci != null) ci.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 178f);
            if (headGearOverlay != null) { headGearOverlay.rectTransform.anchoredPosition = new Vector2(0f, 62f); headGearOverlay.rectTransform.sizeDelta = new Vector2(32f, 32f); }
            if (chestGearOverlay != null) { chestGearOverlay.rectTransform.anchoredPosition = new Vector2(0f, 12f); chestGearOverlay.rectTransform.sizeDelta = new Vector2(40f, 44f); }
            if (weaponGearOverlay != null) { weaponGearOverlay.rectTransform.anchoredPosition = new Vector2(40f, -6f); weaponGearOverlay.rectTransform.sizeDelta = new Vector2(28f, 28f); }
            if (shieldGearOverlay != null) { shieldGearOverlay.rectTransform.anchoredPosition = new Vector2(-40f, -6f); shieldGearOverlay.rectTransform.sizeDelta = new Vector2(28f, 28f); }
        }

        if (weaponCol != null)
        {
            weaponCol.SetParent(gearRow, false);
            weaponCol.SetSiblingIndex(2);
            weaponCol.GetComponent<RectTransform>().sizeDelta = new Vector2(78f, 260f);
            VerticalLayoutGroup wl = weaponCol.GetComponent<VerticalLayoutGroup>();
            if (wl != null) { wl.spacing = 14f; wl.childAlignment = TextAnchor.MiddleCenter; }
            ResizeEquipSlot(weaponCol.Find("MainHand_Slot"), 76f, 84f);
            ResizeEquipSlot(weaponCol.Find("OffHand_Slot"), 76f, 84f);
        }

        // Re-arrange Live Stats cleanly underneath Paperdoll inside Left Gear Panel
        if (liveStats != null)
        {
            liveStats.SetParent(eqSec, false);
            liveStats.GetComponent<RectTransform>().sizeDelta = new Vector2(298f, 124f);
            Image lsBg = liveStats.GetComponent<Image>();
            if (lsBg != null) lsBg.color = new Color(0.06f, 0.08f, 0.11f, 0.94f);

            HorizontalLayoutGroup oldLsHlg = liveStats.GetComponent<HorizontalLayoutGroup>();
            if (oldLsHlg != null) DestroyImmediate(oldLsHlg);
            VerticalLayoutGroup lsVlg = liveStats.GetComponent<VerticalLayoutGroup>() ?? liveStats.gameObject.AddComponent<VerticalLayoutGroup>();
            lsVlg.padding = new RectOffset(14, 14, 10, 10);
            lsVlg.spacing = 6f;
            lsVlg.childAlignment = TextAnchor.MiddleLeft;
            lsVlg.childControlWidth = true;
            lsVlg.childControlHeight = false;

            if (equipmentHealthStatText == null)
            {
                Transform existingHp = liveStats.Find("HealthStat");
                if (existingHp != null) equipmentHealthStatText = existingHp.GetComponent<Text>();
                else
                {
                    GameObject hpGo = new GameObject("HealthStat", typeof(RectTransform), typeof(Text));
                    hpGo.transform.SetParent(liveStats, false);
                    hpGo.transform.SetAsFirstSibling();
                    hpGo.GetComponent<RectTransform>().sizeDelta = new Vector2(266f, 28f);
                    equipmentHealthStatText = hpGo.GetComponent<Text>();
                    equipmentHealthStatText.font = equipmentDefenseStatText != null ? equipmentDefenseStatText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    equipmentHealthStatText.fontSize = 15;
                    equipmentHealthStatText.fontStyle = FontStyle.Bold;
                    equipmentHealthStatText.alignment = TextAnchor.MiddleLeft;
                    equipmentHealthStatText.color = new Color(1.0f, 0.42f, 0.46f);
                }
            }
            if (equipmentDefenseStatText != null)
            {
                equipmentDefenseStatText.GetComponent<RectTransform>().sizeDelta = new Vector2(266f, 28f);
                equipmentDefenseStatText.fontSize = 15;
                equipmentDefenseStatText.alignment = TextAnchor.MiddleLeft;
            }
            if (equipmentAttackStatText != null)
            {
                equipmentAttackStatText.GetComponent<RectTransform>().sizeDelta = new Vector2(266f, 28f);
                equipmentAttackStatText.fontSize = 15;
                equipmentAttackStatText.alignment = TextAnchor.MiddleLeft;
            }
        }

        if (paperCol != null) paperCol.gameObject.SetActive(false);

        Transform gearTipTr = eqSec.Find("GearTip");
        if (gearTipTr == null)
        {
            GameObject tipGo = new GameObject("GearTip", typeof(RectTransform), typeof(Text));
            tipGo.transform.SetParent(eqSec, false);
            tipGo.GetComponent<RectTransform>().sizeDelta = new Vector2(296f, 44f);
            Text tipTxt = tipGo.GetComponent<Text>();
            tipTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 12);
            tipTxt.fontSize = 12;
            tipTxt.alignment = TextAnchor.MiddleCenter;
            tipTxt.color = new Color(0.66f, 0.72f, 0.80f);
            tipTxt.text = "[RMB] or Drag Armor/Shield to Equip\nClick Equipped Slot to Unequip";
        }

        // Expand Center Backpack grid to fill reclaimed vertical space neatly!
        if (invPanel != null)
        {
            invPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(510f, 630f);
            Transform grid = invPanel.Find("Slots_Grid");
            if (grid != null)
            {
                grid.GetComponent<RectTransform>().sizeDelta = new Vector2(476f, 450f);
                GridLayoutGroup glg = grid.GetComponent<GridLayoutGroup>();
                if (glg != null)
                {
                    glg.cellSize = new Vector2(108f, 92f);
                    glg.spacing = new Vector2(10f, 12f);
                }
            }
            Transform hintTr = invPanel.Find("FooterHint");
            if (hintTr != null)
            {
                Text ht = hintTr.GetComponent<Text>();
                if (ht != null) ht.text = "Hover: Inspect Stats  •  [RMB]: Equip Armor/Eat/Hotbar  •  [Q]: Drop";
            }
        }
        if (craftPanel != null)
        {
            craftPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(490f, 630f);
        }
    }

    private static void ResizeEquipSlot(Transform slotTr, float w, float h)
    {
        if (slotTr == null) return;
        RectTransform rt = slotTr.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(w, h);
    }

    public void CloseInventoryUI()
    {
        DiegeticBackpackController.CloseBackpack();
        hoveredSlot = null;
        if (hoverTooltipRt != null) hoverTooltipRt.gameObject.SetActive(false);
        if (inventoryModal == null) return;
        inventoryModal.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void HandleCraftingStationOpened(CraftingStationType station)
    {
        OpenInventoryUI(station);
    }

    private void HandleRecipeCrafted(CraftingRecipe recipe)
    {
        RefreshRecipeList();
        RefreshInventoryUI();
    }

    public void SetCategoryFilter(string category)
    {
        currentCategoryFilter = category;
        if (craftingStationTitleText != null)
        {
            craftingStationTitleText.text = currentStation switch
            {
                CraftingStationType.HandCrafting => "BACKPACK CRAFTING",
                CraftingStationType.CraftingTable => "BACKPACK CRAFTING",
                CraftingStationType.Campfire => "CAMPFIRE COOKING",
                CraftingStationType.Furnace => "SMELTING FURNACE",
                CraftingStationType.PurificationStation => "PURIFICATION",
                CraftingStationType.FuelProcessor => "FUEL PROCESSOR",
                _ => "BACKPACK CRAFTING"
            };
        }
        RefreshCategoryTabHighlights();
        RefreshRecipeList();
    }

    private Transform recipeScrollContent;

    private Transform EnsureRecipeScrollContent()
    {
        if (recipeListContainer == null) return null;
        if (recipeScrollContent != null) return recipeScrollContent;

        Transform existing = recipeListContainer.Find("RecipeScrollContent");
        if (existing != null)
        {
            recipeScrollContent = existing;
            return recipeScrollContent;
        }

        // Convert Recipe_List cleanly into a masked ScrollRect Viewport with a dedicated Content child!
        VerticalLayoutGroup oldVlg = recipeListContainer.GetComponent<VerticalLayoutGroup>();
        if (oldVlg != null) Destroy(oldVlg);
        if (recipeListContainer.GetComponent<RectMask2D>() == null) recipeListContainer.gameObject.AddComponent<RectMask2D>();
        if (recipeListContainer.GetComponent<Image>() == null)
        {
            Image vpImg = recipeListContainer.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
        }

        GameObject contentGo = new GameObject("RecipeScrollContent", typeof(RectTransform));
        contentGo.transform.SetParent(recipeListContainer, false);
        RectTransform cRt = contentGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(1f, 1f);
        cRt.pivot = new Vector2(0.5f, 1f);
        cRt.anchoredPosition = Vector2.zero;
        cRt.sizeDelta = new Vector2(0f, 500f);

        VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(2, 4, 4, 8);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = recipeListContainer.GetComponent<ScrollRect>() ?? recipeListContainer.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.scrollSensitivity = 32f;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.viewport = recipeListContainer.GetComponent<RectTransform>();
        sr.content = cRt;

        recipeScrollContent = contentGo.transform;
        return recipeScrollContent;
    }

    public void RefreshRecipeList()
    {
        if (recipeListContainer == null) return;
        Transform contentParent = EnsureRecipeScrollContent();
        if (contentParent == null) return;

        if (CraftingManager.Instance == null)
        {
            CraftingManager cm = FindAnyObjectByType<CraftingManager>();
            if (cm == null)
            {
                new GameObject("CraftingManager", typeof(CraftingManager));
            }
        }
        if (CraftingManager.Instance == null) return;
        if (CraftingManager.Instance.allRecipes == null || CraftingManager.Instance.allRecipes.Count == 0)
        {
            CraftingManager.Instance.LoadAllRecipes();
        }

        // Clear existing rows inside scrollable content
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            Destroy(contentParent.GetChild(i).gameObject);
        }

        bool isGuide = (currentCategoryFilter == "GUIDE");
        List<CraftingRecipe> recipes = isGuide
            ? CraftingManager.Instance.allRecipes
            : CraftingManager.Instance.GetRecipesForStation(currentStation);

        if (recipes == null || recipes.Count == 0) return;

        Inventory inv = Inventory.Instance;
        var ordered = new List<(CraftingRecipe recipe, bool canCraft)>();

        foreach (CraftingRecipe recipe in recipes)
        {
            if (recipe == null || recipe.resultItem == null) continue;

            if (!isGuide && currentCategoryFilter != "ALL")
            {
                bool matches = MatchesCraftingCategory(recipe, currentCategoryFilter);
                if (!matches) continue;
            }

            // Backpack Crafting accepts BOTH HandCrafting & CraftingTable recipes, plus Campfire recipes when near a lit Campfire!
            bool nearLitCampfire = currentStation == CraftingStationType.HandCrafting
                && PlayerStats.LocalPlayer != null
                && Campfire.FindNearestLitCampfire(PlayerStats.LocalPlayer.transform.position, 5.5f) != null;
            bool isAtStation = !isGuide && (
                recipe.requiredStation == currentStation ||
                (currentStation == CraftingStationType.HandCrafting && recipe.requiredStation == CraftingStationType.CraftingTable) ||
                (currentStation == CraftingStationType.CraftingTable && recipe.requiredStation == CraftingStationType.HandCrafting) ||
                (nearLitCampfire && recipe.requiredStation == CraftingStationType.Campfire));
            bool hasIngredients = (inv != null && recipe.CanCraft(inv));
            ordered.Add((recipe, isAtStation && hasIngredients));
        }

        // Craftable recipes float cleanly to top so players can craft immediately!
        ordered.Sort((a, b) => b.canCraft.CompareTo(a.canCraft));
        for (int i = 0; i < ordered.Count; i++)
        {
            BuildRecipeRowUI(contentParent, ordered[i].recipe, ordered[i].canCraft, isGuide);
        }
    }

    private void BuildRecipeRowUI(Transform listParent, CraftingRecipe recipe, bool canCraft, bool isGuideMode)
    {
        GameObject row = new GameObject("Recipe_" + recipe.recipeId, typeof(RectTransform), typeof(Image));
        row.transform.SetParent(listParent, false);

        RectTransform rt = row.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(468f, 60f);

        Image bg = row.GetComponent<Image>();
        bg.sprite = AshboundUITheme.GetRoundedCardSprite();
        bg.type = Image.Type.Sliced;
        bg.color = canCraft ? new Color(0.16f, 0.22f, 0.18f, 0.96f) : new Color(0.11f, 0.12f, 0.15f, 0.88f);

        // Result Item Icon (visual-first backpack crafting!)
        GameObject iconGo = new GameObject("ResultIcon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(row.transform, false);
        RectTransform icRt = iconGo.GetComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0f, 0.5f);
        icRt.anchorMax = new Vector2(0f, 0.5f);
        icRt.pivot = new Vector2(0f, 0.5f);
        icRt.anchoredPosition = new Vector2(8f, 0f);
        icRt.sizeDelta = new Vector2(40f, 40f);
        Image icImg = iconGo.GetComponent<Image>();
        icImg.preserveAspect = true;
        icImg.raycastTarget = false;
        if (recipe.resultItem != null && recipe.resultItem.icon != null)
        {
            icImg.sprite = recipe.resultItem.icon;
            icImg.color = Color.white;
        }
        else
        {
            icImg.color = new Color(1f, 1f, 1f, 0.15f);
        }

        // Name
        GameObject nameObj = new GameObject("RecipeName", typeof(RectTransform), typeof(Text));
        nameObj.transform.SetParent(row.transform, false);
        Text nameText = nameObj.GetComponent<Text>();
        nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 14);
        nameText.fontSize = 14;
        nameText.fontStyle = FontStyle.Bold;
        nameText.alignment = TextAnchor.MiddleLeft;
        nameText.color = canCraft ? new Color(1f, 0.88f, 0.42f) : new Color(0.84f, 0.86f, 0.90f);
        nameText.text = recipe.resultAmount > 1 ? $"{recipe.recipeName} (x{recipe.resultAmount})" : recipe.recipeName;
        RectTransform nRt = nameObj.GetComponent<RectTransform>();
        nRt.anchorMin = new Vector2(0f, 0.46f);
        nRt.anchorMax = new Vector2(0.82f, 0.98f);
        nRt.offsetMin = new Vector2(54f, 0f);
        nRt.offsetMax = Vector2.zero;

        // Requirements text cleanly placed below recipe name (zero overlap or tight vertical wrap!)
        GameObject reqObj = new GameObject("Requirements", typeof(RectTransform), typeof(Text));
        reqObj.transform.SetParent(row.transform, false);
        Text reqText = reqObj.GetComponent<Text>();
        reqText.font = nameText.font;
        reqText.fontSize = 12;
        reqText.alignment = TextAnchor.MiddleLeft;

        string reqStr = "";
        Inventory inv = Inventory.Instance;
        foreach (var ing in recipe.ingredients)
        {
            if (ing.item != null)
            {
                int has = inv != null ? inv.GetItemCount(ing.item) : 0;
                string check = has >= ing.amount ? "✓" : "✗";
                reqStr += $"{ing.item.itemName} {has}/{ing.amount}{check}   ";
            }
        }
        reqText.text = reqStr.TrimEnd();
        reqText.color = canCraft ? new Color(0.42f, 0.92f, 0.52f) : new Color(0.88f, 0.56f, 0.50f);

        RectTransform rRt = reqObj.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0f, 0.04f);
        rRt.anchorMax = new Vector2(0.82f, 0.50f);
        rRt.offsetMin = new Vector2(54f, 0f);
        rRt.offsetMax = Vector2.zero;

        // Craft button
        GameObject btnObj = new GameObject("CraftButton", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(row.transform, false);
        RectTransform bRt = btnObj.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.84f, 0.14f);
        bRt.anchorMax = new Vector2(0.985f, 0.86f);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.sprite = AshboundUITheme.GetPillSprite();
        btnImg.type = Image.Type.Sliced;
        btnImg.color = canCraft ? AshboundUITheme.EmberFlame : new Color(0.20f, 0.22f, 0.26f, 0.85f);

        Button btn = btnObj.GetComponent<Button>();
        btn.interactable = canCraft;
        btn.onClick.AddListener(() =>
        {
            if (CraftingManager.Instance != null && CraftingManager.Instance.TryCraft(recipe))
            {
                var pc = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.GetComponent<PlayerCharacterCustomizer>() : null;
                pc?.TriggerAttackPose(true, 0.25f);
                AshboundAudioManager.PlayBackpackSound(true);
                RefreshRecipeList();
                RefreshInventoryUI();
                RefreshHotbarUI();
            }
            else
            {
                ShowTemporaryPrompt("Missing resources to craft!", 2f);
            }
        });

        // Add drag handler to recipe row
        UIDragHandler rowDrag = row.GetComponent<UIDragHandler>() ?? row.AddComponent<UIDragHandler>();
        rowDrag.sourceType = DragSourceType.CraftingRecipe;
        rowDrag.recipe = recipe;

        GameObject btnLabel = new GameObject("Text", typeof(RectTransform), typeof(Text));
        btnLabel.transform.SetParent(btnObj.transform, false);
        Text blText = btnLabel.GetComponent<Text>();
        blText.font = nameText.font;
        blText.fontSize = 11;
        blText.fontStyle = FontStyle.Bold;
        blText.alignment = TextAnchor.MiddleCenter;
        blText.text = canCraft ? "Craft" : (isGuideMode ? "Info" : "-");
        blText.raycastTarget = false;
        blText.color = Color.white;
        RectTransform blRt = btnLabel.GetComponent<RectTransform>();
        blRt.anchorMin = Vector2.zero;
        blRt.anchorMax = Vector2.one;
        blRt.offsetMin = Vector2.zero;
        blRt.offsetMax = Vector2.zero;
    }

    private static bool MatchesCraftingCategory(CraftingRecipe recipe, string filter)
    {
        if (recipe == null || recipe.resultItem == null) return true;
        string id = ((recipe.recipeId ?? "") + " " + (recipe.resultItem.itemId ?? "") + " " + (recipe.recipeName ?? "")).ToLowerInvariant();
        ItemCategory cat = recipe.resultItem.category;

        bool isToolOrWeapon = cat == ItemCategory.Tool || cat == ItemCategory.Weapon ||
                              id.Contains("pickaxe") || id.Contains("axe") || id.Contains("shovel") ||
                              id.Contains("knife") || id.Contains("hammer") || id.Contains("rod") ||
                              id.Contains("sword") || id.Contains("spear") || id.Contains("bow") ||
                              id.Contains("arrow") || id.Contains("club") || id.Contains("shield");

        bool isBuilding = cat == ItemCategory.Building ||
                          id.Contains("campfire") || id.Contains("table") || id.Contains("furnace") ||
                          id.Contains("chest") || id.Contains("barricade") || id.Contains("purification") ||
                          id.Contains("processor") || id.Contains("rack") || id.Contains("collector") ||
                          id.Contains("shelter") || id.Contains("bridge");

        return filter switch
        {
            "TOOLS" => isToolOrWeapon,
            "BUILDING" => isBuilding && !isToolOrWeapon,
            "SURVIVAL" => !isToolOrWeapon && !isBuilding,
            _ => true
        };
    }

    public void RefreshInventoryUI()
    {
        if (inventorySlotsContainer == null || Inventory.Instance == null) return;

        var slots = Inventory.Instance.GetAllSlots();
        int childCount = inventorySlotsContainer.childCount;

        for (int i = 0; i < childCount; i++)
        {
            Transform slotTransform = inventorySlotsContainer.GetChild(i);
            Text label = slotTransform.GetComponentInChildren<Text>();
            Button btn = slotTransform.GetComponent<Button>();

            // Ensure ItemIcon image exists
            Transform iconTr = slotTransform.Find("ItemIcon");
            Image iconImg = iconTr != null ? iconTr.GetComponent<Image>() : null;
            if (iconImg == null)
            {
                GameObject iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(slotTransform, false);
                iconImg = iconGo.GetComponent<Image>();
                iconImg.raycastTarget = false;
                if (label != null) iconGo.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            }
            iconImg.preserveAspect = true;
            RectTransform iconRt = iconImg.rectTransform;
            iconRt.anchorMin = new Vector2(0.12f, 0.15f);
            iconRt.anchorMax = new Vector2(0.88f, 0.92f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            UIDragHandler drag = slotTransform.GetComponent<UIDragHandler>() ?? slotTransform.gameObject.AddComponent<UIDragHandler>();
            drag.sourceType = DragSourceType.InventorySlot;
            drag.slotIndex = i;

            bool isSelected = (selectedSlotType == DragSourceType.InventorySlot && selectedSlotIndex == i);

            // Selection Outline on Inventory Slot
            Outline outline = slotTransform.GetComponent<Outline>();
            if (outline == null && isSelected) outline = slotTransform.gameObject.AddComponent<Outline>();
            if (outline != null)
            {
                outline.enabled = isSelected;
                outline.effectColor = new Color(1f, 0.85f, 0.2f, 0.95f);
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }

            if (i < slots.Count && slots[i] != null && slots[i].item != null && slots[i].quantity > 0)
            {
                var s = slots[i];
                if (s.item.icon != null)
                {
                    iconImg.gameObject.SetActive(true);
                    iconImg.sprite = s.item.icon;
                    iconImg.color = Color.white;

                    if (label != null)
                    {
                        label.text = s.quantity > 1 ? $"x{s.quantity}" : "";
                        label.color = Color.white;
                        label.alignment = TextAnchor.LowerRight;
                        RectTransform lRt = label.rectTransform;
                        lRt.anchorMin = new Vector2(0f, 0f);
                        lRt.anchorMax = new Vector2(1f, 0.36f);
                        lRt.offsetMin = new Vector2(4f, 2f);
                        lRt.offsetMax = new Vector2(-4f, -2f);

                        Outline tOut = label.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
                        tOut.effectColor = new Color(0f, 0f, 0f, 0.85f);
                        tOut.effectDistance = new Vector2(1.5f, -1.5f);
                    }
                }
                else
                {
                    iconImg.gameObject.SetActive(false);
                    if (label != null)
                    {
                        label.text = $"{s.item.itemName}\nx{s.quantity}";
                        label.color = Color.white;
                        label.alignment = TextAnchor.MiddleCenter;
                        RectTransform lRt = label.rectTransform;
                        lRt.anchorMin = Vector2.zero;
                        lRt.anchorMax = Vector2.one;
                        lRt.offsetMin = Vector2.zero;
                        lRt.offsetMax = Vector2.zero;
                    }
                }

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    int capturedIdx = i;
                    btn.onClick.AddListener(() =>
                    {
                        OnSlotClicked(DragSourceType.InventorySlot, capturedIdx);
                    });
                }
            }
            else
            {
                iconImg.gameObject.SetActive(false);
                if (label != null)
                {
                    label.text = "";
                }
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    int capturedIdx = i;
                    btn.onClick.AddListener(() =>
                    {
                        OnSlotClicked(DragSourceType.InventorySlot, capturedIdx);
                    });
                }
            }
        }
    }

    public void OnSlotLeftClicked(UIDragHandler handler)
    {
        if (handler == null) return;
        OnSlotClicked(handler.sourceType, handler.slotIndex);
    }

    public void OnSlotClicked(DragSourceType type, int index)
    {
        selectedSlotType = type;
        selectedSlotIndex = index;

        if (type == DragSourceType.HotbarSlot && Inventory.Instance != null)
        {
            Inventory.Instance.SelectHotbarSlot(index);
        }

        RefreshInventoryUI();
        RefreshHotbarUI();
    }

    public void OnSlotPointerEnter(UIDragHandler handler)
    {
        hoveredSlot = handler;
    }

    public void OnSlotPointerExit(UIDragHandler handler)
    {
        if (hoveredSlot == handler)
        {
            hoveredSlot = null;
        }
    }

    private void HandleDropInput()
    {
        if (isPaused || (pauseModal != null && pauseModal.activeSelf) || 
            (settingsModal != null && settingsModal.activeSelf) || 
            (deathModal != null && deathModal.activeSelf))
        {
            return;
        }

        if (Inventory.Instance == null) return;

        bool dropAll = AshboundInput.GetAction(GameAction.Crouch) || Input.GetKey(KeyCode.RightControl);

        // Case 1: Inventory modal is open
        if (inventoryModal != null && inventoryModal.activeSelf)
        {
            // 1. If currently hovering mouse over a slot:
            if (hoveredSlot != null)
            {
                if (hoveredSlot.sourceType == DragSourceType.InventorySlot)
                {
                    var slots = Inventory.Instance.GetAllSlots();
                    int qty = (hoveredSlot.slotIndex >= 0 && hoveredSlot.slotIndex < slots.Count && slots[hoveredSlot.slotIndex] != null) ? slots[hoveredSlot.slotIndex].quantity : 0;
                    if (qty > 0)
                    {
                        Inventory.Instance.DropFromInventory(hoveredSlot.slotIndex, dropAll ? qty : 1);
                    }
                }
                else if (hoveredSlot.sourceType == DragSourceType.HotbarSlot)
                {
                    int qty = (hoveredSlot.slotIndex >= 0 && hoveredSlot.slotIndex < 6 && Inventory.Instance.hotbarSlots[hoveredSlot.slotIndex] != null) ? Inventory.Instance.hotbarSlots[hoveredSlot.slotIndex].quantity : 0;
                    if (qty > 0)
                    {
                        Inventory.Instance.DropFromHotbar(hoveredSlot.slotIndex, dropAll ? qty : 1);
                    }
                }
            }
            // 2. Else if a slot was clicked and selected:
            else if (selectedSlotIndex >= 0)
            {
                if (selectedSlotType == DragSourceType.InventorySlot)
                {
                    var slots = Inventory.Instance.GetAllSlots();
                    int qty = (selectedSlotIndex < slots.Count && slots[selectedSlotIndex] != null) ? slots[selectedSlotIndex].quantity : 0;
                    if (qty > 0)
                    {
                        Inventory.Instance.DropFromInventory(selectedSlotIndex, dropAll ? qty : 1);
                    }
                }
                else if (selectedSlotType == DragSourceType.HotbarSlot)
                {
                    int qty = (selectedSlotIndex < 6 && Inventory.Instance.hotbarSlots[selectedSlotIndex] != null) ? Inventory.Instance.hotbarSlots[selectedSlotIndex].quantity : 0;
                    if (qty > 0)
                    {
                        Inventory.Instance.DropFromHotbar(selectedSlotIndex, dropAll ? qty : 1);
                    }
                }
            }
            // 3. Fallback to active hotbar slot
            else
            {
                int activeIdx = Inventory.Instance.activeHotbarIndex;
                int qty = (activeIdx >= 0 && activeIdx < 6 && Inventory.Instance.hotbarSlots[activeIdx] != null) ? Inventory.Instance.hotbarSlots[activeIdx].quantity : 0;
                if (qty > 0)
                {
                    Inventory.Instance.DropFromHotbar(activeIdx, dropAll ? qty : 1);
                }
            }

            RefreshInventoryUI();
            RefreshHotbarUI();
        }
        // Case 2: In-Game (Inventory modal is closed)
        else
        {
            int activeIdx = Inventory.Instance.activeHotbarIndex;
            int qty = (activeIdx >= 0 && activeIdx < 6 && Inventory.Instance.hotbarSlots[activeIdx] != null) ? Inventory.Instance.hotbarSlots[activeIdx].quantity : 0;
            if (qty > 0)
            {
                Inventory.Instance.DropFromHotbar(activeIdx, dropAll ? qty : 1);
                RefreshHotbarUI();
            }
        }
    }

    public void OnSlotRightClicked(UIDragHandler handler)
    {
        if (handler == null || Inventory.Instance == null) return;

        if (handler.sourceType == DragSourceType.InventorySlot)
        {
            var slots = Inventory.Instance.GetAllSlots();
            if (handler.slotIndex < 0 || handler.slotIndex >= slots.Count) return;
            var s = slots[handler.slotIndex];
            if (s == null || s.item == null || s.quantity <= 0) return;

            ItemData item = s.item;

            // 1. If consumable (food / meat)
            bool isFood = item.isConsumable ||
                item.category == ItemCategory.Consumable ||
                MeatDataHelper.ResolveMeatInfo(item, out _, out _);

            if (isFood)
            {
                if (TryConsumeFoodFromUI(item))
                {
                    Inventory.Instance.ConsumeInventorySlot(handler.slotIndex);
                    RefreshInventoryUI();
                    RefreshHotbarUI();
                }
                return;
            }

            // 2. Equip wearable Armor (Head / Chest) & Shields (OffHand) directly into the left Equipment panel!
            EquipmentSlotType resolvedSlot = Inventory.ResolveEquipmentSlot(item);
            bool isWearable = item.category == ItemCategory.Armor ||
                              resolvedSlot == EquipmentSlotType.Head ||
                              resolvedSlot == EquipmentSlotType.Chest ||
                              resolvedSlot == EquipmentSlotType.OffHand;
            if (isWearable && Inventory.Instance.EquipFromSlot(isHotbar: false, handler.slotIndex))
            {
                ShowTemporaryPrompt($"🛡️ Equipped {item.itemName}!", 1.6f);
                RefreshEquipmentUI();
                RefreshInventoryUI();
                RefreshHotbarUI();
                return;
            }

            // 3. All other items (Axe, Pickaxe, Knife, Wood, Seeds, etc.):
            // Transfer down to Hotbar quick slots so player can hold it!
            int emptyHotbar = Inventory.Instance.GetFirstEmptyHotbarIndex();
            if (emptyHotbar != -1)
            {
                Inventory.Instance.MoveInventoryToHotbarSlot(handler.slotIndex, emptyHotbar);
                ShowTemporaryPrompt($"🎒 Moved {item.itemName} to Quick Slot {emptyHotbar + 1}!", 1.4f);
            }
            else
            {
                int activeIdx = Inventory.Instance.activeHotbarIndex;
                Inventory.Instance.MoveInventoryToHotbarSlot(handler.slotIndex, activeIdx);
                ShowTemporaryPrompt($"🔄 Swapped {item.itemName} to Active Slot {activeIdx + 1}!", 1.4f);
            }
            RefreshInventoryUI();
            RefreshHotbarUI();
            return;
        }
        else if (handler.sourceType == DragSourceType.HotbarSlot)
        {
            if (handler.slotIndex < 0 || handler.slotIndex >= 6) return;
            var s = Inventory.Instance.hotbarSlots[handler.slotIndex];
            if (s == null || s.item == null || s.quantity <= 0) return;

            ItemData item = s.item;

            bool isFood = item.isConsumable ||
                item.category == ItemCategory.Consumable ||
                MeatDataHelper.ResolveMeatInfo(item, out _, out _);

            if (isFood)
            {
                if (TryConsumeFoodFromUI(item))
                {
                    Inventory.Instance.ConsumeHotbarSlot(handler.slotIndex);
                    RefreshInventoryUI();
                    RefreshHotbarUI();
                }
                return;
            }

            EquipmentSlotType resolvedSlot = Inventory.ResolveEquipmentSlot(item);
            bool isWearable = item.category == ItemCategory.Armor ||
                              resolvedSlot == EquipmentSlotType.Head ||
                              resolvedSlot == EquipmentSlotType.Chest ||
                              resolvedSlot == EquipmentSlotType.OffHand;

            if (isWearable && Inventory.Instance.EquipFromSlot(isHotbar: true, handler.slotIndex))
            {
                ShowTemporaryPrompt($"🛡️ Equipped {item.itemName}!", 1.6f);
                RefreshEquipmentUI();
                RefreshInventoryUI();
                RefreshHotbarUI();
                return;
            }

            // In Hotbar: simply select this slot
            Inventory.Instance.SelectHotbarSlot(handler.slotIndex);
            ShowTemporaryPrompt($"✋ Selected {item.itemName}!", 1.2f);
            RefreshHotbarUI();
        }
    }

    public void RefreshEquipmentUI()
    {
        if (Inventory.Instance == null) return;

        UpdateEquipmentSlotUI(headSlotText, headSlotIcon, Inventory.Instance.equippedHead, EquipmentSlotType.Head);
        UpdateEquipmentSlotUI(chestSlotText, chestSlotIcon, Inventory.Instance.equippedChest, EquipmentSlotType.Chest);
        UpdateEquipmentSlotUI(mainHandSlotText, mainHandSlotIcon, Inventory.Instance.equippedMainHand, EquipmentSlotType.MainHand);
        UpdateEquipmentSlotUI(offHandSlotText, offHandSlotIcon, Inventory.Instance.equippedOffHand, EquipmentSlotType.OffHand);

        // Update Mannequin Silhouette and Overlays
        if (characterPreviewImage != null)
        {
            bool hasGear = Inventory.Instance.equippedHead != null || Inventory.Instance.equippedChest != null || 
                           Inventory.Instance.equippedMainHand != null || Inventory.Instance.equippedOffHand != null;
            characterPreviewImage.color = hasGear ? Color.white : new Color(0.75f, 0.82f, 0.92f, 0.95f);
        }

        UpdateGearOverlay(headGearOverlay, Inventory.Instance.equippedHead);
        UpdateGearOverlay(chestGearOverlay, Inventory.Instance.equippedChest);
        UpdateGearOverlay(weaponGearOverlay, Inventory.Instance.equippedMainHand);
        UpdateGearOverlay(shieldGearOverlay, Inventory.Instance.equippedOffHand);

        float totalDef = Inventory.Instance.GetTotalArmorDefense();
        float armorHpBonus = Inventory.Instance.GetTotalArmorHealthBonus();
        float bonusAtk = Inventory.Instance.GetWeaponAttackPower();
        float baseAtk = 10f;

        if (equipmentHealthStatText != null)
        {
            PlayerStats ps = PlayerStats.LocalPlayer;
            float curHp = ps != null ? ps.currentHealth : 100f;
            float maxHp = ps != null ? ps.maxHealth : (100f + armorHpBonus);
            equipmentHealthStatText.text = armorHpBonus > 0f
                ? $"❤️ HP: {curHp:F0} / {maxHp:F0} (+{armorHpBonus:F0})"
                : $"❤️ HP: {curHp:F0} / {maxHp:F0}";
        }

        if (equipmentDefenseStatText != null)
        {
            equipmentDefenseStatText.text = $"🛡️ Defense: +{totalDef:F0}";
        }

        if (equipmentAttackStatText != null)
        {
            equipmentAttackStatText.text = $"⚔️ Attack: {baseAtk + bonusAtk:F0}";
        }
    }

    private void UpdateGearOverlay(Image overlay, ItemData item)
    {
        if (overlay == null) return;
        if (item != null)
        {
            overlay.gameObject.SetActive(true);
            if (item.icon != null)
            {
                overlay.sprite = item.icon;
                if ((overlay == headGearOverlay || overlay == chestGearOverlay) &&
                    PlayerStats.LocalPlayer != null && PlayerStats.LocalPlayer.hasArmorTint)
                {
                    overlay.color = PlayerStats.LocalPlayer.equippedArmorTint;
                }
                else
                {
                    overlay.color = Color.white;
                }
            }
            else
            {
                overlay.color = new Color(1f, 0.85f, 0.35f, 0.95f);
            }
        }
        else
        {
            overlay.gameObject.SetActive(false);
        }
    }

    private void UpdateEquipmentSlotUI(Text label, Image icon, ItemData equipped, EquipmentSlotType slotType)
    {
        if (label != null)
        {
            string slotLabel = slotType switch
            {
                EquipmentSlotType.Head => "🪖 Head",
                EquipmentSlotType.Chest => "🛡️ Chest",
                EquipmentSlotType.MainHand => "🗡️ Main",
                EquipmentSlotType.OffHand => "🛡️ Off",
                _ => slotType.ToString()
            };
            label.text = equipped != null ? "" : slotLabel;
            label.color = new Color(0.72f, 0.78f, 0.86f, 0.90f);
            label.raycastTarget = false;
        }

        if (icon != null)
        {
            icon.sprite = AshboundUITheme.GetRoundedCardSprite();
            icon.type = Image.Type.Sliced;
            icon.color = equipped != null ? new Color(0.16f, 0.22f, 0.28f, 0.98f) : new Color(0.11f, 0.13f, 0.18f, 0.94f);

            Transform itemIconTr = icon.transform.Find("ItemIcon");
            Image itemImg = itemIconTr != null ? itemIconTr.GetComponent<Image>() : null;
            if (itemImg == null)
            {
                GameObject icGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
                icGo.transform.SetParent(icon.transform, false);
                RectTransform icRt = icGo.GetComponent<RectTransform>();
                icRt.anchorMin = new Vector2(0.14f, 0.14f);
                icRt.anchorMax = new Vector2(0.86f, 0.86f);
                icRt.offsetMin = Vector2.zero;
                icRt.offsetMax = Vector2.zero;
                itemImg = icGo.GetComponent<Image>();
                itemImg.preserveAspect = true;
                itemImg.raycastTarget = false;
            }

            if (equipped != null && equipped.icon != null)
            {
                itemImg.gameObject.SetActive(true);
                itemImg.sprite = equipped.icon;
                itemImg.color = Color.white;
            }
            else
            {
                itemImg.gameObject.SetActive(false);
                if (equipped != null && label != null)
                {
                    label.text = equipped.itemName;
                    label.color = new Color(1f, 0.85f, 0.4f);
                }
            }

            UIDragHandler drag = icon.GetComponent<UIDragHandler>() ?? icon.gameObject.AddComponent<UIDragHandler>();
            drag.sourceType = DragSourceType.EquipmentSlot;
            drag.equipmentSlotType = slotType;

            Button btn = icon.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                if (equipped != null)
                {
                    btn.onClick.AddListener(() =>
                    {
                        Inventory.Instance.UnequipItem(slotType);
                        RefreshEquipmentUI();
                        RefreshInventoryUI();
                        RefreshHotbarUI();
                    });
                }
            }
        }
    }

    private void EnsureHoverTooltipUI()
    {
        if (hoverTooltipRt != null) return;
        Canvas canvas = GetComponentInParent<Canvas>() ?? (inventoryModal != null ? inventoryModal.GetComponentInParent<Canvas>() : null) ?? FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject tipGo = new GameObject("Ashbound_FloatingHoverTooltip", typeof(RectTransform), typeof(Image));
        tipGo.transform.SetParent(canvas.transform, false);
        tipGo.transform.SetAsLastSibling();

        hoverTooltipRt = tipGo.GetComponent<RectTransform>();
        hoverTooltipRt.anchorMin = Vector2.zero;
        hoverTooltipRt.anchorMax = Vector2.zero;
        hoverTooltipRt.pivot = new Vector2(0f, 1f);
        hoverTooltipRt.sizeDelta = new Vector2(284f, 130f);

        Image bg = tipGo.GetComponent<Image>();
        bg.sprite = AshboundUITheme.GetRoundedCardSprite();
        bg.type = Image.Type.Sliced;
        bg.color = new Color(0.06f, 0.08f, 0.12f, 0.96f);
        bg.raycastTarget = false;

        Outline border = tipGo.AddComponent<Outline>();
        border.effectColor = new Color(0.88f, 0.68f, 0.24f, 0.85f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        VerticalLayoutGroup vlg = tipGo.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(12, 12, 10, 10);
        vlg.spacing = 4f;
        vlg.childAlignment = TextAnchor.UpperLeft;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;

        ContentSizeFitter csf = tipGo.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 14);

        GameObject tGo = new GameObject("TooltipTitle", typeof(RectTransform), typeof(Text));
        tGo.transform.SetParent(tipGo.transform, false);
        hoverTooltipTitle = tGo.GetComponent<Text>();
        hoverTooltipTitle.font = font;
        hoverTooltipTitle.fontSize = 15;
        hoverTooltipTitle.fontStyle = FontStyle.Bold;
        hoverTooltipTitle.color = new Color(1f, 0.86f, 0.38f);
        hoverTooltipTitle.raycastTarget = false;

        GameObject bGo = new GameObject("TooltipBody", typeof(RectTransform), typeof(Text));
        bGo.transform.SetParent(tipGo.transform, false);
        hoverTooltipBody = bGo.GetComponent<Text>();
        hoverTooltipBody.font = font;
        hoverTooltipBody.fontSize = 12;
        hoverTooltipBody.color = new Color(0.86f, 0.90f, 0.96f);
        hoverTooltipBody.supportRichText = true;
        hoverTooltipBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        hoverTooltipBody.raycastTarget = false;

        tipGo.SetActive(false);
    }

    private void UpdateHoverTooltip()
    {
        bool canShow = hoveredSlot != null && currentDraggingSource == null &&
                       (inventoryModal != null && inventoryModal.activeSelf || Cursor.visible);
        if (!canShow)
        {
            if (hoverTooltipRt != null && hoverTooltipRt.gameObject.activeSelf)
                hoverTooltipRt.gameObject.SetActive(false);
            return;
        }

        if (!TryBuildTooltipInfo(hoveredSlot, out string title, out string body))
        {
            if (hoverTooltipRt != null && hoverTooltipRt.gameObject.activeSelf)
                hoverTooltipRt.gameObject.SetActive(false);
            return;
        }

        EnsureHoverTooltipUI();
        if (hoverTooltipRt == null) return;

        if (!hoverTooltipRt.gameObject.activeSelf)
        {
            hoverTooltipRt.gameObject.SetActive(true);
            hoverTooltipRt.transform.SetAsLastSibling();
        }

        hoverTooltipTitle.text = title;
        hoverTooltipBody.text = body;

        Canvas.ForceUpdateCanvases();
        float w = hoverTooltipRt.sizeDelta.x;
        float h = Mathf.Max(70f, hoverTooltipRt.rect.height);

        Vector2 mp = Input.mousePosition;
        float x = mp.x + 18f;
        float y = mp.y - 14f;
        if (x + w + 12f > Screen.width) x = Mathf.Max(12f, mp.x - w - 16f);
        if (y - h - 12f < 0f) y = Mathf.Min(Screen.height - 12f, h + 18f);
        hoverTooltipRt.position = new Vector3(x, y, 0f);
    }

    private static bool TryBuildTooltipInfo(UIDragHandler slot, out string title, out string body)
    {
        title = null;
        body = null;
        if (slot == null || Inventory.Instance == null) return false;

        ItemData item = null;
        int qty = 0;
        string hint = null;

        if (slot.sourceType == DragSourceType.InventorySlot)
        {
            var slots = Inventory.Instance.GetAllSlots();
            if (slot.slotIndex >= 0 && slot.slotIndex < slots.Count && slots[slot.slotIndex] != null)
            {
                item = slots[slot.slotIndex].item;
                qty = slots[slot.slotIndex].quantity;
            }
            if (item != null)
            {
                EquipmentSlotType eq = Inventory.ResolveEquipmentSlot(item);
                bool wearable = item.category == ItemCategory.Armor || eq == EquipmentSlotType.Head || eq == EquipmentSlotType.Chest || eq == EquipmentSlotType.OffHand;
                bool food = item.isConsumable || item.category == ItemCategory.Consumable || MeatDataHelper.ResolveMeatInfo(item, out _, out _);
                hint = wearable ? "[RMB] Equip  •  [Q] Drop" : (food ? "[RMB] Consume  •  [Q] Drop" : "[RMB] Move to Hotbar  •  [Q] Drop");
            }
        }
        else if (slot.sourceType == DragSourceType.HotbarSlot)
        {
            if (slot.slotIndex >= 0 && slot.slotIndex < 6 && Inventory.Instance.hotbarSlots[slot.slotIndex] != null)
            {
                item = Inventory.Instance.hotbarSlots[slot.slotIndex].item;
                qty = Inventory.Instance.hotbarSlots[slot.slotIndex].quantity;
            }
            if (item != null)
            {
                EquipmentSlotType eq = Inventory.ResolveEquipmentSlot(item);
                bool wearable = item.category == ItemCategory.Armor || eq == EquipmentSlotType.Head || eq == EquipmentSlotType.Chest || eq == EquipmentSlotType.OffHand;
                bool food = item.isConsumable || item.category == ItemCategory.Consumable || MeatDataHelper.ResolveMeatInfo(item, out _, out _);
                hint = wearable ? "[RMB] Equip  •  [Q] Drop" : (food ? "[RMB] Consume  •  [Q] Drop" : "[LMB] Select  •  [Q] Drop");
            }
        }
        else if (slot.sourceType == DragSourceType.EquipmentSlot)
        {
            item = Inventory.Instance.GetEquippedItem(slot.equipmentSlotType);
            qty = item != null ? 1 : 0;
            if (item != null) hint = "[Click] Unequip to Backpack  •  Drag out to Drop";
        }
        else if (slot.sourceType == DragSourceType.CraftingRecipe && slot.recipe != null && slot.recipe.resultItem != null)
        {
            item = slot.recipe.resultItem;
            qty = Mathf.Max(1, slot.recipe.resultAmount);
            hint = "Click [Craft] to craft  •  Drag to Backpack/Hotbar";
        }

        if (item == null) return false;
        title = qty > 1 ? $"{item.itemName} (x{qty})" : item.itemName;

        var lines = new List<string>();
        EquipmentSlotType resolvedEq = Inventory.ResolveEquipmentSlot(item);
        string catLabel = resolvedEq != EquipmentSlotType.None ? $"{item.category} • {resolvedEq}" : item.category.ToString();
        lines.Add($"<color=#94A3B8>{catLabel}</color>");

        float def = Inventory.GetItemDefenseValue(item);
        float hpBonus = Inventory.GetItemHealthBonus(item);
        if (def > 0f) lines.Add($"<color=#5EEAD4>🛡️ Defense +{def:F0}</color>");
        if (hpBonus > 0f) lines.Add($"<color=#FCA5A5>❤️ Max Health +{hpBonus:F0}</color>");
        if (item.toolAttackPower > 0f) lines.Add($"<color=#FDBA74>⚔️ Attack +{item.toolAttackPower:F0}</color>");
        if (item.isConsumable)
        {
            var statsParts = new List<string>();
            if (item.hungerRestored > 0f) statsParts.Add($"+{item.hungerRestored:F0} Hunger");
            if (item.thirstRestored > 0f) statsParts.Add($"+{item.thirstRestored:F0} Thirst");
            if (item.healthRestored > 0f) statsParts.Add($"+{item.healthRestored:F0} HP");
            if (statsParts.Count > 0) lines.Add($"<color=#86EFAC>{string.Join("  •  ", statsParts)}</color>");
        }
        if (item.isFuel) lines.Add("<color=#FDE047>🔥 Campfire / Furnace Fuel</color>");

        if (!string.IsNullOrWhiteSpace(item.description))
            lines.Add(item.description);

        if (!string.IsNullOrEmpty(hint))
            lines.Add($"<color=#FACC15>{hint}</color>");

        body = string.Join("\n", lines);
        return true;
    }

    // =========================================================================
    // DAMAGE FLASH FX
    // =========================================================================
    public void TriggerDamageFlash(float intensity = 0.55f)
    {
        if (damageFlashImage == null) return;
        if (damageFlashCoroutine != null) StopCoroutine(damageFlashCoroutine);
        damageFlashCoroutine = StartCoroutine(DamageFlashRoutine(Mathf.Min(intensity, 0.24f)));
    }

    private System.Collections.IEnumerator DamageFlashRoutine(float peakAlpha)
    {
        float elapsed = 0f;
        float duration = 0.22f;
        Color c = damageFlashImage.color;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;
            float alpha = t < 0.2f ? Mathf.Lerp(0f, peakAlpha, t / 0.2f) : Mathf.Lerp(peakAlpha, 0f, (t - 0.2f) / 0.8f);
            c.a = alpha;
            damageFlashImage.color = c;
            yield return null;
        }

        c.a = 0f;
        damageFlashImage.color = c;
        damageFlashCoroutine = null;
    }

    // =========================================================================
    // PAUSE MENU & SETTINGS
    // =========================================================================
    public void TogglePauseMenu()
    {
        if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (pauseModal == null) AutoDiscoverHUDReferences();
        if (pauseModal == null)
        {
            Debug.LogWarning("[UIManager] PauseModal is null and could not be found!");
            return;
        }
        EnsurePauseSaveButtons();
        isPaused = true;
        Time.timeScale = NetworkGameBridge.IsOnlineSession ? 1f : 0f;
        pauseModal.SetActive(true);
        if (settingsModal != null) settingsModal.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void EnsurePauseSaveButtons()
    {
        if (pauseModal == null) return;

        // Clean short survival labels on Pause Modal + crisp spacing so zero text overlaps
        Transform card = FindChildRecursive(pauseModal.transform, "Pause_Panel");
        if (card != null)
        {
            RectTransform cardRt = card.GetComponent<RectTransform>();
            if (cardRt != null) cardRt.sizeDelta = new Vector2(360f, 440f);
            VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 12f;
                vlg.padding = new RectOffset(24, 24, 24, 24);
            }
        }
        Transform titleTr = FindChildRecursive(pauseModal.transform, "PauseTitle");
        if (titleTr != null)
        {
            Text pt = titleTr.GetComponent<Text>();
            if (pt != null) pt.text = "PAUSED";
        }
        if (resumeButton != null) SetPauseButtonVisual(resumeButton.gameObject, "Resume", new Color(0.22f, 0.48f, 0.34f, 0.96f), ResumeGame);
        if (openSettingsButton != null) SetPauseButtonVisual(openSettingsButton.gameObject, "Settings", new Color(0.18f, 0.22f, 0.30f, 0.96f), OpenSettings);
        if (pauseQuitButton != null) SetPauseButtonVisual(pauseQuitButton.gameObject, "Exit", new Color(0.50f, 0.18f, 0.18f, 0.96f), QuitGame);

        Transform existingSave = FindChildRecursive(pauseModal.transform, "SaveGame_Button");
        if (existingSave != null) return;

        Transform templateTr = openSettingsButton != null ? openSettingsButton.transform
            : FindChildRecursive(pauseModal.transform, "Settings_Button");
        if (templateTr == null) return;

        Transform container = templateTr.parent;
        int insertIdx = openSettingsButton != null ? openSettingsButton.transform.GetSiblingIndex() : container.childCount;

        GameObject saveGo = Instantiate(templateTr.gameObject, container);
        saveGo.name = "SaveGame_Button";
        saveGo.transform.SetSiblingIndex(insertIdx);
        SetPauseButtonVisual(saveGo, "Save", new Color(0.16f, 0.36f, 0.26f, 0.96f), OnSaveGameClicked);

        GameObject menuGo = Instantiate(templateTr.gameObject, container);
        menuGo.name = "MainMenu_Button";
        menuGo.transform.SetSiblingIndex(pauseQuitButton != null ? pauseQuitButton.transform.GetSiblingIndex() : container.childCount - 1);
        SetPauseButtonVisual(menuGo, "Main Menu", new Color(0.18f, 0.25f, 0.36f, 0.96f), OnSaveAndMainMenuClicked);
    }

    private static void SetPauseButtonVisual(GameObject btnGo, string label, Color bgTint, UnityEngine.Events.UnityAction action)
    {
        if (btnGo == null) return;
        Image img = btnGo.GetComponent<Image>();
        if (img != null) img.color = bgTint;

        Text lbl = btnGo.GetComponentInChildren<Text>(true);
        if (lbl != null)
        {
            lbl.text = label;
            lbl.color = Color.white;
        }

        Button btn = btnGo.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); action?.Invoke(); });
        }
    }

    public void OnSaveGameClicked()
    {
        bool ok = AshboundSaveSystem.SaveGameToDisk();
        if (pauseModal != null)
        {
            Transform badge = pauseModal.transform.Find("ModeStatusBanner");
            Text bt = badge != null ? badge.GetComponent<Text>() : null;
            if (bt != null) bt.text = ok ? "Saved!" : "Save failed";
        }
        ShowTemporaryPrompt(ok ? "Saved!" : "Save failed", 2.0f);
    }

    public void OnSaveAndMainMenuClicked()
    {
        AshboundSaveSystem.SaveGameToDisk();
        Time.timeScale = 1f;
        isPaused = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    public void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pauseModal != null) pauseModal.SetActive(false);
        if (settingsModal != null) settingsModal.SetActive(false);

        if (inventoryModal == null || !inventoryModal.activeSelf)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void OpenSettings()
    {
        EnsureUnifiedSettingsPanel();
        if (settingsModal != null) settingsModal.SetActive(true);
        if (pauseModal != null) pauseModal.SetActive(false);
    }

    public void CloseSettings()
    {
        AshboundInput.IsListeningForRebind = false;
        if (settingsModal != null) settingsModal.SetActive(false);
        if (pauseModal != null) pauseModal.SetActive(true);
    }

    private void EnsureUnifiedSettingsPanel()
    {
        if (settingsModal == null) return;
        if (settingsModal.GetComponentInChildren<AshboundSettingsPanelUI>(true) != null) return;

        Transform legacyBox = settingsModal.transform.Find("Settings_Panel");
        if (legacyBox != null) legacyBox.gameObject.SetActive(false);

        AshboundSettingsPanelUI.AttachOrCreate(settingsModal.transform, centeredModal: true, onClose: CloseSettings);
    }

    private void InitSettingsUI()
    {
        // 1. Graphics Quality
        if (qualityDropdown != null)
        {
            qualityDropdown.ClearOptions();
            var names = new List<string>(QualitySettings.names);
            if (names.Count == 0)
            {
                names.AddRange(new[] { "Low", "Medium", "High", "Ultra" });
            }
            qualityDropdown.AddOptions(names);
            int currentLevel = PlayerPrefs.GetInt("Ashbound_Quality", QualitySettings.GetQualityLevel());
            currentLevel = Mathf.Clamp(currentLevel, 0, names.Count - 1);
            qualityDropdown.value = currentLevel;
            qualityDropdown.onValueChanged.RemoveAllListeners();
            qualityDropdown.onValueChanged.AddListener(SetQualityLevel);
        }

        // 2. Fullscreen
        if (fullscreenToggle != null)
        {
            bool isFull = PlayerPrefs.GetInt("Ashbound_Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            fullscreenToggle.isOn = isFull;
            fullscreenToggle.onValueChanged.RemoveAllListeners();
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }

        // 3. Audio Volume
        if (volumeSlider != null)
        {
            float vol = PlayerPrefs.GetFloat("Ashbound_Volume", AudioListener.volume);
            volumeSlider.value = vol;
            if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(vol * 100f)}%";
            volumeSlider.onValueChanged.RemoveAllListeners();
            volumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        // 4. Mouse Sensitivity
        if (mouseSensitivitySlider != null)
        {
            MouseLook ml = FindAnyObjectByType<MouseLook>();
            float sens = PlayerPrefs.GetFloat("Ashbound_MouseSens", ml != null ? ml.mouseSensitivity : 100f);
            mouseSensitivitySlider.minValue = 20f;
            mouseSensitivitySlider.maxValue = 300f;
            mouseSensitivitySlider.value = sens;
            if (sensitivityValueText != null) sensitivityValueText.text = $"{Mathf.RoundToInt(sens)}";
            mouseSensitivitySlider.onValueChanged.RemoveAllListeners();
            mouseSensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        }
    }

    public void SetQualityLevel(int level)
    {
        QualitySettings.SetQualityLevel(level, true);
        PlayerPrefs.SetInt("Ashbound_Quality", level);
        PlayerPrefs.Save();
        Debug.Log($"[Settings] Graphics Quality set to: {QualitySettings.names[level]} ({level})");
    }

    public void SetFullscreen(bool isFull)
    {
        Screen.fullScreen = isFull;
        PlayerPrefs.SetInt("Ashbound_Fullscreen", isFull ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[Settings] Fullscreen set to: {isFull}");
    }

    public void SetMasterVolume(float vol)
    {
        AudioListener.volume = vol;
        if (volumeValueText != null) volumeValueText.text = $"{Mathf.RoundToInt(vol * 100f)}%";
        PlayerPrefs.SetFloat("Ashbound_Volume", vol);
        PlayerPrefs.Save();
    }

    public void SetMouseSensitivity(float sens)
    {
        MouseLook ml = FindAnyObjectByType<MouseLook>();
        if (ml != null) ml.mouseSensitivity = sens;
        if (sensitivityValueText != null) sensitivityValueText.text = $"{Mathf.RoundToInt(sens)}";
        PlayerPrefs.SetFloat("Ashbound_MouseSens", sens);
        PlayerPrefs.Save();
    }

    // =========================================================================
    // DEATH SCREEN / GAME OVER
    // =========================================================================
    public void ShowDeathScreen(int daysSurvived, string cause)
    {
        if (deathModal != null)
        {
            deathModal.SetActive(true);
            if (deathDaysSurvivedText != null)
            {
                deathDaysSurvivedText.text = $"DAYS SURVIVED: {daysSurvived}";
            }
            if (deathReasonText != null)
            {
                deathReasonText.text = $"CAUSE OF DEATH: {cause.ToUpper()}";
            }
        }

        Time.timeScale = NetworkGameBridge.IsOnlineSession ? 1f : 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void HideDeathScreen()
    {
        if (deathModal != null) deathModal.SetActive(false);
        Time.timeScale = 1f;
        if (GameManager.Instance != null) GameManager.Instance.isGameOver = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnDeathRespawnClicked()
    {
        PlayerStats stats = FindAnyObjectByType<PlayerStats>();
        if (stats != null)
        {
            stats.RespawnAtCampfire();
        }
        else
        {
            HideDeathScreen();
        }
    }

    public void OnDeathRestartClicked()
    {
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Debug.Log("[Game] Quitting Ashbound...");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }


    // =========================================================================
    // HOTBAR UI
    // =========================================================================
    public void RefreshHotbarUI()
    {
        if (hotbarContainer == null) AutoDiscoverHUDReferences();
        if (hotbarContainer == null || Inventory.Instance == null) return;

        int childCount = hotbarContainer.childCount;
        int activeIdx = Inventory.Instance.activeHotbarIndex;

        for (int i = 0; i < childCount && i < 6; i++)
        {
            Transform slotTransform = hotbarContainer.GetChild(i);
            
            // Resolve label (explicitly avoiding SlotNum)
            Text label = null;
            Transform itemTextTr = slotTransform.Find("ItemText");
            if (itemTextTr != null)
            {
                label = itemTextTr.GetComponent<Text>();
            }
            else
            {
                foreach (Text t in slotTransform.GetComponentsInChildren<Text>(true))
                {
                    if (t.name != "SlotNum")
                    {
                        label = t;
                        break;
                    }
                }
            }

            // Resolve or instantiate icon Image
            Transform iconTr = slotTransform.Find("ItemIcon");
            Image iconImg = iconTr != null ? iconTr.GetComponent<Image>() : null;
            if (iconImg == null)
            {
                GameObject iconGo = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(slotTransform, false);
                iconImg = iconGo.GetComponent<Image>();
                iconImg.raycastTarget = false;
                if (label != null) iconGo.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
            }
            iconImg.preserveAspect = true;
            RectTransform iconRt = iconImg.rectTransform;
            iconRt.anchorMin = new Vector2(0.12f, 0.15f);
            iconRt.anchorMax = new Vector2(0.88f, 0.92f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            Transform outline = slotTransform.Find("Outline");
            if (outline != null)
            {
                Image outImg = outline.GetComponent<Image>();
                RectTransform outRt = outline.GetComponent<RectTransform>();
                bool isSelected = (i == activeIdx);
                if (outImg != null)
                {
                    outImg.color = isSelected ? new Color(1f, 0.82f, 0.15f) : new Color(0.28f, 0.3f, 0.38f, 0.6f);
                }
                if (outRt != null)
                {
                    outRt.sizeDelta = isSelected ? new Vector2(4f, 4f) : new Vector2(2f, 2f);
                }
            }

            var slot = Inventory.Instance.hotbarSlots[i];
            UpdateHotbarDurabilityBar(slotTransform, slot);
            if (slot != null && slot.item != null && slot.quantity > 0)
            {
                if (slot.item.icon != null)
                {
                    iconImg.gameObject.SetActive(true);
                    iconImg.sprite = slot.item.icon;
                    iconImg.color = Color.white;
                    if (label != null)
                    {
                        label.text = slot.quantity > 1 ? $"x{slot.quantity}" : "";
                        label.color = Color.white;
                        label.alignment = TextAnchor.LowerRight;
                        RectTransform lRt = label.rectTransform;
                        lRt.anchorMin = new Vector2(0f, 0f);
                        lRt.anchorMax = new Vector2(1f, 0.36f);
                        lRt.offsetMin = new Vector2(4f, 2f);
                        lRt.offsetMax = new Vector2(-4f, -2f);

                        Outline tOut = label.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
                        tOut.effectColor = new Color(0f, 0f, 0f, 0.85f);
                        tOut.effectDistance = new Vector2(1.5f, -1.5f);
                    }
                }
                else
                {
                    iconImg.gameObject.SetActive(false);
                    if (label != null)
                    {
                        label.text = $"{slot.item.itemName}\nx{slot.quantity}";
                        label.color = Color.white;
                        label.alignment = TextAnchor.MiddleCenter;
                        RectTransform lRt = label.rectTransform;
                        lRt.anchorMin = Vector2.zero;
                        lRt.anchorMax = Vector2.one;
                        lRt.offsetMin = Vector2.zero;
                        lRt.offsetMax = Vector2.zero;
                    }
                }
            }
            else
            {
                if (iconImg != null) iconImg.gameObject.SetActive(false);
                if (label != null)
                {
                    label.text = "";
                }
            }

            Button btn = slotTransform.GetComponent<Button>();
            if (btn == null) btn = slotTransform.gameObject.AddComponent<Button>();
            int capturedIdx = i;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                Inventory.Instance.SelectHotbarSlot(capturedIdx);
                OnSlotClicked(DragSourceType.HotbarSlot, capturedIdx);
            });

            UIDragHandler drag = slotTransform.GetComponent<UIDragHandler>() ?? slotTransform.gameObject.AddComponent<UIDragHandler>();
            drag.sourceType = DragSourceType.HotbarSlot;
            drag.slotIndex = i;
        }
    }

    private bool TryConsumeFoodFromUI(ItemData item)
    {
        if (item == null) return false;
        if (!MeatDataHelper.CanEatItem(item, out string blockReason))
        {
            ShowTemporaryPrompt(blockReason, 2.4f);
            return false;
        }

        PlayerStats stats = PlayerStats.Instance;
        if (stats == null) return false;

        float hungerAmount = item.hungerRestored > 0 ? item.hungerRestored : 30f;
        float healAmount = item.healthRestored > 0 ? item.healthRestored : 15f;
        if (stats.currentHunger >= stats.maxHunger * 0.8f &&
            (!MeatDataHelper.ResolveMeatInfo(item, out _, out MeatState st) || st != MeatState.Raw))
        {
            healAmount += 10f;
        }

        stats.Eat(hungerAmount, healAmount);
        float hydrationGain = PlayerCombat.ResolveHydrationGain(item);
        if (hydrationGain > 0f) stats.RestoreThirst(hydrationGain);
        PlayerCombat.LocalInstance?.TriggerExternalConsumeAnimation(item);
        ShowTemporaryPrompt($"🍖 Consumed {item.itemName}! (+{hungerAmount:F0} Hunger, +{healAmount:F0} HP)", 2.0f);
        return true;
    }

    private void HandleTorchDurabilityTicked(int hotbarIndex, float ratio)
    {
        if (hotbarContainer == null || hotbarIndex < 0 || hotbarIndex >= hotbarContainer.childCount) return;
        if (Inventory.Instance == null || hotbarIndex >= Inventory.Instance.hotbarSlots.Length) return;
        UpdateHotbarDurabilityBar(hotbarContainer.GetChild(hotbarIndex), Inventory.Instance.hotbarSlots[hotbarIndex]);
    }

    private void UpdateHotbarDurabilityBar(Transform slotTransform, InventorySlot slot)
    {
        if (slotTransform == null) return;

        Transform bgTr = slotTransform.Find("DurabilityBarBG");
        bool showBar = slot != null && slot.item != null && slot.quantity > 0 &&
                       (Inventory.IsItemTorch(slot.item) || slot.durability >= 0f);

        if (!showBar)
        {
            if (bgTr != null) bgTr.gameObject.SetActive(false);
            return;
        }

        if (bgTr == null)
        {
            GameObject bgGo = new GameObject("DurabilityBarBG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(slotTransform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.08f, 0.04f);
            bgRt.anchorMax = new Vector2(0.92f, 0.12f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.08f, 0.08f, 0.10f, 0.9f);
            bgImg.raycastTarget = false;

            GameObject fillGo = new GameObject("DurabilityBarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bgGo.transform, false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.color = new Color(1f, 0.55f, 0.12f, 1f);
            fillImg.raycastTarget = false;

            bgTr = bgGo.transform;
        }

        bgTr.gameObject.SetActive(true);
        Transform fillTr = bgTr.Find("DurabilityBarFill");
        if (fillTr != null)
        {
            float ratio = Mathf.Clamp01(slot.durability < 0f ? 0f : slot.durability);
            RectTransform fillRt = fillTr.GetComponent<RectTransform>();
            fillRt.anchorMax = new Vector2(ratio, 1f);
            Image fillImg = fillTr.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.color = ratio <= 0.01f
                    ? new Color(0.35f, 0.35f, 0.38f, 0.6f)
                    : (ratio < 0.25f ? new Color(1f, 0.22f, 0.12f, 1f) : new Color(1f, 0.58f, 0.12f, 1f));
            }
        }
    }

    // =========================================================================
    // DRAG AND DROP / HOLD CLICK SYSTEM
    // =========================================================================
    private UIDragHandler currentDraggingSource;

    private void CreateDragGhost()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        dragGhostObject = new GameObject("UIDragGhost", typeof(RectTransform), typeof(Image));
        dragGhostObject.transform.SetParent(canvas.transform, false);
        RectTransform rt = dragGhostObject.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(160f, 44f);
        Image img = dragGhostObject.GetComponent<Image>();
        img.color = new Color(0.18f, 0.2f, 0.26f, 0.9f);
        img.raycastTarget = false;

        GameObject txtObj = new GameObject("GhostText", typeof(RectTransform), typeof(Text));
        txtObj.transform.SetParent(dragGhostObject.transform, false);
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = Vector2.zero;
        tRt.offsetMax = Vector2.zero;
        dragGhostText = txtObj.GetComponent<Text>();
        dragGhostText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 14);
        dragGhostText.fontSize = 11;
        dragGhostText.fontStyle = FontStyle.Bold;
        dragGhostText.alignment = TextAnchor.MiddleCenter;
        dragGhostText.color = new Color(1f, 0.85f, 0.35f);
        dragGhostText.raycastTarget = false;

        dragGhostObject.SetActive(false);
    }

    public void OnBeginUIDrag(UIDragHandler source, UnityEngine.EventSystems.PointerEventData eventData)
    {
        currentDraggingSource = source;
        wasDropHandled = false;
        if (dragGhostObject == null) CreateDragGhost();

        if (dragGhostObject != null)
        {
            dragGhostObject.SetActive(true);
            dragGhostObject.transform.SetAsLastSibling();
            dragGhostObject.transform.position = eventData.position;

            string itemName = "";
            if (source.sourceType == DragSourceType.InventorySlot)
            {
                var slots = Inventory.Instance.GetAllSlots();
                if (source.slotIndex < slots.Count && slots[source.slotIndex] != null && slots[source.slotIndex].item != null)
                {
                    itemName = $"{slots[source.slotIndex].item.itemName} (x{slots[source.slotIndex].quantity})";
                }
            }
            else if (source.sourceType == DragSourceType.HotbarSlot)
            {
                var slot = Inventory.Instance.hotbarSlots[source.slotIndex];
                if (slot != null && slot.item != null)
                {
                    itemName = $"{slot.item.itemName} (x{slot.quantity})";
                }
            }
            else if (source.sourceType == DragSourceType.CraftingRecipe && source.recipe != null)
            {
                itemName = $"🔨 {source.recipe.recipeName}";
            }
            else if (source.sourceType == DragSourceType.EquipmentSlot)
            {
                var eq = Inventory.Instance.GetEquippedItem(source.equipmentSlotType);
                if (eq != null) itemName = $"🛡️ {eq.itemName}";
            }

            if (dragGhostText != null) dragGhostText.text = itemName;
        }
    }

    public void OnUpdateUIDrag(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragGhostObject != null)
        {
            dragGhostObject.transform.position = eventData.position;
        }
    }

    public void OnEndUIDrag(UIDragHandler source, UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (dragGhostObject != null)
        {
            dragGhostObject.SetActive(false);
        }

        // If the item was dragged OUTSIDE of any slot target (into the world or background)
        if (!wasDropHandled && source != null && Inventory.Instance != null)
        {
            if (source.sourceType == DragSourceType.InventorySlot)
            {
                var slots = Inventory.Instance.GetAllSlots();
                if (source.slotIndex >= 0 && source.slotIndex < slots.Count && slots[source.slotIndex]?.item != null)
                {
                    int qty = slots[source.slotIndex].quantity;
                    Inventory.Instance.DropFromInventory(source.slotIndex, qty);
                }
            }
            else if (source.sourceType == DragSourceType.HotbarSlot)
            {
                if (source.slotIndex >= 0 && source.slotIndex < 6 && Inventory.Instance.hotbarSlots[source.slotIndex]?.item != null)
                {
                    int qty = Inventory.Instance.hotbarSlots[source.slotIndex].quantity;
                    Inventory.Instance.DropFromHotbar(source.slotIndex, qty);
                }
            }
            else if (source.sourceType == DragSourceType.EquipmentSlot)
            {
                var eq = Inventory.Instance.GetEquippedItem(source.equipmentSlotType);
                if (eq != null)
                {
                    Inventory.Instance.UnequipItem(source.equipmentSlotType);
                    Inventory.Instance.RemoveItem(eq, 1);
                    Inventory.Instance.DropItem(eq, 1);
                }
            }

            RefreshEquipmentUI();
            RefreshInventoryUI();
            RefreshHotbarUI();
        }

        currentDraggingSource = null;
        wasDropHandled = false;
    }

    public void OnDropOnTarget(UIDragHandler target, UnityEngine.EventSystems.PointerEventData eventData)
    {
        wasDropHandled = true;
        if (currentDraggingSource == null || target == null || Inventory.Instance == null) return;

        // Dropped on itself - do nothing
        if (currentDraggingSource == target || 
            (currentDraggingSource.sourceType == target.sourceType && currentDraggingSource.slotIndex == target.slotIndex))
        {
            return;
        }

        // If dragged FROM Equipment Slot onto Inventory or Hotbar:
        if (currentDraggingSource.sourceType == DragSourceType.EquipmentSlot)
        {
            Inventory.Instance.UnequipItem(currentDraggingSource.equipmentSlotType);
            ShowTemporaryPrompt($"🛡️ Unequipped {currentDraggingSource.equipmentSlotType} gear!", 1.4f);
            RefreshEquipmentUI();
            RefreshInventoryUI();
            RefreshHotbarUI();
            return;
        }

        // Dropping on HOTBAR SLOT
        if (target.sourceType == DragSourceType.HotbarSlot)
        {
            int hotbarIdx = target.slotIndex;
            if (currentDraggingSource.sourceType == DragSourceType.InventorySlot)
            {
                Inventory.Instance.MoveInventoryToHotbarSlot(currentDraggingSource.slotIndex, hotbarIdx);
            }
            else if (currentDraggingSource.sourceType == DragSourceType.HotbarSlot)
            {
                Inventory.Instance.SwapHotbarSlots(currentDraggingSource.slotIndex, hotbarIdx);
            }
            else if (currentDraggingSource.sourceType == DragSourceType.CraftingRecipe && currentDraggingSource.recipe != null)
            {
                CraftingRecipe r = currentDraggingSource.recipe;
                if (CraftingManager.Instance != null && r.CanCraft(Inventory.Instance))
                {
                    CraftingManager.Instance.TryCraft(r);
                    var slots = Inventory.Instance.GetAllSlots();
                    int lastIdx = slots.Count - 1;
                    if (lastIdx >= 0 && slots[lastIdx].item == r.resultItem)
                    {
                        Inventory.Instance.MoveInventoryToHotbarSlot(lastIdx, hotbarIdx);
                    }
                    ShowTemporaryPrompt($"🔨 Crafted {r.resultItem.itemName} into Hotbar!", 2f);
                }
                else
                {
                    string missing = "";
                    foreach (var ing in r.ingredients)
                    {
                        if (ing.item != null && Inventory.Instance.GetItemCount(ing.item) < ing.amount)
                        {
                            missing += $"{ing.item.itemName}, ";
                        }
                    }
                    ShowTemporaryPrompt($"⚠️ Missing resources: {missing.TrimEnd(',', ' ')}!", 2.5f);
                }
            }
        }
        // Dropping on INVENTORY SLOT
        else if (target.sourceType == DragSourceType.InventorySlot)
        {
            int invIdx = target.slotIndex;
            if (currentDraggingSource.sourceType == DragSourceType.HotbarSlot)
            {
                Inventory.Instance.MoveHotbarToInventorySlot(currentDraggingSource.slotIndex, invIdx);
            }
            else if (currentDraggingSource.sourceType == DragSourceType.InventorySlot)
            {
                Inventory.Instance.SwapInventorySlots(currentDraggingSource.slotIndex, invIdx);
            }
            else if (currentDraggingSource.sourceType == DragSourceType.CraftingRecipe && currentDraggingSource.recipe != null)
            {
                CraftingRecipe r = currentDraggingSource.recipe;
                if (CraftingManager.Instance != null && r.CanCraft(Inventory.Instance))
                {
                    CraftingManager.Instance.TryCraft(r);
                    ShowTemporaryPrompt($"🔨 Crafted {r.resultItem.itemName} into Inventory!", 2f);
                }
                else
                {
                    string missing = "";
                    foreach (var ing in r.ingredients)
                    {
                        if (ing.item != null && Inventory.Instance.GetItemCount(ing.item) < ing.amount)
                        {
                            missing += $"{ing.item.itemName}, ";
                        }
                    }
                    ShowTemporaryPrompt($"⚠️ Missing resources: {missing.TrimEnd(',', ' ')}!", 2.5f);
                }
            }
        }
        // Dropping on EQUIPMENT SLOT (Head, Chest, OffHand/Shield)
        else if (target.sourceType == DragSourceType.EquipmentSlot)
        {
            ItemData draggedItem = null;
            if (currentDraggingSource.sourceType == DragSourceType.InventorySlot)
            {
                var slots = Inventory.Instance.GetAllSlots();
                if (currentDraggingSource.slotIndex >= 0 && currentDraggingSource.slotIndex < slots.Count)
                {
                    draggedItem = slots[currentDraggingSource.slotIndex]?.item;
                }
            }
            else if (currentDraggingSource.sourceType == DragSourceType.HotbarSlot)
            {
                if (currentDraggingSource.slotIndex >= 0 && currentDraggingSource.slotIndex < 6)
                {
                    draggedItem = Inventory.Instance.hotbarSlots[currentDraggingSource.slotIndex]?.item;
                }
            }

            if (draggedItem != null)
            {
                EquipmentSlotType itemEqSlot = Inventory.ResolveEquipmentSlot(draggedItem);
                bool matches = (itemEqSlot == target.equipmentSlotType) ||
                               (target.equipmentSlotType == EquipmentSlotType.MainHand && (draggedItem.category == ItemCategory.Weapon || draggedItem.category == ItemCategory.Tool));

                if (matches && Inventory.Instance.EquipFromSlot(currentDraggingSource.sourceType == DragSourceType.HotbarSlot, currentDraggingSource.slotIndex))
                {
                    ShowTemporaryPrompt($"🛡️ Equipped {draggedItem.itemName} into {target.equipmentSlotType}!", 1.6f);
                }
                else
                {
                    ShowTemporaryPrompt($"⚠️ Cannot place {draggedItem.itemName} in {target.equipmentSlotType} slot!", 1.8f);
                }
            }
        }

        RefreshEquipmentUI();
        RefreshInventoryUI();
        RefreshHotbarUI();
    }

    // =========================================================================
    // SURVIVAL GUIDE BOOK [B] — Physical 3D Open Book in Hand
    // =========================================================================
    public void ToggleSurvivalBookUI()
    {
        if (inventoryModal != null && inventoryModal.activeSelf) CloseInventoryUI();
        if (pauseModal != null) pauseModal.SetActive(false);
        if (settingsModal != null) settingsModal.SetActive(false);
        if (survivalBookModal != null) survivalBookModal.SetActive(false);

        DiegeticBookController.Toggle();
    }

    public void CloseSurvivalBookUI()
    {
        DiegeticBookController.Instance?.CloseBook();
        if (survivalBookModal != null) survivalBookModal.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }

    public void ShowBookTopic(int topicIndex)
    {
        switch (topicIndex)
        {
            case 0:
                if (bookPageTitleText != null) bookPageTitleText.text = "🔥 SACRED CAMPFIRE & NIGHT DEFENSE";
                if (bookPageContentText != null) bookPageContentText.text = 
                    "<b>THE HOLY BEACON:</b>\n" +
                    "Survival in Ashbound depends on the Sacred Campfire. At night, shadow beasts mutate and roam the island. They strictly CANNOT cross the active holy light radius!\n\n" +
                    "<b>FUEL SOURCES:</b>\n" +
                    "• Leaves / Fiber: +2s burn time\n" +
                    "• Wood Logs: +15s burn time\n" +
                    "• Dry Wood: +20s burn time\n" +
                    "• Coal: +25s burn time\n" +
                    "• Refined Oil Flask: +30s burn time\n\n" +
                    "<b>UPGRADE TIERS [F]:</b>\n" +
                    "• Lv 1: 100 max fuel | 60s burn | 8m light radius\n" +
                    "• Lv 2: 120 max fuel | 120s burn | 12m light radius (Needs: 10 Wood, 5 Stone)\n" +
                    "• Lv 3: 150 max fuel | 240s burn | 16m light radius (Needs: 20 Wood, 10 Coal)\n" +
                    "• Lv 4: 180 max fuel | 480s burn | 20m light radius (Needs: 15 Iron, 5 Oil Flask)\n\n" +
                    "<i>Tip: Press [E] with wood or fuel to feed the fire before sunset!</i>";
                break;

            case 1:
                if (bookPageTitleText != null) bookPageTitleText.text = "🌲 HARVESTING & GATHERING";
                if (bookPageContentText != null) bookPageContentText.text = 
                    "<b>TREE CHOPPING (Requires Stone or Iron Axe):</b>\n" +
                    "• Trees (Oak, Pine, Birch) provide Wood and Sticks.\n" +
                    "• Cannot be chopped with bare hands—equip an Axe!\n\n" +
                    "<b>ROCK & MINERAL MINING (Requires Pickaxe):</b>\n" +
                    "• Stone Nodes yield Stone and occasionally Coal.\n" +
                    "• Deep Iron Veins yield raw Iron Ore and Coal.\n\n" +
                    "<b>WILDLIFE & NIGHT BEASTS:</b>\n" +
                    "• Daytime wildlife grazes peacefully. Hunt them for Clean Meat & Leather.\n" +
                    "• Night shadow beasts drop Corrupted Meat.\n" +
                    "• Eat food on [RMB] to restore Hunger and Heal Health!";
                break;

            case 2:
                if (bookPageTitleText != null) bookPageTitleText.text = "✋ POCKET SURVIVAL CRAFTS";
                if (bookPageContentText != null) bookPageContentText.text = 
                    "<b>CRAFT ANYWHERE (Press [I] or [Tab] -> Pocket):</b>\n\n" +
                    "• <b>Campfire:</b> 4 Wood + 2 Stone\n" +
                    "  <i>Placeable survival beacon that repels night monsters.</i>\n\n" +
                    "• <b>Stone Axe:</b> 3 Wood + 2 Stone\n" +
                    "  <i>Essential tool used to chop trees and harvest timber.</i>\n\n" +
                    "• <b>Stone Pickaxe:</b> 3 Wood + 3 Stone\n" +
                    "  <i>Essential tool used to mine boulders, iron ore, and cave rubble.</i>\n\n" +
                    "• <b>Torch:</b> 1 Stick + 1 Coal\n" +
                    "  <i>Portable mobile light source for dark nighttime exploration.</i>\n\n" +
                    "• <b>Wooden Club:</b> 3 Wood\n" +
                    "  <i>Basic blunt melee weapon against wild beasts.</i>\n\n" +
                    "• <b>Crafting Table:</b> 6 Wood + 4 Stone\n" +
                    "  <i>The master workbench required to unlock advanced weapons and gear!</i>";
                break;

            case 3:
                if (bookPageTitleText != null) bookPageTitleText.text = "⚒️ WORKSTATIONS & ADVANCED GEAR";
                if (bookPageContentText != null) bookPageContentText.text = 
                    "<b>CRAFTING TABLE (WORKTABLE):</b>\n" +
                    "Approach the table and press [E] to craft:\n" +
                    "• Swords & Shields (Hold RMB to block 75% incoming damage!)\n" +
                    "• Leather Armor & Iron Plate Armor (drastically reduces damage)\n" +
                    "• Iron Axe & Iron Pickaxe (faster harvest speed)\n" +
                    "• Wooden Barricades (defensive monster barriers)\n\n" +
                    "<b>SMELTING FURNACE:</b>\n" +
                    "• Smelts 2 Iron Ore + 1 Coal into pure Iron Ingots.\n\n" +
                    "<b>PURIFICATION STATION:</b>\n" +
                    "• Purifies 1 Corrupted Meat into Clean Meat.\n" +
                    "• Cooks Clean Meat into Savory Cooked Steaks.\n" +
                    "• Crafts Herbal Bandages for instant medical healing.\n\n" +
                    "<b>FUEL PROCESSOR:</b>\n" +
                    "• Refines Wood & Plant Fiber into High-Yield Oil Flasks.";
                break;

            case 4:
                if (bookPageTitleText != null) bookPageTitleText.text = "🌊 TIDES & HIDDEN SEA CAVES";
                if (bookPageContentText != null) bookPageContentText.text = 
                    "<b>THE TIDAL SYSTEM:</b>\n" +
                    "The surrounding supernatural ocean cyclically rises and recedes:\n\n" +
                    "• <b>LOW TIDE:</b> Water recedes! Hidden sea caves around the cliffs become accessible.\n" +
                    "• <b>HIGH TIDE:</b> Water rises, flooding sea caves. Deep water causes rapid drowning!\n\n" +
                    "<b>CAVE EXPLORATION:</b>\n" +
                    "• Cave entrances are often blocked by heavy rubble—use a Pickaxe to clear the path!\n" +
                    "• Inside caves at low tide, search for <b>Rare Revive Stones</b>—mystic gems that can revive fallen allies in void darkness!\n\n" +
                    "<b>DAY 10 ESCAPE:</b>\n" +
                    "• Survived until Day 10? Defend the sacred fire for 2 minutes against the climax horde, then board the Rescue Ship at the beach!";
                break;
        }
    }

    // =========================================================================
    // SETTINGS TABS
    // =========================================================================
    public void ShowSettingsTab(int tabIndex)
    {
        if (gameplayTabPanel != null) gameplayTabPanel.SetActive(tabIndex == 0);
        if (graphicsTabPanel != null) graphicsTabPanel.SetActive(tabIndex == 1);
        if (audioTabPanel != null) audioTabPanel.SetActive(tabIndex == 2);
        if (controlsTabPanel != null) controlsTabPanel.SetActive(tabIndex == 3);

        Color activeCol = new Color(0.95f, 0.72f, 0.15f);
        Color inactiveCol = new Color(0.22f, 0.25f, 0.32f);

        SetTabButtonVisual(gameplayTabButton, tabIndex == 0 ? activeCol : inactiveCol);
        SetTabButtonVisual(graphicsTabButton, tabIndex == 1 ? activeCol : inactiveCol);
        SetTabButtonVisual(audioTabButton, tabIndex == 2 ? activeCol : inactiveCol);
        SetTabButtonVisual(controlsTabButton, tabIndex == 3 ? activeCol : inactiveCol);
    }

    private void SetTabButtonVisual(Button btn, Color c)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null) img.color = c;
    }
}
