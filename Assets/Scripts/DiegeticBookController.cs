using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Physical 3D In-Hand Field Book opened by [B]:
/// - Left & Right pages display 2 items per spread cleanly (left item + right item).
/// - Bottom-left outer edge features stacked vertical tabs: BUILD (top) and i INFO (bottom).
/// - Right outer margin holds vertical square category tabs that dynamically match BUILD vs INFO.
/// - Left page has [< Prev] at bottom (hidden on Page 1); Right page has [Next >] at bottom (hidden on Last Page).
/// - Each Build entry has its own direct BUILD button directly below it; compact [X] sits cleanly on top-right corner.
/// </summary>
public class DiegeticBookController : MonoBehaviour
{
    public static DiegeticBookController Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isOpen;

    private enum BookMode { Build, Info }
    private enum InfoCategory { All, Tools, Resources, Crafting, Food }

    private struct PageSlotUI
    {
        public GameObject root;
        public Text header;
        public Image icon;
        public GameObject sketchBg;
        public Text title;
        public Text desc;
        public Text details;
        public Button buildBtn;
        public Text buildBtnLabel;
    }

    private bool isOpen = false;
    private GameObject bookRigRoot;
    private Transform bookMeshTransform;
    private Transform turningPageLeaf;

    private BookMode currentMode = BookMode.Build;
    private BuildableCategory currentBuildCat = BuildableCategory.Buildings;
    private InfoCategory currentInfoCat = InfoCategory.All;

    private readonly List<BuildableData> allBuildables = new List<BuildableData>();
    private readonly List<CraftingRecipe> allRecipes = new List<CraftingRecipe>();
    private readonly List<ItemData> allItems = new List<ItemData>();

    private List<BuildableData> filteredBuildables = new List<BuildableData>();
    private List<ItemData> filteredInfoItems = new List<ItemData>();
    private int spreadIndex = 0;

    private float pullProgress = 0f;
    private float flipAnimTimer = 0f;
    private int flipDir = 1;

    // Stacked Bottom-Left Tabs (Build above Info)
    private Button buildTabBtn;
    private Button infoTabBtn;

    // Vertical Square Category Boxes along Right Outer Margin
    private readonly List<Button> buildMarginBtns = new List<Button>();
    private readonly List<Button> infoMarginBtns = new List<Button>();
    private GameObject buildMarginCol;
    private GameObject infoMarginCol;

    // Dual-Page Spreads + Left [< Prev] / Right [Next >]
    private PageSlotUI leftSlot;
    private PageSlotUI rightSlot;
    private Text pageNumLeft;
    private Text pageNumRight;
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
        if (WorldMapUI.Instance != null && WorldMapUI.Instance.IsOpen) WorldMapUI.Instance.CloseMap();

        LoadData();
        AshboundDiscoveryManager.SeedFromInventory(Inventory.Instance);
        AshboundDiscoveryManager.ClearUnreadBadge();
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

        if (flipAnimTimer > 0f)
        {
            flipAnimTimer = Mathf.Max(0f, flipAnimTimer - Time.unscaledDeltaTime * 3.8f);
            if (bookMeshTransform != null)
            {
                bookMeshTransform.localRotation = Quaternion.Euler(-72f, 0f, 0f);
            }
            if (turningPageLeaf != null)
            {
                if (flipAnimTimer > 0f)
                {
                    if (!turningPageLeaf.gameObject.activeSelf) turningPageLeaf.gameObject.SetActive(true);
                    float prog = 1f - flipAnimTimer;
                    float arc = flipDir >= 0 ? Mathf.Lerp(-8f, -172f, Mathf.SmoothStep(0f, 1f, prog)) : Mathf.Lerp(-172f, -8f, Mathf.SmoothStep(0f, 1f, prog));
                    turningPageLeaf.localRotation = Quaternion.Euler(0f, 0f, -arc);
                }
                else
                {
                    turningPageLeaf.gameObject.SetActive(false);
                }
            }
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
        AshboundV160ContentBootstrap.EnsureInitialized();
        BuildableData[] loaded = Resources.LoadAll<BuildableData>("Buildables");
        if (loaded != null) allBuildables.AddRange(loaded.Where(b => b != null));
        foreach (var ex in AshboundV150ContentBootstrap.ExtraBuildables)
        {
            if (ex != null && !allBuildables.Any(b => b.buildableId == ex.buildableId))
                allBuildables.Add(ex);
        }
        foreach (var ex in AshboundV160ContentBootstrap.ExtraBuildables)
        {
            if (ex != null && !allBuildables.Any(b => b.buildableId == ex.buildableId))
                allBuildables.Add(ex);
        }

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

        allItems.Clear();
        var seen = new HashSet<string>();
        foreach (var it in Resources.LoadAll<ItemData>(""))
        {
            if (it == null || string.IsNullOrEmpty(it.itemId) || !seen.Add(it.itemId)) continue;
            allItems.Add(it);
        }
        foreach (var it in AshboundAssetRegistry.GetAllItems())
        {
            if (it == null || string.IsNullOrEmpty(it.itemId) || !seen.Add(it.itemId)) continue;
            allItems.Add(it);
        }
    }

    private void SetBookMode(BookMode mode)
    {
        currentMode = mode;
        spreadIndex = 0;

        if (buildTabBtn != null)
            buildTabBtn.GetComponent<Image>().color = mode == BookMode.Build
                ? new Color(0.58f, 0.30f, 0.08f, 0.98f)
                : new Color(0.24f, 0.17f, 0.11f, 0.85f);
        if (infoTabBtn != null)
            infoTabBtn.GetComponent<Image>().color = mode == BookMode.Info
                ? new Color(0.18f, 0.40f, 0.56f, 0.98f)
                : new Color(0.24f, 0.17f, 0.11f, 0.85f);

        if (buildMarginCol != null) buildMarginCol.SetActive(mode == BookMode.Build);
        if (infoMarginCol != null) infoMarginCol.SetActive(mode == BookMode.Info);

        if (mode == BookMode.Build) SwitchBuildCategory(currentBuildCat);
        else SwitchInfoCategory(currentInfoCat);
    }

    private void SwitchBuildCategory(BuildableCategory cat)
    {
        currentBuildCat = cat;
        spreadIndex = 0;
        filteredBuildables = allBuildables.Where(b => b.category == cat && AshboundDiscoveryManager.IsBuildableUnlocked(b)).ToList();
        if (filteredBuildables.Count == 0)
            filteredBuildables = allBuildables.Where(b => b.category == cat).Take(1).ToList();

        BuildableCategory[] order =
        {
            BuildableCategory.Buildings, BuildableCategory.Utilities,
            BuildableCategory.Traps, BuildableCategory.Weapons, BuildableCategory.Decorations
        };
        for (int i = 0; i < buildMarginBtns.Count && i < order.Length; i++)
        {
            Image im = buildMarginBtns[i].GetComponent<Image>();
            if (im != null)
                im.color = order[i] == currentBuildCat
                    ? new Color(0.60f, 0.31f, 0.09f, 0.98f)
                    : new Color(0.26f, 0.18f, 0.12f, 0.84f);
        }
        RefreshBookSpread();
    }

    private void SwitchInfoCategory(InfoCategory cat)
    {
        currentInfoCat = cat;
        spreadIndex = 0;
        filteredInfoItems = allItems.Where(it => MatchesInfoCategory(it, cat) && AshboundDiscoveryManager.IsInfoItemUnlocked(it, allRecipes)).ToList();
        if (filteredInfoItems.Count == 0)
            filteredInfoItems = allItems.Where(it => MatchesInfoCategory(it, cat)).Take(1).ToList();

        for (int i = 0; i < infoMarginBtns.Count; i++)
        {
            Image im = infoMarginBtns[i].GetComponent<Image>();
            if (im != null)
                im.color = i == (int)currentInfoCat
                    ? new Color(0.18f, 0.42f, 0.58f, 0.98f)
                    : new Color(0.26f, 0.18f, 0.12f, 0.84f);
        }
        RefreshBookSpread();
    }

    private static bool MatchesInfoCategory(ItemData it, InfoCategory cat)
    {
        if (it == null) return false;
        switch (cat)
        {
            case InfoCategory.Tools:
                return it.category == ItemCategory.Tool || it.category == ItemCategory.Weapon || it.category == ItemCategory.Armor;
            case InfoCategory.Resources:
                return it.category == ItemCategory.Resource || it.category == ItemCategory.Material;
            case InfoCategory.Crafting:
                return it.category == ItemCategory.Building || it.category == ItemCategory.Fuel || it.category == ItemCategory.Special;
            case InfoCategory.Food:
                return it.category == ItemCategory.Consumable || it.isConsumable;
            default:
                return true;
        }
    }

    private int GetTotalSpreads()
    {
        int count = currentMode == BookMode.Build ? filteredBuildables.Count : filteredInfoItems.Count;
        return Mathf.Max(1, Mathf.CeilToInt(count / 2f));
    }

    private void StepPage(int delta)
    {
        int totalSpreads = GetTotalSpreads();
        int next = Mathf.Clamp(spreadIndex + delta, 0, totalSpreads - 1);
        if (next == spreadIndex) return; // Strict stop at page 1 or last page!

        spreadIndex = next;
        flipDir = delta >= 0 ? 1 : -1;
        flipAnimTimer = 1f;
        if (Application.isPlaying) AshboundAudioManager.PlayBookSound(BookAudioKind.Flip);
        RefreshBookSpread();
    }

    private void RefreshBookSpread()
    {
        int totalSpreads = GetTotalSpreads();
        spreadIndex = Mathf.Clamp(spreadIndex, 0, totalSpreads - 1);

        int leftIdx = spreadIndex * 2;
        int rightIdx = leftIdx + 1;

        if (currentMode == BookMode.Build)
        {
            PopulateBuildSlot(leftSlot, leftIdx < filteredBuildables.Count ? filteredBuildables[leftIdx] : null, leftIdx);
            PopulateBuildSlot(rightSlot, rightIdx < filteredBuildables.Count ? filteredBuildables[rightIdx] : null, rightIdx);
        }
        else
        {
            PopulateInfoSlot(leftSlot, leftIdx < filteredInfoItems.Count ? filteredInfoItems[leftIdx] : null);
            PopulateInfoSlot(rightSlot, rightIdx < filteredInfoItems.Count ? filteredInfoItems[rightIdx] : null);
        }

        // Strict Page Boundaries: hide [< Prev] on first page and hide [Next >] on last page
        if (prevButton != null) prevButton.gameObject.SetActive(spreadIndex > 0);
        if (nextButton != null) nextButton.gameObject.SetActive(spreadIndex < totalSpreads - 1);

        if (pageNumLeft != null) pageNumLeft.text = $"Page {spreadIndex * 2 + 1}";
        if (pageNumRight != null) pageNumRight.text = $"{spreadIndex + 1} / {totalSpreads}";
    }

    private void PopulateBuildSlot(PageSlotUI slot, BuildableData item, int filteredIdx)
    {
        if (slot.root == null) return;
        if (item == null)
        {
            if (slot.header != null) slot.header.text = "BLUEPRINTS";
            if (slot.sketchBg != null) slot.sketchBg.SetActive(false);
            if (slot.title != null) slot.title.text = "";
            if (slot.desc != null) slot.desc.text = "";
            if (slot.details != null) slot.details.text = "";
            if (slot.buildBtn != null) slot.buildBtn.gameObject.SetActive(false);
            return;
        }

        if (slot.header != null) slot.header.text = $"BUILD • {currentBuildCat.ToString().ToUpperInvariant()}";
        if (slot.sketchBg != null) slot.sketchBg.SetActive(true);
        if (slot.icon != null)
        {
            slot.icon.sprite = item.icon;
            slot.icon.enabled = item.icon != null;
        }
        if (slot.title != null) slot.title.text = item.buildableName.ToUpperInvariant();
        if (slot.desc != null) slot.desc.text = item.description;

        if (slot.details != null)
        {
            string reqs = "";
            bool canBuild = true;
            if (item.requirements != null && item.requirements.Length > 0)
            {
                foreach (var r in item.requirements)
                {
                    if (r.item == null) continue;
                    int have = Inventory.Instance != null ? Inventory.Instance.GetItemCount(r.item) : 0;
                    if (have < r.amount) canBuild = false;
                    string hex = have >= r.amount ? "#1B5E20" : "#8E1B1B";
                    reqs += $"• {r.item.itemName}: <color={hex}><b>{have}/{r.amount}</b></color>\n";
                }
            }
            else
            {
                reqs = "• Free Placement";
            }
            reqs += canBuild ? "<color=#1B5E20><b>Ready to Build</b></color>" : "<color=#6A4628>Missing Materials</color>";
            slot.details.text = reqs;
        }

        if (slot.buildBtn != null)
        {
            slot.buildBtn.gameObject.SetActive(true);
            slot.buildBtn.interactable = true;
            slot.buildBtn.onClick.RemoveAllListeners();
            BuildableData captured = item;
            slot.buildBtn.onClick.AddListener(() =>
            {
                CloseBook();
                BuildingPlacement.Instance?.StartPlacement(captured);
            });
            if (slot.buildBtnLabel != null) slot.buildBtnLabel.text = "BUILD";
        }
    }

    private void PopulateInfoSlot(PageSlotUI slot, ItemData item)
    {
        if (slot.root == null) return;
        if (slot.buildBtn != null) slot.buildBtn.gameObject.SetActive(false);

        if (item == null)
        {
            if (slot.header != null) slot.header.text = "INFORMATION";
            if (slot.sketchBg != null) slot.sketchBg.SetActive(false);
            if (slot.title != null) slot.title.text = "";
            if (slot.desc != null) slot.desc.text = "";
            if (slot.details != null) slot.details.text = "";
            return;
        }

        if (slot.header != null) slot.header.text = $"INFO • {item.category.ToString().ToUpperInvariant()}";
        if (slot.sketchBg != null) slot.sketchBg.SetActive(true);
        if (slot.icon != null)
        {
            slot.icon.sprite = item.icon;
            slot.icon.enabled = item.icon != null;
        }
        if (slot.title != null) slot.title.text = item.itemName.ToUpperInvariant();
        if (slot.desc != null)
            slot.desc.text = string.IsNullOrEmpty(item.description) ? "Survival resource from Ashbound Archipelago." : item.description;

        var lines = new List<string>();
        foreach (var r in allRecipes)
        {
            if (r == null || r.resultItem == null) continue;
            if (r.resultItem == item)
            {
                string ings = string.Join(" + ", r.ingredients.Where(x => x.item != null).Select(x => $"{x.amount}x {x.item.itemName}"));
                lines.Add($"<b>How to Craft:</b>\n<color=#4E342E>{ings}</color>");
                break;
            }
        }
        int usedInCount = 0;
        foreach (var r in allRecipes)
        {
            if (r == null || r.ingredients == null || usedInCount >= 3) continue;
            if (r.ingredients.Any(x => x.item == item))
            {
                lines.Add($"• Makes: <b>{r.recipeName}</b>");
                usedInCount++;
            }
        }
        string keyTip = AshboundDiscoveryManager.GetDiscoveryTip((item.itemId ?? "").ToLowerInvariant(), item.itemName);
        if (!string.IsNullOrEmpty(keyTip) && (item.itemId == "fiber" || item.itemId == "wood" || item.itemId == "half_log" || item.itemId == "rope" || item.itemId == "hay"))
        {
            lines.Add($"<color=#7B3F00><b>Tip:</b> {keyTip}</color>");
        }
        if (lines.Count == 0)
        {
            if (item.isConsumable)
                lines.Add($"Restores: Hunger +{item.hungerRestored:F0}, Thirst +{item.thirstRestored:F0}, HP +{item.healthRestored:F0}");
            else
                lines.Add("Found by exploring & harvesting on islands or inside caves.");
        }

        if (slot.details != null) slot.details.text = string.Join("\n", lines);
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

        // Physical player forearms/hands resting cleanly outside lower-back leather book covers (never clipping through parchment!)
        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D");
        if (armPref != null)
        {
            SpawnHand(armPref, "LeftBookHand", new Vector3(-0.305f, -0.295f, -0.190f), Quaternion.Euler(-122f, 20f, -12f));
            SpawnHand(armPref, "RightBookHand", new Vector3(0.305f, -0.295f, -0.190f), Quaternion.Euler(-122f, -20f, 12f));
        }

        // Clean animated turning parchment sheet hinged along center spine
        GameObject leafPivot = new GameObject("TurningPageSpine");
        leafPivot.transform.SetParent(bookHolder.transform, false);
        leafPivot.transform.localPosition = new Vector3(0f, 0.036f, 0f);
        turningPageLeaf = leafPivot.transform;
        GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sheet.name = "TurningSheet";
        sheet.transform.SetParent(leafPivot.transform, false);
        sheet.transform.localPosition = new Vector3(0.115f, 0f, 0f);
        sheet.transform.localScale = new Vector3(0.22f, 0.004f, 0.27f);
        Collider sc = sheet.GetComponent<Collider>();
        if (sc != null) { if (Application.isPlaying) Destroy(sc); else DestroyImmediate(sc); }
        Renderer sr = sheet.GetComponent<Renderer>();
        if (sr != null)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material pm = new Material(urp) { color = new Color(0.86f, 0.81f, 0.72f) };
            pm.SetFloat("_Smoothness", 0.03f);
            sr.sharedMaterial = pm;
        }
        leafPivot.SetActive(false);

        Font font = Font.CreateDynamicFontFromOSFont("Georgia", 16) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Camera cam = camTransform.GetComponent<Camera>();

        BuildLeftPageCanvas(bookHolder.transform, cam, font);
        BuildRightPageCanvas(bookHolder.transform, cam, font);
    }

    private void BuildLeftPageCanvas(Transform bookParent, Camera cam, Font font)
    {
        Quaternion leftRot = Quaternion.Euler(0f, 0f, -12f) * Quaternion.Euler(90f, 0f, 0f);
        GameObject leftCv = CreatePageCanvas("LeftPage_Canvas", bookParent, cam,
            new Vector3(-0.156f, 0.032f, 0f), leftRot, new Vector2(305f, 355f));

        // Parchment frame shifted slightly right so left outer edge leaves room for vertical BUILD / INFO tabs
        AddPageCard(leftCv.transform, "PageFrame", new Vector2(18f, 0f), new Vector2(240f, 332f), new Color(0.86f, 0.81f, 0.72f, 0.94f));
        AddPageCard(leftCv.transform, "PageBorderLine", new Vector2(18f, 0f), new Vector2(230f, 322f), new Color(0.45f, 0.34f, 0.22f, 0.12f));

        // Vertical Stacked Mode Tabs at Bottom-Left Outer Edge (BUILD over INFO)
        buildTabBtn = CreateInkButton(leftCv.transform, font, "SideTab_Build", "BUILD",
            new Vector2(-124f, -104f), new Vector2(44f, 44f),
            new Color(0.58f, 0.30f, 0.08f, 0.98f), () => SetBookMode(BookMode.Build), fontSize: 10);
        infoTabBtn = CreateInkButton(leftCv.transform, font, "SideTab_Info", "i\nINFO",
            new Vector2(-124f, -150f), new Vector2(44f, 44f),
            new Color(0.24f, 0.17f, 0.11f, 0.85f), () => SetBookMode(BookMode.Info), fontSize: 10);

        leftSlot = BuildPageSlotContent(leftCv.transform, font, centerX: 18f);

        // [< Prev] strictly on the bottom of LEFT page
        prevButton = CreateInkButton(leftCv.transform, font, "PrevPageBtn", "<  Prev",
            new Vector2(-46f, -148f), new Vector2(72f, 22f), new Color(0.34f, 0.23f, 0.15f, 0.92f), () => StepPage(-1), fontSize: 10);
        pageNumLeft = CreateInkText(leftCv.transform, font, "PageNumL", new Vector2(46f, -148f), new Vector2(78f, 22f),
            10, FontStyle.Bold, new Color(0.30f, 0.20f, 0.12f), TextAnchor.MiddleRight);
    }

    private void BuildRightPageCanvas(Transform bookParent, Camera cam, Font font)
    {
        Quaternion rightRot = Quaternion.Euler(0f, 0f, 12f) * Quaternion.Euler(90f, 0f, 0f);
        GameObject rightCv = CreatePageCanvas("RightPage_Canvas", bookParent, cam,
            new Vector3(0.156f, 0.032f, 0f), rightRot, new Vector2(305f, 355f));

        // Parchment frame shifted slightly left so right outer margin holds square category boxes!
        AddPageCard(rightCv.transform, "PageFrameR", new Vector2(-18f, 0f), new Vector2(240f, 332f), new Color(0.86f, 0.81f, 0.72f, 0.94f));
        AddPageCard(rightCv.transform, "PageBorderLineR", new Vector2(-18f, 0f), new Vector2(230f, 322f), new Color(0.45f, 0.34f, 0.22f, 0.12f));

        // Discreet outer top-right X button (replaces "Close Journal [B]" button inside pages!)
        CreateInkButton(rightCv.transform, font, "OuterCloseX", "X",
            new Vector2(124f, 152f), new Vector2(26f, 26f), new Color(0.45f, 0.18f, 0.16f, 0.95f), CloseBook, fontSize: 11);

        // Right Outer Margin Square Category Tabs: BUILD mode categories
        buildMarginCol = new GameObject("BuildMarginCategories", typeof(RectTransform));
        buildMarginCol.transform.SetParent(rightCv.transform, false);
        buildMarginBtns.Clear();
        BuildableCategory[] bCats = {
            BuildableCategory.Buildings, BuildableCategory.Utilities,
            BuildableCategory.Traps, BuildableCategory.Weapons, BuildableCategory.Decorations
        };
        string[] bLabels = { "BASE", "UTIL", "TRAP", "GEAR", "DEC" };
        for (int i = 0; i < bCats.Length; i++)
        {
            BuildableCategory captured = bCats[i];
            Button b = CreateInkButton(buildMarginCol.transform, font, $"MarginB_{bLabels[i]}", bLabels[i],
                new Vector2(124f, 84f - i * 44f), new Vector2(40f, 38f),
                new Color(0.26f, 0.18f, 0.12f, 0.84f), () => SwitchBuildCategory(captured), fontSize: 9);
            buildMarginBtns.Add(b);
        }

        // Right Outer Margin Square Category Tabs: INFO mode categories
        infoMarginCol = new GameObject("InfoMarginCategories", typeof(RectTransform));
        infoMarginCol.transform.SetParent(rightCv.transform, false);
        infoMarginBtns.Clear();
        string[] iLabels = { "ALL", "TOOL", "RES", "CRAFT", "FOOD" };
        for (int i = 0; i < iLabels.Length; i++)
        {
            InfoCategory captured = (InfoCategory)i;
            Button b = CreateInkButton(infoMarginCol.transform, font, $"MarginI_{iLabels[i]}", iLabels[i],
                new Vector2(124f, 84f - i * 44f), new Vector2(40f, 38f),
                new Color(0.26f, 0.18f, 0.12f, 0.84f), () => SwitchInfoCategory(captured), fontSize: 9);
            infoMarginBtns.Add(b);
        }
        infoMarginCol.SetActive(false);

        rightSlot = BuildPageSlotContent(rightCv.transform, font, centerX: -18f);

        // [Next >] strictly on the bottom of RIGHT page
        pageNumRight = CreateInkText(rightCv.transform, font, "PageNumR", new Vector2(-46f, -148f), new Vector2(78f, 22f),
            10, FontStyle.Bold, new Color(0.30f, 0.20f, 0.12f), TextAnchor.MiddleLeft);
        nextButton = CreateInkButton(rightCv.transform, font, "NextPageBtn", "Next  >",
            new Vector2(46f, -148f), new Vector2(72f, 22f), new Color(0.34f, 0.23f, 0.15f, 0.92f), () => StepPage(1), fontSize: 10);
    }

    private static PageSlotUI BuildPageSlotContent(Transform parent, Font font, float centerX)
    {
        var slot = new PageSlotUI();
        slot.root = parent.gameObject;

        slot.header = CreateInkText(parent, font, "SlotHdr", new Vector2(centerX, 142f), new Vector2(216f, 20f),
            11, FontStyle.Bold, new Color(0.28f, 0.16f, 0.09f), TextAnchor.MiddleCenter);
        AddPageCard(parent, "HdrRule", new Vector2(centerX, 129f), new Vector2(196f, 1.4f), new Color(0.36f, 0.23f, 0.13f, 0.42f));

        GameObject skBg = new GameObject("SketchFrame", typeof(RectTransform), typeof(Image));
        skBg.transform.SetParent(parent, false);
        skBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(centerX, 72f);
        skBg.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);
        skBg.GetComponent<Image>().color = new Color(0.92f, 0.88f, 0.80f, 0.96f);
        slot.sketchBg = skBg;

        GameObject icGo = new GameObject("SketchIcon", typeof(RectTransform), typeof(Image));
        icGo.transform.SetParent(skBg.transform, false);
        icGo.GetComponent<RectTransform>().sizeDelta = new Vector2(74f, 74f);
        slot.icon = icGo.GetComponent<Image>();
        slot.icon.preserveAspect = true;

        slot.title = CreateInkText(parent, font, "SlotTitle", new Vector2(centerX, 12f), new Vector2(214f, 24f),
            13, FontStyle.Bold, new Color(0.20f, 0.12f, 0.06f), TextAnchor.MiddleCenter);
        slot.desc = CreateInkText(parent, font, "SlotDesc", new Vector2(centerX, -18f), new Vector2(210f, 36f),
            10, FontStyle.Italic, new Color(0.30f, 0.21f, 0.14f), TextAnchor.UpperCenter);
        slot.details = CreateInkText(parent, font, "SlotDetails", new Vector2(centerX, -70f), new Vector2(208f, 68f),
            10, FontStyle.Normal, new Color(0.18f, 0.12f, 0.07f), TextAnchor.UpperLeft);

        slot.buildBtn = CreateInkButton(parent, font, "SlotBuildBtn", "BUILD",
            new Vector2(centerX, -118f), new Vector2(144f, 26f), new Color(0.24f, 0.42f, 0.26f, 0.96f), null, fontSize: 11);
        slot.buildBtnLabel = slot.buildBtn.GetComponentInChildren<Text>(true);
        return slot;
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

    private GameObject CreatePageCanvas(string name, Transform parent, Camera cam, Vector3 localPos, Quaternion localRot, Vector2 size)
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

        cvGo.GetComponent<RectTransform>().sizeDelta = size;
        return cvGo;
    }

    private void SpawnHand(GameObject armPref, string name, Vector3 pos, Quaternion rot)
    {
        GameObject h = Instantiate(armPref, bookRigRoot.transform);
        h.name = name;
        h.transform.localPosition = pos;
        h.transform.localRotation = rot;
        h.transform.localScale = Vector3.one * 0.58f;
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

    private static Button CreateInkButton(Transform parent, Font font, string name, string label, Vector2 pos, Vector2 size, Color fill, UnityEngine.Events.UnityAction onClick, int fontSize = 11)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = fill;
        Button b = go.GetComponent<Button>();
        if (onClick != null) b.onClick.AddListener(onClick);
        Text t = CreateInkText(go.transform, font, "Lbl", Vector2.zero, size - new Vector2(4f, 2f), fontSize, FontStyle.Bold, new Color(0.95f, 0.90f, 0.78f), TextAnchor.MiddleCenter);
        t.text = label;
        return b;
    }
}
