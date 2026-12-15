using System.Collections;
using UnityEngine;

/// <summary>
/// Individual swimming fish in the island river with intelligent river channel navigation:
/// - Smart obstacle avoidance: Probes water ahead and steers away from riverbanks into deep water.
/// - Channel-following waypoints: Finds local waypoints along the winding river curve instead of cutting across land.
/// - Intelligent fleeing: Flees away from the player ALONG the river channel rather than into riverbanks.
/// - Dynamic burst-and-glide swimming: Realistic swimming cycles with acceleration pulses, coasting, and pauses.
/// - Gentle 3D depth undulation: Naturally glides up and down within the water layer.
/// - Banking turns: Tilts realistically into sharp turns.
/// - 2-hit combat: Hit 1 startles and triggers frantic flee; Hit 2 defeats the fish, causing it to roll belly-up,
///   float to the surface, and become collectible with [E] for Clean Meat.
/// </summary>
public class Fish : MonoBehaviour, IInteractable
{
    [Header("Swimming Movement")]
    public float swimSpeed = 1.8f;
    public float fleeSpeed = 3.8f;
    public float turnSpeed = 4.5f;
    public float wiggleFrequency = 8.5f;
    public float wiggleAngle = 18.0f;

    [Header("Model Alignment")]
    [Tooltip("Euler rotation applied to the Model child to align the FBX mesh horizontally with head forward and belly down.")]
    public Vector3 baseRotationEuler = new Vector3(90f, 0f, 0f);

    [Header("Health & 2-Hit Defeat")]
    public int hitsToDie = 2;
    public int currentHits = 0;
    public bool isDead = false;

    [Header("Catching & Drops")]
    public ItemData fishItemData;
    public int meatYield = 1;

    // Navigation & State
    private Vector3 currentTarget;
    private bool hasValidTarget = false;
    private bool isFleeing = false;
    private float fleeTimer = 0f;
    private float targetPickTimer = 0f;
    private float pauseTimer = 0f;
    private float currentSpeed = 0f;

    // Tail Waggle & Banking
    private float wigglePhase = 0f;
    private float currentBankAngle = 0f;
    private float depthSineOffset = 0f;

    // References
    private Transform player;
    private FishSpawner spawner;
    private Transform modelChild;
    private float floatingSurfaceY = 0f;
    private NightMutationController nightMutation;
    private float nightBiteCooldown = 0f;

    public void Initialize(FishSpawner owner, ItemData item)
    {
        spawner = owner;
        fishItemData = item;
    }

    void Start()
    {
        depthSineOffset = Random.Range(0f, 100f);

        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        if (transform.childCount > 0)
        {
            modelChild = transform.GetChild(0);
        }

        if (fishItemData == null)
        {
            fishItemData = MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Raw)
                ?? AshboundAssetRegistry.GetItem("raw_fish");
        }

        nightMutation = GetComponent<NightMutationController>() ?? gameObject.AddComponent<NightMutationController>();
        nightMutation.species = MeatSpecies.Fish;

        PickLocalChannelTarget();
    }

    void Update()
    {
        if (isDead)
        {
            HandleDeadFloating();
            return;
        }
        if (AshboundPerformanceOptimizer.IsOutsideActiveBubble(transform.position)) return;

        HandlePlayerProximity();
        HandleSwimming();
        HandleTailWiggleAndBanking();
    }

    // --- Player Proximity & Intelligent Fleeing ---

    private void HandlePlayerProximity()
    {
        if (player == null)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            else return;
        }

        float distToPlayer = Vector3.Distance(transform.position, player.position);

        if (nightBiteCooldown > 0f) nightBiteCooldown -= Time.deltaTime;

        bool mutatedNight = nightMutation != null && nightMutation.isNightMutated && player != null;
        bool playerInWater = WaterHazard.Instance != null && (WaterHazard.Instance.IsSwimming || WaterHazard.Instance.IsInShallowWater);
        if (mutatedNight && playerInWater && distToPlayer < 14f)
        {
            isFleeing = false;
            hasValidTarget = true;
            currentTarget = new Vector3(player.position.x, Mathf.Min(player.position.y + 0.25f, WaterHazard.Instance.ActiveWaterSurfaceY - 0.18f), player.position.z);
            if (distToPlayer < 1.5f && nightBiteCooldown <= 0f)
            {
                nightBiteCooldown = 1.8f;
                PlayerStats ps = player.GetComponent<PlayerStats>();
                if (ps != null && ps.lifeState != PlayerLifeState.Dead)
                {
                    ps.TakeDamage(7f, (player.position - transform.position).normalized, "Cursed River Fish");
                }
            }
            return;
        }

        // Player walked close to the fish: trigger intelligent flee
        if (distToPlayer < 3.2f && !isFleeing)
        {
            TriggerFlee(4.0f);
        }

        if (isFleeing)
        {
            fleeTimer -= Time.deltaTime;
            if (fleeTimer <= 0f)
            {
                isFleeing = false;
                PickLocalChannelTarget();
            }
        }
    }

    private void TriggerFlee(float duration)
    {
        isFleeing = true;
        fleeTimer = duration;
        pauseTimer = 0f; // Cancel any resting pause

        // Intelligent escape: Find path in water leading AWAY from player
        Vector3 awayFromPlayer = (transform.position - (player != null ? player.position : transform.position - transform.forward)).normalized;
        awayFromPlayer.y = 0f;

        Vector3 bestFleePos = transform.position;
        float bestScore = -9999f;

        // Test 12 radial directions to find the safest water path away from player
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f;
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            for (float dist = 7f; dist >= 3f; dist -= 1.5f)
            {
                Vector3 testPos = transform.position + dir * dist;
                if (SampleRiverVoid(testPos, out float wY, out float bY))
                {
                    float depth = wY - bY;
                    if (depth > 0.20f)
                    {
                        // Score combines distance away from player + alignment away + water depth
                        float playerDist = player != null ? Vector3.Distance(testPos, player.position) : 5f;
                        float alignment = Vector3.Dot(dir, awayFromPlayer);
                        float score = playerDist * 2f + alignment * 3f + depth;

                        if (score > bestScore)
                        {
                            bestScore = score;
                            float fleeY = Mathf.Lerp(bY + 0.15f, wY - 0.22f, 0.40f);
                            bestFleePos = new Vector3(testPos.x, fleeY, testPos.z);
                        }
                    }
                }
            }
        }

        if (bestScore > -1000f)
        {
            currentTarget = bestFleePos;
            hasValidTarget = true;
        }
        else
        {
            PickLocalChannelTarget();
        }
    }

    // --- Swimming Movement, River Navigation & Bank Avoidance ---

    private void HandleSwimming()
    {
        // Periodic calm pause / coast when wandering (adds organic life-like pacing)
        if (!isFleeing)
        {
            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                currentSpeed = Mathf.Lerp(currentSpeed, 0.15f, Time.deltaTime * 3f);
                transform.position += transform.forward * (currentSpeed * Time.deltaTime);
                KeepSubmerged();
                return;
            }
            else if (Random.value < 0.003f) // ~Every 5-8 seconds, pause gently for 1-2 seconds
            {
                pauseTimer = Random.Range(1.0f, 2.2f);
                return;
            }
        }

        targetPickTimer += Time.deltaTime;
        if (!hasValidTarget || targetPickTimer > 4.5f || Vector3.Distance(transform.position, currentTarget) < 1.0f)
        {
            targetPickTimer = 0f;
            if (isFleeing) TriggerFlee(fleeTimer);
            else PickLocalChannelTarget();
        }

        // Active obstacle avoidance: look ahead in the river channel
        Vector3 desiredDir = (currentTarget - transform.position);
        desiredDir.y = 0f;
        if (desiredDir.sqrMagnitude > 0.001f) desiredDir.Normalize();
        else desiredDir = transform.forward;

        // Bank avoidance sensor: steers away from riverbanks into deepest open water
        Vector3 avoidanceDir = SteerToAvoidRiverBanks(desiredDir);
        desiredDir = avoidanceDir;

        // Smooth turning towards desired direction
        if (desiredDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(desiredDir, Vector3.up);
            float currentTurnSpeed = isFleeing ? turnSpeed * 1.6f : turnSpeed;
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, currentTurnSpeed * Time.deltaTime);

            // Compute turn rate for banking
            float yawDelta = Vector3.SignedAngle(transform.forward, desiredDir, Vector3.up);
            float targetBank = Mathf.Clamp(-yawDelta * 0.45f, -22f, 22f);
            currentBankAngle = Mathf.Lerp(currentBankAngle, targetBank, Time.deltaTime * 6f);
        }
        else
        {
            currentBankAngle = Mathf.Lerp(currentBankAngle, 0f, Time.deltaTime * 4f);
        }

        // Speed calculation: Burst-and-glide dynamics
        float maxSpeed = isFleeing ? fleeSpeed : swimSpeed;
        // Slow down slightly on sharp turns for natural aquatic steering
        float turnDot = Vector3.Dot(transform.forward, desiredDir);
        float turnFactor = Mathf.Clamp01((turnDot + 0.3f) / 1.3f);
        float pulseSpeed = maxSpeed * (0.80f + 0.35f * Mathf.Abs(Mathf.Cos(wigglePhase)));
        float targetVelocity = pulseSpeed * turnFactor;

        currentSpeed = Mathf.Lerp(currentSpeed, targetVelocity, Time.deltaTime * (isFleeing ? 8f : 4f));
        transform.position += transform.forward * (currentSpeed * Time.deltaTime);

        // Submersion clamp inside the river water void
        KeepSubmerged();
    }

    /// <summary>
    /// Probes water depth ahead and on both sides. If approaching a river bank or dry land,
    /// steers smoothly into the deeper water channel to stay safely inside the river.
    /// </summary>
    private Vector3 SteerToAvoidRiverBanks(Vector3 intendedDir)
    {
        float probeDist = isFleeing ? 3.2f : 2.2f;

        // Check straight ahead
        Vector3 frontProbe = transform.position + transform.forward * probeDist;
        bool frontValid = SampleRiverVoid(frontProbe, out float fWY, out float fBY);
        float frontDepth = frontValid ? (fWY - fBY) : 0f;

        if (frontValid && frontDepth >= 0.25f)
        {
            return intendedDir; // Path ahead is clear and deep
        }

        // Path ahead is shallow or riverbank! Probe left vs right channels
        Vector3 leftDir = Quaternion.Euler(0f, -40f, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, 40f, 0f) * transform.forward;

        Vector3 leftProbe = transform.position + leftDir * probeDist;
        Vector3 rightProbe = transform.position + rightDir * probeDist;

        bool leftValid = SampleRiverVoid(leftProbe, out float lWY, out float lBY);
        bool rightValid = SampleRiverVoid(rightProbe, out float rWY, out float rBY);

        float leftDepth = leftValid ? (lWY - lBY) : 0f;
        float rightDepth = rightValid ? (rWY - rBY) : 0f;

        if (leftDepth > rightDepth && leftDepth >= 0.20f)
        {
            return leftDir;
        }
        else if (rightDepth >= 0.20f)
        {
            return rightDir;
        }
        else
        {
            // Both sides shallow/bank: turn 180 degrees back into open channel
            return -transform.forward;
        }
    }

    private void KeepSubmerged()
    {
        if (SampleRiverVoid(transform.position, out float waterY, out float riverbedY))
        {
            floatingSurfaceY = waterY;
            Vector3 p = transform.position;

            // Gentle natural depth undulation: fish glides vertically within water layer
            float undulation = Mathf.Sin(Time.time * 0.8f + depthSineOffset) * 0.08f;
            float minY = riverbedY + 0.14f;
            float maxY = Mathf.Max(minY, waterY - 0.22f);
            float midY = Mathf.Lerp(minY, maxY, 0.45f) + undulation;

            float desiredY = Mathf.Clamp(midY, minY, maxY);
            p.y = Mathf.Lerp(p.y, desiredY, Time.deltaTime * 6f);
            transform.position = p;
        }
        else
        {
            // Outside river: immediately find local water waypoint and guide back
            PickLocalChannelTarget();
        }
    }

    // --- Channel-Following Local Target Selection ---

    private void PickLocalChannelTarget()
    {
        // Try candidate directions around current heading (prefer continuing along river curve)
        float[] candidateAngles = new float[] { 0f, 25f, -25f, 45f, -45f, 75f, -75f, 110f, -110f, 180f };
        Vector3 bestPos = transform.position;
        float bestDepth = 0f;

        foreach (float angle in candidateAngles)
        {
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            for (float dist = 6.0f; dist >= 3.0f; dist -= 1.0f)
            {
                Vector3 testPos = transform.position + dir * dist;
                if (SampleRiverVoid(testPos, out float wY, out float bY))
                {
                    float depth = wY - bY;
                    if (depth > 0.22f && depth > bestDepth)
                    {
                        bestDepth = depth;
                        float targetY = Mathf.Lerp(bY + 0.15f, wY - 0.22f, 0.45f);
                        bestPos = new Vector3(testPos.x, targetY, testPos.z);
                        break;
                    }
                }
            }
            if (bestDepth > 0.28f) break; // Found high-quality deep channel waypoint
        }

        if (bestDepth > 0.18f)
        {
            currentTarget = bestPos;
            hasValidTarget = true;
            return;
        }

        // Fallback: Ask spawner if available
        if (spawner != null && spawner.TryGetRandomRiverVoidPoint(out Vector3 pt, out _, out _))
        {
            currentTarget = pt;
            hasValidTarget = true;
        }
    }

    // --- Tail Waggle & Banking Animation ---

    private void HandleTailWiggleAndBanking()
    {
        if (modelChild != null)
        {
            // Continuous phase accumulation prevents any sudden twitching or jerking
            float freq = isFleeing ? wiggleFrequency * 1.6f : (currentSpeed > 0.3f ? wiggleFrequency : wiggleFrequency * 0.4f);
            wigglePhase += freq * Time.deltaTime;

            float wiggle = Mathf.Sin(wigglePhase) * (isFleeing ? wiggleAngle * 1.3f : wiggleAngle);

            Quaternion baseRot = Quaternion.Euler(baseRotationEuler);
            Quaternion waggleRot = Quaternion.AngleAxis(wiggle, Vector3.up);
            Quaternion bankRot = Quaternion.AngleAxis(currentBankAngle, Vector3.forward);

            modelChild.localRotation = bankRot * waggleRot * baseRot;
        }
    }

    // --- Floating when Dead ---

    private void HandleDeadFloating()
    {
        // Rise to surface of the river and bob gently
        if (SampleRiverVoid(transform.position, out float waterY, out _))
        {
            floatingSurfaceY = waterY;
        }

        Vector3 pos = transform.position;
        float bob = Mathf.Sin(Time.time * 2.5f) * 0.02f;
        float targetY = floatingSurfaceY - 0.02f + bob;
        pos.y = Mathf.MoveTowards(pos.y, targetY, Time.deltaTime * 1.5f);

        // Strict clamp: never rise into sky
        if (pos.y > floatingSurfaceY + 0.02f)
        {
            pos.y = floatingSurfaceY + 0.02f;
        }
        transform.position = pos;

        // Maintain dead belly-up / tilted roll
        if (modelChild != null)
        {
            Quaternion baseRot = Quaternion.Euler(baseRotationEuler);
            Quaternion deadRoll = Quaternion.AngleAxis(110f, Vector3.forward);
            modelChild.localRotation = Quaternion.Slerp(modelChild.localRotation, deadRoll * baseRot, Time.deltaTime * 4f);
        }
    }

    // --- River Water Void Sampling ---

    /// <summary>
    /// Checks if a world position is within the river channel, returning the transparent water surface Y
    /// and the terrain riverbed Y directly underneath.
    /// Filters out fish, player, and items to prevent false collisions.
    /// </summary>
    public static bool SampleRiverVoid(Vector3 worldXZ, out float waterSurfaceY, out float riverbedY)
    {
        waterSurfaceY = 0f;
        riverbedY = 0f;

        Ray downRay = new Ray(new Vector3(worldXZ.x, 80f, worldXZ.z), Vector3.down);
        RaycastHit[] hits = Physics.RaycastAll(downRay, 120f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        bool foundRiver = false;
        foreach (var h in hits)
        {
            if (h.collider == null) continue;
            // Ignore Fish, Player, or dropped items
            if (h.collider.GetComponentInParent<Fish>() != null) continue;
            if (h.collider.CompareTag("Player")) continue;

            string n = h.collider.gameObject.name.ToLower();
            if (n.Contains("fish") || n.Contains("item") || n.Contains("drop")) continue;

            if ((n.Contains("river") || n.Contains("stream")) && !n.Contains("ocean"))
            {
                waterSurfaceY = h.point.y;
                foundRiver = true;
                break;
            }
        }

        if (!foundRiver) return false;

        Ray bedRay = new Ray(new Vector3(worldXZ.x, waterSurfaceY - 0.05f, worldXZ.z), Vector3.down);
        RaycastHit[] bedHits = Physics.RaycastAll(bedRay, 25f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(bedHits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var bh in bedHits)
        {
            if (bh.collider == null) continue;
            if (bh.collider.GetComponentInParent<Fish>() != null) continue;
            string bn = bh.collider.gameObject.name.ToLower();
            if (bn.Contains("river") || bn.Contains("stream") || bn.Contains("ocean") || bn.Contains("water")) continue;

            riverbedY = bh.point.y;
            return true;
        }

        riverbedY = waterSurfaceY - 0.75f;
        return true;
    }

    // --- 2-Hit Combat & Defeat System ---

    public void TakeHit()
    {
        if (isDead) return;

        currentHits++;
        if (currentHits < hitsToDie)
        {
            // First Hit: Startle, panic flee along the river channel
            TriggerFlee(4.5f);
            StartCoroutine(HitSquashRoutine());

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"Hit Fish! ({currentHits}/{hitsToDie} Hits) - Hit once more to defeat it!", 1.8f);
            }
        }
        else
        {
            // Second Hit: Defeated! Rolls onto side and floats up to surface
            DieAndFloat();
        }
    }

    private void DieAndFloat()
    {
        isDead = true;
        isFleeing = false;

        StartCoroutine(HitSquashRoutine());

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt("Fish Defeated! Floating on the river surface. Press [E] to Pick Up!", 3.2f);
        }
    }

    private IEnumerator HitSquashRoutine()
    {
        Vector3 orig = transform.localScale;
        transform.localScale = new Vector3(orig.x * 1.25f, orig.y * 0.75f, orig.z * 1.25f);
        float t = 0f;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(transform.localScale, orig, t / 0.15f);
            yield return null;
        }
        transform.localScale = orig;
    }

    // --- IInteractable Implementation ([E] Pickup System) ---

    public string GetInteractionPrompt()
    {
        if (isDead)
        {
            string nameStr = fishItemData != null ? fishItemData.itemName : "Clean Fish";
            return $"🐟 Press [E] to Pick Up Fish (+{meatYield} {nameStr})";
        }
        return $"🐟 Hit fish to defeat ({hitsToDie - currentHits} hits needed)";
    }

    public void OnInteract(GameObject playerObj)
    {
        if (!isDead)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"🐟 Fish is too slippery to grab alive! Punch or strike it ({hitsToDie - currentHits} more hits).", 2.2f);
            }
            TriggerFlee(3.5f);
            return;
        }

        CollectFish();
    }

    public void CollectFish()
    {
        bool corrupted = nightMutation != null && nightMutation.isNightMutated && !PlayerCombat.IsLocalPlayerHoldingPurifyingKnife();
        ItemData yieldItem = corrupted
            ? (MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Corrupted) ?? fishItemData)
            : (MeatDataHelper.GetMeatItem(MeatSpecies.Fish, MeatState.Raw) ?? fishItemData);

        if (Inventory.Instance != null && yieldItem != null)
        {
            int added = Inventory.Instance.AddItemReturningAdded(yieldItem, meatYield);
            if (added <= 0)
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("⚠️ Inventory Full! Clear space to pick up the fish.", 1.8f);
                }
                return;
            }
        }

        if (UIManager.Instance != null)
        {
            string nameStr = yieldItem != null ? yieldItem.itemName : "Raw Fish";
            UIManager.Instance.ShowTemporaryPrompt($"🐟 Picked Up {nameStr} (+{meatYield})", 2.5f);
        }

        if (spawner != null)
        {
            spawner.OnFishCaught(this);
        }

        Destroy(gameObject);
    }
}
