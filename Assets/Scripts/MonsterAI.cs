using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum CreatureType
{
    TransformableWildlife, // Normal animals that mutate at sunset and revert at sunrise
    PermanentCaveMonster,  // Spiders / Deep cave horrors that never revert and ignore sunrise
    NightExclusiveBeast    // Exclusive monsters that spawn at night
}

public enum CreatureBehaviorState
{
    Peaceful,
    Wandering,
    Mutating,
    AggressiveChase,
    FleeingCampfire,
    Dead
}

[RequireComponent(typeof(NavMeshAgent))]
public class MonsterAI : MonoBehaviour
{
    public static readonly List<MonsterAI> AllMonsters = new List<MonsterAI>();
    [Header("Creature Category")]
    public CreatureType creatureType = CreatureType.TransformableWildlife;
    [SerializeField] private CreatureBehaviorState currentState = CreatureBehaviorState.Peaceful;
    public bool isMutated = false;

    [Header("Health & Combat")]
    public float maxHealth = 50f;
    public float currentHealth;
    public float damage = 12f;
    public float attackRange = 2f;
    public float attackCooldown = 2f;
    public float knockbackForce = 4f;

    [Header("Movement & Sensing")]
    public float peacefulSpeed = 3f;
    public float mutatedChaseSpeed = 6f;
    public float dayDetectionRange = 8f;
    public float nightDetectionRange = 22f;
    public float wanderRadius = 15f;

    [Header("Loot Drops Upon Defeat")]
    public MeatSpecies meatSpecies = MeatSpecies.Game;
    public List<LevelUpgradeCost> normalLootDrops = new List<LevelUpgradeCost>();
    public List<LevelUpgradeCost> mutatedLootDrops = new List<LevelUpgradeCost>();

    [Header("Visual Mutation Indicators (Optional)")]
    public Renderer creatureRenderer;
    public Color normalColor = Color.white;
    public Color mutatedColor = new Color(0.8f, 0.2f, 0.3f); // Crimson tainted look
    public GameObject mutationParticles;

    private NavMeshAgent agent;
    private PlayerStats playerStats;
    private Transform playerTransform;
    private Campfire cachedCampfire;
    private float lastAttackTime;
    private float wanderTimer;
    private Vector3 initialSpawnPoint;
    private ProceduralAnimationRig animRig;

    public CreatureBehaviorState CurrentState => currentState;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5.5f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            else
                agent.enabled = false;
        }
        currentHealth = maxHealth;
        initialSpawnPoint = transform.position;
        animRig = AshboundRigUtils.AttachRig(gameObject, animateTransformBody: true);
    }

    void OnEnable()
    {
        DayNightCycle.OnPhaseChanged += HandlePhaseChanged;
        if (!AllMonsters.Contains(this)) AllMonsters.Add(this);
    }

    void OnDisable()
    {
        DayNightCycle.OnPhaseChanged -= HandlePhaseChanged;
        AllMonsters.Remove(this);
    }

    void Start()
    {
        cachedCampfire = Campfire.Instance != null ? Campfire.Instance : FindAnyObjectByType<Campfire>();

        if (PlayerStats.LocalPlayer != null)
        {
            playerTransform = PlayerStats.LocalPlayer.transform;
            playerStats = PlayerStats.LocalPlayer;
        }
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                playerTransform = p.transform;
                playerStats = p.GetComponent<PlayerStats>();
            }
        }

        // Initialize state based on current time phase
        if (DayNightCycle.Instance != null)
        {
            HandlePhaseChanged(DayNightCycle.Instance.CurrentPhase);
        }
        else
        {
            UpdateMutationVisuals(false);
        }
    }

    void Update()
    {
        if (currentState == CreatureBehaviorState.Dead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        CheckCampfireRepel();

        if (currentState != CreatureBehaviorState.FleeingCampfire)
        {
            EvaluatePlayerEngagement();
        }
    }

    void CheckCampfireRepel()
    {
        if (cachedCampfire == null)
        {
            cachedCampfire = Campfire.Instance != null ? Campfire.Instance : FindAnyObjectByType<Campfire>();
            if (cachedCampfire == null) return;
        }

        if (cachedCampfire.isBurning)
        {
            Vector3 firePos = cachedCampfire.transform.position;
            float distToFire = Vector3.Distance(transform.position, firePos);
            float safeThreshold = cachedCampfire.lightRadius + 2.5f;

            if (distToFire <= safeThreshold)
            {
                currentState = CreatureBehaviorState.FleeingCampfire;

                Vector3 awayDir = transform.position - firePos;
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude < 0.05f) awayDir = transform.forward;
                awayDir.Normalize();

                Vector3 fleeTarget = firePos + awayDir * (safeThreshold + 6f);

                // Smoothly rotate to face away from fire
                if (awayDir != Vector3.zero)
                {
                    Quaternion targetRot = Quaternion.LookRotation(awayDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 12f * Time.deltaTime);
                }

                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = false;
                    agent.speed = mutatedChaseSpeed * 1.3f; // Sprint away from holy flame
                    if (Vector3.Distance(agent.destination, fleeTarget) > 1.5f)
                    {
                        agent.SetDestination(fleeTarget);
                    }
                }
                else
                {
                    // Fallback smooth displacement if not on NavMesh
                    transform.position += awayDir * (mutatedChaseSpeed * 1.3f) * Time.deltaTime;
                }
                return;
            }
        }

        if (currentState == CreatureBehaviorState.FleeingCampfire)
        {
            // Fully retreated beyond campfire light perimeter
            currentState = isMutated ? CreatureBehaviorState.AggressiveChase : CreatureBehaviorState.Wandering;
            if (agent != null && agent.isOnNavMesh) agent.ResetPath();
        }
    }

    void EvaluatePlayerEngagement()
    {
        if (playerTransform == null || playerStats == null) return;

        float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);
        float currentDetection = isMutated ? nightDetectionRange : dayDetectionRange;

        // If player is dead, stop chasing
        if (playerStats.IsDead)
        {
            Wander();
            return;
        }

        if (distToPlayer <= currentDetection && (isMutated || creatureType == CreatureType.PermanentCaveMonster))
        {
            // Torch Deterrence Rule: slow/regular creatures hesitate at 2.6m of a lit Torch,
            // while fast predators (mutatedChaseSpeed >= 5.5) can lunge right through and attack!
            bool isFastPredator = mutatedChaseSpeed >= 5.5f || creatureType == CreatureType.PermanentCaveMonster;
            if (isMutated && !isFastPredator && PlayerCombat.IsLocalPlayerHoldingLitTorch && distToPlayer < 2.6f)
            {
                currentState = CreatureBehaviorState.AggressiveChase;
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }
                return;
            }

            currentState = CreatureBehaviorState.AggressiveChase;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.speed = mutatedChaseSpeed;
                agent.SetDestination(playerTransform.position);
            }

            if (distToPlayer <= attackRange)
            {
                AttackPlayer();
            }
        }
        else
        {
            Wander();
        }
    }

    private bool isWanderIdling = false;
    private float wanderIdleTimer = 0f;
    private float wanderIdleDuration = 3.5f;

    void Wander()
    {
        currentState = CreatureBehaviorState.Wandering;
        if (agent == null || !agent.isOnNavMesh) return;

        agent.speed = peacefulSpeed;

        if (isWanderIdling)
        {
            agent.isStopped = true;
            wanderIdleTimer += Time.deltaTime;

            if (wanderIdleTimer >= wanderIdleDuration)
            {
                isWanderIdling = false;
                agent.isStopped = false;
                wanderTimer = 0f;
                PickNewWanderDestination();
            }
            return;
        }

        agent.isStopped = false;
        wanderTimer += Time.deltaTime;

        // If reached destination or walked for a while, pause and idle naturally
        if (!agent.pathPending && (agent.remainingDistance <= 0.6f || wanderTimer >= 7.5f))
        {
            isWanderIdling = true;
            wanderIdleTimer = 0f;
            wanderIdleDuration = Random.Range(3.5f, 7f); // Grazing / looking around pause
            agent.isStopped = true;
        }
    }

    private void PickNewWanderDestination()
    {
        Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
        randomDirection += initialSpawnPoint;
        randomDirection.y = transform.position.y;

        if (NavMesh.SamplePosition(randomDirection, out NavMeshHit hit, wanderRadius, NavMesh.AllAreas))
        {
            agent.SetDestination(hit.position);
        }
    }

    void AttackPlayer()
    {
        if (Time.time >= lastAttackTime + attackCooldown)
        {
            if (playerStats != null)
            {
                Vector3 knockbackOnPlayer = (playerTransform.position - transform.position).normalized;
                playerStats.TakeDamage(damage, knockbackOnPlayer, $"Slain by {gameObject.name}");
                lastAttackTime = Time.time;
                animRig?.TriggerAttack();
                AshboundAudioManager.PlayMonsterRoarAt(transform.position);
                Debug.Log($"[{gameObject.name}] Attacked player for {damage} damage!");
            }
        }
    }

    private Coroutine knockbackCoroutine;
    private Coroutine flashCoroutine;
    private Renderer[] cachedRenderers;

    public void TakeDamage(float amount, Vector3 knockbackDirection)
    {
        if (currentState == CreatureBehaviorState.Dead) return;

        currentHealth -= amount;
        Debug.Log($"[{gameObject.name}] Took {amount} damage. Current HP: {currentHealth}/{maxHealth}");

        // Smooth recoil without teleportation
        if (knockbackCoroutine != null) StopCoroutine(knockbackCoroutine);
        knockbackCoroutine = StartCoroutine(SmoothRecoilRoutine(knockbackDirection.normalized, 4.5f, 0.22f));

        // Visual hit flash
        if (flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(HitFlashRoutine());

        if (currentHealth <= 0f)
        {
            Die();
        }
        else if (!isMutated && creatureType == CreatureType.TransformableWildlife)
        {
            if (agent != null && agent.isOnNavMesh && playerTransform != null)
            {
                agent.speed = mutatedChaseSpeed;
                agent.SetDestination(playerTransform.position);
            }
        }
    }

    private System.Collections.IEnumerator SmoothRecoilRoutine(Vector3 dir, float force, float duration)
    {
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            float t = timer / duration;
            float currentSpeed = Mathf.Lerp(force, 0f, t);

            if (agent != null && agent.isOnNavMesh)
            {
                agent.Move(dir * currentSpeed * Time.deltaTime);
            }
            else
            {
                transform.position += dir * currentSpeed * Time.deltaTime;
            }
            yield return null;
        }
        knockbackCoroutine = null;
    }

    private System.Collections.IEnumerator HitFlashRoutine()
    {
        if (cachedRenderers == null || cachedRenderers.Length == 0)
        {
            cachedRenderers = GetComponentsInChildren<Renderer>();
        }

        if (cachedRenderers != null && cachedRenderers.Length > 0)
        {
            foreach (var r in cachedRenderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                {
                    r.material.color = new Color(1f, 0.25f, 0.25f);
                }
            }

            yield return new WaitForSeconds(0.12f);

            foreach (var r in cachedRenderers)
            {
                if (r != null && r.material != null && r.material.HasProperty("_Color"))
                {
                    r.material.color = Color.white;
                }
            }
        }
        flashCoroutine = null;
    }

    void Die()
    {
        currentState = CreatureBehaviorState.Dead;
        animRig?.TriggerDeath();
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        DropLoot();
        Debug.Log($"[{gameObject.name}] Slain! Yielded loot.");
        Destroy(gameObject, 1.5f);
    }

    void DropLoot()
    {
        bool dropCorrupted = isMutated && !PlayerCombat.IsLocalPlayerHoldingPurifyingKnife();
        List<LevelUpgradeCost> lootToGive = dropCorrupted ? mutatedLootDrops : normalLootDrops;
        Vector3 dropOrigin = transform.position + Vector3.up * 0.35f;

        if (lootToGive != null && lootToGive.Count > 0)
        {
            for (int i = 0; i < lootToGive.Count; i++)
            {
                var drop = lootToGive[i];
                if (drop.item != null && drop.amount > 0)
                {
                    ItemData resolved = drop.item;
                    if (dropCorrupted && MeatDataHelper.ResolveMeatInfo(drop.item, out MeatSpecies sp, out _))
                    {
                        resolved = MeatDataHelper.GetMeatItem(sp, MeatState.Corrupted) ?? drop.item;
                    }
                    WorldDropHelper.SpawnDrop(resolved, drop.amount, dropOrigin, 0.7f);
                }
            }
        }
        else
        {
            MeatSpecies sp = meatSpecies == MeatSpecies.None ? MeatSpecies.Game : meatSpecies;
            ItemData meatDrop = MeatDataHelper.GetMeatItem(sp, dropCorrupted ? MeatState.Corrupted : MeatState.Raw);
            if (meatDrop != null)
            {
                WorldDropHelper.SpawnDrop(meatDrop, 1, dropOrigin, 0.6f);
            }
        }
    }

    // --- Day/Night Cycle Response & Transformation Logic ---
    void HandlePhaseChanged(TimePhase phase)
    {
        switch (phase)
        {
            case TimePhase.ClearDay:
                if (creatureType == CreatureType.TransformableWildlife)
                {
                    // Reverts to natural state during day
                    SetMutationState(false);
                }
                break;

            case TimePhase.Sunset:
                if (creatureType == CreatureType.TransformableWildlife)
                {
                    // Begins mutation transition
                    SetMutationState(true);
                }
                break;

            case TimePhase.DarkNight:
                // Full mutation active
                SetMutationState(true);
                break;

            case TimePhase.Sunrise:
                if (creatureType == CreatureType.TransformableWildlife)
                {
                    // GDD Rule: Animals return gradually to normal at dawn
                    SetMutationState(false);
                }
                // Cave monsters remain unchanged!
                break;
        }
    }

    public void SetMutationState(bool mutated)
    {
        isMutated = mutated;
        UpdateMutationVisuals(mutated);

        if (mutated)
        {
            agent.speed = mutatedChaseSpeed;
            damage = 18f; // Higher damage when mutated
        }
        else
        {
            agent.speed = peacefulSpeed;
            damage = 8f;
            if (currentState == CreatureBehaviorState.AggressiveChase)
            {
                currentState = CreatureBehaviorState.Wandering;
            }
        }

        Debug.Log($"[{gameObject.name}] Mutation State updated: IsMutated={isMutated}");
    }

    void UpdateMutationVisuals(bool mutated)
    {
        if (creatureRenderer != null)
        {
            creatureRenderer.material.color = mutated ? mutatedColor : normalColor;
        }

        if (mutationParticles != null)
        {
            mutationParticles.SetActive(mutated);
        }
    }

    // --- Developer Context Menu Debugging ---
    [ContextMenu("Debug: Force Mutate Beast")]
    public void DebugForceMutate()
    {
        SetMutationState(true);
    }

    [ContextMenu("Debug: Revert to Normal Animal")]
    public void DebugRevertNormal()
    {
        SetMutationState(false);
    }

    [ContextMenu("Debug: Kill Monster")]
    public void DebugKill()
    {
        TakeDamage(maxHealth + 10f, Vector3.zero);
    }
}
