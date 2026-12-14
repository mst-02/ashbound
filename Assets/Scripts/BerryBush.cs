using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Interactive berry bush with clearly visible hanging berry clusters and 3-stage harvesting:
/// - Displays 3 distinct outer berry clusters hanging around the foliage perimeter.
/// - Harvested across 3 presses of [E], visibly removing one cluster per pick, then regrowing gradually.
/// - Still choppable with Axe (2 hits) for Sticks & Fiber.
/// </summary>
public class BerryBush : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    public ItemData berryItem;
    public ItemData stickItem;
    public ItemData fiberItem;

    [Header("Multi-Stage Harvest State")]
    public int maxGathers = 3;
    public int remainingGathers = 3;
    public int berriesPerGather = 1;
    public float regrowthTime = 110f;

    [Header("Durability (Axe Chopping)")]
    public int hitsToDestroy = 2;
    private int currentHits = 0;

    [Header("Visual References")]
    public GameObject berriesVisual;
    private readonly List<GameObject> berryClusterNodes = new List<GameObject>();
    private float regrowTimer = 0f;

    public bool HasAnyBerries => remainingGathers > 0;

    void Awake()
    {
        EnsureReferences();
        EnsureVisibleHangingClusters();
    }

    void Start()
    {
        UpdateVisuals();
    }

    void Update()
    {
        if (remainingGathers < maxGathers)
        {
            regrowTimer += Time.deltaTime;
            if (regrowTimer >= regrowthTime)
            {
                regrowTimer = 0f;
                remainingGathers = Mathf.Min(maxGathers, remainingGathers + 1);
                UpdateVisuals();
            }
        }
    }

    private void EnsureReferences()
    {
        if (berriesVisual == null)
        {
            Transform t = transform.Find("BerriesCluster");
            if (t != null) berriesVisual = t.gameObject;
        }

        if (berryItem == null) berryItem = AshboundAssetRegistry.GetItem("wild_berries");
        if (stickItem == null) stickItem = AshboundAssetRegistry.GetItem("stick");
        if (fiberItem == null) fiberItem = AshboundAssetRegistry.GetItem("fiber");
    }

    /// <summary>
    /// Guarantees bright, unmistakable 3D berry clusters protrude clearly outside the bush foliage spheres
    /// so every bush in SampleScene is visibly laden with ripe berries across 3 harvest points.
    /// </summary>
    public void EnsureVisibleHangingClusters()
    {
        if (berryClusterNodes.Count >= maxGathers) return;

        if (berriesVisual == null)
        {
            GameObject clusterParent = new GameObject("BerriesCluster");
            clusterParent.transform.SetParent(transform, false);
            berriesVisual = clusterParent;
        }
        berriesVisual.SetActive(true);

        // Hide old buried BerriesCluster mesh renderer if it had no distinct child cluster nodes
        MeshRenderer rootMr = berriesVisual.GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;

        if (berriesVisual.transform.Find("BerryCluster_0") != null && berriesVisual.transform.childCount >= maxGathers)
        {
            berryClusterNodes.Clear();
            for (int i = 0; i < berriesVisual.transform.childCount; i++)
                berryClusterNodes.Add(berriesVisual.transform.GetChild(i).gameObject);
            return;
        }
        // Clear any legacy hidden/buried berries before spawning 3 visible outer hanging clusters
        for (int i = berriesVisual.transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediateNoPlay(berriesVisual.transform.GetChild(i).gameObject);
        }

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material ripeBerryMat = new Material(sh) { color = new Color(0.84f, 0.12f, 0.34f) };
        ripeBerryMat.EnableKeyword("_EMISSION");
        ripeBerryMat.SetColor("_EmissionColor", new Color(0.24f, 0.02f, 0.08f));
        if (ripeBerryMat.HasProperty("_Smoothness")) ripeBerryMat.SetFloat("_Smoothness", 0.75f);

        Material darkBerryMat = new Material(sh) { color = new Color(0.46f, 0.08f, 0.42f) };
        if (darkBerryMat.HasProperty("_Smoothness")) darkBerryMat.SetFloat("_Smoothness", 0.72f);

        // Nest berries cleanly ON the outer green foliage shell (raycast/surface fitted so never buried or floating)
        float outerR = 0.48f;
        Transform foliage = transform.Find("Foliage");
        Bounds fb = new Bounds(transform.position + Vector3.up * 0.48f, Vector3.one * 0.96f);
        if (foliage != null)
        {
            MeshRenderer fmr = foliage.GetComponent<MeshRenderer>();
            if (fmr != null)
            {
                fb = fmr.bounds;
                outerR = Mathf.Clamp(Mathf.Min(fb.extents.x, fb.extents.z) * 0.86f, 0.44f, 0.62f);
            }
        }

        berryClusterNodes.Clear();
        Collider bushCol = GetComponent<Collider>();
        float[] heights = { 0.56f, 0.46f, 0.60f };
        float[] azimuths = { 135f, 240f, 355f };
        for (int c = 0; c < maxGathers; c++)
        {
            float ang = azimuths[c % azimuths.Length] * Mathf.Deg2Rad;
            Vector3 radialDir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Vector3 branchPos = new Vector3(radialDir.x * outerR, heights[c % heights.Length], radialDir.z * outerR);
            if (bushCol != null)
            {
                Vector3 rayOrigin = transform.TransformPoint(new Vector3(radialDir.x * 1.4f, heights[c % heights.Length], radialDir.z * 1.4f));
                Vector3 rayTarget = transform.TransformPoint(new Vector3(0f, heights[c % heights.Length], 0f));
                if (bushCol.Raycast(new Ray(rayOrigin, (rayTarget - rayOrigin).normalized), out RaycastHit bHit, 2.0f))
                {
                    branchPos = transform.InverseTransformPoint(bHit.point + (rayTarget - rayOrigin).normalized * 0.04f);
                }
            }

            GameObject cluster = new GameObject($"BerryCluster_{c}");
            cluster.transform.SetParent(berriesVisual.transform, false);
            cluster.transform.localPosition = branchPos;

            // Each cluster is 3 plump hanging berries visible from 360 degrees
            Vector3[] offsets = { new(0f, 0f, 0f), new(0.065f, -0.045f, 0.03f), new(-0.055f, -0.055f, 0.04f) };
            for (int b = 0; b < offsets.Length; b++)
            {
                GameObject berry = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                berry.name = $"Berry_{b}";
                berry.transform.SetParent(cluster.transform, false);
                berry.transform.localPosition = offsets[b];
                berry.transform.localScale = Vector3.one * (b == 0 ? 0.115f : 0.095f);
                DestroyImmediateNoPlay(berry.GetComponent<Collider>());
                berry.GetComponent<Renderer>().sharedMaterial = (b % 2 == 0) ? ripeBerryMat : darkBerryMat;
            }
            berryClusterNodes.Add(cluster);
        }
    }

    private static void DestroyImmediateNoPlay(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    public string GetInteractionPrompt()
    {
        if (remainingGathers > 0)
        {
            return $"🫐 [E] Pick Wild Berries ({remainingGathers}/{maxGathers})";
        }
        return "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (remainingGathers <= 0) return;

        int amount = Mathf.Max(1, berriesPerGather + (Random.value > 0.55f ? 1 : 0));
        remainingGathers = Mathf.Max(0, remainingGathers - 1);
        regrowTimer = 0f;

        if (Inventory.Instance != null && berryItem != null)
        {
            Inventory.Instance.AddItem(berryItem, amount);
        }
        else if (berryItem != null)
        {
            SpawnDrop(berryItem, amount, transform.position + Vector3.up * 0.4f);
        }

        UpdateVisuals();
        AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.12f, 0.20f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.52f, Vector3.up,
            new Color(0.24f, 0.56f, 0.22f), new Color(0.84f, 0.14f, 0.36f), 8, 2.5f, 0.055f);

        if (UIManager.Instance != null)
        {
            string remainNote = remainingGathers > 0 ? $"({remainingGathers}/{maxGathers} left on bush)" : "(Bush harvested clean — regrowing)";
            UIManager.Instance.ShowTemporaryPrompt($"🫐 Picked +{amount} Wild Berries! {remainNote}", 2.0f);
        }
    }

    public void RegrowBerries()
    {
        remainingGathers = maxGathers;
        regrowTimer = 0f;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (berriesVisual != null)
        {
            berriesVisual.SetActive(true);
            for (int i = 0; i < berryClusterNodes.Count; i++)
            {
                if (berryClusterNodes[i] != null)
                {
                    berryClusterNodes[i].SetActive(i < remainingGathers);
                }
            }
        }
    }

    public void TakeHit()
    {
        currentHits++;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"🌿 Clearing Bush... ({currentHits}/{hitsToDestroy})", 0.8f);
        }

        Vector3 hitDir = PlayerStats.LocalPlayer != null ? (transform.position - PlayerStats.LocalPlayer.transform.position).normalized : transform.forward;
        AshboundVfxAndAnim.PlayHitSpringRecoil(this, transform, hitDir, 9f, 0.28f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.4f, Vector3.up,
            new Color(0.24f, 0.56f, 0.22f), new Color(0.42f, 0.28f, 0.16f), 7, 2.8f, 0.06f);

        if (currentHits >= hitsToDestroy)
        {
            ChopDown();
        }
    }

    private void ChopDown()
    {
        foreach (Collider col in GetComponentsInChildren<Collider>(true))
        {
            if (col != null) col.enabled = false;
        }
        Vector3 dropOrigin = transform.position + Vector3.up * 0.35f;
        if (remainingGathers > 0 && berryItem != null)
            SpawnDrop(berryItem, remainingGathers, dropOrigin);
        if (stickItem != null)
            SpawnDrop(stickItem, Random.Range(2, 4), dropOrigin);
        if (fiberItem != null)
            SpawnDrop(fiberItem, 1, dropOrigin);
        AshboundSeedDropHelper.TryDropHomeFoliageSeeds(dropOrigin, 0.85f);

        if (UIManager.Instance != null)
            UIManager.Instance.ShowTemporaryPrompt("🪵 Bush cleared! Gathered Sticks & Fiber.", 2.5f);

        Destroy(gameObject);
    }

    private void SpawnDrop(ItemData item, int count, Vector3 origin)
    {
        for (int i = 0; i < count; i++)
        {
            WorldDropHelper.SpawnDrop(item, 1, origin, 0.72f, transform.position);
        }
    }
}
