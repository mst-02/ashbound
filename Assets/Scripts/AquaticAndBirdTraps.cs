using UnityEngine;

/// <summary>
/// Passive Wicker Fish Trap placed in Rivers or Shallow Coast Water.
/// Catches Raw Fish (and rare Shore Crabs / Fiber) automatically every 45s (2x faster when baited!).
/// </summary>
public class FishTrapInteractable : MonoBehaviour, IInteractable
{
    public float catchIntervalSeconds = 45f;
    public int maxStoredCatch = 4;

    private float timer = 0f;
    private int caughtFishCount = 0;
    private int caughtCrabCount = 0;
    private bool isBaited = false;
    private float waterY;
    private Transform buoyTransform;
    private BuildableStructure buildable;

    private bool IsBuilt => buildable == null || buildable.isCompleted;

    private void Awake()
    {
        buildable = GetComponentInParent<BuildableStructure>();
        buoyTransform = transform.Find("SignalBuoy");
        waterY = transform.position.y;
    }

    private void Update()
    {
        if (!IsBuilt) return;

        // Gentle floating bob in water
        float bob = Mathf.Sin(Time.time * 2.1f) * 0.04f;
        transform.position = new Vector3(transform.position.x, waterY + bob, transform.position.z);
        if (buoyTransform != null)
        {
            buoyTransform.localPosition = new Vector3(0.28f, caughtFishCount + caughtCrabCount > 0 ? 1.02f : 0.88f, 0.15f);
        }

        if (caughtFishCount + caughtCrabCount >= maxStoredCatch) return;

        float rate = isBaited ? 1.85f : 1.0f;
        timer += Time.deltaTime * rate;
        if (timer >= catchIntervalSeconds)
        {
            timer = 0f;
            isBaited = false;
            if (Random.value < 0.25f) caughtCrabCount++;
            else caughtFishCount++;
            AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.08f, 0.22f);
        }
    }

    public string GetInteractionPrompt()
    {
        if (!IsBuilt) return "";
        int total = caughtFishCount + caughtCrabCount;
        if (total > 0)
            return $"🐟 [E] Collect Catch ({caughtFishCount} Fish, {caughtCrabCount} Crab)";
        if (!isBaited && HasBait())
            return "🪤 [E] Bait Fish Trap (Berries — 2x Catch Speed!)";
        int pct = Mathf.Clamp(Mathf.RoundToInt((timer / Mathf.Max(1f, catchIntervalSeconds)) * 100f), 0, 99);
        return $"🐟 Wicker Fish Trap active ({pct}%){(isBaited ? " [Baited]" : "")}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsBuilt) return;
        Inventory inv = Inventory.Instance;
        int total = caughtFishCount + caughtCrabCount;

        if (total > 0)
        {
            int delivered = 0;
            if (caughtFishCount > 0)
            {
                ItemData fish = MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Raw) ?? AshboundAssetRegistry.GetItem("raw_fish");
                if (fish != null)
                {
                    int add = inv != null ? inv.AddItemReturningAdded(fish, caughtFishCount) : 0;
                    if (caughtFishCount - add > 0)
                        WorldDropHelper.SpawnDrop(fish, caughtFishCount - add, transform.position + Vector3.up * 0.8f, 0.5f);
                    delivered += caughtFishCount;
                }
                caughtFishCount = 0;
            }
            if (caughtCrabCount > 0)
            {
                ItemData crab = AshboundAssetRegistry.GetItem("raw_crab") ?? AshboundAssetRegistry.GetItem("raw_fish");
                if (crab != null)
                {
                    int add = inv != null ? inv.AddItemReturningAdded(crab, caughtCrabCount) : 0;
                    if (caughtCrabCount - add > 0)
                        WorldDropHelper.SpawnDrop(crab, caughtCrabCount - add, transform.position + Vector3.up * 0.8f, 0.5f);
                    delivered += caughtCrabCount;
                }
                caughtCrabCount = 0;
            }
            AshboundAudioManager.PlayPickupSound();
            UIManager.Instance?.ShowTemporaryPrompt($"🐟 Collected {delivered}x Aquatic Catch from Fish Trap!", 2.4f);
            return;
        }

        if (!isBaited && inv != null)
        {
            ItemData berries = AshboundAssetRegistry.GetItem("wild_berries");
            if (berries != null && inv.RemoveFromTotalInventory(berries, 1) > 0)
            {
                isBaited = true;
                AshboundAudioManager.PlayPickupSound();
                UIManager.Instance?.ShowTemporaryPrompt("🫐 Fish Trap baited with Berries (2x speed)!", 2.0f);
                return;
            }
        }

        UIManager.Instance?.ShowTemporaryPrompt("🐟 Fish Trap is submerged & waiting for fish...", 1.6f);
    }

    private static bool HasBait()
    {
        if (Inventory.Instance == null) return false;
        ItemData berries = AshboundAssetRegistry.GetItem("wild_berries");
        return berries != null && Inventory.Instance.GetTotalItemCount(berries) > 0;
    }
}

/// <summary>
/// Passive Bird Snare Net placed on islands for collecting Feathers & Raw Poultry.
/// Can be reset/re-armed by [E] or Repair Hammer.
/// </summary>
public class BirdTrapInteractable : MonoBehaviour, IInteractable
{
    public float catchIntervalSeconds = 55f;
    public bool isArmed = true;
    public bool hasBirdCatch = false;

    private float timer = 0f;
    private Transform netPivot;
    private BuildableStructure buildable;

    private bool IsBuilt => buildable == null || buildable.isCompleted;

    private void Awake()
    {
        buildable = GetComponentInParent<BuildableStructure>();
        netPivot = transform.Find("NetHoopPivot");
    }

    private void Update()
    {
        if (!IsBuilt || !isArmed || hasBirdCatch) return;

        timer += Time.deltaTime;
        if (timer >= catchIntervalSeconds)
        {
            timer = 0f;
            isArmed = false;
            hasBirdCatch = true;
            if (netPivot != null) netPivot.localRotation = Quaternion.Euler(28f, 0f, 0f);
            AshboundAudioManager.PlayTrapSnapSound();
            AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.1f, 0.25f);
        }
    }

    public string GetInteractionPrompt()
    {
        if (!IsBuilt) return "";
        if (hasBirdCatch) return "🪶 [E] Collect Bird Catch (Poultry + Feathers) & Reset Net";
        if (!isArmed) return "🔧 [E] Reset Bird Snare Net";
        int pct = Mathf.Clamp(Mathf.RoundToInt((timer / Mathf.Max(1f, catchIntervalSeconds)) * 100f), 0, 99);
        return $"🪶 Bird Snare Net Armed ({pct}%)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsBuilt) return;
        Inventory inv = Inventory.Instance;

        if (hasBirdCatch)
        {
            ItemData poultry = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw) ?? AshboundAssetRegistry.GetItem("raw_poultry");
            ItemData feather = AshboundAssetRegistry.GetItem("feather");
            if (poultry != null)
            {
                int add = inv != null ? inv.AddItemReturningAdded(poultry, 1) : 0;
                if (add <= 0) WorldDropHelper.SpawnDrop(poultry, 1, transform.position + Vector3.up * 0.4f, 0.5f);
            }
            if (feather != null)
            {
                int addF = inv != null ? inv.AddItemReturningAdded(feather, 3) : 0;
                if (3 - addF > 0) WorldDropHelper.SpawnDrop(feather, 3 - addF, transform.position + Vector3.up * 0.4f, 0.5f);
            }
            AshboundAudioManager.PlayPickupSound();
            UIManager.Instance?.ShowTemporaryPrompt("🪶 Collected Raw Poultry + 3x Feathers and reset Bird Net!", 2.4f);
        }

        hasBirdCatch = false;
        isArmed = true;
        timer = 0f;
        if (netPivot != null) netPivot.localRotation = Quaternion.identity;
    }
}
