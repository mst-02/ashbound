using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Guide Book UI Controller — visibility is managed by UIManager via SetActive.
/// This script only handles content: categories, pages, and the Build button.
/// </summary>
public class GuideBookUI : MonoBehaviour
{
    public static GuideBookUI Instance { get; private set; }

    [Header("Category Buttons")]
    public Button btnTraps;
    public Button btnBuildings;
    public Button btnWeapons;
    public Button btnDecorations;
    public Button btnUtilities;

    [Header("Page Content")]
    public Text titleText;
    public Text descriptionText;
    public Text requirementsText;
    public Image itemIcon;
    public Text pageNumberText;

    [Header("Navigation")]
    public Button btnPrevPage;
    public Button btnNextPage;
    public Button btnBuild;
    public Button btnClose;

    [Header("Category Tab Highlight Colors")]
    public Color activeTabColor = new Color(0.96f, 0.65f, 0.14f, 1f);
    public Color inactiveTabColor = new Color(0.14f, 0.18f, 0.25f, 0.92f);

    [Header("All Buildable Data")]
    public List<BuildableData> allBuildables = new List<BuildableData>();

    // State
    private BuildableCategory currentCategory = BuildableCategory.Traps;
    private List<BuildableData> filteredItems = new List<BuildableData>();
    private int currentPageIndex = 0;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void OnEnable()
    {
        // Always load freshest buildables from Resources to guarantee latest prefabs
        allBuildables.Clear();
        AshboundV150ContentBootstrap.EnsureInitialized();
        BuildableData[] loaded = Resources.LoadAll<BuildableData>("Buildables");
        if (loaded != null && loaded.Length > 0)
        {
            allBuildables.AddRange(loaded);
        }
        foreach (var ex in AshboundV150ContentBootstrap.ExtraBuildables)
        {
            if (ex != null && !allBuildables.Any(b => b.buildableId == ex.buildableId))
                allBuildables.Add(ex);
        }

        // Wire buttons once
        WireButtons();
        SwitchCategory(currentCategory);
        AshboundUITheme.PlayPanelOpenPop(this, transform);
    }

    void OnDisable()
    {
        // Nothing needed — UIManager handles timeScale/cursor
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private bool buttonsWired = false;
    private void WireButtons()
    {
        if (buttonsWired) return;
        buttonsWired = true;

        if (btnTraps != null) btnTraps.onClick.AddListener(() => SwitchCategory(BuildableCategory.Traps));
        if (btnBuildings != null) btnBuildings.onClick.AddListener(() => SwitchCategory(BuildableCategory.Buildings));
        if (btnWeapons != null) btnWeapons.onClick.AddListener(() => SwitchCategory(BuildableCategory.Weapons));
        if (btnDecorations != null) btnDecorations.onClick.AddListener(() => SwitchCategory(BuildableCategory.Decorations));
        if (btnUtilities != null) btnUtilities.onClick.AddListener(() => SwitchCategory(BuildableCategory.Utilities));

        if (btnPrevPage != null) btnPrevPage.onClick.AddListener(PrevPage);
        if (btnNextPage != null) btnNextPage.onClick.AddListener(NextPage);
        if (btnBuild != null) btnBuild.onClick.AddListener(OnBuildPressed);
        if (btnClose != null) btnClose.onClick.AddListener(() =>
        {
            if (UIManager.Instance != null) UIManager.Instance.CloseSurvivalBookUI();
        });
    }

    public void SwitchCategory(BuildableCategory category)
    {
        currentCategory = category;
        currentPageIndex = 0;
        filteredItems = allBuildables.Where(b => b != null && b.category == category).ToList();
        UpdateCategoryHighlights();
        RefreshPage();
    }

    private void UpdateCategoryHighlights()
    {
        SetTabColor(btnTraps, currentCategory == BuildableCategory.Traps);
        SetTabColor(btnBuildings, currentCategory == BuildableCategory.Buildings);
        SetTabColor(btnWeapons, currentCategory == BuildableCategory.Weapons);
        SetTabColor(btnDecorations, currentCategory == BuildableCategory.Decorations);
        SetTabColor(btnUtilities, currentCategory == BuildableCategory.Utilities);
    }

    private void SetTabColor(Button btn, bool active)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = AshboundUITheme.GetRoundedCardSprite();
            img.type = Image.Type.Sliced;
            img.color = active ? activeTabColor : inactiveTabColor;
        }
    }

    public void PrevPage()
    {
        if (filteredItems.Count == 0) return;
        currentPageIndex = (currentPageIndex - 1 + filteredItems.Count) % filteredItems.Count;
        RefreshPage();
    }

    public void NextPage()
    {
        if (filteredItems.Count == 0) return;
        currentPageIndex = (currentPageIndex + 1) % filteredItems.Count;
        RefreshPage();
    }

    private void RefreshPage()
    {
        if (filteredItems.Count == 0)
        {
            if (titleText != null) titleText.text = "No items in this category";
            if (descriptionText != null) descriptionText.text = "";
            if (requirementsText != null) requirementsText.text = "";
            if (itemIcon != null) itemIcon.enabled = false;
            if (pageNumberText != null) pageNumberText.text = "0 / 0";
            if (btnBuild != null) btnBuild.interactable = false;
            if (btnPrevPage != null) btnPrevPage.interactable = false;
            if (btnNextPage != null) btnNextPage.interactable = false;
            return;
        }

        BuildableData item = filteredItems[currentPageIndex];

        if (titleText != null) titleText.text = item.buildableName;
        if (descriptionText != null) descriptionText.text = item.description;

        if (requirementsText != null)
        {
            string reqStr = "📦 Required Materials:\n";
            if (item.requirements != null && item.requirements.Length > 0)
            {
                foreach (var req in item.requirements)
                {
                    if (req.item != null)
                    {
                        int playerHas = GetHotbarItemCount(req.item);
                        string color = playerHas >= req.amount ? "<color=#00FF00>" : "<color=#FF4444>";
                        reqStr += $"  • {req.item.itemName}: {color}{playerHas}/{req.amount}</color>\n";
                    }
                }
            }
            else
            {
                reqStr += "  (No materials required)";
            }
            requirementsText.text = reqStr;
        }

        if (itemIcon != null)
        {
            if (item.icon != null) { itemIcon.sprite = item.icon; itemIcon.enabled = true; }
            else { itemIcon.enabled = false; }
        }

        if (pageNumberText != null) pageNumberText.text = $"{currentPageIndex + 1} / {filteredItems.Count}";
        if (btnPrevPage != null) btnPrevPage.interactable = filteredItems.Count > 1;
        if (btnNextPage != null) btnNextPage.interactable = filteredItems.Count > 1;
        if (btnBuild != null) btnBuild.interactable = true;
    }

    private int GetHotbarItemCount(ItemData item)
    {
        if (Inventory.Instance == null) return 0;
        return Inventory.Instance.GetTotalItemCount(item);
    }

    private void OnBuildPressed()
    {
        if (filteredItems.Count == 0 || currentPageIndex >= filteredItems.Count) return;

        BuildableData data = filteredItems[currentPageIndex];

        // Close the book via UIManager
        if (UIManager.Instance != null) UIManager.Instance.CloseSurvivalBookUI();

        // Enter placement mode
        if (BuildingPlacement.Instance != null)
        {
            BuildingPlacement.Instance.StartPlacement(data);
        }
        else
        {
            Debug.LogWarning("[GuideBookUI] BuildingPlacement.Instance not found!");
        }
    }
}
