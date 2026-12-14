using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive [M] World Map overlay for Ashbound's 3-Island Archipelago.
/// Self-builds its UI hierarchy at runtime so zero Inspector wiring is required.
/// Displays the 3 islands, connecting bridges, local player & co-op pins,
/// Campfire states (lit vs embers/extinguished), DeathLootBags, and Escape Ship Arctic Cove site.
/// </summary>
public class WorldMapUI : MonoBehaviour
{
    public static WorldMapUI Instance { get; private set; }

    // World XZ bounding box covering Home Island + surrounding archipelago channels
    private const float WorldMinX = -265f;
    private const float WorldMaxX = 410f;
    private const float WorldMinZ = -245f;
    private const float WorldMaxZ = 395f;

    private const float MapWidth = 1760f;
    private const float MapHeight = 880f;
    private const int TexW = 384;
    private const int TexH = 192;
    private const float ExploreRevealWorldRadius = 38f;
    private GameObject heldMapRigRoot;

    private Canvas mapCanvas;
    private GameObject panelRoot;
    private RectTransform mapViewport;
    private RawImage topoMapImage;
    private RawImage fogOverlayImage;
    private Texture2D topoTex;
    private Texture2D fogTex;
    private Color32[] fogPixels;
    private bool[] exploredMask;

    private Text coordsText;
    private Text exploredPctText;
    private RectTransform localPlayerPin;
    private RectTransform localFacingCone;
    private RectTransform escapeShipPin;

    private readonly List<(RectTransform pin, Vector2 worldXZ)> fogGatedPins = new List<(RectTransform, Vector2)>();
    private readonly List<RectTransform> campfirePins = new List<RectTransform>();
    private readonly List<Image> campfirePinImages = new List<Image>();
    private readonly List<RectTransform> deathBagPins = new List<RectTransform>();
    private readonly List<RectTransform> coopPins = new List<RectTransform>();

    private Sprite circleSprite;
    private Sprite squareSprite;
    private Font uiFont;

    private bool isOpen = false;
    private float nextRefreshTime = 0f;
    private float nextExploreSampleTime = 0f;

    public bool IsOpen => isOpen && panelRoot != null && panelRoot.activeSelf;

    public static WorldMapUI EnsureExists()
    {
        if (Instance != null) return Instance;
        WorldMapUI existing = FindAnyObjectByType<WorldMapUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        GameObject host = GameObject.Find("Managers") ?? GameObject.Find("UIManager");
        if (host == null)
        {
            host = new GameObject("WorldMapUI_Host");
        }
        return host.AddComponent<WorldMapUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextExploreSampleTime)
        {
            nextExploreSampleTime = Time.unscaledTime + 0.25f;
            Transform localTf = ResolveLocalPlayerTransform();
            if (localTf != null && fogTex != null)
            {
                RevealFogAround(new Vector2(localTf.position.x, localTf.position.z), ExploreRevealWorldRadius);
            }
        }

        if (!IsOpen) return;
        if (Time.unscaledTime >= nextRefreshTime)
        {
            nextRefreshTime = Time.unscaledTime + 0.15f;
            RefreshDynamicPins();
        }
    }

    public void ToggleMap()
    {
        if (IsOpen) CloseMap();
        else OpenMap();
    }

    public void OpenMap()
    {
        if (DiegeticBookController.IsOpen) DiegeticBookController.Instance?.CloseBook();
        if (DiegeticBackpackController.IsOpen) DiegeticBackpackController.CloseBackpack();

        EnsureInitialized();
        if (panelRoot == null) return;

        panelRoot.SetActive(true);
        isOpen = true;
        RefreshDynamicPins();
        Transform frame = panelRoot.transform.Find("MapFrame");
        if (frame != null) AshboundUITheme.PlayPanelOpenPop(this, frame);

        EnsureHeldMapRig(active: true);
        if (Application.isPlaying) AshboundAudioManager.PlayBookSound(BookAudioKind.Open);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void CloseMap()
    {
        if (isOpen && Application.isPlaying) AshboundAudioManager.PlayBookSound(BookAudioKind.Close);
        isOpen = false;
        EnsureHeldMapRig(active: false);
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        if (UIManager.Instance == null || !UIManager.Instance.IsAnyModalOpen)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void EnsureHeldMapRig(bool active)
    {
        Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
        if (!active)
        {
            if (heldMapRigRoot != null) heldMapRigRoot.SetActive(false);
            return;
        }
        if (cam == null) return;

        if (heldMapRigRoot == null)
        {
            heldMapRigRoot = new GameObject("Diegetic_MapScroll_InHand");
            heldMapRigRoot.transform.SetParent(cam.transform, false);
            heldMapRigRoot.transform.localPosition = new Vector3(0f, -0.20f, 0.36f);

            GameObject armPref = AshboundAssetRegistry.GetPrefab("Hero_ForearmHand_3D");
            if (armPref != null)
            {
                SpawnMapHand(armPref, "LeftMapHand", new Vector3(-0.27f, -0.08f, 0.02f), Quaternion.Euler(-52f, 18f, -15f));
                SpawnMapHand(armPref, "RightMapHand", new Vector3(0.27f, -0.08f, 0.02f), Quaternion.Euler(-52f, -18f, 15f));
            }
        }
        heldMapRigRoot.transform.SetParent(cam.transform, false);
        heldMapRigRoot.SetActive(!PlayerMovement.IsThirdPersonActive);
    }

    private void SpawnMapHand(GameObject armPref, string name, Vector3 pos, Quaternion rot)
    {
        GameObject h = Instantiate(armPref, heldMapRigRoot.transform);
        h.name = name;
        h.transform.localPosition = pos;
        h.transform.localRotation = rot;
        h.transform.localScale = Vector3.one * 0.78f;
    }

    private void EnsureInitialized()
    {
        if (panelRoot != null) return;

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

        circleSprite = CreateCircleSprite(64);
        squareSprite = CreateSquareSprite();

        GameObject canvasObj = new GameObject("Ashbound_WorldMapCanvas");
        canvasObj.transform.SetParent(transform, false);
        mapCanvas = canvasObj.AddComponent<Canvas>();
        mapCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        mapCanvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        panelRoot = CreateUIObject("WorldMapPanel", canvasObj.transform);
        RectTransform rootRect = panelRoot.GetComponent<RectTransform>();
        StretchFull(rootRect);
        Image backdrop = panelRoot.AddComponent<Image>();
        backdrop.color = new Color(0.03f, 0.05f, 0.08f, 0.86f);

        // Full-Screen Aged Brass & Cartographer Parchment Frame (covers screen cleanly!)
        GameObject frameObj = CreateUIObject("MapFrame", panelRoot.transform);
        RectTransform frameRect = frameObj.GetComponent<RectTransform>();
        frameRect.sizeDelta = new Vector2(MapWidth + 92f, MapHeight + 136f);
        frameRect.anchoredPosition = Vector2.zero;
        AshboundUITheme.StyleGlassPanel(frameObj, new Color(0.08f, 0.09f, 0.12f, 0.96f), new Color(0.78f, 0.62f, 0.34f, 0.88f), 2.2f);

        // Title Bar
        CreateText("TitleText", frameObj.transform,
            new Vector2(-420f, (MapHeight + 136f) * 0.5f - 28f), new Vector2(800f, 38f),
            "ASHBOUND ARCHIPELAGO CARTOGRAPHY [M]", 24, FontStyle.Bold,
            AshboundUITheme.EmberGold, TextAnchor.MiddleLeft);

        coordsText = CreateText("CoordsText", frameObj.transform,
            new Vector2(390f, (MapHeight + 136f) * 0.5f - 22f), new Vector2(780f, 26f),
            "Pos: (0, 0)", 16, FontStyle.Bold,
            new Color(0.84f, 0.94f, 1.0f), TextAnchor.MiddleRight);

        exploredPctText = CreateText("ExploredText", frameObj.transform,
            new Vector2(390f, (MapHeight + 136f) * 0.5f - 44f), new Vector2(780f, 22f),
            "Explored: 0%", 14, FontStyle.Normal,
            new Color(0.76f, 0.82f, 0.88f), TextAnchor.MiddleRight);

        // Cartography Ocean & Terrain Viewport
        GameObject viewObj = CreateUIObject("MapViewport", frameObj.transform);
        mapViewport = viewObj.GetComponent<RectTransform>();
        mapViewport.sizeDelta = new Vector2(MapWidth, MapHeight);
        mapViewport.anchoredPosition = new Vector2(0f, 2f);
        Image oceanBg = viewObj.AddComponent<Image>();
        oceanBg.color = new Color(0.06f, 0.14f, 0.22f, 1f);
        viewObj.AddComponent<RectMask2D>();

        // 1. Live Height-Sampled Topographic Terrain Texture
        GameObject topoGo = CreateUIObject("TopographyLayer", mapViewport);
        StretchFull(topoGo.GetComponent<RectTransform>());
        topoMapImage = topoGo.AddComponent<RawImage>();
        BuildAccurateTopographyTexture();

        BuildStaticGeography();

        // 2. Persistent Fog-of-War Shroud Layer (starts unexplored!)
        GameObject fogGo = CreateUIObject("FogOfWarLayer", mapViewport);
        StretchFull(fogGo.GetComponent<RectTransform>());
        fogOverlayImage = fogGo.AddComponent<RawImage>();
        fogOverlayImage.raycastTarget = false;
        InitializeFogOfWarTexture();

        // Compass Rose overlay on top-right corner of viewport
        CreateText("CompassRose", mapViewport, new Vector2(MapWidth * 0.5f - 42f, MapHeight * 0.5f - 38f), new Vector2(68f, 68f),
            "   N\nW ✦ E\n   S", 13, FontStyle.Bold, new Color(0.92f, 0.82f, 0.55f, 0.85f), TextAnchor.MiddleCenter);

        BuildDynamicMarkerTemplates();

        // Reveal small starting landing area immediately around current player if spawned
        Transform lp = ResolveLocalPlayerTransform();
        if (lp != null) RevealFogAround(new Vector2(lp.position.x, lp.position.z), ExploreRevealWorldRadius);

        // Single-line crisp Legend Footer (zero wrapping!)
        CreateText("LegendText", frameObj.transform,
            new Vector2(0f, -(MapHeight + 136f) * 0.5f + 26f), new Vector2(MapWidth + 40f, 34f),
            "[Cyan] You   •   [Orange/Gray] Campfire   •   [Blue] Discovered Cave   •   [Purple] Death Bag   •   Walk to chart Fog   •   [M / ESC] Close",
            15, FontStyle.Bold, new Color(0.88f, 0.90f, 0.94f), TextAnchor.MiddleCenter);

        panelRoot.SetActive(false);
    }

    private void BuildAccurateTopographyTexture()
    {
        topoTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
        topoTex.filterMode = FilterMode.Bilinear;
        topoTex.wrapMode = TextureWrapMode.Clamp;

        Color32[] cols = new Color32[TexW * TexH];
        float[,] heights = new float[TexW, TexH];

        for (int py = 0; py < TexH; py++)
        {
            float v = (py + 0.5f) / TexH;
            float wz = Mathf.Lerp(WorldMinZ, WorldMaxZ, v);
            for (int px = 0; px < TexW; px++)
            {
                float u = (px + 0.5f) / TexW;
                float wx = Mathf.Lerp(WorldMinX, WorldMaxX, u);
                float gy = -4f;
                if (WorldDropHelper.TrySampleSolidGround(new Vector3(wx, 110f, wz), null, out Vector3 g))
                {
                    gy = g.y;
                }
                heights[px, py] = gy;
            }
        }

        for (int py = 0; py < TexH; py++)
        {
            float v = (py + 0.5f) / TexH;
            float wz = Mathf.Lerp(WorldMinZ, WorldMaxZ, v);
            for (int px = 0; px < TexW; px++)
            {
                float u = (px + 0.5f) / TexW;
                float wx = Mathf.Lerp(WorldMinX, WorldMaxX, u);
                float h = heights[px, py];
                float hRight = heights[Mathf.Min(TexW - 1, px + 1), py];
                float hUp = heights[px, Mathf.Min(TexH - 1, py + 1)];
                float shade = Mathf.Clamp(0.88f + (h - hRight) * 0.08f + (h - hUp) * 0.06f, 0.65f, 1.18f);

                Color c;
                if (h <= 0.45f)
                {
                    // Rich cartography sea depth
                    float shoreDist = Mathf.Clamp01((-h) / 5f);
                    c = Color.Lerp(new Color(0.14f, 0.34f, 0.46f), new Color(0.06f, 0.14f, 0.24f), shoreDist);
                }
                else if (wx >= -120f && wx <= 120f && wz >= -120f && wz <= 120f && Fish.SampleRiverVoid(new Vector3(wx, 0f, wz), out float riverWY, out _))
                {
                    // Paint crisp turquoise island river right onto the [M] World Map
                    c = new Color(0.22f, 0.66f, 0.88f);
                }
                else
                {
                    IslandBiome b = BiomeAtmosphereAndSurvival.DetermineBiome(new Vector3(wx, h, wz));
                    if (b == IslandBiome.Desert)
                    {
                        c = h < 3.5f ? new Color(0.82f, 0.68f, 0.40f) : new Color(0.76f, 0.54f, 0.30f);
                    }
                    else if (b == IslandBiome.Arctic)
                    {
                        c = h < 4.5f ? new Color(0.68f, 0.80f, 0.90f) : new Color(0.88f, 0.94f, 0.99f);
                    }
                    else if (b == IslandBiome.Volcanic)
                    {
                        c = h < 4.5f ? new Color(0.28f, 0.20f, 0.18f) : new Color(0.42f, 0.20f, 0.14f);
                    }
                    else
                    {
                        if (h < 3.4f) c = new Color(0.78f, 0.66f, 0.42f); // Warm sandy coastline
                        else if (h < 15.5f) c = new Color(0.29f, 0.50f, 0.25f); // Lush emerald meadow & forest
                        else if (h < 28f) c = new Color(0.42f, 0.40f, 0.32f); // Mountain foothills
                        else c = new Color(0.56f, 0.50f, 0.42f); // Twin Peak summits
                    }
                    // Subtle contour line every ~6m elevation
                    float contour = Mathf.Repeat(h, 6.0f);
                    if (contour < 0.45f && h > 3.0f) shade *= 0.86f;
                }
                c *= shade;
                c.a = 1f;
                cols[py * TexW + px] = c;
            }
        }
        topoTex.SetPixels32(cols);
        topoTex.Apply();
        topoMapImage.texture = topoTex;
    }

    private void InitializeFogOfWarTexture()
    {
        fogTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
        fogTex.filterMode = FilterMode.Bilinear;
        fogTex.wrapMode = TextureWrapMode.Clamp;

        fogPixels = new Color32[TexW * TexH];
        exploredMask = new bool[TexW * TexH];
        Color32 shroud = new Color32(0, 0, 0, 255);
        for (int i = 0; i < fogPixels.Length; i++)
        {
            fogPixels[i] = shroud;
            exploredMask[i] = false;
        }
        fogTex.SetPixels32(fogPixels);
        fogTex.Apply();
        fogOverlayImage.texture = fogTex;
    }

    private void RevealFogAround(Vector2 worldXZ, float worldRadius)
    {
        if (fogTex == null || fogPixels == null) return;
        float u = Mathf.InverseLerp(WorldMinX, WorldMaxX, worldXZ.x);
        float v = Mathf.InverseLerp(WorldMinZ, WorldMaxZ, worldXZ.y);
        int cx = Mathf.RoundToInt(u * (TexW - 1));
        int cy = Mathf.RoundToInt(v * (TexH - 1));
        float rxPx = worldRadius / Mathf.Max(1f, WorldMaxX - WorldMinX) * TexW;
        float ryPx = worldRadius / Mathf.Max(1f, WorldMaxZ - WorldMinZ) * TexH;
        int minX = Mathf.Max(0, Mathf.FloorToInt(cx - rxPx - 1));
        int maxX = Mathf.Min(TexW - 1, Mathf.CeilToInt(cx + rxPx + 1));
        int minY = Mathf.Max(0, Mathf.FloorToInt(cy - ryPx - 1));
        int maxY = Mathf.Min(TexH - 1, Mathf.CeilToInt(cy + ryPx + 1));

        bool dirty = false;
        for (int py = minY; py <= maxY; py++)
        {
            for (int px = minX; px <= maxX; px++)
            {
                float dx = (px - cx) / Mathf.Max(0.1f, rxPx);
                float dy = (py - cy) / Mathf.Max(0.1f, ryPx);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1.0f) continue;

                int idx = py * TexW + px;
                byte targetA = d <= 0.72f ? (byte)0 : (byte)Mathf.RoundToInt(Mathf.SmoothStep(0f, 255f, (d - 0.72f) / 0.28f));
                if (targetA < fogPixels[idx].a)
                {
                    fogPixels[idx].a = targetA;
                    if (targetA < 120) exploredMask[idx] = true;
                    dirty = true;
                }
            }
        }
        if (dirty)
        {
            fogTex.SetPixels32(fogPixels);
            fogTex.Apply();
        }
    }

    private bool IsWorldPosExplored(Vector2 worldXZ)
    {
        if (exploredMask == null) return false;
        float u = Mathf.InverseLerp(WorldMinX, WorldMaxX, worldXZ.x);
        float v = Mathf.InverseLerp(WorldMinZ, WorldMaxZ, worldXZ.y);
        int px = Mathf.Clamp(Mathf.RoundToInt(u * (TexW - 1)), 0, TexW - 1);
        int py = Mathf.Clamp(Mathf.RoundToInt(v * (TexH - 1)), 0, TexH - 1);
        return exploredMask[py * TexW + px];
    }

    private void BuildStaticGeography()
    {
        fogGatedPins.Clear();

        // Connecting Bridges (drawn progressively — only built bays appear on the map!)
        RefreshBridgeLines();

        // Cave markers (hidden inside Fog of War until player discovers them!)
        DrawCaveMarker("Cave1Marker", new Vector2(46f, -40f), "TWIN-PEAK CAVERN");
        DrawCaveMarker("Cave1BMarker", new Vector2(-22f, 54f), "BURIED HOLLOW");
        DrawCaveMarker("Cave2Marker", new Vector2(274f, 252f), "BRIMSTONE CAVE");
        DrawCaveMarker("Cave3Marker", new Vector2(-174f, 286f), "VAULT CAVE");
        DrawCaveMarker("Cave4Marker", new Vector2(336f, -172f), "OBSIDIAN CAVE");

        // Escape Ship Arctic Cove marker (gated by Fog)
        escapeShipPin = CreatePin("EscapeShipMarker", new Vector2(16f, 16f), new Color(1f, 0.82f, 0.22f, 1f), false);
        Vector2 coveXZ = new Vector2(-150f, 345f);
        escapeShipPin.anchoredPosition = WorldToMap(coveXZ);
        CreateText("EscapeShipLabel", escapeShipPin, new Vector2(0f, 16f), new Vector2(130f, 20f),
            "ESCAPE COVE", 11, FontStyle.Bold, new Color(1f, 0.88f, 0.40f), TextAnchor.MiddleCenter);
        fogGatedPins.Add((escapeShipPin, coveXZ));
    }

    private void DrawCaveMarker(string objName, Vector2 xz, string label)
    {
        RectTransform pin = CreatePin(objName, new Vector2(11f, 11f), new Color(0.32f, 0.80f, 1f, 0.96f), true);
        pin.anchoredPosition = WorldToMap(xz);
        CreateText(objName + "_Lbl", pin, new Vector2(0f, 13f), new Vector2(120f, 18f),
            label, 10, FontStyle.Bold, new Color(0.84f, 0.94f, 1f), TextAnchor.MiddleCenter);
        fogGatedPins.Add((pin, xz));
    }

    private void BuildDynamicMarkerTemplates()
    {
        // Player facing direction strip + pin
        localPlayerPin = CreatePin("LocalPlayerPin", new Vector2(16f, 16f), new Color(0.18f, 0.92f, 1f, 1f), true);

        GameObject coneObj = CreateUIObject("FacingPointer", localPlayerPin);
        localFacingCone = coneObj.GetComponent<RectTransform>();
        localFacingCone.sizeDelta = new Vector2(4f, 16f);
        localFacingCone.pivot = new Vector2(0.5f, 0f);
        localFacingCone.anchoredPosition = Vector2.zero;
        Image coneImg = coneObj.AddComponent<Image>();
        coneImg.sprite = squareSprite;
        coneImg.color = Color.white;
    }

    private void DrawIslandBlob(string name, Vector2 worldXZ, Vector2 mapSize, Color color, string label)
    {
        GameObject obj = CreateUIObject(name, mapViewport);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = mapSize;
        rt.anchoredPosition = WorldToMap(worldXZ);

        Image img = obj.AddComponent<Image>();
        img.sprite = circleSprite;
        img.color = color;

        CreateText(name + "_Label", obj.transform, Vector2.zero, new Vector2(160f, 44f),
            label, 13, FontStyle.Bold, new Color(0.08f, 0.09f, 0.10f, 0.92f), TextAnchor.MiddleCenter);
    }

    private readonly List<GameObject> dynamicBridgeLines = new List<GameObject>();

    private void RefreshBridgeLines()
    {
        for (int i = 0; i < dynamicBridgeLines.Count; i++)
        {
            if (dynamicBridgeLines[i] != null) Destroy(dynamicBridgeLines[i]);
        }
        dynamicBridgeLines.Clear();

        Color builtCol = new Color(0.72f, 0.50f, 0.25f, 0.96f);
        foreach (var site in BuildableBridgeSite.AllBridges)
        {
            if (site == null) continue;
            Vector2 sXZ = new Vector2(site.startPoint.x, site.startPoint.z);
            Vector2 eXZ = new Vector2(site.endPoint.x, site.endPoint.z);

            if (site.isCompleted || (site.totalBays > 0 && site.completedBays >= site.totalBays))
            {
                DrawBridgeLine(site.gameObject.name + "_Line", sXZ, eXZ, builtCol);
            }
            else
            {
                // Draw only the shore abutment stubs + built bays so far!
                float stubFrac = site.totalSegments > 0 ? Mathf.Clamp((float)site.shoreStubSegments / site.totalSegments, 0.08f, 0.16f) : 0.10f;
                float bayFrac = (site.totalBays > 0) ? ((float)site.completedBays / site.totalBays) * (1f - stubFrac * 2f) : 0f;
                Vector2 builtEnd = Vector2.Lerp(sXZ, eXZ, Mathf.Clamp01(stubFrac + bayFrac));
                Vector2 farStubStart = Vector2.Lerp(eXZ, sXZ, stubFrac);
                DrawBridgeLine(site.gameObject.name + "_StartBuilt", sXZ, builtEnd, builtCol);
                DrawBridgeLine(site.gameObject.name + "_EndStub", eXZ, farStubStart, builtCol);
            }
        }
    }

    private void DrawBridgeLine(string name, Vector2 startXZ, Vector2 endXZ, Color color)
    {
        Vector2 p1 = WorldToMap(startXZ);
        Vector2 p2 = WorldToMap(endXZ);
        Vector2 diff = p2 - p1;

        GameObject obj = CreateUIObject(name, mapViewport);
        if (fogOverlayImage != null)
        {
            obj.transform.SetSiblingIndex(Mathf.Max(0, fogOverlayImage.transform.GetSiblingIndex()));
        }
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = (p1 + p2) * 0.5f;
        rt.sizeDelta = new Vector2(diff.magnitude, 8f);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);

        Image img = obj.AddComponent<Image>();
        img.sprite = squareSprite;
        img.color = color;
        dynamicBridgeLines.Add(obj);
    }

    private void RefreshDynamicPins()
    {
        RefreshBridgeLines();

        // Reveal Fog around player even on manual refresh + gate landmarks cleanly by exploration
        Transform localTf = ResolveLocalPlayerTransform();
        if (localTf != null)
        {
            RevealFogAround(new Vector2(localTf.position.x, localTf.position.z), ExploreRevealWorldRadius);
        }

        for (int i = 0; i < fogGatedPins.Count; i++)
        {
            var entry = fogGatedPins[i];
            if (entry.pin != null)
            {
                entry.pin.gameObject.SetActive(IsWorldPosExplored(entry.worldXZ));
            }
        }

        if (exploredPctText != null && exploredMask != null)
        {
            int count = 0;
            for (int i = 0; i < exploredMask.Length; i++) if (exploredMask[i]) count++;
            float pct = (count * 100f) / Mathf.Max(1, exploredMask.Length);
            exploredPctText.text = $"Charted: {pct:F0}%";
        }

        // 1. Escape Ship (live if present)
        if (escapeShipPin != null && RescueShip.Instance != null)
        {
            Vector2 sXZ = new Vector2(RescueShip.Instance.transform.position.x, RescueShip.Instance.transform.position.z);
            escapeShipPin.anchoredPosition = WorldToMap(sXZ);
            escapeShipPin.gameObject.SetActive(IsWorldPosExplored(sXZ));
        }

        // 2. Local Player Pin & Accurate Ground-Checked Coords
        if (localTf != null && localPlayerPin != null)
        {
            localPlayerPin.gameObject.SetActive(true);
            localPlayerPin.anchoredPosition = WorldToMap(new Vector2(localTf.position.x, localTf.position.z));
            if (localFacingCone != null)
            {
                localFacingCone.localRotation = Quaternion.Euler(0f, 0f, -localTf.eulerAngles.y);
            }
            if (coordsText != null)
            {
                string zone = DetermineIslandLabel(localTf.position);
                coordsText.text = $"{zone}   ({localTf.position.x:F0}, {localTf.position.z:F0})";
            }
        }
        else if (localPlayerPin != null)
        {
            localPlayerPin.gameObject.SetActive(false);
        }

        // 3. Campfires
        List<Campfire> fires = Campfire.AllCampfires;
        int fireCount = fires != null ? fires.Count : 0;
        EnsurePoolSize(campfirePins, campfirePinImages, fireCount, "CampfirePin", new Vector2(12f, 12f), true);
        int activeFireIdx = 0;
        for (int i = 0; i < fireCount; i++)
        {
            Campfire cf = fires[i];
            if (cf == null) continue;
            campfirePins[activeFireIdx].gameObject.SetActive(true);
            campfirePins[activeFireIdx].anchoredPosition = WorldToMap(new Vector2(cf.transform.position.x, cf.transform.position.z));
            campfirePinImages[activeFireIdx].color = cf.isBurning
                ? new Color(1f, 0.52f, 0.12f, 1f)
                : new Color(0.55f, 0.58f, 0.62f, 0.9f);
            activeFireIdx++;
        }
        for (int i = activeFireIdx; i < campfirePins.Count; i++)
        {
            campfirePins[i].gameObject.SetActive(false);
        }

        // 4. Death Loot Bags
        DeathLootBag[] bags = FindObjectsByType<DeathLootBag>(FindObjectsInactive.Exclude);
        EnsurePoolSize(deathBagPins, null, bags.Length, "DeathBagPin", new Vector2(13f, 13f), false);
        for (int i = 0; i < bags.Length; i++)
        {
            deathBagPins[i].gameObject.SetActive(true);
            deathBagPins[i].anchoredPosition = WorldToMap(new Vector2(bags[i].transform.position.x, bags[i].transform.position.z));
            Image img = deathBagPins[i].GetComponent<Image>();
            if (img != null) img.color = new Color(0.84f, 0.34f, 0.95f, 1f);
        }
        for (int i = bags.Length; i < deathBagPins.Count; i++)
        {
            deathBagPins[i].gameObject.SetActive(false);
        }

        // 5. Co-op Teammate Pins
        NetworkPlayerSync[] netPlayers = FindObjectsByType<NetworkPlayerSync>(FindObjectsInactive.Exclude);
        int coopCount = 0;
        for (int i = 0; i < netPlayers.Length; i++)
        {
            NetworkPlayerSync np = netPlayers[i];
            if (np == null || !np.IsSpawned || np.IsOwner) continue;
            EnsurePoolSize(coopPins, null, coopCount + 1, "CoopPin", new Vector2(13f, 13f), true);
            coopPins[coopCount].gameObject.SetActive(true);
            coopPins[coopCount].anchoredPosition = WorldToMap(new Vector2(np.transform.position.x, np.transform.position.z));
            Image img = coopPins[coopCount].GetComponent<Image>();
            if (img != null) img.color = new Color(0.30f, 0.95f, 0.42f, 1f);
            coopCount++;
        }
        for (int i = coopCount; i < coopPins.Count; i++)
        {
            coopPins[i].gameObject.SetActive(false);
        }

        // Keep local player pin rendered on top
        if (localPlayerPin != null) localPlayerPin.SetAsLastSibling();
    }

    private Transform ResolveLocalPlayerTransform()
    {
        if (PlayerStats.LocalPlayer != null) return PlayerStats.LocalPlayer.transform;
        PlayerStats fallbackStats = FindAnyObjectByType<PlayerStats>();
        if (fallbackStats != null) return fallbackStats.transform;
        PlayerMovement fallbackMove = FindAnyObjectByType<PlayerMovement>();
        return fallbackMove != null ? fallbackMove.transform : null;
    }

    private string DetermineIslandLabel(Vector3 pos)
    {
        if (WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming)
        {
            return "Open Sea";
        }
        IslandBiome b = BiomeAtmosphereAndSurvival.DetermineBiome(pos);
        switch (b)
        {
            case IslandBiome.Forest: return "Home Island (Forest)";
            case IslandBiome.Desert: return "Desert Island";
            case IslandBiome.Arctic: return "Arctic Island";
            case IslandBiome.Volcanic: return "Obsidian Atoll";
        }
        if (WorldDropHelper.TrySampleSolidGround(pos, null, out Vector3 g) && g.y > 0.35f)
        {
            if (pos.x < 120f && pos.z < 175f) return "Home Island Shore";
            return "Island Shore";
        }
        return "Open Sea / Bridge";
    }

    private Vector2 WorldToMap(Vector2 worldXZ)
    {
        float u = Mathf.InverseLerp(WorldMinX, WorldMaxX, worldXZ.x);
        float v = Mathf.InverseLerp(WorldMinZ, WorldMaxZ, worldXZ.y);
        return new Vector2((u - 0.5f) * MapWidth, (v - 0.5f) * MapHeight);
    }

    private void EnsurePoolSize(List<RectTransform> pool, List<Image> imagePool, int required,
        string prefix, Vector2 size, bool circle)
    {
        while (pool.Count < required)
        {
            RectTransform rt = CreatePin($"{prefix}_{pool.Count}", size, Color.white, circle);
            pool.Add(rt);
            if (imagePool != null)
            {
                imagePool.Add(rt.GetComponent<Image>());
            }
        }
    }

    private RectTransform CreatePin(string name, Vector2 size, Color color, bool circle)
    {
        GameObject obj = CreateUIObject(name, mapViewport);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.sprite = circle ? circleSprite : squareSprite;
        img.color = color;
        return rt;
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private Text CreateText(string name, Transform parent, Vector2 anchoredPos, Vector2 size,
        string content, int fontSize, FontStyle style, Color color, TextAnchor alignment)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Text t = obj.AddComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = alignment;
        t.raycastTarget = false;
        return t;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Sprite CreateCircleSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;
        float rSq = r * r;
        Vector2 center = new Vector2(r - 0.5f, r - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dSq = (new Vector2(x, y) - center).sqrMagnitude;
                float alpha = dSq <= rSq ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateSquareSprite()
    {
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
    }
}
