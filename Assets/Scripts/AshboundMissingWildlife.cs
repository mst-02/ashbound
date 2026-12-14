using System.Collections.Generic;
using UnityEngine;

public enum MissingWildlifeKind
{
    ShoreCrab,
    MountainGoat,
    MagmaLizard
}

/// <summary>
/// Logical missing biome wildlife across Ashbound's 4 islands:
/// - ShoreCrab: Island 1 beaches & river shallows — scuttles sideways, drops Raw Shore Crab + Animal Bone.
/// - MountainGoat: Rocky ridges & highland boulders — sure-footed climber, drops Raw Game + Wool + Bone.
/// - MagmaLizard: Volcanic Obsidian Atoll — armored fire crawler, drops Animal Fat + Sulfur + Leather.
/// Respects AshboundPerformanceOptimizer bubble culling and solid rock/wall obstacle sliding.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class MissingBiomeCreatureAI : MonoBehaviour
{
    public static readonly List<MissingBiomeCreatureAI> AllMissingWildlife = new List<MissingBiomeCreatureAI>();

    public MissingWildlifeKind kind = MissingWildlifeKind.ShoreCrab;
    public float maxHealth = 35f;
    public float currentHealth = 35f;
    public float attackDamage = 8f;
    public float moveSpeed = 2.0f;
    public bool isDead = false;

    private Vector3 homePos;
    private Vector3 targetPos;
    private float stateTimer = 0f;
    private float attackCooldown = 0f;
    private float gaitPhase = 0f;
    private bool provoked = false;

    private Transform visualRoot;
    private Transform cachedPlayer;

    private void OnEnable()
    {
        if (!AllMissingWildlife.Contains(this)) AllMissingWildlife.Add(this);
    }

    private void OnDisable()
    {
        AllMissingWildlife.Remove(this);
    }

    private void Awake()
    {
        ConfigureDefaults();
        BuildLowPolyVisual();
        currentHealth = maxHealth;
        homePos = transform.position;
        if (WorldDropHelper.TrySampleAnimalGround(transform.position, transform, out float gy))
        {
            transform.position = new Vector3(transform.position.x, gy, transform.position.z);
        }
        PickWanderPoint();
    }

    private void ConfigureDefaults()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        switch (kind)
        {
            case MissingWildlifeKind.ShoreCrab:
                maxHealth = 32f; attackDamage = 7f; moveSpeed = 2.1f;
                col.radius = 0.42f; col.height = 0.55f; col.center = new Vector3(0f, 0.25f, 0f);
                break;
            case MissingWildlifeKind.MountainGoat:
                maxHealth = 68f; attackDamage = 12f; moveSpeed = 2.6f;
                col.radius = 0.52f; col.height = 1.05f; col.center = new Vector3(0f, 0.52f, 0f);
                break;
            case MissingWildlifeKind.MagmaLizard:
                maxHealth = 95f; attackDamage = 18f; moveSpeed = 2.4f;
                col.radius = 0.58f; col.height = 0.85f; col.center = new Vector3(0f, 0.42f, 0f);
                break;
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        if (attackCooldown > 0f) attackCooldown -= Time.deltaTime;

        if (cachedPlayer == null && PlayerStats.LocalPlayer != null)
            cachedPlayer = PlayerStats.LocalPlayer.transform;

        bool aggressive = provoked || (kind == MissingWildlifeKind.MagmaLizard && cachedPlayer != null &&
            Vector3.Distance(transform.position, cachedPlayer.position) < 10.5f);

        if (aggressive && cachedPlayer != null)
        {
            float dist = Vector3.Distance(transform.position, cachedPlayer.position);
            if (dist > 20f)
            {
                provoked = false;
            }
            else if (dist <= 1.85f)
            {
                FaceDirection(cachedPlayer.position - transform.position);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1.45f;
                    PlayerStats.LocalPlayer?.TakeDamage(attackDamage, (cachedPlayer.position - transform.position).normalized, kind.ToString());
                }
                return;
            }
            else
            {
                Vector3 chaseDir = (cachedPlayer.position - transform.position);
                chaseDir.y = 0f;
                float spd = kind == MissingWildlifeKind.MountainGoat ? moveSpeed * 1.45f : moveSpeed * 1.35f;
                if (kind == MissingWildlifeKind.MountainGoat)
                    chaseDir = -chaseDir; // Goats flee when startled unless cornered
                StepMove(chaseDir.normalized, spd);
                return;
            }
        }

        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f || Vector3.Distance(transform.position, targetPos) < 0.75f)
        {
            PickWanderPoint();
            stateTimer = Random.Range(2.5f, 5.5f);
        }

        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.08f)
        {
            StepMove(dir.normalized, moveSpeed);
        }
    }

    private void StepMove(Vector3 flatDir, float speed)
    {
        if (kind == MissingWildlifeKind.ShoreCrab)
        {
            // Crab faces perpendicular while scuttling sideways!
            Vector3 crabSide = Vector3.Cross(Vector3.up, flatDir);
            FaceDirection(crabSide);
        }
        else
        {
            FaceDirection(flatDir);
        }

        Vector3 next = transform.position + flatDir * (speed * Time.deltaTime);
        float rad = kind == MissingWildlifeKind.ShoreCrab ? 0.35f : 0.48f;
        next = WorldDropHelper.ResolveAnimalObstacleSlide(transform.position, next, rad, transform);

        if (WorldDropHelper.TrySampleAnimalGround(next, transform, out float gy))
        {
            if (kind == MissingWildlifeKind.ShoreCrab && gy > 4.2f)
            {
                PickWanderPoint();
                return;
            }
            next.y = gy;
            transform.position = next;
        }

        gaitPhase += Time.deltaTime * speed * 5.2f;
        if (visualRoot != null)
        {
            visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(gaitPhase)) * 0.045f, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(gaitPhase) * (kind == MissingWildlifeKind.ShoreCrab ? 4.5f : 2.5f));
        }
    }

    private void FaceDirection(Vector3 dir)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 8f * Time.deltaTime);
    }

    private void PickWanderPoint()
    {
        float rad = kind == MissingWildlifeKind.ShoreCrab ? 7.5f : 14f;
        Vector2 rnd = Random.insideUnitCircle * rad;
        targetPos = homePos + new Vector3(rnd.x, 0f, rnd.y);
    }

    public void TakeDamage(float dmg, Vector3 knockDir)
    {
        if (isDead) return;
        currentHealth -= Mathf.Max(1f, dmg);
        provoked = true;
        transform.position += new Vector3(knockDir.x, 0f, knockDir.z) * 0.25f;
        if (visualRoot != null) AshboundVfxAndAnim.PlayHitSpringRecoil(this, visualRoot, knockDir, 10f, 0.2f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.35f, -knockDir + Vector3.up * 0.4f,
            new Color(0.85f, 0.35f, 0.18f), Color.white, 7, 2.5f, 0.05f);

        if (currentHealth <= 0f) Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Vector3 dropPos = transform.position + Vector3.up * 0.3f;
        switch (kind)
        {
            case MissingWildlifeKind.ShoreCrab:
                SpawnItem("raw_crab", 2, dropPos);
                SpawnItem("bone", 1, dropPos);
                break;
            case MissingWildlifeKind.MountainGoat:
                SpawnItem("raw_game", 2, dropPos);
                SpawnItem("wool", 2, dropPos);
                SpawnItem("bone", 2, dropPos);
                break;
            case MissingWildlifeKind.MagmaLizard:
                SpawnItem("animal_fat", 2, dropPos);
                SpawnItem("sulfur", 2, dropPos);
                SpawnItem("leather", 2, dropPos);
                break;
        }

        UIManager.Instance?.ShowTemporaryPrompt($"🦴 Defeated {kind}! Drops scattered on the ground.", 2.0f);
        Destroy(gameObject, 0.08f);
    }

    private static void SpawnItem(string id, int qty, Vector3 pos)
    {
        ItemData it = AshboundAssetRegistry.GetItem(id);
        if (it != null) WorldDropHelper.SpawnDrop(it, qty, pos, 0.55f);
    }

    private void BuildLowPolyVisual()
    {
        if (transform.Find("VisualModel") != null) return;
        GameObject vr = new GameObject("VisualModel");
        vr.transform.SetParent(transform, false);
        visualRoot = vr.transform;

        if (kind == MissingWildlifeKind.ShoreCrab)
        {
            Material shell = MakeMat(new Color(0.82f, 0.26f, 0.14f), 0.12f, 0.32f);
            Material claw = MakeMat(new Color(0.92f, 0.40f, 0.18f), 0.10f, 0.35f);
            Material dark = MakeMat(new Color(0.10f, 0.08f, 0.08f), 0f, 0.2f);
            Part("Carapace", new Vector3(0f, 0.18f, 0f), new Vector3(0.54f, 0.22f, 0.44f), shell);
            Part("EyeStalkL", new Vector3(-0.12f, 0.31f, 0.18f), new Vector3(0.05f, 0.09f, 0.05f), dark);
            Part("EyeStalkR", new Vector3(0.12f, 0.31f, 0.18f), new Vector3(0.05f, 0.09f, 0.05f), dark);
            Part("PincerL", new Vector3(-0.34f, 0.22f, 0.22f), new Vector3(0.18f, 0.14f, 0.24f), claw, new Vector3(0f, 22f, 0f));
            Part("PincerR", new Vector3(0.34f, 0.22f, 0.22f), new Vector3(0.18f, 0.14f, 0.24f), claw, new Vector3(0f, -22f, 0f));
            for (int i = 0; i < 3; i++)
            {
                float z = -0.14f + i * 0.13f;
                Part($"LegL_{i}", new Vector3(-0.34f, 0.10f, z), new Vector3(0.24f, 0.05f, 0.05f), shell, new Vector3(0f, 0f, -24f));
                Part($"LegR_{i}", new Vector3(0.34f, 0.10f, z), new Vector3(0.24f, 0.05f, 0.05f), shell, new Vector3(0f, 0f, 24f));
            }
        }
        else if (kind == MissingWildlifeKind.MountainGoat)
        {
            Material fleece = MakeMat(new Color(0.84f, 0.80f, 0.72f), 0.02f, 0.10f);
            Material horn = MakeMat(new Color(0.32f, 0.26f, 0.20f), 0.05f, 0.22f);
            Part("Torso", new Vector3(0f, 0.56f, 0f), new Vector3(0.46f, 0.44f, 0.88f), fleece);
            Part("Neck", new Vector3(0f, 0.74f, 0.40f), new Vector3(0.24f, 0.36f, 0.24f), fleece, new Vector3(24f, 0f, 0f));
            Part("Head", new Vector3(0f, 0.90f, 0.56f), new Vector3(0.24f, 0.22f, 0.32f), fleece);
            Part("Beard", new Vector3(0f, 0.75f, 0.64f), new Vector3(0.08f, 0.16f, 0.08f), horn);
            Part("HornL", new Vector3(-0.09f, 1.06f, 0.48f), new Vector3(0.06f, 0.26f, 0.06f), horn, new Vector3(-34f, 0f, 14f));
            Part("HornR", new Vector3(0.09f, 1.06f, 0.48f), new Vector3(0.06f, 0.26f, 0.06f), horn, new Vector3(-34f, 0f, -14f));
            for (int l = 0; l < 4; l++)
                Part($"Leg_{l}", new Vector3(l % 2 == 0 ? -0.15f : 0.15f, 0.22f, l < 2 ? 0.28f : -0.28f), new Vector3(0.09f, 0.42f, 0.09f), horn);
        }
        else // MagmaLizard
        {
            Material obsidian = MakeMat(new Color(0.16f, 0.14f, 0.18f), 0.20f, 0.28f);
            Material ember = MakeMat(new Color(0.96f, 0.36f, 0.08f), 0.10f, 0.55f);
            ember.EnableKeyword("_EMISSION");
            ember.SetColor("_EmissionColor", new Color(0.85f, 0.25f, 0.04f));
            Part("Body", new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.26f, 1.10f), obsidian);
            Part("Head", new Vector3(0f, 0.33f, 0.68f), new Vector3(0.32f, 0.22f, 0.40f), obsidian);
            Part("Tail", new Vector3(0f, 0.22f, -0.82f), new Vector3(0.20f, 0.16f, 0.72f), obsidian, new Vector3(-8f, 0f, 0f));
            for (int r = 0; r < 4; r++)
                Part($"Crest_{r}", new Vector3(0f, 0.45f, 0.38f - r * 0.28f), new Vector3(0.08f, 0.16f, 0.14f), ember, new Vector3(-16f, 0f, 0f));
            for (int l = 0; l < 4; l++)
                Part($"Leg_{l}", new Vector3(l % 2 == 0 ? -0.32f : 0.32f, 0.14f, l < 2 ? 0.34f : -0.34f), new Vector3(0.22f, 0.12f, 0.14f), obsidian, new Vector3(0f, 0f, l % 2 == 0 ? 18f : -18f));
        }

        void Part(string n, Vector3 p, Vector3 s, Material m, Vector3 rot = default)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n;
            g.transform.SetParent(visualRoot, false);
            g.transform.localPosition = p;
            g.transform.localRotation = Quaternion.Euler(rot);
            g.transform.localScale = s;
            Collider c = g.GetComponent<Collider>();
            if (c != null) Destroy(c);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
    }

    private static Material MakeMat(Color c, float metal, float smooth)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material m = new Material(sh) { color = c };
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        return m;
    }
}
