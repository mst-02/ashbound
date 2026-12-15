using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Unified world drop, ground snapping, and death-bag spawner for Ashbound.
/// Eliminates duplicated RaycastAll logic and prevents drops from:
/// - Snapping onto trees, rocks, chickens, monsters, fish, players, or other pickups
/// - Sinking into deep ocean water
/// - Stacking at the exact same pixel
/// </summary>
public static class WorldDropHelper
{
    public const float SeaLevelY = 0.25f;

    public static bool IsWaterCollider(Collider col)
    {
        if (col == null) return false;
        string n = col.name.ToLowerInvariant();
        if (n.Contains("ocean") || n.Contains("water_plane") || n.Contains("waterhazard") || n.Contains("river") || n.Contains("stream"))
            return true;
        int waterLayer = LayerMask.NameToLayer("Water");
        return waterLayer >= 0 && col.gameObject.layer == waterLayer;
    }

    public static bool IsIgnoredDropCollider(Collider col, Transform selfRoot)
    {
        if (col == null || col.isTrigger) return true;
        if (selfRoot != null && col.transform.root == selfRoot) return true;
        if (IsWaterCollider(col)) return true;

        if (col.GetComponentInParent<PickaxeCaveSeal>() != null || col.GetComponentInParent<ShovelDiggableCaveEntrance>() != null ||
            col.GetComponentInParent<CaveSqueezePassage>() != null) return true;
        if (col.GetComponentInParent<TreeGathering>() != null) return true;
        if (col.GetComponentInParent<StoneGathering>() != null) return true;
        if (col.GetComponentInParent<BerryBush>() != null) return true;
        if (col.GetComponentInParent<FallenHollowLog>() != null) return true;
        if (col.GetComponentInParent<EscapeShipWreckSite>() != null || col.GetComponentInParent<SailorIntroNote>() != null || col.GetComponentInParent<WreckChestInteractable>() != null)
            return true;
        if (col.GetComponentInParent<Campfire>() != null || col.GetComponentInParent<CraftingStation>() != null || col.GetComponentInParent<SleepBed>() != null)
            return true;
        if (col.GetComponentInParent<ChickenAI>() != null) return true;
        if (col.GetComponentInParent<FarmAnimalAI>() != null) return true;
        if (col.GetComponentInParent<WildPredatorAI>() != null) return true;
        if (col.GetComponentInParent<BiomeBirdAI>() != null) return true;
        if (col.GetComponentInParent<BiomeHazardCreatureAI>() != null) return true;
        if (col.GetComponentInParent<CaveMonsterAI>() != null) return true;
        if (col.GetComponentInParent<MountAI>() != null) return true;
        if (col.GetComponentInParent<MonsterAI>() != null) return true;
        if (col.GetComponentInParent<Fish>() != null) return true;
        if (col.GetComponentInParent<WorldPickup>() != null) return true;
        if (col.GetComponentInParent<DeathLootBag>() != null) return true;
        if (col.CompareTag("Player") || col.GetComponentInParent<PlayerMovement>() != null || col.GetComponentInParent<CharacterController>() != null)
            return true;

        string cName = col.name.ToLowerInvariant();
        string rootName = col.transform.root.name.ToLowerInvariant();
        if (cName.Contains("tree") || rootName.Contains("tree") || cName.Contains("leaves") || cName.Contains("branch") ||
            cName.Contains("rock") || cName.Contains("boulder") || cName.Contains("stone") || cName.Contains("bush") ||
            cName.Contains("wreck") || cName.Contains("hull") || cName.Contains("crate") || cName.Contains("chest") ||
            cName.Contains("barrel") || cName.Contains("sailor") || cName.Contains("fence") || cName.Contains("wall") ||
            cName.Contains("campfire") || cName.Contains("cragmound") || cName.Contains("boulderarch") || cName.Contains("hillside_collar"))
            return true;

        return false;
    }

    public static bool TrySampleAnimalGround(Vector3 pos, Transform selfRoot, out float groundY)
    {
        groundY = pos.y;
        Vector3 start = new Vector3(pos.x, pos.y + 3.2f, pos.z);
        RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, 28f, ~0, QueryTriggerInteraction.Ignore);
        float bestY = float.MinValue;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            var h = hits[i];
            if (IsIgnoredDropCollider(h.collider, selfRoot)) continue;
            if (h.point.y > bestY)
            {
                bestY = h.point.y;
                groundY = h.point.y;
                found = true;
            }
        }
        if (found) return true;

        if (TrySampleSolidGround(new Vector3(pos.x, Mathf.Max(pos.y, 120f), pos.z), selfRoot, out Vector3 fallbackPt))
        {
            groundY = fallbackPt.y;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Shared solid obstacle blocking & wall-slide for all island animals (prevents passing through boulders, trees, walls, or cliffs).
    /// </summary>
    public static Vector3 ResolveAnimalObstacleSlide(Vector3 currentPos, Vector3 desiredPos, float radius, Transform selfRoot)
    {
        Vector3 delta = desiredPos - currentPos;
        delta.y = 0f;
        float dist = delta.magnitude;
        if (dist < 0.001f) return desiredPos;
        Vector3 moveDir = delta / dist;

        Vector3 probeCenter = currentPos + Vector3.up * Mathf.Max(0.55f, radius * 0.9f);
        RaycastHit[] hits = Physics.SphereCastAll(probeCenter, Mathf.Max(0.28f, radius * 0.85f), moveDir, dist + 0.12f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (selfRoot != null && c.transform.root == selfRoot) continue;
            if (IsWaterCollider(c) || c is TerrainCollider) continue;
            if (hits[i].normal.y >= 0.55f) continue; // Walkable slope/terrain
            if (c.GetComponentInParent<ChickenAI>() != null || c.GetComponentInParent<FarmAnimalAI>() != null ||
                c.GetComponentInParent<WildPredatorAI>() != null || c.GetComponentInParent<MountAI>() != null ||
                c.GetComponentInParent<MissingBiomeCreatureAI>() != null ||
                c.GetComponentInParent<WorldPickup>() != null || c.GetComponentInParent<PlayerMovement>() != null) continue;

            string n = c.gameObject.name.ToLowerInvariant();
            if (n.Contains("terrain") || n.Contains("landscape") || n.Contains("ground") || n.Contains("floor") || n.Contains("island")) continue;

            float allowed = Mathf.Max(0f, hits[i].distance - 0.05f);
            Vector3 flatNormal = new Vector3(hits[i].normal.x, 0f, hits[i].normal.z);
            if (flatNormal.sqrMagnitude > 0.001f)
            {
                flatNormal.Normalize();
                Vector3 slide = Vector3.ProjectOnPlane(delta - moveDir * allowed, flatNormal);
                return new Vector3(currentPos.x + moveDir.x * allowed + slide.x, desiredPos.y, currentPos.z + moveDir.z * allowed + slide.z);
            }
            return new Vector3(currentPos.x + moveDir.x * allowed, desiredPos.y, currentPos.z + moveDir.z * allowed);
        }
        return desiredPos;
    }

    public static bool TrySampleSolidGround(Vector3 xzOrigin, Transform selfRoot, out Vector3 groundPoint)
    {
        groundPoint = xzOrigin;

        // Detect interior cave/building ceiling overhead so drops & snaps never teleport up onto the roof!
        bool underRoof = HasOverheadRoof(xzOrigin, selfRoot);
        float upOffset = underRoof ? 1.15f : 8f;
        Vector3 rayStart = new Vector3(xzOrigin.x, xzOrigin.y + upOffset, xzOrigin.z);
        RaycastHit[] hits = Physics.RaycastAll(rayStart, Vector3.down, underRoof ? 24f : 195f, ~0, QueryTriggerInteraction.Ignore);

        float bestY = float.MinValue;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            var hit = hits[i];
            if (IsIgnoredDropCollider(hit.collider, selfRoot)) continue;
            if (underRoof && hit.point.y > xzOrigin.y + 1.25f) continue;
            string low = hit.collider.gameObject.name.ToLowerInvariant();
            if (underRoof && (low.Contains("roof") || low.Contains("ceiling") || low.Contains("stalactite") || low.Contains("lintel"))) continue;
            if (hit.point.y > bestY)
            {
                bestY = hit.point.y;
                groundPoint = hit.point;
                found = true;
            }
        }

        return found;
    }

    private static bool HasOverheadRoof(Vector3 pos, Transform selfRoot)
    {
        RaycastHit[] upHits = Physics.RaycastAll(pos + Vector3.up * 0.35f, Vector3.up, 22f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < upHits.Length; i++)
        {
            Collider c = upHits[i].collider;
            if (c == null || c.isTrigger) continue;
            if (selfRoot != null && c.transform.root == selfRoot) continue;
            if (IsWaterCollider(c)) continue;
            string ln = c.gameObject.name.ToLowerInvariant();
            if (ln.Contains("tree") || ln.Contains("leaves") || ln.Contains("branch") || ln.Contains("pickup") || ln.Contains("drop")) continue;
            if (c.GetComponentInParent<TreeGathering>() != null ||
                c.GetComponentInParent<PickaxeCaveSeal>() != null ||
                c.GetComponentInParent<ShovelDiggableCaveEntrance>() != null ||
                c.GetComponentInParent<PlayerMovement>() != null ||
                c.GetComponentInParent<MountAI>() != null ||
                c.GetComponentInParent<FarmAnimalAI>() != null ||
                c.GetComponentInParent<ChickenAI>() != null ||
                c.GetComponentInParent<MonsterAI>() != null ||
                c.GetComponentInParent<WildPredatorAI>() != null ||
                c.GetComponentInParent<BiomeHazardCreatureAI>() != null ||
                c.GetComponentInParent<MissingBiomeCreatureAI>() != null ||
                c.GetComponentInParent<CaveMonsterAI>() != null ||
                c.GetComponentInParent<WorldPickup>() != null ||
                c.GetComponentInParent<LighterWorldPickup>() != null) continue;
            return true;
        }
        return false;
    }

    public static void SnapTransformToGround(Transform target, float yOffset = 0.03f)
    {
        if (target == null) return;

        Collider[] ownCols = target.GetComponentsInChildren<Collider>(true);
        bool[] prevStates = new bool[ownCols.Length];
        for (int i = 0; i < ownCols.Length; i++)
        {
            prevStates[i] = ownCols[i].enabled;
            ownCols[i].enabled = false;
        }

        // Measure visual bottom relative to pivot so objects rest flush atop soil (never floating or sunken!)
        float pivotToBottom = 0f;
        Renderer[] rends = target.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds combined = rends[0].bounds;
            for (int r = 1; r < rends.Length; r++)
            {
                if (rends[r] != null && !(rends[r] is ParticleSystemRenderer))
                    combined.Encapsulate(rends[r].bounds);
            }
            pivotToBottom = Mathf.Clamp(target.position.y - combined.min.y, 0f, 0.75f);
        }

        if (TrySampleSolidGround(target.position, target.root, out Vector3 ground))
        {
            target.position = new Vector3(target.position.x, ground.y + pivotToBottom + yOffset, target.position.z);
        }

        for (int i = 0; i < ownCols.Length; i++)
        {
            if (ownCols[i] != null) ownCols[i].enabled = prevStates[i];
        }
    }

    public static Vector3 ResolveNonOverlappingDropSpot(Vector3 origin, float minSpacing = 0.72f, Vector3? safeLandOrigin = null)
    {
        Vector3 best = origin;
        const float goldenAngle = 2.3999632f;

        for (int attempt = 0; attempt < 18; attempt++)
        {
            float rad = attempt == 0 ? 0.35f : (minSpacing * (0.85f + 0.42f * Mathf.Sqrt(attempt)));
            float ang = attempt * goldenAngle + Random.Range(-0.25f, 0.25f);
            Vector3 probeXZ = new Vector3(origin.x + Mathf.Cos(ang) * rad, origin.y, origin.z + Mathf.Sin(ang) * rad);

            Vector3 resolved = probeXZ;
            bool onGround = false;
            if (TrySampleSolidGround(probeXZ, null, out Vector3 ground))
            {
                if (ground.y < SeaLevelY && safeLandOrigin.HasValue)
                {
                    Vector3 nearSafe = safeLandOrigin.Value + new Vector3(Mathf.Cos(ang) * 0.65f, 0.3f, Mathf.Sin(ang) * 0.65f);
                    resolved = TrySampleSolidGround(nearSafe, null, out Vector3 sg) ? sg + Vector3.up * 0.04f : safeLandOrigin.Value;
                    onGround = true;
                }
                else if (ground.y >= SeaLevelY || SeamlessCaveSystem.IsInsideSubterraneanCave(ground))
                {
                    resolved = ground + Vector3.up * 0.04f;
                    onGround = true;
                }
            }
            if (!onGround) continue;

            bool tooClose = false;
            for (int i = 0; i < WorldPickup.AllPickups.Count; i++)
            {
                WorldPickup wp = WorldPickup.AllPickups[i];
                if (wp == null) continue;
                Vector3 wpPos = wp.transform.position;
                float dx = wpPos.x - resolved.x;
                float dz = wpPos.z - resolved.z;
                if ((dx * dx + dz * dz) < (minSpacing * minSpacing) && Mathf.Abs(wpPos.y - resolved.y) < 1.5f)
                {
                    tooClose = true;
                    break;
                }
            }
            if (!tooClose) return resolved;
            best = resolved;
        }
        return best;
    }

    public static GameObject SpawnDrop(ItemData item, int amount, Vector3 origin, float scatterRadius = 0.65f, Vector3? safeLandOrigin = null)
    {
        if (item == null || amount <= 0) return null;

        float spacing = Mathf.Clamp(scatterRadius, 0.58f, 1.05f);
        Vector3 candidate = ResolveNonOverlappingDropSpot(origin, spacing, safeLandOrigin);

        GameObject prefab = item.worldDropPrefab;
        if (prefab == null && !string.IsNullOrEmpty(item.itemId))
        {
            prefab = AshboundAssetRegistry.GetPrefab($"Drop_{item.itemId}_Prefab")
                  ?? AshboundAssetRegistry.GetPrefab(item.itemId);
        }

        GameObject dropObj;
        Quaternion rot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        if (prefab != null)
        {
            dropObj = Object.Instantiate(prefab, candidate, rot);
        }
        else
        {
            dropObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dropObj.transform.SetPositionAndRotation(candidate, rot);
            dropObj.transform.localScale = Vector3.one * 0.28f;
            var rend = dropObj.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                m.color = new Color(0.75f, 0.55f, 0.35f);
                rend.sharedMaterial = m;
            }
        }

        dropObj.name = $"Drop_{item.itemName}";

        WorldPickup wp = dropObj.GetComponent<WorldPickup>();
        if (wp == null) wp = dropObj.AddComponent<WorldPickup>();
        wp.itemData = item;
        wp.amount = amount;
        wp.enableAutoPickup = false;

        SnapTransformToGround(dropObj.transform, 0.02f);
        return dropObj;
    }

    public static DeathLootBag SpawnDeathLootBag(Vector3 deathPosition, Inventory inventory)
    {
        if (inventory == null) return null;

        List<InventorySlot> lostItems = inventory.ExtractAllItemsForDeathDrop();
        if (lostItems == null || lostItems.Count == 0) return null;

        Vector3 spawnPos = deathPosition + Vector3.up * 0.25f;
        if (TrySampleSolidGround(deathPosition, null, out Vector3 ground) && ground.y >= SeaLevelY)
        {
            spawnPos = ground + Vector3.up * 0.05f;
        }

        GameObject bagGo = new GameObject("Player_DeathLootBag");
        bagGo.transform.position = spawnPos;

        GameObject bagPrefab = AshboundAssetRegistry.GetPrefab("DeathLootBag_Prefab");
        if (bagPrefab != null)
        {
            GameObject vis = Object.Instantiate(bagPrefab, bagGo.transform);
            vis.name = "BagVisual";
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localScale = Vector3.one * 1.25f;
        }
        else
        {
            // Fallback weathered crate/satchel marker
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "BagVisual";
            body.transform.SetParent(bagGo.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            body.transform.localScale = new Vector3(0.55f, 0.40f, 0.42f);
            var bodyCol = body.GetComponent<Collider>();
            if (bodyCol != null) Object.Destroy(bodyCol);

            var rend = body.GetComponent<Renderer>();
            if (rend != null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                Material m = new Material(s);
                m.color = new Color(0.42f, 0.24f, 0.14f);
                rend.sharedMaterial = m;
            }
        }

        SphereCollider trigger = bagGo.AddComponent<SphereCollider>();
        trigger.radius = 0.85f;
        trigger.isTrigger = true;

        DeathLootBag bag = bagGo.AddComponent<DeathLootBag>();
        bag.Initialize(lostItems);
        SnapTransformToGround(bagGo.transform, 0.02f);
        return bag;
    }
}
