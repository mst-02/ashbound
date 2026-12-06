using UnityEngine;

/// <summary>
/// Collectable biome flower that yields petals for crafting Dyes.
/// Regrows naturally after being picked.
/// </summary>
public class FlowerPickup : MonoBehaviour, IInteractable
{
    public string flowerItemId = "flower_red";
    public string flowerDisplayName = "Crimson Poppy";
    public float regrowSeconds = 45f;

    private bool isHarvested = false;
    private float regrowTimer = 0f;
    private Renderer[] renderers;
    private Collider col;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        col = GetComponent<Collider>();
    }

    void Update()
    {
        if (!isHarvested) return;
        regrowTimer -= Time.deltaTime;
        if (regrowTimer <= 0f)
        {
            isHarvested = false;
            SetVisualsActive(true);
        }
    }

    public string GetInteractionPrompt()
    {
        return isHarvested ? "" : $"🌸 [E] Pick {flowerDisplayName}";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isHarvested) return;

        ItemData item = AshboundAssetRegistry.GetItem(flowerItemId);
        Inventory inv = interactor != null ? (interactor.GetComponent<Inventory>() ?? Inventory.Instance) : Inventory.Instance;
        if (item == null || inv == null) return;

        int added = inv.AddItemReturningAdded(item, 1);
        if (added <= 0)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear 1 slot to pick flowers.", 1.8f);
            return;
        }

        isHarvested = true;
        regrowTimer = regrowSeconds;
        SetVisualsActive(false);

        if (UIManager.Instance != null)
            UIManager.Instance.ShowTemporaryPrompt($"🌸 Picked {item.itemName}!", 1.5f);
    }

    private void SetVisualsActive(bool active)
    {
        if (col != null) col.enabled = active;
        if (renderers != null)
        {
            foreach (var r in renderers)
            {
                if (r != null) r.enabled = active;
            }
        }
    }
}
