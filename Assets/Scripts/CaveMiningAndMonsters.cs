using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum CaveOreKind
{
    Coal,
    Iron,
    Sulfur,
    RareCrystal
}

/// <summary>
/// Mineable mineral vein inside seamless 3D caves (Coal, Iron, Sulfur, Rare Crystals).
/// </summary>
public class CaveOreNode : MonoBehaviour, IInteractable
{
    public CaveOreKind oreKind = CaveOreKind.Coal;
    public int hitsRemaining = 3;
    public float respawnSeconds = 110f;

    private bool depleted = false;
    private float respawnTimer = 0f;
    private Collider[] cols;
    private Renderer[] rends;

    private int GetDefaultHits() => oreKind switch
    {
        CaveOreKind.Coal => 3,
        CaveOreKind.Iron => 4,
        CaveOreKind.Sulfur => 4,
        CaveOreKind.RareCrystal => 5,
        _ => 3
    };

    private void Awake()
    {
        hitsRemaining = GetDefaultHits();
        cols = GetComponentsInChildren<Collider>(true);
        rends = GetComponentsInChildren<Renderer>(true);
    }

    private void Update()
    {
        if (!depleted) return;
        respawnTimer -= Time.deltaTime;
        if (respawnTimer <= 0f)
        {
            depleted = false;
            hitsRemaining = GetDefaultHits();
            SetVisible(true);
        }
    }

    public string GetInteractionPrompt()
    {
        if (depleted) return "";
        return $"Hit {oreKind} Vein with a Pickaxe [LMB]";
    }

    public void OnInteract(GameObject interactor)
    {
        if (depleted) return;
        UIManager.Instance?.ShowTemporaryPrompt($"Equip a Pickaxe and swing [LMB] to mine {oreKind}!", 1.8f);
    }

    public void MineHit(bool hasPickaxe, int pickaxePower = 1)
    {
        if (depleted) return;
        if (!hasPickaxe)
        {
            UIManager.Instance?.ShowTemporaryPrompt($"Need a Pickaxe equipped to mine {oreKind}!", 1.8f);
            return;
        }

        Vector3 hitDir = PlayerStats.LocalPlayer != null ? (transform.position - PlayerStats.LocalPlayer.transform.position).normalized : transform.forward;
        AshboundVfxAndAnim.PlayHitSpringRecoil(this, transform, hitDir, 3.5f, 0.22f);
        Color oreSpark = oreKind switch
        {
            CaveOreKind.Coal => new Color(0.14f, 0.14f, 0.16f),
            CaveOreKind.Iron => new Color(0.62f, 0.50f, 0.44f),
            CaveOreKind.Sulfur => new Color(0.95f, 0.82f, 0.16f),
            _ => new Color(0.32f, 0.85f, 1.0f)
        };
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.7f, -hitDir + Vector3.up * 0.5f, new Color(0.28f, 0.28f, 0.31f), oreSpark, 9, 3.4f, 0.07f);

        hitsRemaining -= Mathf.Max(1, pickaxePower);
        if (hitsRemaining <= 0)
        {
            string itemId = oreKind switch
            {
                CaveOreKind.Coal => "coal",
                CaveOreKind.Iron => "iron_ore",
                CaveOreKind.Sulfur => "sulfur",
                CaveOreKind.RareCrystal => "rare_crystal",
                _ => "coal"
            };
            int qty = oreKind == CaveOreKind.RareCrystal ? 2 : 3;
            ItemData item = AshboundAssetRegistry.GetItem(itemId);
            if (item != null)
            {
                WorldDropHelper.SpawnDrop(item, qty, transform.position + Vector3.up * 0.45f, 0.5f);
            }

            depleted = true;
            respawnTimer = respawnSeconds;
            SetVisible(false);
        }
    }

    private void SetVisible(bool visible)
    {
        if (cols != null) foreach (var c in cols) if (c != null) c.enabled = visible;
        if (rends != null) foreach (var r in rends) if (r != null) r.enabled = visible;
    }
}

/// <summary>
/// Permanent cave horror patrolling subterranean chambers (never reverts at sunrise).
/// Takes 2.5x fire bonus from a Lit Torch and drops Sulfur, Rare Crystals, and Meat.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class CaveMonsterAI : MonoBehaviour
{
    public static readonly List<CaveMonsterAI> AllCaveMonsters = new List<CaveMonsterAI>();

    public string monsterTitle = "Cave Stalker";
    public bool isBat = false;
    public float maxHealth = 85f;
    public float currentHealth = 85f;
    public float moveSpeed = 4.5f;
    public float attackDamage = 11f;
    public float aggroRadius = 11.5f;
    public bool isDead = false;

    private Vector3 homeOrigin;
    private float attackTimer = 0f;
    private float cycle = 0f;
    private Transform visualRoot;
    private Transform batWingL;
    private Transform batWingR;
    private Transform cachedPlayer;
    private NavMeshAgent agent;
    private ProceduralAnimationRig rig;

    public bool IsHostileNearby => !isDead;

    private void OnEnable()
    {
        if (!AllCaveMonsters.Contains(this)) AllCaveMonsters.Add(this);
    }

    private void OnDisable()
    {
        AllCaveMonsters.Remove(this);
    }

    private void Awake()
    {
        homeOrigin = transform.position;
        currentHealth = maxHealth;

        CapsuleCollider col = GetComponent<CapsuleCollider>();
        col.radius = 0.55f;
        col.height = 1.45f;
        col.center = new Vector3(0f, 0.72f, 0f);

        agent = GetComponent<NavMeshAgent>();
        BuildVisual();
        if (!isBat) AlignVisualBottomAboveGround();
        rig = AshboundRigUtils.AttachRig(gameObject, animateTransformBody: false);

        if (!isBat && TrySampleCaveFloorY(transform.position, out float snapY))
        {
            Vector3 p = transform.position;
            p.y = snapY;
            transform.position = p;
            homeOrigin = p;
        }

        // Disable NavMeshAgent cleanly when there is no baked NavMesh at cave floor so we never emit "Failed to create agent" warnings
        if (agent != null)
        {
            if (isBat || !NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, 3.5f, NavMesh.AllAreas))
            {
                agent.enabled = false;
            }
            else
            {
                agent.Warp(navHit.position);
            }
        }
    }

    private void Update()
    {
        if (isDead) return;
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        // Hard anti-sky safety guard: never allow subterranean monsters to launch above ceiling or outside cave vertical bounds
        if (!isBat && (transform.position.y > homeOrigin.y + 1.85f || transform.position.y < homeOrigin.y - 3.5f))
        {
            Vector3 clampedPos = transform.position;
            clampedPos.y = TrySampleCaveFloorY(clampedPos, out float fy) ? fy : homeOrigin.y;
            if (agent != null && agent.enabled) agent.Warp(clampedPos);
            else transform.position = clampedPos;
        }

        if (cachedPlayer == null && PlayerStats.LocalPlayer != null)
        {
            cachedPlayer = PlayerStats.LocalPlayer.transform;
        }
        if (attackTimer > 0f) attackTimer -= Time.deltaTime;

        if (cachedPlayer != null)
        {
            PlayerStats ps = cachedPlayer.GetComponent<PlayerStats>();
            float dist = Vector3.Distance(transform.position, cachedPlayer.position);
            bool alive = ps == null || ps.lifeState == PlayerLifeState.Alive;

            if (alive && dist <= aggroRadius)
            {
                MoveToward(cachedPlayer.position, moveSpeed);
                if (dist <= 2.1f && attackTimer <= 0f)
                {
                    attackTimer = 1.85f;
                    rig?.TriggerAttack();
                    AshboundAudioManager.PlayMonsterRoarAt(transform.position);
                    ps?.TakeDamage(attackDamage, (cachedPlayer.position - transform.position).normalized, monsterTitle);
                }
                return;
            }
        }

        // Patrol back toward chamber origin
        if (Vector3.Distance(transform.position, homeOrigin) > 1.5f)
        {
            MoveToward(homeOrigin, moveSpeed * 0.45f);
        }
        else
        {
            AnimateBody(0f);
        }
    }

    private void MoveToward(Vector3 target, float speed)
    {
        // Constrain movement to stay within expanded 3x cave bounds horizontally (~64m from homeOrigin)
        Vector3 clampedTarget = target;
        Vector3 homeDelta = clampedTarget - homeOrigin;
        homeDelta.y = 0f;
        if (homeDelta.magnitude > 62f)
        {
            clampedTarget = homeOrigin + homeDelta.normalized * 62f;
            clampedTarget.y = target.y;
        }

        if (!isBat && agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.speed = speed;
            agent.SetDestination(clampedTarget);
            if (Mathf.Abs(transform.position.y - homeOrigin.y) > 4.5f)
            {
                Vector3 safe = transform.position;
                safe.y = homeOrigin.y;
                agent.Warp(safe);
            }
            AnimateBody(speed);
            return;
        }

        Vector3 dir = clampedTarget - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.04f)
        {
            AnimateBody(0f);
            return;
        }
        dir.Normalize();

        Vector3 next = transform.position + dir * (speed * Time.deltaTime);
        if (!isBat)
        {
            if (TrySampleCaveFloorY(next, out float floorY))
            {
                next.y = Mathf.Lerp(transform.position.y, floorY, Time.deltaTime * 18f);
            }
            else
            {
                next = transform.position;
            }
        }
        else
        {
            // Bats fly smoothly within chamber height without clipping into the sky
            next.y = Mathf.Clamp(transform.position.y, homeOrigin.y - 1.5f, homeOrigin.y + 2.8f);
        }

        transform.position = next;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
        AnimateBody(speed);
    }

    private void AlignVisualBottomAboveGround()
    {
        Transform vm = transform.Find("VisualModel");
        if (vm == null) return;
        Renderer[] rends = vm.GetComponentsInChildren<Renderer>(true);
        if (rends == null || rends.Length == 0) return;
        float minWorldY = float.MaxValue;
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] != null) minWorldY = Mathf.Min(minWorldY, rends[i].bounds.min.y);
        }
        float delta = (transform.position.y + 0.05f) - minWorldY;
        if (delta > 0.02f && delta < 1.8f)
        {
            vm.localPosition += Vector3.up * delta;
        }
    }

    private bool TrySampleCaveFloorY(Vector3 pos, out float floorY)
    {
        floorY = pos.y;
        Vector3 origin = new Vector3(pos.x, Mathf.Max(pos.y, homeOrigin.y) + 2.5f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 10.0f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        float bestY = float.MinValue;
        bool found = false;
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.transform.root == transform.root) continue;
            if (h.normal.y < 0.65f) continue;
            if (h.collider.GetComponentInParent<PlayerMovement>() != null || h.collider.GetComponentInParent<CharacterController>() != null) continue;
            if (h.collider.GetComponentInParent<CaveMonsterAI>() != null || h.collider.GetComponentInParent<CaveOreNode>() != null) continue;
            string n = h.collider.gameObject.name.ToLowerInvariant();
            if (n.Contains("roof") || n.Contains("stalactite") || n.Contains("ceiling") || n.Contains("wall") ||
                n.Contains("crag") || n.Contains("arch") || n.Contains("crystal") || n.Contains("pillar") || n.Contains("shoulder") || n.Contains("bedrock")) continue;
            if (h.point.y > homeOrigin.y + 3.0f || h.point.y < homeOrigin.y - 3.5f) continue;
            if (!found || h.point.y > bestY)
            {
                bestY = h.point.y;
                found = true;
            }
        }
        if (found)
        {
            floorY = bestY;
            return true;
        }
        return false;
    }

    public void TakeDamage(float dmg, Vector3 knockDir, bool litTorchBonus = false)
    {
        if (isDead) return;
        float finalDmg = litTorchBonus ? dmg * 2.5f + 18f : dmg;
        currentHealth -= Mathf.Max(1f, finalDmg);
        transform.position += new Vector3(knockDir.x, 0f, knockDir.z) * 0.25f;
        rig?.TriggerHurt();
        if (visualRoot != null) AshboundVfxAndAnim.PlayHitSpringRecoil(this, visualRoot, knockDir, 11f, 0.22f);
        AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 0.8f, -knockDir + Vector3.up * 0.4f,
            new Color(0.28f, 0.14f, 0.42f), new Color(1.0f, 0.24f, 0.28f), 9, 3.2f, 0.065f);

        if (currentHealth <= 0f) Die();
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        ItemData crystal = AshboundAssetRegistry.GetItem("rare_crystal");
        ItemData sulfur = AshboundAssetRegistry.GetItem("sulfur");
        ItemData meat = MeatDataHelper.GetMeatItem(MeatSpecies.Game, MeatState.Corrupted);

        if (crystal != null) WorldDropHelper.SpawnDrop(crystal, 1, transform.position + Vector3.up * 0.3f, 0.45f);
        if (sulfur != null) WorldDropHelper.SpawnDrop(sulfur, 2, transform.position + Vector3.up * 0.3f, 0.65f);
        if (meat != null) WorldDropHelper.SpawnDrop(meat, 1, transform.position + Vector3.up * 0.3f, 0.55f);

        UIManager.Instance?.ShowTemporaryPrompt($"👾 Slain {monsterTitle}! Dropped Crystal & Sulfur.", 2.2f);
        Destroy(gameObject, 0.08f);
    }

    private void AnimateBody(float speed)
    {
        if (visualRoot == null) return;
        if (isBat)
        {
            cycle += Time.deltaTime * (speed > 0.2f ? 18f : 11f);
            float flap = Mathf.Sin(cycle) * 42f;
            visualRoot.localPosition = new Vector3(0f, 1.55f + Mathf.Sin(cycle * 0.5f) * 0.14f, 0f);
            if (batWingL != null) batWingL.localRotation = Quaternion.Euler(0f, 0f, flap);
            if (batWingR != null) batWingR.localRotation = Quaternion.Euler(0f, 0f, -flap);
            return;
        }
        if (speed > 0.2f)
        {
            cycle += Time.deltaTime * speed * 2.5f;
            visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(cycle)) * 0.08f, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(cycle) * 5f);
        }
        else
        {
            visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, Vector3.zero, Time.deltaTime * 8f);
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 8f);
        }
    }

    private void BuildVisual()
    {
        if (isBat)
        {
            GameObject batRoot = new GameObject("VisualModel");
            batRoot.transform.SetParent(transform, false);
            visualRoot = batRoot.transform;
            visualRoot.localPosition = new Vector3(0f, 1.55f, 0f);

            Color fur = new Color(0.11f, 0.09f, 0.14f);
            Color eyeGlow = new Color(1.0f, 0.14f, 0.14f);
            AddPart(batRoot.transform, "BatBody", Vector3.zero, new Vector3(0.28f, 0.26f, 0.44f), fur);
            AddPart(batRoot.transform, "BatHead", new Vector3(0f, 0.06f, 0.26f), new Vector3(0.22f, 0.22f, 0.24f), fur);
            AddPart(batRoot.transform, "BatEyeL", new Vector3(-0.07f, 0.10f, 0.37f), new Vector3(0.055f, 0.055f, 0.04f), eyeGlow, emissive: true);
            AddPart(batRoot.transform, "BatEyeR", new Vector3(0.07f, 0.10f, 0.37f), new Vector3(0.055f, 0.055f, 0.04f), eyeGlow, emissive: true);

            GameObject wL = new GameObject("WingLPivot");
            wL.transform.SetParent(batRoot.transform, false);
            wL.transform.localPosition = new Vector3(-0.14f, 0.05f, 0f);
            AddPart(wL.transform, "WingL", new Vector3(-0.36f, 0f, 0f), new Vector3(0.68f, 0.04f, 0.34f), fur);
            batWingL = wL.transform;

            GameObject wR = new GameObject("WingRPivot");
            wR.transform.SetParent(batRoot.transform, false);
            wR.transform.localPosition = new Vector3(0.14f, 0.05f, 0f);
            AddPart(wR.transform, "WingR", new Vector3(0.36f, 0f, 0f), new Vector3(0.68f, 0.04f, 0.34f), fur);
            batWingR = wR.transform;
            return;
        }

        GameObject rigPref = AshboundAssetRegistry.GetPrefab("Creature_CaveStalker_3D");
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

        Color carapace = new Color(0.14f, 0.11f, 0.18f);
        Color glowRed = new Color(1.0f, 0.14f, 0.18f);

        AddPart(root.transform, "Thorax", new Vector3(0f, 0.78f, 0f), new Vector3(0.75f, 0.58f, 1.15f), carapace);
        AddPart(root.transform, "Head", new Vector3(0f, 0.92f, 0.68f), new Vector3(0.46f, 0.42f, 0.48f), carapace);
        AddPart(root.transform, "EyeL", new Vector3(-0.14f, 0.96f, 0.92f), new Vector3(0.10f, 0.10f, 0.08f), glowRed, emissive: true);
        AddPart(root.transform, "EyeR", new Vector3(0.14f, 0.96f, 0.92f), new Vector3(0.10f, 0.10f, 0.08f), glowRed, emissive: true);
        AddPart(root.transform, "ClawL", new Vector3(-0.54f, 0.65f, 0.50f), new Vector3(0.22f, 0.45f, 0.52f), carapace);
        AddPart(root.transform, "ClawR", new Vector3(0.54f, 0.65f, 0.50f), new Vector3(0.22f, 0.45f, 0.52f), carapace);
    }

    private static void AddPart(Transform parent, string n, Vector3 pos, Vector3 scale, Color c, bool emissive = false)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = n;
        p.transform.SetParent(parent, false);
        p.transform.localPosition = pos;
        p.transform.localScale = scale;
        Collider col = p.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
        }
        Renderer r = p.GetComponent<Renderer>();
        if (r != null)
        {
            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(urp) { color = c };
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.6f);
            }
            r.sharedMaterial = m;
        }
    }
}

/// <summary>
/// Pickaxe-breakable rock boulder barricade blocking Twin-Peak Cave #1.
/// </summary>
public class PickaxeCaveSeal : MonoBehaviour, IInteractable
{
    public int hitsRequired = 5;
    public int currentHits = 0;
    public bool isCleared = false;

    private BoxCollider barrierCol;
    private GameObject visualRoot;

    private void Awake()
    {
        EnsureSetup();
    }

    public void EnsureSetup()
    {
        barrierCol = GetComponent<BoxCollider>();
        if (barrierCol == null) barrierCol = gameObject.AddComponent<BoxCollider>();
        barrierCol.isTrigger = false;
        barrierCol.center = new Vector3(0f, 1.8f, 0f);
        barrierCol.size = new Vector3(4.8f, 3.8f, 2.2f);

        if (visualRoot != null || transform.Find("BoulderSeal_Visual") != null) return;
        visualRoot = new GameObject("BoulderSeal_Visual");
        visualRoot.transform.SetParent(transform, false);

        GameObject boulderPref = AshboundAssetRegistry.GetPrefab("Rock_Boulder_Prefab") ?? AshboundAssetRegistry.GetPrefab("Ground_Rock1_Prefab");
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh) { color = new Color(0.28f, 0.27f, 0.29f) };
        mat.SetFloat("_Smoothness", 0.05f);

        Vector3[] offsets = { new(-1.65f, 0.85f, 0.15f), new(1.65f, 0.90f, 0.20f), new(0f, 1.45f, 0.05f), new(-0.85f, 2.55f, 0.20f), new(0.90f, 2.50f, 0.15f), new(0f, 2.85f, 0.25f) };
        Vector3[] scales = { new(2.25f, 2.25f, 2.0f), new(2.25f, 2.25f, 2.0f), new(2.55f, 2.40f, 2.1f), new(2.1f, 1.95f, 2.0f), new(2.1f, 1.95f, 2.0f), new(2.2f, 1.85f, 2.0f) };
        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject rock = boulderPref != null ? Instantiate(boulderPref, visualRoot.transform) : GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = $"SealRock_{i}";
            rock.transform.SetParent(visualRoot.transform, false);
            rock.transform.localPosition = offsets[i];
            rock.transform.localRotation = Quaternion.Euler(0f, i * 64f, 0f);
            rock.transform.localScale = scales[i];
            foreach (var sg in rock.GetComponentsInChildren<StoneGathering>(true))
            {
                if (Application.isPlaying) Destroy(sg);
                else DestroyImmediate(sg);
            }
            foreach (var wp in rock.GetComponentsInChildren<WorldPickup>(true))
            {
                if (Application.isPlaying) Destroy(wp);
                else DestroyImmediate(wp);
            }
            foreach (var c in rock.GetComponentsInChildren<Collider>(true))
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            foreach (var r in rock.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
        }
    }

    public string GetInteractionPrompt()
    {
        return "";
    }

    public void OnInteract(GameObject interactor)
    {
    }

    public void RestoreSavedHits(int hits, bool cleared)
    {
        EnsureSetup();
        currentHits = Mathf.Clamp(hits, 0, hitsRequired);
        isCleared = cleared || currentHits >= hitsRequired;
        if (isCleared)
        {
            if (visualRoot != null) visualRoot.SetActive(false);
            if (barrierCol != null) barrierCol.enabled = false;
        }
        else if (visualRoot != null && currentHits > 0)
        {
            float ratio = Mathf.Clamp01(1f - (float)currentHits / hitsRequired);
            visualRoot.transform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1f, ratio);
        }
    }

    public void OnPickaxeStrike(Vector3 attackerPos)
    {
        if (isCleared) return;
        EnsureSetup();
        currentHits++;
        if (Application.isPlaying)
        {
            AshboundVfxAndAnim.SpawnImpactBurst(transform.position + Vector3.up * 1.4f, (attackerPos - transform.position).normalized + Vector3.up * 0.5f,
                new Color(0.35f, 0.34f, 0.36f), new Color(0.55f, 0.52f, 0.45f), 12, 3.6f, 0.08f);
        }
        float ratio = Mathf.Clamp01(1f - (float)currentHits / hitsRequired);
        if (visualRoot != null)
        {
            if (currentHits >= hitsRequired) visualRoot.SetActive(false);
            else visualRoot.transform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1f, ratio);
        }
        if (currentHits >= hitsRequired)
        {
            isCleared = true;
            if (barrierCol != null) barrierCol.enabled = false;
            ItemData stoneItem = AshboundAssetRegistry.GetItem("stone");
            if (stoneItem != null && Application.isPlaying)
                WorldDropHelper.SpawnDrop(stoneItem, 3, transform.position + Vector3.up * 0.35f, 0.8f);
            UIManager.Instance?.ShowTemporaryPrompt("Cavern Entrance Shattered! Equip a Lit Torch inside.", 3.0f);
        }
    }
}

/// <summary>
/// Narrow rock fissure inside expanded caves requiring [E] Squeeze Through to pass between chambers.
/// </summary>
public class CaveSqueezePassage : MonoBehaviour, IInteractable
{
    public Vector3 sideAWorld;
    public Vector3 sideBWorld;

    public string GetInteractionPrompt()
    {
        string key = AshboundInput.GetKeyLabel(GameAction.Interact);
        return $"[{key}] Squeeze Through Narrow Crevice";
    }

    public void OnInteract(GameObject interactor)
    {
        if (interactor == null) return;
        float distA = Vector3.Distance(interactor.transform.position, sideAWorld);
        float distB = Vector3.Distance(interactor.transform.position, sideBWorld);
        Vector3 dest = distA < distB ? sideBWorld : sideAWorld;

        PlayerMovement pm = interactor.GetComponent<PlayerMovement>() ?? PlayerStats.LocalPlayer?.GetComponent<PlayerMovement>();
        if (pm != null && Application.isPlaying)
        {
            pm.Teleport(dest);
        }
        else
        {
            interactor.transform.position = dest;
        }
        AshboundAudioManager.PlayRockScrapeSound();
        UIManager.Instance?.ShowTemporaryPrompt("Squeezed through the rock fissure!", 1.8f);
    }
}
