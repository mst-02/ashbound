using System.Collections.Generic;
using UnityEngine;

public enum PredatorSpecies
{
    Wolf,
    Bear,
    DesertLion,
    Hyena
}

/// <summary>
/// Day/Night Wild Predators across Ashbound's 3 islands:
/// - Forest/Arctic Wolves & Bears, plus Desert Lions & Hyenas.
/// - Respects lit Campfire circles & handheld Torch deterrence (unless fast-lunging).
/// - Uses NightMutationController to mutate at night and drop clean or corrupted Game meat + Leather.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class WildPredatorAI : MonoBehaviour
{
    public static readonly List<WildPredatorAI> AllPredators = new List<WildPredatorAI>();

    [Header("Species & Stats")]
    public PredatorSpecies species = PredatorSpecies.Wolf;
    public float maxHealth = 70f;
    public float currentHealth = 70f;
    public float attackDamage = 14f;
    public float patrolSpeed = 2.8f;
    public float chaseSpeed = 5.8f;
    public float dayAggroRange = 9f;
    public float nightAggroRange = 22f;
    public float attackCooldown = 1.4f;
    public bool isDead = false;

    private Vector3 homePos;
    private Vector3 wanderTarget;
    private float wanderTimer = 0f;
    private float attackTimer = 0f;
    private float callCooldownTimer = 0f;
    private bool provoked = false;

    private Transform visualRoot;
    private float walkCycle = 0f;
    private Transform cachedPlayer;
    private NightMutationController nightMutation;
    private ProceduralAnimationRig rig;

    public bool IsAggressive => !isDead && (provoked || IsMutatedOrCloseToPlayer());

    private void OnEnable()
    {
        if (!AllPredators.Contains(this)) AllPredators.Add(this);
    }

    private void OnDisable()
    {
        AllPredators.Remove(this);
    }

    private void Awake()
    {
        ConfigureSpecies();
        BuildVisual();
        float predScale = species switch
        {
            PredatorSpecies.Wolf => 0.88f,
            PredatorSpecies.Bear => 1.38f,
            PredatorSpecies.DesertLion => 1.18f,
            _ => 0.94f
        };
        transform.localScale = Vector3.one * predScale;
        rig = AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);
        currentHealth = maxHealth;
        homePos = transform.position;
        SnapToGroundImmediate();
        PickWanderTarget();

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = MeatSpecies.Game;
    }

    private void ConfigureSpecies()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        switch (species)
        {
            case PredatorSpecies.Wolf:
                maxHealth = 65f;
                attackDamage = 14f;
                patrolSpeed = 2.4f;
                chaseSpeed = 6.8f;
                dayAggroRange = 8f;
                col.radius = 0.5f;
                col.height = 1.15f;
                col.center = new Vector3(0f, 0.58f, 0f);
                break;
            case PredatorSpecies.Bear:
                maxHealth = 170f;
                attackDamage = 32f;
                patrolSpeed = 1.6f;
                chaseSpeed = 4.6f;
                attackCooldown = 2.0f;
                dayAggroRange = 9.5f;
                col.radius = 0.78f;
                col.height = 1.7f;
                col.center = new Vector3(0f, 0.85f, 0f);
                break;
            case PredatorSpecies.DesertLion:
                maxHealth = 105f;
                attackDamage = 20f;
                patrolSpeed = 3.1f;
                chaseSpeed = 6.6f;
                dayAggroRange = 13f;
                col.radius = 0.65f;
                col.height = 1.35f;
                col.center = new Vector3(0f, 0.68f, 0f);
                break;
            case PredatorSpecies.Hyena:
                maxHealth = 55f;
                attackDamage = 12f;
                patrolSpeed = 3.2f;
                chaseSpeed = 6.8f;
                dayAggroRange = 11.5f;
                col.radius = 0.48f;
                col.height = 1.1f;
                col.center = new Vector3(0f, 0.55f, 0f);
                break;
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        if (cachedPlayer == null && PlayerStats.LocalPlayer != null)
        {
            cachedPlayer = PlayerStats.LocalPlayer.transform;
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (callCooldownTimer > 0f) callCooldownTimer -= Time.deltaTime;

        bool nightMutated = nightMutation != null && nightMutation.isNightMutated;

        // Retreat from lit Campfire sanctuary circles
        Campfire nearestFire = Campfire.FindNearestLitCampfire(transform.position, 32f);
        if (nearestFire != null && Vector3.Distance(transform.position, nearestFire.transform.position) <= nearestFire.lightRadius + 0.8f)
        {
            Vector3 fleeDir = (transform.position - nearestFire.transform.position);
            fleeDir.y = 0f;
            if (fleeDir.sqrMagnitude < 0.01f) fleeDir = transform.forward;
            MoveStep(fleeDir.normalized, chaseSpeed * 0.9f);
            AnimateStride(chaseSpeed * 0.9f);
            return;
        }

        if (cachedPlayer != null)
        {
            PlayerStats ps = cachedPlayer.GetComponent<PlayerStats>();
            bool playerAlive = ps == null || ps.lifeState == PlayerLifeState.Alive;
            float distToPlayer = Vector3.Distance(transform.position, cachedPlayer.position);
            float detectRadius = nightMutated ? nightAggroRange : dayAggroRange;
            bool withinChase = distToPlayer <= detectRadius || (provoked && distToPlayer <= detectRadius + 10f);

            if (playerAlive && withinChase)
            {
                // Wolf Pack Rally: alert nearby packmates within 24m to converge and hunt together
                if (species == PredatorSpecies.Wolf)
                {
                    for (int i = 0; i < AllPredators.Count; i++)
                    {
                        var mate = AllPredators[i];
                        if (mate != null && mate != this && !mate.isDead && mate.species == PredatorSpecies.Wolf && !mate.provoked)
                        {
                            if (Vector3.Distance(transform.position, mate.transform.position) <= 24f)
                                mate.provoked = true;
                        }
                    }
                }

                // Handheld torch deters slower predators (Bears), while fast predators (>= 5.5) lunge through
                bool playerHoldingLitTorch = PlayerCombat.IsLocalPlayerHoldingLitTorch;
                if (playerHoldingLitTorch && chaseSpeed < 5.5f && distToPlayer < 6.5f)
                {
                    Vector3 away = (transform.position - cachedPlayer.position);
                    away.y = 0f;
                    MoveStep(away.normalized, patrolSpeed);
                    AnimateStride(patrolSpeed);
                    return;
                }

                Vector3 chaseDir = (cachedPlayer.position - transform.position);
                chaseDir.y = 0f;
                TryPlayPredatorCall();
                if (distToPlayer > 1.85f && chaseDir.sqrMagnitude > 0.01f)
                {
                    float spd = nightMutated ? chaseSpeed * 1.15f : chaseSpeed;
                    MoveStep(chaseDir.normalized, spd);
                    AnimateStride(spd);
                }
                else
                {
                    AnimateStride(0f);
                    if (attackTimer <= 0f)
                    {
                        attackTimer = attackCooldown;
                        rig?.TriggerAttack();
                        float dmg = nightMutated ? attackDamage * 1.25f : attackDamage;
                        if (ps != null) ps.TakeDamage(dmg, chaseDir.normalized, species.ToString());
                    }
                }
                return;
            }
        }

        // Predators only hunt nearby wild prey when the player is within visual range (<= 42m),
        // keeping faraway wildlife peaceful until the player enters the area
        bool playerInSightRange = cachedPlayer != null && Vector3.Distance(transform.position, cachedPlayer.position) <= 42f;
        FarmAnimalAI nearestPrey = null;
        float bestPreyDist = 11f;
        if (playerInSightRange)
        {
            for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
            {
                var prey = FarmAnimalAI.AllLivestock[i];
                if (prey == null || prey.isDead) continue;
                if (prey.species == FarmAnimalSpecies.Deer || prey.species == FarmAnimalSpecies.Sheep || prey.species == FarmAnimalSpecies.Pig)
                {
                    float d = Vector3.Distance(transform.position, prey.transform.position);
                    if (d < bestPreyDist) { bestPreyDist = d; nearestPrey = prey; }
                }
            }
        }
        if (nearestPrey != null)
        {
            Vector3 huntDir = nearestPrey.transform.position - transform.position;
            huntDir.y = 0f;
            if (bestPreyDist > 1.65f && huntDir.sqrMagnitude > 0.01f)
            {
                MoveStep(huntDir.normalized, chaseSpeed * 0.78f);
                AnimateStride(chaseSpeed * 0.78f);
                return;
            }
            else if (attackTimer <= 0f)
            {
                attackTimer = attackCooldown * 1.2f;
                rig?.TriggerAttack();
                TryPlayPredatorCall();
                nearestPrey.TakeHit(transform.position, 1);
                return;
            }
        }

        // Patrol home territory
        wanderTimer -= Time.deltaTime;
        Vector3 toWander = wanderTarget - transform.position;
        toWander.y = 0f;
        if (toWander.magnitude < 1.3f || wanderTimer <= 0f)
        {
            PickWanderTarget();
        }
        else
        {
            MoveStep(toWander.normalized, patrolSpeed);
            AnimateStride(patrolSpeed);
        }
    }

    private bool IsMutatedOrCloseToPlayer()
    {
        if (cachedPlayer == null) return false;
        float r = (nightMutation != null && nightMutation.isNightMutated) ? nightAggroRange : dayAggroRange;
        return Vector3.Distance(transform.position, cachedPlayer.position) <= r;
    }

    private void TryPlayPredatorCall()
    {
        if (callCooldownTimer > 0f) return;
        callCooldownTimer = Random.Range(4.8f, 8.8f);
        WildlifeCallKind kind = species switch
        {
            PredatorSpecies.Bear => WildlifeCallKind.BearRoar,
            PredatorSpecies.DesertLion => WildlifeCallKind.LionRoar,
            _ => WildlifeCallKind.WolfHowl
        };
        AshboundAudioManager.PlayWildlifeCallAt(kind, transform.position);
    }

    private void MoveStep(Vector3 flatDir, float speed)
    {
        if (flatDir.sqrMagnitude < 0.001f) return;
        Vector3 next = transform.position + flatDir * (speed * Time.deltaTime);
        float colR = species == PredatorSpecies.Bear ? 0.78f : 0.50f;
        next = WorldDropHelper.ResolveAnimalObstacleSlide(transform.position, next, colR, transform.root);

        if (WorldDropHelper.TrySampleAnimalGround(next, transform, out float gy))
        {
            if (gy < 0.55f)
            {
                PickWanderTarget();
                return;
            }
            next.y = Mathf.Lerp(transform.position.y, gy, Time.deltaTime * 16f);
        }

        transform.position = next;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDir), Time.deltaTime * 8f);
    }

    private void PickWanderTarget()
    {
        Vector2 rnd = Random.insideUnitCircle * 18f;
        wanderTarget = homePos + new Vector3(rnd.x, 0f, rnd.y);
        wanderTimer = Random.Range(4f, 8f);
    }

    private void AnimateStride(float speed)
    {
        if (visualRoot == null) return;
        if (speed > 0.2f)
        {
            walkCycle += Time.deltaTime * speed * 2.2f;
            visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(walkCycle)) * 0.08f, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkCycle) * 3.5f);
        }
        else
        {
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, Vector3.zero, Time.deltaTime * 8f);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        }
    }

    public void TakeDamage(float dmg, Vector3 knockDir)
    {
        if (isDead) return;
        currentHealth -= Mathf.Max(1f, dmg);
        provoked = true;
        rig?.TriggerHurt();
        if (visualRoot != null) AshboundVfxAndAnim.PlayHitSpringRecoil(this, visualRoot, knockDir, 12f, 0.24f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.7f, -knockDir + Vector3.up * 0.4f,
            new Color(0.85f, 0.22f, 0.18f), new Color(0.45f, 0.35f, 0.25f), 8, 3.0f, 0.06f);
        transform.position += new Vector3(knockDir.x, 0f, knockDir.z) * 0.25f;

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        bool mutated = nightMutation != null && nightMutation.isNightMutated && !PlayerCombat.IsLocalPlayerHoldingPurifyingKnife();
        ItemData meat = mutated
            ? MeatDataHelper.GetMeatItem(MeatSpecies.Game, MeatState.Corrupted)
            : MeatDataHelper.GetMeatItem(MeatSpecies.Game, MeatState.Raw);

        int meatCount = species == PredatorSpecies.Bear ? 3 : 2;
        if (meat != null) WorldDropHelper.SpawnDrop(meat, mutated ? 1 : meatCount, transform.position + Vector3.up * 0.3f, 0.5f);

        if (!mutated)
        {
            ItemData leather = AshboundAssetRegistry.GetItem("leather");
            int leatherCount = species == PredatorSpecies.Bear ? 3 : 2;
            if (leather != null) WorldDropHelper.SpawnDrop(leather, leatherCount, transform.position + Vector3.up * 0.3f, 0.7f);

            ItemData bone = AshboundAssetRegistry.GetItem("bone");
            int boneCount = species == PredatorSpecies.Bear ? 2 : 1;
            if (bone != null) WorldDropHelper.SpawnDrop(bone, boneCount, transform.position + Vector3.up * 0.3f, 0.65f);

            ItemData fat = AshboundAssetRegistry.GetItem("animal_fat");
            int fatCount = species == PredatorSpecies.Bear ? 2 : 1;
            if (fat != null) WorldDropHelper.SpawnDrop(fat, fatCount, transform.position + Vector3.up * 0.3f, 0.75f);
        }

        UIManager.Instance?.ShowTemporaryPrompt($"🐺 Defeated {species}! Drops scattered on the ground.", 2.2f);
        Destroy(gameObject, 0.1f);
    }

    private void SnapToGroundImmediate()
    {
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy))
        {
            Vector3 p = transform.position;
            p.y = gy;
            transform.position = p;
        }
    }

    private void BuildVisual()
    {
        string rigKey = species switch
        {
            PredatorSpecies.Wolf => "Creature_Wolf_3D",
            PredatorSpecies.Bear => "Creature_Bear_3D",
            PredatorSpecies.DesertLion => "Creature_DesertLion_3D",
            PredatorSpecies.Hyena => "Creature_Hyena_3D",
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
                return;
            }
            if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
        }

        GameObject root = new GameObject("VisualModel");
        root.transform.SetParent(transform, false);
        visualRoot = root.transform;

        switch (species)
        {
            case PredatorSpecies.Wolf:
                AddBox(root.transform, "Body", new Vector3(0f, 0.58f, 0f), new Vector3(0.46f, 0.44f, 1.15f), new Color(0.46f, 0.48f, 0.52f));
                AddBox(root.transform, "Head", new Vector3(0f, 0.74f, 0.72f), new Vector3(0.34f, 0.32f, 0.42f), new Color(0.40f, 0.42f, 0.46f));
                AddFourLegs(root.transform, 0.16f, 0.42f, 0.40f, 0.11f, new Color(0.32f, 0.34f, 0.38f));
                break;
            case PredatorSpecies.Bear:
                AddBox(root.transform, "Body", new Vector3(0f, 0.92f, 0f), new Vector3(1.05f, 0.92f, 1.68f), new Color(0.32f, 0.20f, 0.12f));
                AddBox(root.transform, "Head", new Vector3(0f, 1.15f, 1.02f), new Vector3(0.62f, 0.56f, 0.58f), new Color(0.28f, 0.17f, 0.10f));
                AddFourLegs(root.transform, 0.36f, 0.58f, 0.54f, 0.22f, new Color(0.22f, 0.14f, 0.08f));
                break;
            case PredatorSpecies.DesertLion:
                AddBox(root.transform, "Body", new Vector3(0f, 0.70f, 0f), new Vector3(0.62f, 0.56f, 1.42f), new Color(0.84f, 0.66f, 0.32f));
                AddBox(root.transform, "Mane", new Vector3(0f, 0.85f, 0.68f), new Vector3(0.68f, 0.66f, 0.44f), new Color(0.48f, 0.28f, 0.12f));
                AddBox(root.transform, "Head", new Vector3(0f, 0.85f, 0.92f), new Vector3(0.44f, 0.40f, 0.42f), new Color(0.82f, 0.64f, 0.30f));
                AddFourLegs(root.transform, 0.22f, 0.52f, 0.48f, 0.15f, new Color(0.76f, 0.58f, 0.26f));
                break;
            case PredatorSpecies.Hyena:
                AddBox(root.transform, "Body", new Vector3(0f, 0.56f, 0f), new Vector3(0.44f, 0.42f, 1.08f), new Color(0.66f, 0.54f, 0.36f));
                AddBox(root.transform, "Head", new Vector3(0f, 0.70f, 0.66f), new Vector3(0.34f, 0.32f, 0.38f), new Color(0.44f, 0.34f, 0.24f));
                AddFourLegs(root.transform, 0.15f, 0.40f, 0.38f, 0.11f, new Color(0.48f, 0.38f, 0.26f));
                break;
        }
    }

    private void AddFourLegs(Transform parent, float xOff, float zOff, float height, float w, Color col)
    {
        float y = height * 0.5f;
        Vector3 s = new Vector3(w, height, w);
        AddBox(parent, "LegFL", new Vector3(-xOff, y, zOff), s, col);
        AddBox(parent, "LegFR", new Vector3(xOff, y, zOff), s, col);
        AddBox(parent, "LegBL", new Vector3(-xOff, y, -zOff), s, col);
        AddBox(parent, "LegBR", new Vector3(xOff, y, -zOff), s, col);
    }

    private static void AddBox(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        Collider c = part.GetComponent<Collider>();
        if (c != null) Destroy(c);
        Renderer r = part.GetComponent<Renderer>();
        if (r != null) r.material.color = color;
    }
}
