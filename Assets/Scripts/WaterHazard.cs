using UnityEngine;

public class WaterHazard : MonoBehaviour
{
    public static WaterHazard Instance { get; private set; }

    [Header("Water Height Reference")]
    [Tooltip("Transform representing the water plane. If null, uses this gameObject's transform.")]
    public Transform waterSurfaceTransform;
    public float waterSurfaceY = 0f;

    [Header("Depth Thresholds (Meters)")]
    [Tooltip("Depth up to which the player is safely wading in shallow shore water.")]
    public float shallowMaxDepth = 0.95f;

    [Tooltip("Water depth at or beyond which the player begins swimming.")]
    public float swimStartDepth = 1.05f;

    [Tooltip("How deep the player's feet sit below waterSurfaceY while swimming on the surface.")]
    public float swimBodySubmersion = 0.95f;

    [Header("Swimming Stamina & Exhaustion Drowning")]
    public float swimTreadStaminaPerSec = 3.0f;
    public float swimMoveStaminaPerSec = 8.5f;
    public float swimSprintStaminaPerSec = 14.0f;
    public float exhaustionGraceSeconds = 1.0f;
    public float drownDamagePerSecond = 14f;

    private float exhaustedTimer = 0f;
    private bool isPlayerInDeepWater = false;
    private bool isPlayerInShallowWater = false;
    private bool isPlayerSwimming = false;
    private bool showingWaterWarning = false;

    private GameObject playerObj;
    private PlayerStats playerStats;
    private PlayerMovement playerMovement;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        if (waterSurfaceTransform == null)
        {
            waterSurfaceTransform = transform;
        }

        playerStats = Object.FindAnyObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            playerObj = playerStats.gameObject;
            playerMovement = playerObj.GetComponent<PlayerMovement>();
        }
    }

    void Update()
    {
        if (waterSurfaceTransform != null)
        {
            waterSurfaceY = waterSurfaceTransform.position.y;
        }

        if (playerObj == null)
        {
            playerStats = Object.FindAnyObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerObj = playerStats.gameObject;
                playerMovement = playerObj.GetComponent<PlayerMovement>();
            }
            return;
        }

        CheckPlayerSubmersion();
    }

    private void CheckPlayerSubmersion()
    {
        if (playerStats == null || !playerStats.gameObject.activeInHierarchy)
        {
            playerStats = PlayerStats.LocalPlayer ?? Object.FindAnyObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerObj = playerStats.gameObject;
                playerMovement = playerObj.GetComponent<PlayerMovement>();
            }
        }

        if (playerObj == null || playerStats == null) return;
        if (!NetworkGameBridge.IsLocalOwner(playerObj)) return;

        // If player is dead, clear swimming flags
        if (playerStats.lifeState == PlayerLifeState.Dead)
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater) ExitWater();
            return;
        }

        // Standing on dry land, bridge, ship, cave, or safely wading in shallow shore water
        if (IsPlayerOnSafeGroundOrShallowShore(playerObj.transform.position, out float seabedDepth))
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater)
            {
                ExitWater();
            }
            if (seabedDepth > 0.05f && seabedDepth < swimStartDepth)
            {
                isPlayerInShallowWater = true;
            }
            return;
        }

        float playerFeetY = playerObj.transform.position.y;
        float submersion = waterSurfaceY - playerFeetY;

        // Hysteresis so player exits swimming smoothly when walking back onto shore
        float enterDepth = isPlayerSwimming ? (swimStartDepth - 0.20f) : swimStartDepth;
        if (submersion <= 0.05f || (seabedDepth >= 0f && seabedDepth < enterDepth))
        {
            if (isPlayerSwimming || isPlayerInShallowWater || isPlayerInDeepWater)
            {
                ExitWater();
            }
            return;
        }

        // Deep water: Swimming enabled!
        isPlayerInShallowWater = false;
        isPlayerInDeepWater = true;
        isPlayerSwimming = true;

        Vector2 mv = AshboundInput.GetMoveVector();
        bool isActivelySwimming = mv.sqrMagnitude > 0.01f;
        bool isSprintSwim = isActivelySwimming && AshboundInput.IsSprintActive(true);

        float staminaDrain = isSprintSwim
            ? swimSprintStaminaPerSec
            : (isActivelySwimming ? swimMoveStaminaPerSec : swimTreadStaminaPerSec);

        if (playerStats.currentStamina > 0.5f)
        {
            exhaustedTimer = 0f;
            playerStats.ConsumeStamina(staminaDrain * Time.deltaTime);

            if (playerStats.currentStamina <= playerStats.maxStamina * 0.25f)
            {
                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("🏊 Low Stamina! Swim back to shore!");
                }
            }
            else if (showingWaterWarning)
            {
                showingWaterWarning = false;
                if (UIManager.Instance != null) UIManager.Instance.HideInteractionPrompt();
            }
        }
        else
        {
            // Out of stamina in deep water -> drowning damage starts!
            exhaustedTimer += Time.deltaTime;
            if (exhaustedTimer >= exhaustionGraceSeconds)
            {
                if (playerStats.lifeState == PlayerLifeState.Alive)
                {
                    playerStats.ApplyEnvironmentalDamage(drownDamagePerSecond * Time.deltaTime, "Deep Water Drowning");
                }
                else if (playerStats.lifeState == PlayerLifeState.Downed)
                {
                    playerStats.BecomeDead("Deep Water Drowning");
                }

                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("🌊 EXHAUSTED & DROWNING! Return to shore!");
                }
            }
            else
            {
                showingWaterWarning = true;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowInteractionPrompt("⚠️ Out of Stamina! Get to shallow water!");
                }
            }
        }
    }

    private bool IsPlayerOnSafeGroundOrShallowShore(Vector3 playerPos, out float seabedDepth)
    {
        seabedDepth = -1f;
        Ray ray = new Ray(playerPos + Vector3.up * 0.6f, Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(ray, 25f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            if (hit.collider.transform.root == playerObj.transform.root) continue;

            string hitName = hit.collider.name.ToLower();
            string rootName = hit.collider.transform.root.name.ToLower();
            bool isOceanWater = hitName.Contains("ocean") || hitName.Contains("water_plane") || hitName.Contains("hazard");
            if (isOceanWater) continue;

            // Bridges, ships, buildables, and caves are always solid safe platforms
            bool isPlatform = hit.collider.GetComponentInParent<RescueShip>() != null ||
                              hit.collider.GetComponentInParent<BuildableStructure>() != null ||
                              hitName.Contains("bridge") || hitName.Contains("deck") ||
                              hitName.Contains("ship") || hitName.Contains("cave") ||
                              rootName.Contains("bridge");

            if (isPlatform && hit.distance <= 1.8f)
            {
                return true;
            }

            // Sample terrain / island / rock height relative to water surface
            seabedDepth = waterSurfaceY - hit.point.y;
            float safeLimit = isPlayerSwimming ? (shallowMaxDepth - 0.15f) : shallowMaxDepth;
            return seabedDepth <= safeLimit;
        }
        return false;
    }

    private void ExitWater()
    {
        isPlayerInShallowWater = false;
        isPlayerInDeepWater = false;
        isPlayerSwimming = false;
        exhaustedTimer = 0f;
        if (showingWaterWarning && UIManager.Instance != null)
        {
            UIManager.Instance.HideInteractionPrompt();
        }
        showingWaterWarning = false;
    }

    public bool IsInDeepWater => isPlayerInDeepWater;
    public bool IsInShallowWater => isPlayerInShallowWater;
    public bool IsSwimming => isPlayerSwimming;
}
