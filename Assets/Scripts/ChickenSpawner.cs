using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages chicken population across the island:
/// - Maintains active flock of chickens (both Chicken 1 and Chicken 2).
/// - Places them naturally on grassy island pastures.
/// - Handles graceful respawning so the player always has a sustainable source of food/meat.
/// </summary>
public class ChickenSpawner : MonoBehaviour
{
    public static ChickenSpawner Instance { get; private set; }

    [Header("Chicken Population Tuning")]
    public int targetChickenCount = 10;
    public float respawnInterval = 75f;

    [Header("Assets & Data")]
    public ItemData meatItem;

    [Header("Hierarchy")]
    public Transform chickenContainer;

    private List<ChickenAI> activeChickens = new List<ChickenAI>();
    private float respawnTimer = 0f;

    // Flocks spread widely across Central, North-Central, Eastern, and Southern clearings — far from Western Spawn Cove (-96, 116)!
    private static readonly Vector2[] pastureAnchors = new Vector2[]
    {
        new Vector2(36f, 114f),
        new Vector2(92f, 112f),
        new Vector2(-10f, 84f),
        new Vector2(44f, 78f),
        new Vector2(86f, 84f),
        new Vector2(8f, 44f),
        new Vector2(72f, 52f),
        new Vector2(-18f, 24f),
        new Vector2(38f, 22f),
        new Vector2(88f, 34f)
    };

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    void Start()
    {
        EnsureContainer();
        EnsureMeatItem();
        InitialPopulation();
    }

    void Update()
    {
        activeChickens.RemoveAll(c => c == null || c.isDead);

        if (activeChickens.Count < targetChickenCount)
        {
            respawnTimer += Time.deltaTime;
            if (respawnTimer >= respawnInterval)
            {
                respawnTimer = 0f;
                SpawnOneChicken(activeChickens.Count % 2 == 0);
            }
        }
        else
        {
            respawnTimer = 0f;
        }
    }

    private void EnsureContainer()
    {
        if (chickenContainer == null)
        {
            GameObject cc = GameObject.Find("--- CHICKENS CONTAINER ---");
            if (cc != null) chickenContainer = cc.transform;
            else
            {
                cc = new GameObject("--- CHICKENS CONTAINER ---");
                chickenContainer = cc.transform;
            }
        }
    }

    private void EnsureMeatItem()
    {
        if (meatItem == null || meatItem.itemId == "clean_meat")
        {
            meatItem = MeatDataHelper.GetMeatItem(MeatSpecies.Poultry, MeatState.Raw);
        }
    }

    private static readonly Vector2 StartCampXZ = new Vector2(-96f, 116f);

    private void InitialPopulation()
    {
        EnsureContainer();
        EnsureMeatItem();

        // Scan existing pre-baked chickens in container and relocate any clustered inside Spawn Camp (< 52m of -96,116) or River
        if (chickenContainer != null && chickenContainer.childCount > 0)
        {
            activeChickens.Clear();
            int pastureIdx = 0;
            for (int i = 0; i < chickenContainer.childCount; i++)
            {
                ChickenAI existing = chickenContainer.GetChild(i).GetComponent<ChickenAI>();
                if (existing == null || existing.isDead) continue;

                Vector3 p = existing.transform.position;
                bool tooCloseToSpawn = Vector2.Distance(new Vector2(p.x, p.z), StartCampXZ) < 52f;
                bool inRiver = Fish.SampleRiverVoid(p, out _, out _);
                if (tooCloseToSpawn || inRiver)
                {
                    for (int tryIdx = 0; tryIdx < pastureAnchors.Length; tryIdx++)
                    {
                        Vector2 cand = pastureAnchors[(pastureIdx + tryIdx) % pastureAnchors.Length] + Random.insideUnitCircle * 5.0f;
                        if (Vector2.Distance(cand, StartCampXZ) < 52f) continue;
                        Vector3 probe = new Vector3(cand.x, 120f, cand.y);
                        if (WorldDropHelper.TrySampleAnimalGround(probe, null, out float gy) && gy >= 1.2f && gy <= 15.5f &&
                            !Fish.SampleRiverVoid(new Vector3(cand.x, gy, cand.y), out _, out _))
                        {
                            existing.transform.position = new Vector3(cand.x, gy, cand.y);
                            pastureIdx++;
                            break;
                        }
                    }
                }
                activeChickens.Add(existing);
            }
        }

        int index = 0;
        while (activeChickens.Count < targetChickenCount && index < pastureAnchors.Length)
        {
            bool useChicken2 = (index % 2 == 0);
            SpawnOneChicken(useChicken2, pastureAnchors[index % pastureAnchors.Length]);
            index++;
        }

        Debug.Log($"[ChickenSpawner] Initialized {activeChickens.Count} chickens across island pastures.");
    }

    public bool SpawnOneChicken(bool useChicken2, Vector2? preferredXZ = null)
    {
        EnsureContainer();
        EnsureMeatItem();

        Vector2 xz = preferredXZ.HasValue ? preferredXZ.Value : pastureAnchors[Random.Range(0, pastureAnchors.Length)];
        xz += Random.insideUnitCircle * 5.5f;
        if (Vector2.Distance(xz, StartCampXZ) < 52f) return false;

        // Sample strictly true terrain surface (ignore trees, rocks, bushes, boats, crates)
        if (!WorldDropHelper.TrySampleAnimalGround(new Vector3(xz.x, 120f, xz.y), null, out float gy) || gy < 0.85f || gy > 16.0f)
        {
            return false;
        }
        Vector3 spawnPoint = new Vector3(xz.x, gy, xz.y);
        if (Fish.SampleRiverVoid(spawnPoint, out _, out _)) return false;

        for (int i = 0; i < activeChickens.Count; i++)
        {
            if (activeChickens[i] != null && Vector3.Distance(spawnPoint, activeChickens[i].transform.position) < 9f)
            {
                return false;
            }
        }

        // Try load prefab first
        string prefabKey = useChicken2 ? "Chicken_Prefab2" : "Chicken_Prefab1";
        GameObject prefabObj = AshboundAssetRegistry.GetPrefab(prefabKey);

        GameObject chickenObj = null;
        if (prefabObj != null)
        {
            chickenObj = Instantiate(prefabObj, chickenContainer);
        }
        else
        {
            // Procedural Assembly from FBX model
            string modelKey = useChicken2 ? "chicken 2" : "chicken1";
            GameObject fbx = AshboundAssetRegistry.GetPrefab(modelKey);
            if (fbx == null)
            {
                Debug.LogWarning($"[ChickenSpawner] Neither prefab nor FBX found for {modelKey}!");
                return false;
            }

            chickenObj = new GameObject(useChicken2 ? "Chicken_2" : "Chicken_1");
            chickenObj.transform.SetParent(chickenContainer, false);

            GameObject visual = Instantiate(fbx, chickenObj.transform);
            visual.name = "VisualModel";
            visual.transform.localPosition = useChicken2 ? new Vector3(0f, 0.38f, 0f) : new Vector3(0f, 0.325f, 0f);
            visual.transform.localRotation = useChicken2 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(80f, 0f, 180f);
            visual.transform.localScale = useChicken2 ? new Vector3(0.40f, 0.40f, 0.40f) : new Vector3(9.0f, 9.0f, 9.0f);

            // Strip any mesh colliders from imported model
            Collider[] childCols = visual.GetComponentsInChildren<Collider>(true);
            foreach (var c in childCols) Destroy(c);

            // Assign materials
            ApplyChickenMaterials(visual, useChicken2);

            // Add Collider
            CapsuleCollider col = chickenObj.AddComponent<CapsuleCollider>();
            col.radius = useChicken2 ? 0.35f : 0.30f;
            col.height = useChicken2 ? 0.76f : 0.75f;
            col.center = new Vector3(0f, 0.38f, 0f);

            // Add ChickenAI
            ChickenAI ai = chickenObj.AddComponent<ChickenAI>();
            ai.chickenName = useChicken2 ? "Chicken (Plump)" : "Chicken (Spotted)";
            ai.maxHits = 3;
            ai.walkSpeed = 1.5f;
            ai.fleeSpeed = 4.2f;
            ai.visualModel = visual.transform;
            ai.meatItem = meatItem;
            ai.meatQuantity = 1;
            string eggDropKey = useChicken2 ? "WhiteEgg_Drop" : "BrownEgg_Drop";
            ai.eggDropPrefab = AshboundAssetRegistry.GetPrefab(eggDropKey);
        }

        chickenObj.transform.position = spawnPoint;
        chickenObj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        ChickenAI chickenComp = chickenObj.GetComponent<ChickenAI>();
        if (chickenComp != null)
        {
            activeChickens.Add(chickenComp);
        }

        return true;
    }

    private void ApplyChickenMaterials(GameObject visual, bool useChicken2)
    {
        Material bodyMat = AshboundAssetRegistry.GetMaterial("Chicken_Body");
        Material brownMat = AshboundAssetRegistry.GetMaterial("Chicken_Brown");
        Material featherDarkMat = AshboundAssetRegistry.GetMaterial("Chicken_FeatherDark");
        Material redMat = AshboundAssetRegistry.GetMaterial("Chicken_Red");
        Material beakMat = AshboundAssetRegistry.GetMaterial("Chicken_Beak");
        Material feetMat = AshboundAssetRegistry.GetMaterial("Chicken_Feet");
        Material eyeMat = AshboundAssetRegistry.GetMaterial("Chicken_Eye");

        // Chicken 2 submesh order: [0]=Feet, [1]=Body, [2]=Comb, [3]=Beak, [4]=Eye
        // Chicken 1 submesh order: [0]=Body, [1]=Comb, [2]=Beak, [3]=Feet, [4]=Wings, [5]=Eye
        Material[] mats = useChicken2
            ? new Material[] { feetMat, bodyMat, redMat, beakMat, eyeMat }
            : new Material[] { brownMat, feetMat, redMat, featherDarkMat, brownMat, eyeMat };

        Renderer[] rends = visual.GetComponentsInChildren<Renderer>(true);
        foreach (var r in rends)
        {
            Material[] assigned = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < assigned.Length; i++)
            {
                assigned[i] = mats[Mathf.Min(i, mats.Length - 1)];
            }
            r.sharedMaterials = assigned;
        }
    }
}
