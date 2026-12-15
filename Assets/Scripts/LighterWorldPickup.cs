using UnityEngine;

/// <summary>
/// World pickup for one of the 3 single-use Lighters (1 per island).
/// Grants the Lighter item and optional survival note prompt upon collection.
/// </summary>
public class LighterWorldPickup : MonoBehaviour, IInteractable
{
    [Header("Lighter Identity (1 = Main, 2 = Desert, 3 = Arctic Cave)")]
    public int lighterIndex = 1;
    [TextArea(2, 4)]
    public string discoveryNote = "Found a Sailor's Lighter! Strike it once on an extinguished Campfire to ignite the Sacred Flame.";

    private bool collected = false;
    public string PersistentId => $"Lighter_{lighterIndex}";

    private void Start()
    {
        if (AshboundSaveSystem.IsPersistentPickupCollected(PersistentId))
        {
            Destroy(gameObject);
        }
    }

    public string GetInteractionPrompt()
    {
        return $"🔥 [E] Take Sailor's Lighter (#{lighterIndex}/3)";
    }

    public void OnInteract(GameObject interactor)
    {
        if (collected) return;

        ItemData lighterItem = AshboundAssetRegistry.GetItem("lighter");
        if (lighterItem == null)
        {
            Debug.LogWarning("[LighterWorldPickup] 'lighter' ItemData missing from AshboundAssetRegistry!");
            return;
        }

        Inventory inv = interactor != null ? (interactor.GetComponent<Inventory>() ?? Inventory.Instance) : Inventory.Instance;
        if (inv == null) return;

        int added = inv.AddItemReturningAdded(lighterItem, 1);
        if (added <= 0)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Make room for the Lighter.", 2f);
            }
            return;
        }

        collected = true;
        AshboundSaveSystem.MarkPersistentPickupCollected(PersistentId);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"🔥 {discoveryNote}", 4.0f);
        }

        Destroy(gameObject);
    }
}
