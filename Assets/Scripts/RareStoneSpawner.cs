using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SpawnRegion
{
    public string regionName = "Cave Region";
    [Range(0f, 1f)]
    [Tooltip("Probability of a rare stone spawning in this region.")]
    public float spawnChance = 0.75f;
    public List<Transform> candidatePoints = new List<Transform>();
}

public class RareStoneSpawner : MonoBehaviour
{
    public static RareStoneSpawner Instance { get; private set; }

    [Header("4 Distinct Island Spawn Regions (GDD)")]
    public List<SpawnRegion> regions = new List<SpawnRegion>();

    [Header("Item & Visual Prefab")]
    public ItemData rareStoneItem;
    public GameObject rareStoneVisualPrefab;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        SpawnRareStonesAcrossRegions();
    }

    public void SpawnRareStonesAcrossRegions()
    {
        int spawnedCount = 0;

        for (int i = 0; i < regions.Count; i++)
        {
            SpawnRegion reg = regions[i];
            if (reg == null || reg.candidatePoints == null || reg.candidatePoints.Count == 0) continue;

            // Check probability per region
            if (Random.value <= reg.spawnChance)
            {
                // Choose a random point from candidate points in this region
                int randomIndex = Random.Range(0, reg.candidatePoints.Count);
                Transform spawnSpot = reg.candidatePoints[randomIndex];

                if (spawnSpot != null)
                {
                    SpawnRareStoneAt(spawnSpot.position);
                    spawnedCount++;
                    Debug.Log($"[RareStoneSpawner] Spawned Rare Revive Stone in {reg.regionName} at {spawnSpot.name}!");
                }
            }
            else
            {
                Debug.Log($"[RareStoneSpawner] Roll failed for {reg.regionName} (Chance: {reg.spawnChance * 100f:F0}%). No stone spawned here.");
            }
        }

        Debug.Log($"[RareStoneSpawner] Island distribution complete: {spawnedCount} Rare Stones generated across 4 regions.");
    }

    void SpawnRareStoneAt(Vector3 position)
    {
        GameObject stoneObj;

        if (rareStoneVisualPrefab != null)
        {
            stoneObj = Instantiate(rareStoneVisualPrefab, position, Quaternion.identity);
        }
        else
        {
            // Fallback primitive if prefab not created yet
            stoneObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            stoneObj.transform.position = position;
            stoneObj.transform.localScale = Vector3.one * 0.4f;

            Renderer r = stoneObj.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.2f, 0.9f, 1f); // Glowing cyan gemstone
        }

        stoneObj.name = "Rare Revive Stone";
        stoneObj.layer = LayerMask.NameToLayer("Interactable");

        WorldPickup pickup = stoneObj.GetComponent<WorldPickup>();
        if (pickup == null) pickup = stoneObj.AddComponent<WorldPickup>();
        pickup.itemData = rareStoneItem;
        pickup.amount = 1;
    }

    // --- Developer Context Menu Shortcuts ---
    [ContextMenu("Debug: Respawn Stones Across Regions")]
    public void DebugRespawnStones()
    {
        SpawnRareStonesAcrossRegions();
    }
}
