using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Modern AAA Survival Live-Diorama Main Menu Controller for Ashbound:
/// - Atmospheric twilight cove peninsula surrounded by ocean, distant island silhouette,
///   shipwreck hull debris, ferns, lantern post, boulders, multi-flame campfire & drifting embers.
/// - Green Hell / Sons of the Forest inspired translucent left gradient scrim + sleek tactical typography.
/// - Integrated Expedition Mode Selector (Story / Survival No-Hints / Hardcore),
///   Interactive 3D Survivor Customizer (portrait zoom + gear & swatch highlights),
///   Settings (Volume, Sensitivity, FOV, Graphics Quality), and Co-op (LAN + Unity Relay).
/// </summary>
public class AshboundMainMenuController : MonoBehaviour
{
    private const string PrefHeldGear = "Ashbound_PreviewGear";

    private static readonly string[] ShowcaseGearIds = { "stone_axe", "iron_pickaxe", "wooden_spear", "torch" };
    private static readonly string[] ShowcaseGearNames = { "Stone Axe", "Iron Pickaxe", "Wooden Spear", "Torch" };

    [Header("Orbiting Dusk Camera & Fire FX")]
    public Transform orbitFocus;
    public Camera menuCamera;
    public Light campfireFlickerLight;
    public float orbitRadius = 6.2f;
    public float orbitHeight = 2.05f;
    public float orbitSpeedDeg = 4.0f;

    [Header("Gameplay Target Scene")]
    public string gameplaySceneName = "SampleScene";

    private Font uiFont;
    private Sprite gradientScrimSprite;

    private GameObject leftNavRoot;
    private GameObject mainNavButtonsGroup;
    private GameObject playModeButtonsGroup;
    private GameObject joinPanel;
    private GameObject settingsPanel;
    private GameObject hostPanel;
    private GameObject characterPanel;

    private PlayerCharacterCustomizer heroPreview;
    private Vector3 heroBaseWorldPos;
    private float heroManualYawOffset = 0f;
    private Text hairStyleLabel;
    private Text heldGearLabel;
    private int editHair, editHairCol, editEyeCol, editSkin, editOutfit, editGearIdx;

    private readonly List<Button> hairSwatchBtns = new List<Button>();
    private readonly List<Button> eyeSwatchBtns = new List<Button>();
    private readonly List<Button> skinSwatchBtns = new List<Button>();
    private readonly List<Button> outfitSwatchBtns = new List<Button>();

    private InputField joinInputField;
    private Text statusText;
    private Text modeSummaryText;
    private Button storyCardBtn;
    private Button survivalCardBtn;
    private Button hardcoreCardBtn;
    private Text hostModeLabel;
    private AshboundSettingsPanelUI settingsPanelUI;
    private bool isBusy = false;

    private void Start()
    {
        Time.timeScale = 1f;
        AshboundInput.EnsureInitialized();
        if (Application.isPlaying)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            AshboundInput.ApplyAudioAndVideoRuntime();
            EnsureNetworkBridge();
        }

        EnsureEventSystem();
        DecorateMainMenuCove();
        SpawnHeroShowcase();
        BuildMainMenuUI();
        RefreshModeSelectionUI();
        PositionMenuCamera(instant: true);

        if (Application.isPlaying)
        {
            AshboundAutoUpdater updater = AshboundAutoUpdater.EnsureCreated();
            updater.OnStatusChanged += RefreshUpdateWidgetUI;
            updater.CheckForUpdates();
            RefreshUpdateWidgetUI();
        }
    }

    private void OnDestroy()
    {
        if (AshboundAutoUpdater.Instance != null)
            AshboundAutoUpdater.Instance.OnStatusChanged -= RefreshUpdateWidgetUI;
    }

    private void Update()
    {
        if (Application.isPlaying && characterPanel != null && characterPanel.activeSelf && heroPreview != null)
        {
            if (Input.GetMouseButton(0) && Input.mousePosition.x > Screen.width * 0.36f &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                heroManualYawOffset -= Input.GetAxis("Mouse X") * 7.5f;
            }
            heroPreview.transform.rotation = Quaternion.Euler(0f, 198f + heroManualYawOffset, 0f);
            heroPreview.transform.localScale = Vector3.one * 1.16f;
        }
        else if (heroPreview != null)
        {
            heroPreview.transform.localScale = Vector3.one;
        }

        PositionMenuCamera(instant: !Application.isPlaying);

        if (campfireFlickerLight != null)
        {
            float flicker = Application.isPlaying ? Mathf.PerlinNoise(Time.time * 5.2f, 0.3f) * 1.35f : 0.7f;
            campfireFlickerLight.intensity = 3.8f + flicker;
        }
    }

    private void PositionMenuCamera(bool instant)
    {
        if (menuCamera == null) menuCamera = Camera.main;
        if (menuCamera == null) return;

        menuCamera.usePhysicalProperties = false;
        menuCamera.fieldOfView = 50f;

        Vector3 focus = orbitFocus != null ? orbitFocus.position : Vector3.zero;
        Vector3 desiredPos;
        Vector3 desiredLook;

        if (characterPanel != null && characterPanel.activeSelf && heroPreview != null)
        {
            // Character stands enlarged cleanly on the RIGHT side while customizer sits cleanly on the LEFT
            Vector3 hp = heroPreview.transform.position;
            Vector3 viewForward = Quaternion.Euler(0f, 18f, 0f) * Vector3.forward;
            Vector3 viewRight = Quaternion.Euler(0f, 18f, 0f) * Vector3.right;
            desiredPos = hp + viewForward * 2.38f - viewRight * 0.62f + Vector3.up * 1.24f;
            desiredLook = hp - viewRight * 0.56f + Vector3.up * 1.04f;
        }
        else
        {
            // Golden-ratio diorama framing: left third holds clean scrim UI, right two-thirds frame Hero, Fire, Wreck & Island 1 Forest
            float swayRad = Application.isPlaying ? Mathf.Sin(Time.time * 0.24f) * 0.22f : 0f;
            float baseAngle = 2.08f + swayRad;
            desiredPos = focus + new Vector3(Mathf.Cos(baseAngle) * 7.0f, 2.38f, Mathf.Sin(baseAngle) * 7.0f);
            desiredLook = focus + new Vector3(-0.35f, 1.25f, -0.55f);
        }

        if (instant)
        {
            menuCamera.transform.position = desiredPos;
            menuCamera.transform.LookAt(desiredLook);
        }
        else
        {
            float t = Mathf.Clamp01(Time.deltaTime * 4.5f);
            menuCamera.transform.position = Vector3.Lerp(menuCamera.transform.position, desiredPos, t);
            Quaternion targetRot = Quaternion.LookRotation((desiredLook - menuCamera.transform.position).normalized, Vector3.up);
            menuCamera.transform.rotation = Quaternion.Slerp(menuCamera.transform.rotation, targetRot, t);
        }
    }

    private void EnsureNetworkBridge()
    {
        if (NetworkGameBridge.Instance == null)
        {
            GameObject bridgeGo = new GameObject("NetworkGameBridge");
            bridgeGo.AddComponent<NetworkGameBridge>();
        }
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    private void DecorateMainMenuCove()
    {
        if (GameObject.Find("Ashbound_MenuCoveDecor") != null) return;

        // Hide crude starter scene placeholders
        string[] crudeNames =
        {
            "PalmTrunk", "PalmCrown", "BeachBoulderR", "BeachBoulderL",
            "DriftwoodBench", "FlameCore", "FireLogA", "FireLogB"
        };
        foreach (string n in crudeNames)
        {
            GameObject go = GameObject.Find(n);
            if (go != null) go.SetActive(false);
        }

        GameObject decorRoot = new GameObject("Ashbound_MenuCoveDecor");
        Vector3 fireCenter = orbitFocus != null ? orbitFocus.position : Vector3.zero;
        GameObject beachFire = GameObject.Find("BeachCampfire");
        if (beachFire != null) fireCenter = beachFire.transform.position;

        float beachTopY = 0.40f;
        GameObject beachCove = GameObject.Find("BeachCove");
        if (beachCove != null)
        {
            Renderer br = beachCove.GetComponent<Renderer>();
            if (br != null) beachTopY = br.bounds.max.y;
        }
        fireCenter.y = beachTopY;

        if (beachFire != null)
        {
            foreach (MeshRenderer r in beachFire.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r != null) r.enabled = false;
            }
        }

        // Atmospheric twilight lighting & horizon fog
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.20f, 0.24f, 0.32f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.08f, 0.12f, 0.18f, 1f);
        RenderSettings.fogDensity = 0.011f;

        if (menuCamera == null) menuCamera = Camera.main;
        if (menuCamera != null)
        {
            menuCamera.backgroundColor = new Color(0.06f, 0.10f, 0.16f, 1f);
        }

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        // 1. Dark ocean water surrounding the Island 1 coastal camp
        GameObject ocean = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ocean.name = "Menu_OceanPlane";
        ocean.transform.SetParent(decorRoot.transform, false);
        ocean.transform.position = new Vector3(fireCenter.x, beachTopY - 0.30f, fireCenter.z);
        ocean.transform.localScale = new Vector3(70f, 1f, 70f);
        DestroySafeCollider(ocean);
        Material oceanMat = new Material(urpLit) { color = new Color(0.03f, 0.08f, 0.14f) };
        oceanMat.SetFloat("_Smoothness", 0.78f);
        ocean.GetComponent<Renderer>().sharedMaterial = oceanMat;

        // 1b. Flush grassy meadow mound behind camp (Unity Cylinder height is 2*scale.y -> top sits cleanly flush at grassTopY!)
        float grassTopY = beachTopY + 0.02f;
        Vector3 terraceCenter = fireCenter + new Vector3(-1.2f, grassTopY - 0.72f, -9.2f);
        GameObject grassTerrace = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        grassTerrace.name = "Menu_ForestTerrace";
        grassTerrace.transform.SetParent(decorRoot.transform, false);
        grassTerrace.transform.position = terraceCenter;
        grassTerrace.transform.localScale = new Vector3(30f, 0.72f, 17f);
        DestroySafeCollider(grassTerrace);
        Material grassGroundMat = new Material(urpLit) { color = new Color(0.24f, 0.31f, 0.13f) };
        grassGroundMat.SetFloat("_Smoothness", 0.04f);
        grassTerrace.GetComponent<Renderer>().sharedMaterial = grassGroundMat;

        System.Func<Vector3, float> sampleDioramaY = (Vector3 p) =>
        {
            float dx = (p.x - terraceCenter.x) / 14.5f;
            float dz = (p.z - terraceCenter.z) / 8.2f;
            return (dx * dx + dz * dz <= 1f) ? grassTopY : beachTopY;
        };

        // 2. Distant misty archipelago island ridge on the horizon
        BuildDistantHorizonIsland(decorRoot.transform, fireCenter + new Vector3(44f, beachTopY - 1.2f, -48f), urpLit);

        // 3. Sculpted Campfire + Matching In-Game Rich Volumetric Flames, Embers & Woodsmoke
        GameObject cfPrefab = AshboundAssetRegistry.GetPrefab("Campfire_Burning_Model");
        if (cfPrefab != null)
        {
            GameObject cf = Instantiate(cfPrefab, decorRoot.transform);
            cf.name = "Menu_SculptedCampfire";
            cf.transform.position = fireCenter + Vector3.up * 0.02f;
            cf.transform.localScale = Vector3.one * 1.22f;
        }
        BuildMenuFireFlames(decorRoot.transform, fireCenter, urpLit);

        // 4. Authentic Island 1 Camp Props & Environment (strictly grounded flush to surface — zero sinking!)
        SpawnCoveProp(decorRoot.transform, "Shipwreck_Debris_3D", fireCenter + new Vector3(5.0f, 0f, -3.5f), 218f, 1.08f, groundY: sampleDioramaY(fireCenter + new Vector3(5.0f, 0f, -3.5f)) - 0.04f);
        SpawnCoveProp(decorRoot.transform, "Bridge_Lantern_3D", fireCenter + new Vector3(2.9f, 0f, -2.4f), 28f, 0.95f, groundY: sampleDioramaY(fireCenter + new Vector3(2.9f, 0f, -2.4f)));
        SpawnCoveProp(decorRoot.transform, "Furnace_Station_Prefab", fireCenter + new Vector3(-3.0f, 0f, -3.4f), 32f, 0.65f, groundY: sampleDioramaY(fireCenter + new Vector3(-3.0f, 0f, -3.4f)));
        SpawnCoveProp(decorRoot.transform, "Barrel_Prefab", fireCenter + new Vector3(3.1f, 0f, -1.6f), 14f, 0.78f, groundY: sampleDioramaY(fireCenter + new Vector3(3.1f, 0f, -1.6f)));
        SpawnCoveProp(decorRoot.transform, "Storage_Chest_Prefab", fireCenter + new Vector3(3.8f, 0f, -0.4f), -52f, 0.50f, groundY: sampleDioramaY(fireCenter + new Vector3(3.8f, 0f, -0.4f)));
        SpawnCoveProp(decorRoot.transform, "Drying_Rack_Prefab", fireCenter + new Vector3(-4.4f, 0f, -4.9f), 40f, 0.78f, groundY: sampleDioramaY(fireCenter + new Vector3(-4.4f, 0f, -4.9f)));

        // Actual Island 1 Oak & Pine Trees grounded flush on grass terrace, with apples tucked inside leaf canopy!
        SpawnCoveProp(decorRoot.transform, "Tree_Zone1_Prefab", fireCenter + new Vector3(-6.8f, 0f, -9.8f), 28f, 0.68f, stripApples: true, groundY: grassTopY);
        SpawnCoveProp(decorRoot.transform, "Tree_Zone2_Prefab", fireCenter + new Vector3(-9.5f, 0f, -5.8f), 115f, 0.72f, stripApples: true, groundY: grassTopY);
        SpawnCoveProp(decorRoot.transform, "Tree_Zone2_Prefab", fireCenter + new Vector3(2.6f, 0f, -10.8f), 195f, 0.72f, stripApples: true, groundY: grassTopY);
        SpawnCoveProp(decorRoot.transform, "Tree_Zone1_Prefab", fireCenter + new Vector3(-1.4f, 0f, -11.5f), 74f, 0.68f, stripApples: true, groundY: grassTopY);
        SpawnCoveProp(decorRoot.transform, "Tree_Zone2_Prefab", fireCenter + new Vector3(7.4f, 0f, -8.4f), 45f, 0.70f, stripApples: true, groundY: grassTopY);

        SpawnCoveProp(decorRoot.transform, "Rock_Boulder_Prefab", fireCenter + new Vector3(-5.5f, 0f, -5.4f), 42f, 0.78f, groundY: grassTopY - 0.04f);
        SpawnCoveProp(decorRoot.transform, "Ground_Rock1_Prefab", fireCenter + new Vector3(4.5f, 0f, -6.0f), 160f, 0.78f, groundY: grassTopY - 0.04f);
        SpawnCoveProp(decorRoot.transform, "Rock_Boulder_Prefab", fireCenter + new Vector3(-7.4f, 0f, 1.4f), 110f, 0.65f, groundY: beachTopY - 0.04f);

        SpawnCoveProp(decorRoot.transform, "BerryBush_Prefab", fireCenter + new Vector3(-2.1f, 0f, -5.4f), 85f, 0.92f, groundY: grassTopY);
        SpawnCoveProp(decorRoot.transform, "BerryBush_Prefab", fireCenter + new Vector3(1.2f, 0f, -6.0f), 195f, 0.88f, groundY: grassTopY);

        // Real Island 1 Grass Tufts perched cleanly on grass terrace top
        string[] grassKeys = { "grass1", "grass2", "grass3" };
        Vector3[] grassOffsets = {
            new(-1.3f, 0f, -4.0f), new(2.4f, 0f, -4.0f), new(-3.5f, 0f, -4.2f),
            new(0.2f, 0f, -4.8f), new(-0.8f, 0f, -6.0f), new(3.3f, 0f, -5.0f),
            new(-4.8f, 0f, -3.8f), new(1.8f, 0f, -6.8f)
        };
        for (int i = 0; i < grassOffsets.Length; i++)
        {
            Vector3 gp = fireCenter + grassOffsets[i];
            SpawnCoveProp(decorRoot.transform, grassKeys[i % grassKeys.Length], gp, i * 57f, 0.95f + (i % 3) * 0.12f, groundY: sampleDioramaY(gp));
        }

        // Peaceful Island 1 Wildlife standing squarely ON TOP of ground (exact lowest-renderer bounds grounded!)
        Vector3 sheepPos = fireCenter + new Vector3(-3.1f, 0f, -6.5f);
        SpawnCoveWildlife(decorRoot.transform, "Creature_Sheep_3D", sheepPos, 125f, 0.86f, sampleDioramaY(sheepPos));
        Vector3 chickenPos = fireCenter + new Vector3(0.4f, 0f, -1.9f);
        SpawnCoveWildlife(decorRoot.transform, "Chicken_Prefab1", chickenPos, 220f, 1.0f, sampleDioramaY(chickenPos));
        Vector3 rabbitPos = fireCenter + new Vector3(-1.3f, 0f, -4.3f);
        SpawnCoveWildlife(decorRoot.transform, "Creature_Rabbit_3D", rabbitPos, 55f, 0.72f, sampleDioramaY(rabbitPos));
        Vector3 deerPos = fireCenter + new Vector3(4.0f, 0f, -8.2f);
        SpawnCoveWildlife(decorRoot.transform, "Creature_Deer_3D", deerPos, 205f, 0.92f, sampleDioramaY(deerPos));

        if (campfireFlickerLight != null)
        {
            campfireFlickerLight.color = new Color(1.0f, 0.56f, 0.22f);
            campfireFlickerLight.intensity = 4.2f;
            campfireFlickerLight.range = 16f;
        }
    }

    private static void BuildDistantHorizonIsland(Transform parent, Vector3 pos, Shader shader)
    {
        GameObject silhouette = new GameObject("Menu_DistantIsland");
        silhouette.transform.SetParent(parent, false);
        silhouette.transform.position = pos;

        Material darkSil = new Material(shader) { color = new Color(0.05f, 0.08f, 0.12f) };
        darkSil.SetFloat("_Smoothness", 0.05f);

        Vector3[] offsets = { Vector3.zero, new Vector3(-7f, -0.5f, 2f), new Vector3(8f, -0.8f, -1f) };
        Vector3[] scales = { new Vector3(16f, 7.5f, 12f), new Vector3(11f, 4.5f, 9f), new Vector3(13f, 5.2f, 10f) };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject peak = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            peak.transform.SetParent(silhouette.transform, false);
            peak.transform.localPosition = offsets[i];
            peak.transform.localScale = scales[i];
            DestroySafeCollider(peak);
            peak.GetComponent<Renderer>().sharedMaterial = darkSil;
        }
    }

    private static void BuildMenuEmbers(Transform parent, Vector3 pos)
    {
        GameObject emberGo = new GameObject("Menu_CampfireEmbers");
        emberGo.transform.SetParent(parent, false);
        emberGo.transform.position = pos;

        ParticleSystem ps = emberGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.065f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.62f, 0.18f), new Color(1.0f, 0.88f, 0.35f));
        main.maxParticles = 32;
        main.gravityModifier = -0.14f;

        var emission = ps.emission;
        emission.rateOverTime = 11f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.25f;

        ParticleSystemRenderer pr = emberGo.GetComponent<ParticleSystemRenderer>();
        Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        if (pShader != null && pr != null)
        {
            Material pMat = new Material(pShader) { color = new Color(1.0f, 0.72f, 0.24f, 1f) };
            pr.sharedMaterial = pMat;
        }
    }

    private static void SpawnCoveProp(Transform parent, string key, Vector3 pos, float yaw, float scale, bool stripApples = false, float? groundY = null)
    {
        GameObject pref = AshboundAssetRegistry.GetPrefab(key);
        if (pref == null) return;
        GameObject go = Instantiate(pref, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = false;
        }
        if (stripApples)
        {
            foreach (AppleInteractable apple in go.GetComponentsInChildren<AppleInteractable>(true))
            {
                if (apple != null) apple.gameObject.SetActive(false);
            }
        }
        if (groundY.HasValue) GroundObjectFlushToY(go, groundY.Value);
    }

    private static void SpawnCoveWildlife(Transform parent, string key, Vector3 pos, float yaw, float scale, float? groundY = null)
    {
        GameObject pref = AshboundAssetRegistry.GetPrefab(key);
        if (pref == null) return;
        GameObject go = Instantiate(pref, parent);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        go.transform.localScale = Vector3.one * scale;
        foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
        if (groundY.HasValue) GroundObjectFlushToY(go, groundY.Value);
    }

    private static void GroundObjectFlushToY(GameObject go, float surfaceY)
    {
        if (go == null) return;
        Physics.SyncTransforms();
        float minY = float.MaxValue;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (r is ParticleSystemRenderer) continue;
            if (r.GetComponentInParent<AppleInteractable>() != null) continue;
            if (r.bounds.min.y < minY) minY = r.bounds.min.y;
        }
        if (minY < float.MaxValue * 0.5f)
        {
            go.transform.position += Vector3.up * (surfaceY - minY);
        }
    }

    private static void BuildMenuFireFlames(Transform parent, Vector3 fireCenter, Shader sh)
    {
        Campfire.CreateStyledFlameCluster(parent, fireCenter + Vector3.up * 0.14f, out _, out _);
    }

    private static void DestroySafeCollider(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col == null) return;
        if (Application.isPlaying) Destroy(col);
        else DestroyImmediate(col);
    }

    private void BuildMainMenuUI()
    {
        GameObject existing = GameObject.Find("Ashbound_MainMenuCanvas");
        if (existing != null) return;

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);

        GameObject canvasObj = new GameObject("Ashbound_MainMenuCanvas");
        Canvas c = canvasObj.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = canvasObj.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // 1. Seamless Modern Left Gradient Scrim (fades smoothly into twilight cove instead of boxed card!)
        GameObject scrim = new GameObject("LeftGradientScrim", typeof(RectTransform), typeof(Image));
        scrim.transform.SetParent(canvasObj.transform, false);
        RectTransform sRt = scrim.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0f, 0f);
        sRt.anchorMax = new Vector2(0f, 1f);
        sRt.pivot = new Vector2(0f, 0.5f);
        sRt.anchoredPosition = Vector2.zero;
        sRt.sizeDelta = new Vector2(680f, 0f);
        Image scrimImg = scrim.GetComponent<Image>();
        scrimImg.sprite = GetOrCreateHorizontalScrimSprite();
        scrimImg.color = Color.white;
        scrimImg.raycastTarget = false;

        // 2. Top-Right Archipelago Version / Build Pill
        GameObject topPill = CreatePanel("TopBuildPill", canvasObj.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-215f, -44f), new Vector2(360f, 36f), new Color(0.04f, 0.06f, 0.08f, 0.72f));
        CreateText("PillTxt", topPill.transform, Vector2.zero, new Vector2(340f, 30f),
            "4 BIOME ISLANDS  •  SOLO & CO-OP", 12, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleCenter);

        // 3. Clean Floating Left Navigation Anchor
        leftNavRoot = new GameObject("LeftNavigationRoot", typeof(RectTransform));
        leftNavRoot.transform.SetParent(canvasObj.transform, false);
        RectTransform lRt = leftNavRoot.GetComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0f, 0.5f);
        lRt.anchorMax = new Vector2(0f, 0.5f);
        lRt.anchoredPosition = new Vector2(265f, 0f);
        lRt.sizeDelta = new Vector2(440f, 940f);

        // Bold Modern Title Block (zero redundant MODE: pill or control hints footer!)
        CreateText("Title", leftNavRoot.transform, new Vector2(0f, 385f), new Vector2(420f, 76f),
            "A S H B O U N D", 48, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);
        CreateText("Subtitle", leftNavRoot.transform, new Vector2(0f, 336f), new Vector2(420f, 28f),
            "SURVIVE THE ARCHIPELAGO  •  GUARD THE FLAME", 13, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleLeft);

        GameObject edgeRule = new GameObject("TopEmberRule", typeof(RectTransform), typeof(Image));
        edgeRule.transform.SetParent(leftNavRoot.transform, false);
        RectTransform erRt = edgeRule.GetComponent<RectTransform>();
        erRt.anchoredPosition = new Vector2(-46f, 314f);
        erRt.sizeDelta = new Vector2(328f, 2f);
        edgeRule.GetComponent<Image>().color = AshboundUITheme.EmberGold;
        edgeRule.GetComponent<Image>().raycastTarget = false;

        // Primary Menu List (hidden when Play -> Mode list or left subpanel opens)
        mainNavButtonsGroup = new GameObject("MainNavButtonsGroup", typeof(RectTransform));
        mainNavButtonsGroup.transform.SetParent(leftNavRoot.transform, false);
        RectTransform mRt = mainNavButtonsGroup.GetComponent<RectTransform>();
        mRt.anchorMin = Vector2.zero; mRt.anchorMax = Vector2.one;
        mRt.offsetMin = Vector2.zero; mRt.offsetMax = Vector2.zero;

        bool hasSave = AshboundSaveSystem.HasSaveFile();
        if (hasSave)
        {
            string summary = AshboundSaveSystem.GetSaveSummaryText();
            string contLabel = string.IsNullOrEmpty(summary) ? "Continue" : $"Continue ({summary})";
            CreateSeamlessNavButton("ContinueBtn", mainNavButtonsGroup.transform, new Vector2(0f, 224f), contLabel,
                AshboundUITheme.EmeraldOk, OnContinueSavedClicked);
        }

        float yTop = hasSave ? 160f : 200f;
        float step = hasSave ? 58f : 66f;
        CreateSeamlessNavButton("PlaySoloBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop), "Play",
            AshboundUITheme.EmberFlame, () => ShowPlayModeInline(true));
        CreateSeamlessNavButton("HostCoopBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop - step), "Host Co-op",
            AshboundUITheme.FrostCyan, () => ToggleSubPanel(hostPanel));
        CreateSeamlessNavButton("JoinRoomBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop - step * 2f), "Join Co-op",
            AshboundUITheme.EmeraldOk, () => ToggleSubPanel(joinPanel));
        CreateSeamlessNavButton("CustomizeHeroBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop - step * 3f), "Character",
            AshboundUITheme.EmberGold, () => ToggleSubPanel(characterPanel));
        CreateSeamlessNavButton("SettingsBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop - step * 4f), "Settings",
            AshboundUITheme.TextPrimary, () => ToggleSubPanel(settingsPanel));
        CreateSeamlessNavButton("QuitBtn", mainNavButtonsGroup.transform, new Vector2(0f, yTop - step * 5f), "Exit",
            AshboundUITheme.CrimsonDanger, OnQuitClicked);

        // In-place Play Mode Selection List (Story | Survival | Hardcore | Back) on the left — zero right popup!
        playModeButtonsGroup = new GameObject("PlayModeButtonsGroup", typeof(RectTransform));
        playModeButtonsGroup.transform.SetParent(leftNavRoot.transform, false);
        RectTransform pRt = playModeButtonsGroup.GetComponent<RectTransform>();
        pRt.anchorMin = Vector2.zero; pRt.anchorMax = Vector2.one;
        pRt.offsetMin = Vector2.zero; pRt.offsetMax = Vector2.zero;

        CreateText("SelectModeHdr", playModeButtonsGroup.transform, new Vector2(0f, 242f), new Vector2(400f, 30f),
            "CHOOSE MODE", 15, FontStyle.Bold, AshboundUITheme.FrostCyan, TextAnchor.MiddleLeft);
        storyCardBtn = CreateSeamlessNavButton("StoryModeNavBtn", playModeButtonsGroup.transform, new Vector2(0f, 178f),
            "Story  —  Guided Narrative", AshboundUITheme.EmberGold, () => { SelectMode(AshboundGameMode.Story); OnPlaySoloClicked(); });
        survivalCardBtn = CreateSeamlessNavButton("SurvivalModeNavBtn", playModeButtonsGroup.transform, new Vector2(0f, 108f),
            "Survival  —  Pure Open World", AshboundUITheme.FrostCyan, () => { SelectMode(AshboundGameMode.Survival); OnPlaySoloClicked(); });
        hardcoreCardBtn = CreateSeamlessNavButton("HardcoreModeNavBtn", playModeButtonsGroup.transform, new Vector2(0f, 38f),
            "Hardcore  —  Lethal Challenge", AshboundUITheme.CrimsonDanger, () => { SelectMode(AshboundGameMode.Hardcore); OnPlaySoloClicked(); });
        CreateSeamlessNavButton("PlayModeBackBtn", playModeButtonsGroup.transform, new Vector2(0f, -44f),
            "Back", AshboundUITheme.TextMuted, () => ShowPlayModeInline(false));
        playModeButtonsGroup.SetActive(false);

        statusText = CreateText("StatusText", leftNavRoot.transform, new Vector2(0f, -340f), new Vector2(440f, 48f),
            "Ready.", 14, FontStyle.Bold, AshboundUITheme.FrostCyan, TextAnchor.UpperLeft);

        BuildHostPanel(canvasObj.transform);
        BuildJoinPanel(canvasObj.transform);
        BuildCharacterCustomizerPanel(canvasObj.transform);
        BuildSettingsPanel(canvasObj.transform);
    }

    private void ShowPlayModeInline(bool showModes)
    {
        if (mainNavButtonsGroup != null) mainNavButtonsGroup.SetActive(!showModes);
        if (playModeButtonsGroup != null) playModeButtonsGroup.SetActive(showModes);
    }

    private void RefreshUpdateWidgetUI()
    {
        if (settingsPanelUI != null) settingsPanelUI.RefreshUpdaterSection();
    }

    private Sprite GetOrCreateHorizontalScrimSprite()
    {
        if (gradientScrimSprite != null) return gradientScrimSprite;
        int w = 128;
        Texture2D tex = new Texture2D(w, 2, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int x = 0; x < w; x++)
        {
            float t = (float)x / (w - 1);
            float alpha = Mathf.Pow(1f - t, 1.55f) * 0.90f;
            Color col = new Color(0.03f, 0.04f, 0.055f, alpha);
            tex.SetPixel(x, 0, col);
            tex.SetPixel(x, 1, col);
        }
        tex.Apply();
        gradientScrimSprite = Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f));
        return gradientScrimSprite;
    }

    public void OpenPlayModePanelForInspection()
    {
        ToggleSubPanel(null);
        ShowPlayModeInline(true);
        RefreshModeSelectionUI();
    }

    public void OpenCharacterPanelForInspection()
    {
        ToggleSubPanel(characterPanel);
        RefreshCharacterSwatchHighlights();
        PositionMenuCamera(instant: true);
    }

    public void OpenSettingsPanelForInspection()
    {
        ToggleSubPanel(settingsPanel);
        if (settingsPanelUI != null) settingsPanelUI.RefreshAllValues();
    }

    private void SelectMode(AshboundGameMode mode)
    {
        AshboundGameModeManager.CurrentMode = mode;
        RefreshModeSelectionUI();
        SetStatus($"Mode set to {AshboundGameModeManager.ModeDisplayName}");
    }

    private void RefreshModeSelectionUI()
    {
        if (hostModeLabel != null)
            hostModeLabel.text = $"Mode: {AshboundGameModeManager.ModeDisplayName}";
    }

    private static void TintModeCard(Button btn, bool selected, Color accent)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = selected
                ? new Color(accent.r * 0.24f + 0.08f, accent.g * 0.24f + 0.08f, accent.b * 0.24f + 0.08f, 0.96f)
                : new Color(0.08f, 0.09f, 0.11f, 0.86f);
        }
        Outline ol = btn.GetComponent<Outline>();
        if (ol != null)
        {
            ol.effectColor = selected ? accent : new Color(0.28f, 0.31f, 0.30f, 0.45f);
            ol.effectDistance = selected ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
        }
    }

    private void SpawnHeroShowcase()
    {
        if (GameObject.Find("Menu_HeroShowcase") != null) return;
        Vector3 focus = orbitFocus != null ? orbitFocus.position : Vector3.zero;
        GameObject beachCove = GameObject.Find("BeachCove");
        float beachTopY = 0.40f;
        if (beachCove != null)
        {
            Renderer br = beachCove.GetComponent<Renderer>();
            if (br != null) beachTopY = br.bounds.max.y;
        }

        editGearIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefHeldGear, 0), 0, ShowcaseGearIds.Length - 1);

        GameObject heroGo = new GameObject("Menu_HeroShowcase");
        Vector3 heroPos = new Vector3(focus.x + 1.55f, beachTopY + 0.03f, focus.z - 0.55f);
        heroGo.transform.position = heroPos;
        heroGo.transform.LookAt(new Vector3(focus.x - 1.2f, heroPos.y, focus.z + 2.8f));
        heroPreview = heroGo.AddComponent<PlayerCharacterCustomizer>();
        heroPreview.isMenuPreview = true;
        heroPreview.heldItemId = ShowcaseGearIds[editGearIdx];
    }

    private void BuildCharacterCustomizerPanel(Transform parent)
    {
        editHair = PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefHairStyle, 0);
        editHairCol = PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefHairColor, 0);
        editEyeCol = PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefEyeColor, 0);
        editSkin = PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefSkinTone, 1);
        editOutfit = PlayerPrefs.GetInt(PlayerCharacterCustomizer.PrefOutfitColor, 0);
        editGearIdx = Mathf.Clamp(PlayerPrefs.GetInt(PrefHeldGear, 0), 0, ShowcaseGearIds.Length - 1);

        // Anchor Character Customizer cleanly on the LEFT while Character stands enlarged on the RIGHT with 360° orbit!
        characterPanel = CreatePanel("CharacterCustomizerPanel", parent, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(290f, 0f), new Vector2(510f, 700f), AshboundUITheme.PanelGlass);
        AshboundUITheme.StyleGlassPanel(characterPanel, new Color(0.04f, 0.05f, 0.07f, 0.92f), AshboundUITheme.BorderGold, 1.6f);

        CreateText("CharTitle", characterPanel.transform, new Vector2(0f, 314f), new Vector2(460f, 38f),
            "SURVIVOR APPEARANCE", 21, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleCenter);

        CreateText("HairLbl", characterPanel.transform, new Vector2(-135f, 256f), new Vector2(150f, 28f),
            "Hair Style", 15, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);
        CreateMenuButton("HairPrev", characterPanel.transform, new Vector2(-18f, 256f), "<", new Color(0.16f, 0.19f, 0.24f),
            () => { editHair = (editHair - 1 + PlayerCharacterCustomizer.HairStyleNames.Length) % PlayerCharacterCustomizer.HairStyleNames.Length; ApplyPreviewEdits(); }, 46f, 36f);
        hairStyleLabel = CreateText("HairVal", characterPanel.transform, new Vector2(92f, 256f), new Vector2(150f, 32f),
            PlayerCharacterCustomizer.HairStyleNames[Mathf.Clamp(editHair, 0, PlayerCharacterCustomizer.HairStyleNames.Length - 1)],
            15, FontStyle.Bold, AshboundUITheme.FrostCyan, TextAnchor.MiddleCenter);
        CreateMenuButton("HairNext", characterPanel.transform, new Vector2(202f, 256f), ">", new Color(0.16f, 0.19f, 0.24f),
            () => { editHair = (editHair + 1) % PlayerCharacterCustomizer.HairStyleNames.Length; ApplyPreviewEdits(); }, 46f, 36f);

        BuildSwatchRow(characterPanel.transform, "Hair Color", 188f, PlayerCharacterCustomizer.HairColors, hairSwatchBtns, i => { editHairCol = i; ApplyPreviewEdits(); });
        BuildSwatchRow(characterPanel.transform, "Eye Color", 112f, PlayerCharacterCustomizer.EyeColors, eyeSwatchBtns, i => { editEyeCol = i; ApplyPreviewEdits(); });
        BuildSwatchRow(characterPanel.transform, "Skin Tone", 36f, PlayerCharacterCustomizer.SkinTones, skinSwatchBtns, i => { editSkin = i; ApplyPreviewEdits(); });
        BuildSwatchRow(characterPanel.transform, "Outfit Accent", -40f, PlayerCharacterCustomizer.OutfitColors, outfitSwatchBtns, i => { editOutfit = i; ApplyPreviewEdits(); });

        // Showcase Held Tool Selector
        CreateText("GearLbl", characterPanel.transform, new Vector2(-135f, -122f), new Vector2(150f, 28f),
            "Field Gear", 15, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);
        CreateMenuButton("GearPrev", characterPanel.transform, new Vector2(-18f, -122f), "<", new Color(0.16f, 0.19f, 0.24f),
            () => { editGearIdx = (editGearIdx - 1 + ShowcaseGearIds.Length) % ShowcaseGearIds.Length; ApplyPreviewEdits(); }, 46f, 36f);
        heldGearLabel = CreateText("GearVal", characterPanel.transform, new Vector2(92f, -122f), new Vector2(150f, 32f),
            ShowcaseGearNames[editGearIdx], 14, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleCenter);
        CreateMenuButton("GearNext", characterPanel.transform, new Vector2(202f, -122f), ">", new Color(0.16f, 0.19f, 0.24f),
            () => { editGearIdx = (editGearIdx + 1) % ShowcaseGearIds.Length; ApplyPreviewEdits(); }, 46f, 36f);

        // 360-degree Turn Controls (+ Drag anywhere on the right 3D Survivor!)
        CreateMenuButton("RotateHeroL", characterPanel.transform, new Vector2(-132f, -182f), "< Turn Left", new Color(0.14f, 0.18f, 0.24f),
            () => { heroManualYawOffset -= 45f; }, 140f, 34f, pill: true);
        CreateText("TurnHint", characterPanel.transform, new Vector2(0f, -182f), new Vector2(118f, 30f),
            "Drag 360°", 12, FontStyle.Italic, AshboundUITheme.TextMuted, TextAnchor.MiddleCenter);
        CreateMenuButton("RotateHeroR", characterPanel.transform, new Vector2(132f, -182f), "Turn Right >", new Color(0.14f, 0.18f, 0.24f),
            () => { heroManualYawOffset += 45f; }, 140f, 34f, pill: true);

        CreateTacticalButton("RandomHeroBtn", characterPanel.transform, new Vector2(-108f, -264f), "Random",
            AshboundUITheme.FrostCyan, () =>
            {
                editHair = Random.Range(0, PlayerCharacterCustomizer.HairStyleNames.Length);
                editHairCol = Random.Range(0, PlayerCharacterCustomizer.HairColors.Length);
                editEyeCol = Random.Range(0, PlayerCharacterCustomizer.EyeColors.Length);
                editSkin = Random.Range(0, PlayerCharacterCustomizer.SkinTones.Length);
                editOutfit = Random.Range(0, PlayerCharacterCustomizer.OutfitColors.Length);
                editGearIdx = Random.Range(0, ShowcaseGearIds.Length);
                ApplyPreviewEdits();
            }, 204f, 50f);

        CreateTacticalButton("SaveHeroBtn", characterPanel.transform, new Vector2(114f, -264f), "Back / Save",
            AshboundUITheme.EmeraldOk, () => { ApplyPreviewEdits(); ToggleSubPanel(null); }, 214f, 50f);

        RefreshCharacterSwatchHighlights();
        characterPanel.SetActive(false);
    }

    private void BuildSwatchRow(Transform parent, string title, float y, Color[] palette, List<Button> list, System.Action<int> onPick)
    {
        list.Clear();
        CreateText(title + "_Lbl", parent, new Vector2(0f, y + 25f), new Vector2(440f, 24f),
            title, 14, FontStyle.Bold, AshboundUITheme.TextMuted, TextAnchor.MiddleLeft);
        float startX = -182f;
        float step = 62f;
        for (int i = 0; i < palette.Length; i++)
        {
            int captured = i;
            Button btn = CreateMenuButton($"{title}_Sw{i}", parent, new Vector2(startX + i * step, y - 7f), "",
                palette[i], () => onPick(captured), 48f, 34f, pill: true);
            list.Add(btn);
        }
    }

    private void RefreshCharacterSwatchHighlights()
    {
        HighlightSwatchList(hairSwatchBtns, editHairCol);
        HighlightSwatchList(eyeSwatchBtns, editEyeCol);
        HighlightSwatchList(skinSwatchBtns, editSkin);
        HighlightSwatchList(outfitSwatchBtns, editOutfit);
    }

    private static void HighlightSwatchList(List<Button> btns, int selectedIdx)
    {
        for (int i = 0; i < btns.Count; i++)
        {
            if (btns[i] == null) continue;
            Outline ol = btns[i].GetComponent<Outline>();
            if (ol == null) ol = btns[i].gameObject.AddComponent<Outline>();
            bool active = (i == selectedIdx);
            ol.effectColor = active ? AshboundUITheme.EmberGold : new Color(0.22f, 0.24f, 0.26f, 0.55f);
            ol.effectDistance = active ? new Vector2(2.6f, -2.6f) : new Vector2(1f, -1f);
        }
    }

    private void ApplyPreviewEdits()
    {
        PlayerCharacterCustomizer.SaveLocalPreferences(editHair, editHairCol, editEyeCol, editSkin, editOutfit);
        PlayerPrefs.SetInt(PrefHeldGear, editGearIdx);
        PlayerPrefs.Save();

        if (hairStyleLabel != null)
        {
            hairStyleLabel.text = PlayerCharacterCustomizer.HairStyleNames[editHair];
        }
        if (heldGearLabel != null)
        {
            heldGearLabel.text = ShowcaseGearNames[editGearIdx];
        }
        if (heroPreview != null)
        {
            heroPreview.heldItemId = ShowcaseGearIds[editGearIdx];
            heroPreview.RefreshFromPlayerPrefs();
        }
        RefreshCharacterSwatchHighlights();
        SetStatus("Survivor appearance updated & saved.");
    }

    private void BuildHostPanel(Transform parent)
    {
        hostPanel = CreatePanel("HostCoopPanel", parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-330f, 0f), new Vector2(490f, 390f), AshboundUITheme.PanelGlass);
        AshboundUITheme.StyleGlassPanel(hostPanel, new Color(0.04f, 0.05f, 0.07f, 0.92f), AshboundUITheme.BorderGold, 1.6f);

        CreateText("HostTitle", hostPanel.transform, new Vector2(0f, 148f), new Vector2(430f, 38f),
            "HOST CO-OP SESSION (MAX 4)", 20, FontStyle.Bold, AshboundUITheme.EmberGold, TextAnchor.MiddleCenter);

        hostModeLabel = CreateText("HostModeVal", hostPanel.transform, new Vector2(-65f, 96f), new Vector2(250f, 30f),
            $"Mode: {AshboundGameModeManager.ModeDisplayName}", 15, FontStyle.Bold, AshboundUITheme.FrostCyan, TextAnchor.MiddleLeft);
        CreateTacticalButton("CycleHostModeBtn", hostPanel.transform, new Vector2(130f, 96f), "SWITCH",
            AshboundUITheme.EmberGold, () =>
            {
                int next = ((int)AshboundGameModeManager.CurrentMode + 1) % 3;
                SelectMode((AshboundGameMode)next);
            }, 130f, 36f);

        CreateTacticalButton("HostLanBtn", hostPanel.transform, new Vector2(0f, 24f), "HOST LAN (PORT 7777)",
            AshboundUITheme.FrostCyan, OnHostLanClicked, 400f, 52f);
        CreateTacticalButton("HostRelayBtn", hostPanel.transform, new Vector2(0f, -44f), "HOST ONLINE RELAY",
            AshboundUITheme.EmeraldOk, OnHostRelayClicked, 400f, 52f);
        CreateTacticalButton("CloseHostBtn", hostPanel.transform, new Vector2(0f, -128f), "BACK",
            AshboundUITheme.TextMuted, () => ToggleSubPanel(null), 185f, 44f);

        hostPanel.SetActive(false);
    }

    private void BuildJoinPanel(Transform parent)
    {
        joinPanel = CreatePanel("JoinRoomPanel", parent, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-330f, 0f), new Vector2(490f, 360f), AshboundUITheme.PanelGlass);
        AshboundUITheme.StyleGlassPanel(joinPanel, new Color(0.04f, 0.05f, 0.07f, 0.92f), AshboundUITheme.BorderGold, 1.6f);

        CreateText("JoinTitle", joinPanel.transform, new Vector2(0f, 134f), new Vector2(430f, 38f),
            "JOIN CO-OP SESSION", 20, FontStyle.Bold, AshboundUITheme.EmeraldOk, TextAnchor.MiddleCenter);

        joinInputField = CreateInputField(joinPanel.transform, new Vector2(0f, 60f), "Enter Join Code or LAN IP (127.0.0.1)");

        CreateTacticalButton("JoinLanBtn", joinPanel.transform, new Vector2(0f, -12f), "JOIN LAN IP",
            AshboundUITheme.FrostCyan, OnJoinLanClicked, 400f, 50f);
        CreateTacticalButton("JoinRelayBtn", joinPanel.transform, new Vector2(0f, -78f), "JOIN BY RELAY CODE",
            AshboundUITheme.EmeraldOk, OnJoinRelayClicked, 400f, 50f);
        CreateTacticalButton("CloseJoinBtn", joinPanel.transform, new Vector2(0f, -140f), "BACK",
            AshboundUITheme.TextMuted, () => ToggleSubPanel(null), 185f, 40f);

        joinPanel.SetActive(false);
    }

    private void BuildSettingsPanel(Transform parent)
    {
        settingsPanelUI = AshboundSettingsPanelUI.AttachOrCreate(parent, centeredModal: false, onClose: () => ToggleSubPanel(null));
        settingsPanel = settingsPanelUI.gameObject;
        settingsPanel.SetActive(false);
    }

    private void ToggleSubPanel(GameObject target)
    {
        bool willOpen = target != null && !target.activeSelf;
        if (hostPanel != null) hostPanel.SetActive(false);
        if (joinPanel != null) joinPanel.SetActive(false);
        if (characterPanel != null) characterPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (target != null && willOpen)
        {
            target.SetActive(true);
            heroManualYawOffset = 0f;
        }

        // Hide left navigation list whenever a left-anchored panel (Character / Settings / Host / Join) is open
        bool hideLeftNav = (characterPanel != null && characterPanel.activeSelf) ||
                           (settingsPanel != null && settingsPanel.activeSelf);
        if (leftNavRoot != null) leftNavRoot.SetActive(!hideLeftNav);
    }

    public void OnPlaySoloClicked()
    {
        if (isBusy) return;
        isBusy = true;
        AshboundSaveSystem.PendingLoadSave = false;
        SetStatus($"Launching {AshboundGameModeManager.ModeDisplayName}...");
        NetworkGameBridge.Instance?.StartSoloOffline();
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OnContinueSavedClicked()
    {
        if (isBusy || !AshboundSaveSystem.HasSaveFile()) return;
        isBusy = true;
        AshboundSaveSystem.PendingLoadSave = true;
        SetStatus("Loading saved expedition...");
        NetworkGameBridge.Instance?.StartSoloOffline();
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void OnHostLanClicked()
    {
        if (isBusy) return;
        isBusy = true;
        SetStatus("Starting LAN Host...");
        if (NetworkGameBridge.Instance != null && NetworkGameBridge.Instance.StartLanHost())
        {
            LoadGameplayNetworkScene();
        }
        else
        {
            isBusy = false;
            SetStatus("LAN Host failed — try Play Solo or check Port 7777.");
        }
    }

    public async void OnHostRelayClicked()
    {
        if (isBusy || NetworkGameBridge.Instance == null) return;
        isBusy = true;
        SetStatus("Creating Unity Relay Session...");
        string code = await NetworkGameBridge.Instance.HostRelaySessionAsync();
        if (!string.IsNullOrEmpty(code))
        {
            SetStatus($"Hosted! Room Code: {code}");
            await Task.Delay(350);
            LoadGameplayNetworkScene();
        }
        else
        {
            isBusy = false;
            SetStatus("Relay host unavailable (check Unity Services/Network).");
        }
    }

    public void OnJoinLanClicked()
    {
        if (isBusy || NetworkGameBridge.Instance == null) return;
        string ip = joinInputField != null && !string.IsNullOrWhiteSpace(joinInputField.text) ? joinInputField.text : "127.0.0.1";
        SetStatus($"Connecting to LAN {ip}...");
        NetworkGameBridge.Instance.JoinLanClient(ip);
    }

    public async void OnJoinRelayClicked()
    {
        if (isBusy || NetworkGameBridge.Instance == null) return;
        string code = joinInputField != null ? joinInputField.text : "";
        isBusy = true;
        SetStatus($"Joining Relay Code {code}...");
        bool ok = await NetworkGameBridge.Instance.JoinRelaySessionByCodeAsync(code);
        if (!ok)
        {
            isBusy = false;
            SetStatus("Join failed — verify room code.");
        }
    }

    private void LoadGameplayNetworkScene()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.LoadScene(gameplaySceneName, LoadSceneMode.Single);
        }
        else
        {
            SceneManager.LoadScene(gameplaySceneName);
        }
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
    }

    // --- UI Factories ---
    private GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        go.AddComponent<Image>();
        AshboundUITheme.StyleGlassPanel(go, color, AshboundUITheme.BorderSubtle, 1.4f);
        return go;
    }

    private Text CreateText(string name, Transform parent, Vector2 anchoredPos, Vector2 size,
        string content, int fontSize, FontStyle style, Color color, TextAnchor align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        Shadow sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
        sh.effectDistance = new Vector2(1.2f, -1.2f);
        return t;
    }

    private Button CreateSeamlessNavButton(string name, Transform parent, Vector2 pos, string label, Color accentColor,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400f, 52f);

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.06f, 0.08f, 0.25f);

        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); onClick?.Invoke(); });
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.65f, 1.65f, 1.65f, 1f);
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        btn.colors = cb;

        GameObject bar = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(go.transform, false);
        RectTransform bRt = bar.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0f, 0.14f);
        bRt.anchorMax = new Vector2(0f, 0.86f);
        bRt.pivot = new Vector2(0f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(4f, 0f);
        Image bi = bar.GetComponent<Image>();
        bi.color = accentColor;
        bi.raycastTarget = false;

        CreateText("Lbl", go.transform, new Vector2(12f, 0f), new Vector2(360f, 48f),
            label, 19, FontStyle.Bold, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);
        return btn;
    }

    private Button CreateTacticalButton(string name, Transform parent, Vector2 pos, string label, Color accentColor,
        UnityEngine.Events.UnityAction onClick, float width = 380f, float height = 52f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, height);

        go.AddComponent<Image>();
        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); onClick?.Invoke(); });

        TextAnchor align = width >= 300f ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
        Vector2 txtPos = width >= 300f ? new Vector2(14f, 0f) : Vector2.zero;
        CreateText("Lbl", go.transform, txtPos, new Vector2(width - 28f, height),
            label, 16, FontStyle.Bold, AshboundUITheme.TextPrimary, align);
        AshboundUITheme.StyleTacticalMenuButton(btn, accentColor);
        return btn;
    }

    private Button CreateModeCardButton(string name, Transform parent, Vector2 pos, string title, string desc,
        Color accentColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(500f, 86f);

        go.AddComponent<Image>();
        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); onClick?.Invoke(); });

        Text titleTxt = CreateText("CardTitle", go.transform, new Vector2(16f, 16f), new Vector2(460f, 28f),
            title, 19, FontStyle.Bold, accentColor, TextAnchor.MiddleLeft);
        Text descTxt = CreateText("CardDesc", go.transform, new Vector2(16f, -15f), new Vector2(460f, 28f),
            desc, 14, FontStyle.Normal, AshboundUITheme.TextPrimary, TextAnchor.MiddleLeft);

        AshboundUITheme.StyleTacticalMenuButton(btn, accentColor);
        titleTxt.color = accentColor;
        descTxt.color = new Color(0.76f, 0.78f, 0.80f, 0.95f);
        return btn;
    }

    private InputField CreateInputField(Transform parent, Vector2 pos, string placeholder)
    {
        GameObject go = new GameObject("InputField", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(400f, 46f);
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.10f, 0.12f, 0.15f, 1f);

        Text txt = CreateText("Text", go.transform, Vector2.zero, new Vector2(376f, 38f), "", 16, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
        Text ph = CreateText("Placeholder", go.transform, Vector2.zero, new Vector2(376f, 38f), placeholder, 14, FontStyle.Italic, AshboundUITheme.TextMuted, TextAnchor.MiddleLeft);

        InputField field = go.AddComponent<InputField>();
        field.textComponent = txt;
        field.placeholder = ph;
        return field;
    }

    private Button CreateMenuButton(string name, Transform parent, Vector2 pos, string label, Color bgColor,
        UnityEngine.Events.UnityAction onClick, float width = 360f, float height = 56f, bool pill = false)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(width, height);

        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(() => { AshboundAudioManager.PlayUIClick(); onClick?.Invoke(); });

        if (!string.IsNullOrEmpty(label))
        {
            CreateText("Lbl", go.transform, Vector2.zero, new Vector2(width - 10f, height),
                label, 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        }
        AshboundUITheme.StyleModernButton(btn, bgColor, pill: pill);
        return btn;
    }

    private Slider CreateSlider(Transform parent, Vector2 pos, float min, float max, float val,
        UnityEngine.Events.UnityAction<float> onChanged)
    {
        GameObject go = new GameObject("Slider", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(205f, 18f);
        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.16f, 0.18f, 0.22f, 1f);

        GameObject fill = CreatePanel("Fill", go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, AshboundUITheme.EmberGold);
        Slider s = go.AddComponent<Slider>();
        s.fillRect = fill.GetComponent<RectTransform>();
        s.minValue = min;
        s.maxValue = max;
        s.value = val;
        s.onValueChanged.AddListener(onChanged);
        return s;
    }
}
