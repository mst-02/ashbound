using System;
using UnityEngine;

public enum PlayerLifeState
{
    Alive,
    Downed,
    Dead
}

public class PlayerStats : MonoBehaviour, IInteractable
{
    public static PlayerStats LocalPlayer { get; private set; }
    public static PlayerStats Instance => LocalPlayer;

    [Header("Life State")]
    public PlayerLifeState lifeState = PlayerLifeState.Alive;
    public bool isSoloMode = true;

    [Header("Downed & Rescue Settings")]
    [Tooltip("Rescue window in seconds when downed near campfire.")]
    public float downedRescueDuration = 30f;
    [SerializeField] private float currentRescueTimer;
    [SerializeField] private bool fellNearCampfire;
    [SerializeField] private Vector3 positionAtFall;

    [Tooltip("Optional reference to the Rare Revive Stone asset.")]
    public ItemData rareReviveStoneItem;

    [Header("Portable Campfire State")]
    public bool hasPackedCampfireState = false;
    public float packedCampfireFuel = 0f;
    public int packedCampfireLevel = 1;

    [Header("Armor Dye Appearance")]
    public bool hasArmorTint = false;
    public Color equippedArmorTint = Color.white;

    public void ApplyArmorDye(Color tint)
    {
        hasArmorTint = true;
        equippedArmorTint = tint;
    }

    [Header("Health")]
    public float baseMaxHealth = 100f;
    public float maxHealth = 100f;
    public float currentHealth;

    [Header("Hunger")]
    public float maxHunger = 100f;
    public float currentHunger;
    public float hungerDepletionRate = 0.15f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float currentStamina;
    public float staminaRegenRate = 5f;
    public float sprintStaminaCost = 10f;

    [Header("Hydration / Thirst")]
    public float maxThirst = 100f;
    public float currentThirst = 100f;
    public float thirstDepletionRate = 0.08f;

    // --- Deprecated Sanity Stubs (Kept for backward compatibility) ---
    [System.Obsolete("Sanity system has been removed from gameplay")]
    public float maxSanity { get => 100f; set { } }
    [System.Obsolete("Sanity system has been removed from gameplay")]
    public float currentSanity { get => 100f; set { } }
    [System.Obsolete("Darkness sanity has been removed from gameplay")]
    public bool isInDarkness { get => false; set { } }

    // Decoupled C# Events
    public static event Action<PlayerLifeState> OnLifeStateChanged;
    public static event Action<float, bool> OnDownedTimerUpdated; // remainingSeconds, fellNearCampfire
    public static event Action OnPlayerRevived;

    public bool IsDowned => lifeState == PlayerLifeState.Downed;
    public bool IsDead => lifeState == PlayerLifeState.Dead;
    public bool FellNearCampfire => fellNearCampfire;
    public float RescueTimer => currentRescueTimer;

    void Awake()
    {
        if (GetComponent<PlayerCharacterCustomizer>() == null)
        {
            gameObject.AddComponent<PlayerCharacterCustomizer>();
        }

        if (!NetworkGameBridge.IsLocalOwner(gameObject))
        {
            return;
        }
        if (LocalPlayer != null && LocalPlayer != this)
        {
            Debug.LogWarning("[PlayerStats] Duplicate local PlayerStats component detected on " + gameObject.name + "! Destroying duplicate.");
            Destroy(this);
            return;
        }
        LocalPlayer = this;
    }

    public void RegisterAsLocalPlayer()
    {
        LocalPlayer = this;
    }

    void OnEnable()
    {
        Inventory.OnEquipmentChanged += HandleEquipmentChanged;
    }

    void OnDisable()
    {
        Inventory.OnEquipmentChanged -= HandleEquipmentChanged;
    }

    private void HandleEquipmentChanged()
    {
        RecalculateMaxHealthFromEquipment(adjustCurrentHealth: true);
    }

    public void RecalculateMaxHealthFromEquipment(bool adjustCurrentHealth = true)
    {
        if (baseMaxHealth <= 0f) baseMaxHealth = 100f;
        float armorHpBonus = Inventory.Instance != null ? Inventory.Instance.GetTotalArmorHealthBonus() : 0f;
        float newMax = Mathf.Max(1f, baseMaxHealth + armorHpBonus);
        float oldMax = Mathf.Max(1f, maxHealth);
        maxHealth = newMax;

        if (adjustCurrentHealth && lifeState == PlayerLifeState.Alive && newMax > oldMax)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + (newMax - oldMax));
        }
        else
        {
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
        }
        UpdateUI();
    }

    void Start()
    {
        // Guard against legacy serialized scene overrides (e.g., hungerDepletionRate = 1 draining in 100s)
        if (hungerDepletionRate > 0.35f) hungerDepletionRate = 0.14f;
        if (thirstDepletionRate > 0.25f) thirstDepletionRate = 0.08f;
        if (baseMaxHealth <= 0f) baseMaxHealth = maxHealth > 0f ? maxHealth : 100f;

        RecalculateMaxHealthFromEquipment(adjustCurrentHealth: false);
        currentHealth = maxHealth;
        currentHunger = maxHunger;
        currentThirst = maxThirst;
        currentStamina = maxStamina;
    }

    void Update()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;

        // Out-of-bounds void safety net: if player falls through terrain or walls into deep abyss, safely return to Campfire
        // Threshold lowered to -95f so subterranean caves and underground chambers can be explored freely
        if (transform.position.y < -95f)
        {
            Debug.LogWarning("[PlayerStats] Player fell out of bounds / into void! Teleporting safely to Campfire.");
            TeleportToCampfire();
            TakeDamage(10f, Vector3.zero, "Void Fall");
        }

        if (lifeState == PlayerLifeState.Alive)
        {
            HandleHunger();
            HandleThirst();
            HandleHealth();
            RegenerateStamina();
        }
        else if (lifeState == PlayerLifeState.Downed)
        {
            HandleDownedState();
        }

        UpdateUI();
    }

    void HandleHunger()
    {
        currentHunger -= hungerDepletionRate * AshboundGameModeManager.HungerDrainMultiplier * Time.deltaTime;
        currentHunger = Mathf.Clamp(currentHunger, 0f, maxHunger);
    }

    void HandleThirst()
    {
        float biomeMult = BiomeAtmosphereAndSurvival.CurrentThirstMultiplier;
        currentThirst -= thirstDepletionRate * biomeMult * AshboundGameModeManager.HungerDrainMultiplier * Time.deltaTime;
        currentThirst = Mathf.Clamp(currentThirst, 0f, maxThirst);
    }

    void HandleHealth()
    {
        if (currentHunger <= 0f)
        {
            // Starvation damage over time when hunger is 0
            currentHealth -= 2f * Time.deltaTime;
        }
        if (currentThirst <= 0f)
        {
            lastDamageSource = "Dehydration";
            currentHealth -= 1.4f * Time.deltaTime;
        }

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            BecomeDowned();
        }
    }

    void RegenerateStamina()
    {
        if (WaterHazard.Instance != null && WaterHazard.Instance.IsSwimming)
        {
            return;
        }

        if (currentStamina < maxStamina)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }
    }

    /// <summary>
    /// Applies direct environmental damage (drowning, freezing, poison) bypassing armor & shield mitigation.
    /// </summary>
    public void ApplyEnvironmentalDamage(float amount, string damageSource)
    {
        if (lifeState != PlayerLifeState.Alive || amount <= 0f) return;

        if (!string.IsNullOrEmpty(damageSource))
        {
            lastDamageSource = damageSource;
        }

        currentHealth -= amount;
        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            BecomeDowned();
        }
    }

    public string lastDamageSource = "The Shadows";

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, Vector3.zero, "Unknown");
    }

    public void TakeDamage(float amount, Vector3 knockbackDir, string damageSource = "Unknown")
    {
        if (lifeState != PlayerLifeState.Alive) return;

        if (!string.IsNullOrEmpty(damageSource) && damageSource != "Unknown")
        {
            lastDamageSource = damageSource;
        }

        float defense = Inventory.Instance != null ? Inventory.Instance.GetTotalArmorDefense() : 0f;
        float scaledDamage = amount * AshboundGameModeManager.DamageTakenMultiplier;
        float finalDamage = Mathf.Max(1f, scaledDamage - defense);

        PlayerCombat combat = GetComponent<PlayerCombat>();
        if (combat != null && combat.IsBlocking)
        {
            finalDamage *= 0.25f; // Shield blocks 75% of incoming damage
            Debug.Log("[PlayerStats] Shield Blocked 75% incoming damage!");
        }

        currentHealth -= finalDamage;
        if (NetworkGameBridge.IsLocalOwner(gameObject))
            AshboundAudioManager.PlayPlayerHurtSound();

        // Damage screen flash
        if (UIManager.Instance != null)
        {
            UIManager.Instance.TriggerDamageFlash(0.55f);
        }

        // Smooth physical recoil on player
        if (knockbackDir != Vector3.zero)
        {
            StartCoroutine(PlayerRecoilRoutine(knockbackDir.normalized * 3.5f));
        }

        if (currentHealth <= 0f)
        {
            currentHealth = 0f;
            BecomeDowned();
        }
    }

    private System.Collections.IEnumerator PlayerRecoilRoutine(Vector3 recoilVector)
    {
        CharacterController cc = GetComponent<CharacterController>();
        float elapsed = 0f;
        float duration = 0.20f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float step = 1f - (elapsed / duration);
            if (cc != null && cc.enabled)
            {
                cc.Move(recoilVector * step * Time.deltaTime * 6f);
            }
            else
            {
                transform.position += recoilVector * step * Time.deltaTime * 6f;
            }
            yield return null;
        }
    }

    void BecomeDowned()
    {
        if (lifeState != PlayerLifeState.Alive) return;

        lifeState = PlayerLifeState.Downed;
        positionAtFall = transform.position;
        currentRescueTimer = downedRescueDuration;

        // CRITICAL GDD RULE: Proximity to campfire is evaluated strictly at the moment of falling, not later!
        Campfire fire = Campfire.Instance != null ? Campfire.Instance : FindAnyObjectByType<Campfire>();
        if (fire != null && fire.isBurning)
        {
            float dist = Vector3.Distance(positionAtFall, fire.transform.position);
            fellNearCampfire = dist <= fire.lightRadius;
        }
        else
        {
            fellNearCampfire = false;
        }

        Debug.Log($"[PlayerStats] Player entered DOWNED state! Fell near campfire: {fellNearCampfire} (Distance check locked). Rescue timer: {downedRescueDuration}s");
        OnLifeStateChanged?.Invoke(lifeState);
        OnDownedTimerUpdated?.Invoke(currentRescueTimer, fellNearCampfire);
    }

    void HandleDownedState()
    {
        currentRescueTimer -= Time.deltaTime;
        OnDownedTimerUpdated?.Invoke(currentRescueTimer, fellNearCampfire);

        if (currentRescueTimer <= 0f)
        {
            BecomeDead("Rescue window expired!");
            return;
        }

        // Solo Mode Fallback Controls
        if (isSoloMode)
        {
            if (fellNearCampfire)
            {
                // In solo, crawling to/being at the campfire lets the player self-recover with Jump bind
                if (AshboundInput.GetActionDown(GameAction.Jump))
                {
                    Debug.Log("[PlayerStats] Solo player revived self near Campfire!");
                    Revive(0.35f);
                }
            }
            else
            {
                // Far from fire: Check if player has Rare Stone
                bool hasStone = HasRareReviveStone();
                if (hasStone && AshboundInput.GetActionDown(GameAction.Jump))
                {
                    ConsumeRareReviveStone();
                    Revive(0.50f);
                    Debug.Log("[PlayerStats] Solo player consumed Rare Revive Stone to resurrect!");
                }
                else if (!hasStone && AshboundInput.GetActionDown(GameAction.Jump))
                {
                    // Respawn at campfire with penalty
                    RespawnAtCampfire();
                }
            }
        }
    }

    public void BecomeDead(string reason)
    {
        lifeState = PlayerLifeState.Dead;
        currentHealth = 0f;
        string cause = string.IsNullOrEmpty(reason) ? lastDamageSource : reason;
        Debug.Log($"[PlayerStats] Player DIED: {cause}");
        OnLifeStateChanged?.Invoke(lifeState);

        if (NetworkGameBridge.IsLocalOwner(gameObject) && Inventory.Instance != null)
        {
            WorldDropHelper.SpawnDeathLootBag(transform.position, Inventory.Instance);
        }

        int days = DayNightCycle.Instance != null ? DayNightCycle.Instance.currentDay : 1;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowDeathScreen(days, cause);
        }

        if (isSoloMode)
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver(cause);
            }
        }
    }

    public void Revive(float healthPercentage = 0.4f)
    {
        lifeState = PlayerLifeState.Alive;
        currentHealth = Mathf.Max(maxHealth * healthPercentage, 20f);
        currentHunger = Mathf.Max(currentHunger, 35f);

        // Always revive safely next to the Campfire!
        TeleportToCampfire();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.HideDeathScreen();
        }

        Debug.Log($"[PlayerStats] REVIVE SUCCESSFUL! Restored to {currentHealth:F0} HP at Campfire.");
        OnLifeStateChanged?.Invoke(lifeState);
        OnPlayerRevived?.Invoke();
    }

    public void RespawnAtCampfire()
    {
        Revive(0.35f);
        currentHunger = Mathf.Max(currentHunger, 35f);
        Debug.Log("[PlayerStats] Solo player safely respawned at Campfire.");
    }

    public void TeleportToCampfire()
    {
        Campfire fire = Campfire.FindNearestLitCampfire(transform.position, 99999f)
            ?? (Campfire.Instance != null ? Campfire.Instance : FindAnyObjectByType<Campfire>());
        Vector3 targetPos;

        if (fire != null && fire.isBurning)
        {
            targetPos = fire.transform.position + fire.transform.forward * 2.2f + Vector3.up * 0.5f;
        }
        else
        {
            Campfire anyFire = Campfire.AllCampfires.Count > 0 ? Campfire.AllCampfires[0] : null;
            if (anyFire != null)
            {
                targetPos = anyFire.transform.position + Vector3.right * 2.5f + Vector3.up * 0.5f;
            }
            else
            {
                // Fallback safe western starter beach cove when no campfire exists in scene
                Vector3 westernBeach = new Vector3(-214f, 40f, -92f);
                if (WorldDropHelper.TrySampleSolidGround(westernBeach, null, out Vector3 groundPt))
                    targetPos = groundPt + Vector3.up * 0.6f;
                else
                    targetPos = new Vector3(-214f, 4.5f, -92f);
            }
        }

        PlayerMovement movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.Teleport(targetPos);
        }
        else
        {
            CharacterController cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            transform.position = targetPos;
            if (cc != null) cc.enabled = true;
        }

        Debug.Log($"[PlayerStats] Teleported safely to Campfire at {targetPos}");
    }

    bool HasRareReviveStone()
    {
        if (Inventory.Instance == null) return false;
        if (rareReviveStoneItem != null && Inventory.Instance.HasItem(rareReviveStoneItem, 1)) return true;
        return Inventory.Instance.GetItemCountById("rare_stone") > 0;
    }

    bool ConsumeRareReviveStone()
    {
        if (Inventory.Instance == null) return false;
        if (rareReviveStoneItem != null && Inventory.Instance.RemoveItem(rareReviveStoneItem, 1)) return true;

        var slots = Inventory.Instance.GetAllSlots();
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].item != null && (slots[i].item.isReviveStone || slots[i].item.itemId == "rare_stone"))
            {
                return Inventory.Instance.RemoveItem(slots[i].item, 1);
            }
        }
        return false;
    }

    // --- IInteractable Implementation (For Co-op Allies to revive this player) ---
    public string GetInteractionPrompt()
    {
        if (lifeState == PlayerLifeState.Alive) return "";

        if (lifeState == PlayerLifeState.Downed && fellNearCampfire)
        {
            return $"[E] Revive Ally ({currentRescueTimer:F0}s remaining)";
        }
        else
        {
            return "[E] Revive Ally (Requires Rare Revive Stone)";
        }
    }

    public void OnInteract(GameObject interactor)
    {
        if (lifeState == PlayerLifeState.Alive) return;

        if (lifeState == PlayerLifeState.Downed && fellNearCampfire)
        {
            // Free rescue within 30s window near campfire
            Revive(0.35f);
            Debug.Log("[PlayerStats] Ally successfully rescued near campfire!");
        }
        else
        {
            // Requires Rare Revive Stone
            Inventory interactorInv = interactor.GetComponent<Inventory>();
            if (interactorInv == null) interactorInv = Inventory.Instance;

            if (interactorInv != null)
            {
                bool stoneUsed = false;
                if (rareReviveStoneItem != null && interactorInv.RemoveItem(rareReviveStoneItem, 1))
                {
                    stoneUsed = true;
                }
                else
                {
                    var slots = interactorInv.GetAllSlots();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (slots[i] != null && slots[i].item != null && (slots[i].item.isReviveStone || slots[i].item.itemId == "rare_stone"))
                        {
                            stoneUsed = interactorInv.RemoveItem(slots[i].item, 1);
                            break;
                        }
                    }
                }

                if (stoneUsed)
                {
                    Revive(0.50f);
                    Debug.Log("[PlayerStats] Ally successfully revived using Rare Revive Stone!");
                }
                else
                {
                    Debug.Log("[PlayerStats] Interactor does NOT have a Rare Revive Stone!");
                }
            }
        }
    }

    public void Heal(float amount)
    {
        if (lifeState == PlayerLifeState.Alive)
        {
            currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
            UpdateUI();
        }
    }

    public void Eat(float hungerAmount, float healthAmount = 0f)
    {
        if (lifeState != PlayerLifeState.Alive) return;

        currentHunger = Mathf.Clamp(currentHunger + hungerAmount, 0f, maxHunger);

        // Always heal player when eating! If specific healAmount provided, use it; otherwise provide a solid heal
        float healToApply = healthAmount > 0f ? healthAmount : Mathf.Max(15f, hungerAmount * 0.45f);
        Heal(healToApply);

        UpdateUI();
    }

    public void Eat(float amount)
    {
        Eat(amount, 0f);
    }

    public void RestoreThirst(float amount)
    {
        if (lifeState != PlayerLifeState.Alive || amount <= 0f) return;
        currentThirst = Mathf.Clamp(currentThirst + amount, 0f, maxThirst);
        UpdateUI();
    }

    public void Drink(float amount)
    {
        if (lifeState != PlayerLifeState.Alive) return;
        RestoreThirst(amount);
        Heal(amount * 0.15f);
    }

    public bool ConsumeStamina(float amount)
    {
        if (currentStamina >= amount * Time.deltaTime)
        {
            currentStamina -= amount * Time.deltaTime;
            return true;
        }
        return false;
    }

    void UpdateUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdatePlayerStats(
                currentHealth / Mathf.Max(1f, maxHealth),
                currentHunger / Mathf.Max(1f, maxHunger),
                currentThirst / Mathf.Max(1f, maxThirst),
                currentStamina / Mathf.Max(1f, maxStamina),
                1f
            );
        }
    }

    // --- Developer Testing Shortcuts ---
    [ContextMenu("Debug: Fall Downed (Simulate Lethal Damage)")]
    public void DebugFallDowned()
    {
        TakeDamage(maxHealth + 10f);
    }

    [ContextMenu("Debug: Revive Player")]
    public void DebugRevive()
    {
        Revive(0.5f);
    }
}
