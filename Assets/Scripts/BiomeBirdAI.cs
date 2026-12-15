using System.Collections.Generic;
using UnityEngine;

public enum BiomeBirdSpecies
{
    ForestSongbird,
    Seagull,
    DesertVulture,
    SnowOwl
}

/// <summary>
/// Atmospheric & huntable Biome Birds for Ashbound across all 3 islands:
/// - Forest Songbirds, Coastal Seagulls, Desert Vultures, and Arctic Snow Owls.
/// - Soar smoothly in circles above their biome, occasionally swoop/perch, and flee when startled.
/// - Killable via Bow & Arrows or Spear -> drops Feathers + Raw Poultry (or Corrupted Poultry at night).
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class BiomeBirdAI : MonoBehaviour
{
    public static readonly List<BiomeBirdAI> AllBirds = new List<BiomeBirdAI>();

    [Header("Bird Configuration")]
    public BiomeBirdSpecies species = BiomeBirdSpecies.ForestSongbird;
    public int maxHits = 2;
    public int currentHits = 0;
    public bool isDead = false;

    [Header("Flight Tuning")]
    public float orbitRadius = 16f;
    public float minAltitude = 7f;
    public float maxAltitude = 16f;
    public float flightSpeed = 6.5f;

    private Vector3 homeCenter;
    private float orbitAngle;
    private float orbitDirection = 1f;
    private float currentAltitudeOffset;
    private float wingTimer;
    private float fleeBoostTimer = 0f;

    private Transform wingL;
    private Transform wingR;
    private Transform cachedPlayer;
    private NightMutationController nightMutation;
    private float nightAttackCooldown = 0f;

    private void OnEnable()
    {
        if (!AllBirds.Contains(this)) AllBirds.Add(this);
    }

    private void OnDisable()
    {
        AllBirds.Remove(this);
    }

    private void Awake()
    {
        ConfigureSpecies();
        BuildVisual();
        AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);

        homeCenter = transform.position;
        orbitAngle = Random.Range(0f, Mathf.PI * 2f);
        orbitDirection = Random.value > 0.5f ? 1f : -1f;
        currentAltitudeOffset = Random.Range(minAltitude, maxAltitude);

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = MeatSpecies.Poultry;
    }

    private void ConfigureSpecies()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;

        switch (species)
        {
            case BiomeBirdSpecies.ForestSongbird:
                maxHits = 1;
                orbitRadius = 11f;
                minAltitude = 4.2f;
                maxAltitude = 8.5f;
                flightSpeed = 5.8f;
                col.radius = 0.60f;
                transform.localScale = Vector3.one * 1.45f;
                break;
            case BiomeBirdSpecies.Seagull:
                maxHits = 2;
                orbitRadius = 20f;
                minAltitude = 5.5f;
                maxAltitude = 10.5f;
                flightSpeed = 7.0f;
                col.radius = 0.72f;
                transform.localScale = Vector3.one * 1.40f;
                break;
            case BiomeBirdSpecies.DesertVulture:
                maxHits = 2;
                orbitRadius = 26f;
                minAltitude = 11f;
                maxAltitude = 20f;
                flightSpeed = 8.2f;
                col.radius = 0.85f;
                break;
            case BiomeBirdSpecies.SnowOwl:
                maxHits = 2;
                orbitRadius = 18f;
                minAltitude = 7f;
                maxAltitude = 15f;
                flightSpeed = 7.0f;
                col.radius = 0.85f;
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

        if (nightAttackCooldown > 0f) nightAttackCooldown -= Time.deltaTime;

        bool mutatedNight = nightMutation != null && nightMutation.isNightMutated && cachedPlayer != null;
        if (mutatedNight && Vector3.Distance(transform.position, cachedPlayer.position) < 24f)
        {
            Vector3 fromPlayer = transform.position - cachedPlayer.position;
            fromPlayer.y = 0f;
            Vector3 standoff = fromPlayer.sqrMagnitude > 0.05f ? fromPlayer.normalized : cachedPlayer.forward;
            // Hover at melee-reachable distance (~1.25m in front/eye height) instead of flying INSIDE player collider where SphereCast fails
            Vector3 swoopTarget = cachedPlayer.position + standoff * 1.25f + Vector3.up * 1.38f;
            float dist = Vector3.Distance(transform.position, cachedPlayer.position + Vector3.up * 1.35f);
            Vector3 dir = (swoopTarget - transform.position);
            if (dir.sqrMagnitude > 0.02f)
            {
                transform.position = Vector3.MoveTowards(transform.position, swoopTarget, flightSpeed * 1.40f * Time.deltaTime);
            }
            Vector3 lookToPlayer = (cachedPlayer.position + Vector3.up * 1.4f - transform.position);
            if (lookToPlayer.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookToPlayer.normalized), Time.deltaTime * 8f);
            }
            if (dist < 1.85f && nightAttackCooldown <= 0f)
            {
                nightAttackCooldown = 2.2f;
                PlayerStats ps = cachedPlayer.GetComponent<PlayerStats>();
                if (ps != null && ps.lifeState != PlayerLifeState.Dead)
                {
                    ps.TakeDamage(6f, lookToPlayer.normalized, $"Cursed {species}");
                }
            }
            AnimateWings();
            return;
        }

        if (fleeBoostTimer > 0f) fleeBoostTimer -= Time.deltaTime;
        else if (cachedPlayer != null && Vector3.Distance(transform.position, cachedPlayer.position) < 7.5f)
        {
            fleeBoostTimer = 3.5f;
        }

        float speed = flightSpeed * (fleeBoostTimer > 0f ? 1.55f : 1.0f);
        float angularSpeed = speed / Mathf.Max(4f, orbitRadius);
        orbitAngle += orbitDirection * angularSpeed * Time.deltaTime;

        float bob = Mathf.Sin(Time.time * 1.4f + homeCenter.x) * 1.4f;
        float desiredY = SampleGroundOrSeaHeight(transform.position) + currentAltitudeOffset + bob;

        Vector3 targetXZ = homeCenter + new Vector3(Mathf.Cos(orbitAngle) * orbitRadius, 0f, Mathf.Sin(orbitAngle) * orbitRadius);
        targetXZ.y = desiredY;

        Vector3 moveVec = targetXZ - transform.position;
        if (moveVec.sqrMagnitude > 0.01f)
        {
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetXZ, speed * Time.deltaTime);
            Vector3 flatForward = new Vector3(targetXZ.x - transform.position.x, (targetXZ.y - transform.position.y) * 0.35f, targetXZ.z - transform.position.z);
            if (flatForward.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatForward.normalized), Time.deltaTime * 6f);
            }
            transform.position = nextPos;
        }

        AnimateWings();
    }

    private void AnimateWings()
    {
        float flapFreq = species == BiomeBirdSpecies.DesertVulture ? 5.5f : 11.5f;
        if (fleeBoostTimer > 0f) flapFreq *= 1.45f;
        wingTimer += Time.deltaTime * flapFreq;
        float flap = Mathf.Sin(wingTimer) * 38f;

        if (wingL != null) wingL.localRotation = Quaternion.Euler(0f, 0f, flap);
        if (wingR != null) wingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
    }

    private float SampleGroundOrSeaHeight(Vector3 pos)
    {
        if (Physics.Raycast(new Vector3(pos.x, 45f, pos.z), Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            return Mathf.Max(0.5f, hit.point.y);
        }
        return 1f;
    }

    public void TakeHit(int damageHits = 1)
    {
        if (isDead) return;
        currentHits += Mathf.Max(1, damageHits);
        fleeBoostTimer = 4f;
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position, Vector3.up, Color.white, new Color(0.55f, 0.58f, 0.65f), 8, 3.2f, 0.06f);

        if (currentHits >= maxHits)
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
            ? MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Corrupted)
            : MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw);

        if (meat != null)
        {
            WorldDropHelper.SpawnDrop(meat, 1, transform.position, 0.35f);
        }

        ItemData feather = AshboundAssetRegistry.GetItem("feather");
        if (feather != null)
        {
            int qty = species == BiomeBirdSpecies.DesertVulture ? 3 : 2;
            WorldDropHelper.SpawnDrop(feather, qty, transform.position, 0.55f);
        }

        UIManager.Instance?.ShowTemporaryPrompt($"🪶 Shot {species}! Feathers & Poultry Meat dropped.", 2.0f);
        Destroy(gameObject, 0.08f);
    }

    private void BuildVisual()
    {
        string rigKey = species switch
        {
            BiomeBirdSpecies.Seagull => "Creature_Seagull_3D",
            BiomeBirdSpecies.DesertVulture => "Creature_Vulture_3D",
            BiomeBirdSpecies.SnowOwl => "Creature_SnowOwl_3D",
            _ => "Creature_Songbird_3D"
        };
        GameObject rigPref = AshboundAssetRegistry.GetPrefab(rigKey);
        if (rigPref != null)
        {
            GameObject inst = Instantiate(rigPref, transform);
            Transform vm = inst.transform.Find("VisualModel");
            if (vm != null)
            {
                vm.SetParent(transform, false);
                vm.name = "VisualModel";
                if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
                wingL = vm.Find("WingL");
                wingR = vm.Find("WingR");
                EnsureBirdEyes(vm);
                return;
            }
            if (Application.isPlaying) Destroy(inst); else DestroyImmediate(inst);
        }

        GameObject root = new GameObject("VisualModel");
        root.transform.SetParent(transform, false);

        Color bodyCol;
        Color wingCol;
        float scale = 1.0f;

        switch (species)
        {
            case BiomeBirdSpecies.Seagull:
                bodyCol = new Color(0.96f, 0.96f, 0.98f);
                wingCol = new Color(0.75f, 0.80f, 0.86f);
                scale = 1.1f;
                break;
            case BiomeBirdSpecies.DesertVulture:
                bodyCol = new Color(0.24f, 0.18f, 0.14f);
                wingCol = new Color(0.16f, 0.12f, 0.10f);
                scale = 1.55f;
                break;
            case BiomeBirdSpecies.SnowOwl:
                bodyCol = new Color(0.95f, 0.97f, 1.0f);
                wingCol = new Color(0.86f, 0.90f, 0.95f);
                scale = 1.25f;
                break;
            default:
                bodyCol = new Color(0.32f, 0.58f, 0.84f);
                wingCol = new Color(0.22f, 0.42f, 0.68f);
                scale = 0.8f;
                break;
        }

        root.transform.localScale = Vector3.one * scale;
        CreatePart(root.transform, "Body", new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.20f, 0.55f), bodyCol);
        CreatePart(root.transform, "Head", new Vector3(0f, 0.08f, 0.30f), new Vector3(0.18f, 0.18f, 0.20f), bodyCol);
        CreatePart(root.transform, "Beak", new Vector3(0f, 0.06f, 0.44f), new Vector3(0.06f, 0.06f, 0.14f), new Color(0.92f, 0.68f, 0.16f));
        CreatePart(root.transform, "EyeL", new Vector3(-0.075f, 0.11f, 0.36f), new Vector3(0.036f, 0.036f, 0.036f), new Color(0.05f, 0.05f, 0.06f));
        CreatePart(root.transform, "EyeR", new Vector3(0.075f, 0.11f, 0.36f), new Vector3(0.036f, 0.036f, 0.036f), new Color(0.05f, 0.05f, 0.06f));

        GameObject leftPivot = new GameObject("WingL");
        leftPivot.transform.SetParent(root.transform, false);
        leftPivot.transform.localPosition = new Vector3(-0.12f, 0.04f, 0f);
        CreatePart(leftPivot.transform, "WingMeshL", new Vector3(-0.34f, 0f, -0.02f), new Vector3(0.68f, 0.04f, 0.28f), wingCol);
        wingL = leftPivot.transform;

        GameObject rightPivot = new GameObject("WingR");
        rightPivot.transform.SetParent(root.transform, false);
        rightPivot.transform.localPosition = new Vector3(0.12f, 0.04f, 0f);
        CreatePart(rightPivot.transform, "WingMeshR", new Vector3(0.34f, 0f, -0.02f), new Vector3(0.68f, 0.04f, 0.28f), wingCol);
        wingR = rightPivot.transform;
    }

    private static void EnsureBirdEyes(Transform vm)
    {
        if (vm == null) return;
        Transform head = vm.Find("Head") ?? vm;
        if (head.Find("EyeL") != null || vm.Find("EyeL") != null) return;
        Color eyeCol = new Color(0.05f, 0.05f, 0.06f);
        CreatePart(head, "EyeL", new Vector3(-0.07f, 0.03f, 0.06f), new Vector3(0.035f, 0.035f, 0.035f), eyeCol);
        CreatePart(head, "EyeR", new Vector3(0.07f, 0.03f, 0.06f), new Vector3(0.035f, 0.035f, 0.035f), eyeCol);
    }

    private static void CreatePart(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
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
