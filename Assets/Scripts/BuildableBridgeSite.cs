using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// Progressive inter-island bridge construction site (Step 5.1):
/// - Initially leaves only the 2 shore abutment ends intact + dropped repair notes beside them.
/// - Players gather Half-Logs (or Wood) and Rope, then press [E] at the active frontier bay
///   to extend plank segments, pilings, posts, lanterns, and curved catenary rope railings.
/// - Activates a bidirectional NavMeshLink once all bridge bays are completed.
/// </summary>
public class BuildableBridgeSite : MonoBehaviour, IInteractable
{
    public static readonly List<BuildableBridgeSite> AllBridges = new List<BuildableBridgeSite>();

    [Header("Bridge Geometry")]
    public string bridgeLabel = "Island Crossing";
    public Vector3 startPoint;
    public Vector3 endPoint;
    public float bridgeWidth = 3.6f;
    public float segmentStep = 3.0f;
    public int shoreStubSegments = 2;
    public int segmentsPerBay = 5;

    [Header("Bay Material Cost")]
    public int halfLogsPerBay = 1;
    public int ropePerBay = 1;

    [Header("Materials")]
    public Material woodMaterial;
    public Material ropeMaterial;
    public Material lanternGlowMaterial;
    public Material previewMaterial;

    [Header("Progress (Read Only)")]
    public int totalSegments = 0;
    public int totalBays = 0;
    public int completedBays = 0;
    public int deliveredHalfLogs = 0;
    public int deliveredRope = 0;
    public bool isCompleted = false;

    private Vector3 forwardDir;
    private Vector3 rightDir;
    private Quaternion bridgeRot;
    private GameObject frontierPreviewObj;
    private GameObject frontierInteractObj;
    private BoxCollider interactionTrigger;
    private NavMeshLink navLink;

    public static void ConvertExistingFullBridgesAtRuntime()
    {
        if (string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;

        Physics.SyncTransforms();

        Vector3 desertStart = FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(95f, 0f, 110f), 2.15f, 45, null);
        Vector3 desertEnd = FindDryShorePoint(new Vector3(156f, 0f, 172f), new Vector3(250f, 0f, 270f), 2.15f, 45, "Island_Desert_NorthEast");
        ConvertSceneBridgeIfLegacy("Bridge_To_Desert_Island", "Desert Island", desertStart, desertEnd);

        Vector3 arcticStart = FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(15f, 0f, 120f), 2.15f, 50, null);
        Vector3 arcticEnd = FindDryShorePoint(new Vector3(-65f, 0f, 195f), new Vector3(-150f, 0f, 270f), 2.15f, 50, "Island_Arctic_NorthWest");
        ConvertSceneBridgeIfLegacy("Bridge_To_Arctic_Island", "Arctic Island", arcticStart, arcticEnd);

        Vector3 volcStart = FindDryShorePoint(new Vector3(158f, 0f, 8f), new Vector3(108f, 0f, 42f), 2.15f, 45, null);
        Vector3 volcEnd = FindDryShorePoint(new Vector3(245f, 0f, -85f), new Vector3(315f, 0f, -155f), 2.15f, 45, "Island_Volcanic_SouthEast");
        ConvertSceneBridgeIfLegacy("Bridge_To_Volcanic_Island", "Obsidian Atoll", volcStart, volcEnd);
    }

    public static Vector3 FindDryShorePoint(Vector3 seaProbe, Vector3 islandCenter, float minDryY = 2.15f, int maxSteps = 45, string requiredIslandName = null)
    {
        Vector3 dir = islandCenter - seaProbe;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;

        Vector3 bestPt = new Vector3(islandCenter.x, minDryY + 0.35f, islandCenter.z);
        float bestY = -99f;
        bool hasBest = false;

        for (int s = 0; s <= maxSteps; s++)
        {
            Vector3 p = seaProbe + dir * (s * 2.0f);
            float gy = GetGroundY(p, -99f, requiredIslandName);
            if (gy <= -50f) continue;

            if (gy > bestY && gy <= 9.5f)
            {
                bestY = gy;
                bestPt = new Vector3(p.x, gy + 0.20f, p.z);
                hasBest = true;
            }
            if (gy >= minDryY && gy <= 9.5f)
            {
                return new Vector3(p.x, gy + 0.20f, p.z);
            }
        }
        return hasBest ? bestPt : new Vector3(islandCenter.x, minDryY + 0.35f, islandCenter.z);
    }

    private static float GetGroundY(Vector3 pos, float fallback, string requiredIslandName = null)
    {
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(pos.x, 90f, pos.z), Vector3.down, 140f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (hit.collider == null) continue;
            if (WorldDropHelper.IsWaterCollider(hit.collider)) continue;
            if (hit.collider.GetComponentInParent<BuildableBridgeSite>() != null) continue;
            if (hit.collider.GetComponentInParent<TreeGathering>() != null) continue;
            if (hit.collider.GetComponentInParent<StoneGathering>() != null) continue;
            if (hit.collider.GetComponentInParent<BerryBush>() != null) continue;
            if (hit.collider.GetComponentInParent<WorldPickup>() != null) continue;
            if (hit.collider.GetComponentInParent<PlayerMovement>() != null) continue;
            if (!string.IsNullOrEmpty(requiredIslandName))
            {
                if (!hit.collider.gameObject.name.Contains(requiredIslandName)) continue;
            }
            return hit.point.y;
        }

        if (string.IsNullOrEmpty(requiredIslandName) && Terrain.activeTerrain != null)
        {
            Terrain t = Terrain.activeTerrain;
            Vector3 tp = t.transform.position;
            Vector3 ts = t.terrainData != null ? t.terrainData.size : Vector3.zero;
            if (pos.x >= tp.x && pos.x <= tp.x + ts.x && pos.z >= tp.z && pos.z <= tp.z + ts.z)
            {
                return t.SampleHeight(pos) + tp.y;
            }
        }
        return fallback;
    }

    private static Vector3 SnapShoreHeight(Vector3 pos)
    {
        float gy = GetGroundY(pos, 2.2f);
        return new Vector3(pos.x, Mathf.Max(2.00f, gy + 0.22f), pos.z);
    }

    private static void ConvertSceneBridgeIfLegacy(string objName, string label, Vector3 start, Vector3 end)
    {
        GameObject bridgeGo = GameObject.Find(objName);
        if (bridgeGo == null) return;
        BuildableBridgeSite existingSite = bridgeGo.GetComponent<BuildableBridgeSite>();
        bool hasRamp = bridgeGo.transform.Find("ShoreRamp_Deck") != null;
        bool endpointsAligned = existingSite != null
            && Vector3.Distance(existingSite.startPoint, start) < 2.2f
            && Vector3.Distance(existingSite.endPoint, end) < 2.2f;
        if (existingSite != null && hasRamp && endpointsAligned)
        {
            existingSite.EnsureDirectionBasis();
            existingSite.SetupInteractionTrigger();
            existingSite.UpdateFrontierMarker();
            return;
        }

        // Capture existing materials from baked scene children before clearing legacy full-span meshes
        Material woodMat = existingSite != null ? existingSite.woodMaterial : null;
        Material ropeMat = existingSite != null ? existingSite.ropeMaterial : null;
        Material glowMat = existingSite != null ? existingSite.lanternGlowMaterial : null;
        foreach (Renderer r in bridgeGo.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r.sharedMaterial == null) continue;
            string n = r.gameObject.name;
            if (woodMat == null && n.StartsWith("Deck_Segment")) woodMat = r.sharedMaterial;
            else if (ropeMat == null && n.Contains("Rope")) ropeMat = r.sharedMaterial;
            else if (glowMat == null && n.Contains("Glow")) glowMat = r.sharedMaterial;
        }

        // Disable and clear legacy child meshes/colliders BEFORE shore raycast so rays hit real beach sand
        foreach (Collider c in bridgeGo.GetComponentsInChildren<Collider>(true))
        {
            if (c != null) c.enabled = false;
        }
        for (int i = bridgeGo.transform.childCount - 1; i >= 0; i--)
        {
            SafeDestroy(bridgeGo.transform.GetChild(i).gameObject);
        }

        BuildableBridgeSite site = existingSite;
        if (site == null) site = bridgeGo.AddComponent<BuildableBridgeSite>();
        site.frontierInteractObj = null;
        site.interactionTrigger = null;
        site.frontierPreviewObj = null;
        site.InitializeBridgeSite(label, start, end, woodMat, ropeMat, glowMat);
    }

    private void Awake()
    {
        EnsureDirectionBasis();
    }

    private void Start()
    {
        EnsureDirectionBasis();
        SetupInteractionTrigger();
        UpdateFrontierMarker();
    }

    private void OnEnable()
    {
        EnsureDirectionBasis();
        if (!AllBridges.Contains(this)) AllBridges.Add(this);
    }

    private void EnsureDirectionBasis()
    {
        if (halfLogsPerBay > 1) halfLogsPerBay = 1;
        Vector3 delta = endPoint - startPoint;
        delta.y = 0f;
        if (delta.sqrMagnitude > 0.01f)
        {
            forwardDir = delta.normalized;
            rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;
            bridgeRot = Quaternion.LookRotation(forwardDir, Vector3.up);
        }
        else if (forwardDir.sqrMagnitude < 0.01f)
        {
            forwardDir = Vector3.forward;
            rightDir = Vector3.right;
            bridgeRot = Quaternion.identity;
        }

        if (frontierPreviewObj == null)
        {
            Transform bp = transform.Find("Bridge_Frontier_Blueprint");
            if (bp != null) frontierPreviewObj = bp.gameObject;
        }
        if (frontierInteractObj == null)
        {
            Transform trig = transform.Find("Bridge_Frontier_Trigger");
            if (trig != null) frontierInteractObj = trig.gameObject;
        }
        if (interactionTrigger == null && frontierInteractObj != null)
        {
            interactionTrigger = frontierInteractObj.GetComponent<BoxCollider>();
        }
    }

    private void OnDisable()
    {
        AllBridges.Remove(this);
    }

    public void InitializeBridgeSite(string label, Vector3 start, Vector3 end,
        Material woodMat, Material ropeMat, Material glowMat)
    {
        bridgeLabel = label;
        startPoint = SnapShoreHeight(start);
        endPoint = SnapShoreHeight(end);
        woodMaterial = woodMat;
        ropeMaterial = ropeMat;
        lanternGlowMaterial = glowMat;

        EnsureDefaultMaterials();

        Vector3 delta = endPoint - startPoint;
        float totalDist = delta.magnitude;
        forwardDir = delta.normalized;
        rightDir = Vector3.Cross(Vector3.up, forwardDir).normalized;
        bridgeRot = Quaternion.LookRotation(forwardDir, Vector3.up);

        totalSegments = Mathf.Max(6, Mathf.CeilToInt(totalDist / segmentStep));
        int middleSegments = Mathf.Max(1, totalSegments - (shoreStubSegments * 2));
        totalBays = Mathf.CeilToInt((float)middleSegments / segmentsPerBay);
        completedBays = 0;
        deliveredHalfLogs = 0;
        deliveredRope = 0;
        isCompleted = false;

        // Build ONLY the 2 shore abutment ends initially + walkable beach approach ramps + repair notes beside them
        for (int i = 0; i < shoreStubSegments; i++)
        {
            BuildSegmentGeometry(i, rebuildRopeToNext: (i + 1 < shoreStubSegments));
        }
        BuildShoreRamp(startPoint, -forwardDir);

        for (int i = totalSegments - shoreStubSegments + 1; i <= totalSegments; i++)
        {
            BuildSegmentGeometry(i, rebuildRopeToNext: (i + 1 <= totalSegments));
        }
        BuildShoreRamp(endPoint, forwardDir);

        SpawnRepairNoteAt(startPoint - forwardDir * 3.8f + rightDir * 2.8f, forwardDir, label);
        SpawnRepairNoteAt(endPoint + forwardDir * 3.8f - rightDir * 2.8f, -forwardDir, label);

        SetupInteractionTrigger();
        UpdateFrontierMarker();
    }

    private void EnsureDefaultMaterials()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (woodMaterial == null) woodMaterial = new Material(shader) { color = new Color(0.45f, 0.28f, 0.14f) };
        if (ropeMaterial == null) ropeMaterial = new Material(shader) { color = new Color(0.68f, 0.54f, 0.32f) };
        if (lanternGlowMaterial == null) lanternGlowMaterial = new Material(shader) { color = new Color(1f, 0.8f, 0.35f) };

        if (previewMaterial == null)
        {
            previewMaterial = new Material(shader);
            previewMaterial.color = new Color(0.25f, 0.85f, 1.0f, 0.36f);
            previewMaterial.SetFloat("_Surface", 1f);
            previewMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            previewMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            previewMaterial.SetFloat("_ZWrite", 0f);
            previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            previewMaterial.renderQueue = 3000;
        }
    }

    private void SetupInteractionTrigger()
    {
        // Clean up any unrotated root collider and host the trigger on a bridgeRot-aligned child
        BoxCollider rootBox = GetComponent<BoxCollider>();
        if (rootBox != null) rootBox.enabled = false;

        if (frontierInteractObj == null)
        {
            Transform existing = transform.Find("Bridge_Frontier_Trigger");
            if (existing != null) frontierInteractObj = existing.gameObject;
            else
            {
                frontierInteractObj = new GameObject("Bridge_Frontier_Trigger");
                frontierInteractObj.transform.SetParent(transform, false);
            }
        }
        frontierInteractObj.transform.rotation = bridgeRot;
        interactionTrigger = frontierInteractObj.GetComponent<BoxCollider>();
        if (interactionTrigger == null) interactionTrigger = frontierInteractObj.AddComponent<BoxCollider>();
        interactionTrigger.isTrigger = true;
        interactionTrigger.center = new Vector3(0f, 0.9f, 0f);
        interactionTrigger.size = new Vector3(bridgeWidth + 2.0f, 4.2f, segmentStep * 1.45f);
    }

    private int GetNextSegmentIndexStart()
    {
        return shoreStubSegments + (completedBays * segmentsPerBay);
    }

    private Vector3 GetSegmentPosition(int segIndex)
    {
        float t = totalSegments > 0 ? Mathf.Clamp01((float)segIndex / totalSegments) : 0f;
        float arc = Mathf.Sin(t * Mathf.PI) * 1.15f;
        return Vector3.Lerp(startPoint, endPoint, t) + Vector3.up * arc;
    }

    private void BuildShoreRamp(Vector3 deckEndPos, Vector3 outwardDir)
    {
        float rampLen = 4.2f;
        Vector3 rampStart = deckEndPos + outwardDir * (segmentStep * 0.44f);
        Vector3 shoreTarget = rampStart + outwardDir * rampLen;
        float terrainY = GetGroundY(shoreTarget, Mathf.Max(0.5f, deckEndPos.y - 0.65f));
        shoreTarget.y = terrainY + 0.04f;

        Vector3 mid = (rampStart + shoreTarget) * 0.5f;
        float midGroundY = GetGroundY(mid, shoreTarget.y);
        if (mid.y < midGroundY + 0.14f) mid.y = midGroundY + 0.14f;
        Vector3 dir = (shoreTarget - rampStart).normalized;
        float dist = Vector3.Distance(rampStart, shoreTarget);
        Quaternion slopeRot = Quaternion.LookRotation(dir, Vector3.up);

        CreatePrimitiveChild("ShoreRamp_Deck", PrimitiveType.Cube, mid, slopeRot,
            new Vector3(bridgeWidth, 0.30f, dist + 0.35f), woodMaterial, withCollider: true);
        CreatePrimitiveChild("ShoreRamp_CurbL", PrimitiveType.Cube, mid - rightDir * (bridgeWidth * 0.46f) + Vector3.up * 0.16f,
            slopeRot, new Vector3(0.16f, 0.14f, dist + 0.2f), woodMaterial, withCollider: false);
        CreatePrimitiveChild("ShoreRamp_CurbR", PrimitiveType.Cube, mid + rightDir * (bridgeWidth * 0.46f) + Vector3.up * 0.16f,
            slopeRot, new Vector3(0.16f, 0.14f, dist + 0.2f), woodMaterial, withCollider: false);
    }

    private void UpdateFrontierMarker()
    {
        EnsureDirectionBasis();
        if (isCompleted || completedBays >= totalBays)
        {
            if (frontierPreviewObj != null)
            {
                frontierPreviewObj.SetActive(false);
                SafeDestroy(frontierPreviewObj);
                frontierPreviewObj = null;
            }
            Transform leftoverBp = transform.Find("Bridge_Frontier_Blueprint");
            if (leftoverBp != null)
            {
                leftoverBp.gameObject.SetActive(false);
                SafeDestroy(leftoverBp.gameObject);
            }
            if (interactionTrigger != null) interactionTrigger.enabled = false;
            return;
        }

        int nextSeg = GetNextSegmentIndexStart();
        Vector3 builtEdgePos = GetSegmentPosition(Mathf.Max(0, nextSeg - 1));
        Vector3 nextPos = GetSegmentPosition(nextSeg);
        // Place trigger cleanly at the unbuilt frontier span in front of the player (not engulfing the player)
        Vector3 triggerPos = Vector3.Lerp(builtEdgePos, nextPos, 0.72f);

        if (frontierInteractObj != null)
        {
            frontierInteractObj.transform.position = triggerPos;
            frontierInteractObj.transform.rotation = bridgeRot;
        }
        if (interactionTrigger != null)
        {
            interactionTrigger.center = new Vector3(0f, 0.9f, 0f);
            interactionTrigger.size = new Vector3(bridgeWidth + 2.0f, 4.2f, segmentStep * 1.45f);
            interactionTrigger.enabled = true;
        }

        if (frontierPreviewObj == null)
        {
            frontierPreviewObj = new GameObject("Bridge_Frontier_Blueprint");
            frontierPreviewObj.transform.SetParent(transform, false);
            int previewSegs = Mathf.Min(2, segmentsPerBay);
            for (int k = 0; k < previewSegs; k++)
            {
                GameObject ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ghost.name = $"BlueprintGhost_{k}";
                ghost.transform.SetParent(frontierPreviewObj.transform, false);
                BoxCollider ghostCol = ghost.GetComponent<BoxCollider>();
                if (ghostCol != null)
                {
                    if (k == 0)
                    {
                        ghostCol.isTrigger = true;
                        ghostCol.size = new Vector3(1.1f, 3.5f, 1.2f);
                    }
                    else
                    {
                        SafeDestroy(ghostCol);
                    }
                }
                Renderer r = ghost.GetComponent<Renderer>();
                if (r != null && previewMaterial != null) r.sharedMaterial = previewMaterial;
            }
        }

        frontierPreviewObj.transform.position = nextPos;
        frontierPreviewObj.transform.rotation = bridgeRot;
        for (int i = 0; i < frontierPreviewObj.transform.childCount; i++)
        {
            Transform child = frontierPreviewObj.transform.GetChild(i);
            int segIdx = nextSeg + i;
            if (segIdx > totalSegments - shoreStubSegments)
            {
                child.gameObject.SetActive(false);
                continue;
            }
            child.gameObject.SetActive(true);
            child.position = GetSegmentPosition(segIdx);
            child.rotation = bridgeRot;
            child.localScale = new Vector3(bridgeWidth, 0.24f, segmentStep * 0.94f);
            if (i == 0)
            {
                BoxCollider ghostCol = child.GetComponent<BoxCollider>() ?? child.gameObject.AddComponent<BoxCollider>();
                ghostCol.isTrigger = true;
                ghostCol.size = new Vector3(1.1f, 3.5f, 1.2f);
            }
            Renderer r = child.GetComponent<Renderer>();
            if (r != null && previewMaterial != null) r.sharedMaterial = previewMaterial;
        }
    }

    public string GetInteractionPrompt()
    {
        if (isCompleted) return "";
        return $"[E] Build {bridgeLabel} ({completedBays}/{totalBays}) | Half-Log (Log+Axe): {deliveredHalfLogs}/{halfLogsPerBay} | Rope (Fiber->Rope [I]): {deliveredRope}/{ropePerBay}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isCompleted) return;
        Inventory inv = Inventory.Instance;
        if (inv == null) return;

        bool deliveredSomething = false;

        // 1. Accept Half-Log (preferred) or Wood Log
        if (deliveredHalfLogs < halfLogsPerBay)
        {
            int need = halfLogsPerBay - deliveredHalfLogs;
            ItemData halfLog = AshboundAssetRegistry.GetItem("half_log");
            ItemData wood = AshboundAssetRegistry.GetItem("wood");

            if (halfLog != null && inv.GetTotalItemCount(halfLog) > 0)
            {
                int taken = inv.RemoveFromTotalInventory(halfLog, need);
                if (taken > 0)
                {
                    deliveredHalfLogs += taken;
                    deliveredSomething = true;
                }
            }

            if (deliveredHalfLogs < halfLogsPerBay && wood != null && inv.GetTotalItemCount(wood) > 0)
            {
                int stillNeed = halfLogsPerBay - deliveredHalfLogs;
                int takenWood = inv.RemoveFromTotalInventory(wood, stillNeed);
                if (takenWood > 0)
                {
                    deliveredHalfLogs += takenWood;
                    deliveredSomething = true;
                }
            }
        }

        // 2. Accept Rope
        if (deliveredRope < ropePerBay)
        {
            ItemData rope = AshboundAssetRegistry.GetItem("rope");
            if (rope != null && inv.GetTotalItemCount(rope) > 0)
            {
                int takenRope = inv.RemoveFromTotalInventory(rope, ropePerBay - deliveredRope);
                if (takenRope > 0)
                {
                    deliveredRope += takenRope;
                    deliveredSomething = true;
                }
            }
        }

        if (!deliveredSomething)
        {
            string missing = "";
            if (deliveredHalfLogs < halfLogsPerBay) missing += "Half-Log (split Wood Log with Axe or craft in [I]) ";
            if (deliveredRope < ropePerBay) missing += "Rope (craft 2 Fiber + 1 Wood in [I])";
            UIManager.Instance?.ShowTemporaryPrompt($"Bridge needs: {missing.Trim()} [{deliveredHalfLogs}/{halfLogsPerBay} Wood, {deliveredRope}/{ropePerBay} Rope]", 3.4f);
            return;
        }

        if (deliveredHalfLogs >= halfLogsPerBay && deliveredRope >= ropePerBay)
        {
            ConstructNextBay();
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt(
                $"Added bridge materials! Half-Log: {deliveredHalfLogs}/{halfLogsPerBay}, Rope: {deliveredRope}/{ropePerBay}", 1.8f);
        }
    }

    private void ConstructNextBay()
    {
        EnsureDirectionBasis();
        int startSeg = GetNextSegmentIndexStart();
        int maxExclusive = totalSegments - shoreStubSegments + 1;
        int endSeg = Mathf.Min(maxExclusive, startSeg + segmentsPerBay);

        for (int s = startSeg; s < endSeg; s++)
        {
            bool connectForward = (s + 1 < endSeg) || (endSeg >= maxExclusive);
            BuildSegmentGeometry(s, rebuildRopeToNext: connectForward);
            if (s == shoreStubSegments)
            {
                // Stitch curved rope back onto the starting shore stub
                ConnectCurvedRopeBetweenSegments(s - 1, s);
            }
        }

        completedBays++;
        deliveredHalfLogs = 0;
        deliveredRope = 0;

        if (completedBays >= totalBays || endSeg >= maxExclusive)
        {
            isCompleted = true;
            CreateOrActivateNavMeshLink();
            AshboundAudioManager.PlayBridgeCompleteSound();
            UIManager.Instance?.ShowTemporaryPrompt($"{bridgeLabel} Bridge completed! Cross safely now!", 3.5f);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt($"Bridge extended ({completedBays}/{totalBays} bays built)!", 2.0f);
        }

        UpdateFrontierMarker();
    }

    private void BuildSegmentGeometry(int segIndex, bool rebuildRopeToNext)
    {
        Vector3 center = GetSegmentPosition(segIndex);

        GameObject deckPref = AshboundAssetRegistry.GetPrefab("Bridge_DeckSegment_3D");
        if (deckPref != null)
        {
            GameObject deck = Instantiate(deckPref, transform);
            deck.name = $"Deck_Segment_{segIndex}";
            deck.transform.position = center;
            deck.transform.rotation = bridgeRot;
            deck.transform.localScale = new Vector3(bridgeWidth / 3.6f, 1f, segmentStep / 3.0f);
            BoxCollider bc = deck.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.0f, 0f);
            bc.size = new Vector3(3.6f, 0.28f, 3.05f);
        }
        else
        {
            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = $"Deck_Segment_{segIndex}";
            plank.transform.SetParent(transform, false);
            plank.transform.position = center;
            plank.transform.rotation = bridgeRot;
            plank.transform.localScale = new Vector3(bridgeWidth, 0.28f, segmentStep + 0.15f);
            Renderer plankRenderer = plank.GetComponent<Renderer>();
            if (plankRenderer != null) plankRenderer.sharedMaterial = woodMaterial;
        }

        if (segIndex % 2 == 0)
        {
            float pilingDepth = center.y + 4.8f;
            CreatePrimitiveChild("PilingL", PrimitiveType.Cylinder,
                center - rightDir * (bridgeWidth * 0.5f - 0.18f) - Vector3.up * (pilingDepth * 0.5f),
                Quaternion.identity, new Vector3(0.32f, pilingDepth * 0.5f, 0.32f), woodMaterial, withCollider: true);
            CreatePrimitiveChild("PilingR", PrimitiveType.Cylinder,
                center + rightDir * (bridgeWidth * 0.5f - 0.18f) - Vector3.up * (pilingDepth * 0.5f),
                Quaternion.identity, new Vector3(0.32f, pilingDepth * 0.5f, 0.32f), woodMaterial, withCollider: true);
        }

        Vector3 leftPostPos = center - rightDir * (bridgeWidth * 0.5f - 0.14f);
        Vector3 rightPostPos = center + rightDir * (bridgeWidth * 0.5f - 0.14f);
        GameObject postPref = AshboundAssetRegistry.GetPrefab("Bridge_PostAndBrace_3D");
        if (postPref != null)
        {
            InstantiateBridgeProp(postPref, "PostL", leftPostPos, bridgeRot, withBoxCol: new Vector3(0.24f, 1.25f, 0.24f));
            InstantiateBridgeProp(postPref, "PostR", rightPostPos, bridgeRot, withBoxCol: new Vector3(0.24f, 1.25f, 0.24f));
        }
        else
        {
            CreatePrimitiveChild("PostL", PrimitiveType.Cube, leftPostPos + Vector3.up * 0.65f, Quaternion.identity, new Vector3(0.16f, 1.1f, 0.16f), woodMaterial, withCollider: true);
            CreatePrimitiveChild("PostR", PrimitiveType.Cube, rightPostPos + Vector3.up * 0.65f, Quaternion.identity, new Vector3(0.16f, 1.1f, 0.16f), woodMaterial, withCollider: true);
        }

        if (segIndex % 5 == 0)
        {
            CreateLantern(rightPostPos + Vector3.up * 1.16f);
        }

        if (rebuildRopeToNext)
        {
            ConnectCurvedRopeBetweenSegments(segIndex, segIndex + 1);
        }
    }

    private void InstantiateBridgeProp(GameObject pref, string name, Vector3 pos, Quaternion rot, Vector3 withBoxCol)
    {
        GameObject go = Instantiate(pref, transform);
        go.name = name;
        go.transform.position = pos;
        go.transform.rotation = rot;
        BoxCollider bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, withBoxCol.y * 0.5f, 0f);
        bc.size = withBoxCol;
    }

    private void ConnectCurvedRopeBetweenSegments(int segA, int segB)
    {
        Vector3 posA = GetSegmentPosition(segA);
        Vector3 posB = GetSegmentPosition(segB);

        float sideOffset = bridgeWidth * 0.5f - 0.1f;
        BuildCurvedRopeSpan(posA - rightDir * sideOffset + Vector3.up * 1.0f, posB - rightDir * sideOffset + Vector3.up * 1.0f);
        BuildCurvedRopeSpan(posA + rightDir * sideOffset + Vector3.up * 1.0f, posB + rightDir * sideOffset + Vector3.up * 1.0f);
    }

    private void BuildCurvedRopeSpan(Vector3 pStart, Vector3 pEnd)
    {
        const int subLinks = 3;
        const float maxSag = 0.16f;

        Vector3 prev = pStart;
        for (int k = 1; k <= subLinks; k++)
        {
            float t = k / (float)subLinks;
            Vector3 pt = Vector3.Lerp(pStart, pEnd, t) - Vector3.up * (Mathf.Sin(t * Mathf.PI) * maxSag);

            Vector3 diff = pt - prev;
            float len = diff.magnitude;
            if (len > 0.01f)
            {
                Quaternion rot = Quaternion.LookRotation(diff.normalized) * Quaternion.Euler(90f, 0f, 0f);
                CreatePrimitiveChild("CurvedRopeRailing", PrimitiveType.Cylinder, (prev + pt) * 0.5f,
                    rot, new Vector3(0.055f, len * 0.5f, 0.055f), ropeMaterial, withCollider: false);
            }
            prev = pt;
        }
    }

    private void CreateLantern(Vector3 pos)
    {
        GameObject lanternPref = AshboundAssetRegistry.GetPrefab("Bridge_Lantern_3D");
        GameObject bulb;
        if (lanternPref != null)
        {
            bulb = Instantiate(lanternPref, transform);
            bulb.name = "LanternGlow";
            bulb.transform.position = pos;
            bulb.transform.rotation = bridgeRot;
        }
        else
        {
            bulb = CreatePrimitiveChild("LanternGlow", PrimitiveType.Sphere, pos, Quaternion.identity,
                new Vector3(0.18f, 0.22f, 0.18f), lanternGlowMaterial, withCollider: false);
        }
        Light l = bulb.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1.0f, 0.75f, 0.35f);
        l.range = 9.5f;
        l.intensity = 1.45f;
    }

    private GameObject CreatePrimitiveChild(string objName, PrimitiveType shape, Vector3 worldPos, Quaternion rot,
        Vector3 scale, Material mat, bool withCollider)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = objName;
        go.transform.SetParent(transform, false);
        go.transform.position = worldPos;
        go.transform.rotation = rot;
        go.transform.localScale = scale;
        if (!withCollider)
        {
            Collider c = go.GetComponent<Collider>();
            if (c != null) SafeDestroy(c);
        }
        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    private static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private void SpawnRepairNoteAt(Vector3 pos, Vector3 facingBridgeDir, string targetLabel)
    {
        Vector3 groundPos = pos;
        groundPos.y = GetGroundY(pos, pos.y);

        GameObject note = new GameObject($"BridgeRepairNote_{targetLabel}");
        note.transform.SetParent(transform, false);
        note.transform.position = groundPos;
        Vector3 flatLook = new Vector3(facingBridgeDir.x, 0f, facingBridgeDir.z);
        note.transform.rotation = flatLook.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(flatLook.normalized, Vector3.up)
            : Quaternion.identity;

        BoxCollider box = note.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 1.15f, -0.32f);
        box.size = new Vector3(1.5f, 1.8f, 0.7f);
        box.isTrigger = true;

        BridgeRepairNote rn = note.AddComponent<BridgeRepairNote>();
        rn.destinationName = targetLabel;
    }

    private void CreateOrActivateNavMeshLink()
    {
        if (navLink == null) navLink = GetComponent<NavMeshLink>();
        if (navLink == null) navLink = gameObject.AddComponent<NavMeshLink>();
        navLink.startPoint = transform.InverseTransformPoint(startPoint);
        navLink.endPoint = transform.InverseTransformPoint(endPoint);
        navLink.width = bridgeWidth;
        navLink.bidirectional = true;
        navLink.autoUpdate = false;
        navLink.UpdateLink();
    }

    public void RestoreSavedProgress(int savedBays, int savedHalfLogs, int savedRope)
    {
        EnsureDefaultMaterials();
        int targetBays = Mathf.Clamp(savedBays, 0, totalBays);
        while (completedBays < targetBays)
        {
            int startSeg = GetNextSegmentIndexStart();
            int maxExclusive = totalSegments - shoreStubSegments + 1;
            int endSeg = Mathf.Min(maxExclusive, startSeg + segmentsPerBay);
            for (int s = startSeg; s < endSeg; s++)
            {
                bool connectForward = (s + 1 < endSeg) || (endSeg >= maxExclusive);
                BuildSegmentGeometry(s, rebuildRopeToNext: connectForward);
                if (s == shoreStubSegments)
                    ConnectCurvedRopeBetweenSegments(s - 1, s);
            }
            completedBays++;
            if (completedBays >= totalBays || endSeg >= maxExclusive)
            {
                isCompleted = true;
                CreateOrActivateNavMeshLink();
            }
        }
        deliveredHalfLogs = isCompleted ? 0 : Mathf.Max(0, savedHalfLogs);
        deliveredRope = isCompleted ? 0 : Mathf.Max(0, savedRope);
        UpdateFrontierMarker();
    }
}
