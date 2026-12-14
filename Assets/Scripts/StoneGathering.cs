using UnityEngine;

/// <summary>
/// Attached to mineable rock boulders.
/// Requires Pickaxe to mine. Takes multiple hits, and on break shatters into
/// physical small rock and stone pickups scattered on the ground for the player to collect.
/// </summary>
public class StoneGathering : MonoBehaviour
{
    [Header("Durability")]
    public int hitsToDestroy = 3;
    private int currentHits = 0;

    [Header("Physical Pickup Drops (Prefabs)")]
    public GameObject pickupRockPrefab;
    public GameObject pickupStonePrefab;

    [Header("Drop Counts")]
    public int rockDropCount = 3;
    public int stoneDropCount = 2;

    [Header("Resource Items (Data)")]
    public ItemData stoneItemData;
    public int stoneAmount = 4;
    public ItemData rockItemData;
    public int rockAmount = 2;

    [Header("Bonus Resource Drop")]
    public ItemData bonusItemData;
    public int bonusAmount = 1;
    [Range(0f, 1f)] public float bonusDropChance = 0.5f;

    private static GameObject _cachedRockPrefab;
    private static GameObject _cachedStonePrefab;

    void Awake()
    {
        if (pickupRockPrefab == null)
        {
            if (_cachedRockPrefab == null)
                _cachedRockPrefab = AshboundAssetRegistry.GetPrefab("Pickup_Rock_Prefab") ??
                                    Resources.Load<GameObject>("DropPrefabs/Pickup_Rock");
            pickupRockPrefab = _cachedRockPrefab;
        }

        if (pickupStonePrefab == null)
        {
            if (_cachedStonePrefab == null)
                _cachedStonePrefab = AshboundAssetRegistry.GetPrefab("Pickup_Stone_Prefab") ??
                                     Resources.Load<GameObject>("DropPrefabs/Pickup_Stone");
            pickupStonePrefab = _cachedStonePrefab;
        }

        // Auto-assign rock and stone item data if null
        if (rockItemData == null)
            rockItemData = AshboundAssetRegistry.GetItem("rock");
        if (stoneItemData == null)
            stoneItemData = AshboundAssetRegistry.GetItem("stone");

        // Auto-assign bonus item data if null (e.g. coal or iron ore)
        if (bonusItemData == null)
            bonusItemData = AshboundAssetRegistry.GetItem("iron_ore") ?? AshboundAssetRegistry.GetItem("coal");
    }

    public void TakeHit(int power = 1)
    {
        currentHits += Mathf.Max(1, power);

        Vector3 hitDir = PlayerStats.LocalPlayer != null ? (transform.position - PlayerStats.LocalPlayer.transform.position).normalized : transform.forward;
        UpdateRockFractures(-hitDir, (float)currentHits / Mathf.Max(1, hitsToDestroy));
        AshboundVfxAndAnim.PlayHitSpringRecoil(this, transform, hitDir, 2.2f, 0.16f);
        AshboundVfxAndAnim.SpawnImpactBurst(
            transform.position + Vector3.up * 0.65f,
            -hitDir + Vector3.up * 0.6f,
            new Color(0.42f, 0.43f, 0.45f),
            new Color(0.68f, 0.62f, 0.45f),
            12, 3.8f, 0.085f);

        if (currentHits >= hitsToDestroy)
        {
            MineDown();
        }
    }

    private System.Collections.IEnumerator HitShakeRoutine()
    {
        Vector3 orig = transform.position;
        for (int i = 0; i < 4; i++)
        {
            transform.position = orig + Random.insideUnitSphere * 0.05f;
            yield return new WaitForSeconds(0.025f);
        }
        transform.position = orig;
    }

    private MeshFilter rockFilter;
    private MeshCollider rockMeshCollider;
    private Mesh runtimeRockMesh;
    private Vector3[] baseRockVerts;
    private float baseRockRadius = 1f;
    private Vector3 faultNormalA;
    private Vector3 faultNormalB;
    private float faultSeed;

    private void UpdateRockFractures(Vector3 faceDir, float damageRatio)
    {
        if (rockFilter == null)
        {
            MeshFilter[] mfs = GetComponentsInChildren<MeshFilter>(true);
            float bestVol = -1f;
            for (int i = 0; i < mfs.Length; i++)
            {
                if (mfs[i] == null || mfs[i].sharedMesh == null) continue;
                Bounds mb = mfs[i].sharedMesh.bounds;
                float vol = mb.size.x * mb.size.y * mb.size.z;
                if (vol > bestVol) { bestVol = vol; rockFilter = mfs[i]; }
            }
            rockMeshCollider = GetComponentInChildren<MeshCollider>(true);
        }

        Bounds wb = rockFilter != null ? rockFilter.GetComponent<Renderer>().bounds : new Bounds(transform.position + Vector3.up * 0.5f, Vector3.one);
        float radius = Mathf.Clamp(Mathf.Min(wb.extents.x, wb.extents.z) * 0.85f, 0.38f, 1.05f);

        // Directly deform the boulder's ACTUAL 3D mesh with wavy jagged cracks (no black capsule bars!)
        if (rockFilter != null && rockFilter.sharedMesh != null && rockFilter.sharedMesh.isReadable)
        {
            if (runtimeRockMesh == null)
            {
                runtimeRockMesh = SubdivideReadableMesh(rockFilter.sharedMesh, maxPasses: 2, minEdgeRatio: 0.22f, localYBandMin: float.MinValue, localYBandMax: float.MaxValue);
                runtimeRockMesh.name = rockFilter.sharedMesh.name + "_Fractured";
                rockFilter.sharedMesh = runtimeRockMesh;
                baseRockVerts = runtimeRockMesh.vertices;
                baseRockRadius = Mathf.Max(0.25f, runtimeRockMesh.bounds.extents.magnitude * 0.55f);

                Vector3 localHit = rockFilter.transform.InverseTransformDirection(faceDir).normalized;
                if (localHit.sqrMagnitude < 0.01f) localHit = Vector3.forward;
                Vector3 tang = Vector3.Cross(localHit, Vector3.up).normalized;
                if (tang.sqrMagnitude < 0.01f) tang = Vector3.right;
                faultNormalA = (tang + Vector3.up * 0.45f).normalized;
                faultNormalB = (Vector3.Cross(localHit, Vector3.right) + tang * 0.5f).normalized;
                faultSeed = Random.Range(0f, 12f);
            }

            if (baseRockVerts != null && baseRockVerts.Length > 0)
            {
                Vector3 center = runtimeRockMesh.bounds.center;
                Vector3[] deformed = new Vector3[baseRockVerts.Length];
                float p = Mathf.Clamp01(damageRatio);
                float grooveW = baseRockRadius * Mathf.Lerp(0.16f, 0.30f, p);
                float maxDepth = baseRockRadius * Mathf.Lerp(0.18f, 0.46f, p);
                float splitPush = baseRockRadius * 0.055f * p;

                for (int i = 0; i < baseRockVerts.Length; i++)
                {
                    Vector3 v = baseRockVerts[i];
                    Vector3 rel = v - center;

                    // Two crossing wavy zig-zag fault cracks curving organically through the boulder geometry
                    float waveA = Mathf.Sin(rel.y / baseRockRadius * 8.5f + faultSeed) * (baseRockRadius * 0.14f)
                                + Mathf.Cos(rel.z / baseRockRadius * 11f - faultSeed) * (baseRockRadius * 0.07f);
                    float dA = Mathf.Abs(Vector3.Dot(rel, faultNormalA) + waveA);

                    float waveB = Mathf.Sin(rel.x / baseRockRadius * 9.2f - faultSeed * 0.7f) * (baseRockRadius * 0.12f);
                    float dB = Mathf.Abs(Vector3.Dot(rel, faultNormalB) + waveB);

                    float bestD = Mathf.Min(dA, dB * 1.12f);
                    if (bestD < grooveW)
                    {
                        float t = 1f - (bestD / grooveW);
                        float sink = t * t * maxDepth;
                        Vector3 inward = rel.sqrMagnitude > 0.0001f ? -rel.normalized : Vector3.down;
                        v += inward * sink;
                    }
                    else
                    {
                        float sideSign = Mathf.Sign(Vector3.Dot(rel, faultNormalA) + waveA);
                        v += faultNormalA * (sideSign * splitPush);
                    }
                    deformed[i] = v;
                }

                runtimeRockMesh.vertices = deformed;
                runtimeRockMesh.RecalculateNormals();
                runtimeRockMesh.RecalculateBounds();
                if (rockMeshCollider != null && rockMeshCollider.sharedMesh == rockFilter.sharedMesh)
                {
                    rockMeshCollider.sharedMesh = null;
                    rockMeshCollider.sharedMesh = runtimeRockMesh;
                }
            }
        }

        // Clean organic stone pebble chips flying off
        if (Application.isPlaying)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material chipMat = new Material(urp) { color = new Color(0.42f, 0.39f, 0.35f) };
            for (int c = 0; c < 3; c++)
            {
                GameObject chunk = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                chunk.name = "RockPebble_FX";
                chunk.transform.position = wb.center + faceDir * (radius * 0.65f) + Random.insideUnitSphere * 0.15f;
                chunk.transform.localScale = new Vector3(Random.Range(0.08f, 0.13f), Random.Range(0.05f, 0.09f), Random.Range(0.09f, 0.14f));
                chunk.transform.rotation = Random.rotation;
                Destroy(chunk.GetComponent<Collider>());
                Renderer r = chunk.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = chipMat;
                Vector3 vel = (faceDir + Vector3.up * 0.7f + Random.insideUnitSphere * 0.5f) * Random.Range(2.2f, 3.6f);
                AshboundVfxAndAnim.AttachChipFall(chunk, vel, Random.insideUnitSphere * 340f, 0.85f);
            }
        }
    }

    public static Mesh SubdivideReadableMesh(Mesh source, int maxPasses, float minEdgeRatio, float localYBandMin, float localYBandMax, Transform meshSpaceTransform = null, Transform bandSpaceTransform = null)
    {
        Mesh clone = Object.Instantiate(source);
        Vector3[] verts = clone.vertices;
        Vector2[] uvs = clone.uv;
        bool hasUv = uvs != null && uvs.Length == verts.Length;
        bool useBandTransform = meshSpaceTransform != null && bandSpaceTransform != null;
        float minEdgeSq;
        if (useBandTransform)
        {
            minEdgeSq = Mathf.Pow(Mathf.Max(0.08f, minEdgeRatio * 4f), 2f);
        }
        else
        {
            float diag = Mathf.Max(0.3f, source.bounds.size.magnitude);
            minEdgeSq = Mathf.Pow(diag * minEdgeRatio, 2f);
        }

        int subCount = clone.subMeshCount;
        var subTris = new System.Collections.Generic.List<int>[subCount];
        for (int s = 0; s < subCount; s++) subTris[s] = new System.Collections.Generic.List<int>(clone.GetTriangles(s));

        var vList = new System.Collections.Generic.List<Vector3>(verts);
        var uvList = hasUv ? new System.Collections.Generic.List<Vector2>(uvs) : new System.Collections.Generic.List<Vector2>();

        for (int pass = 0; pass < maxPasses && vList.Count < 4500; pass++)
        {
            var midpointCache = new System.Collections.Generic.Dictionary<long, int>();
            int GetMid(int i0, int i1)
            {
                long key = i0 < i1 ? (((long)i0 << 32) | (uint)i1) : (((long)i1 << 32) | (uint)i0);
                if (midpointCache.TryGetValue(key, out int existing)) return existing;
                int idx = vList.Count;
                vList.Add((vList[i0] + vList[i1]) * 0.5f);
                if (hasUv) uvList.Add((uvList[i0] + uvList[i1]) * 0.5f);
                midpointCache[key] = idx;
                return idx;
            }

            for (int s = 0; s < subCount; s++)
            {
                var tris = subTris[s];
                var next = new System.Collections.Generic.List<int>(tris.Count * 2);
                for (int t = 0; t + 2 < tris.Count; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    Vector3 va = vList[a], vb = vList[b], vc = vList[c];
                    Vector3 b0 = useBandTransform ? bandSpaceTransform.InverseTransformPoint(meshSpaceTransform.TransformPoint(va)) : va;
                    Vector3 b1 = useBandTransform ? bandSpaceTransform.InverseTransformPoint(meshSpaceTransform.TransformPoint(vb)) : vb;
                    Vector3 b2 = useBandTransform ? bandSpaceTransform.InverseTransformPoint(meshSpaceTransform.TransformPoint(vc)) : vc;
                    float minY = Mathf.Min(b0.y, Mathf.Min(b1.y, b2.y));
                    float maxY = Mathf.Max(b0.y, Mathf.Max(b1.y, b2.y));
                    bool inBand = maxY >= localYBandMin && minY <= localYBandMax;
                    float maxE = Mathf.Max((b0 - b1).sqrMagnitude, Mathf.Max((b1 - b2).sqrMagnitude, (b2 - b0).sqrMagnitude));

                    if (inBand && maxE > minEdgeSq)
                    {
                        int ab = GetMid(a, b);
                        int bc = GetMid(b, c);
                        int ca = GetMid(c, a);
                        next.Add(a); next.Add(ab); next.Add(ca);
                        next.Add(ab); next.Add(b); next.Add(bc);
                        next.Add(ca); next.Add(bc); next.Add(c);
                        next.Add(ab); next.Add(bc); next.Add(ca);
                    }
                    else
                    {
                        next.Add(a); next.Add(b); next.Add(c);
                    }
                }
                subTris[s] = next;
            }
        }

        clone.vertices = vList.ToArray();
        if (hasUv) clone.uv = uvList.ToArray();
        for (int s = 0; s < subCount; s++) clone.SetTriangles(subTris[s], s);
        clone.RecalculateNormals();
        clone.RecalculateBounds();
        return clone;
    }

    private System.Collections.IEnumerator ChunkSplitRoutine(GameObject chunk, Vector3 vel, float groundY)
    {
        float t = 0f;
        Vector3 spin = Random.insideUnitSphere * 340f;
        while (t < 1.25f && chunk != null)
        {
            float dt = Time.deltaTime;
            t += dt;
            vel.y -= 12f * dt;
            Vector3 next = chunk.transform.position + vel * dt;
            if (next.y < groundY)
            {
                next.y = groundY;
                vel.x *= 0.45f;
                vel.z *= 0.45f;
                vel.y = Mathf.Abs(vel.y) * 0.25f;
            }
            chunk.transform.position = next;
            chunk.transform.Rotate(spin * dt);
            if (t > 0.85f) chunk.transform.localScale *= (1f - dt * 2.5f);
            yield return null;
        }
        if (chunk != null) Destroy(chunk);
    }

    private static void DestroySafe(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    void MineDown()
    {
        Debug.Log("[StoneGathering] Boulder shattered! Spawning physical rock and stone pickups on the ground...");

        // Disable all boulder colliders immediately so ground raycasts hit terrain, not this boulder!
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            c.enabled = false;
        }

        Vector3 dropOrigin = transform.position + Vector3.up * 0.4f;

        // 1. Spawn small rock pickups
        if (pickupRockPrefab != null && rockDropCount > 0)
        {
            for (int i = 0; i < rockDropCount; i++)
            {
                SpawnDrop(pickupRockPrefab, dropOrigin, rockItemData);
            }
        }

        // 2. Spawn small stone pickups
        if (pickupStonePrefab != null && stoneDropCount > 0)
        {
            for (int i = 0; i < stoneDropCount; i++)
            {
                SpawnDrop(pickupStonePrefab, dropOrigin, stoneItemData);
            }
        }

        // 3. Optional bonus rare mineral drop
        if (bonusItemData != null && Random.value <= bonusDropChance)
        {
            GameObject bonusPrefab = pickupRockPrefab ?? pickupStonePrefab;
            if (bonusPrefab != null)
            {
                SpawnDrop(bonusPrefab, dropOrigin, bonusItemData);
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🪨 Boulder shattered! Pick up loose rocks and stones!", 2.5f);
        }

        // Hide visuals and disable collisions, then destroy after drop animation completes
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        Destroy(gameObject, 0.7f);
    }

    private GameObject SpawnDrop(GameObject prefab, Vector3 origin, ItemData itemData)
    {
        Vector3 scatter = new Vector3(
            Random.Range(-1.5f, 1.5f),
            0f,
            Random.Range(-1.5f, 1.5f)
        );
        Vector3 targetPos = origin + scatter;

        // Surface raycast against terrain to find exact ground landing height
        if (Physics.Raycast(origin + scatter + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 40f, ~0, QueryTriggerInteraction.Ignore))
        {
            targetPos = hit.point + Vector3.up * 0.08f;
        }

        GameObject drop = Instantiate(prefab, origin, Quaternion.Euler(0, Random.Range(0f, 360f), 0));

        // Configure WorldPickup with item data and enforce strictly manual [E] pickup
        WorldPickup wp = drop.GetComponent<WorldPickup>();
        if (wp == null) wp = drop.AddComponent<WorldPickup>();
        if (itemData != null) wp.itemData = itemData;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        // Ensure generous trigger SphereCollider for [E] prompt interaction
        SphereCollider sc = drop.GetComponent<SphereCollider>();
        if (sc == null) sc = drop.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 1.4f;

        // Remove any dynamic rigidbodies so drops never roll endlessly down slopes
        Rigidbody rb = drop.GetComponent<Rigidbody>();
        if (rb != null) Destroy(rb);

        // Ensure Interactable layer on drop and all children for crosshair aiming
        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            drop.layer = interactLayer;
            foreach (Transform child in drop.transform)
            {
                child.gameObject.layer = interactLayer;
            }
        }

        // Procedural smooth 2-step hop hosted on the drop itself so boulder destruction never strands drops mid-air
        var hopper = drop.AddComponent<DropPopHopAnimator>();
        hopper.Begin(origin, targetPos);

        return drop;
    }

    private class DropPopHopAnimator : MonoBehaviour
    {
        private Vector3 startPos;
        private Vector3 targetPos;
        private Vector3 bounceTarget;
        private float elapsed;
        private int phase;
        private const float Duration1 = 0.35f;
        private const float Duration2 = 0.18f;

        public void Begin(Vector3 start, Vector3 target)
        {
            startPos = start;
            targetPos = target;
            Vector3 flatDelta = target - start;
            flatDelta.y = 0f;
            bounceTarget = target + (flatDelta.sqrMagnitude > 0.001f ? flatDelta.normalized * 0.20f : Vector3.zero);
            if (Physics.Raycast(bounceTarget + Vector3.up * 4f, Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore))
            {
                bounceTarget.y = hit.point.y + 0.08f;
            }
            elapsed = 0f;
            phase = 1;
        }

        private void Update()
        {
            if (phase == 0) return;
            elapsed += Time.deltaTime;
            if (phase == 1)
            {
                float t = Mathf.Clamp01(elapsed / Duration1);
                Vector3 horizontal = Vector3.Lerp(startPos, targetPos, t);
                float arc = 4f * t * (1f - t) * 0.50f;
                transform.position = new Vector3(horizontal.x, horizontal.y + arc, horizontal.z);
                if (t >= 1f)
                {
                    elapsed = 0f;
                    phase = 2;
                }
            }
            else if (phase == 2)
            {
                float t = Mathf.Clamp01(elapsed / Duration2);
                Vector3 horizontal = Vector3.Lerp(targetPos, bounceTarget, t);
                float arc = 4f * t * (1f - t) * 0.12f;
                transform.position = new Vector3(horizontal.x, horizontal.y + arc, horizontal.z);
                if (t >= 1f)
                {
                    transform.position = bounceTarget;
                    WorldPickup wp = GetComponent<WorldPickup>();
                    if (wp != null) wp.SnapToGround();
                    phase = 0;
                    Destroy(this);
                }
            }
        }
    }
}
