using UnityEngine;

public class WaterHazard : MonoBehaviour
{
    public static WaterHazard Instance { get; private set; }

    [Header("Water Height Reference")]
    [Tooltip("Transform representing the water plane. If null, uses this gameObject's transform.")]
    public Transform waterSurfaceTransform;
    public float waterSurfaceY = 0f;

    [Header("Depth Thresholds (Meters)")]
    [Tooltip("Depth up to which the player is safely wading in shallow shore water.")]
    public float shallowMaxDepth = 0.95f;

    [Tooltip("Water depth at or beyond which the player begins swimming.")]
    public float swimStartDepth = 1.05f;

    [Tooltip("How deep the player's feet sit below waterSurfaceY while swimming on the surface.")]
    public float swimBodySubmersion = 0.95f;

    [Header("Swimming Stamina & Exhaustion Drowning")]
    public float swimTreadStaminaPerSec = 3.0f;
    public float swimMoveStaminaPerSec = 8.5f;
    public float swimSprintStaminaPerSec = 14.0f;
    public float exhaustionGraceSeconds = 1.0f;
    public float drownDamagePerSecond = 14f;

    private float exhaustedTimer = 0f;
    private bool isPlayerInDeepWater = false;
    private bool isPlayerInShallowWater = false;
    private bool isPlayerSwimming = false;
    private bool showingWaterWarning = false;

    private GameObject playerObj;
    private PlayerStats playerStats;
    private PlayerMovement playerMovement;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (waterSurfaceTransform == null)
        {
            waterSurfaceTransform = transform;
        }

        playerStats = Object.FindAnyObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            playerObj = playerStats.gameObject;
            playerMovement = playerObj.GetComponent<PlayerMovement>();
        }

        EnsureVisibleOceanSurface();
    }

    public void RebuildOceanSurfaceForCaves()
    {
        EnsureVisibleOceanSurface();
    }

    private void EnsureVisibleOceanSurface()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu") return;

        // Find exact River_Mat material so ocean shares the exact same crisp turquoise-blue river look
        Material riverMat = null;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (r == null || r.sharedMaterial == null) continue;
            string matName = r.sharedMaterial.name.ToLowerInvariant();
            string goName = r.gameObject.name.ToLowerInvariant();
            if (matName.Contains("river_mat") || (goName == "river" || goName == "water" || goName == "river_water"))
            {
                riverMat = r.sharedMaterial;
                break;
            }
        }

        // Build crisp translucent turquoise-blue ocean surface material modeled after River_Mat
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Color oceanTint = new Color(0.20f, 0.64f, 0.88f, 0.84f);
        if (riverMat != null && riverMat.HasProperty("_BaseColor"))
        {
            Color rc = riverMat.GetColor("_BaseColor");
            oceanTint = new Color(rc.r, rc.g, rc.b, 0.84f);
        }
        Material oceanMat = new Material(sh) { name = "Ashbound_OceanMatchedRiver_Mat" };
        oceanMat.color = oceanTint;
        if (oceanMat.HasProperty("_BaseColor")) oceanMat.SetColor("_BaseColor", oceanTint);
        oceanMat.SetFloat("_Surface", 1f);
        oceanMat.SetFloat("_Smoothness", 0.52f);
        oceanMat.SetFloat("_Metallic", 0.0f);
        oceanMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        oceanMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        oceanMat.SetFloat("_ZWrite", 0f);
        oceanMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        oceanMat.renderQueue = 3000;

        // Opaque deep-teal seabed beneath the ocean — subdivided & excludes dry subterranean caves so caves NEVER show seabed planes!
        Material floorMat = new Material(sh) { name = "Ashbound_OceanSeabed_Mat" };
        Color deepBlueBed = new Color(0.05f, 0.28f, 0.44f, 1f);
        floorMat.color = deepBlueBed;
        if (floorMat.HasProperty("_BaseColor")) floorMat.SetColor("_BaseColor", deepBlueBed);
        floorMat.SetFloat("_Smoothness", 0.05f);

        GameObject seabed = GameObject.Find("Archipelago_Ocean_Floor");
        if (seabed == null)
        {
            seabed = new GameObject("Archipelago_Ocean_Floor", typeof(MeshFilter), typeof(MeshRenderer));
            seabed.transform.position = new Vector3(80f, waterSurfaceY - 4.5f, 80f);
        }
        MeshFilter sbmf = seabed.GetComponent<MeshFilter>() ?? seabed.AddComponent<MeshFilter>();
        sbmf.sharedMesh = BuildCaveCutoutOceanMesh(1450f, 120, new Vector2(80f, 80f));
        Renderer sr = seabed.GetComponent<Renderer>() ?? seabed.AddComponent<MeshRenderer>();
        sr.sharedMaterial = floorMat;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Fix sunken Ocean_DeepWater_Hazard plane if it sits below waterSurfaceY (-3.24m)
        GameObject deepWater = GameObject.Find("Ocean_DeepWater_Hazard");
        if (deepWater != null)
        {
            Vector3 p = deepWater.transform.position;
            if (p.y < waterSurfaceY - 0.1f)
            {
                deepWater.transform.position = new Vector3(p.x, waterSurfaceY, p.z);
            }
            Renderer dr = deepWater.GetComponent<Renderer>();
            if (dr != null)
            {
                dr.enabled = false; // Avoid Z-fighting with Archipelago_Ocean_Surface right underneath
            }
        }

        // Ensure a wide archipelago-spanning visible ocean surface matching River_Mat — strictly excluded inside dry inland caves!
        GameObject existingOcean = GameObject.Find("Archipelago_Ocean_Surface");
        if (existingOcean == null)
        {
            existingOcean = new GameObject("Archipelago_Ocean_Surface", typeof(MeshFilter), typeof(MeshRenderer));
            existingOcean.transform.position = new Vector3(80f, waterSurfaceY - 0.02f, 80f);
        }
        else
        {
            Collider col = existingOcean.GetComponent<Collider>();
            if (col != null) Destroy(col);
            existingOcean.transform.localScale = Vector3.one;
            existingOcean.transform.position = new Vector3(80f, waterSurfaceY - 0.02f, 80f);
        }
        MeshFilter omf = existingOcean.GetComponent<MeshFilter>() ?? existingOcean.AddComponent<MeshFilter>();
        omf.sharedMesh = BuildCaveCutoutOceanMesh(1400f, 120, new Vector2(80f, 80f));
        Renderer mr = existingOcean.GetComponent<Renderer>() ?? existingOcean.AddComponent<MeshRenderer>();
        mr.sharedMaterial = oceanMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static Mesh BuildCaveCutoutOceanMesh(float totalSize, int gridCells, Vector2 centerXZ)
    {
        float half = totalSize * 0.5f;
        float step = totalSize / gridCells;
        int stride = gridCells + 1;
        var verts = new Vector3[stride * stride];
        var uvs = new Vector2[stride * stride];
        var tris = new System.Collections.Generic.List<int>(gridCells * gridCells * 6);

        for (int z = 0; z <= gridCells; z++)
        {
            float lz = -half + z * step;
            for (int x = 0; x <= gridCells; x++)
            {
                float lx = -half + x * step;
                int idx = z * stride + x;
                verts[idx] = new Vector3(lx, 0f, lz);
                uvs[idx] = new Vector2((float)x / gridCells, (float)z / gridCells);
            }
        }

        for (int z = 0; z < gridCells; z++)
        {
            float wz = centerXZ.y - half + (z + 0.5f) * step;
            for (int x = 0; x < gridCells; x++)
            {
                float wx = centerXZ.x - half + (x + 0.5f) * step;
                if (SeamlessCaveSystem.IsPointUnderCaveFootprintXZ(wx, wz, step * 0.48f))
                    continue;

                int i0 = z * stride + x;
                int i1 = i0 + 1;
                int i2 = i0 + stride;
                int i3 = i2 + 1;
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
            }
        }

        Mesh m = new Mesh { name = "Ashbound_OceanCutoutMesh" };
        if (verts.Length > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.vertices = verts;
        m.uv = uvs;
        m.triangles = tris.ToArray();
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    void Update()
    {
        if (waterSurfaceTransform != null)
        {
            waterSurfaceY = waterSurfaceTransform.position.y;
        }

        if (playerObj == null)
        {
            playerStats = Object.FindAnyObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerObj = playerStats.gameObject;
                playerMovement = playerObj.GetComponent<PlayerMovement>();
            }
            return;
        }

        CheckPlayerSubmersion();
    }

    private void CheckPlayerSubmersion()
    {
        if (playerStats == null || !playerStats.gameObject.activeInHierarchy)
        {
            playerStats = PlayerStats.LocalPlayer ?? Object.FindAnyObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerObj = playerStats.gameObject;
                playerMovement = playerObj.GetComponent<PlayerMovement>();
            }
        }

        if (playerObj == null || playerStats == null) return;
        if (!NetworkGameBridge.IsLocalOwner(playerObj)) return;

        // If player is dead, clear swimming flags
        if (playerStats.lifeState == PlayerLifeState.Dead)
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater) ExitWater();
            return;
        }

        float playerFeetY = playerObj.transform.position.y;
        float surfaceY = SampleWaterSurfaceHeightAt(playerObj.transform.position);
        ActiveWaterSurfaceY = surfaceY;

        // Inside a sealed dry subterranean cave (never flooded!)
        if (SeamlessCaveSystem.IsInsideSubterraneanCave(playerObj.transform.position))
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater)
            {
                ExitWater();
            }
            return;
        }

        // Standing on dry land, bridge, ship, cave, or safely wading in shallow shore water
        if (IsPlayerOnSafeGroundOrShallowShore(playerObj.transform.position, surfaceY, out float seabedDepth))
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater)
            {
                ExitWater();
            }
            if (seabedDepth > 0.05f && seabedDepth < swimStartDepth)
            {
                isPlayerInShallowWater = true;
            }
            return;
        }

        float submersion = surfaceY - playerFeetY;

        // Hysteresis so player exits swimming smoothly when walking back onto shore
        float enterDepth = isPlayerSwimming ? (swimStartDepth - 0.22f) : swimStartDepth;
        if (submersion <= 0.05f || (seabedDepth >= 0f && seabedDepth < enterDepth))
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater)
            {
                ExitWater();
            }
            return;
        }

        // Deep water: Swimming enabled!
        isPlayerInShallowWater = false;
        isPlayerInDeepWater = true;
        isPlayerSwimming = true;

        Vector2 mv = AshboundInput.GetMoveVector();
        bool isActivelySwimming = mv.sqrMagnitude > 0.01f;
        bool isSprintSwim = isActivelySwimming && AshboundInput.IsSprintActive(true);

        float staminaDrain = isSprintSwim
            ? swimSprintStaminaPerSec
            : (isActivelySwimming ? swimMoveStaminaPerSec : swimTreadStaminaPerSec);

        if (playerStats.currentStamina > 0.5f)
        {
            exhaustedTimer = 0f;
            playerStats.ConsumeStamina(staminaDrain * Time.deltaTime);

            if (playerStats.currentStamina <= playerStats.maxStamina * 0.25f)
            {
                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("🏊 Low Stamina! Swim back to shore!");
                }
            }
            else if (showingWaterWarning)
            {
                showingWaterWarning = false;
                if (UIManager.Instance != null) UIManager.Instance.HideInteractionPrompt();
            }
        }
        else
        {
            // Out of stamina in deep water -> drowning damage starts!
            exhaustedTimer += Time.deltaTime;
            if (exhaustedTimer >= exhaustionGraceSeconds)
            {
                if (playerStats.lifeState == PlayerLifeState.Alive)
                {
                    playerStats.ApplyEnvironmentalDamage(drownDamagePerSecond * Time.deltaTime, "Deep Water Drowning");
                }
                else if (playerStats.lifeState == PlayerLifeState.Downed)
                {
                    playerStats.BecomeDead("Deep Water Drowning");
                }

                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("🌊 EXHAUSTED & DROWNING! Return to shore!");
                }
            }
            else
            {
                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("⚠️ Out of Stamina! Get to shallow water!");
                }
            }
        }
    }

    private float SampleWaterSurfaceHeightAt(Vector3 playerPos)
    {
        float bestY = waterSurfaceY;
        Ray ray = new Ray(new Vector3(playerPos.x, Mathf.Max(playerPos.y + 4.5f, 40f), playerPos.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 90f, ~0, QueryTriggerInteraction.Collide);
        int waterLayer = LayerMask.NameToLayer("Water");

        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.transform.root == playerObj.transform.root) continue;
            string n = h.collider.name.ToLowerInvariant();
            bool isWaterSurface = (waterLayer >= 0 && h.collider.gameObject.layer == waterLayer) ||
                                  n.Contains("river") || n.Contains("stream") || n.Contains("lake") ||
                                  n.Contains("pond") || n.Contains("ocean") || n.Contains("water_plane") || n.Contains("waterplane");
            if (!isWaterSurface) continue;
            if (h.point.y > bestY && h.point.y <= playerPos.y + 3.2f)
            {
                bestY = h.point.y;
            }
        }
        return bestY;
    }

    private bool IsPlayerOnSafeGroundOrShallowShore(Vector3 playerPos, float activeSurfaceY, out float seabedDepth)
    {
        seabedDepth = -1f;
        Ray ray = new Ray(playerPos + Vector3.up * 0.6f, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 25f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.transform.root == playerObj.transform.root) continue;

            string hitName = hit.collider.name.ToLower();
            string rootName = hit.collider.transform.root.name.ToLower();
            int waterLayer = LayerMask.NameToLayer("Water");
            bool isWaterPlane = (waterLayer >= 0 && hit.collider.gameObject.layer == waterLayer) ||
                                hitName.Contains("ocean") || hitName.Contains("water_plane") ||
                                hitName.Contains("waterplane") || hitName.Contains("hazard") ||
                                hitName.Contains("river") || hitName.Contains("stream") ||
                                hitName.Contains("pond") || hitName.Contains("lake");
            if (isWaterPlane) continue;

            // Bridges, ships, buildables, and non-flooded cave floors above active water are solid platforms
            bool isPlatform = hit.collider.GetComponentInParent<RescueShip>() != null ||
                              hit.collider.GetComponentInParent<BuildableStructure>() != null ||
                              hitName.Contains("bridge") || hitName.Contains("deck") ||
                              hitName.Contains("ship") || hitName.Contains("cave") ||
                              rootName.Contains("bridge");

            if (isPlatform && hit.distance <= 1.8f && (activeSurfaceY - hit.point.y) < swimStartDepth)
            {
                return true;
            }

            // Sample terrain / riverbed / rock height relative to local water surface
            seabedDepth = activeSurfaceY - hit.point.y;
            float safeLimit = isPlayerSwimming ? (shallowMaxDepth - 0.15f) : shallowMaxDepth;
            return seabedDepth <= safeLimit;
        }
        return false;
    }

    private void ExitWater()
    {
        isPlayerInShallowWater = false;
        isPlayerInDeepWater = false;
        isPlayerSwimming = false;
        exhaustedTimer = 0f;
        if (showingWaterWarning && UIManager.Instance != null)
        {
            UIManager.Instance.HideInteractionPrompt();
        }
        showingWaterWarning = false;
    }

    public bool IsInDeepWater => isPlayerInDeepWater;
    public bool IsInShallowWater => isPlayerInShallowWater;
    public bool IsSwimming => isPlayerSwimming;
    public float ActiveWaterSurfaceY { get; private set; } = 0f;
}
