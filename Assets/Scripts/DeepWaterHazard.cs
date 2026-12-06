using UnityEngine;

/// <summary>
/// Attached to the Deep Water Ocean hazard surrounding the island.
/// Players cannot swim far into the treacherous sea; venturing into deep water
/// causes stamina depletion and lethal drowning damage.
///
/// NOTE: If the player is safely standing on a Cave floor, rock, bridge, or structure
/// situated over or near the water, they are on solid ground and will NOT take drowning damage!
/// </summary>
public class DeepWaterHazard : MonoBehaviour
{
    [Header("Hazard Parameters")]
    public float waterSurfaceY = 0f;
    public float safeDepthThreshold = -0.6f;
    public float drownDamagePerSec = 25f;
    public float staminaDrainPerSec = 30f;

    [Header("UI Feedback")]
    public string warningMessage = "⚠️ TREACHEROUS DEEP OCEAN! RETURN TO SHORE!";

    private PlayerStats cachedPlayerStats;
    private bool playerInWater = false;
    private float damageTimer = 0f;

    void Awake()
    {
        if (WaterHazard.Instance == null && GetComponent<WaterHazard>() == null)
        {
            var unified = gameObject.AddComponent<WaterHazard>();
            unified.waterSurfaceTransform = transform;
            unified.waterSurfaceY = waterSurfaceY;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (WaterHazard.Instance != null) return; // Unified WaterHazard handles shore/ocean safety
        if (other.CompareTag("Player") || other.GetComponent<PlayerStats>() != null)
        {
            cachedPlayerStats = other.GetComponent<PlayerStats>() ?? PlayerStats.LocalPlayer;
            playerInWater = true;

            // Only show warning if player is actually in open water (not standing on cave/bridge)
            if (cachedPlayerStats != null && !IsPlayerOnSolidGround(cachedPlayerStats.transform.position))
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt(warningMessage);
                }
            }
        }
    }

    void OnTriggerStay(Collider other)
    {
        if (WaterHazard.Instance != null) return;
        if (!playerInWater) return;
        if (cachedPlayerStats == null)
        {
            cachedPlayerStats = other.GetComponent<PlayerStats>() ?? PlayerStats.LocalPlayer;
            if (cachedPlayerStats == null) return;
        }

        // Check if player is standing on a solid surface (Cave, Rock, Bridge, Structure, Terrain)
        if (IsPlayerOnSolidGround(cachedPlayerStats.transform.position))
        {
            damageTimer = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideInteractionPrompt();
            }
            return; // Safe on dry ground or cave floor!
        }

        // Genuine open ocean water: drain stamina rapidly
        cachedPlayerStats.ConsumeStamina(staminaDrainPerSec);

        // Check depth / stamina
        float depth = cachedPlayerStats.transform.position.y - waterSurfaceY;
        if (depth < safeDepthThreshold || cachedPlayerStats.currentStamina <= 0.1f)
        {
            damageTimer += Time.deltaTime;
            if (damageTimer >= 0.5f)
            {
                damageTimer = 0f;
                cachedPlayerStats.TakeDamage(drownDamagePerSec * 0.5f);
                Debug.Log("[DeepWaterHazard] Player is drowning in deep water!");
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || (cachedPlayerStats != null && other.gameObject == cachedPlayerStats.gameObject))
        {
            playerInWater = false;
            damageTimer = 0f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideInteractionPrompt();
            }
        }
    }

    /// <summary>
    /// Checks if the player is safely supported by a solid Cave floor, Rock, Bridge, Terrain, or Structure.
    /// </summary>
    private bool IsPlayerOnSolidGround(Vector3 playerPos)
    {
        // Downward raycast from waist height to detect solid geometry underneath
        Ray ray = new Ray(playerPos + Vector3.up * 0.4f, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit hit, 0.9f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider != null && !hit.collider.isTrigger)
            {
                string hitName = hit.collider.name.ToLower();
                bool isCave = hitName.Contains("cave") || hitName.Contains("mountain") || 
                              hitName.Contains("formation") || hitName.Contains("crystal");

                bool isSolidSurface = isCave ||
                                      hit.collider.GetComponentInParent<RescueShip>() != null ||
                                      hit.collider.GetComponentInParent<BuildableStructure>() != null ||
                                      hitName.Contains("ship") ||
                                      hitName.Contains("deck") ||
                                      hitName.Contains("terrain") ||
                                      hitName.Contains("landscape") ||
                                      hitName.Contains("island") ||
                                      hitName.Contains("rock") ||
                                      hitName.Contains("bridge") ||
                                      hitName.Contains("floor");

                // Player is safe if standing on a cave or structure, or feet are above sea level
                if (isSolidSurface || hit.point.y >= waterSurfaceY - 0.25f)
                {
                    return true;
                }
            }
        }
        return false;
    }
}
