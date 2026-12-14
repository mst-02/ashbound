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

        HideLegacyEquipmentSection();
        Transform craftTabGuide = inventoryModal.transform.Find("Crafting_Panel/Category_Tabs/Tab_GUIDE");
        if (craftTabGuide != null) craftTabGuide.gameObject.SetActive(false);

        EnsureCategoryTabsBound();
        RefreshCategoryTabHighlights();

        RectTransform invRt = inventoryModal.GetComponent<RectTransform>();
        if (invRt != null)
        {
            invRt.localScale = Vector3.one;
            invRt.anchoredPosition = new Vector2(0f, 12f);
        }

        RefreshRecipeList();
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

    private void HideLegacyEquipmentSection()
    {
        if (inventoryModal == null) return;
        Transform invTitle = inventoryModal.transform.Find("Inventory_Panel/Title");
        if (invTitle != null)
        {
            Text t = invTitle.GetComponent<Text>();
            if (t != null) t.text = "🎒 EXPEDITION BACKPACK";
        }
        Transform eqSec = inventoryModal.transform.Find("Inventory_Panel/Equipment_Section");
        if (eqSec != null && eqSec.gameObject.activeSelf) eqSec.gameObject.SetActive(false);
    }

    public void CloseInventoryUI()
    {
        DiegeticBackpackController.CloseBackpack();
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

            // 2. Equipping wearable armor from backpack slots is disabled cleanly in streamlined Backpack mode — transfer directly to Hotbar instead!

            // 3. All other items (Axe, Pickaxe, Sword, Wood, Table, etc.):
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

            bool isWearable = (item.category == ItemCategory.Armor && (item.equipmentSlot == EquipmentSlotType.Head || item.equipmentSlot == EquipmentSlotType.Chest))
                || (item.equipmentSlot == EquipmentSlotType.OffHand || (item.itemName != null && item.itemName.ToLower().Contains("shield")));

            if (isWearable)
            {
                Inventory.Instance.EquipItem(item);
                Inventory.Instance.ConsumeHotbarSlot(handler.slotIndex);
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
        float bonusAtk = Inventory.Instance.GetWeaponAttackPower();
        float baseAtk = 10f;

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
            label.text = equipped != null ? equipped.itemName : slotType.ToString();
            label.color = equipped != null ? new Color(1f, 0.85f, 0.4f) : new Color(0.6f, 0.6f, 0.6f);
        }

        if (icon != null)
        {
            if (equipped != null && equipped.icon != null)
            {
                icon.sprite = equipped.icon;
                icon.color = Color.white;
            }
            else
            {
                icon.color = new Color(0.25f, 0.25f, 0.28f, 0.8f);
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
                    });
                }
            }
        }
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
                bool matches = false;
                if (target.equipmentSlotType == EquipmentSlotType.Head && draggedItem.category == ItemCategory.Armor && draggedItem.equipmentSlot == EquipmentSlotType.Head)
                    matches = true;
                else if (target.equipmentSlotType == EquipmentSlotType.Chest && draggedItem.category == ItemCategory.Armor && draggedItem.equipmentSlot == EquipmentSlotType.Chest)
                    matches = true;
                else if (target.equipmentSlotType == EquipmentSlotType.OffHand && (draggedItem.equipmentSlot == EquipmentSlotType.OffHand || (draggedItem.itemName != null && draggedItem.itemName.ToLower().Contains("shield"))))
                    matches = true;

                if (matches)
                {
                    Inventory.Instance.EquipItem(draggedItem);
                    if (currentDraggingSource.sourceType == DragSourceType.HotbarSlot)
                    {
                        Inventory.Instance.ConsumeHotbarSlot(currentDraggingSource.slotIndex);
                    }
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
