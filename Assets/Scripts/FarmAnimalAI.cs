using System.Collections.Generic;
using UnityEngine;

public enum FarmAnimalSpecies
{
    Cow,
    Sheep,
    Pig,
    Boar,
    Deer,
    Rabbit
}

/// <summary>
/// Unified Farm Livestock & Wild Boar AI for Ashbound:
/// - Cows: Milkable ([E] -> Fresh Milk), yield Raw Beef + Leather on defeat.
/// - Sheep: Shearable ([E] -> Wool), yield Raw Game + Wool on defeat.
/// - Pigs: Herdable & breedable in closed fed pens, yield Raw Game + Leather on defeat.
/// - Boars: Wild territorial variants that fight back when provoked, yield Raw Game + Leather.
/// - Closed Fed FarmEnclosure breeding + Feed-luring with Berries/Apples/Leaves.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class FarmAnimalAI : MonoBehaviour, IInteractable
{
    public static readonly List<FarmAnimalAI> AllLivestock = new List<FarmAnimalAI>();

    [Header("Species & Growth")]
    public FarmAnimalSpecies species = FarmAnimalSpecies.Cow;
    public bool isJuvenile = false;
    public float juvenileAgeTimer = 90f;

    [Header("Health & Combat")]
    public int maxHits = 5;
    public int currentHits = 0;
    public bool isDead = false;
    public float attackDamage = 12f;
    public float attackCooldown = 1.6f;

    [Header("Movement")]
    public float walkSpeed = 1.8f;
    public float runSpeed = 4.9f;
    public float turnSpeed = 6.5f;
    public float wanderRadius = 18f;

    [Header("Farm Resource & Breeding")]
    public float harvestCooldownSeconds = 95f;
    public float breedingCooldownSeconds = 135f;

    private enum AnimalState { Idle, Wandering, Grazing, Following, Fleeing, Aggressive }
    private AnimalState currentState = AnimalState.Idle;

    private Vector3 homePosition;
    private Vector3 wanderTarget;
    private float stateTimer = 0f;
    private float fleeTimer = 0f;
    private Vector3 fleeDir;
    private float currentSpeed = 0f;
    private float lastHitTime = -1f;
    private float attackTimer = 0f;

    private Transform followTarget;
    private float followRemaining = 0f;

    private float harvestCooldownRemaining = 0f;
    private float breedTimer = 75f;
    private bool hasWoolCoat = true;

    private Transform visualRoot;
    private Transform woolCoatTransform;
    private float animCycle = 0f;
    private Vector3 baseVisualPos;

    private Transform cachedPlayer;
    private NightMutationController nightMutation;

    private void OnEnable()
    {
        if (!AllLivestock.Contains(this)) AllLivestock.Add(this);
    }

    private void OnDisable()
    {
        AllLivestock.Remove(this);
    }

    private void Awake()
    {
        ConfigureSpeciesDefaults();
        EnsureVisualHierarchy();
        AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = species == FarmAnimalSpecies.Cow ? MeatSpecies.Beef : MeatSpecies.Game;

        homePosition = transform.position;
        SnapToGroundImmediate();
        PickNewWanderTarget();
        stateTimer = Random.Range(1f, 4f);
    }

    private void ConfigureSpeciesDefaults()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        switch (species)
        {
            case FarmAnimalSpecies.Cow:
                maxHits = 6;
                walkSpeed = 1.3f;
                runSpeed = 3.6f;
                col.radius = 0.65f;
                col.height = 1.6f;
                col.center = new Vector3(0f, 0.8f, 0f);
                break;
            case FarmAnimalSpecies.Sheep:
                maxHits = 4;
                walkSpeed = 1.4f;
                runSpeed = 4.0f;
                col.radius = 0.48f;
                col.height = 1.2f;
                col.center = new Vector3(0f, 0.6f, 0f);
                break;
            case FarmAnimalSpecies.Pig:
                maxHits = 4;
                walkSpeed = 1.5f;
                runSpeed = 4.4f;
                col.radius = 0.45f;
                col.height = 1.0f;
                col.center = new Vector3(0f, 0.5f, 0f);
                break;
            case FarmAnimalSpecies.Boar:
                maxHits = 5;
                walkSpeed = 1.8f;
                runSpeed = 5.5f;
                attackDamage = 14f;
                col.radius = 0.52f;
                col.height = 1.1f;
                col.center = new Vector3(0f, 0.55f, 0f);
                break;
            case FarmAnimalSpecies.Deer:
                maxHits = 4;
                walkSpeed = 2.0f;
                runSpeed = 7.8f;
                col.radius = 0.46f;
                col.height = 1.45f;
                col.center = new Vector3(0f, 0.72f, 0f);
                break;
            case FarmAnimalSpecies.Rabbit:
                maxHits = 1;
                walkSpeed = 1.5f;
                runSpeed = 6.2f;
                col.radius = 0.25f;
                col.height = 0.56f;
                col.center = new Vector3(0f, 0.28f, 0f);
                break;
        }

        float baseScale = GetSpeciesBaseScale(species);
        transform.localScale = Vector3.one * (isJuvenile ? baseScale * 0.62f : baseScale);
    }

    public static float GetSpeciesBaseScale(FarmAnimalSpecies s)
    {
        return s switch
        {
            FarmAnimalSpecies.Cow => 1.04f,
            FarmAnimalSpecies.Deer => 0.82f,
            FarmAnimalSpecies.Sheep => 0.78f,
            FarmAnimalSpecies.Pig => 0.80f,
            FarmAnimalSpecies.Boar => 0.78f,
            FarmAnimalSpecies.Rabbit => 0.50f,
            _ => 1.0f
        };
    }

    public void SetJuvenile(bool juvenile)
    {
        isJuvenile = juvenile;
        juvenileAgeTimer = 90f;
        float baseScale = GetSpeciesBaseScale(species);
        transform.localScale = Vector3.one * (isJuvenile ? baseScale * 0.62f : baseScale);
    }

    private void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        if (cachedPlayer == null && PlayerStats.LocalPlayer != null)
        {
            cachedPlayer = PlayerStats.LocalPlayer.transform;
        }

        if (isJuvenile)
        {
            juvenileAgeTimer -= Time.deltaTime;
            if (juvenileAgeTimer <= 0f)
            {
                isJuvenile = false;
                transform.localScale = Vector3.one * GetSpeciesBaseScale(species);
            }
        }

        if (harvestCooldownRemaining > 0f)
        {
            FarmEnclosure currentPen = FarmEnclosure.FindFedEnclosedPenContaining(transform.position);
            float rate = currentPen != null ? 1.45f : 1.0f;
            harvestCooldownRemaining = Mathf.Max(0f, harvestCooldownRemaining - Time.deltaTime * rate);
            if (species == FarmAnimalSpecies.Sheep && !hasWoolCoat && harvestCooldownRemaining <= 0f)
            {
                hasWoolCoat = true;
                if (woolCoatTransform != null) woolCoatTransform.localScale = Vector3.one;
            }
            else if (species == FarmAnimalSpecies.Sheep && !hasWoolCoat && woolCoatTransform != null)
            {
                float growT = 1f - (harvestCooldownRemaining / Mathf.Max(1f, harvestCooldownSeconds));
                woolCoatTransform.localScale = Vector3.Lerp(new Vector3(0.76f, 0.72f, 0.76f), Vector3.one, growT);
            }
        }

        UpdateNightOrBoarAggro();
        UpdateStateMachine();
        UpdateWalkAnimation();
        UpdateBreeding();
        SnapToTerrainSmooth();
    }

    private void UpdateNightOrBoarAggro()
    {
        if (cachedPlayer == null) return;

        bool nightHostile = nightMutation != null && nightMutation.isNightMutated;
        if (nightHostile)
        {
            Campfire litFire = Campfire.FindNearestLitCampfire(transform.position, 32f);
            if (litFire != null && Vector3.Distance(transform.position, litFire.transform.position) <= litFire.lightRadius + 0.5f)
            {
                TriggerFlee(litFire.transform.position);
                return;
            }
            float nightDist = Vector3.Distance(transform.position, cachedPlayer.position);
            float sightRange = species == FarmAnimalSpecies.Boar ? 24f : 20f;
            if (nightDist <= sightRange)
            {
                currentState = AnimalState.Aggressive;
            }
            else if (currentState == AnimalState.Aggressive && nightDist > sightRange + 8f)
            {
                currentState = AnimalState.Idle;
            }
            return;
        }

        if (species == FarmAnimalSpecies.Boar && currentState != AnimalState.Aggressive)
        {
            float dist = Vector3.Distance(transform.position, cachedPlayer.position);
            if (dist < 6.5f)
            {
                currentState = AnimalState.Aggressive;
            }
        }
        else if ((species == FarmAnimalSpecies.Deer || species == FarmAnimalSpecies.Rabbit) && currentState != AnimalState.Fleeing)
        {
            float dist = Vector3.Distance(transform.position, cachedPlayer.position);
            float fleeRange = species == FarmAnimalSpecies.Deer ? 5.6f : 4.2f;
            if (dist < fleeRange && followTarget == null)
            {
                TriggerFlee(cachedPlayer.position);
            }
        }
    }

    private void UpdateStateMachine()
    {
        stateTimer -= Time.deltaTime;
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;

        if (followTarget != null && followRemaining > 0f && currentState != AnimalState.Fleeing && currentState != AnimalState.Aggressive)
        {
            followRemaining -= Time.deltaTime;
            currentState = AnimalState.Following;
            if (followRemaining <= 0f) followTarget = null;
        }

        switch (currentState)
        {
            case AnimalState.Idle:
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                if (stateTimer <= 0f)
                {
                    if (Random.value < 0.35f)
                    {
                        currentState = AnimalState.Grazing;
                        stateTimer = Random.Range(2.5f, 4.5f);
                    }
                    else
                    {
                        PickNewWanderTarget();
                        currentState = AnimalState.Wandering;
                        stateTimer = Random.Range(4f, 8f);
                    }
                }
                break;

            case AnimalState.Grazing:
                currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                if (stateTimer <= 0f)
                {
                    currentState = AnimalState.Idle;
                    stateTimer = Random.Range(1.5f, 3.5f);
                }
                break;

            case AnimalState.Wandering:
                MoveTowardsFlat(wanderTarget, walkSpeed);
                if (Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z),
                        new Vector3(wanderTarget.x, 0f, wanderTarget.z)) < 1.1f || stateTimer <= 0f)
                {
                    currentState = AnimalState.Idle;
                    stateTimer = Random.Range(2f, 5f);
                }
                break;

            case AnimalState.Following:
                if (followTarget == null)
                {
                    currentState = AnimalState.Idle;
                    stateTimer = 2f;
                    break;
                }
                float distToLeader = Vector3.Distance(transform.position, followTarget.position);
                if (distToLeader > 2.6f)
                {
                    MoveTowardsFlat(followTarget.position, walkSpeed * 1.35f);
                }
                else
                {
                    currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, Time.deltaTime * 6f);
                }
                homePosition = transform.position;
                break;

            case AnimalState.Fleeing:
                fleeTimer -= Time.deltaTime;
                MoveTowardsFlat(transform.position + fleeDir * 5f, runSpeed);
                if (fleeTimer <= 0f)
                {
                    currentState = AnimalState.Idle;
                    stateTimer = 2.5f;
                }
                break;

            case AnimalState.Aggressive:
                if (cachedPlayer == null)
                {
                    currentState = AnimalState.Idle;
                    break;
                }
                float dist = Vector3.Distance(transform.position, cachedPlayer.position);
                float maxNightAggro = species == FarmAnimalSpecies.Boar ? 30f : 26f;
                bool stayHostile = (nightMutation != null && nightMutation.isNightMutated && dist <= maxNightAggro) || (species == FarmAnimalSpecies.Boar && dist < 16f);
                if (!stayHostile)
                {
                    currentState = AnimalState.Idle;
                    stateTimer = 2f;
                    break;
                }

                MoveTowardsFlat(cachedPlayer.position, runSpeed);
                if (dist <= 2.15f && attackTimer <= 0f)
                {
                    attackTimer = attackCooldown;
                    PlayerStats ps = cachedPlayer.GetComponent<PlayerStats>();
                    if (ps != null)
                    {
                        ps.TakeDamage(attackDamage);
                    }
                }
                break;
        }
    }

    private void MoveTowardsFlat(Vector3 target, float targetSpeed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.04f)
        {
            currentSpeed = 0f;
            return;
        }
        dir.Normalize();

        // Keep enclosed animals mostly inside closed pen walls unless feed-lured through an open gate
        if (currentState == AnimalState.Wandering)
        {
            FarmEnclosure ownPen = FarmEnclosure.FindEnclosedPenContaining(transform.position);
            if (ownPen != null && !ownPen.ContainsPoint(transform.position + dir * 1.4f))
            {
                dir = (ownPen.transform.position - transform.position);
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f) dir.Normalize();
            }
        }

        // Gentle sibling separation so animals NEVER pile or climb on top of one another!
        Vector3 sepForce = Vector3.zero;
        for (int i = 0; i < AllLivestock.Count; i++)
        {
            var other = AllLivestock[i];
            if (other == null || other == this || other.isDead) continue;
            Vector3 diff = transform.position - other.transform.position;
            diff.y = 0f;
            float dSq = diff.sqrMagnitude;
            if (dSq > 0.0001f && dSq < 2.25f)
            {
                sepForce += diff.normalized * (1.5f - Mathf.Sqrt(dSq));
            }
        }
        if (sepForce.sqrMagnitude > 0.001f)
        {
            dir = (dir + sepForce * 1.4f).normalized;
        }

        // Draw calm livestock gently toward any filled Feeding Trough within 18m
        if (currentState == AnimalState.Wandering)
        {
            FeedingTroughInteractable trough = FeedingTroughInteractable.FindNearestFilledTrough(transform.position, 18f);
            if (trough != null)
            {
                Vector3 toTrough = trough.transform.position - transform.position;
                toTrough.y = 0f;
                if (toTrough.magnitude > 2.6f)
                    dir = toTrough.normalized;
            }
        }

        Vector3 nextPos = transform.position + dir * (targetSpeed * Time.deltaTime);
        nextPos = WorldDropHelper.ResolveAnimalObstacleSlide(transform.position, nextPos, 0.52f, transform.root);
        if (IsUnsafeStep(nextPos))
        {
            PickNewWanderTarget();
            return;
        }

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Time.deltaTime * 10f);
        transform.position = nextPos;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * turnSpeed);
    }

    private bool IsUnsafeStep(Vector3 candidate)
    {
        if (WorldDropHelper.TrySampleAnimalGround(candidate, transform, out float gy))
        {
            if (gy < 0.65f) return true;
            return false;
        }
        return true;
    }

    private void PickNewWanderTarget()
    {
        FarmEnclosure pen = FarmEnclosure.FindEnclosedPenContaining(transform.position);
        if (pen != null)
        {
            float r = Random.Range(0.5f, Mathf.Max(1.5f, pen.estimatedRadius - 1.0f));
            float a = Random.Range(0f, Mathf.PI * 2f);
            wanderTarget = pen.transform.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            return;
        }

        Vector2 rnd = Random.insideUnitCircle * wanderRadius;
        wanderTarget = homePosition + new Vector3(rnd.x, 0f, rnd.y);
    }

    private void UpdateBreeding()
    {
        if (isJuvenile || species == FarmAnimalSpecies.Boar || currentState == AnimalState.Fleeing) return;

        FarmEnclosure pen = FarmEnclosure.FindFedEnclosedPenContaining(transform.position);
        if (pen == null) return;

        int sameSpeciesCount = 0;
        for (int i = 0; i < AllLivestock.Count; i++)
        {
            FarmAnimalAI other = AllLivestock[i];
            if (other == null || other.isDead || other.species != species) continue;
            if (pen.ContainsPoint(other.transform.position))
            {
                sameSpeciesCount++;
            }
        }

        if (sameSpeciesCount < 2 || sameSpeciesCount >= 6) return;

        breedTimer -= Time.deltaTime;
        if (breedTimer <= 0f)
        {
            breedTimer = breedingCooldownSeconds;
            if (pen.ConsumeFeed(1))
            {
                Vector3 spawnPos = transform.position + transform.right * 1.1f;
                GameObject babyObj = new GameObject($"Offspring_{species}");
                babyObj.transform.position = spawnPos;
                babyObj.AddComponent<CapsuleCollider>();
                FarmAnimalAI baby = babyObj.AddComponent<FarmAnimalAI>();
                baby.species = species;
                baby.SetJuvenile(true);

                UIManager.Instance?.ShowTemporaryPrompt($"🐣 New baby {species} born inside your farm pen!", 2.4f);
            }
        }
    }

    public void TakeHit(Vector3 attackerPos, int damageHits = 1)
    {
        if (isDead) return;
        if (Time.time - lastHitTime < 0.35f) return;
        lastHitTime = Time.time;

        currentHits += Mathf.Max(1, damageHits);
        followTarget = null;
        followRemaining = 0f;

        if (Application.isPlaying)
        {
            Vector3 hitAway = (transform.position - attackerPos).normalized;
            AshboundVfxAndAnim.SpawnImpactBurst(
                transform.position + Vector3.up * 0.65f,
                hitAway + Vector3.up * 0.45f,
                new Color(0.76f, 0.08f, 0.08f),
                new Color(0.55f, 0.06f, 0.06f),
                10, 3.0f, 0.065f);
        }

        if (currentHits >= maxHits)
        {
            Die();
        }
        else if (species == FarmAnimalSpecies.Boar)
        {
            currentState = AnimalState.Aggressive;
        }
        else
        {
            TriggerFlee(attackerPos);
        }
    }

    private void TriggerFlee(Vector3 threatPos)
    {
        Vector3 away = transform.position - threatPos;
        away.y = 0f;
        fleeDir = away.sqrMagnitude > 0.01f ? away.normalized : transform.forward;
        currentState = AnimalState.Fleeing;
        fleeTimer = 4.5f;
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        bool mutated = nightMutation != null && nightMutation.isNightMutated && !PlayerCombat.IsLocalPlayerHoldingPurifyingKnife();
        MeatSpecies meatSpecies = species == FarmAnimalSpecies.Cow ? MeatSpecies.Beef : MeatSpecies.Game;
        ItemData meat = mutated
            ? MeatDataHelper.GetMeatItem(meatSpecies, MeatState.Corrupted)
            : MeatDataHelper.GetMeatItem(meatSpecies, MeatState.Raw);

        if (meat != null)
        {
            int meatQty = mutated ? 1 : 2;
            WorldDropHelper.SpawnDrop(meat, meatQty, transform.position + Vector3.up * 0.3f, 0.5f);
        }

        if (!mutated)
        {
            if (species == FarmAnimalSpecies.Sheep)
            {
                ItemData wool = AshboundAssetRegistry.GetItem("wool");
                if (wool != null) WorldDropHelper.SpawnDrop(wool, 1, transform.position + Vector3.up * 0.3f, 0.65f);
            }
            else
            {
                ItemData leather = AshboundAssetRegistry.GetItem("leather");
                int leatherQty = species == FarmAnimalSpecies.Cow ? 2 : 1;
                if (leather != null) WorldDropHelper.SpawnDrop(leather, leatherQty, transform.position + Vector3.up * 0.3f, 0.65f);
            }

            if (species == FarmAnimalSpecies.Cow || species == FarmAnimalSpecies.Deer || species == FarmAnimalSpecies.Boar)
            {
                ItemData bone = AshboundAssetRegistry.GetItem("bone");
                if (bone != null) WorldDropHelper.SpawnDrop(bone, 1, transform.position + Vector3.up * 0.3f, 0.6f);
            }
            if (species == FarmAnimalSpecies.Pig || species == FarmAnimalSpecies.Boar || species == FarmAnimalSpecies.Cow)
            {
                ItemData fat = AshboundAssetRegistry.GetItem("animal_fat");
                if (fat != null) WorldDropHelper.SpawnDrop(fat, species == FarmAnimalSpecies.Boar ? 2 : 1, transform.position + Vector3.up * 0.3f, 0.7f);
            }
        }

        UIManager.Instance?.ShowTemporaryPrompt($"🍖 Defeated {species}! Drops scattered on the ground.", 2.0f);
        if (Application.isPlaying) Destroy(gameObject, 0.1f);
        else DestroyImmediate(gameObject);
    }

    public bool IsInsideFarmPen()
    {
        return FarmEnclosure.FindEnclosedPenContaining(transform.position) != null;
    }

    public string GetInteractionPrompt()
    {
        if (isDead || isJuvenile) return "";

        if (species != FarmAnimalSpecies.Boar && IsPlayerHoldingFeed())
        {
            return $"🌿 [E] Feed-Lure {species} (Follows to Pen)";
        }

        if (species == FarmAnimalSpecies.Cow && harvestCooldownRemaining <= 0f)
        {
            return IsInsideFarmPen()
                ? "🥛 [E] Milk Cow (+Fresh Milk)"
                : "🏠 Lure Cow into a Fenced Pen to Milk";
        }
        if (species == FarmAnimalSpecies.Sheep && harvestCooldownRemaining <= 0f)
        {
            return IsInsideFarmPen()
                ? "🧶 [E] Shear Sheep (+Wool)"
                : "🏠 Lure Sheep into a Fenced Pen to Shear";
        }
        return "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isDead || isJuvenile) return;

        if (species != FarmAnimalSpecies.Boar && IsPlayerHoldingFeed())
        {
            followTarget = interactor != null ? interactor.transform : cachedPlayer;
            followRemaining = 30f;
            currentState = AnimalState.Following;
            UIManager.Instance?.ShowTemporaryPrompt($"🐾 {species} is following you! Lead it into a fenced pen.", 2.4f);
            return;
        }

        if (species == FarmAnimalSpecies.Cow && harvestCooldownRemaining <= 0f)
        {
            if (!IsInsideFarmPen())
            {
                UIManager.Instance?.ShowTemporaryPrompt("🏠 Build a fenced Farm Pen & lure the Cow inside to milk it!", 2.6f);
                return;
            }
            ItemData milk = AshboundAssetRegistry.GetItem("fresh_milk");
            if (milk != null)
            {
                GrantOrDropItem(milk, 1);
                harvestCooldownRemaining = harvestCooldownSeconds;
                UIManager.Instance?.ShowTemporaryPrompt("🥛 Milked Cow -> +1 Fresh Milk!", 2.0f);
            }
            return;
        }

        if (species == FarmAnimalSpecies.Sheep && harvestCooldownRemaining <= 0f)
        {
            if (!IsInsideFarmPen())
            {
                UIManager.Instance?.ShowTemporaryPrompt("🏠 Put this Sheep in a fenced Farm Pen to shear it alive (or hunt wild Sheep for Wool)!", 2.6f);
                return;
            }
            ItemData wool = AshboundAssetRegistry.GetItem("wool");
            if (wool != null)
            {
                GrantOrDropItem(wool, 1);
                harvestCooldownRemaining = harvestCooldownSeconds;
                hasWoolCoat = false;
                if (woolCoatTransform != null) woolCoatTransform.localScale = new Vector3(0.76f, 0.72f, 0.76f);
                AshboundVfxAndAnim.PlayPulseBounce(this, transform, 1.10f, 0.25f);
                AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.7f, Vector3.up,
                    new Color(0.96f, 0.95f, 0.91f), Color.white, 10, 2.6f, 0.08f);
                UIManager.Instance?.ShowTemporaryPrompt("🧶 Sheared Sheep -> +1 Wool!", 2.0f);
            }
        }
    }

    private static bool IsPlayerHoldingFeed()
    {
        if (Inventory.Instance == null) return false;
        ItemData held = Inventory.Instance.GetActiveHotbarItem();
        if (held == null || string.IsNullOrEmpty(held.itemId)) return false;
        string id = held.itemId.ToLowerInvariant();
        return id.Contains("berries") || id.Contains("apple") || id == "leaves";
    }

    private void GrantOrDropItem(ItemData item, int amount)
    {
        if (Inventory.Instance != null)
        {
            int added = Inventory.Instance.AddItemReturningAdded(item, amount);
            int remaining = amount - added;
            if (remaining > 0)
            {
                WorldDropHelper.SpawnDrop(item, remaining, transform.position + Vector3.up * 0.4f, 0.6f);
            }
        }
        else
        {
            WorldDropHelper.SpawnDrop(item, amount, transform.position + Vector3.up * 0.4f, 0.6f);
        }
    }

    private void UpdateWalkAnimation()
    {
        if (visualRoot == null) return;
        if (currentSpeed > 0.15f)
        {
            animCycle += Time.deltaTime * currentSpeed * (species == FarmAnimalSpecies.Rabbit ? 3.2f : 2.5f);
            float hopHeight = species == FarmAnimalSpecies.Rabbit ? 0.14f : 0.07f;
            visualRoot.localPosition = baseVisualPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(animCycle)) * hopHeight, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(animCycle) * 3.2f);
        }
        else if (currentState == AnimalState.Grazing)
        {
            animCycle += Time.deltaTime * 4f;
            visualRoot.localPosition = baseVisualPos + new Vector3(0f, -0.05f, 0f);
            visualRoot.localRotation = Quaternion.Euler(8f + Mathf.Sin(animCycle) * 4f, 0f, 0f);
        }
        else
        {
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, baseVisualPos, Time.deltaTime * 8f);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        }
    }

    private void SnapToGroundImmediate()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy) && gy > 0.55f)
        {
            Vector3 p = transform.position;
            p.y = gy;
            transform.position = p;
        }
    }

    private void SnapToTerrainSmooth()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy) && gy > 0.55f)
        {
            Vector3 p = transform.position;
            p.y = Mathf.Lerp(p.y, gy, Time.deltaTime * 16f);
            transform.position = p;
        }
    }

    private void EnsureVisualHierarchy()
    {
        Transform existing = transform.Find("VisualModel");
        if (existing != null)
        {
            visualRoot = existing;
            baseVisualPos = visualRoot.localPosition;
            if (woolCoatTransform == null) woolCoatTransform = visualRoot.Find("WoolCoat");
            return;
        }

        string rigKey = species switch
        {
            FarmAnimalSpecies.Cow => "Creature_Cow_3D",
            FarmAnimalSpecies.Sheep => "Creature_Sheep_3D",
            FarmAnimalSpecies.Pig => "Creature_Pig_3D",
            FarmAnimalSpecies.Boar => "Creature_Boar_3D",
            FarmAnimalSpecies.Deer => "Creature_Deer_3D",
            FarmAnimalSpecies.Rabbit => "Creature_Rabbit_3D",
            _ => null
        };
        GameObject rigPref = !string.IsNullOrEmpty(rigKey) ? AshboundAssetRegistry.GetPrefab(rigKey) : null;
        if (rigPref != null)
        {
            GameObject inst = Instantiate(rigPref, transform);
            Transform vm = inst.transform.Find("VisualModel");
            if (vm != null)
            {
                vm.SetParent(transform, false);
                vm.name = "VisualModel";
                if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
                visualRoot = vm;
                baseVisualPos = Vector3.zero;
                woolCoatTransform = visualRoot.Find("WoolCoat");
                return;
            }
            if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
        }

        GameObject root = new GameObject("VisualModel");
        root.transform.SetParent(transform, false);
        visualRoot = root.transform;
        baseVisualPos = Vector3.zero;

        switch (species)
        {
            case FarmAnimalSpecies.Cow:
                BuildPart("Body", PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(0.88f, 0.78f, 1.55f), new Color(0.92f, 0.90f, 0.86f));
                BuildPart("Spot1", PrimitiveType.Cube, new Vector3(0.45f, 0.92f, 0.25f), new Vector3(0.05f, 0.42f, 0.55f), new Color(0.18f, 0.14f, 0.12f));
                BuildPart("Spot2", PrimitiveType.Cube, new Vector3(-0.45f, 0.88f, -0.35f), new Vector3(0.05f, 0.45f, 0.48f), new Color(0.18f, 0.14f, 0.12f));
                BuildPart("Head", PrimitiveType.Cube, new Vector3(0f, 1.05f, 0.98f), new Vector3(0.55f, 0.52f, 0.52f), new Color(0.88f, 0.84f, 0.78f));
                BuildPart("HornL", PrimitiveType.Cube, new Vector3(-0.32f, 1.32f, 0.95f), new Vector3(0.10f, 0.20f, 0.10f), new Color(0.82f, 0.76f, 0.58f));
                BuildPart("HornR", PrimitiveType.Cube, new Vector3(0.32f, 1.32f, 0.95f), new Vector3(0.10f, 0.20f, 0.10f), new Color(0.82f, 0.76f, 0.58f));
                BuildFourLegs(0.32f, 0.52f, 0.45f, 0.20f, new Color(0.28f, 0.24f, 0.22f));
                break;

            case FarmAnimalSpecies.Sheep:
                woolCoatTransform = BuildPart("WoolCoat", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(0.88f, 0.72f, 1.15f), new Color(0.96f, 0.95f, 0.91f)).transform;
                BuildPart("Head", PrimitiveType.Cube, new Vector3(0f, 0.82f, 0.72f), new Vector3(0.38f, 0.36f, 0.42f), new Color(0.22f, 0.20f, 0.20f));
                BuildFourLegs(0.26f, 0.36f, 0.38f, 0.14f, new Color(0.22f, 0.20f, 0.20f));
                break;

            case FarmAnimalSpecies.Pig:
                BuildPart("Body", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f), new Vector3(0.65f, 0.52f, 1.05f), new Color(0.95f, 0.68f, 0.70f));
                BuildPart("Head", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.65f), new Vector3(0.45f, 0.42f, 0.40f), new Color(0.95f, 0.68f, 0.70f));
                BuildPart("Snout", PrimitiveType.Cube, new Vector3(0f, 0.56f, 0.90f), new Vector3(0.24f, 0.18f, 0.14f), new Color(0.88f, 0.52f, 0.56f));
                BuildFourLegs(0.22f, 0.34f, 0.32f, 0.14f, new Color(0.92f, 0.64f, 0.66f));
                break;

            case FarmAnimalSpecies.Boar:
                BuildPart("Body", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0f), new Vector3(0.72f, 0.60f, 1.20f), new Color(0.26f, 0.20f, 0.16f));
                BuildPart("Head", PrimitiveType.Cube, new Vector3(0f, 0.70f, 0.74f), new Vector3(0.48f, 0.44f, 0.46f), new Color(0.24f, 0.18f, 0.14f));
                BuildPart("TuskL", PrimitiveType.Cube, new Vector3(-0.20f, 0.64f, 1.00f), new Vector3(0.06f, 0.18f, 0.16f), new Color(0.94f, 0.90f, 0.80f));
                BuildPart("TuskR", PrimitiveType.Cube, new Vector3(0.20f, 0.64f, 1.00f), new Vector3(0.06f, 0.18f, 0.16f), new Color(0.94f, 0.90f, 0.80f));
                BuildFourLegs(0.24f, 0.38f, 0.38f, 0.16f, new Color(0.20f, 0.15f, 0.12f));
                break;
        }
    }

    private void BuildFourLegs(float xOff, float zOff, float height, float width, Color tint)
    {
        float y = height * 0.5f;
        Vector3 scale = new Vector3(width, height, width);
        BuildPart("LegFL", PrimitiveType.Cube, new Vector3(-xOff, y, zOff), scale, tint);
        BuildPart("LegFR", PrimitiveType.Cube, new Vector3(xOff, y, zOff), scale, tint);
        BuildPart("LegBL", PrimitiveType.Cube, new Vector3(-xOff, y, -zOff), scale, tint);
        BuildPart("LegBR", PrimitiveType.Cube, new Vector3(xOff, y, -zOff), scale, tint);
    }

    private GameObject BuildPart(string partName, PrimitiveType shape, Vector3 localPos, Vector3 localScale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        part.transform.SetParent(visualRoot, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        Collider c = part.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = part.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
        return part;
    }
}
