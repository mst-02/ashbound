using UnityEngine;

public enum TreeKind
{
    Oak,
    Pine,
    Birch
}

public class TreeGathering : MonoBehaviour
{
    [Header("Tree Variety")]
    public TreeKind treeKind = TreeKind.Oak;

    [Header("Durability")]
    public int hitsToDestroy = 3;
    private int currentHits = 0;
    private bool isFalling = false;

    [Header("Resource Drops")]
    [Tooltip("Primary wood item dropped on the ground upon chopping down.")]
    public ItemData woodItemData;
    public int woodAmount = 3;

    [Tooltip("Secondary resource (e.g. Sticks) that drops from trees.")]
    public ItemData stickItemData;
    public int stickAmount = 2;

    [Tooltip("Variety bonus resource (e.g. Dry Wood for Birch, Leaves for Pine).")]
    public ItemData bonusItemData;
    public int bonusAmount = 1;

    [Tooltip("Leaves always shed from felled trees (used as fuel & shelter crafting).")]
    public ItemData leavesItemData;
    public int leavesAmount = 2;

    [Header("Drop Prefabs (Auto-Loaded)")]
    public GameObject woodDropPrefab;
    public GameObject stickDropPrefab;

    private static GameObject _cachedWoodPrefab;
    private static GameObject _cachedStickPrefab;

    void Awake()
    {
        if (hitsToDestroy >= 4) hitsToDestroy = 3;
        if (woodItemData == null) woodItemData = AshboundAssetRegistry.GetItem("wood");
        if (stickItemData == null) stickItemData = AshboundAssetRegistry.GetItem("stick");
        if (leavesItemData == null) leavesItemData = AshboundAssetRegistry.GetItem("leaves");

        // Auto-load drop prefabs if not assigned via Inspector
        if (woodDropPrefab == null)
        {
            if (_cachedWoodPrefab == null)
                _cachedWoodPrefab = AshboundAssetRegistry.GetPrefab("Drop_Wood_Prefab") ?? Resources.Load<GameObject>("DropPrefabs/Drop_Wood");
            woodDropPrefab = _cachedWoodPrefab;
        }
        if (stickDropPrefab == null)
        {
            if (_cachedStickPrefab == null)
                _cachedStickPrefab = AshboundAssetRegistry.GetPrefab("Drop_Stick_Prefab") ?? Resources.Load<GameObject>("DropPrefabs/Drop_Stick");
            stickDropPrefab = _cachedStickPrefab;
        }

        // Lift any hanging apples cleanly up into the foliage crown so they sit nestled inside green leaves
        foreach (AppleInteractable apple in GetComponentsInChildren<AppleInteractable>(true))
        {
            if (apple == null || apple.isDetached) continue;
            Vector3 lp = apple.transform.localPosition;
            if (lp.y < 6.6f)
            {
                float lift = Mathf.Max(1.25f, 7.05f - lp.y);
                apple.transform.localPosition = new Vector3(lp.x * 1.25f, lp.y + lift, lp.z * 1.25f);
            }
        }
    }

    public void TakeHit()
    {
        TakeHit(PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform.position : transform.position - transform.forward);
    }

    public void TakeHit(Vector3 attackerPos, float? hitWorldY = null)
    {
        if (isFalling) return;
        currentHits++;
        Debug.Log($"[TreeGathering] {treeKind} Tree hit: {currentHits}/{hitsToDestroy}");

        Vector3 chopDir = transform.position - attackerPos;
        chopDir.y = 0f;
        if (chopDir.sqrMagnitude < 0.01f) chopDir = transform.forward;
        chopDir.Normalize();

        float cutY = hitWorldY.HasValue ? Mathf.Clamp(hitWorldY.Value, transform.position.y + 0.45f, transform.position.y + 2.05f) : (transform.position.y + 1.15f);

        // Hit recoil shake + clean flush heartwood cut notch right at hit zone + wood splinter chips
        UpdateTrunkChopVisuals(-chopDir, (float)currentHits / Mathf.Max(1, hitsToDestroy), cutY);
        AshboundVfxAndAnim.PlayHitSpringRecoil(this, transform, chopDir, 7.5f, 0.34f);
        AshboundVfxAndAnim.SpawnImpactBurst(
            new Vector3(transform.position.x, cutY, transform.position.z) - chopDir * 0.32f,
            -chopDir + Vector3.up * 0.45f,
            new Color(0.76f, 0.56f, 0.30f),
            new Color(0.32f, 0.21f, 0.12f),
            10, 3.6f, 0.075f);

        // Tree impact vibration: dislodge a hanging apple if present
        AppleInteractable[] hangingApples = GetComponentsInChildren<AppleInteractable>();
        if (hangingApples != null && hangingApples.Length > 0)
        {
            foreach (var apple in hangingApples)
            {
                if (!apple.isDetached)
                {
                    apple.DetachAndDrop();
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowTemporaryPrompt("🍎 Apple shook loose and fell to the ground!", 1.4f);
                    }
                    break;
                }
            }
        }

        // 3-Hit progression (no noisy hit-count prompts on screen!)
        if (currentHits >= hitsToDestroy)
        {
            ChopDown(chopDir);
        }
    }

    private MeshFilter trunkFilter;
    private Mesh runtimeTreeMesh;
    private Vector3[] baseTreeVerts;
    private float lockedLocalCutY;
    private Vector3 lockedLocalFaceDir;
    private Quaternion baseTreeRot;
    private bool baseRotCaptured = false;
    private GameObject heartwoodCoreObj;
    private Mesh heartwoodCoreMesh;
    private float cachedEstTrunkRadius = 0.28f;
    private Vector2 cachedTrunkCenterXZ = Vector2.zero;

    private void UpdateTrunkChopVisuals(Vector3 faceDir, float damageRatio, float hitWorldY)
    {
        if (!baseRotCaptured)
        {
            baseTreeRot = transform.rotation;
            baseRotCaptured = true;
        }

        float p = Mathf.Clamp01(damageRatio);

        // Locate the actual Trunk MeshFilter (crossing hitWorldY, never canopy/leaves/apples!) & carve an authentic directional V-notch directly into it
        if (trunkFilter == null)
        {
            MeshFilter[] mfs = GetComponentsInChildren<MeshFilter>(true);
            float bestScore = float.MinValue;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                string lower = mfs[i].gameObject.name.ToLowerInvariant();
                if (lower.Contains("apple") || lower.Contains("leaf") || lower.Contains("leaves") ||
                    lower.Contains("canopy") || lower.Contains("foliage") || lower.Contains("crown"))
                    continue;

                Renderer mr = mfs[i].GetComponent<Renderer>();
                float worldMinY = mr != null ? mr.bounds.min.y : transform.position.y;
                float worldMaxY = mr != null ? mr.bounds.max.y : transform.position.y + 4f;
                float worldSpanY = worldMaxY - worldMinY;
                float score = worldSpanY;
                if (worldMinY <= hitWorldY + 0.45f && worldMaxY >= hitWorldY - 0.35f) score += 100f;
                if (lower.Contains("trunk") || lower.Contains("bark") || lower.Contains("stem") || lower.Contains("wood")) score += 50f;
                if (score > bestScore)
                {
                    bestScore = score;
                    trunkFilter = mfs[i];
                }
            }
            if (trunkFilter == null)
            {
                for (int i = 0; i < mfs.Length; i++)
                {
                    if (mfs[i] != null && mfs[i].sharedMesh != null && !mfs[i].gameObject.name.ToLowerInvariant().Contains("apple"))
                    {
                        trunkFilter = mfs[i];
                        break;
                    }
                }
            }
        }

        if (trunkFilter != null && trunkFilter.sharedMesh != null && trunkFilter.sharedMesh.isReadable)
        {
            if (runtimeTreeMesh == null)
            {
                Vector3 worldCut = new Vector3(transform.position.x, hitWorldY, transform.position.z);
                lockedLocalCutY = transform.InverseTransformPoint(worldCut).y;
                lockedLocalFaceDir = transform.InverseTransformDirection(faceDir);
                lockedLocalFaceDir.y = 0f;
                if (lockedLocalFaceDir.sqrMagnitude < 0.001f) lockedLocalFaceDir = Vector3.forward;
                lockedLocalFaceDir.Normalize();

                runtimeTreeMesh = StoneGathering.SubdivideReadableMesh(
                    trunkFilter.sharedMesh, maxPasses: 4, minEdgeRatio: 0.018f,
                    localYBandMin: lockedLocalCutY - 0.85f,
                    localYBandMax: lockedLocalCutY + 0.85f,
                    meshSpaceTransform: trunkFilter.transform,
                    bandSpaceTransform: transform);
                runtimeTreeMesh.name = trunkFilter.sharedMesh.name + "_Chopped";
                trunkFilter.sharedMesh = runtimeTreeMesh;
                baseTreeVerts = runtimeTreeMesh.vertices;
            }

            if (baseTreeVerts != null && baseTreeVerts.Length > 0)
            {
                // Work cleanly in TreeGathering root space so Blender/FBX child rotations (-90 X) or 100x scales never skew the cut!
                Vector3[] rootVerts = new Vector3[baseTreeVerts.Length];
                Vector2 trunkCenterXZ = Vector2.zero;
                int trunkSamples = 0;
                for (int i = 0; i < baseTreeVerts.Length; i++)
                {
                    Vector3 rv = transform.InverseTransformPoint(trunkFilter.transform.TransformPoint(baseTreeVerts[i]));
                    rootVerts[i] = rv;
                    if (Mathf.Abs(rv.y - lockedLocalCutY) <= 1.05f)
                    {
                        trunkCenterXZ.x += rv.x;
                        trunkCenterXZ.y += rv.z;
                        trunkSamples++;
                    }
                }
                if (trunkSamples > 0) trunkCenterXZ /= trunkSamples;
                cachedTrunkCenterXZ = trunkCenterXZ;

                float radSum = 0f;
                int radSamples = 0;
                for (int i = 0; i < rootVerts.Length; i++)
                {
                    if (Mathf.Abs(rootVerts[i].y - lockedLocalCutY) <= 0.18f)
                    {
                        float d = Vector2.Distance(new Vector2(rootVerts[i].x, rootVerts[i].z), trunkCenterXZ);
                        if (d > 0.05f && d < 2.25f)
                        {
                            radSum += d;
                            radSamples++;
                        }
                    }
                }
                if (radSamples > 0) cachedEstTrunkRadius = Mathf.Clamp(radSum / radSamples, 0.14f, 1.35f);

                // Clean 3-stage chopping progression: Hit 1 shows inner pale core cleanly, Hit 2 cuts deeper, Hit 3 fells tree
                float halfWedgeY = Mathf.Lerp(0.36f, 0.58f, p);
                float carveDepth = Mathf.Lerp(0.72f, 0.96f, p);
                Vector2 dirXZ = new Vector2(lockedLocalFaceDir.x, lockedLocalFaceDir.z).normalized;

                Vector3[] deformed = new Vector3[baseTreeVerts.Length];
                for (int i = 0; i < baseTreeVerts.Length; i++)
                {
                    Vector3 rv = rootVerts[i];
                    float dy = Mathf.Abs(rv.y - lockedLocalCutY);
                    if (dy < halfWedgeY)
                    {
                        Vector2 rXZ = new Vector2(rv.x - trunkCenterXZ.x, rv.z - trunkCenterXZ.y);
                        float rad = rXZ.magnitude;
                        if (rad > 0.001f)
                        {
                            float align = Vector2.Dot(rXZ / rad, dirXZ);
                            if (align > -0.15f)
                            {
                                // Pull entire front +-66 deg bark face deep to center so inner pale wood shows cleanly with zero cheek bulges!
                                float angularWeight = Mathf.Clamp01((align + 0.15f) / 0.55f);
                                float wedgeProfile = Mathf.Pow(1f - (dy / halfWedgeY), 0.42f);
                                float inwardRatio = carveDepth * angularWeight * wedgeProfile;
                                rv.x = Mathf.Lerp(rv.x, trunkCenterXZ.x, inwardRatio);
                                rv.z = Mathf.Lerp(rv.z, trunkCenterXZ.y, inwardRatio);
                                rv.y = Mathf.Lerp(rv.y, lockedLocalCutY, inwardRatio * 0.25f);
                            }
                        }
                    }
                    deformed[i] = trunkFilter.transform.InverseTransformPoint(transform.TransformPoint(rv));
                }

                runtimeTreeMesh.vertices = deformed;
                runtimeTreeMesh.RecalculateNormals();
                runtimeTreeMesh.RecalculateBounds();

                UpdateInnerHeartwoodCore(p, halfWedgeY, trunkCenterXZ, cachedEstTrunkRadius);
            }
        }

        Vector3 leanAxis = Vector3.Cross(Vector3.up, -faceDir).normalized;
        if (leanAxis.sqrMagnitude > 0.01f && !isFalling)
        {
            transform.rotation = Quaternion.AngleAxis(p * 4.5f, leanAxis) * baseTreeRot;
        }

        if (Application.isPlaying)
        {
            Vector3 spawnPos = new Vector3(transform.position.x, hitWorldY, transform.position.z) + faceDir * 0.34f;
            SpawnTumblingBarkChip(spawnPos, faceDir);
        }
    }

    private void UpdateInnerHeartwoodCore(float damageRatio, float halfWedgeY, Vector2 centerXZ, float estRadius)
    {
        if (heartwoodCoreObj == null)
        {
            heartwoodCoreObj = new GameObject("HeartwoodPeelCore");
            heartwoodCoreObj.transform.SetParent(transform, false);
            MeshFilter mf = heartwoodCoreObj.AddComponent<MeshFilter>();
            MeshRenderer mr = heartwoodCoreObj.AddComponent<MeshRenderer>();
            heartwoodCoreMesh = BuildTaperedHeartwoodMesh();
            mf.sharedMesh = heartwoodCoreMesh;

            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material coreMat = new Material(urp);
            Color paleHeartwood = new Color(0.85f, 0.70f, 0.44f);
            if (coreMat.HasProperty("_BaseColor")) coreMat.SetColor("_BaseColor", paleHeartwood);
            if (coreMat.HasProperty("_Color")) coreMat.SetColor("_Color", paleHeartwood);
            if (coreMat.HasProperty("_Smoothness")) coreMat.SetFloat("_Smoothness", 0.14f);
            mr.sharedMaterial = coreMat;
        }

        // Tapered pale inner wood sits cleanly between retracted front bark (~0.10R) & intact back/side bark (1.0R), narrowing per hit with zero cheek bulge!
        float coreRad = estRadius * Mathf.Lerp(0.82f, 0.58f, damageRatio);
        float coreHalfH = halfWedgeY * 0.72f;
        heartwoodCoreObj.transform.localPosition = new Vector3(centerXZ.x, lockedLocalCutY, centerXZ.y);
        heartwoodCoreObj.transform.localRotation = Quaternion.identity;
        heartwoodCoreObj.transform.localScale = new Vector3(coreRad, coreHalfH, coreRad);
    }

    private static Mesh BuildTaperedHeartwoodMesh()
    {
        // Unit height [-1..+1], normalized middle radius 1.0 tapering down to 0.48 at top & bottom caps so caps stay hidden inside bark lips
        const int seg = 16;
        float[] ringY = { -1f, -0.58f, 0f, 0.58f, 1f };
        float[] ringR = { 0.48f, 0.92f, 1.00f, 0.92f, 0.48f };
        int rows = ringY.Length;

        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        for (int r = 0; r < rows; r++)
        {
            for (int s = 0; s < seg; s++)
            {
                float a = (s / (float)seg) * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * ringR[r], ringY[r], Mathf.Sin(a) * ringR[r]));
            }
        }
        for (int r = 0; r < rows - 1; r++)
        {
            for (int s = 0; s < seg; s++)
            {
                int ns = (s + 1) % seg;
                int a = r * seg + s;
                int b = r * seg + ns;
                int c = (r + 1) * seg + ns;
                int d = (r + 1) * seg + s;
                tris.Add(a); tris.Add(d); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(b);
            }
        }
        int botC = verts.Count; verts.Add(new Vector3(0f, -1f, 0f));
        int topC = verts.Count; verts.Add(new Vector3(0f, 1f, 0f));
        for (int s = 0; s < seg; s++)
        {
            int ns = (s + 1) % seg;
            tris.Add(botC); tris.Add(s); tris.Add(ns);
            tris.Add(topC); tris.Add((rows - 1) * seg + ns); tris.Add((rows - 1) * seg + s);
        }

        Mesh m = new Mesh { name = "HeartwoodPeelCoreMesh" };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private static void DestroySafe(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    private void SpawnTumblingBarkChip(Vector3 origin, Vector3 outDir)
    {
        GameObject chip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chip.name = "BarkChip_FX";
        chip.transform.position = origin;
        chip.transform.localScale = new Vector3(0.08f, 0.025f, 0.13f);
        Destroy(chip.GetComponent<Collider>());
        Renderer r = chip.GetComponent<Renderer>();
        if (r != null)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            r.sharedMaterial = new Material(urp) { color = new Color(0.32f, 0.20f, 0.11f) };
        }
        StartCoroutine(TumbleAndFadeRoutine(chip, (outDir + Vector3.up * 0.9f + Random.insideUnitSphere * 0.45f) * 3.1f));
    }

    private System.Collections.IEnumerator TumbleAndFadeRoutine(GameObject chip, Vector3 vel)
    {
        float t = 0f;
        Vector3 spin = new Vector3(Random.Range(180f, 420f), Random.Range(120f, 340f), Random.Range(140f, 360f));
        while (t < 1.1f && chip != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= 11f * dt;
            chip.transform.position += vel * dt;
            chip.transform.Rotate(spin * dt);
            if (t > 0.7f)
            {
                float s = Mathf.Max(0f, 1f - (t - 0.7f) / 0.4f);
                chip.transform.localScale *= (1f - dt * 2.2f);
            }
            yield return null;
        }
        if (chip != null) Destroy(chip);
    }

    void ChopDown(Vector3 fallDir)
    {
        isFalling = true;
        Debug.Log("[TreeGathering] Tree felled! Toppling tree before spawning resources...");

        // Detach any remaining hanging apples cleanly so they fall first
        AppleInteractable[] remainingApples = GetComponentsInChildren<AppleInteractable>();
        foreach (var apple in remainingApples)
        {
            if (!apple.isDetached)
            {
                apple.DetachAndDrop();
            }
        }

        AshboundAudioManager.PlayTreeFallSound();
        AshboundVfxAndAnim.PlayTreeFellAndDestroy(this, gameObject, fallDir, SpawnFelledLoot);
    }

    private void SpawnFelledLoot()
    {
        Vector3 dropOrigin = transform.position + Vector3.up * 1.5f;

        // Spawn wood drops
        if (woodItemData != null && woodAmount > 0)
        {
            for (int i = 0; i < woodAmount; i++)
            {
                SpawnDrop(woodDropPrefab, woodItemData, dropOrigin);
            }
        }

        // Spawn stick drops
        if (stickItemData != null && stickAmount > 0)
        {
            for (int i = 0; i < stickAmount; i++)
            {
                SpawnDrop(stickDropPrefab, stickItemData, dropOrigin);
            }
        }

        // Spawn leaves drops
        if (leavesItemData != null && leavesAmount > 0)
        {
            for (int i = 0; i < leavesAmount; i++)
            {
                SpawnDrop(null, leavesItemData, dropOrigin);
            }
        }

        // Spawn bonus drops
        if (bonusItemData != null && bonusAmount > 0 && bonusItemData != leavesItemData)
        {
            for (int i = 0; i < bonusAmount; i++)
            {
                SpawnDrop(null, bonusItemData, dropOrigin);
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"Tree felled! +{woodAmount} Logs (hit with Axe to split), +{stickAmount} Sticks, +{leavesAmount} Leaves!", 3.2f);
        }

        if (TreeBiomeManager.Instance != null)
        {
            TreeBiomeManager.Instance.OnTreeChoppedDown(treeKind, transform.position);
        }
    }

    private void SpawnDrop(GameObject prefab, ItemData item, Vector3 origin)
    {
        // Add small random offset to scatter drops
        Vector3 scatter = new Vector3(
            Random.Range(-1.2f, 1.2f),
            0f,
            Random.Range(-1.2f, 1.2f)
        );

        Vector3 spawnPos = origin + scatter;
        // Project to ground so drops are resting cleanly on the terrain surface
        if (Physics.Raycast(origin + scatter + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
        {
            spawnPos.y = hit.point.y + 0.06f;
        }

        Quaternion spawnRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject drop;

        if (prefab != null)
        {
            drop = Instantiate(prefab, spawnPos, spawnRot);
        }
        else
        {
            // Fallback: create a simple procedural cube pickup
            drop = CreateFallbackDrop(item, spawnPos, spawnRot);
        }

        // Ensure WorldPickup is present and configured
        WorldPickup wp = drop.GetComponent<WorldPickup>();
        if (wp == null) wp = drop.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        // Ensure trigger collider for [E] interaction
        SphereCollider sc = drop.GetComponent<SphereCollider>();
        if (sc == null) sc = drop.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        if (sc.radius < 1.2f) sc.radius = 1.4f;

        // Remove any obsolete bobbing animation
        DropBobAnimation anim = drop.GetComponent<DropBobAnimation>();
        if (anim != null) Destroy(anim);

        // Allow Logs (wood) to be split in half by striking them with an Axe!
        if (item == woodItemData && drop.GetComponent<WorldLogSplitting>() == null)
        {
            drop.AddComponent<WorldLogSplitting>();
        }

        WorldDropHelper.SnapTransformToGround(drop.transform, 0.05f);

        // Set Interactable layer if available
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            drop.layer = interactLayer;
            foreach (Transform child in drop.transform)
            {
                child.gameObject.layer = interactLayer;
            }
        }
    }

    private GameObject CreateFallbackDrop(ItemData item, Vector3 pos, Quaternion rot)
    {
        GameObject drop = new GameObject($"Drop_{item.itemName}");
        drop.transform.position = pos;
        drop.transform.rotation = rot;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "VisualModel";
        visual.transform.SetParent(drop.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localScale = new Vector3(0.25f, 0.25f, 0.5f);

        // Remove default box collider from primitive
        Collider col = visual.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // Wood brown color
        Renderer r = visual.GetComponent<Renderer>();
        if (r != null)
        {
            Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = new Color(0.45f, 0.28f, 0.14f);
            r.material = mat;
        }

        return drop;
    }
}
