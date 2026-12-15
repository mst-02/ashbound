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

        if (isPlacing && currentBuildable != null)
        {
            bool snappedOk = IsModularSnapBuildable(currentBuildable.buildableId) && TryUpdateModularSnapGhost();
            if (!snappedOk) UpdateGhostPosition();
        }
        else if (isPlacing)
        {
            UpdateGhostPosition();
        }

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
                        UIManager.Instance.ShowTemporaryPrompt("⚠️ Cannot build on rocks or obstacles! Must build on solid ground.", 2.2f);
                    else
                        UIManager.Instance.ShowTemporaryPrompt("⚠️ Needs solid ground or attached foundation (no floating builds)!", 2.0f);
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

            // Must be on terrain (or water for Fish Trap), not obstacle, slope <= 45 deg, AND grounded across endpoints (never floating in air!)
            bool hasSupport = isFishTrap || HasGroundedSupport(pos, rot, ghostObject, ghostBottomOffset);
            isValidPosition = isFishTrap
                ? (!hitIsObstacle && hitIsTerrain)
                : (!hitIsObstacle && hitIsTerrain && (validHit.normal.y > 0.40f) && hasSupport);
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

    private static bool IsModularSnapBuildable(string buildableId)
    {
        if (string.IsNullOrEmpty(buildableId)) return false;
        string id = buildableId.ToLowerInvariant();
        return id.Contains("wall") || id.Contains("door") || id.Contains("fence") || id.Contains("gate") ||
               id.Contains("barricade") || id.Contains("floor") || id.Contains("farm_plot");
    }

    private static bool IsLinearPerimeterPiece(string buildableId)
    {
        if (string.IsNullOrEmpty(buildableId)) return false;
        string id = buildableId.ToLowerInvariant();
        return id.Contains("wall") || id.Contains("door") || id.Contains("fence") || id.Contains("gate") || id.Contains("barricade");
    }

    private static bool IsFloorOrPlotPiece(string buildableId)
    {
        if (string.IsNullOrEmpty(buildableId)) return false;
        string id = buildableId.ToLowerInvariant();
        return id.Contains("floor") || id.Contains("farm_plot");
    }

    private bool TryUpdateModularSnapGhost()
    {
        if (ghostObject == null || playerCamera == null || currentBuildable == null) return false;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        float dist = Mathf.Max(4f, currentBuildable.placementRange);
        RaycastHit[] hits = Physics.RaycastAll(ray, dist, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        Vector3 aimPoint = Vector3.zero;
        bool foundAim = false;
        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.transform.root == transform.root) continue;
            if (c.transform == ghostObject.transform || c.transform.IsChildOf(ghostObject.transform)) continue;
            if (WorldDropHelper.IsWaterCollider(c)) continue;
            aimPoint = hits[i].point;
            foundAim = true;
            break;
        }
        if (!foundAim) return false;

        Vector3 myHalf = GetFootprintHalfSize(ghostObject);
        float myWidth = Mathf.Clamp(myHalf.x * 2f, 1.4f, 4.2f);
        float myDepth = Mathf.Clamp(myHalf.z * 2f, 0.35f, 4.2f);
        bool placingWall = IsLinearPerimeterPiece(currentBuildable.buildableId);
        bool placingFloor = IsFloorOrPlotPiece(currentBuildable.buildableId);

        BuildableStructure bestNeighbor = null;
        Vector3 bestPos = aimPoint;
        Quaternion bestRot = Quaternion.Euler(0f, ghostYRotation, 0f);
        float bestDist = 2.65f;

        for (int i = 0; i < BuildableStructure.AllStructures.Count; i++)
        {
            BuildableStructure bs = BuildableStructure.AllStructures[i];
            if (bs == null || bs.buildData == null) continue;
            string nId = bs.buildData.buildableId ?? "";

            bool compatible = (placingWall && (IsLinearPerimeterPiece(nId) || IsFloorOrPlotPiece(nId))) ||
                              (placingFloor && IsFloorOrPlotPiece(nId));
            if (!compatible) continue;
            if (Vector3.Distance(bs.transform.position, aimPoint) > 6.5f) continue;

            Transform nt = bs.transform;
            Vector3 nHalf = GetFootprintHalfSize(bs.gameObject);
            float nWidth = Mathf.Clamp(nHalf.x * 2f, 1.4f, 4.2f);
            float nDepth = Mathf.Clamp(nHalf.z * 2f, 0.35f, 4.2f);
            float clearance = currentBuildable.groundClearance > 0f ? currentBuildable.groundClearance : groundOffset;

            if (placingWall && IsLinearPerimeterPiece(nId))
            {
                float step = (nWidth + myWidth) * 0.495f;
                Vector3[] sockets =
                {
                    nt.position + nt.right * step,
                    nt.position - nt.right * step,
                    nt.position + nt.right * (nWidth * 0.48f) + nt.forward * (myWidth * 0.48f),
                    nt.position - nt.right * (nWidth * 0.48f) + nt.forward * (myWidth * 0.48f),
                    nt.position + nt.right * (nWidth * 0.48f) - nt.forward * (myWidth * 0.48f),
                    nt.position - nt.right * (nWidth * 0.48f) - nt.forward * (myWidth * 0.48f)
                };
                Quaternion[] rots =
                {
                    nt.rotation,
                    nt.rotation,
                    nt.rotation * Quaternion.Euler(0f, 90f, 0f),
                    nt.rotation * Quaternion.Euler(0f, 90f, 0f),
                    nt.rotation * Quaternion.Euler(0f, 90f, 0f),
                    nt.rotation * Quaternion.Euler(0f, 90f, 0f)
                };
                for (int s = 0; s < sockets.Length; s++)
                {
                    float d = Vector2.Distance(new Vector2(sockets[s].x, sockets[s].z), new Vector2(aimPoint.x, aimPoint.z));
                    if (d < bestDist)
                    {
                        Vector3 cand = sockets[s];
                        if (WorldDropHelper.TrySampleSolidGround(cand + Vector3.up * 1.2f, ghostObject.transform, out Vector3 g))
                            cand.y = g.y + ghostBottomOffset + clearance;
                        bestDist = d;
                        bestPos = cand;
                        bestRot = rots[s];
                        bestNeighbor = bs;
                    }
                }
            }
            else if (IsFloorOrPlotPiece(nId))
            {
                float stepX = placingFloor ? (nWidth + myWidth) * 0.50f : nWidth * 0.49f;
                float stepZ = placingFloor ? (nDepth + myDepth) * 0.50f : nDepth * 0.49f;
                Vector3[] sockets =
                {
                    nt.position + nt.right * stepX,
                    nt.position - nt.right * stepX,
                    nt.position + nt.forward * stepZ,
                    nt.position - nt.forward * stepZ
                };
                for (int s = 0; s < sockets.Length; s++)
                {
                    float d = Vector2.Distance(new Vector2(sockets[s].x, sockets[s].z), new Vector2(aimPoint.x, aimPoint.z));
                    if (d < bestDist)
                    {
                        Vector3 cand = sockets[s];
                        if (placingWall)
                        {
                            cand.y = nt.position.y + ghostBottomOffset + 0.06f;
                            Quaternion wallRot = s < 2 ? nt.rotation * Quaternion.Euler(0f, 90f, 0f) : nt.rotation;
                            bestRot = wallRot;
                        }
                        else
                        {
                            cand.y = nt.position.y;
                            bestRot = nt.rotation;
                        }
                        bestDist = d;
                        bestPos = cand;
                        bestNeighbor = bs;
                    }
                }
            }
        }

        if (bestNeighbor == null) return false;

        // Avoid placing directly inside an existing structure center
        bool overlapsExisting = false;
        for (int i = 0; i < BuildableStructure.AllStructures.Count; i++)
        {
            var st = BuildableStructure.AllStructures[i];
            if (st == null) continue;
            if (Vector3.Distance(st.transform.position, bestPos) < 0.70f)
            {
                overlapsExisting = true;
                break;
            }
        }

        ghostObject.transform.SetPositionAndRotation(bestPos, bestRot);
        bool grounded = HasGroundedSupport(bestPos, bestRot, ghostObject, ghostBottomOffset);
        hitIsObstacle = overlapsExisting;
        isValidPosition = !overlapsExisting && grounded;
        SetGhostMaterial(isValidPosition ? ghostValidMat : ghostInvalidMat);
        return true;
    }

    private bool HasGroundedSupport(Vector3 pos, Quaternion rot, GameObject obj, float bottomOffset)
    {
        float bottomY = pos.y - bottomOffset;
        Vector3 half = GetFootprintHalfSize(obj);
        Vector3[] probes =
        {
            pos,
            pos + (rot * Vector3.right) * (half.x * 0.85f),
            pos - (rot * Vector3.right) * (half.x * 0.85f),
            pos + (rot * Vector3.forward) * (half.z * 0.85f),
            pos - (rot * Vector3.forward) * (half.z * 0.85f)
        };

        int supportedCount = 0;
        for (int i = 0; i < probes.Length; i++)
        {
            Vector3 origin = new Vector3(probes[i].x, bottomY + 0.65f, probes[i].z);
            RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 1.35f, ~0, QueryTriggerInteraction.Ignore);
            for (int h = 0; h < hits.Length; h++)
            {
                Collider c = hits[h].collider;
                if (c == null || c.transform.root == transform.root) continue;
                if (ghostObject != null && c.transform.IsChildOf(ghostObject.transform)) continue;
                if (WorldDropHelper.IsWaterCollider(c)) continue;

                // Allow solid ground/island terrain OR standing on an already placed built floor/deck
                bool validGround = c is TerrainCollider ||
                    c.GetComponentInParent<BuildableStructure>() != null ||
                    c.gameObject.name.ToLowerInvariant().Contains("terrain") ||
                    c.gameObject.name.ToLowerInvariant().Contains("island") ||
                    c.gameObject.name.ToLowerInvariant().Contains("landscape") ||
                    c.transform.root.name.ToLowerInvariant().Contains("island");
                if (validGround)
                {
                    supportedCount++;
                    break;
                }
            }
        }
        return supportedCount >= 3;
    }
}
