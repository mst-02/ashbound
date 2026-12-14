using UnityEngine;

/// <summary>
/// Handles building placement mode:
/// - Shows a transparent ghost preview of the structure
/// - Player moves it around with mouse look
/// - R key or scroll wheel rotates the ghost
/// - Left click places the structure frame
/// - Right click / Escape / B cancels placement
/// - The placed frame requires resources delivered via [E] before it becomes functional
/// </summary>
public class BuildingPlacement : MonoBehaviour
{
    public static BuildingPlacement Instance { get; private set; }

    [Header("Placement Settings")]
    public float maxPlacementDistance = 10f;
    public float groundOffset = 0.05f;
    public float rotationStep = 45f;
    public LayerMask groundMask = ~0;
    public Material ghostValidMat;
    public Material ghostInvalidMat;

    [Header("References")]
    public Camera playerCamera;

    // State
    private bool isPlacing = false;
    public bool IsPlacing => isPlacing;
    private BuildableData currentBuildable;
    private GameObject ghostObject;
    private bool isValidPosition = false;
    private bool hitIsObstacle = false;
    private float ghostYRotation = 0f;
    private float ghostBottomOffset = 0f; // Distance from pivot to bottom of object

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
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        // Create ghost materials if not assigned
        if (ghostValidMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            ghostValidMat = new Material(shader);
            ghostValidMat.color = new Color(0.2f, 0.8f, 0.4f, 0.35f);
            SetMaterialTransparent(ghostValidMat);
        }

        if (ghostInvalidMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            ghostInvalidMat = new Material(shader);
            ghostInvalidMat.color = new Color(0.9f, 0.2f, 0.2f, 0.35f);
            SetMaterialTransparent(ghostInvalidMat);
        }
    }

    void Update()
    {
        if (!isPlacing) return;

        UpdateGhostPosition();

        // Rotate key or scroll wheel to rotate
        if (AshboundInput.GetActionDown(GameAction.RotateBuild))
        {
            ghostYRotation += rotationStep;
        }
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            ghostYRotation += scroll > 0 ? rotationStep : -rotationStep;
        }

        // Left click / Attack bind to place
        if (AshboundInput.GetActionDown(GameAction.Attack))
        {
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (isValidPosition)
            {
                PlaceStructure();
            }
            else
            {
                if (UIManager.Instance != null)
                {
                    if (hitIsObstacle)
                        UIManager.Instance.ShowTemporaryPrompt("⚠️ Cannot build on rocks or obstacles! Must build on the ground.", 2.2f);
                    else
                        UIManager.Instance.ShowTemporaryPrompt("⚠️ Aim at valid ground to place structure!", 1.5f);
                }
            }
        }

        // Right click to cancel (Escape is handled cleanly by UIManager to avoid double-triggering Pause)
        if (Input.GetMouseButtonDown(1))
        {
            CancelPlacement();
        }
    }

    public void StartPlacement(BuildableData buildable)
    {
        if (buildable == null) return;

        // Clean up any existing ghost
        if (ghostObject != null)
        {
            Destroy(ghostObject);
            ghostObject = null;
        }

        currentBuildable = buildable;
        isPlacing = true;
        ghostYRotation = 0f;

        // Create ghost preview - resolve source prefab cleanly
        GameObject sourcePrefab = buildable.builtPrefab;
        if (buildable.ghostPrefab != null)
        {
            sourcePrefab = buildable.ghostPrefab;
        }

        if (sourcePrefab == null)
        {
            // Create a placeholder cube if no prefab
            ghostObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ghostObject.name = "Ghost_" + buildable.buildableName;
            ghostObject.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);

            Collider col = ghostObject.GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }
        else
        {
            ghostObject = Instantiate(sourcePrefab);
            ghostObject.name = "Ghost_" + buildable.buildableName;

            // Disable all colliders and scripts on ghost
            foreach (var col in ghostObject.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }
            foreach (var mb in ghostObject.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb != null)
                {
                    mb.enabled = false;
                }
            }
        }

        // Apply ghost material
        SetGhostMaterial(ghostValidMat);

        // Calculate how far the bottom of the object is below its pivot point.
        // This is used to lift the object so its bottom sits on the ground.
        ghostBottomOffset = CalculateBottomOffset(ghostObject);

        // Ensure game is unpaused and cursor locked for active placement
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🏗️ Left Click to place | R/Scroll to rotate | Right Click to cancel", 3f);
        }

        Debug.Log($"[BuildingPlacement] Entered placement mode for: {buildable.buildableName}");
    }

    private void UpdateGhostPosition()
    {
        if (ghostObject == null || playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        float dist = currentBuildable != null ? currentBuildable.placementRange : maxPlacementDistance;

        // Reliably hit terrain by raycasting everything and filtering out the player root and ghost preview
        RaycastHit[] hits = Physics.RaycastAll(ray, dist, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        RaycastHit validHit = default;
        bool hitFound = false;
        hitIsObstacle = false;
        bool hitIsTerrain = false;

        bool isFishTrap = currentBuildable != null &&
            string.Equals(currentBuildable.buildableId, "fish_trap", System.StringComparison.OrdinalIgnoreCase);

        foreach (var h in hits)
        {
            if (h.collider.transform.root == transform.root || (playerCamera != null && h.collider.transform.root == playerCamera.transform.root))
                continue;
            if (ghostObject != null && (h.collider.transform == ghostObject.transform || h.collider.transform.IsChildOf(ghostObject.transform)))
                continue;

            // Check if hit an obstacle (Rocks/Boulders, Trees, Pickups, Buildings, Water, Bridges)
            string hitNameLower = h.collider.name != null ? h.collider.name.ToLowerInvariant() : "";
            string rootNameLower = h.collider.transform.root != null && h.collider.transform.root.name != null
                ? h.collider.transform.root.name.ToLowerInvariant()
                : "";
            bool isWaterHit = WorldDropHelper.IsWaterCollider(h.collider) || hitNameLower.Contains("ocean") || hitNameLower.Contains("river") || hitNameLower.Contains("water");

            if (isFishTrap)
            {
                if (isWaterHit || Fish.SampleRiverVoid(h.point, out _, out _) || h.point.y < 1.25f)
                {
                    validHit = h;
                    hitFound = true;
                    hitIsTerrain = true;
                    hitIsObstacle = false;
                    break;
                }
                continue;
            }

            if (h.collider.GetComponentInParent<StoneGathering>() != null ||
                h.collider.GetComponentInParent<TreeGathering>() != null ||
                h.collider.GetComponentInParent<WorldPickup>() != null ||
                h.collider.GetComponentInParent<BuildableStructure>() != null ||
                isWaterHit ||
                hitNameLower.Contains("bridge") || hitNameLower.Contains("deck") || hitNameLower.Contains("cave") ||
                h.point.y < 0.35f)
            {
                validHit = h;
                hitFound = true;
                hitIsObstacle = true;
                hitIsTerrain = false;
                break;
            }

            // Check if hit valid Terrain / Landscape across all 3 islands
            if (h.collider is TerrainCollider ||
                hitNameLower.StartsWith("terrain") || hitNameLower.StartsWith("landscape") ||
                hitNameLower.StartsWith("island_") ||
                rootNameLower.Contains("island map") || rootNameLower.StartsWith("island_"))
            {
                validHit = h;
                hitFound = true;
                hitIsTerrain = true;
                hitIsObstacle = false;
                break;
            }

            validHit = h;
            hitFound = true;
            break;
        }

        if (hitFound)
        {
            bool shouldAlignToSlope = currentBuildable != null && currentBuildable.alignToSlope;
            float clearance = currentBuildable != null ? currentBuildable.groundClearance : groundOffset;

            Quaternion rot;
            Vector3 pos;

            if (shouldAlignToSlope)
            {
                // Align structure flush against terrain slope normal (ideal for traps, floors, pads)
                Quaternion slopeAlign = Quaternion.FromToRotation(Vector3.up, validHit.normal);
                rot = slopeAlign * Quaternion.Euler(0f, ghostYRotation, 0f);
                pos = validHit.point + validHit.normal * (ghostBottomOffset + clearance);
            }
            else
            {
                // Keep upright on vertical Y axis (ideal for walls, fences, towers)
                rot = Quaternion.Euler(0f, ghostYRotation, 0f);

                // Multi-point perimeter ground sampling: ONLY check terrain/landscape colliders!
                Vector3 halfSize = GetFootprintHalfSize(ghostObject);
                Vector3 rightOffset = (rot * Vector3.right) * halfSize.x;
                Vector3 forwardOffset = (rot * Vector3.forward) * halfSize.z;

                float highestGroundY = validHit.point.y;
                Vector3[] checkPoints = new Vector3[]
                {
                    validHit.point + rightOffset + forwardOffset,
                    validHit.point - rightOffset + forwardOffset,
                    validHit.point + rightOffset - forwardOffset,
                    validHit.point - rightOffset - forwardOffset
                };

                foreach (var cp in checkPoints)
                {
                    Ray downRay = new Ray(new Vector3(cp.x, validHit.point.y + 2f, cp.z), Vector3.down);
                    RaycastHit[] downHits = Physics.RaycastAll(downRay, 4f, ~0, QueryTriggerInteraction.Ignore);
                    foreach (var dh in downHits)
                    {
                        // ONLY consider terrain/landscape across all 3 islands for corner elevation
                        string dhName = dh.collider.name != null ? dh.collider.name.ToLowerInvariant() : "";
                        string dhRoot = dh.collider.transform.root != null && dh.collider.transform.root.name != null
                            ? dh.collider.transform.root.name.ToLowerInvariant()
                            : "";
                        bool isTerrainCollider = (dh.collider is TerrainCollider) ||
                            dhName.StartsWith("terrain") || dhName.StartsWith("landscape") || dhName.StartsWith("island_") ||
                            dhRoot.Contains("island map") || dhRoot.StartsWith("island_");
                        if (!isTerrainCollider) continue;

                        if (dh.point.y > highestGroundY)
                        {
                            highestGroundY = dh.point.y;
                        }
                    }
                }

                // Clamp slope adjustment to avoid any excessive elevation (max 0.35m slope lift)
                highestGroundY = Mathf.Min(highestGroundY, validHit.point.y + 0.35f);
                pos = new Vector3(validHit.point.x, highestGroundY + ghostBottomOffset + clearance, validHit.point.z);
            }

            // Apply buildable-specific offset if any
            if (currentBuildable != null)
            {
                pos += rot * currentBuildable.placementOffset;
            }

            ghostObject.transform.position = pos;
            ghostObject.transform.rotation = rot;

            // Must be on terrain (or water for Fish Trap), not obstacle, and slope <= 45 deg
            isValidPosition = isFishTrap
                ? (!hitIsObstacle && hitIsTerrain)
                : (!hitIsObstacle && hitIsTerrain && (validHit.normal.y > 0.40f));
        }
        else
        {
            // Place at max distance in front
            ghostObject.transform.position = playerCamera.transform.position + playerCamera.transform.forward * dist;
            ghostObject.transform.rotation = Quaternion.Euler(0f, ghostYRotation, 0f);
            isValidPosition = false;
        }

        // Update ghost material color
        SetGhostMaterial(isValidPosition ? ghostValidMat : ghostInvalidMat);
    }

    private void PlaceStructure()
    {
        if (ghostObject == null || currentBuildable == null) return;

        Vector3 placePos = ghostObject.transform.position;
        Quaternion placeRot = ghostObject.transform.rotation;

        // Destroy ghost
        Destroy(ghostObject);
        ghostObject = null;
        isPlacing = false;

        // Clear any immediate tree intersecting the building footprint (radius 3.5m)
        if (TreeBiomeManager.Instance != null)
        {
            TreeBiomeManager.Instance.ClearTreesNearPoint(placePos, 3.5f);
        }

        // Spawn the actual structure frame
        GameObject structureObj;
        if (currentBuildable.builtPrefab != null)
        {
            structureObj = Instantiate(currentBuildable.builtPrefab, placePos, placeRot);
        }
        else
        {
            structureObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            structureObj.transform.position = placePos;
            structureObj.transform.rotation = placeRot;
            structureObj.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        }

        structureObj.name = currentBuildable.buildableName + "_Frame";

        // Add BuildableStructure component for resource delivery
        BuildableStructure bs = structureObj.GetComponent<BuildableStructure>();
        if (bs == null)
        {
            bs = structureObj.AddComponent<BuildableStructure>();
        }
        bs.Initialize(currentBuildable);

        // Make it look like an unfinished frame (semi-transparent)
        SetStructureFrameAppearance(structureObj);

        // Ensure all colliders are enabled on the placed structure
        foreach (var col in structureObj.GetComponentsInChildren<Collider>(true))
        {
            col.enabled = true;
        }

        // Set Interactable layer
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            structureObj.layer = interactLayer;
            foreach (Transform child in structureObj.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = interactLayer;
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"🏗️ {currentBuildable.buildableName} frame placed! Deliver resources with [E]", 3.5f);
        }

        Debug.Log($"[BuildingPlacement] Placed structure frame: {currentBuildable.buildableName}");
        currentBuildable = null;

        // Ensure movement and camera remain active
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void CancelPlacement()
    {
        if (ghostObject != null)
        {
            Destroy(ghostObject);
            ghostObject = null;
        }

        isPlacing = false;
        currentBuildable = null;

        // Ensure movement and camera remain active
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🚫 Placement cancelled", 1.5f);
        }
    }

    private void SetGhostMaterial(Material mat)
    {
        if (ghostObject == null) return;

        Renderer[] renderers = ghostObject.GetComponentsInChildren<Renderer>(true);
        foreach (var r in renderers)
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
        }
    }

    private void SetStructureFrameAppearance(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material whiteBlueprintMat = new Material(shader);
        Color whiteBlueprintCol = new Color(0.95f, 0.97f, 1.0f, 0.45f);
        if (whiteBlueprintMat.HasProperty("_BaseColor")) whiteBlueprintMat.SetColor("_BaseColor", whiteBlueprintCol);
        whiteBlueprintMat.color = whiteBlueprintCol;
        SetMaterialTransparent(whiteBlueprintMat);

        foreach (var r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = whiteBlueprintMat;
            r.sharedMaterials = mats;
        }
    }

    private void SetMaterialTransparent(Material mat)
    {
        mat.SetFloat("_Surface", 1f); // 1 = Transparent in URP
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = 3000;
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    }

    /// <summary>
    /// Calculates the horizontal extents (half-width and half-depth) of the object's footprint.
    /// Used for perimeter terrain elevation sampling.
    /// </summary>
    private Vector3 GetFootprintHalfSize(GameObject obj)
    {
        if (obj == null) return new Vector3(0.75f, 0.75f, 0.75f);

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Vector3(0.75f, 0.75f, 0.75f);

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }

        return new Vector3(Mathf.Max(combined.extents.x, 0.35f), combined.extents.y, Mathf.Max(combined.extents.z, 0.35f));
    }

    /// <summary>
    /// Calculates the distance from the object's pivot to the bottom of its combined bounding box.
    /// This is used to lift the object so its bottom sits on the ground surface.
    /// For example, a 1.5m cube with pivot at center returns 0.75.
    /// </summary>
    private float CalculateBottomOffset(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return 0f;

        // Compute the combined world-space bounds of all renderers
        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }

        // The offset = how far the pivot is above the bottom of the bounds
        float bottomY = combined.min.y;
        float pivotY = obj.transform.position.y;
        float offset = pivotY - bottomY;

        // Clamp to avoid negative values (shouldn't happen, but safety)
        return Mathf.Max(offset, 0f);
    }
}
