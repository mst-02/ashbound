using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class AshboundHUDBuilder
{
    private static Font defaultFont;

    [MenuItem("Tools/Ashbound/Build In-Game Stylized HUD", false, 2)]
    public static void BuildStylizedHUD()
    {
        defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 14);

        // 1. Locate or Configure Main Canvas
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        GameObject canvasObj;

        if (canvas == null)
        {
            canvasObj = new GameObject("InGameHUD_Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvasObj = canvas.gameObject;
        }

        // Configure CanvasScaler to ensure crisp responsive 1920x1080 display
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 2. Locate or Attach UIManager to Managers GameObject
        UIManager uiManager = Object.FindAnyObjectByType<UIManager>();
        if (uiManager == null)
        {
            GameObject managersObj = GameObject.Find("Managers");
            if (managersObj != null)
            {
                uiManager = managersObj.AddComponent<UIManager>();
            }
            else
            {
                uiManager = canvasObj.AddComponent<UIManager>();
            }
        }

        Undo.RecordObject(uiManager, "Build Stylized HUD");

        // 3. Cleanly Disable Old Placeholder Elements (fire, health, stamina, Image, inventory Panel)
        string[] oldPlaceholderNames = { "fire", "health", "stamina", "Image", "inventory Panel" };
        foreach (string elemName in oldPlaceholderNames)
        {
            Transform oldElem = canvasObj.transform.Find(elemName);
            if (oldElem != null && oldElem.gameObject.activeSelf)
            {
                Undo.RecordObject(oldElem.gameObject, "Hide Old Placeholder UI");
                oldElem.gameObject.SetActive(false);
            }
        }

        // Clean previous generated HUD root if it exists
        Transform existingRoot = canvasObj.transform.Find("Ashbound_HUD_Root");
        if (existingRoot != null)
        {
            Undo.DestroyObjectImmediate(existingRoot.gameObject);
        }

        // 4. Create Root HUD Container
        GameObject hudRoot = new("Ashbound_HUD_Root", typeof(RectTransform));
        hudRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform rootRect = hudRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // --- 5. TOP-CENTER: Campfire, Circular Clock Dial & Day Capsules ---
        GameObject topCenter = CreateUIObject("TopCenter_Widgets", hudRoot.transform);
        RectTransform tcRect = topCenter.GetComponent<RectTransform>();
        tcRect.anchorMin = new Vector2(0.5f, 1f);
        tcRect.anchorMax = new Vector2(0.5f, 1f);
        tcRect.pivot = new Vector2(0.5f, 1f);
        tcRect.anchoredPosition = new Vector2(0f, -22f);
        tcRect.sizeDelta = new Vector2(620f, 54f);

        HorizontalLayoutGroup tcLayout = topCenter.AddComponent<HorizontalLayoutGroup>();
        tcLayout.spacing = 14f;
        tcLayout.childAlignment = TextAnchor.MiddleCenter;
        tcLayout.childControlWidth = false;
        tcLayout.childControlHeight = false;

        // 5A. Campfire Fuel Capsule (310 x 48)
        GameObject campfireCapsule = CreateCapsule("Campfire_Widget", topCenter.transform, 310f, 48f, new Color(0.12f, 0.13f, 0.17f, 0.94f));
        HorizontalLayoutGroup campLayout = campfireCapsule.AddComponent<HorizontalLayoutGroup>();
        campLayout.spacing = 10f;
        campLayout.padding = new RectOffset(12, 12, 6, 6);
        campLayout.childAlignment = TextAnchor.MiddleCenter;
        campLayout.childControlWidth = false;
        campLayout.childControlHeight = false;

        // Flame icon
        CreateIconText("FlameIcon", campfireCapsule.transform, "🔥", 22, new Color(1f, 0.6f, 0.1f));

        // Campfire Slider (125 x 18)
        GameObject fireSliderObj = CreateSlider("Campfire_Slider", campfireCapsule.transform, 125f, 18f,
            new Color(0.2f, 0.18f, 0.16f), new Color(1f, 0.55f, 0.05f), out Image fireFill);
        Slider fireSlider = fireSliderObj.GetComponent<Slider>();
        fireSlider.value = 0.75f;

        // Hourglass icon
        CreateIconText("HourglassIcon", campfireCapsule.transform, "⌛", 16, new Color(0.85f, 0.85f, 0.9f));

        // Time text
        Text fireTimeText = CreateText("TimerText", campfireCapsule.transform, "08:20", 17, FontStyle.Bold, Color.white);
        fireTimeText.GetComponent<RectTransform>().sizeDelta = new Vector2(65f, 28f);

        // 5B. Circular Day/Night Clock Dial (54 x 54)
        GameObject clockDial = CreateCapsule("DayNight_ClockDial", topCenter.transform, 54f, 54f, new Color(0.12f, 0.13f, 0.18f, 0.96f));
        // Rotating Needle pointer
        GameObject needleObj = CreateUIObject("Clock_Needle", clockDial.transform);
        RectTransform needleRect = needleObj.GetComponent<RectTransform>();
        needleRect.anchorMin = new Vector2(0.5f, 0.5f);
        needleRect.anchorMax = new Vector2(0.5f, 0.5f);
        needleRect.pivot = new Vector2(0.5f, 0f);
        needleRect.anchoredPosition = Vector2.zero;
        needleRect.sizeDelta = new Vector2(4f, 22f);
        Image needleImg = needleObj.AddComponent<Image>();
        needleImg.color = new Color(1f, 0.85f, 0.25f, 0.95f);

        // Center pivot circle
        GameObject centerDot = CreateCapsule("Center_Dot", clockDial.transform, 8f, 8f, new Color(0.9f, 0.9f, 0.95f));
        centerDot.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        // Phase Icon Text (☀️ / 🌙)
        Text phaseIconText = CreateText("PhaseIcon", clockDial.transform, "☀️", 14, FontStyle.Bold, new Color(1f, 0.82f, 0.2f));
        phaseIconText.alignment = TextAnchor.LowerCenter;
        phaseIconText.GetComponent<RectTransform>().sizeDelta = new Vector2(24f, 20f);
        phaseIconText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -14f);

        // 5C. Day Counter Capsule (200 x 48)
        GameObject dayCapsule = CreateCapsule("Day_Widget", topCenter.transform, 200f, 48f, new Color(0.12f, 0.13f, 0.17f, 0.94f));
        HorizontalLayoutGroup dayLayout = dayCapsule.AddComponent<HorizontalLayoutGroup>();
        dayLayout.spacing = 8f;
        dayLayout.padding = new RectOffset(12, 12, 6, 6);
        dayLayout.childAlignment = TextAnchor.MiddleCenter;
        dayLayout.childControlWidth = false;
        dayLayout.childControlHeight = false;

        CreateIconText("SunIcon", dayCapsule.transform, "☀️", 20, new Color(1f, 0.82f, 0.2f));
        Text dayText = CreateText("DayText", dayCapsule.transform, "DAY 01 / 10", 17, FontStyle.Bold, Color.white);
        dayText.GetComponent<RectTransform>().sizeDelta = new Vector2(130f, 28f);

        // --- 6. TOP-LEFT: Player Vitals (Health, Hunger, Stamina) ---
        GameObject vitalsObj = CreateUIObject("Vitals_Group", hudRoot.transform);
        RectTransform vitalsRect = vitalsObj.GetComponent<RectTransform>();
        vitalsRect.anchorMin = new Vector2(0f, 1f);
        vitalsRect.anchorMax = new Vector2(0f, 1f);
        vitalsRect.pivot = new Vector2(0f, 1f);
        vitalsRect.anchoredPosition = new Vector2(35f, -25f);
        vitalsRect.sizeDelta = new Vector2(310f, 115f);

        VerticalLayoutGroup vitalsLayout = vitalsObj.AddComponent<VerticalLayoutGroup>();
        vitalsLayout.spacing = 8f;
        vitalsLayout.childControlWidth = false;
        vitalsLayout.childControlHeight = false;

        // Health Bar (❤️ Red)
        CreateVitalRow("HealthRow", vitalsObj.transform, "❤️", new Color(0.95f, 0.25f, 0.28f), out Slider healthSlider);
        // Hunger Bar (🍴 Orange)
        CreateVitalRow("HungerRow", vitalsObj.transform, "🍴", new Color(0.95f, 0.6f, 0.2f), out Slider hungerSlider);
        // Stamina Bar (⚡ Green)
        CreateVitalRow("StaminaRow", vitalsObj.transform, "⚡", new Color(0.2f, 0.78f, 0.45f), out Slider staminaSlider);

        // --- 7. TOP-RIGHT: Quest Card (272 x 66, neatly below Telemetry Card!) ---
        GameObject questObj = CreateCapsule("QuestCard", hudRoot.transform, 272f, 66f, new Color(0.12f, 0.13f, 0.17f, 0.9f));
        RectTransform questRect = questObj.GetComponent<RectTransform>();
        questRect.anchorMin = new Vector2(1f, 1f);
        questRect.anchorMax = new Vector2(1f, 1f);
        questRect.pivot = new Vector2(1f, 1f);
        questRect.anchoredPosition = new Vector2(-18f, -234f);

        CreateIconText("QuestIcon", questObj.transform, "!", 20, new Color(1f, 0.8f, 0.1f)).GetComponent<RectTransform>().anchoredPosition = new Vector2(-110f, 0f);
        Text qTitle = CreateText("QuestTitle", questObj.transform, "Build a Campfire", 15, FontStyle.Bold, Color.white);
        qTitle.alignment = TextAnchor.MiddleLeft;
        qTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(15f, 12f);
        qTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 22f);

        Text qDesc = CreateText("QuestDesc", questObj.transform, "Gather Wood and Stone", 13, FontStyle.Normal, new Color(0.7f, 0.7f, 0.75f));
        qDesc.alignment = TextAnchor.MiddleLeft;
        qDesc.GetComponent<RectTransform>().anchoredPosition = new Vector2(15f, -12f);
        qDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 20f);

        // --- 8. BOTTOM-CENTER: Hotbar (6 Upscaled Slots 74x74) ---
        GameObject hotbarObj = CreateUIObject("Hotbar", hudRoot.transform);
        RectTransform hotbarRect = hotbarObj.GetComponent<RectTransform>();
        hotbarRect.anchorMin = new Vector2(0.5f, 0f);
        hotbarRect.anchorMax = new Vector2(0.5f, 0f);
        hotbarRect.pivot = new Vector2(0.5f, 0f);
        hotbarRect.anchoredPosition = new Vector2(0f, 25f);
        hotbarRect.sizeDelta = new Vector2(530f, 84f);

        HorizontalLayoutGroup hotbarLayout = hotbarObj.AddComponent<HorizontalLayoutGroup>();
        hotbarLayout.spacing = 10f;
        hotbarLayout.childAlignment = TextAnchor.MiddleCenter;
        hotbarLayout.childControlWidth = false;
        hotbarLayout.childControlHeight = false;

        for (int i = 0; i < 6; i++)
        {
            bool isSelected = (i == 0);
            CreateHotbarSlot($"Slot_{i + 1}", hotbarObj.transform, isSelected, i + 1);
        }

        // --- 9. BOTTOM CORNERS: Prompt Badges ---
        CreatePromptBadge("Prompt_Interact", hudRoot.transform, "[E] Interact", new Vector2(0f, 0f), new Vector2(40f, 35f));
        CreatePromptBadge("Prompt_Inventory", hudRoot.transform, "[I] Inventory", new Vector2(1f, 0f), new Vector2(-40f, 35f));

        // Center Dynamic Prompt (for Campfire & Crafting lookups)
        GameObject centerPromptObj = CreateUIObject("Center_InteractionPrompt", hudRoot.transform);
        RectTransform cpRect = centerPromptObj.GetComponent<RectTransform>();
        cpRect.anchorMin = new Vector2(0.5f, 0.5f);
        cpRect.anchorMax = new Vector2(0.5f, 0.5f);
        cpRect.anchoredPosition = new Vector2(0f, -60f);
        cpRect.sizeDelta = new Vector2(500f, 40f);
        Text centerPromptText = CreateText("PromptText", centerPromptObj.transform, "", 16, FontStyle.Bold, new Color(1f, 0.95f, 0.8f));
        centerPromptText.alignment = TextAnchor.MiddleCenter;

        // --- 10. CENTER MODAL: Inventory, Paperdoll & Crafting Window (1100 x 680) ---
        GameObject invModalObj = CreateUIObject("Inventory_Crafting_Modal", hudRoot.transform);
        RectTransform modalRect = invModalObj.GetComponent<RectTransform>();
        modalRect.anchorMin = new Vector2(0.5f, 0.5f);
        modalRect.anchorMax = new Vector2(0.5f, 0.5f);
        modalRect.pivot = new Vector2(0.5f, 0.5f);
        modalRect.anchoredPosition = new Vector2(0f, 15f);
        modalRect.sizeDelta = new Vector2(1100f, 670f);

        HorizontalLayoutGroup modalLayout = invModalObj.AddComponent<HorizontalLayoutGroup>();
        modalLayout.spacing = 20f;
        modalLayout.childAlignment = TextAnchor.MiddleCenter;
        modalLayout.childControlWidth = false;
        modalLayout.childControlHeight = false;

        // --- 10A. LEFT PANEL: Crafting (510 x 630) ---
        GameObject craftPanel = CreateCapsule("Crafting_Panel", invModalObj.transform, 510f, 630f, new Color(0.12f, 0.12f, 0.16f, 0.97f));
        VerticalLayoutGroup cpLayout = craftPanel.AddComponent<VerticalLayoutGroup>();
        cpLayout.padding = new RectOffset(16, 16, 16, 16);
        cpLayout.spacing = 10f;
        cpLayout.childControlWidth = true;
        cpLayout.childControlHeight = false;

        // Title Row
        Text craftTitle = CreateText("Title", craftPanel.transform, "⚒️ CRAFTING", 20, FontStyle.Bold, new Color(1f, 0.82f, 0.3f));
        craftTitle.alignment = TextAnchor.MiddleCenter;
        craftTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(470f, 30f);

        // Category Tabs Row
        GameObject tabsRow = CreateUIObject("Category_Tabs", craftPanel.transform);
        tabsRow.GetComponent<RectTransform>().sizeDelta = new Vector2(470f, 34f);
        HorizontalLayoutGroup tabLayout = tabsRow.AddComponent<HorizontalLayoutGroup>();
        tabLayout.spacing = 6f;
        tabLayout.childAlignment = TextAnchor.MiddleCenter;

        string[] tabNames = { "ALL", "TOOLS", "SURVIVAL", "BUILDING", "GUIDE" };
        foreach (var tName in tabNames)
        {
            GameObject tBtn = CreateCapsule($"Tab_{tName}", tabsRow.transform, 88f, 32f, new Color(0.2f, 0.2f, 0.26f));
            Button b = tBtn.AddComponent<Button>();
            string displayLabel = tName == "GUIDE" ? "📖 GUIDE" : tName;
            Text tTxt = CreateText("Label", tBtn.transform, displayLabel, 11, FontStyle.Bold, Color.white);
            tTxt.alignment = TextAnchor.MiddleCenter;
            string capturedCategory = tName;
            b.onClick.AddListener(() => uiManager.SetCategoryFilter(capturedCategory));
        }

        // Recipe List Container
        GameObject recipeListObj = CreateUIObject("Recipe_List", craftPanel.transform);
        recipeListObj.GetComponent<RectTransform>().sizeDelta = new Vector2(470f, 510f);
        VerticalLayoutGroup rlLayout = recipeListObj.AddComponent<VerticalLayoutGroup>();
        rlLayout.spacing = 8f;
        rlLayout.childControlWidth = true;
        rlLayout.childControlHeight = false;

        // --- 10B. RIGHT PANEL: Inventory & Equipment (540 x 630) ---
        GameObject invPanel = CreateCapsule("Inventory_Panel", invModalObj.transform, 540f, 630f, new Color(0.12f, 0.12f, 0.16f, 0.97f));
        VerticalLayoutGroup ipLayout = invPanel.AddComponent<VerticalLayoutGroup>();
        ipLayout.padding = new RectOffset(16, 16, 16, 16);
        ipLayout.spacing = 10f;
        ipLayout.childControlWidth = true;
        ipLayout.childControlHeight = false;

        // Title
        Text invTitle = CreateText("Title", invPanel.transform, "📦 INVENTORY & EQUIPMENT", 20, FontStyle.Bold, new Color(1f, 0.82f, 0.3f));
        invTitle.alignment = TextAnchor.MiddleCenter;
        invTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 30f);

        // Equipment & Paperdoll Section (3 Columns: Armor | Character Preview & Live Stats | Weapons)
        GameObject equipSection = CreateCapsule("Equipment_Section", invPanel.transform, 500f, 175f, new Color(0.08f, 0.08f, 0.11f, 0.94f));
        HorizontalLayoutGroup eqLayout = equipSection.AddComponent<HorizontalLayoutGroup>();
        eqLayout.spacing = 14f;
        eqLayout.childAlignment = TextAnchor.MiddleCenter;
        eqLayout.childControlWidth = false;
        eqLayout.childControlHeight = false;

        // Column 1: Left Armor (Head, Chest)
        GameObject armorCol = CreateUIObject("Armor_Column", equipSection.transform);
        armorCol.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 160f);
        VerticalLayoutGroup armorLayout = armorCol.AddComponent<VerticalLayoutGroup>();
        armorLayout.spacing = 8f;
        armorLayout.childAlignment = TextAnchor.MiddleCenter;
        armorLayout.childControlWidth = false;
        armorLayout.childControlHeight = false;

        CreateEquipmentSlotUI("Head_Slot", armorCol.transform, 100f, 68f, "🪖 Head", out Image headImg, out Text headTxt);
        CreateEquipmentSlotUI("Chest_Slot", armorCol.transform, 100f, 68f, "🛡️ Chest", out Image chestImg, out Text chestTxt);

        // Column 2: Center Paperdoll & Character Preview Frame & Live Player Stats
        GameObject paperdollCol = CreateUIObject("Paperdoll_Column", equipSection.transform);
        paperdollCol.GetComponent<RectTransform>().sizeDelta = new Vector2(260f, 165f);
        VerticalLayoutGroup pdLayout = paperdollCol.AddComponent<VerticalLayoutGroup>();
        pdLayout.spacing = 4f;
        pdLayout.childAlignment = TextAnchor.MiddleCenter;
        pdLayout.childControlWidth = false;
        pdLayout.childControlHeight = false;

        Text charTxt = CreateText("Survivor_Title", paperdollCol.transform, "🧍 SURVIVOR", 14, FontStyle.Bold, new Color(0.85f, 0.9f, 1f));
        charTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 18f);

        // Character Silhouette Frame (Placed between Survivor title and Stats box)
        GameObject charFrameObj = CreateCapsule("Character_Preview_Frame", paperdollCol.transform, 130f, 92f, new Color(0.11f, 0.12f, 0.16f, 0.96f));
        // Subtle outline border
        GameObject frameBorder = CreateUIObject("Border", charFrameObj.transform);
        RectTransform fbRt = frameBorder.GetComponent<RectTransform>();
        fbRt.anchorMin = Vector2.zero;
        fbRt.anchorMax = Vector2.one;
        fbRt.sizeDelta = new Vector2(2f, 2f);
        Image fbImg = frameBorder.AddComponent<Image>();
        fbImg.color = new Color(0.35f, 0.4f, 0.5f, 0.75f);
        frameBorder.transform.SetAsFirstSibling();

        // The Character Mannequin Silhouette Image
        GameObject charImgObj = CreateUIObject("Character_Image", charFrameObj.transform);
        RectTransform ciRt = charImgObj.GetComponent<RectTransform>();
        ciRt.anchorMin = new Vector2(0.5f, 0.5f);
        ciRt.anchorMax = new Vector2(0.5f, 0.5f);
        ciRt.pivot = new Vector2(0.5f, 0.5f);
        ciRt.sizeDelta = new Vector2(70f, 82f);
        Image charImg = charImgObj.AddComponent<Image>();
        charImg.color = new Color(0.78f, 0.84f, 0.94f, 0.95f);
        Sprite mannequinSprite = EnsureSurvivorSilhouetteSprite();
        if (mannequinSprite != null) charImg.sprite = mannequinSprite;

        // Gear overlays positioned over the mannequin
        GameObject hoObj = CreateUIObject("HeadGear_Overlay", charFrameObj.transform);
        RectTransform hoRt = hoObj.GetComponent<RectTransform>();
        hoRt.anchoredPosition = new Vector2(0f, 26f);
        hoRt.sizeDelta = new Vector2(24f, 24f);
        Image headOverlay = hoObj.AddComponent<Image>();
        headOverlay.color = Color.clear;
        hoObj.SetActive(false);

        GameObject coObj = CreateUIObject("ChestGear_Overlay", charFrameObj.transform);
        RectTransform coRt = coObj.GetComponent<RectTransform>();
        coRt.anchoredPosition = new Vector2(0f, 4f);
        coRt.sizeDelta = new Vector2(26f, 26f);
        Image chestOverlay = coObj.AddComponent<Image>();
        chestOverlay.color = Color.clear;
        coObj.SetActive(false);

        GameObject woObj = CreateUIObject("WeaponGear_Overlay", charFrameObj.transform);
        RectTransform woRt = woObj.GetComponent<RectTransform>();
        woRt.anchoredPosition = new Vector2(32f, -4f);
        woRt.sizeDelta = new Vector2(22f, 22f);
        Image weaponOverlay = woObj.AddComponent<Image>();
        weaponOverlay.color = Color.clear;
        woObj.SetActive(false);

        GameObject soObj = CreateUIObject("ShieldGear_Overlay", charFrameObj.transform);
        RectTransform soRt = soObj.GetComponent<RectTransform>();
        soRt.anchoredPosition = new Vector2(-32f, -4f);
        soRt.sizeDelta = new Vector2(22f, 22f);
        Image shieldOverlay = soObj.AddComponent<Image>();
        shieldOverlay.color = Color.clear;
        soObj.SetActive(false);

        // Live Stats Capsule (Placed below the character silhouette)
        GameObject statsCapsule = CreateCapsule("Live_Stats", paperdollCol.transform, 245f, 38f, new Color(0.14f, 0.15f, 0.2f, 0.92f));
        HorizontalLayoutGroup statsLayout = statsCapsule.AddComponent<HorizontalLayoutGroup>();
        statsLayout.spacing = 8f;
        statsLayout.padding = new RectOffset(6, 6, 2, 2);
        statsLayout.childAlignment = TextAnchor.MiddleCenter;
        statsLayout.childControlWidth = false;
        statsLayout.childControlHeight = false;

        Text defStatText = CreateText("DefenseStat", statsCapsule.transform, "🛡️ Def: +0", 13, FontStyle.Bold, new Color(0.35f, 0.85f, 0.65f));
        defStatText.alignment = TextAnchor.MiddleCenter;
        defStatText.GetComponent<RectTransform>().sizeDelta = new Vector2(115f, 28f);

        Text atkStatText = CreateText("AttackStat", statsCapsule.transform, "⚔️ Atk: 10", 13, FontStyle.Bold, new Color(1f, 0.7f, 0.3f));
        atkStatText.alignment = TextAnchor.MiddleCenter;
        atkStatText.GetComponent<RectTransform>().sizeDelta = new Vector2(115f, 28f);

        // Column 3: Right Weapons (Main-Hand, Off-Hand)
        GameObject weaponCol = CreateUIObject("Weapon_Column", equipSection.transform);
        weaponCol.GetComponent<RectTransform>().sizeDelta = new Vector2(100f, 160f);
        VerticalLayoutGroup weaponLayout = weaponCol.AddComponent<VerticalLayoutGroup>();
        weaponLayout.spacing = 8f;
        weaponLayout.childAlignment = TextAnchor.MiddleCenter;
        weaponLayout.childControlWidth = false;
        weaponLayout.childControlHeight = false;

        CreateEquipmentSlotUI("MainHand_Slot", weaponCol.transform, 100f, 68f, "🗡️ Weapon", out Image mainImg, out Text mainTxt);
        CreateEquipmentSlotUI("OffHand_Slot", weaponCol.transform, 100f, 68f, "🛡️ Shield", out Image offImg, out Text offTxt);

        // 16-Slot Grid Section (4x4)
        GameObject gridObj = CreateUIObject("Slots_Grid", invPanel.transform);
        gridObj.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 340f);
        GridLayoutGroup gridLayout = gridObj.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(110f, 72f);
        gridLayout.spacing = new Vector2(10f, 10f);
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < 16; i++)
        {
            GameObject slotObj = CreateCapsule($"Slot_{i}", gridObj.transform, 110f, 72f, new Color(0.18f, 0.18f, 0.22f, 0.9f));
            slotObj.AddComponent<Button>();
            Text sTxt = CreateText("ItemText", slotObj.transform, "", 12, FontStyle.Bold, Color.white);
            sTxt.alignment = TextAnchor.MiddleCenter;
            sTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(104f, 66f);
        }

        // Footer hint
        Text footerHint = CreateText("FooterHint", invPanel.transform, "[I] Close   •   Click to Equip/Use   •   Select Recipe to Craft", 12, FontStyle.Normal, new Color(0.7f, 0.7f, 0.75f));
        footerHint.alignment = TextAnchor.MiddleCenter;
        footerHint.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 24f);

        // Hide modal by default
        invModalObj.SetActive(false);

        // --- 11. Damage Flash Overlay ---
        GameObject flashObj = CreateUIObject("DamageFlash_Overlay", hudRoot.transform);
        RectTransform flashRt = flashObj.GetComponent<RectTransform>();
        flashRt.anchorMin = Vector2.zero;
        flashRt.anchorMax = Vector2.one;
        flashRt.offsetMin = Vector2.zero;
        flashRt.offsetMax = Vector2.zero;
        Image flashImg = flashObj.AddComponent<Image>();
        flashImg.color = new Color(0.85f, 0.05f, 0.05f, 0f);
        flashImg.raycastTarget = false;
        flashObj.transform.SetAsFirstSibling(); // Behind modals, above game screen

        // --- 12. Pause Menu Modal ---
        GameObject pauseModalObj = CreateUIObject("Pause_Modal", hudRoot.transform);
        RectTransform pmRt = pauseModalObj.GetComponent<RectTransform>();
        pmRt.anchorMin = Vector2.zero;
        pmRt.anchorMax = Vector2.one;
        pmRt.offsetMin = Vector2.zero;
        pmRt.offsetMax = Vector2.zero;
        Image pmBg = pauseModalObj.AddComponent<Image>();
        pmBg.color = new Color(0.05f, 0.06f, 0.09f, 0.88f);

        GameObject pmBox = CreateCapsule("Pause_Panel", pauseModalObj.transform, 380f, 420f, new Color(0.12f, 0.13f, 0.18f, 0.98f));
        pmBox.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        VerticalLayoutGroup pmLayout = pmBox.AddComponent<VerticalLayoutGroup>();
        pmLayout.spacing = 16f;
        pmLayout.padding = new RectOffset(24, 24, 28, 28);
        pmLayout.childAlignment = TextAnchor.UpperCenter;
        pmLayout.childControlWidth = true;
        pmLayout.childControlHeight = false;

        Text pmTitle = CreateText("PauseTitle", pmBox.transform, "PAUSED", 22, FontStyle.Bold, new Color(1f, 0.82f, 0.35f));
        pmTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 36f);

        Button resumeBtn = CreateStyledButton("Resume_Button", pmBox.transform, 320f, 48f, "Resume", new Color(0.2f, 0.45f, 0.3f));
        Button settingsBtn = CreateStyledButton("Settings_Button", pmBox.transform, 320f, 48f, "Settings", new Color(0.22f, 0.26f, 0.38f));
        Button pauseQuitBtn = CreateStyledButton("Quit_Button", pmBox.transform, 320f, 48f, "Exit", new Color(0.5f, 0.18f, 0.18f));

        pauseModalObj.SetActive(false);

        // --- 13. Settings Modal (4 Tabs: Gameplay, Graphics, Audio, Controls) ---
        GameObject settingsModalObj = CreateUIObject("Settings_Modal", hudRoot.transform);
        RectTransform smRt = settingsModalObj.GetComponent<RectTransform>();
        smRt.anchorMin = Vector2.zero;
        smRt.anchorMax = Vector2.one;
        smRt.offsetMin = Vector2.zero;
        smRt.offsetMax = Vector2.zero;
        Image smBg = settingsModalObj.AddComponent<Image>();
        smBg.color = new Color(0.05f, 0.06f, 0.09f, 0.94f);

        GameObject smBox = CreateCapsule("Settings_Panel", settingsModalObj.transform, 560f, 550f, new Color(0.12f, 0.13f, 0.18f, 0.98f));
        smBox.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        VerticalLayoutGroup smLayout = smBox.AddComponent<VerticalLayoutGroup>();
        smLayout.spacing = 12f;
        smLayout.padding = new RectOffset(24, 24, 24, 24);
        smLayout.childAlignment = TextAnchor.UpperCenter;
        smLayout.childControlWidth = true;
        smLayout.childControlHeight = false;

        Text smTitle = CreateText("SettingsTitle", smBox.transform, "⚙️ SETTINGS & CONFIGURATION", 22, FontStyle.Bold, new Color(1f, 0.82f, 0.35f));
        smTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 34f);

        // Tabs Header Row
        GameObject tabsHeaderRow = CreateUIObject("Settings_Tabs_Row", smBox.transform);
        tabsHeaderRow.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 36f);
        HorizontalLayoutGroup thLayout = tabsHeaderRow.AddComponent<HorizontalLayoutGroup>();
        thLayout.spacing = 8f;
        thLayout.childAlignment = TextAnchor.MiddleCenter;

        Button gpTabBtn = CreateStyledButton("Tab_Gameplay", tabsHeaderRow.transform, 118f, 34f, "🎮 GAMEPLAY", new Color(0.95f, 0.72f, 0.15f));
        Button grTabBtn = CreateStyledButton("Tab_Graphics", tabsHeaderRow.transform, 118f, 34f, "🖥️ GRAPHICS", new Color(0.22f, 0.25f, 0.32f));
        Button auTabBtn = CreateStyledButton("Tab_Audio", tabsHeaderRow.transform, 118f, 34f, "🔊 AUDIO", new Color(0.22f, 0.25f, 0.32f));
        Button ctTabBtn = CreateStyledButton("Tab_Controls", tabsHeaderRow.transform, 118f, 34f, "⌨️ CONTROLS", new Color(0.22f, 0.25f, 0.32f));

        // TAB 1: Gameplay Panel
        GameObject gpPanel = CreateUIObject("Gameplay_Panel", smBox.transform);
        gpPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 340f);
        VerticalLayoutGroup gpLayout = gpPanel.AddComponent<VerticalLayoutGroup>();
        gpLayout.spacing = 14f;
        gpLayout.childControlWidth = true;
        gpLayout.childControlHeight = false;

        CreateSettingRow(gpPanel.transform, "Mouse Sensitivity:", out GameObject sObj);
        GameObject sensSliderObj = CreateSlider("Sens_Slider", sObj.transform, 150f, 18f, new Color(0.2f, 0.2f, 0.25f), new Color(1f, 0.7f, 0.2f), out _);
        Slider mouseSensSlider = sensSliderObj.GetComponent<Slider>();
        mouseSensSlider.minValue = 20f;
        mouseSensSlider.maxValue = 300f;
        mouseSensSlider.value = 100f;
        Text sensValText = CreateText("SensVal", sObj.transform, "100", 13, FontStyle.Bold, Color.white);
        sensValText.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 24f);

        // TAB 2: Graphics Panel
        GameObject grPanel = CreateUIObject("Graphics_Panel", smBox.transform);
        grPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 340f);
        VerticalLayoutGroup grLayout = grPanel.AddComponent<VerticalLayoutGroup>();
        grLayout.spacing = 14f;
        grLayout.childControlWidth = true;
        grLayout.childControlHeight = false;

        CreateSettingRow(grPanel.transform, "Graphics Quality:", out GameObject qObj);
        DefaultControls.Resources uiRes = new DefaultControls.Resources();
        GameObject qDropdownObj = DefaultControls.CreateDropdown(uiRes);
        qDropdownObj.name = "Quality_Dropdown";
        qDropdownObj.transform.SetParent(qObj.transform, false);
        qDropdownObj.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 32f);
        Dropdown qualityDropdown = qDropdownObj.GetComponent<Dropdown>();

        CreateSettingRow(grPanel.transform, "Fullscreen Mode:", out GameObject fObj);
        GameObject fToggleObj = DefaultControls.CreateToggle(uiRes);
        fToggleObj.name = "Fullscreen_Toggle";
        fToggleObj.transform.SetParent(fObj.transform, false);
        fToggleObj.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 32f);
        Toggle fullscreenToggle = fToggleObj.GetComponent<Toggle>();

        // TAB 3: Audio Panel
        GameObject auPanel = CreateUIObject("Audio_Panel", smBox.transform);
        auPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 340f);
        VerticalLayoutGroup auLayout = auPanel.AddComponent<VerticalLayoutGroup>();
        auLayout.spacing = 14f;
        auLayout.childControlWidth = true;
        auLayout.childControlHeight = false;

        CreateSettingRow(auPanel.transform, "Master Volume:", out GameObject vObj);
        GameObject volSliderObj = CreateSlider("Volume_Slider", vObj.transform, 150f, 18f, new Color(0.2f, 0.2f, 0.25f), new Color(0.3f, 0.7f, 1f), out _);
        Slider volumeSlider = volSliderObj.GetComponent<Slider>();
        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.value = 1f;
        Text volValText = CreateText("VolVal", vObj.transform, "100%", 13, FontStyle.Bold, Color.white);
        volValText.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 24f);

        // TAB 4: Controls Reference Panel
        GameObject ctPanel = CreateUIObject("Controls_Panel", smBox.transform);
        ctPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 340f);
        VerticalLayoutGroup ctLayout = ctPanel.AddComponent<VerticalLayoutGroup>();
        ctLayout.spacing = 6f;
        ctLayout.childControlWidth = true;
        ctLayout.childControlHeight = false;

        CreateKeyGuideRow(ctPanel.transform, "Move Survivor", "W, A, S, D");
        CreateKeyGuideRow(ctPanel.transform, "Sprint (Stamina)", "Left Shift");
        CreateKeyGuideRow(ctPanel.transform, "Jump / Self-Revive", "Space");
        CreateKeyGuideRow(ctPanel.transform, "Select Hotbar Slot", "1 - 6 / Mouse Wheel");
        CreateKeyGuideRow(ctPanel.transform, "Attack / Chop / Mine", "LMB (Hold to repeat)");
        CreateKeyGuideRow(ctPanel.transform, "Eat Food / Shield Block", "RMB (Click or Hold)");
        CreateKeyGuideRow(ctPanel.transform, "Interact / Feed Campfire", "E");
        CreateKeyGuideRow(ctPanel.transform, "Upgrade Structures", "F");
        CreateKeyGuideRow(ctPanel.transform, "Inventory & Crafting", "I / Tab");
        CreateKeyGuideRow(ctPanel.transform, "Pause / Close Window", "ESC");

        // Hide inactive tabs initially
        grPanel.SetActive(false);
        auPanel.SetActive(false);
        ctPanel.SetActive(false);

        Button closeSettingsBtn = CreateStyledButton("CloseSettings_Button", smBox.transform, 340f, 44f, "←  BACK / CLOSE", new Color(0.25f, 0.28f, 0.35f));

        settingsModalObj.SetActive(false);

        // --- 13.5 Survival Guide Book Modal [B] ---
        GameObject bookModalObj = CreateUIObject("SurvivalBook_Modal", hudRoot.transform);
        RectTransform bmRt = bookModalObj.GetComponent<RectTransform>();
        bmRt.anchorMin = Vector2.zero;
        bmRt.anchorMax = Vector2.one;
        bmRt.offsetMin = Vector2.zero;
        bmRt.offsetMax = Vector2.zero;
        Image bmBg = bookModalObj.AddComponent<Image>();
        bmBg.color = new Color(0.04f, 0.05f, 0.08f, 0.92f);

        GameObject bmBox = CreateCapsule("Book_Panel", bookModalObj.transform, 780f, 520f, new Color(0.12f, 0.13f, 0.17f, 0.98f));
        bmBox.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        // Header
        GameObject bmHeader = CreateUIObject("BookHeader", bmBox.transform);
        RectTransform bmhRt = bmHeader.GetComponent<RectTransform>();
        bmhRt.anchorMin = new Vector2(0f, 1f);
        bmhRt.anchorMax = new Vector2(1f, 1f);
        bmhRt.pivot = new Vector2(0.5f, 1f);
        bmhRt.sizeDelta = new Vector2(0f, 50f);
        bmhRt.anchoredPosition = new Vector2(0f, -8f);

        Text bmTitle = CreateText("BookTitle", bmHeader.transform, "📖 SURVIVOR'S FIELD JOURNAL [B]", 20, FontStyle.Bold, new Color(1f, 0.85f, 0.35f));
        bmTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(24f, -14f);
        bmTitle.alignment = TextAnchor.MiddleLeft;

        Button closeBookBtn = CreateStyledButton("CloseBook_Btn", bmHeader.transform, 40f, 34f, "✕", new Color(0.5f, 0.18f, 0.18f));
        closeBookBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(340f, -14f);

        // Body: 2 Columns (Left Topics / Right Content)
        GameObject bmBody = CreateUIObject("BookBody", bmBox.transform);
        RectTransform bmbRt = bmBody.GetComponent<RectTransform>();
        bmbRt.anchorMin = Vector2.zero;
        bmbRt.anchorMax = Vector2.one;
        bmbRt.offsetMin = new Vector2(20f, 20f);
        bmbRt.offsetMax = new Vector2(-20f, -60f);

        // Left Navigation Column
        GameObject bmLeftCol = CreateCapsule("LeftTopicCol", bmBody.transform, 220f, 420f, new Color(0.08f, 0.09f, 0.12f, 0.85f));
        RectTransform bmlRt = bmLeftCol.GetComponent<RectTransform>();
        bmlRt.anchorMin = new Vector2(0f, 0f);
        bmlRt.anchorMax = new Vector2(0f, 1f);
        bmlRt.pivot = new Vector2(0f, 0.5f);
        bmlRt.anchoredPosition = Vector2.zero;
        bmlRt.sizeDelta = new Vector2(220f, 0f);

        VerticalLayoutGroup bmlLayout = bmLeftCol.AddComponent<VerticalLayoutGroup>();
        bmlLayout.spacing = 10f;
        bmlLayout.padding = new RectOffset(10, 10, 14, 14);
        bmlLayout.childAlignment = TextAnchor.UpperCenter;
        bmlLayout.childControlWidth = true;
        bmlLayout.childControlHeight = false;

        Button topicBtn1 = CreateStyledButton("Topic_Campfire", bmLeftCol.transform, 200f, 42f, "🔥 Sacred Fire", new Color(0.28f, 0.22f, 0.15f));
        Button topicBtn2 = CreateStyledButton("Topic_Gathering", bmLeftCol.transform, 200f, 42f, "🌲 Harvesting", new Color(0.18f, 0.26f, 0.2f));
        Button topicBtn3 = CreateStyledButton("Topic_Tools", bmLeftCol.transform, 200f, 42f, "✋ Starter Tools", new Color(0.2f, 0.24f, 0.32f));
        Button topicBtn4 = CreateStyledButton("Topic_Stations", bmLeftCol.transform, 200f, 42f, "⚒️ Workstations", new Color(0.25f, 0.22f, 0.3f));
        Button topicBtn5 = CreateStyledButton("Topic_Tides", bmLeftCol.transform, 200f, 42f, "🌊 Tides & Caves", new Color(0.15f, 0.24f, 0.32f));

        // Right Content Page
        GameObject bmRightPage = CreateCapsule("RightContentPage", bmBody.transform, 490f, 420f, new Color(0.15f, 0.16f, 0.22f, 0.95f));
        RectTransform bmrRt = bmRightPage.GetComponent<RectTransform>();
        bmrRt.anchorMin = new Vector2(0f, 0f);
        bmrRt.anchorMax = new Vector2(1f, 1f);
        bmrRt.offsetMin = new Vector2(236f, 0f);
        bmrRt.offsetMax = Vector2.zero;

        VerticalLayoutGroup bmrLayout = bmRightPage.AddComponent<VerticalLayoutGroup>();
        bmrLayout.spacing = 12f;
        bmrLayout.padding = new RectOffset(20, 20, 20, 20);
        bmrLayout.childAlignment = TextAnchor.UpperLeft;
        bmrLayout.childControlWidth = true;
        bmrLayout.childControlHeight = false;

        Text bookPageTitle = CreateText("PageTitle", bmRightPage.transform, "🔥 SACRED CAMPFIRE & NIGHT DEFENSE", 16, FontStyle.Bold, new Color(1f, 0.85f, 0.35f));
        bookPageTitle.alignment = TextAnchor.MiddleLeft;
        bookPageTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(450f, 28f);

        Text bookPageContent = CreateText("PageContent", bmRightPage.transform, "Survival in Ashbound begins at the Sacred Campfire...", 12, FontStyle.Normal, new Color(0.9f, 0.92f, 0.96f));
        bookPageContent.alignment = TextAnchor.UpperLeft;
        bookPageContent.GetComponent<RectTransform>().sizeDelta = new Vector2(450f, 340f);

        bookModalObj.SetActive(false);

        // --- 14. Death Screen Modal ---
        GameObject deathModalObj = CreateUIObject("Death_Modal", hudRoot.transform);
        RectTransform dmRt = deathModalObj.GetComponent<RectTransform>();
        dmRt.anchorMin = Vector2.zero;
        dmRt.anchorMax = Vector2.one;
        dmRt.offsetMin = Vector2.zero;
        dmRt.offsetMax = Vector2.zero;
        Image dmBg = deathModalObj.AddComponent<Image>();
        dmBg.color = new Color(0.08f, 0.02f, 0.02f, 0.94f);

        GameObject dmBox = CreateCapsule("Death_Panel", deathModalObj.transform, 520f, 460f, new Color(0.14f, 0.06f, 0.06f, 0.98f));
        dmBox.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        VerticalLayoutGroup dmLayout = dmBox.AddComponent<VerticalLayoutGroup>();
        dmLayout.spacing = 15f;
        dmLayout.padding = new RectOffset(26, 26, 30, 30);
        dmLayout.childAlignment = TextAnchor.UpperCenter;
        dmLayout.childControlWidth = true;
        dmLayout.childControlHeight = false;

        Text deathTitle = CreateText("DeathTitle", dmBox.transform, "YOU HAVE FALLEN", 26, FontStyle.Bold, new Color(0.95f, 0.25f, 0.25f));
        deathTitle.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 40f);

        Text deathDaysTxt = CreateText("DaysSurvivedText", dmBox.transform, "DAYS SURVIVED: 1", 16, FontStyle.Bold, new Color(0.9f, 0.85f, 0.7f));
        deathDaysTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 28f);

        Text deathReasonTxt = CreateText("DeathReasonText", dmBox.transform, "CAUSE OF DEATH: THE SHADOWS CONSUMED YOU", 14, FontStyle.Normal, new Color(0.85f, 0.5f, 0.5f));
        deathReasonTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(440f, 30f);

        Button deathRespawnBtn = CreateStyledButton("Respawn_Button", dmBox.transform, 400f, 46f, "Respawn", new Color(0.7f, 0.35f, 0.1f));
        Button deathRestartBtn = CreateStyledButton("Restart_Button", dmBox.transform, 400f, 46f, "Restart", new Color(0.25f, 0.3f, 0.45f));
        Button deathQuitBtn = CreateStyledButton("DeathQuit_Button", dmBox.transform, 400f, 46f, "Exit", new Color(0.45f, 0.15f, 0.15f));

        deathModalObj.SetActive(false);

        // --- 15. Link Everything to UIManager ---
        uiManager.healthSlider = healthSlider;
        uiManager.hungerSlider = hungerSlider;
        uiManager.staminaSlider = staminaSlider;
        uiManager.campfireSlider = fireSlider;
        uiManager.campfireFillImage = fireFill;
        uiManager.campfireTimeText = fireTimeText;
        uiManager.dayText = dayText;
        uiManager.clockDialNeedle = needleRect;
        uiManager.clockPhaseIconText = phaseIconText;
        uiManager.interactionPromptText = centerPromptText;

        // Inventory & Equipment Binds
        uiManager.inventoryModal = invModalObj;
        uiManager.craftingStationTitleText = craftTitle;
        uiManager.recipeListContainer = recipeListObj.transform;
        uiManager.inventorySlotsContainer = gridObj.transform;
        uiManager.hotbarContainer = hotbarObj.transform;
        uiManager.headSlotIcon = headImg;
        uiManager.headSlotText = headTxt;
        uiManager.chestSlotIcon = chestImg;
        uiManager.chestSlotText = chestTxt;
        uiManager.mainHandSlotIcon = mainImg;
        uiManager.mainHandSlotText = mainTxt;
        uiManager.offHandSlotIcon = offImg;
        uiManager.offHandSlotText = offTxt;
        uiManager.equipmentDefenseStatText = defStatText;
        uiManager.equipmentAttackStatText = atkStatText;

        // Paperdoll silhouette & gear overlays
        uiManager.characterPreviewImage = charImg;
        uiManager.headGearOverlay = headOverlay;
        uiManager.chestGearOverlay = chestOverlay;
        uiManager.weaponGearOverlay = weaponOverlay;
        uiManager.shieldGearOverlay = shieldOverlay;

        // Damage Flash, Pause, Settings & Death Binds
        uiManager.damageFlashImage = flashImg;
        uiManager.pauseModal = pauseModalObj;
        uiManager.resumeButton = resumeBtn;
        uiManager.openSettingsButton = settingsBtn;
        uiManager.pauseQuitButton = pauseQuitBtn;

        uiManager.settingsModal = settingsModalObj;
        uiManager.qualityDropdown = qualityDropdown;
        uiManager.fullscreenToggle = fullscreenToggle;
        uiManager.volumeSlider = volumeSlider;
        uiManager.volumeValueText = volValText;
        uiManager.mouseSensitivitySlider = mouseSensSlider;
        uiManager.sensitivityValueText = sensValText;
        uiManager.closeSettingsButton = closeSettingsBtn;

        // Settings Tabs Binds
        uiManager.gameplayTabPanel = gpPanel;
        uiManager.graphicsTabPanel = grPanel;
        uiManager.audioTabPanel = auPanel;
        uiManager.controlsTabPanel = ctPanel;
        uiManager.gameplayTabButton = gpTabBtn;
        uiManager.graphicsTabButton = grTabBtn;
        uiManager.audioTabButton = auTabBtn;
        uiManager.controlsTabButton = ctTabBtn;

        // Survival Book [B] Binds
        uiManager.survivalBookModal = bookModalObj;
        uiManager.bookPageTitleText = bookPageTitle;
        uiManager.bookPageContentText = bookPageContent;
        uiManager.closeBookButton = closeBookBtn;
        uiManager.bookTopicBtnCampfire = topicBtn1;
        uiManager.bookTopicBtnGathering = topicBtn2;
        uiManager.bookTopicBtnTools = topicBtn3;
        uiManager.bookTopicBtnStations = topicBtn4;
        uiManager.bookTopicBtnTides = topicBtn5;

        uiManager.deathModal = deathModalObj;
        uiManager.deathDaysSurvivedText = deathDaysTxt;
        uiManager.deathReasonText = deathReasonTxt;
        uiManager.deathRespawnButton = deathRespawnBtn;
        uiManager.deathRestartButton = deathRestartBtn;
        uiManager.deathQuitButton = deathQuitBtn;

        // Auto-link Campfire Point Light if not set
        Campfire campfire = Object.FindAnyObjectByType<Campfire>();
        if (campfire != null && campfire.fireLight == null)
        {
            Undo.RecordObject(campfire, "Link Campfire Light");
            campfire.fireLight = campfire.GetComponentInChildren<Light>();
            EditorUtility.SetDirty(campfire);
        }

        // Auto-ensure CraftingManager in Scene
        CraftingManager craftingManager = Object.FindAnyObjectByType<CraftingManager>();
        if (craftingManager == null)
        {
            GameObject cmObj = new GameObject("CraftingManager", typeof(CraftingManager));
            craftingManager = cmObj.GetComponent<CraftingManager>();
            Undo.RegisterCreatedObjectUndo(cmObj, "Create CraftingManager");
        }
        if (craftingManager != null)
        {
            craftingManager.LoadAllRecipes();
            EditorUtility.SetDirty(craftingManager);
        }

        EditorUtility.SetDirty(uiManager);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Ashbound] Stylized In-Game HUD + Inventory + Pause + Settings + Death Screen successfully built and bound!");
    }

    private static void CreateEquipmentSlotUI(string name, Transform parent, float width, float height, string defaultLabel, out Image iconImg, out Text labelTxt)
    {
        GameObject slotObj = CreateCapsule(name, parent, width, height, new Color(0.15f, 0.16f, 0.22f, 0.95f));
        slotObj.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

        iconImg = slotObj.GetComponent<Image>();
        slotObj.AddComponent<Button>();

        labelTxt = CreateText("Label", slotObj.transform, defaultLabel, 11, FontStyle.Bold, new Color(0.85f, 0.85f, 0.92f));
        labelTxt.alignment = TextAnchor.MiddleCenter;
        labelTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(width - 8f, height - 8f);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static GameObject CreateCapsule(string name, Transform parent, float width, float height, Color bg)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, height);
        Image img = obj.AddComponent<Image>();
        img.color = bg;
        return obj;
    }

    private static Text CreateText(string name, Transform parent, string text, int size, FontStyle style, Color color)
    {
        GameObject obj = CreateUIObject(name, parent);
        Text t = obj.AddComponent<Text>();
        t.text = text;
        t.font = defaultFont;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        return t;
    }

    private static Text CreateIconText(string name, Transform parent, string iconSymbol, int size, Color color)
    {
        Text t = CreateText(name, parent, iconSymbol, size, FontStyle.Bold, color);
        t.GetComponent<RectTransform>().sizeDelta = new Vector2(size + 10f, size + 10f);
        return t;
    }

    private static GameObject CreateSlider(string name, Transform parent, float width, float height, Color bgColor, Color fillColor, out Image fillImage)
    {
        GameObject sliderObj = CreateUIObject(name, parent);
        RectTransform rt = sliderObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(width, height);
        Slider slider = sliderObj.AddComponent<Slider>();

        // Background
        GameObject bgObj = CreateUIObject("Background", sliderObj.transform);
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.color = bgColor;

        // Fill Area
        GameObject fillArea = CreateUIObject("Fill Area", sliderObj.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.sizeDelta = Vector2.zero;

        // Fill
        GameObject fillObj = CreateUIObject("Fill", fillArea.transform);
        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;
        fillImage = fillObj.AddComponent<Image>();
        fillImage.color = fillColor;

        slider.targetGraphic = bgImg;
        slider.fillRect = fillRect;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        return sliderObj;
    }

    private static void CreateVitalRow(string name, Transform parent, string icon, Color barColor, out Slider slider)
    {
        GameObject row = CreateUIObject(name, parent);
        RectTransform rt = row.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(300f, 28f);

        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;

        CreateIconText("Icon", row.transform, icon, 22, barColor);
        GameObject sliderObj = CreateSlider("Bar", row.transform, 220f, 20f, new Color(0.15f, 0.16f, 0.2f, 0.85f), barColor, out Image _);
        slider = sliderObj.GetComponent<Slider>();
        slider.value = 1f;
    }

    private static void CreateHotbarSlot(string name, Transform parent, bool isSelected, int slotNum)
    {
        GameObject slot = CreateUIObject(name, parent);
        RectTransform rt = slot.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(74f, 74f);

        Image img = slot.AddComponent<Image>();
        img.color = new Color(0.14f, 0.15f, 0.2f, 0.92f);

        // Border outline
        GameObject outline = CreateUIObject("Outline", slot.transform);
        RectTransform outRect = outline.GetComponent<RectTransform>();
        outRect.anchorMin = Vector2.zero;
        outRect.anchorMax = Vector2.one;
        outRect.sizeDelta = isSelected ? new Vector2(4f, 4f) : new Vector2(2f, 2f);
        Image outImg = outline.AddComponent<Image>();
        outImg.color = isSelected ? new Color(1f, 0.72f, 0.1f) : new Color(0.28f, 0.3f, 0.38f, 0.6f);
        outline.transform.SetAsFirstSibling();

        // Slot number label
        Text numTxt = CreateText("SlotNum", slot.transform, slotNum.ToString(), 13, FontStyle.Bold, new Color(0.7f, 0.75f, 0.85f));
        numTxt.alignment = TextAnchor.UpperLeft;
        RectTransform numRt = numTxt.GetComponent<RectTransform>();
        numRt.anchorMin = new Vector2(0f, 1f);
        numRt.anchorMax = new Vector2(0f, 1f);
        numRt.pivot = new Vector2(0f, 1f);
        numRt.anchoredPosition = new Vector2(6f, -4f);
        numRt.sizeDelta = new Vector2(24f, 20f);

        // Item Icon Image
        GameObject iconObj = CreateUIObject("ItemIcon", slot.transform);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.15f, 0.22f);
        iconRt.anchorMax = new Vector2(0.85f, 0.92f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;
        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconObj.SetActive(false);

        // Item text
        Text itemTxt = CreateText("ItemText", slot.transform, "", 11, FontStyle.Bold, Color.white);
        itemTxt.alignment = TextAnchor.MiddleCenter;
        RectTransform itRt = itemTxt.GetComponent<RectTransform>();
        itRt.anchorMin = Vector2.zero;
        itRt.anchorMax = Vector2.one;
        itRt.offsetMin = new Vector2(4f, 4f);
        itRt.offsetMax = new Vector2(-4f, -4f);
    }

    private static void CreatePromptBadge(string name, Transform parent, string text, Vector2 anchor, Vector2 pos)
    {
        GameObject badge = CreateCapsule(name, parent, 120f, 38f, new Color(0.12f, 0.13f, 0.17f, 0.88f));
        RectTransform rt = badge.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;

        Text t = CreateText("Label", badge.transform, text, 14, FontStyle.Bold, Color.white);
        t.alignment = TextAnchor.MiddleCenter;
        t.GetComponent<RectTransform>().sizeDelta = new Vector2(110f, 32f);
    }

    private static Button CreateStyledButton(string name, Transform parent, float width, float height, string label, Color bgColor)
    {
        GameObject btnObj = CreateCapsule(name, parent, width, height, bgColor);
        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnObj.GetComponent<Image>();
        Text txt = CreateText("Label", btnObj.transform, label, 14, FontStyle.Bold, Color.white);
        txt.alignment = TextAnchor.MiddleCenter;
        txt.GetComponent<RectTransform>().sizeDelta = new Vector2(width - 10f, height - 6f);
        return btn;
    }

    private static void CreateSettingRow(Transform parent, string label, out GameObject container)
    {
        container = CreateUIObject("SettingRow_" + label.Replace(" ", "_"), parent);
        container.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 36f);
        HorizontalLayoutGroup hlg = container.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        Text lbl = CreateText("Label", container.transform, label, 13, FontStyle.Bold, new Color(0.85f, 0.88f, 0.95f));
        lbl.alignment = TextAnchor.MiddleLeft;
        lbl.GetComponent<RectTransform>().sizeDelta = new Vector2(170f, 30f);
    }

    private static void CreateKeyGuideRow(Transform parent, string actionName, string keyBinding)
    {
        GameObject row = CreateUIObject("KeyRow_" + actionName.Replace(" ", "_"), parent);
        row.GetComponent<RectTransform>().sizeDelta = new Vector2(480f, 26f);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        Text aTxt = CreateText("Action", row.transform, actionName, 12, FontStyle.Bold, new Color(0.85f, 0.88f, 0.95f));
        aTxt.alignment = TextAnchor.MiddleLeft;
        aTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 24f);

        Text kTxt = CreateText("Key", row.transform, $"[{keyBinding}]", 12, FontStyle.Bold, new Color(1f, 0.82f, 0.35f));
        kTxt.alignment = TextAnchor.MiddleRight;
        kTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 24f);
    }

    public static Sprite EnsureSurvivorSilhouetteSprite()
    {
        string dir = "Assets/UI/Sprites";
        string path = $"{dir}/survivor_silhouette.png";
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        if (File.Exists(path))
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        int width = 256;
        int height = 256;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color clear = new Color(0, 0, 0, 0);
        Color sil = new Color(0.78f, 0.84f, 0.94f, 0.95f);

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                tex.SetPixel(x, y, clear);

        Vector2 headCenter = new Vector2(128, 204);
        float headRadius = 24f;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool isInside = false;

                // 1. Head
                if (Vector2.Distance(new Vector2(x, y), headCenter) <= headRadius)
                {
                    isInside = true;
                }

                // 2. Neck
                if (y >= 174 && y <= 186 && Mathf.Abs(x - 128) <= 12)
                {
                    isInside = true;
                }

                // 3. Torso
                if (y >= 92 && y <= 176)
                {
                    float t = (y - 92f) / (176f - 92f);
                    float halfWidth = Mathf.Lerp(28f, 44f, t);
                    if (Mathf.Abs(x - 128) <= halfWidth) isInside = true;
                }

                // 4. Arms
                if (y >= 95 && y <= 168)
                {
                    float tArm = (y - 95f) / (168f - 95f);
                    float leftArmCenterX = Mathf.Lerp(78f, 92f, tArm);
                    if (Mathf.Abs(x - leftArmCenterX) <= 12f) isInside = true;

                    float rightArmCenterX = Mathf.Lerp(178f, 164f, tArm);
                    if (Mathf.Abs(x - rightArmCenterX) <= 12f) isInside = true;
                }

                // 5. Legs
                if (y >= 18 && y <= 96)
                {
                    float tLeg = (y - 18f) / (96f - 18f);
                    float leftLegCenterX = Mathf.Lerp(106f, 112f, tLeg);
                    float legHalfWidth = Mathf.Lerp(11f, 15f, tLeg);
                    if (Mathf.Abs(x - leftLegCenterX) <= legHalfWidth) isInside = true;

                    float rightLegCenterX = Mathf.Lerp(150f, 144f, tLeg);
                    if (Mathf.Abs(x - rightLegCenterX) <= legHalfWidth) isInside = true;
                }

                if (isInside)
                {
                    tex.SetPixel(x, y, sil);
                }
            }
        }

        tex.Apply();
        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(path, bytes);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 100f;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
