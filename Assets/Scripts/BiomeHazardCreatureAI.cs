using System.Collections.Generic;
using UnityEngine;

public enum BiomeCreatureKind
{
    Scorpion,
    Penguin,
    PolarBear
}

/// <summary>
/// Exclusive Desert & Arctic creatures enforcing strict biome survival rules (Step 5.2):
/// - Desert Scorpion: Aggressive venomous stinger on Desert dunes.
/// - Arctic Penguin: Waddling coastal bird on Arctic snow/ice, drops Poultry + Feather.
/// - Arctic Polar Bear: Heavy apex predator guarding Arctic Island, drops Game Meat + Leather + Wool.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class BiomeHazardCreatureAI : MonoBehaviour
{
    public static readonly List<BiomeHazardCreatureAI> AllBiomeCreatures = new List<BiomeHazardCreatureAI>();

    [Header("Species & Stats")]
    public BiomeCreatureKind kind = BiomeCreatureKind.Scorpion;
    public float maxHealth = 60f;
    public float currentHealth = 60f;
    public float moveSpeed = 4.5f;
    public float attackDamage = 14f;
    public float aggroRange = 10f;
    public bool isDead = false;

    private Vector3 homePos;
    private Vector3 wanderTarget;
    private float wanderTimer = 0f;
    private float attackTimer = 0f;
    private bool provoked = false;

    private Transform visualRoot;
    private float cycle = 0f;
    private Transform cachedPlayer;
    private NightMutationController nightMutation;
    private ProceduralAnimationRig rig;

    public bool IsAggressive => !isDead && kind != BiomeCreatureKind.Penguin && (provoked || IsThreatCloseOrNight());

    private void OnEnable()
    {
        if (!AllBiomeCreatures.Contains(this)) AllBiomeCreatures.Add(this);
    }

    private void OnDisable()
    {
        AllBiomeCreatures.Remove(this);
    }

    private void Awake()
    {
        ConfigureKind();
        BuildVisual();
        rig = AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);
        currentHealth = maxHealth;
        homePos = transform.position;
        SnapToGroundImmediate();
        PickWanderTarget();

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = kind == BiomeCreatureKind.Penguin ? MeatSpecies.Poultry : MeatSpecies.Game;
    }

    private void ConfigureKind()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        switch (kind)
        {
            case BiomeCreatureKind.Scorpion:
                maxHealth = 55f;
                moveSpeed = 5.4f;
                attackDamage = 12f;
                aggroRange = 11f;
                col.radius = 0.50f;
                col.height = 0.85f;
                col.center = new Vector3(0f, 0.42f, 0f);
                break;
            case BiomeCreatureKind.Penguin:
                maxHealth = 32f;
                moveSpeed = 2.6f;
                attackDamage = 0f;
                aggroRange = 6f;
                col.radius = 0.35f;
                col.height = 0.90f;
                col.center = new Vector3(0f, 0.45f, 0f);
                break;
            case BiomeCreatureKind.PolarBear:
                maxHealth = 165f;
                moveSpeed = 5.6f;
                attackDamage = 28f;
                aggroRange = 13f;
                col.radius = 0.85f;
                col.height = 1.85f;
                col.center = new Vector3(0f, 0.92f, 0f);
                break;
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        // Enforce strict cross-biome rule: creatures never thrive outside native biome
        IslandBiome currentBiome = BiomeAtmosphereAndSurvival.DetermineBiome(transform.position);
        if (BiomeAtmosphereAndSurvival.IsCrossBiomeForbidden(kind, currentBiome))
        {
            Vector3 backHome = homePos - transform.position;
            backHome.y = 0f;
            if (backHome.sqrMagnitude > 0.1f) MoveFlat(backHome.normalized, moveSpeed);
            return;
        }

        if (cachedPlayer == null && PlayerStats.LocalPlayer != null)
        {
            cachedPlayer = PlayerStats.LocalPlayer.transform;
        }

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;

        bool nightMutated = nightMutation != null && nightMutation.isNightMutated;

        // Retreat from lit Campfire sanctuary unless night-mutated at point-blank range
        Campfire litFire = Campfire.FindNearestLitCampfire(transform.position, 28f);
        if (litFire != null && Vector3.Distance(transform.position, litFire.transform.position) <= litFire.lightRadius)
        {
            Vector3 away = (transform.position - litFire.transform.position);
            away.y = 0f;
            if (away.sqrMagnitude > 0.01f) MoveFlat(away.normalized, moveSpeed * 0.9f);
            AnimateWalk(moveSpeed * 0.9f);
            return;
        }

        if (cachedPlayer != null)
        {
            PlayerStats ps = cachedPlayer.GetComponent<PlayerStats>();
            bool alive = ps == null || ps.lifeState == PlayerLifeState.Alive;
            float dist = Vector3.Distance(transform.position, cachedPlayer.position);

            if (kind == BiomeCreatureKind.Penguin && !nightMutated)
            {
                if (dist < aggroRange)
                {
                    Vector3 flee = (transform.position - cachedPlayer.position);
                    flee.y = 0f;
                    if (flee.sqrMagnitude > 0.01f) MoveFlat(flee.normalized, moveSpeed * 1.4f);
                    AnimateWalk(moveSpeed * 1.4f);
                    return;
                }
            }
            else if (alive && ((provoked && dist <= aggroRange + 10f) || dist <= (nightMutated ? aggroRange + 6f : aggroRange)))
            {
                Vector3 chase = (cachedPlayer.position - transform.position);
                chase.y = 0f;
                if (dist > 1.95f && chase.sqrMagnitude > 0.01f)
                {
                    float spd = nightMutated ? moveSpeed * 1.15f : moveSpeed;
                    MoveFlat(chase.normalized, spd);
                    AnimateWalk(spd);
                }
                else
                {
                    AnimateWalk(0f);
                    if (attackTimer <= 0f)
                    {
                        attackTimer = 1.45f;
                        rig?.TriggerAttack();
                        if (ps != null)
                        {
                            ps.TakeDamage(attackDamage, chase.normalized, kind.ToString());
                            if (kind == BiomeCreatureKind.Scorpion)
                            {
                                ps.ApplyEnvironmentalDamage(6f, "Scorpion Venom");
                            }
                        }
                    }
                }
                return;
            }
        }

        wanderTimer -= Time.deltaTime;
        Vector3 toWander = wanderTarget - transform.position;
        toWander.y = 0f;
        if (toWander.magnitude < 1.3f || wanderTimer <= 0f)
        {
            PickWanderTarget();
        }
        else
        {
            MoveFlat(toWander.normalized, moveSpeed * 0.45f);
            AnimateWalk(moveSpeed * 0.45f);
        }
    }

    private bool IsThreatCloseOrNight()
    {
        if (cachedPlayer == null) return false;
        float r = (nightMutation != null && nightMutation.isNightMutated) ? aggroRange + 6f : aggroRange;
        return Vector3.Distance(transform.position, cachedPlayer.position) <= r;
    }

    private void MoveFlat(Vector3 dir, float speed)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        Vector3 next = transform.position + dir * (speed * Time.deltaTime);

        if (WorldDropHelper.TrySampleAnimalGround(next, transform, out float gy))
        {
            if (gy < 0.55f)
            {
                PickWanderTarget();
                return;
            }
            next.y = Mathf.Lerp(transform.position.y, gy, Time.deltaTime * 14f);
        }

        transform.position = next;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
    }

    private void PickWanderTarget()
    {
        Vector2 rnd = Random.insideUnitCircle * 16f;
        wanderTarget = homePos + new Vector3(rnd.x, 0f, rnd.y);
        wanderTimer = Random.Range(4f, 8f);
    }

    private void AnimateWalk(float speed)
    {
        if (visualRoot == null) return;
        if (speed > 0.2f)
        {
            cycle += Time.deltaTime * speed * 2.4f;
            float rollAmp = kind == BiomeCreatureKind.Penguin ? 12.0f : 4.5f;
            visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(cycle)) * 0.07f, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cycle) * rollAmp);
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
        provoked = kind != BiomeCreatureKind.Penguin;
        transform.position += new Vector3(knockDir.x, 0f, knockDir.z) * 0.25f;
        rig?.TriggerHurt();
        if (visualRoot != null) AshboundVfxAndAnim.PlayHitSpringRecoil(this, visualRoot, knockDir, 10f, 0.22f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.5f, -knockDir + Vector3.up * 0.4f,
            kind == BiomeCreatureKind.Scorpion ? new Color(0.55f, 0.20f, 0.10f) : Color.white, Color.red, 8, 2.8f, 0.06f);

        if (currentHealth <= 0f) Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        bool mutated = nightMutation != null && nightMutation.isNightMutated && !PlayerCombat.IsLocalPlayerHoldingPurifyingKnife();
        MeatSpecies sp = kind == BiomeCreatureKind.Penguin ? MeatSpecies.Poultry : MeatSpecies.Game;
        ItemData meat = mutated
            ? MeatDataHelper.GetMeatItem(sp, MeatState.Corrupted)
            : MeatDataHelper.GetMeatItem(sp, MeatState.Raw);

        int meatCount = kind == BiomeCreatureKind.PolarBear ? 3 : 1;
        if (meat != null) WorldDropHelper.SpawnDrop(meat, mutated ? 1 : meatCount, transform.position + Vector3.up * 0.3f, 0.45f);

        if (!mutated)
        {
            if (kind == BiomeCreatureKind.Penguin)
            {
                ItemData feather = AshboundAssetRegistry.GetItem("feather");
                if (feather != null) WorldDropHelper.SpawnDrop(feather, 2, transform.position + Vector3.up * 0.3f, 0.55f);
            }
            else
            {
                ItemData leather = AshboundAssetRegistry.GetItem("leather");
                int leatherQty = kind == BiomeCreatureKind.PolarBear ? 3 : 1;
                if (leather != null) WorldDropHelper.SpawnDrop(leather, leatherQty, transform.position + Vector3.up * 0.3f, 0.65f);

                if (kind == BiomeCreatureKind.PolarBear)
                {
                    ItemData wool = AshboundAssetRegistry.GetItem("wool");
                    if (wool != null) WorldDropHelper.SpawnDrop(wool, 2, transform.position + Vector3.up * 0.3f, 0.7f);
                    ItemData bone = AshboundAssetRegistry.GetItem("bone");
                    if (bone != null) WorldDropHelper.SpawnDrop(bone, 2, transform.position + Vector3.up * 0.3f, 0.6f);
                    ItemData fat = AshboundAssetRegistry.GetItem("animal_fat");
                    if (fat != null) WorldDropHelper.SpawnDrop(fat, 2, transform.position + Vector3.up * 0.3f, 0.75f);
                }
            }
        }

        UIManager.Instance?.ShowTemporaryPrompt($"❄️ Defeated {kind}! Drops scattered on the ground.", 2.0f);
        Destroy(gameObject, 0.08f);
    }

    private void SnapToGroundImmediate()
    {
        if (Physics.Raycast(transform.position + Vector3.up * 15f, Vector3.down, out RaycastHit hit, 35f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!WorldDropHelper.IsWaterCollider(hit.collider))
            {
                Vector3 p = transform.position;
                p.y = hit.point.y;
                transform.position = p;
            }
        }
    }

    private void BuildVisual()
    {
        string rigKey = kind switch
        {
            BiomeCreatureKind.Scorpion => "Creature_Scorpion_3D",
            BiomeCreatureKind.Penguin => "Creature_Penguin_3D",
            BiomeCreatureKind.PolarBear => "Creature_PolarBear_3D",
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

        switch (kind)
        {
            case BiomeCreatureKind.Scorpion:
                Color chitin = new Color(0.28f, 0.14f, 0.08f);
                Color stinger = new Color(0.75f, 0.22f, 0.12f);
                AddBox(root.transform, "Torso", new Vector3(0f, 0.24f, 0f), new Vector3(0.54f, 0.24f, 0.85f), chitin);
                AddBox(root.transform, "PincerL", new Vector3(-0.38f, 0.28f, 0.52f), new Vector3(0.22f, 0.18f, 0.45f), chitin);
                AddBox(root.transform, "PincerR", new Vector3(0.38f, 0.28f, 0.52f), new Vector3(0.22f, 0.18f, 0.45f), chitin);
                AddBox(root.transform, "TailBase", new Vector3(0f, 0.55f, -0.45f), new Vector3(0.16f, 0.55f, 0.18f), chitin);
                AddBox(root.transform, "Stinger", new Vector3(0f, 0.82f, -0.25f), new Vector3(0.14f, 0.14f, 0.30f), stinger);
                break;

            case BiomeCreatureKind.Penguin:
                AddBox(root.transform, "Body", new Vector3(0f, 0.44f, 0f), new Vector3(0.40f, 0.72f, 0.36f), new Color(0.12f, 0.14f, 0.18f));
                AddBox(root.transform, "Belly", new Vector3(0f, 0.40f, 0.12f), new Vector3(0.30f, 0.56f, 0.18f), new Color(0.95f, 0.96f, 0.98f));
                AddBox(root.transform, "Beak", new Vector3(0f, 0.68f, 0.24f), new Vector3(0.10f, 0.08f, 0.16f), new Color(0.95f, 0.58f, 0.12f));
                break;

            case BiomeCreatureKind.PolarBear:
                Color fur = new Color(0.94f, 0.96f, 0.99f);
                AddBox(root.transform, "Body", new Vector3(0f, 0.96f, 0f), new Vector3(1.12f, 0.98f, 1.80f), fur);
                AddBox(root.transform, "Head", new Vector3(0f, 1.22f, 1.08f), new Vector3(0.64f, 0.58f, 0.62f), fur);
                AddBox(root.transform, "Snout", new Vector3(0f, 1.15f, 1.42f), new Vector3(0.26f, 0.20f, 0.24f), new Color(0.12f, 0.12f, 0.14f));
                AddBox(root.transform, "LegFL", new Vector3(-0.38f, 0.28f, 0.62f), new Vector3(0.24f, 0.56f, 0.24f), fur);
                AddBox(root.transform, "LegFR", new Vector3(0.38f, 0.28f, 0.62f), new Vector3(0.24f, 0.56f, 0.24f), fur);
                AddBox(root.transform, "LegBL", new Vector3(-0.38f, 0.28f, -0.62f), new Vector3(0.24f, 0.56f, 0.24f), fur);
                AddBox(root.transform, "LegBR", new Vector3(0.38f, 0.28f, -0.62f), new Vector3(0.24f, 0.56f, 0.24f), fur);
                break;
        }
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
