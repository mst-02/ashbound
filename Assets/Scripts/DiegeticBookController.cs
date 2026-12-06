using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Physical 3D In-Hand Crafting & Building Guide Book opened by [B]:
/// Raises Survival_GuideBook_3D into the player's hands in front of the camera,
/// renders clickable inked WorldSpace Left/Right pages directly on the physical book,
/// flips pages tactilely, and triggers BuildingPlacement right from the page.
/// Replaces the old arcade floating UI panel.
/// </summary>
public class DiegeticBookController : MonoBehaviour
{
    public static DiegeticBookController Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isOpen;

    private enum BookMode { Info, Build }

    private bool isOpen = false;
    private GameObject bookRigRoot;
    private Transform bookMeshTransform;

    private BookMode currentMode = BookMode.Info;
    private readonly List<BuildableData> allBuildables = new List<BuildableData>();
    private readonly List<CraftingRecipe> allRecipes = new List<CraftingRecipe>();
    private List<BuildableData> filtered = new List<BuildableData>();
    private BuildableCategory currentCat = BuildableCategory.Buildings;
    private int pageIndex = 0;

    private float pullProgress = 0f;
    private float flipAnimTimer = 0f;
    private int flipDir = 1;

    // 2 Main Left Tabs (INFO | BUILD) + Build Sub-Categories + Single Clean Action Button
    private Button infoTabBtn;
    private Button buildTabBtn;
    private GameObject buildCategoriesRow;
    private readonly List<Button> categoryButtons = new List<Button>();
    private Text leftHeaderText;
    private Text leftItemTitle;
    private Text leftItemDesc;
    private Image leftItemIcon;
    private Text rightHeaderText;
    private Text rightReqsText;
    private Text rightPageNumText;
    private Button actionButton;
    private Text actionButtonLabel;
    private Button prevButton;
    private Button nextButton;

    public static DiegeticBookController GetOrCreate()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<DiegeticBookController>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("DiegeticBookController");
        Instance = go.AddComponent<DiegeticBookController>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying) Destroy(this);
            else DestroyImmediate(this);
            return;
        }
        Instance = this;
    }

    public static void Toggle()
    {
        var ctrl = GetOrCreate();
        if (ctrl.isOpen) ctrl.CloseBook();
        else ctrl.OpenBook();
    }

    public void OpenBook(bool instantForInspection = false)
    {
        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam == null) return;

        if (DiegeticStoryBoardReader.IsOpen) DiegeticStoryBoardReader.CloseBoard();
        if (DiegeticBackpackController.IsOpen) DiegeticBackpackController.CloseBackpack();

        LoadData();
        EnsureBookRig(cam.transform);

        isOpen = true;
        pullProgress = instantForInspection ? 1f : 0f;
        bookRigRoot.SetActive(true);
        UpdateRigTransform();
        SetBookMode(currentMode);
        if (Application.isPlaying && !instantForInspection)
            AshboundAudioManager.PlayBookSound(BookAudioKind.Open);

        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (UIManager.Instance != null) UIManager.Instance.HideInteractionPrompt();
        }
    }

    public void CloseBook()
    {
        if (isOpen && Application.isPlaying)
            AshboundAudioManager.PlayBookSound(BookAudioKind.Close);
        isOpen = false;
        if (bookRigRoot != null) bookRigRoot.SetActive(false);
        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        if (!isOpen) return;

        if (pullProgress < 1f)
        {
            pullProgress = Mathf.MoveTowards(pullProgress, 1f, Time.unscaledDeltaTime * 6.5f);
            UpdateRigTransform();
        }

        if (flipAnimTimer > 0f && bookMeshTransform != null)
        {
            flipAnimTimer = Mathf.Max(0f, flipAnimTimer - Time.unscaledDeltaTime * 4.5f);
            float t = Mathf.Sin(flipAnimTimer * Mathf.PI);
            bookMeshTransform.localRotation = Quaternion.Euler(-70f + t * 5f, t * 8f * flipDir, t * 7f * flipDir);
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) || AshboundInput.GetActionDown(GameAction.MoveLeft)) StepPage(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || AshboundInput.GetActionDown(GameAction.MoveRight)) StepPage(1);
    }

    private void UpdateRigTransform()
    {
        if (bookRigRoot == null) return;
        float ease = Mathf.SmoothStep(0f, 1f, pullProgress);
        bookRigRoot.transform.localPosition = Vector3.Lerp(
            new Vector3(0f, -0.35f, 0.34f),
            new Vector3(0f, -0.02f, 0.42f),
            ease);
    }

    private void LoadData()
    {
        allBuildables.Clear();
        BuildableData[] loaded = Resources.LoadAll<BuildableData>("Buildables");
        if (loaded != null) allBuildables.AddRange(loaded.Where(b => b != null));

        allRecipes.Clear();
        if (CraftingManager.Instance != null)
        {
            if (CraftingManager.Instance.allRecipes == null || CraftingManager.Instance.allRecipes.Count == 0)
                CraftingManager.Instance.LoadAllRecipes();
            allRecipes.AddRange(CraftingManager.Instance.allRecipes.Where(r => r != null));
        }
        else
        {
            allRecipes.AddRange(AshboundAssetRegistry.GetAllRecipes().Where(r => r != null));
        }
    }

    private void SetBookMode(BookMode mode)
    {
        currentMode = mode;
        pageIndex = 0;

        if (infoTabBtn != null)
            infoTabBtn.GetComponent<Image>().color = mode == BookMode.Info ? new Color(0.55f, 0.30f, 0.10f, 0.96f) : new Color(0.24f, 0.17f, 0.11f, 0.78f);
        if (buildTabBtn != null)
            buildTabBtn.GetComponent<Image>().color = mode == BookMode.Build ? new Color(0.55f, 0.30f, 0.10f, 0.96f) : new Color(0.24f, 0.17f, 0.11f, 0.78f);
        if (buildCategoriesRow != null)
            buildCategoriesRow.SetActive(mode == BookMode.Build);

        if (mode == BookMode.Build) SwitchCategory(currentCat);
        else RefreshBookSpread();
    }

    private void SwitchCategory(BuildableCategory cat)
    {
        currentCat = cat;
        pageIndex = 0;
        filtered = allBuildables.Where(b => b.category == cat).ToList();
        if (filtered.Count == 0 && allBuildables.Count > 0) filtered = new List<BuildableData>(allBuildables);

        BuildableCategory[] order =
        {
            BuildableCategory.Buildings, BuildableCategory.Utilities,
            BuildableCategory.Traps, BuildableCategory.Weapons, BuildableCategory.Decorations
        };
        for (int i = 0; i < categoryButtons.Count && i < order.Length; i++)
        {
            Image im = categoryButtons[i].GetComponent<Image>();
            if (im != null)
                im.color = order[i] == currentCat
                    ? new Color(0.55f, 0.30f, 0.10f, 0.95f)
                    : new Color(0.24f, 0.17f, 0.11f, 0.78f);
        }
        RefreshBookSpread();
    }

    private void StepPage(int delta)
    {
        int total = currentMode == BookMode.Info ? Mathf.Max(1, GetInspectableInfoItems().Count) : filtered.Count;
        if (total <= 1) return;
        pageIndex = (pageIndex + delta + total) % total;
        flipDir = delta >= 0 ? 1 : -1;
        flipAnimTimer = 1f;
        if (Application.isPlaying) AshboundAudioManager.PlayBookSound(BookAudioKind.Flip);
        RefreshBookSpread();
    }

    private List<ItemData> GetInspectableInfoItems()
    {
        var items = new List<ItemData>();
        ItemData active = Inventory.Instance != null ? Inventory.Instance.GetActiveHotbarItem() : null;
        if (active != null) items.Add(active);

        if (Inventory.Instance != null)
        {
            foreach (var s in Inventory.Instance.hotbarSlots)
                if (s != null && s.item != null && s.quantity > 0 && !items.Contains(s.item)) items.Add(s.item);
            foreach (var s in Inventory.Instance.GetAllSlots())
                if (s != null && s.item != null && s.quantity > 0 && !items.Contains(s.item)) items.Add(s.item);
        }
        if (items.Count == 0)
        {
            string[] starterKeys = { "wood", "stone", "stick", "feather", "fiber", "rope", "iron_ingot" };
            foreach (var k in starterKeys)
            {
                var it = AshboundAssetRegistry.GetItem(k);
                if (it != null && !items.Contains(it)) items.Add(it);
            }
        }
        return items;
    }

    private void RefreshBookSpread()
    {
        if (currentMode == BookMode.Info)
        {
            RefreshInfoSpread();
            return;
        }

        if (leftHeaderText != null) leftHeaderText.text = "BUILD CATALOG";
        if (rightHeaderText != null) rightHeaderText.text = "REQUIRED MATERIALS";
        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(true);
            actionButton.interactable = filtered.Count > 0;
        }
        if (actionButtonLabel != null) actionButtonLabel.text = "BUILD STRUCTURE";

        if (filtered.Count == 0)
        {
            if (leftItemTitle != null) leftItemTitle.text = "NO BLUEPRINTS";
            if (leftItemDesc != null) leftItemDesc.text = "Explore the island to unlock field blueprints.";
            if (rightReqsText != null) rightReqsText.text = "";
            return;
        }

        BuildableData item = filtered[Mathf.Clamp(pageIndex, 0, filtered.Count - 1)];
        if (leftItemTitle != null) leftItemTitle.text = item.buildableName.ToUpperInvariant();
        if (leftItemDesc != null) leftItemDesc.text = item.description;

        if (leftItemIcon != null)
        {
            leftItemIcon.sprite = item.icon;
            leftItemIcon.enabled = item.icon != null;
        }

        if (rightReqsText != null)
        {
            string reqs = "";
            bool canCraft = true;
            if (item.requirements != null && item.requirements.Length > 0)
            {
                foreach (var r in item.requirements)
                {
                    if (r.item == null) continue;
                    int have = Inventory.Instance != null ? Inventory.Instance.GetItemCount(r.item) : 0;
                    if (have < r.amount) canCraft = false;
                    string hex = have >= r.amount ? "#1B5E20" : "#8E1B1B";
                    reqs += $"• {r.item.itemName}:  <color={hex}><b>{have}/{r.amount}</b></color>\n";
                }
            }
            else
            {
                reqs += "• Free placement";
            }
            reqs += canCraft ? "\n<color=#1B5E20><b>Ready to Build!</b></color>" : "\n<color=#6A4628>Gather listed materials.</color>";
            rightReqsText.text = reqs;
        }

        if (rightPageNumText != null) rightPageNumText.text = $"{pageIndex + 1} / {filtered.Count}";
        if (prevButton != null) prevButton.interactable = filtered.Count > 1;
        if (nextButton != null) nextButton.interactable = filtered.Count > 1;
    }

    private void RefreshInfoSpread()
    {
        var items = GetInspectableInfoItems();
        if (leftHeaderText != null) leftHeaderText.text = "HELD ITEM GUIDE";
        if (rightHeaderText != null) rightHeaderText.text = "WHAT YOU CAN MAKE WITH IT";

        if (items.Count == 0)
        {
            if (leftItemTitle != null) leftItemTitle.text = "HOLD AN ITEM";
            if (leftItemDesc != null) leftItemDesc.text = "Select Wood, Stone, Feather, or any resource in your hand to learn what you can craft & build!";
            if (rightReqsText != null) rightReqsText.text = "";
            if (actionButton != null) actionButton.gameObject.SetActive(false);
            return;
        }

        ItemData held = items[Mathf.Clamp(pageIndex, 0, items.Count - 1)];
        if (leftItemTitle != null) leftItemTitle.text = held.itemName.ToUpperInvariant();
        if (leftItemDesc != null) leftItemDesc.text = string.IsNullOrEmpty(held.description) ? "Survival material gathered from Ashbound Island." : held.description;
        if (leftItemIcon != null)
        {
            leftItemIcon.sprite = held.icon;
            leftItemIcon.enabled = held.icon != null;
        }

        // Collect all Craft Recipes (in Backpack!) + Build Structures using this held item!
        var lines = new List<string>();
        foreach (var r in allRecipes)
        {
            if (r == null || r.resultItem == null || r.recipeId == "recipe_crafting_table") continue;
            bool usesHeld = (r.resultItem == held);
            if (!usesHeld && r.ingredients != null)
            {
                foreach (var ing in r.ingredients) if (ing.item == held) { usesHeld = true; break; }
            }
            if (usesHeld)
            {
                string ings = string.Join(" + ", r.ingredients.Where(x => x.item != null).Select(x => $"{x.amount}x {x.item.itemName}"));
                lines.Add($"<b>[Backpack Craft] {r.recipeName}</b>\n  <color=#4E342E>{ings}</color>");
            }
        }
        foreach (var b in allBuildables)
        {
            if (b == null || b.requirements == null) continue;
            bool usesHeld = false;
            foreach (var rq in b.requirements) if (rq.item == held) { usesHeld = true; break; }
            if (usesHeld)
            {
                string rqs = string.Join(" + ", b.requirements.Where(x => x.item != null).Select(x => $"{x.amount}x {x.item.itemName}"));
                lines.Add($"<b>[Build Tab] {b.buildableName}</b>\n  <color=#1B5E20>{rqs}</color>");
            }
        }

        if (rightReqsText != null)
        {
            rightReqsText.text = lines.Count > 0
                ? string.Join("\n", lines.Take(6))
                : "No crafting or building blueprints require this item directly.\n\nUse Right-Click to eat/use it or hold it in your hand!";
        }

        if (actionButton != null)
        {
            actionButton.gameObject.SetActive(true);
            actionButton.interactable = true;
        }
        if (actionButtonLabel != null) actionButtonLabel.text = "OPEN BLUEPRINTS";
        if (rightPageNumText != null) rightPageNumText.text = $"{pageIndex + 1} / {items.Count}";
        if (prevButton != null) prevButton.interactable = items.Count > 1;
        if (nextButton != null) nextButton.interactable = items.Count > 1;
    }

    private void OnActionButtonClicked()
    {
        if (currentMode == BookMode.Info)
        {
            SetBookMode(BookMode.Build);
            return;
        }
        if (filtered.Count == 0) return;
        BuildableData item = filtered[Mathf.Clamp(pageIndex, 0, filtered.Count - 1)];
        CloseBook();
        if (BuildingPlacement.Instance != null)
        {
            BuildingPlacement.Instance.StartPlacement(item);
        }
    }

    private void EnsureBookRig(Transform camTransform)
    {
        if (bookRigRoot != null)
        {
            bookRigRoot.transform.SetParent(camTransform, false);
            return;
        }

        bookRigRoot = new GameObject("Diegetic_FieldBook_InHand");
        bookRigRoot.transform.SetParent(camTransform, false);

        GameObject bookHolder = new GameObject("BookPivot");
        bookHolder.transform.SetParent(bookRigRoot.transform, false);
        // Survival_GuideBook_3D pages face +Y with spine along Z -> -72 X tilts pages directly toward the player
        bookHolder.transform.localRotation = Quaternion.Euler(-72f, 0f, 0f);
        bookMeshTransform = bookHolder.transform;

        GameObject pref = AshboundAssetRegistry.GetPrefab("Survival_GuideBook_3D");
        if (pref != null)
        {
            GameObject mesh = Instantiate(pref, bookHolder.transform);
            mesh.name = "GuideBookMesh";
            mesh.transform.localScale = Vector3.one * 1.12f;
            foreach (Renderer mr in mesh.GetComponentsInChildren<Renderer>(true))
            {
                if (mr == null || mr.sharedMaterial == null) continue;
                Material mat = new Material(mr.sharedMaterial);
                mat.SetFloat("_Smoothness", 0.02f);
                if (mat.name.IndexOf("Parchment", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    mat.color = new Color(0.83f, 0.78f, 0.68f);
                mr.sharedMaterial = mat;
            }
            foreach (Collider c in mesh.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
        }

        // Arms supporting bottom spine corners
        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D");
        if (armPref != null)
        {
            SpawnHand(armPref, "LeftBookHand", new Vector3(-0.24f, -0.17f, -0.06f), Quaternion.Euler(-58f, 20f, -18f));
            SpawnHand(armPref, "RightBookHand", new Vector3(0.24f, -0.17f, -0.06f), Quaternion.Euler(-58f, -20f, 18f));
        }

        // Matte ambient light friendly typography (NO harsh point-light specular glare spot on pages!)
        Font font = Font.CreateDynamicFontFromOSFont("Georgia", 16) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Camera cam = camTransform.GetComponent<Camera>();

        // Left Page WorldSpace Canvas centered inside parchment wing (scale 0.00072 keeps crisp margins!)
        BuildLeftPageCanvas(bookHolder.transform, cam, font);
        // Right Page WorldSpace Canvas
        BuildRightPageCanvas(bookHolder.transform, cam, font);
    }

    private void BuildLeftPageCanvas(Transform bookParent, Camera cam, Font font)
    {
        Quaternion leftRot = Quaternion.Euler(0f, 0f, -12f) * Quaternion.Euler(90f, 0f, 0f);
        GameObject leftCv = CreatePageCanvas("LeftPage_Canvas", bookParent, cam,
            new Vector3(-0.156f, 0.032f, 0f), leftRot);

        // Soft matte parchment backdrop card inside margin so ink always reads razor-sharp regardless of outdoor sunlight
        AddPageCard(leftCv.transform, "PageFrame", Vector2.zero, new Vector2(246f, 332f), new Color(0.86f, 0.81f, 0.72f, 0.94f));
        AddPageCard(leftCv.transform, "PageBorderLine", Vector2.zero, new Vector2(236f, 322f), new Color(0.45f, 0.34f, 0.22f, 0.12f));

        leftHeaderText = CreateInkText(leftCv.transform, font, "BookTitle", new Vector2(0f, 144f), new Vector2(226f, 22f),
            13, FontStyle.Bold, new Color(0.24f, 0.14f, 0.08f), TextAnchor.MiddleCenter);
        leftHeaderText.text = "FIELD JOURNAL";
        AddPageCard(leftCv.transform, "HeaderRule", new Vector2(0f, 130f), new Vector2(204f, 1.5f), new Color(0.36f, 0.23f, 0.13f, 0.45f));

        // 2 Main Left Tabs: INFO & BUILD styled cleanly as calm leather bookmarks
        infoTabBtn = CreateInkButton(leftCv.transform, font, "MainTab_INFO", "ITEM GUIDE",
            new Vector2(-54f, 112f), new Vector2(102f, 22f),
            new Color(0.38f, 0.23f, 0.12f, 0.95f), () => SetBookMode(BookMode.Info));
        buildTabBtn = CreateInkButton(leftCv.transform, font, "MainTab_BUILD", "BLUEPRINTS",
            new Vector2(54f, 112f), new Vector2(102f, 22f),
            new Color(0.56f, 0.46f, 0.34f, 0.85f), () => SetBookMode(BookMode.Build));

        // Build Sub-Categories strip (shown cleanly only under BUILD tab)
        buildCategoriesRow = new GameObject("BuildCategoriesRow", typeof(RectTransform));
        buildCategoriesRow.transform.SetParent(leftCv.transform, false);
        buildCategoriesRow.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 86f);
        buildCategoriesRow.GetComponent<RectTransform>().sizeDelta = new Vector2(224f, 20f);

        categoryButtons.Clear();
        BuildableCategory[] cats =
        {
            BuildableCategory.Buildings, BuildableCategory.Utilities,
            BuildableCategory.Traps, BuildableCategory.Weapons, BuildableCategory.Decorations
        };
        string[] labels = { "BASE", "UTIL", "TRAP", "GEAR", "DEC" };
        for (int i = 0; i < cats.Length; i++)
        {
            BuildableCategory captured = cats[i];
            Button b = CreateInkButton(buildCategoriesRow.transform, font, $"Tab_{labels[i]}", labels[i],
                new Vector2(-88f + i * 44f, 0f), new Vector2(41f, 18f),
                new Color(0.32f, 0.22f, 0.14f, 0.88f), () => SwitchCategory(captured));
            categoryButtons.Add(b);
        }

        // Framed field-sketch vignette card for the item icon
        AddPageCard(leftCv.transform, "SketchBorder", new Vector2(0f, 16f), new Vector2(114f, 114f), new Color(0.38f, 0.27f, 0.17f, 0.28f));
        GameObject iconBg = new GameObject("SketchFrame", typeof(RectTransform), typeof(Image));
        iconBg.transform.SetParent(leftCv.transform, false);
        iconBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 16f);
        iconBg.GetComponent<RectTransform>().sizeDelta = new Vector2(108f, 108f);
        iconBg.GetComponent<Image>().color = new Color(0.92f, 0.88f, 0.80f, 0.96f);

        GameObject icGo = new GameObject("SketchIcon", typeof(RectTransform), typeof(Image));
        icGo.transform.SetParent(iconBg.transform, false);
        icGo.GetComponent<RectTransform>().sizeDelta = new Vector2(92f, 92f);
        leftItemIcon = icGo.GetComponent<Image>();
        leftItemIcon.preserveAspect = true;

        leftItemTitle = CreateInkText(leftCv.transform, font, "BlueprintTitle", new Vector2(0f, -56f), new Vector2(224f, 26f),
            15, FontStyle.Bold, new Color(0.20f, 0.12f, 0.06f), TextAnchor.MiddleCenter);
        AddPageCard(leftCv.transform, "TitleUnderline", new Vector2(0f, -71f), new Vector2(140f, 1.2f), new Color(0.38f, 0.25f, 0.15f, 0.40f));

        leftItemDesc = CreateInkText(leftCv.transform, font, "BlueprintDesc", new Vector2(0f, -108f), new Vector2(216f, 62f),
            11, FontStyle.Italic, new Color(0.28f, 0.20f, 0.14f), TextAnchor.UpperCenter);

        CreateInkButton(leftCv.transform, font, "CloseBookBtn", "Close Journal [B]",
            new Vector2(0f, -148f), new Vector2(144f, 22f), new Color(0.32f, 0.18f, 0.14f, 0.92f), CloseBook);
    }

    private void BuildRightPageCanvas(Transform bookParent, Camera cam, Font font)
    {
        Quaternion rightRot = Quaternion.Euler(0f, 0f, 12f) * Quaternion.Euler(90f, 0f, 0f);
        GameObject rightCv = CreatePageCanvas("RightPage_Canvas", bookParent, cam,
            new Vector3(0.156f, 0.032f, 0f), rightRot);

        AddPageCard(rightCv.transform, "PageFrameR", Vector2.zero, new Vector2(246f, 332f), new Color(0.86f, 0.81f, 0.72f, 0.94f));
        AddPageCard(rightCv.transform, "PageBorderLineR", Vector2.zero, new Vector2(236f, 322f), new Color(0.45f, 0.34f, 0.22f, 0.12f));

        rightHeaderText = CreateInkText(rightCv.transform, font, "RightHdr", new Vector2(0f, 144f), new Vector2(226f, 22f),
            13, FontStyle.Bold, new Color(0.24f, 0.14f, 0.08f), TextAnchor.MiddleCenter);
        rightHeaderText.text = "NOTES & RECIPES";
        AddPageCard(rightCv.transform, "HeaderRuleR", new Vector2(0f, 130f), new Vector2(204f, 1.5f), new Color(0.36f, 0.23f, 0.13f, 0.45f));

        rightReqsText = CreateInkText(rightCv.transform, font, "ReqsTxt", new Vector2(0f, 22f), new Vector2(218f, 198f),
            12, FontStyle.Normal, new Color(0.18f, 0.12f, 0.07f), TextAnchor.UpperLeft);
        rightReqsText.lineSpacing = 1.16f;

        actionButton = CreateInkButton(rightCv.transform, font, "ActionPrimaryBtn", "OPEN BLUEPRINTS",
            new Vector2(0f, -104f), new Vector2(194f, 30f), new Color(0.26f, 0.38f, 0.28f, 0.95f), OnActionButtonClicked);
        actionButtonLabel = actionButton.GetComponentInChildren<Text>();

        prevButton = CreateInkButton(rightCv.transform, font, "PrevPageBtn", "<  Prev",
            new Vector2(-74f, -146f), new Vector2(68f, 24f), new Color(0.34f, 0.23f, 0.15f, 0.92f), () => StepPage(-1));
        rightPageNumText = CreateInkText(rightCv.transform, font, "PageNum", new Vector2(0f, -146f), new Vector2(72f, 24f),
            11, FontStyle.Bold, new Color(0.26f, 0.17f, 0.10f), TextAnchor.MiddleCenter);
        nextButton = CreateInkButton(rightCv.transform, font, "NextPageBtn", "Next  >",
            new Vector2(74f, -146f), new Vector2(68f, 24f), new Color(0.34f, 0.23f, 0.15f, 0.92f), () => StepPage(1));
    }

    private static void AddPageCard(Transform parent, string name, Vector2 pos, Vector2 size, Color col)
    {
        GameObject g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image im = g.GetComponent<Image>();
        im.color = col;
        im.raycastTarget = false;
    }

    private GameObject CreatePageCanvas(string name, Transform parent, Camera cam, Vector3 localPos, Quaternion localRot)
    {
        GameObject cvGo = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cvGo.transform.SetParent(parent, false);
        cvGo.transform.localPosition = localPos;
        cvGo.transform.localRotation = localRot;
        cvGo.transform.localScale = Vector3.one * 0.00084f;

        Canvas cv = cvGo.GetComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        cv.worldCamera = cam;
        cv.sortingOrder = 6;

        cvGo.GetComponent<RectTransform>().sizeDelta = new Vector2(265f, 355f);
        return cvGo;
    }

    private void SpawnHand(GameObject armPref, string name, Vector3 pos, Quaternion rot)
    {
        GameObject h = Instantiate(armPref, bookRigRoot.transform);
        h.name = name;
        h.transform.localPosition = pos;
        h.transform.localRotation = rot;
        h.transform.localScale = Vector3.one * 0.80f;
    }

    private static Text CreateInkText(Transform parent, Font font, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color col, TextAnchor align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = col;
        t.alignment = align;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    private static Button CreateInkButton(Transform parent, Font font, string name, string label, Vector2 pos, Vector2 size, Color fill, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = fill;
        Button b = go.GetComponent<Button>();
        b.onClick.AddListener(onClick);
        Text t = CreateInkText(go.transform, font, "Lbl", Vector2.zero, size - new Vector2(4f, 2f), 11, FontStyle.Bold, new Color(0.95f, 0.90f, 0.78f), TextAnchor.MiddleCenter);
        t.text = label;
        return b;
    }
}
