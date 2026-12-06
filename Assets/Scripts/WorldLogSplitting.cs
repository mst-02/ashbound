using UnityEngine;

/// <summary>
/// Allows a felled Log (wood) resting on the ground to be split in half by an Axe,
/// producing 2x Half-Log items for building cabins, bridges, and structures.
/// </summary>
public class WorldLogSplitting : MonoBehaviour
{
    public int hitsToSplit = 1;
    private int currentHits = 0;
    private bool isSplit = false;

    public void SplitWithAxe()
    {
        if (isSplit) return;
        currentHits++;
        if (currentHits < hitsToSplit)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowTemporaryPrompt($"🪓 Splitting Log... ({currentHits}/{hitsToSplit})", 0.8f);
            return;
        }

        isSplit = true;
        AshboundVfxAndAnim.SpawnImpactBurst(
            transform.position + Vector3.up * 0.25f,
            Vector3.up,
            new Color(0.54f, 0.34f, 0.18f),
            new Color(0.84f, 0.72f, 0.48f),
            10, 3.6f, 0.07f);
        ItemData halfLog = AshboundAssetRegistry.GetItem("half_log");
        if (halfLog == null)
        {
            // Fallback to wood if half_log asset isn't synced yet
            halfLog = AshboundAssetRegistry.GetItem("wood");
        }

        if (halfLog != null)
        {
            Vector3 leftOrigin = transform.position - transform.right * 0.4f + Vector3.up * 0.25f;
            Vector3 rightOrigin = transform.position + transform.right * 0.4f + Vector3.up * 0.25f;
            WorldDropHelper.SpawnDrop(halfLog, 1, leftOrigin, 0.2f);
            WorldDropHelper.SpawnDrop(halfLog, 1, rightOrigin, 0.2f);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("🪵 Split Log into 2x Half-Logs!", 2.0f);
        }

        Destroy(gameObject);
    }
}
