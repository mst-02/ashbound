using UnityEngine;

/// <summary>
/// Weathered fallen hollow log resting on the island ground.
/// Provides players with an accessible, immediate source of early wood & sticks
/// without having to chop down a massive tree.
/// Takes 3 hits with an Axe to break into wood and sticks.
/// </summary>
public class FallenHollowLog : MonoBehaviour
{
    [Header("Durability")]
    public int hitsToDestroy = 3;
    private int currentHits = 0;

    [Header("Resource Drops")]
    public ItemData woodItem;
    public int minWood = 4;
    public int maxWood = 6;

    public ItemData stickItem;
    public int minSticks = 2;
    public int maxSticks = 3;

    public ItemData fiberItem;

    void Awake()
    {
        if (woodItem == null)
            woodItem = AshboundAssetRegistry.GetItem("wood");
        if (stickItem == null)
            stickItem = AshboundAssetRegistry.GetItem("stick");
        if (fiberItem == null)
            fiberItem = AshboundAssetRegistry.GetItem("fiber");
    }

    public void TakeHit()
    {
        currentHits++;
        Debug.Log($"[FallenHollowLog] Log struck: {currentHits}/{hitsToDestroy}");

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"🪵 Chopping Fallen Hollow Log... ({currentHits}/{hitsToDestroy})", 0.9f);
        }

        // Slight impact vibration
        transform.position += new Vector3(Random.Range(-0.04f, 0.04f), 0f, Random.Range(-0.04f, 0.04f));

        if (currentHits >= hitsToDestroy)
        {
            BreakLog();
        }
    }

    private void BreakLog()
    {
        Debug.Log("[FallenHollowLog] Hollow Log broken! Spawning wood and sticks...");

        // Disable log collider BEFORE spawning drops so raycasts land cleanly on island ground, never the dying log!
        foreach (Collider c in GetComponentsInChildren<Collider>(true))
        {
            if (c != null) c.enabled = false;
        }

        AshboundVfxAndAnim.SpawnImpactBurst(
            transform.position + Vector3.up * 0.35f,
            Vector3.up,
            new Color(0.54f, 0.34f, 0.18f),
            new Color(0.84f, 0.72f, 0.48f),
            12, 3.4f, 0.08f);

        Vector3 dropOrigin = transform.position + Vector3.up * 0.45f;

        // Wood drops
        int woodCount = Random.Range(minWood, maxWood + 1);
        if (woodItem != null)
        {
            SpawnDrop(woodItem, woodCount, dropOrigin);
        }

        // Stick drops
        int stickCount = Random.Range(minSticks, maxSticks + 1);
        if (stickItem != null)
        {
            SpawnDrop(stickItem, stickCount, dropOrigin);
        }

        // Bonus fiber
        if (fiberItem != null && Random.value > 0.4f)
        {
            SpawnDrop(fiberItem, 1, dropOrigin);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt($"🪵 Log split! +{woodCount} Wood, +{stickCount} Sticks gathered!", 2.8f);
        }

        Destroy(gameObject);
    }

    private void SpawnDrop(ItemData item, int count, Vector3 origin)
    {
        if (item == null) return;
        for (int i = 0; i < count; i++)
        {
            WorldDropHelper.SpawnDrop(item, 1, origin, 0.95f, transform.position);
        }
    }
}
