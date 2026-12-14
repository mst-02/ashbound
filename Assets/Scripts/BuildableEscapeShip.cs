using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Final Arctic Cove Buildable Escape Ship:
/// Requires all 4 Island Ship Cores (ship_core_1..4) + Wood/Half-Logs + Rope + Iron Nails.
/// Progressively builds the vessel visuals, enables boarding, runs a smooth 3D sailing cutscene,
/// and displays the Escape Summary screen with Continue Freeplay / Play Again / Main Menu actions.
/// </summary>
public class BuildableEscapeShip : MonoBehaviour, IInteractable
{
    public static BuildableEscapeShip Instance { get; private set; }

    [Header("Required Materials")]
    public int requiredTimber = 12; // Accepts wood or half_log
    public int requiredRope = 6;
    public int requiredNails = 8;

    [Header("Delivery Progress (Read Only)")]
    public bool hasCore1 = false;
    public bool hasCore2 = false;
    public bool hasCore3 = false;
    public bool hasCore4 = false;
    public int deliveredTimber = 0;
    public int deliveredRope = 0;
    public int deliveredNails = 0;
    public bool isCompleted = false;
    public bool isSailingCutsceneActive = false;

    private GameObject hullStageObj;
    private GameObject mastStageObj;
    private GameObject sailAndEngineStageObj;

    private void Awake()
    {
        Instance = this;
        BuildProgressiveStageContainers();
        RefreshVisualStages();
    }

    private void BuildProgressiveStageContainers()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material deckMat = new Material(s) { color = new Color(0.46f, 0.30f, 0.16f) };
        Material sailMat = new Material(s) { color = new Color(0.95f, 0.94f, 0.90f) };
        Material coreGlowMat = new Material(s) { color = new Color(0.24f, 0.88f, 1.0f) };
        coreGlowMat.EnableKeyword("_EMISSION");
        coreGlowMat.SetColor("_EmissionColor", new Color(0.24f, 0.88f, 1.0f) * 1.8f);

        hullStageObj = new GameObject("Stage_HullRepair");
        hullStageObj.transform.SetParent(transform, false);
        GameObject stage1Pref = AshboundAssetRegistry.GetPrefab("Ship_Stage1_Hull_3D");
        if (stage1Pref != null)
        {
            Instantiate(stage1Pref, hullStageObj.transform);
        }
        else
        {
            AddPart(hullStageObj.transform, "NewDeck", new Vector3(0f, 1.38f, 0f), new Vector3(3.6f, 0.25f, 8.6f), deckMat);
            AddPart(hullStageObj.transform, "SternCabin", new Vector3(0f, 2.2f, -2.8f), new Vector3(3.1f, 1.4f, 2.4f), deckMat);
        }

        mastStageObj = new GameObject("Stage_MastRigging");
        mastStageObj.transform.SetParent(transform, false);
        GameObject stage2Pref = AshboundAssetRegistry.GetPrefab("Ship_Stage2_Masts_3D");
        if (stage2Pref != null)
        {
            Instantiate(stage2Pref, mastStageObj.transform);
        }
        else
        {
            AddPart(mastStageObj.transform, "MainMast", new Vector3(0f, 4.8f, 0.4f), new Vector3(0.32f, 6.8f, 0.32f), deckMat);
            AddPart(mastStageObj.transform, "CrossSpar", new Vector3(0f, 6.2f, 0.4f), new Vector3(4.2f, 0.20f, 0.20f), deckMat);
        }

        sailAndEngineStageObj = new GameObject("Stage_SailsAndCores");
        sailAndEngineStageObj.transform.SetParent(transform, false);
        GameObject stage3Pref = AshboundAssetRegistry.GetPrefab("Ship_Stage3_SailsCores_3D");
        if (stage3Pref != null)
        {
            Instantiate(stage3Pref, sailAndEngineStageObj.transform);
        }
        else
        {
            AddPart(sailAndEngineStageObj.transform, "Mainsail", new Vector3(0f, 4.8f, 0.55f), new Vector3(3.8f, 2.8f, 0.10f), sailMat);
            AddPart(sailAndEngineStageObj.transform, "CoreBeacon", new Vector3(0f, 2.4f, -1.2f), new Vector3(0.65f, 0.65f, 0.65f), coreGlowMat);
        }
        Light beacon = sailAndEngineStageObj.AddComponent<Light>();
        beacon.type = LightType.Point;
        beacon.color = new Color(0.28f, 0.88f, 1f);
        beacon.range = 14f;
        beacon.intensity = 2.4f;
    }

    private float ProgressRatio
    {
        get
        {
            float coreDone = (hasCore1 ? 1f : 0f) + (hasCore2 ? 1f : 0f) + (hasCore3 ? 1f : 0f) + (hasCore4 ? 1f : 0f);
            float matDone = deliveredTimber + deliveredRope + deliveredNails;
            float total = 4f + requiredTimber + requiredRope + requiredNails;
            return total > 0f ? (coreDone + matDone) / total : 1f;
        }
    }

    public void RestoreSavedState(bool c1, bool c2, bool c3, bool c4, int timber, int rope, int nails, bool completed)
    {
        hasCore1 = c1; hasCore2 = c2; hasCore3 = c3; hasCore4 = c4;
        deliveredTimber = Mathf.Clamp(timber, 0, requiredTimber);
        deliveredRope = Mathf.Clamp(rope, 0, requiredRope);
        deliveredNails = Mathf.Clamp(nails, 0, requiredNails);
        isCompleted = completed || (hasCore1 && hasCore2 && hasCore3 && hasCore4 &&
                                    deliveredTimber >= requiredTimber && deliveredRope >= requiredRope && deliveredNails >= requiredNails);
        RefreshVisualStages();
    }

    private void Update()
    {
        if (isSailingCutsceneActive) return;

        // Gentle Arctic wave sway on hull & glowing core beacon pulse when completed
        float t = Time.time;
        if (hullStageObj != null && hullStageObj.activeSelf)
        {
            hullStageObj.transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.15f) * 1.2f, 0f, Mathf.Cos(t * 0.92f) * 1.6f);
        }
        if (isCompleted && sailAndEngineStageObj != null && sailAndEngineStageObj.activeSelf)
        {
            float s = 1f + Mathf.Sin(t * 3.0f) * 0.03f;
            sailAndEngineStageObj.transform.localScale = new Vector3(s, 1f, s);
        }
    }

    private void RefreshVisualStages()
    {
        float p = ProgressRatio;
        if (hullStageObj != null) hullStageObj.SetActive(isCompleted || p >= 0.25f);
        if (mastStageObj != null) mastStageObj.SetActive(isCompleted || p >= 0.60f);
        if (sailAndEngineStageObj != null) sailAndEngineStageObj.SetActive(isCompleted);
    }

    public string GetInteractionPrompt()
    {
        if (isSailingCutsceneActive) return "";
        if (isCompleted)
        {
            return "⛵ [E] BOARD REBUILT ESCAPE SHIP & SAIL HOME!";
        }

        string c1 = hasCore1 ? "✓" : "✗";
        string c2 = hasCore2 ? "✓" : "✗";
        string c3 = hasCore3 ? "✓" : "✗";
        string c4 = hasCore4 ? "✓" : "✗";
        return $"⛵ [E] Rebuild Escape Ship  |  Cores: #1({c1}) #2({c2}) #3({c3}) #4({c4})  |  Wood: {deliveredTimber}/{requiredTimber}  Rope: {deliveredRope}/{requiredRope}  Nails: {deliveredNails}/{requiredNails}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isSailingCutsceneActive) return;

        if (isCompleted)
        {
            StartCoroutine(RunEscapeCutscene(interactor));
            return;
        }

        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        bool deliveredAnything = false;

        if (!hasCore1 && TryTakeItem(inv, "ship_core_1", 1) > 0) { hasCore1 = true; deliveredAnything = true; }
        if (!hasCore2 && TryTakeItem(inv, "ship_core_2", 1) > 0) { hasCore2 = true; deliveredAnything = true; }
        if (!hasCore3 && TryTakeItem(inv, "ship_core_3", 1) > 0) { hasCore3 = true; deliveredAnything = true; }
        if (!hasCore4 && TryTakeItem(inv, "ship_core_4", 1) > 0) { hasCore4 = true; deliveredAnything = true; }

        if (deliveredTimber < requiredTimber)
        {
            int need = requiredTimber - deliveredTimber;
            int gotHalf = TryTakeItem(inv, "half_log", need);
            deliveredTimber += gotHalf;
            if (gotHalf > 0) deliveredAnything = true;

            if (deliveredTimber < requiredTimber)
            {
                int gotWood = TryTakeItem(inv, "wood", requiredTimber - deliveredTimber);
                deliveredTimber += gotWood;
                if (gotWood > 0) deliveredAnything = true;
            }
        }

        if (deliveredRope < requiredRope)
        {
            int gotRope = TryTakeItem(inv, "rope", requiredRope - deliveredRope);
            deliveredRope += gotRope;
            if (gotRope > 0) deliveredAnything = true;
        }

        if (deliveredNails < requiredNails)
        {
            int gotNails = TryTakeItem(inv, "iron_nails", requiredNails - deliveredNails);
            deliveredNails += gotNails;
            if (gotNails > 0) deliveredAnything = true;
        }

        if (!deliveredAnything)
        {
            UIManager.Instance?.ShowTemporaryPrompt(
                "⛵ Need Ship Cores #1-#4 (Home/Desert/Arctic/Volcanic Caves) + Half-Logs, Rope & Iron Nails!",
                3.6f);
            return;
        }

        AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);

        if (hasCore1 && hasCore2 && hasCore3 && hasCore4 &&
            deliveredTimber >= requiredTimber && deliveredRope >= requiredRope && deliveredNails >= requiredNails)
        {
            isCompleted = true;
            RefreshVisualStages();
            UIManager.Instance?.ShowTemporaryPrompt("🎉 ESCAPE SHIP COMPLETE! Press [E] to board and sail away from Ashbound!", 4.5f);
        }
        else
        {
            RefreshVisualStages();
            UIManager.Instance?.ShowTemporaryPrompt($"🔨 Escape Ship progress: {ProgressRatio * 100f:F0}% rebuilt!", 2.0f);
        }
    }

    private static int TryTakeItem(Inventory inv, string itemId, int maxNeeded)
    {
        if (maxNeeded <= 0) return 0;
        ItemData item = AshboundAssetRegistry.GetItem(itemId);
        if (item == null || inv.GetTotalItemCount(item) <= 0) return 0;
        return inv.RemoveFromTotalInventory(item, maxNeeded);
    }

    private IEnumerator RunEscapeCutscene(GameObject playerObj)
    {
        isSailingCutsceneActive = true;
        UIManager.Instance?.HideInteractionPrompt();

        // Detach/disable local player controls smoothly for sailing finale camera
        PlayerMovement pm = playerObj != null ? playerObj.GetComponentInParent<PlayerMovement>() : FindAnyObjectByType<PlayerMovement>();
        MouseLook ml = Camera.main != null ? Camera.main.GetComponent<MouseLook>() : FindAnyObjectByType<MouseLook>();
        if (ml != null) ml.enabled = false;
        if (pm != null) pm.enabled = false;

        Camera cam = Camera.main;
        Vector3 sailDir = new Vector3(0f, 0f, 1f);
        float duration = 4.6f;
        float elapsed = 0f;

        UIManager.Instance?.ShowTemporaryPrompt("⛵ Casting off into the open sea... Ashbound lies behind you!", 4.2f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.position += sailDir * (9.5f * Time.deltaTime);
            transform.position = new Vector3(transform.position.x,
                Mathf.Lerp(transform.position.y, 0.35f, Time.deltaTime * 2f) + Mathf.Sin(elapsed * 3.2f) * 0.015f,
                transform.position.z);

            if (cam != null)
            {
                Vector3 desiredCamPos = transform.position + new Vector3(-9.5f, 5.5f, -12.0f);
                cam.transform.position = Vector3.Lerp(cam.transform.position, desiredCamPos, Time.deltaTime * 3.2f);
                cam.transform.LookAt(transform.position + Vector3.up * 2.2f);
            }
            yield return null;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory("Rebuilt the Escape Ship across all 4 islands and sailed to freedom!");
        }
        else
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        ShowEscapeSummaryOverlay();
    }

    private void ShowEscapeSummaryOverlay()
    {
        Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

        GameObject canvasObj = new GameObject("EscapeSummaryCanvas");
        Canvas c = canvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 300;
        CanvasScaler cs = canvasObj.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject bg = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(canvasObj.transform, false);
        RectTransform bgrt = bg.GetComponent<RectTransform>();
        bgrt.anchorMin = Vector2.zero;
        bgrt.anchorMax = Vector2.one;
        bgrt.offsetMin = Vector2.zero;
        bgrt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.09f, 0.92f);

        GameObject card = new GameObject("SummaryCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(bg.transform, false);
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(720f, 490f);
        card.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 0.98f);

        int days = DayNightCycle.Instance != null ? DayNightCycle.Instance.currentDay : 1;
        string mode = NetworkGameBridge.IsOnlineSession ? "Co-Op Expedition" : "Solo Survival";
        int builtCount = BuildableStructure.AllStructures.Count;
        int farmCount = FarmPlotInteractable.AllPlots.Count;

        AddText(card.transform, uiFont, "Title", new Vector2(0f, 178f), new Vector2(640f, 54f),
            "⛵ ASHBOUND CONQUERED — ESCAPED!", 36, FontStyle.Bold, new Color(1f, 0.84f, 0.36f));

        AddText(card.transform, uiFont, "Body", new Vector2(0f, 28f), new Vector2(640f, 200f),
            $"You recovered all 4 Island Ship Cores (Emerald Cave, Desert Oasis, Volcanic Caldera & Arctic Rune Vault), rebuilt every bridge, mastered farming & trapping, and shattered the pack ice to sail free!\n\n" +
            $"• Expedition Mode: {mode}   |   Days Survived: {days}\n" +
            $"• Ship Cores Installed: 4 / 4   |   Structures Built: {builtCount}   |   Farms Established: {farmCount}",
            18, FontStyle.Normal, Color.white);

        CreateSummaryBtn(card.transform, uiFont, "FreeplayBtn", new Vector2(-210f, -162f), "KEEP EXPLORING",
            new Color(0.28f, 0.48f, 0.30f), () =>
            {
                if (GameManager.Instance != null) GameManager.Instance.isVictory = false;
                isSailingCutsceneActive = false;
                Time.timeScale = 1f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                MouseLook ml = Camera.main != null ? Camera.main.GetComponent<MouseLook>() : FindAnyObjectByType<MouseLook>();
                if (pm != null) pm.enabled = true;
                if (ml != null) ml.enabled = true;
                Destroy(canvasObj);
            });

        CreateSummaryBtn(card.transform, uiFont, "MainMenuBtn", new Vector2(0f, -162f), "MAIN MENU",
            new Color(0.24f, 0.44f, 0.66f), () =>
            {
                Time.timeScale = 1f;
                if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }
                SceneManager.LoadScene("MainMenu");
            });

        CreateSummaryBtn(card.transform, uiFont, "ReplayBtn", new Vector2(210f, -162f), "PLAY AGAIN",
            new Color(0.62f, 0.40f, 0.16f), () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene("SampleScene");
            });
    }

    private static void AddPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = name;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        Renderer r = p.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }

    private static void AddText(Transform parent, Font f, string name, Vector2 pos, Vector2 size,
        string content, int fontSize, FontStyle style, Color col)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = go.AddComponent<Text>();
        t.font = f;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
    }

    private static void CreateSummaryBtn(Transform parent, Font f, string name, Vector2 pos, string lbl,
        Color bgCol, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220f, 52f);
        go.GetComponent<Image>().color = bgCol;
        go.GetComponent<Button>().onClick.AddListener(onClick);
        AddText(go.transform, f, "Lbl", Vector2.zero, new Vector2(200f, 48f), lbl, 18, FontStyle.Bold, Color.white);
    }
}
