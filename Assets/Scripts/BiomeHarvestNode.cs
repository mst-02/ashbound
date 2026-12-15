using UnityEngine;

public enum BiomeNodeKind
{
    PalmTree,
    Cactus,
    SunQuartzRock,
    FrostPine,
    GlacialIce,
    FrostIronVein
}

/// <summary>
/// Harvestable biome resource nodes for Desert (Palms, Cacti, Sun-Quartz)
/// and Arctic (Frost Pines, Glacial Ice, Frost-Iron).
/// Works with tools (Axe/Pickaxe) as well as [E] fruit harvesting on Cacti.
/// </summary>
public class BiomeHarvestNode : MonoBehaviour, IInteractable
{
    public BiomeNodeKind nodeKind = BiomeNodeKind.PalmTree;
    public IslandBiome biome = IslandBiome.Desert;
    public int hitsRemaining = 4;
    public float respawnSeconds = 90f;

    private bool depleted = false;
    private float respawnTimer = 0f;
    private Collider[] childCols;
    private Renderer[] childRends;

    private void Awake()
    {
        ConfigureNode();
        BuildVisual();
        childCols = GetComponentsInChildren<Collider>(true);
        childRends = GetComponentsInChildren<Renderer>(true);
    }

    private void ConfigureNode()
    {
        switch (nodeKind)
        {
            case BiomeNodeKind.PalmTree:
            case BiomeNodeKind.FrostPine:
                hitsRemaining = 4;
                break;
            case BiomeNodeKind.Cactus:
                hitsRemaining = 3;
                break;
            case BiomeNodeKind.SunQuartzRock:
            case BiomeNodeKind.GlacialIce:
            case BiomeNodeKind.FrostIronVein:
                hitsRemaining = 5;
                break;
        }
    }

    private void Update()
    {
        if (!depleted) return;
        respawnTimer -= Time.deltaTime;
        if (respawnTimer <= 0f)
        {
            depleted = false;
            ConfigureNode();
            SetNodeVisible(true);
        }
    }

    public bool RequiresPickaxe =>
        nodeKind == BiomeNodeKind.SunQuartzRock ||
        nodeKind == BiomeNodeKind.GlacialIce ||
        nodeKind == BiomeNodeKind.FrostIronVein;

    public bool RequiresAxe =>
        nodeKind == BiomeNodeKind.PalmTree ||
        nodeKind == BiomeNodeKind.FrostPine;

    public void TakeToolHit(bool hasAxe, bool hasPickaxe)
    {
        if (depleted) return;

        if (RequiresPickaxe && !hasPickaxe)
        {
            UIManager.Instance?.ShowTemporaryPrompt($"⛏️ Equip a Pickaxe to mine {nodeKind}!", 1.8f);
            return;
        }
        if (RequiresAxe && !hasAxe)
        {
            UIManager.Instance?.ShowTemporaryPrompt($"🪓 Equip an Axe to chop {nodeKind}!", 1.8f);
            return;
        }

        Vector3 hitDir = PlayerStats.LocalPlayer != null ? (transform.position - PlayerStats.LocalPlayer.transform.position).normalized : transform.forward;
        AshboundVfxAndAnim.PlayHitSpringRecoil(this, transform, hitDir, RequiresPickaxe ? 3.5f : 7.5f, 0.28f);
        (Color cA, Color cB) = nodeKind switch
        {
            BiomeNodeKind.PalmTree => (new Color(0.48f, 0.33f, 0.19f), new Color(0.24f, 0.58f, 0.22f)),
            BiomeNodeKind.Cactus => (new Color(0.22f, 0.56f, 0.24f), new Color(0.92f, 0.22f, 0.34f)),
            BiomeNodeKind.SunQuartzRock => (new Color(0.98f, 0.68f, 0.18f), new Color(0.76f, 0.50f, 0.28f)),
            BiomeNodeKind.FrostPine => (new Color(0.32f, 0.21f, 0.14f), new Color(0.94f, 0.97f, 1.0f)),
            BiomeNodeKind.GlacialIce => (new Color(0.56f, 0.84f, 0.96f), new Color(0.86f, 0.97f, 1.0f)),
            _ => (new Color(0.38f, 0.44f, 0.52f), new Color(0.32f, 0.72f, 0.96f))
        };
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 1.1f, -hitDir + Vector3.up * 0.5f, cA, cB, 9, 3.2f, 0.08f);

        hitsRemaining--;
        if (hitsRemaining <= 0)
        {
            DropHarvestLoot();
            depleted = true;
            respawnTimer = respawnSeconds;
            SetNodeVisible(false);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt($"⚒️ Harvesting {nodeKind}... ({hitsRemaining} hits left)", 0.9f);
        }
    }

    private void DropHarvestLoot()
    {
        Vector3 dropOrigin = transform.position + Vector3.up * 0.6f;

        switch (nodeKind)
        {
            case BiomeNodeKind.PalmTree:
                SpawnItem("wood", 2, dropOrigin);
                SpawnItem("coconut", 2, dropOrigin + Vector3.right * 0.5f);
                if (biome == IslandBiome.Desert) SpawnItem("palm_dates", 1, dropOrigin + Vector3.forward * 0.4f);
                SpawnItem("leaves", 1, dropOrigin);
                break;
            case BiomeNodeKind.Cactus:
                SpawnItem("cactus_fruit", 2, dropOrigin);
                AshboundSeedDropHelper.TryDropBiomeSeed(IslandBiome.Desert, dropOrigin, 0.78f);
                break;
            case BiomeNodeKind.SunQuartzRock:
                SpawnItem("sun_quartz", 2, dropOrigin);
                SpawnItem("stone", 2, dropOrigin + Vector3.forward * 0.4f);
                break;
            case BiomeNodeKind.FrostPine:
                SpawnItem("wood", 3, dropOrigin);
                SpawnItem("stick", 2, dropOrigin);
                if (Random.value < 0.65f) SpawnItem("frost_berry", 1, dropOrigin + Vector3.right * 0.35f);
                AshboundSeedDropHelper.TryDropBiomeSeed(IslandBiome.Arctic, dropOrigin, 0.62f);
                break;
            case BiomeNodeKind.GlacialIce:
                SpawnItem("glacial_ice", 3, dropOrigin);
                AshboundSeedDropHelper.TryDropBiomeSeed(IslandBiome.Arctic, dropOrigin, 0.55f);
                break;
            case BiomeNodeKind.FrostIronVein:
                SpawnItem("frost_iron", 2, dropOrigin);
                SpawnItem("iron_ore", 1, dropOrigin + Vector3.right * 0.4f);
                break;
        }
    }

    private static void SpawnItem(string id, int qty, Vector3 pos)
    {
        ItemData item = AshboundAssetRegistry.GetItem(id);
        if (item != null) WorldDropHelper.SpawnDrop(item, qty, pos, 0.55f);
    }

    public string GetInteractionPrompt()
    {
        if (depleted) return "";
        if (nodeKind == BiomeNodeKind.Cactus) return "🌵 [E] Harvest Cactus Fruit";
        if (nodeKind == BiomeNodeKind.PalmTree) return "🌴 [E] Shake Palm for Coconuts (or chop with Axe)";
        return "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (depleted) return;
        if (nodeKind == BiomeNodeKind.Cactus || nodeKind == BiomeNodeKind.PalmTree)
        {
            TakeToolHit(true, true);
        }
    }

    private void SetNodeVisible(bool visible)
    {
        if (childCols != null)
        {
            foreach (var c in childCols) if (c != null) c.enabled = visible;
        }
        if (childRends != null)
        {
            foreach (var r in childRends) if (r != null) r.enabled = visible;
        }
    }

    private void BuildVisual()
    {
        if (transform.childCount > 0) return;

        string prefabKey = nodeKind switch
        {
            BiomeNodeKind.PalmTree => "Biome_PalmTree_3D",
            BiomeNodeKind.Cactus => "Biome_Cactus_3D",
            BiomeNodeKind.SunQuartzRock => "Biome_SunQuartzRock_3D",
            BiomeNodeKind.FrostPine => "Biome_FrostPine_3D",
            BiomeNodeKind.GlacialIce => "Biome_GlacialIce_3D",
            BiomeNodeKind.FrostIronVein => "Biome_FrostIronVein_3D",
            _ => null
        };

        GameObject prefab = !string.IsNullOrEmpty(prefabKey) ? AshboundAssetRegistry.GetPrefab(prefabKey) : null;
        if (prefab != null)
        {
            GameObject vis = Instantiate(prefab, transform);
            vis.name = $"{nodeKind}_Visual3D";
            if (GetComponent<Collider>() == null)
            {
                BoxCollider bc = gameObject.AddComponent<BoxCollider>();
                bool tall = nodeKind == BiomeNodeKind.PalmTree || nodeKind == BiomeNodeKind.FrostPine || nodeKind == BiomeNodeKind.Cactus;
                bc.center = tall ? new Vector3(0f, 1.8f, 0f) : new Vector3(0f, 0.85f, 0f);
                bc.size = tall ? new Vector3(1.1f, 3.6f, 1.1f) : new Vector3(1.6f, 1.7f, 1.6f);
            }
            return;
        }

        switch (nodeKind)
        {
            case BiomeNodeKind.PalmTree:
                AddBox("Trunk", new Vector3(0f, 2.2f, 0f), new Vector3(0.42f, 4.4f, 0.42f), new Color(0.48f, 0.34f, 0.20f));
                AddBox("Frond1", new Vector3(0f, 4.4f, 0f), new Vector3(2.8f, 0.22f, 0.75f), new Color(0.24f, 0.58f, 0.22f));
                AddBox("Frond2", new Vector3(0f, 4.4f, 0f), new Vector3(0.75f, 0.22f, 2.8f), new Color(0.28f, 0.62f, 0.24f));
                AddBox("Coconut1", new Vector3(0.32f, 4.05f, 0.20f), new Vector3(0.28f, 0.28f, 0.28f), new Color(0.34f, 0.20f, 0.10f));
                break;

            case BiomeNodeKind.Cactus:
                Color green = new Color(0.22f, 0.56f, 0.24f);
                AddBox("Stem", new Vector3(0f, 1.0f, 0f), new Vector3(0.45f, 2.0f, 0.45f), green);
                AddBox("ArmL", new Vector3(-0.42f, 1.25f, 0f), new Vector3(0.48f, 0.24f, 0.24f), green);
                AddBox("ArmR", new Vector3(0.42f, 1.05f, 0f), new Vector3(0.48f, 0.24f, 0.24f), green);
                AddBox("Fruit", new Vector3(0f, 2.05f, 0f), new Vector3(0.20f, 0.20f, 0.20f), new Color(0.90f, 0.24f, 0.32f));
                break;

            case BiomeNodeKind.SunQuartzRock:
                AddBox("Sandstone", new Vector3(0f, 0.75f, 0f), new Vector3(1.8f, 1.4f, 1.6f), new Color(0.78f, 0.52f, 0.30f));
                AddBox("QuartzSpire", new Vector3(0.2f, 1.45f, 0.1f), new Vector3(0.45f, 1.1f, 0.45f), new Color(0.98f, 0.64f, 0.14f));
                break;

            case BiomeNodeKind.FrostPine:
                AddBox("Trunk", new Vector3(0f, 1.8f, 0f), new Vector3(0.48f, 3.6f, 0.48f), new Color(0.32f, 0.22f, 0.15f));
                AddBox("Tier1", new Vector3(0f, 2.5f, 0f), new Vector3(2.4f, 1.2f, 2.4f), new Color(0.16f, 0.36f, 0.28f));
                AddBox("SnowCap1", new Vector3(0f, 3.15f, 0f), new Vector3(2.1f, 0.25f, 2.1f), new Color(0.92f, 0.96f, 1.0f));
                AddBox("Tier2", new Vector3(0f, 3.8f, 0f), new Vector3(1.5f, 1.2f, 1.5f), new Color(0.16f, 0.36f, 0.28f));
                AddBox("SnowCap2", new Vector3(0f, 4.45f, 0f), new Vector3(1.3f, 0.28f, 1.3f), new Color(0.94f, 0.97f, 1.0f));
                break;

            case BiomeNodeKind.GlacialIce:
                AddBox("GlacierA", new Vector3(0f, 1.0f, 0f), new Vector3(1.6f, 2.0f, 1.4f), new Color(0.56f, 0.84f, 0.96f));
                AddBox("GlacierB", new Vector3(0.45f, 0.65f, 0.3f), new Vector3(0.9f, 1.3f, 0.9f), new Color(0.72f, 0.92f, 1.0f));
                break;

            case BiomeNodeKind.FrostIronVein:
                AddBox("FrostRock", new Vector3(0f, 0.75f, 0f), new Vector3(1.7f, 1.3f, 1.7f), new Color(0.42f, 0.48f, 0.56f));
                AddBox("OreCrystal", new Vector3(-0.2f, 1.35f, 0.15f), new Vector3(0.55f, 0.65f, 0.55f), new Color(0.32f, 0.72f, 0.94f));
                break;
        }
    }

    private void AddBox(string partName, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        Renderer r = part.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
    }
}

/// <summary>
/// Interactive Escape Ship Wreck site placed at the Arctic Cove (-150, y, 345) as Step 5.2 landmark
/// leading into final Ship Reconstruction (Step 8).
/// </summary>
public class EscapeShipWreckSite : MonoBehaviour, IInteractable
{
    public string GetInteractionPrompt()
    {
        return "⛵ [E] Inspect Wrecked Escape Ship Hull (Arctic Cove)";
    }

    public void OnInteract(GameObject interactor)
    {
        UIManager.Instance?.ShowTemporaryPrompt(
            "⛵ Wrecked Escape Hull: Needs Ship Core #2 (Desert Ridge) & Ship Core #3 + Arctic Lighter #3 to rebuild!", 4.5f);
    }
}

/// <summary>
/// World pickup for Desert Ship Core #2 (and future cores).
/// </summary>
public class ShipCorePickup : MonoBehaviour, IInteractable
{
    public string itemId = "ship_core_2";
    public string coreTitle = "Solar Dynamo Ship Core #2";
    private bool claimed = false;
    public string PersistentId => $"ShipCore_{itemId}";

    private void Start()
    {
        if (AshboundSaveSystem.IsPersistentPickupCollected(PersistentId))
        {
            Destroy(gameObject);
        }
    }

    public string GetInteractionPrompt()
    {
        return $"⚙️ [E] Collect {coreTitle}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (claimed) return;
        ItemData item = AshboundAssetRegistry.GetItem(itemId);
        Inventory inv = Inventory.Instance;
        if (item == null || inv == null) return;

        if (inv.AddItemReturningAdded(item, 1) > 0)
        {
            claimed = true;
            AshboundSaveSystem.MarkPersistentPickupCollected(PersistentId);
            UIManager.Instance?.ShowTemporaryPrompt($"⚙️ Collected {coreTitle}! Deliver it to the Arctic Cove Ship Wreck.", 3.5f);
            Destroy(gameObject);
        }
        else
        {
            UIManager.Instance?.ShowTemporaryPrompt("⚠️ Inventory Full! Clear 1 slot for the Ship Core.", 2f);
        }
    }
}
