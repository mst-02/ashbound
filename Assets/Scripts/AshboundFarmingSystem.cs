using System.Collections.Generic;
using UnityEngine;

public enum FarmPlotState
{
    Untilled,
    Tilled,
    Planted,
    Ready
}

/// <summary>
/// Interactive Farmland Plot supporting Ashbound's 7 survival crops:
/// Wheat (Hay + Bread), Wild Carrot, Island Potato, Flax (Fiber/Rope),
/// Berry Sapling (Regrows), Medicinal Aloe, and Arctic Frostroot.
/// Integrates directly with WeatherManager rain & riverside moisture!
/// </summary>
public class FarmPlotInteractable : MonoBehaviour, IInteractable
{
    public static readonly List<FarmPlotInteractable> AllPlots = new List<FarmPlotInteractable>();

    public struct CropDefinition
    {
        public string seedId;
        public string displayName;
        public float baseGrowSeconds;
        public string primaryOutputId;
        public int primaryQty;
        public string secondaryOutputId;
        public int secondaryQty;
        public int seedReturn;
        public bool perennialRegrow;
        public Color cropColor;
    }

    private static readonly Dictionary<string, CropDefinition> Crops = new Dictionary<string, CropDefinition>
    {
        ["seed_wheat"] = new CropDefinition
        {
            seedId = "seed_wheat", displayName = "Golden Wheat", baseGrowSeconds = 90f,
            primaryOutputId = "wheat", primaryQty = 2, secondaryOutputId = "hay", secondaryQty = 2,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.92f, 0.78f, 0.24f)
        },
        ["seed_carrot"] = new CropDefinition
        {
            seedId = "seed_carrot", displayName = "Wild Carrot", baseGrowSeconds = 75f,
            primaryOutputId = "carrot", primaryQty = 2, secondaryOutputId = null, secondaryQty = 0,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.94f, 0.48f, 0.14f)
        },
        ["seed_potato"] = new CropDefinition
        {
            seedId = "seed_potato", displayName = "Island Potato", baseGrowSeconds = 95f,
            primaryOutputId = "potato", primaryQty = 3, secondaryOutputId = null, secondaryQty = 0,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.76f, 0.62f, 0.36f)
        },
        ["seed_flax"] = new CropDefinition
        {
            seedId = "seed_flax", displayName = "Flax / Fiber", baseGrowSeconds = 85f,
            primaryOutputId = "fiber", primaryQty = 3, secondaryOutputId = null, secondaryQty = 0,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.46f, 0.76f, 0.88f)
        },
        ["seed_berry"] = new CropDefinition
        {
            seedId = "seed_berry", displayName = "Berry Bush", baseGrowSeconds = 110f,
            primaryOutputId = "wild_berries", primaryQty = 4, secondaryOutputId = "stick", secondaryQty = 1,
            seedReturn = 0, perennialRegrow = true, cropColor = new Color(0.84f, 0.14f, 0.38f)
        },
        ["seed_aloe"] = new CropDefinition
        {
            seedId = "seed_aloe", displayName = "Medicinal Aloe", baseGrowSeconds = 100f,
            primaryOutputId = "aloe_herb", primaryQty = 2, secondaryOutputId = null, secondaryQty = 0,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.32f, 0.82f, 0.46f)
        },
        ["seed_frostroot"] = new CropDefinition
        {
            seedId = "seed_frostroot", displayName = "Arctic Frostroot", baseGrowSeconds = 115f,
            primaryOutputId = "frostroot", primaryQty = 2, secondaryOutputId = null, secondaryQty = 0,
            seedReturn = 2, perennialRegrow = false, cropColor = new Color(0.46f, 0.84f, 0.98f)
        }
    };

    [Header("Runtime Plot State")]
    public FarmPlotState plotState = FarmPlotState.Untilled;
    public string plantedSeedId = "";
    public float growthProgress = 0f; // 0..1
    public float moistureSeconds = 0f;

    private int lastVisualStage = -1;
    private GameObject cropVisualRoot;
    private BuildableStructure buildable;
    private bool nearRiverDamp;

    private bool IsBuilt => buildable == null || buildable.isCompleted;
    public bool IsWatered => moistureSeconds > 0f || WeatherManager.IsRaining || nearRiverDamp;

    private void OnEnable()
    {
        if (!AllPlots.Contains(this)) AllPlots.Add(this);
        buildable = GetComponentInParent<BuildableStructure>();
        nearRiverDamp = CheckNearRiverDamp(transform.position);
        RebuildVisual(force: true);
    }

    private static bool CheckNearRiverDamp(Vector3 pos)
    {
        if (Fish.SampleRiverVoid(pos, out _, out _)) return true;
        float r = 9f;
        return Fish.SampleRiverVoid(pos + new Vector3(r, 0f, 0f), out _, out _)
            || Fish.SampleRiverVoid(pos + new Vector3(-r, 0f, 0f), out _, out _)
            || Fish.SampleRiverVoid(pos + new Vector3(0f, 0f, r), out _, out _)
            || Fish.SampleRiverVoid(pos + new Vector3(0f, 0f, -r), out _, out _);
    }

    private void OnDisable()
    {
        AllPlots.Remove(this);
    }

    private void Update()
    {
        if (!IsBuilt) return;

        if (WeatherManager.IsRaining)
        {
            moistureSeconds = Mathf.Max(moistureSeconds, 120f);
        }
        else if (moistureSeconds > 0f)
        {
            moistureSeconds = Mathf.Max(0f, moistureSeconds - Time.deltaTime);
        }

        if (plotState == FarmPlotState.Planted && !string.IsNullOrEmpty(plantedSeedId) && Crops.TryGetValue(plantedSeedId, out CropDefinition crop))
        {
            float rateMult = WeatherManager.IsRaining ? 2.15f : (moistureSeconds > 0f ? 1.85f : (nearRiverDamp ? 1.4f : 0.65f));
            growthProgress += (Time.deltaTime * rateMult) / Mathf.Max(20f, crop.baseGrowSeconds);

            int stage = growthProgress >= 1f ? 3 : (growthProgress >= 0.48f ? 2 : 1);
            if (growthProgress >= 1f)
            {
                growthProgress = 1f;
                plotState = FarmPlotState.Ready;
                RebuildVisual(force: true);
                UIManager.Instance?.ShowTemporaryPrompt($"🌾 Crop Ready to Harvest: {crop.displayName}!", 2.4f);
            }
            else if (stage != lastVisualStage)
            {
                RebuildVisual(force: true);
            }
        }
    }

    public string GetInteractionPrompt()
    {
        if (!IsBuilt) return "";

        switch (plotState)
        {
            case FarmPlotState.Untilled:
                return HasShovel() ? "🌱 [E] Till Farm Soil with Shovel" : "🌱 [E] Till Soil by Hand (Shovel recommended)";
            case FarmPlotState.Tilled:
                ItemData seed = FindPlayerHeldOrBagSeed();
                return seed != null
                    ? $"🌱 [E] Plant {seed.itemName}"
                    : "🌱 Gather Seeds from Bushes/Trees/Cacti, then press [E] to Plant";
            case FarmPlotState.Planted:
                string cname = Crops.TryGetValue(plantedSeedId, out CropDefinition c) ? c.displayName : "Crop";
                int pct = Mathf.RoundToInt(growthProgress * 100f);
                if (!IsWatered && HasWaterSourceItem())
                    return $"💧 [E] Water {cname} ({pct}% • Speeds growth 2x!)";
                string damp = IsWatered ? "Watered 2x" : "Dry";
                return $"🌱 {cname} Growing ({pct}% • {damp})";
            case FarmPlotState.Ready:
                string rname = Crops.TryGetValue(plantedSeedId, out CropDefinition rc) ? rc.displayName : "Crop";
                return $"🌾 [E] Harvest {rname}!";
            default:
                return "";
        }
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsBuilt) return;
        Inventory inv = Inventory.Instance;

        switch (plotState)
        {
            case FarmPlotState.Untilled:
                plotState = FarmPlotState.Tilled;
                growthProgress = 0f;
                AshboundAudioManager.PlayToolImpact(ToolImpactKind.BuildThud);
                AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.2f, Vector3.up,
                    new Color(0.36f, 0.24f, 0.12f), new Color(0.24f, 0.16f, 0.08f), 8, 2.4f, 0.06f);
                RebuildVisual(force: true);
                UIManager.Instance?.ShowTemporaryPrompt("🌱 Soil tilled! Press [E] while holding or carrying Seeds to plant.", 2.2f);
                break;

            case FarmPlotState.Tilled:
                ItemData seedItem = FindPlayerHeldOrBagSeed();
                if (seedItem == null || inv == null)
                {
                    UIManager.Instance?.ShowTemporaryPrompt("🌱 Chop bushes, palms, cacti or frost nodes to find Seeds!", 2.5f);
                    return;
                }
                if (inv.RemoveFromTotalInventory(seedItem, 1) <= 0) return;

                plantedSeedId = seedItem.itemId.ToLowerInvariant();
                plotState = FarmPlotState.Planted;
                growthProgress = 0.05f;
                AshboundAudioManager.PlayPickupSound();
                RebuildVisual(force: true);
                string cName = Crops.TryGetValue(plantedSeedId, out CropDefinition def) ? def.displayName : seedItem.itemName;
                UIManager.Instance?.ShowTemporaryPrompt($"🌱 Planted {cName}! Water or wait for Rain to speed growth.", 2.4f);
                break;

            case FarmPlotState.Planted:
                if (!IsWatered && TryConsumeWaterSource(inv))
                {
                    moistureSeconds = 150f;
                    AshboundAudioManager.PlayPickupSound();
                    AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.35f, Vector3.up,
                        new Color(0.28f, 0.72f, 0.96f), Color.white, 10, 2.6f, 0.05f);
                    UIManager.Instance?.ShowTemporaryPrompt("💧 Watered Farmland Plot! Growth boosted to 2x speed!", 2.2f);
                }
                else
                {
                    string st = IsWatered ? "Soil is moist — growing nicely!" : "Tip: Carry Glacial Ice / Rain fills soil automatically!";
                    UIManager.Instance?.ShowTemporaryPrompt($"🌱 {st}", 1.8f);
                }
                break;

            case FarmPlotState.Ready:
                HarvestPlot(inv);
                break;
        }
    }

    private void HarvestPlot(Inventory inv)
    {
        if (!Crops.TryGetValue(plantedSeedId, out CropDefinition crop)) return;

        int harvestedCount = 0;
        ItemData mainItem = AshboundAssetRegistry.GetItem(crop.primaryOutputId);
        if (mainItem != null)
        {
            harvestedCount += GiveOrDrop(inv, mainItem, crop.primaryQty);
        }

        if (!string.IsNullOrEmpty(crop.secondaryOutputId) && crop.secondaryQty > 0)
        {
            ItemData secItem = AshboundAssetRegistry.GetItem(crop.secondaryOutputId);
            if (secItem != null) GiveOrDrop(inv, secItem, crop.secondaryQty);
        }

        if (crop.seedReturn > 0)
        {
            ItemData seedItem = AshboundAssetRegistry.GetItem(crop.seedId);
            if (seedItem != null) GiveOrDrop(inv, seedItem, crop.seedReturn);
        }

        AshboundAudioManager.PlayPickupSound();
        AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.08f, 0.22f);

        if (crop.perennialRegrow)
        {
            plotState = FarmPlotState.Planted;
            growthProgress = 0.35f; // Regrows berries fast!
            UIManager.Instance?.ShowTemporaryPrompt($"🫐 Harvested {crop.displayName} (+{crop.primaryQty} Berries)! Bush will regrow.", 2.6f);
        }
        else
        {
            plotState = FarmPlotState.Tilled;
            plantedSeedId = "";
            growthProgress = 0f;
            UIManager.Instance?.ShowTemporaryPrompt($"🌾 Harvested {crop.displayName} (+{harvestedCount} items)! Plot ready for replanting.", 2.6f);
        }
        RebuildVisual(force: true);
    }

    private int GiveOrDrop(Inventory inv, ItemData item, int qty)
    {
        if (item == null || qty <= 0) return 0;
        int added = inv != null ? inv.AddItemReturningAdded(item, qty) : 0;
        int rem = qty - added;
        if (rem > 0)
            WorldDropHelper.SpawnDrop(item, rem, transform.position + Vector3.up * 0.45f, 0.55f);
        return qty;
    }

    public void RestoreSavedState(int stateInt, string seedId, float progress, float moisture)
    {
        plotState = (FarmPlotState)Mathf.Clamp(stateInt, 0, 3);
        plantedSeedId = seedId ?? "";
        growthProgress = Mathf.Clamp01(progress);
        moistureSeconds = Mathf.Max(0f, moisture);
        RebuildVisual(force: true);
    }

    private void RebuildVisual(bool force = false)
    {
        int stage = plotState switch
        {
            FarmPlotState.Untilled => 0,
            FarmPlotState.Tilled => 0,
            FarmPlotState.Planted => growthProgress >= 0.48f ? 2 : 1,
            FarmPlotState.Ready => 3,
            _ => 0
        };
        if (!force && stage == lastVisualStage) return;
        lastVisualStage = stage;

        Transform soil = transform.Find("SoilBed");
        if (soil != null)
        {
            Renderer sr = soil.GetComponent<Renderer>();
            if (sr != null)
            {
                Color drySoil = plotState == FarmPlotState.Untilled ? new Color(0.32f, 0.24f, 0.16f) : new Color(0.22f, 0.13f, 0.07f);
                if (IsWatered && plotState != FarmPlotState.Untilled) drySoil *= 0.78f;
                sr.material.color = drySoil;
            }
        }

        if (cropVisualRoot != null)
        {
            if (Application.isPlaying) Destroy(cropVisualRoot);
            else DestroyImmediate(cropVisualRoot);
            cropVisualRoot = null;
        }

        if (stage <= 0) return;

        cropVisualRoot = new GameObject("CropStageVisual");
        cropVisualRoot.transform.SetParent(transform, false);

        Color ripeCol = Crops.TryGetValue(plantedSeedId, out CropDefinition def) ? def.cropColor : new Color(0.85f, 0.72f, 0.24f);
        Material stemMat = MakeMat(new Color(0.24f, 0.58f, 0.20f));
        Material ripeMat = MakeMat(ripeCol);

        float[] rows = { -0.62f, 0f, 0.62f };
        float[] cols = { -0.56f, 0f, 0.56f };
        for (int r = 0; r < rows.Length; r++)
        {
            for (int c = 0; c < cols.Length; c++)
            {
                Vector3 p = new Vector3(cols[c], 0.18f, rows[r]);
                if (stage == 1)
                {
                    AddCropPart(cropVisualRoot.transform, PrimitiveType.Cube, $"Spr_{r}_{c}", p + Vector3.up * 0.08f, new Vector3(0.08f, 0.16f, 0.08f), stemMat);
                }
                else if (stage == 2)
                {
                    AddCropPart(cropVisualRoot.transform, PrimitiveType.Cube, $"Stalk_{r}_{c}", p + Vector3.up * 0.22f, new Vector3(0.11f, 0.42f, 0.11f), stemMat);
                    AddCropPart(cropVisualRoot.transform, PrimitiveType.Cube, $"Leaf_{r}_{c}", p + Vector3.up * 0.34f, new Vector3(0.26f, 0.07f, 0.12f), stemMat);
                }
                else
                {
                    float h = plantedSeedId == "seed_wheat" || plantedSeedId == "seed_flax" ? 0.68f : 0.42f;
                    AddCropPart(cropVisualRoot.transform, PrimitiveType.Cube, $"Stalk_{r}_{c}", p + Vector3.up * (h * 0.5f), new Vector3(0.12f, h, 0.12f), stemMat);
                    AddCropPart(cropVisualRoot.transform,
                        plantedSeedId == "seed_berry" || plantedSeedId == "seed_potato" ? PrimitiveType.Sphere : PrimitiveType.Cube,
                        $"Fruit_{r}_{c}", p + Vector3.up * (plantedSeedId == "seed_carrot" || plantedSeedId == "seed_potato" ? 0.16f : h + 0.04f),
                        new Vector3(0.20f, 0.20f, 0.20f), ripeMat);
                }
            }
        }
    }

    private static bool HasShovel()
    {
        if (Inventory.Instance == null) return false;
        foreach (string id in new[] { "iron_shovel", "shovel" })
        {
            ItemData it = AshboundAssetRegistry.GetItem(id);
            if (it != null && Inventory.Instance.GetTotalItemCount(it) > 0) return true;
        }
        return false;
    }

    private static ItemData FindPlayerHeldOrBagSeed()
    {
        if (Inventory.Instance == null) return null;
        ItemData active = Inventory.Instance.GetActiveHotbarItem();
        if (active != null && active.itemId != null && Crops.ContainsKey(active.itemId.ToLowerInvariant()))
            return active;

        foreach (string key in Crops.Keys)
        {
            ItemData it = AshboundAssetRegistry.GetItem(key);
            if (it != null && Inventory.Instance.GetTotalItemCount(it) > 0) return it;
        }
        return null;
    }

    private static bool HasWaterSourceItem()
    {
        if (Inventory.Instance == null) return false;
        ItemData ice = AshboundAssetRegistry.GetItem("glacial_ice");
        return ice != null && Inventory.Instance.GetTotalItemCount(ice) > 0;
    }

    private static bool TryConsumeWaterSource(Inventory inv)
    {
        if (inv == null) return false;
        ItemData ice = AshboundAssetRegistry.GetItem("glacial_ice");
        return ice != null && inv.RemoveFromTotalInventory(ice, 1) > 0;
    }

    private static Material MakeMat(Color c)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(sh) { color = c };
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.14f);
        return m;
    }

    private static void AddCropPart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
        Renderer r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
    }
}

/// <summary>
/// Organic seed drop resolver so harvesting bushes, palms, cacti, or frost nodes yields biome seeds cleanly.
/// </summary>
public static class AshboundSeedDropHelper
{
    public static void TryDropHomeFoliageSeeds(Vector3 pos, float chance = 0.65f)
    {
        if (Random.value > chance) return;
        string[] homeSeeds = { "seed_wheat", "seed_carrot", "seed_potato", "seed_flax", "seed_berry" };
        string chosen = homeSeeds[Random.Range(0, homeSeeds.Length)];
        ItemData seed = AshboundAssetRegistry.GetItem(chosen);
        if (seed != null) WorldDropHelper.SpawnDrop(seed, 1, pos, 0.65f);
    }

    public static void TryDropBiomeSeed(IslandBiome biome, Vector3 pos, float chance = 0.72f)
    {
        if (Random.value > chance) return;
        string id = biome switch
        {
            IslandBiome.Desert => "seed_aloe",
            IslandBiome.Volcanic => "seed_aloe",
            IslandBiome.Arctic => "seed_frostroot",
            _ => "seed_wheat"
        };
        ItemData seed = AshboundAssetRegistry.GetItem(id);
        if (seed != null) WorldDropHelper.SpawnDrop(seed, 1, pos, 0.65f);
    }
}
