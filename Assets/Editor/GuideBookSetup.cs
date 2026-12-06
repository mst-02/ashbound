using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Editor tool that creates the Guide Book UI panel and sample BuildableData assets.
/// Also creates the BuildingPlacement and GuideBookUI components on the player.
/// </summary>
public static class GuideBookSetup
{
    private static readonly string BUILDABLES_DIR = "Assets/Resources/Buildables";
    private static readonly string ITEMS_DIR = "Assets/ScriptableObjects/Items";

    [MenuItem("Tools/Ashbound/Setup Guide Book System")]
    public static void SetupAll()
    {
        CreateBuildableAssets();
        SetupGuideBookUI();
        SetupPlayerComponents();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GuideBookSetup] Guide Book system setup complete!");
    }

    private static void CreateBuildableAssets()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(BUILDABLES_DIR))
            AssetDatabase.CreateFolder("Assets/Resources", "Buildables");

        // Load item references
        ItemData wood = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/wood.asset");
        ItemData stone = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stone.asset");
        ItemData stick = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/stick.asset");
        ItemData rock = AssetDatabase.LoadAssetAtPath<ItemData>($"{ITEMS_DIR}/rock.asset");

        // === TRAPS ===
        CreateBuildable("spike_trap", "Spike Trap", BuildableCategory.Traps,
            "A deadly ground trap with wooden spikes. Deals heavy damage to monsters that walk over it.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 3 },
                new ResourceRequirement { item = stick, amount = 4 }
            });

        CreateBuildable("snare_trap", "Snare Trap", BuildableCategory.Traps,
            "A rope snare that slows down and immobilizes enemies for 5 seconds.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = stick, amount = 5 },
                new ResourceRequirement { item = wood, amount = 2 }
            });

        CreateBuildable("pit_trap", "Pit Trap", BuildableCategory.Traps,
            "A covered pit that monsters fall into, taking fall damage and getting stuck.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 6 },
                new ResourceRequirement { item = stick, amount = 3 },
                new ResourceRequirement { item = stone, amount = 2 }
            });

        CreateBuildable("bear_trap", "Bear Trap", BuildableCategory.Traps,
            "A metal jaw trap that clamps onto monsters, dealing continuous damage.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = stone, amount = 5 },
                new ResourceRequirement { item = rock, amount = 3 },
                new ResourceRequirement { item = stick, amount = 2 }
            });

        CreateBuildable("alarm_trap", "Alarm Trap", BuildableCategory.Traps,
            "A tripwire alarm that alerts you when monsters are nearby. Makes a loud noise.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = stick, amount = 6 },
                new ResourceRequirement { item = rock, amount = 2 }
            });

        // === BUILDINGS ===
        CreateBuildable("wooden_wall", "Wooden Wall", BuildableCategory.Buildings,
            "A sturdy wooden wall section for building shelters. Can be connected to form rooms.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 5 },
                new ResourceRequirement { item = stick, amount = 2 }
            });

        CreateBuildable("wooden_door", "Wooden Door", BuildableCategory.Buildings,
            "A door that can be opened and closed. Place between walls to create an entrance.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 4 },
                new ResourceRequirement { item = stick, amount = 3 },
                new ResourceRequirement { item = rock, amount = 1 }
            });

        CreateBuildable("watchtower", "Watchtower", BuildableCategory.Buildings,
            "A tall wooden tower for scouting the island. Climb up to spot threats from afar.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 10 },
                new ResourceRequirement { item = stick, amount = 6 },
                new ResourceRequirement { item = stone, amount = 4 }
            });

        CreateBuildable("storage_chest", "Storage Chest", BuildableCategory.Buildings,
            "A wooden chest for storing extra items. Holds up to 16 item stacks.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 6 },
                new ResourceRequirement { item = rock, amount = 2 }
            });

        CreateBuildable("wooden_fence", "Wooden Fence", BuildableCategory.Buildings,
            "A short fence section for marking territory or creating animal pens.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 3 },
                new ResourceRequirement { item = stick, amount = 4 }
            });

        // === WEAPONS ===
        CreateBuildable("bow_stand", "Bow Crafting Stand", BuildableCategory.Weapons,
            "A workstation for crafting bows and arrows from wood and stone.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 4 },
                new ResourceRequirement { item = stick, amount = 6 },
                new ResourceRequirement { item = stone, amount = 2 }
            });

        CreateBuildable("weapon_rack", "Weapon Rack", BuildableCategory.Weapons,
            "Display and store your crafted weapons. Holds up to 4 weapons.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 5 },
                new ResourceRequirement { item = stick, amount = 3 }
            });

        // === DECORATIONS ===
        CreateBuildable("torch_post", "Torch Post", BuildableCategory.Decorations,
            "A standing torch that illuminates the area around it at night. Requires fuel to burn.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 2 },
                new ResourceRequirement { item = stick, amount = 3 },
                new ResourceRequirement { item = rock, amount = 1 }
            });

        CreateBuildable("flag_post", "Flag Post", BuildableCategory.Decorations,
            "A tall flag post to mark your base location. Visible from far away.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 3 },
                new ResourceRequirement { item = stick, amount = 5 }
            });

        // === UTILITIES ===
        CreateBuildable("drying_rack", "Drying Rack", BuildableCategory.Utilities,
            "A rack for drying meat and fish. Preserves food to last longer without spoiling.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 4 },
                new ResourceRequirement { item = stick, amount = 6 }
            });

        CreateBuildable("rain_collector", "Rain Collector", BuildableCategory.Utilities,
            "Collects rainwater for drinking. Slowly fills during rain. Restores thirst when used.",
            new ResourceRequirement[] {
                new ResourceRequirement { item = wood, amount = 3 },
                new ResourceRequirement { item = stone, amount = 3 },
                new ResourceRequirement { item = stick, amount = 2 }
            });

        Debug.Log("[GuideBookSetup] Created all BuildableData assets in Resources/Buildables/");
    }

    private static void CreateBuildable(string id, string displayName, BuildableCategory category,
                                         string description, ResourceRequirement[] requirements)
    {
        string path = $"{BUILDABLES_DIR}/{id}.asset";

        BuildableData existing = AssetDatabase.LoadAssetAtPath<BuildableData>(path);
        if (existing != null)
        {
            // Update existing
            existing.buildableId = id;
            existing.buildableName = displayName;
            existing.category = category;
            existing.description = description;
            existing.requirements = requirements;
            EditorUtility.SetDirty(existing);
            return;
        }

        BuildableData data = ScriptableObject.CreateInstance<BuildableData>();
        data.buildableId = id;
        data.buildableName = displayName;
        data.category = category;
        data.description = description;
        data.requirements = requirements;
        data.snapToGround = true;
        data.placementRange = 8f;

        AssetDatabase.CreateAsset(data, path);
    }

    private static void SetupGuideBookUI()
    {
        // Find Canvas
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[GuideBookSetup] No Canvas found in scene!");
            return;
        }

        // Check if already exists
        Transform existing = canvas.transform.Find("GuideBook_Panel");
        if (existing != null)
        {
            Debug.Log("[GuideBookSetup] GuideBook_Panel already exists, skipping UI creation.");
            return;
        }

        // Create the book panel
        GameObject panel = CreatePanel(canvas.transform, "GuideBook_Panel",
            new Vector2(700, 500), new Color(0.12f, 0.1f, 0.08f, 0.95f));
        panel.SetActive(false);

        // Title bar
        CreateText(panel.transform, "BookTitle", "📖 Survival Guide",
            new Vector2(0, 220), new Vector2(400, 40), 22, Color.white, FontStyle.Bold);

        // Close button
        GameObject closeBtn = CreateButton(panel.transform, "CloseBtn", "✕",
            new Vector2(320, 220), new Vector2(40, 40), new Color(0.8f, 0.2f, 0.2f));

        // Category buttons row
        float catY = 175f;
        float catWidth = 120f;
        float catSpacing = 130f;
        float startX = -260f;

        GameObject btnTraps = CreateButton(panel.transform, "BtnTraps", "🪤 Traps",
            new Vector2(startX, catY), new Vector2(catWidth, 35), new Color(0.9f, 0.7f, 0.2f));
        GameObject btnBuildings = CreateButton(panel.transform, "BtnBuildings", "🏠 Buildings",
            new Vector2(startX + catSpacing, catY), new Vector2(catWidth, 35), new Color(0.3f, 0.3f, 0.3f));
        GameObject btnWeapons = CreateButton(panel.transform, "BtnWeapons", "⚔️ Weapons",
            new Vector2(startX + catSpacing * 2, catY), new Vector2(catWidth, 35), new Color(0.3f, 0.3f, 0.3f));
        GameObject btnDecorations = CreateButton(panel.transform, "BtnDecorations", "🏮 Decor",
            new Vector2(startX + catSpacing * 3, catY), new Vector2(catWidth, 35), new Color(0.3f, 0.3f, 0.3f));
        GameObject btnUtilities = CreateButton(panel.transform, "BtnUtilities", "🔧 Utils",
            new Vector2(startX + catSpacing * 4, catY), new Vector2(catWidth, 35), new Color(0.3f, 0.3f, 0.3f));

        // Item icon placeholder
        GameObject iconBg = CreatePanel(panel.transform, "ItemIconBg",
            new Vector2(120, 120), new Color(0.2f, 0.18f, 0.15f, 0.9f));
        iconBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(-220, 40);

        GameObject iconImg = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
        iconImg.transform.SetParent(iconBg.transform, false);
        RectTransform iconRT = iconImg.GetComponent<RectTransform>();
        iconRT.sizeDelta = new Vector2(100, 100);
        Image iconImage = iconImg.GetComponent<Image>();
        iconImage.enabled = false;

        // Item title
        GameObject itemTitle = CreateText(panel.transform, "ItemTitle", "Item Name",
            new Vector2(50, 110), new Vector2(350, 35), 20, new Color(1f, 0.85f, 0.4f), FontStyle.Bold);

        // Description
        GameObject descText = CreateText(panel.transform, "DescText", "Description goes here...",
            new Vector2(50, 55), new Vector2(350, 80), 14, new Color(0.85f, 0.85f, 0.85f), FontStyle.Normal);

        // Requirements
        GameObject reqText = CreateText(panel.transform, "ReqText", "📦 Requirements:",
            new Vector2(50, -50), new Vector2(350, 120), 14, new Color(0.9f, 0.9f, 0.7f), FontStyle.Normal);

        // Page navigation
        GameObject prevBtn = CreateButton(panel.transform, "PrevPageBtn", "◀ Prev",
            new Vector2(-200, -210), new Vector2(120, 40), new Color(0.3f, 0.5f, 0.7f));
        GameObject pageNum = CreateText(panel.transform, "PageNumber", "1 / 5",
            new Vector2(0, -210), new Vector2(100, 35), 16, Color.white, FontStyle.Normal);
        GameObject nextBtn = CreateButton(panel.transform, "NextPageBtn", "Next ▶",
            new Vector2(200, -210), new Vector2(120, 40), new Color(0.3f, 0.5f, 0.7f));

        // Build button
        GameObject buildBtn = CreateButton(panel.transform, "BuildBtn", "🔨 BUILD",
            new Vector2(0, -160), new Vector2(200, 45), new Color(0.2f, 0.7f, 0.3f));

        // Wire up GuideBookUI component
        GuideBookUI bookUI = panel.GetComponent<GuideBookUI>();
        if (bookUI == null) bookUI = panel.AddComponent<GuideBookUI>();

        // Note: bookPanel is no longer needed — UIManager manages visibility via SetActive
        bookUI.btnTraps = btnTraps.GetComponent<Button>();
        bookUI.btnBuildings = btnBuildings.GetComponent<Button>();
        bookUI.btnWeapons = btnWeapons.GetComponent<Button>();
        bookUI.btnDecorations = btnDecorations.GetComponent<Button>();
        bookUI.btnUtilities = btnUtilities.GetComponent<Button>();
        bookUI.titleText = itemTitle.GetComponent<Text>();
        bookUI.descriptionText = descText.GetComponent<Text>();
        bookUI.requirementsText = reqText.GetComponent<Text>();
        bookUI.itemIcon = iconImage;
        bookUI.pageNumberText = pageNum.GetComponent<Text>();
        bookUI.btnPrevPage = prevBtn.GetComponent<Button>();
        bookUI.btnNextPage = nextBtn.GetComponent<Button>();
        bookUI.btnBuild = buildBtn.GetComponent<Button>();
        bookUI.btnClose = closeBtn.GetComponent<Button>();

        Debug.Log("[GuideBookSetup] Guide Book UI panel created.");

#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
#endif
    }

    private static void SetupPlayerComponents()
    {
        GameObject player = GameObject.Find("player");
        if (player == null)
        {
            Debug.LogWarning("[GuideBookSetup] 'player' object not found. Add BuildingPlacement manually.");
            return;
        }

        if (player.GetComponent<BuildingPlacement>() == null)
        {
            BuildingPlacement bp = player.AddComponent<BuildingPlacement>();
            Camera cam = player.GetComponentInChildren<Camera>();
            if (cam != null) bp.playerCamera = cam;
            Debug.Log("[GuideBookSetup] Added BuildingPlacement to player.");
        }
    }

    // === UI Helper Methods ===

    private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        Image img = go.GetComponent<Image>();
        img.color = color;
        return go;
    }

    private static GameObject CreateText(Transform parent, string name, string content,
        Vector2 pos, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Text txt = go.GetComponent<Text>();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.fontStyle = style;
        txt.font = Font.CreateDynamicFontFromOSFont("Arial", fontSize);
        txt.alignment = TextAnchor.UpperLeft;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.supportRichText = true;
        return go;
    }

    private static GameObject CreateButton(Transform parent, string name, string label,
        Vector2 pos, Vector2 size, Color bgColor)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        // Button label
        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        labelGo.transform.SetParent(go.transform, false);
        RectTransform labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        Text txt = labelGo.GetComponent<Text>();
        txt.text = label;
        txt.fontSize = 14;
        txt.color = Color.white;
        txt.fontStyle = FontStyle.Bold;
        txt.font = Font.CreateDynamicFontFromOSFont("Arial", 14);
        txt.alignment = TextAnchor.MiddleCenter;

        return go;
    }
}
