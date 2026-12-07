using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactable Story Board / Waterproof Note placed on Island shores, wrecks, trails, and caves.
/// Pressing [E] raises the physical 3D wooden board / note right into the Survivor's hands to read.
/// </summary>
public class IslandLoreBoard : MonoBehaviour, IInteractable
{
    public string boardTitle = "SHIPWRECK SURVIVOR LOG";
    [TextArea(3, 6)]
    public string boardBody = "";
    public string questTitleIfStory = "";
    public string questDescIfStory = "";
    public bool isWallMounted = false;

    private Transform focusPlaque;

    private void Awake()
    {
        EnsureBoardColliderAndVisual();
    }

    public void EnsureBoardColliderAndVisual()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();
        box.isTrigger = !isWallMounted;
        box.center = isWallMounted ? new Vector3(0f, 0f, -0.06f) : new Vector3(0f, 1.05f, 0f);
        box.size = isWallMounted ? new Vector3(1.45f, 0.85f, 0.35f) : new Vector3(1.25f, 1.85f, 0.55f);

        // Remove legacy ground-lying storyboard meshes if any existed
        Transform oldFlat = transform.Find("StoryBoard_WorldModel");
        if (oldFlat != null)
        {
            if (Application.isPlaying) Destroy(oldFlat.gameObject);
            else DestroyImmediate(oldFlat.gameObject);
        }

        Transform existing = transform.Find("MountedSignVisual");
        if (existing != null)
        {
            focusPlaque = existing.Find("SignPlaque") ?? existing;
            return;
        }

        GameObject vis = new GameObject("MountedSignVisual");
        vis.transform.SetParent(transform, false);

        Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material woodMat = new Material(urp) { color = new Color(0.34f, 0.22f, 0.12f) };
        woodMat.SetFloat("_Smoothness", 0.08f);
        Material boardMat = new Material(urp) { color = new Color(0.84f, 0.78f, 0.62f) };
        boardMat.SetFloat("_Smoothness", 0.04f);

        if (!isWallMounted)
        {
            // Tall sturdy standing oak post (no flat notes on the ground!)
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "SignPost_Wood";
            post.transform.SetParent(vis.transform, false);
            post.transform.localPosition = new Vector3(0f, 0.68f, 0.04f);
            post.transform.localScale = new Vector3(0.11f, 0.68f, 0.11f);
            DestroySafeCol(post.GetComponent<Collider>());
            post.GetComponent<Renderer>().sharedMaterial = woodMat;
        }

        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "SignFrame";
        frame.transform.SetParent(vis.transform, false);
        frame.transform.localPosition = isWallMounted ? Vector3.zero : new Vector3(0f, 1.32f, 0f);
        frame.transform.localScale = new Vector3(1.42f, 0.78f, 0.07f);
        DestroySafeCol(frame.GetComponent<Collider>());
        frame.GetComponent<Renderer>().sharedMaterial = woodMat;

        GameObject plaque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plaque.name = "SignPlaque";
        plaque.transform.SetParent(vis.transform, false);
        plaque.transform.localPosition = isWallMounted ? new Vector3(0f, 0f, -0.025f) : new Vector3(0f, 1.32f, -0.025f);
        plaque.transform.localScale = new Vector3(1.28f, 0.64f, 0.05f);
        DestroySafeCol(plaque.GetComponent<Collider>());
        plaque.GetComponent<Renderer>().sharedMaterial = boardMat;
        focusPlaque = plaque.transform;

        string fullText = string.IsNullOrEmpty(boardBody)
            ? (boardTitle ?? "NOTICE").ToUpperInvariant()
            : $"{(boardTitle ?? "NOTICE").ToUpperInvariant()}\n\n{WrapSignText(boardBody, 30)}";

        GameObject txtGo = new GameObject("Sign_3DText");
        txtGo.transform.SetParent(plaque.transform, false);
        txtGo.transform.localPosition = new Vector3(0f, 0f, -0.58f);
        txtGo.transform.localRotation = Quaternion.identity;
        txtGo.transform.localScale = new Vector3(0.042f / 1.28f, 0.042f / 0.64f, 1f);
        TextMesh tm = txtGo.AddComponent<TextMesh>();
        tm.text = fullText;
        tm.fontSize = 48;
        tm.characterSize = ComputeFittedCharacterSize(fullText, 1.28f, 0.64f);
        tm.lineSpacing = 1.05f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(0.11f, 0.07f, 0.04f);
        DiegeticStoryBoardReader.ApplyFrontOnlyTextMaterial(tm, tm.color);
    }

    public static float ComputeFittedCharacterSize(string text, float plaqueWidthMeters, float plaqueHeightMeters)
    {
        if (string.IsNullOrEmpty(text)) return 0.34f;
        string[] lines = text.Split('\n');
        int lineCount = Mathf.Max(2, lines.Length);
        int maxCols = 14;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length > maxCols) maxCols = lines[i].Length;
        }
        // With fontSize=48 & worldScale=0.042, 1 line height ~= 0.2016 * characterSize meters
        const float metersPerCharUnit = 0.2016f;
        float byHeight = (plaqueHeightMeters * 0.80f / lineCount) / metersPerCharUnit;
        float byWidth = (plaqueWidthMeters * 0.84f / (maxCols * 0.56f)) / metersPerCharUnit;
        return Mathf.Clamp(Mathf.Min(byHeight, byWidth), 0.045f, 0.58f);
    }

    private static string WrapSignText(string raw, int maxCols)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var sb = new System.Text.StringBuilder();
        foreach (string line in raw.Split('\n'))
        {
            string trimmed = line.Trim();
            if (trimmed.Length == 0) { sb.AppendLine(); continue; }
            int cur = 0;
            foreach (string word in trimmed.Split(' '))
            {
                if (cur > 0 && cur + 1 + word.Length > maxCols)
                {
                    sb.AppendLine();
                    cur = 0;
                }
                if (cur > 0) { sb.Append(' '); cur++; }
                sb.Append(word);
                cur += word.Length;
            }
            sb.AppendLine();
        }
        return sb.ToString().TrimEnd();
    }

    private static void DestroySafeCol(Collider c)
    {
        if (c == null) return;
        if (Application.isPlaying) Destroy(c);
        else DestroyImmediate(c);
    }

    public string GetInteractionPrompt()
    {
        Transform frontRef = focusPlaque != null ? focusPlaque : transform;
        if (!DiegeticStoryBoardReader.IsInteractorInFront(frontRef, Vector3.back, null)) return "";
        return $"[E] Read Sign: {boardTitle}";
    }

    public void OnInteract(GameObject interactor)
    {
        EnsureBoardColliderAndVisual();
        Transform frontRef = focusPlaque != null ? focusPlaque : transform;
        if (!DiegeticStoryBoardReader.IsInteractorInFront(frontRef, Vector3.back, interactor)) return;
        DiegeticStoryBoardReader.OpenInWorldZoom(
            frontRef,
            boardTitle,
            boardBody,
            zoomDist: isWallMounted ? 1.15f : 1.05f,
            localLookDir: new Vector3(0f, 0.02f, -1f).normalized);
        if (AshboundGameModeManager.AreHintsEnabled && !string.IsNullOrEmpty(questTitleIfStory) && UIManager.Instance != null)
        {
            UIManager.Instance.SetQuest(questTitleIfStory, questDescIfStory);
        }
    }
}

/// <summary>
/// Raises a physical 3D weathered wooden Story Board right up into the Survivor's hands
/// in front of the camera so the player holds and reads Island notes directly in-world.
/// </summary>
public class DiegeticStoryBoardReader : MonoBehaviour
{
    public static DiegeticStoryBoardReader Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.isBoardOpen;
    public static bool IsZoomingInWorld => Instance != null && Instance.isBoardOpen && Instance.zoomTarget != null;
    public static Transform ActiveZoomTargetTransform => Instance != null && Instance.isBoardOpen ? Instance.zoomTarget : null;

    private bool isBoardOpen = false;
    private GameObject boardRigRoot;
    private GameObject zoomOverlayRoot;
    private GameObject heldWorldBoard;
    private bool keepWorldObjVisible = false;
    private Transform zoomTarget;
    private Vector3 zoomLocalLookOffset = new Vector3(0f, 0.05f, -1f);
    private float zoomDistance = 1.0f;
    private Vector3 savedCamLocalPos;
    private Quaternion savedCamLocalRot;
    private Vector3 openedPlayerPos;
    private Camera activeZoomCam;
    private float savedCamFov = 68f;
    private Text titleLabel;
    private Text bodyLabel;
    private Text zoomTitleLabel;
    private Text zoomBodyLabel;
    private float pullProgress = 0f;
    private float closeGuardTimer = 0f;

    public static DiegeticStoryBoardReader GetOrCreate()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<DiegeticStoryBoardReader>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }
        GameObject go = new GameObject("DiegeticStoryBoardReader");
        Instance = go.AddComponent<DiegeticStoryBoardReader>();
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

    public static void OpenBoard(string title, string body)
    {
        GetOrCreate().ShowInternal(title, body);
    }

    public static void OpenWorldBoard(GameObject worldBoardObj, string title, string body, bool keepWorldVisible = false)
    {
        var reader = GetOrCreate();
        reader.zoomTarget = null;
        reader.heldWorldBoard = worldBoardObj;
        reader.keepWorldObjVisible = keepWorldVisible;
        if (worldBoardObj != null && !keepWorldVisible) worldBoardObj.SetActive(false);
        reader.ShowInternal(title, body);
    }

    public static void OpenInWorldZoom(Transform focusTarget, string title, string body, float zoomDist = 1.0f, Vector3? localLookDir = null)
    {
        var reader = GetOrCreate();
        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam == null || focusTarget == null)
        {
            OpenBoard(title, body);
            return;
        }

        if (!reader.isBoardOpen)
        {
            reader.savedCamLocalPos = cam.transform.localPosition;
            reader.savedCamLocalRot = cam.transform.localRotation;
            reader.savedCamFov = cam.fieldOfView > 25f ? cam.fieldOfView : 68f;
        }
        reader.activeZoomCam = cam;
        reader.heldWorldBoard = null;
        reader.zoomTarget = focusTarget;
        reader.zoomDistance = Mathf.Clamp(zoomDist, 0.55f, 2.2f);
        reader.zoomLocalLookOffset = (localLookDir ?? new Vector3(0f, 0.05f, -1f)).normalized;
        reader.openedPlayerPos = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform.position : cam.transform.position;
        reader.isBoardOpen = true;
        reader.pullProgress = 0f;
        reader.closeGuardTimer = 0.25f;

        if (reader.boardRigRoot != null) reader.boardRigRoot.SetActive(false);
        // Puzzle mode: zoom camera straight onto the physical 3D sign / chest note with ZERO blocking bottom UI box!
        if (reader.zoomOverlayRoot != null) reader.zoomOverlayRoot.SetActive(false);

        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UIManager.Instance?.HideInteractionPrompt();
        }
    }

    public static bool IsInteractorInFront(Transform target, Vector3 localFrontDir, GameObject interactor)
    {
        if (target == null) return true;
        Transform p = interactor != null ? interactor.transform : (PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform : null);
        if (p == null) return true;
        Vector3 fwd = target.TransformDirection(localFrontDir);
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) return true;
        Vector3 toPlayer = p.position - target.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.001f) return true;
        return Vector3.Dot(fwd.normalized, toPlayer.normalized) > 0.22f;
    }

    public static void ApplyFrontOnlyTextMaterial(TextMesh tm, Color inkColor)
    {
        if (tm == null) return;
        MeshRenderer mr = tm.GetComponent<MeshRenderer>();
        Shader frontShader = Shader.Find("Ashbound/FrontOnly3DText");
        if (mr != null && frontShader != null && tm.font != null && tm.font.material != null)
        {
            Material mat = new Material(frontShader);
            mat.mainTexture = tm.font.material.mainTexture;
            mat.SetColor("_Color", inkColor);
            mr.sharedMaterial = mat;
        }
    }

    public static void CloseBoard()
    {
        if (Instance != null) Instance.HideInternal(dropAtFeet: false);
    }

    private void Update()
    {
        if (!isBoardOpen) return;
        if (closeGuardTimer > 0f) closeGuardTimer -= Time.unscaledDeltaTime;

        if (zoomTarget != null && activeZoomCam != null)
        {
            if (pullProgress < 1f) pullProgress = Mathf.MoveTowards(pullProgress, 1f, Time.unscaledDeltaTime * 5.0f);
            float ease = Mathf.SmoothStep(0f, 1f, pullProgress);

            Vector3 camDirFromTarget = zoomTarget.TransformDirection(zoomLocalLookOffset).normalized;
            Vector3 desiredWorldPos = zoomTarget.position + camDirFromTarget * zoomDistance;
            Quaternion desiredWorldRot = Quaternion.LookRotation((zoomTarget.position - desiredWorldPos).normalized, Vector3.up);

            activeZoomCam.transform.position = Vector3.Lerp(activeZoomCam.transform.position, desiredWorldPos, Time.unscaledDeltaTime * 11f);
            activeZoomCam.transform.rotation = Quaternion.Slerp(activeZoomCam.transform.rotation, desiredWorldRot, Time.unscaledDeltaTime * 11f);
            if (Application.isPlaying)
                activeZoomCam.fieldOfView = Mathf.Lerp(savedCamFov, Mathf.Min(savedCamFov - 16f, 44f), ease);

            if (closeGuardTimer <= 0f)
            {
                bool exitPressed = AshboundInput.GetActionDown(GameAction.MoveBackward)
                    || Input.GetKeyDown(KeyCode.S)
                    || Input.GetKeyDown(KeyCode.DownArrow)
                    || Input.GetKeyDown(KeyCode.Escape)
                    || AshboundInput.GetActionDown(GameAction.Interact)
                    || AshboundInput.GetActionDown(GameAction.Secondary);
                if (exitPressed)
                {
                    HideInternal(dropAtFeet: false);
                }
            }
            return;
        }

        if (pullProgress < 1f)
        {
            pullProgress = Mathf.MoveTowards(pullProgress, 1f, Time.unscaledDeltaTime * 5.2f);
            float ease = Mathf.SmoothStep(0f, 1f, pullProgress);
            if (boardRigRoot != null)
            {
                boardRigRoot.transform.localPosition = Vector3.Lerp(new Vector3(0.05f, -0.34f, 0.36f), new Vector3(0f, -0.01f, 0.46f), ease);
                boardRigRoot.transform.localRotation = Quaternion.Slerp(Quaternion.Euler(35f, -15f, 8f), Quaternion.Euler(-4f, 0f, 0f), ease);
            }
            if (activeZoomCam != null && Application.isPlaying)
            {
                activeZoomCam.fieldOfView = Mathf.Lerp(savedCamFov, Mathf.Min(savedCamFov - 18f, 44f), ease);
            }
        }

        // Stepping backward or moving away > 2.4m closes zoomed reading view naturally!
        bool steppedBack = AshboundInput.GetActionDown(GameAction.MoveBackward) || Input.GetKeyDown(KeyCode.DownArrow);
        if (!steppedBack && PlayerStats.LocalPlayer != null)
        {
            if (Vector3.Distance(PlayerStats.LocalPlayer.transform.position, openedPlayerPos) > 2.4f)
                steppedBack = true;
        }

        if (AshboundInput.GetActionDown(GameAction.DropItem) && !keepWorldObjVisible)
        {
            HideInternal(dropAtFeet: true);
        }
        else if (closeGuardTimer <= 0f && (steppedBack || AshboundInput.GetActionDown(GameAction.Interact) || Input.GetKeyDown(KeyCode.Escape) || AshboundInput.GetActionDown(GameAction.Secondary)))
        {
            HideInternal(dropAtFeet: false);
        }
    }

    public void ShowInternal(string title, string body, bool instantForInspection = false)
    {
        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (cam == null) return;

        activeZoomCam = cam;
        savedCamFov = cam.fieldOfView > 25f ? cam.fieldOfView : 68f;
        openedPlayerPos = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform.position : cam.transform.position;

        EnsureBoardRig(cam.transform);
        if (titleLabel != null) titleLabel.text = string.IsNullOrEmpty(title) ? "SURVIVOR NOTE" : title.ToUpperInvariant();
        if (bodyLabel != null) bodyLabel.text = body ?? "";

        boardRigRoot.SetActive(true);
        isBoardOpen = true;
        pullProgress = instantForInspection ? 1f : 0f;
        boardRigRoot.transform.localPosition = instantForInspection
            ? new Vector3(0f, -0.01f, 0.46f)
            : new Vector3(0.05f, -0.34f, 0.36f);
        boardRigRoot.transform.localRotation = instantForInspection
            ? Quaternion.Euler(-4f, 0f, 0f)
            : Quaternion.Euler(35f, -15f, 8f);

        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (UIManager.Instance != null) UIManager.Instance.HideInteractionPrompt();
        }
    }

    public void HideInternal(bool dropAtFeet = false)
    {
        bool wasZoom = zoomTarget != null;
        isBoardOpen = false;
        zoomTarget = null;
        if (boardRigRoot != null) boardRigRoot.SetActive(false);
        if (zoomOverlayRoot != null) zoomOverlayRoot.SetActive(false);
        if (activeZoomCam != null && Application.isPlaying)
        {
            activeZoomCam.fieldOfView = savedCamFov;
            if (wasZoom)
            {
                activeZoomCam.transform.localPosition = savedCamLocalPos;
                activeZoomCam.transform.localRotation = savedCamLocalRot;
            }
        }

        if (heldWorldBoard != null)
        {
            if (dropAtFeet && PlayerStats.LocalPlayer != null)
            {
                Transform pt = PlayerStats.LocalPlayer.transform;
                Vector3 fwd = new Vector3(pt.forward.x, 0f, pt.forward.z).normalized;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                Vector3 dropPos = pt.position + fwd * 1.15f + Vector3.up * 0.4f;
                if (WorldDropHelper.TrySampleSolidGround(dropPos, pt, out Vector3 ground))
                    dropPos = ground + Vector3.up * 0.04f;
                heldWorldBoard.transform.SetParent(null, true);
                heldWorldBoard.transform.position = dropPos;
                heldWorldBoard.transform.rotation = Quaternion.Euler(0f, pt.eulerAngles.y + Random.Range(-22f, 22f), 0f);
            }
            heldWorldBoard.SetActive(true);
            foreach (Collider col in heldWorldBoard.GetComponentsInChildren<Collider>(true))
            {
                if (col != null) col.enabled = true;
            }
            if (dropAtFeet && Application.isPlaying)
                UIManager.Instance?.ShowTemporaryPrompt("🪵 Dropped board on the ground ([E] to pick up again).", 1.8f);
            heldWorldBoard = null;
        }

        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void EnsureBoardRig(Transform camTransform)
    {
        if (boardRigRoot != null)
        {
            boardRigRoot.transform.SetParent(camTransform, false);
            return;
        }

        boardRigRoot = new GameObject("Diegetic_StoryBoard_InHand");
        boardRigRoot.transform.SetParent(camTransform, false);

        // 1. Sculpted Wooden Story Board Model
        GameObject pref = AshboundAssetRegistry.GetPrefab("Story_Board_3D");
        GameObject boardMesh;
        if (pref != null)
        {
            boardMesh = Instantiate(pref, boardRigRoot.transform);
            boardMesh.name = "BoardMesh";
            boardMesh.transform.localPosition = Vector3.zero;
            boardMesh.transform.localRotation = Quaternion.identity;
            boardMesh.transform.localScale = Vector3.one * 1.10f;
        }
        else
        {
            boardMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boardMesh.transform.SetParent(boardRigRoot.transform, false);
            boardMesh.transform.localScale = new Vector3(0.46f, 0.33f, 0.025f);
            boardMesh.GetComponent<Renderer>().material.color = new Color(0.88f, 0.80f, 0.64f);
        }
        foreach (Collider c in boardMesh.GetComponentsInChildren<Collider>(true))
        {
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }

        // Subtle Left/Right Hands Holding Board Edges
        GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D");
        if (armPref != null)
        {
            SpawnGripHand(armPref, "LeftBoardHand", new Vector3(-0.24f, -0.14f, -0.06f), Quaternion.Euler(-58f, 22f, -14f));
            SpawnGripHand(armPref, "RightBoardHand", new Vector3(0.24f, -0.14f, -0.06f), Quaternion.Euler(-58f, -22f, 14f));
        }

        // Subtle warm reading fill light (soft enough never to blow out parchment)
        GameObject lGo = new GameObject("BoardReadLight");
        lGo.transform.SetParent(boardRigRoot.transform, false);
        lGo.transform.localPosition = new Vector3(0f, -0.18f, -0.35f);
        Light rl = lGo.AddComponent<Light>();
        rl.type = LightType.Point;
        rl.color = new Color(1.0f, 0.90f, 0.76f);
        rl.intensity = 0.55f;
        rl.range = 1.5f;

        // WorldSpace Parchment Ink Canvas pressed directly onto front face (-Z faces camera!)
        GameObject cvGo = new GameObject("StoryBoard_PageCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        cvGo.transform.SetParent(boardRigRoot.transform, false);
        cvGo.transform.localPosition = new Vector3(0f, 0f, -0.024f);
        cvGo.transform.localRotation = Quaternion.identity;
        cvGo.transform.localScale = Vector3.one * 0.00108f;

        Canvas cv = cvGo.GetComponent<Canvas>();
        cv.renderMode = RenderMode.WorldSpace;
        cv.worldCamera = camTransform.GetComponent<Camera>();
        cv.sortingOrder = 5;

        RectTransform rt = cvGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(400f, 265f);

        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Font.CreateDynamicFontFromOSFont("Arial", 16);

        titleLabel = CreateWorldText(cvGo.transform, f, "Title", new Vector2(0f, 86f), new Vector2(360f, 38f),
            20, FontStyle.Bold, new Color(0.18f, 0.11f, 0.06f), TextAnchor.MiddleCenter);

        // Ink underline bar
        GameObject rule = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(cvGo.transform, false);
        rule.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 60f);
        rule.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 2.5f);
        rule.GetComponent<Image>().color = new Color(0.32f, 0.20f, 0.11f, 0.78f);

        bodyLabel = CreateWorldText(cvGo.transform, f, "Body", new Vector2(0f, -8f), new Vector2(356f, 132f),
            15, FontStyle.Normal, new Color(0.14f, 0.09f, 0.05f), TextAnchor.UpperLeft);
        bodyLabel.lineSpacing = 1.18f;

        // Stow / Close Action Button stamped on lower parchment corner
        GameObject btnGo = new GameObject("StowBoardBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(cvGo.transform, false);
        RectTransform brt = btnGo.GetComponent<RectTransform>();
        brt.anchoredPosition = new Vector2(0f, -100f);
        brt.sizeDelta = new Vector2(240f, 32f);
        btnGo.GetComponent<Image>().color = new Color(0.24f, 0.15f, 0.09f, 0.92f);
        Button btn = btnGo.GetComponent<Button>();
        btn.onClick.AddListener(() => HideInternal(dropAtFeet: false));
        CreateWorldText(btnGo.transform, f, "BtnLbl", Vector2.zero, new Vector2(230f, 28f),
            12, FontStyle.Bold, new Color(0.95f, 0.89f, 0.74f), TextAnchor.MiddleCenter).text = "[S / E] CLOSE  •  [Q] DROP";
    }

    private void SpawnGripHand(GameObject armPref, string name, Vector3 pos, Quaternion rot)
    {
        GameObject h = Instantiate(armPref, boardRigRoot.transform);
        h.name = name;
        h.transform.localPosition = pos;
        h.transform.localRotation = rot;
        h.transform.localScale = Vector3.one * 0.82f;
    }

    private static Text CreateWorldText(Transform parent, Font font, string name, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color col, TextAnchor align)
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
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.raycastTarget = false;
        return t;
    }

    private void EnsureZoomOverlay()
    {
        if (zoomOverlayRoot != null) return;

        zoomOverlayRoot = new GameObject("ZoomNote_HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas cv = zoomOverlayRoot.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 140;
        CanvasScaler cs = zoomOverlayRoot.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1280f, 720f);

        GameObject panel = new GameObject("ZoomParchmentCard", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(zoomOverlayRoot.transform, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.04f);
        prt.anchorMax = new Vector2(0.5f, 0.04f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 10f);
        prt.sizeDelta = new Vector2(560f, 215f);
        panel.GetComponent<Image>().color = new Color(0.90f, 0.84f, 0.72f, 0.96f);

        GameObject border = new GameObject("LeatherRim", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(panel.transform, false);
        RectTransform brt = border.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero;
        brt.anchorMax = Vector2.one;
        brt.offsetMin = new Vector2(6f, 6f);
        brt.offsetMax = new Vector2(-6f, -6f);
        border.GetComponent<Image>().color = new Color(0.38f, 0.24f, 0.12f, 0.14f);

        Font f = Font.CreateDynamicFontFromOSFont("Georgia", 16) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        zoomTitleLabel = CreateWorldText(panel.transform, f, "ZoomTitle", new Vector2(0f, 78f), new Vector2(520f, 30f),
            18, FontStyle.Bold, new Color(0.20f, 0.11f, 0.05f), TextAnchor.MiddleCenter);

        GameObject rule = new GameObject("Rule", typeof(RectTransform), typeof(Image));
        rule.transform.SetParent(panel.transform, false);
        rule.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 58f);
        rule.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 2f);
        rule.GetComponent<Image>().color = new Color(0.34f, 0.21f, 0.11f, 0.55f);

        zoomBodyLabel = CreateWorldText(panel.transform, f, "ZoomBody", new Vector2(0f, 2f), new Vector2(512f, 102f),
            14, FontStyle.Normal, new Color(0.16f, 0.10f, 0.05f), TextAnchor.UpperLeft);
        zoomBodyLabel.lineSpacing = 1.18f;

        GameObject btnGo = new GameObject("ZoomCloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnGo.transform.SetParent(panel.transform, false);
        RectTransform btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchoredPosition = new Vector2(0f, -74f);
        btnRt.sizeDelta = new Vector2(210f, 32f);
        btnGo.GetComponent<Image>().color = new Color(0.28f, 0.17f, 0.10f, 0.96f);
        btnGo.GetComponent<Button>().onClick.AddListener(() => HideInternal(dropAtFeet: false));
        CreateWorldText(btnGo.transform, f, "BtnLbl", Vector2.zero, new Vector2(200f, 28f),
            13, FontStyle.Bold, new Color(0.95f, 0.89f, 0.76f), TextAnchor.MiddleCenter).text = "[S / Esc / E] Exit";

        zoomOverlayRoot.SetActive(false);
    }
}
