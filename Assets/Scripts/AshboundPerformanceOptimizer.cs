using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Runtime performance protector & active simulation bubble for Ashbound:
/// - Keeps an active radius circle around the local player (default 85m, tunable in Video Settings: 55m / 85m / 125m).
/// - Freezes distant creatures (AI, Animators, ProceduralAnimationRig) and culls distant grass tufts/shadows
///   without removing entities from static spawner lists (zero accidental over-spawning).
/// - Applies Character/Animal/Prop detail tier (Simple / Standard / High) and enforces FPS limiter cleanly.
/// </summary>
public class AshboundPerformanceOptimizer : MonoBehaviour
{
    public static AshboundPerformanceOptimizer Instance { get; private set; }

    private static Vector3 cachedPlayerPos;
    private static bool hasPlayerPos = false;
    private static float cachedActiveRadiusSq = 150f * 150f;

    private class TrackedCreature
    {
        public Transform root;
        public Animator anim;
        public ProceduralAnimationRig rig;
        public NightMutationController nightMut;
        public Renderer[] renderers;
        public bool wasFrozen;
        public bool wasCulled;
    }

    private readonly Dictionary<int, TrackedCreature> trackedCreatures = new Dictionary<int, TrackedCreature>();
    private readonly List<Transform> grassTufts = new List<Transform>();
    private bool grassCached = false;

    private float nextBubbleTick = 0f;
    private float nextPeriodicScan = 0f;
    private Fish[] cachedFish = System.Array.Empty<Fish>();
    private MonsterAI[] cachedMonsters = System.Array.Empty<MonsterAI>();
    private TreeGathering[] cachedTrees = System.Array.Empty<TreeGathering>();
    private StoneGathering[] cachedStones = System.Array.Empty<StoneGathering>();
    private Transform playerTf;

    public static void EnsureCreatedRuntime()
    {
        if (string.Equals(SceneManager.GetActiveScene().name, "MainMenu", System.StringComparison.OrdinalIgnoreCase))
            return;

        if (Instance != null) return;
        AshboundPerformanceOptimizer existing = FindAnyObjectByType<AshboundPerformanceOptimizer>();
        if (existing != null)
        {
            Instance = existing;
            return;
        }
        GameObject go = new GameObject("AshboundPerformanceOptimizer");
        go.AddComponent<AshboundPerformanceOptimizer>();
    }

    public static void NotifySettingsUpdated()
    {
        float r = AshboundInput.ActiveBubbleRadius;
        cachedActiveRadiusSq = r * r;
        if (Instance != null)
        {
            Instance.RefreshTreeAndStoneShadows();
            Instance.EvaluateActiveBubble();
        }
    }

    public static bool IsOutsideActiveBubble(Vector3 worldPos)
    {
        if (!hasPlayerPos || Instance == null) return false;
        float dx = worldPos.x - cachedPlayerPos.x;
        float dz = worldPos.z - cachedPlayerPos.z;
        return (dx * dx + dz * dz) > cachedActiveRadiusSq;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        AshboundInput.EnsureInitialized();
        float r = AshboundInput.ActiveBubbleRadius;
        cachedActiveRadiusSq = r * r;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            hasPlayerPos = false;
        }
    }

    private void Start()
    {
        AshboundInput.ApplyAudioAndVideoRuntime();
        ScanHeavyCollections();
        RefreshTreeAndStoneShadows();
    }

    private void Update()
    {
        if (playerTf == null && PlayerStats.LocalPlayer != null)
            playerTf = PlayerStats.LocalPlayer.transform;

        if (playerTf != null)
        {
            cachedPlayerPos = playerTf.position;
            hasPlayerPos = true;
        }
        else
        {
            hasPlayerPos = false;
            return;
        }

        if (Time.unscaledTime >= nextPeriodicScan)
        {
            nextPeriodicScan = Time.unscaledTime + 3.5f;
            ScanHeavyCollections();
        }

        if (Time.unscaledTime >= nextBubbleTick)
        {
            nextBubbleTick = Time.unscaledTime + 0.45f;
            EvaluateActiveBubble();
        }
    }

    private void ScanHeavyCollections()
    {
        cachedFish = FindObjectsByType<Fish>(FindObjectsInactive.Exclude);
        cachedMonsters = FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude);
        cachedTrees = FindObjectsByType<TreeGathering>(FindObjectsInactive.Exclude);
        cachedStones = FindObjectsByType<StoneGathering>(FindObjectsInactive.Exclude);

        if (!grassCached)
        {
            GameObject gc = GameObject.Find("--- GRASS CONTAINER ---");
            if (gc != null)
            {
                grassTufts.Clear();
                for (int i = 0; i < gc.transform.childCount; i++)
                {
                    Transform ch = gc.transform.GetChild(i);
                    if (ch != null) grassTufts.Add(ch);
                }
                grassCached = true;
            }
        }
    }

    private void RefreshTreeAndStoneShadows()
    {
        bool simpleDetail = AshboundInput.DetailLevel == 0 || AshboundInput.QualityTier == 0;
        ShadowCastingMode propShadow = simpleDetail ? ShadowCastingMode.Off : ShadowCastingMode.On;

        if (cachedTrees != null)
        {
            for (int i = 0; i < cachedTrees.Length; i++)
            {
                if (cachedTrees[i] == null) continue;
                foreach (Renderer r in cachedTrees[i].GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null) r.shadowCastingMode = propShadow;
                }
            }
        }
        if (cachedStones != null)
        {
            for (int i = 0; i < cachedStones.Length; i++)
            {
                if (cachedStones[i] == null) continue;
                foreach (Renderer r in cachedStones[i].GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null) r.shadowCastingMode = propShadow;
                }
            }
        }
    }

    private void EvaluateActiveBubble()
    {
        if (!hasPlayerPos) return;

        float activeR = AshboundInput.ActiveBubbleRadius;
        float activeRSq = activeR * activeR;
        cachedActiveRadiusSq = activeRSq;

        float cullR = activeR; // Hide distant non-essential entities cleanly beyond the active bubble (no frozen statues!)
        float cullRSq = cullR * cullR;
        bool simpleDetail = AshboundInput.DetailLevel == 0 || AshboundInput.QualityTier == 0;

        // Soft distance horizon fog starting inside the active radius edge so entities vanish softly into haze
        if (DayNightCycle.Instance == null || DayNightCycle.Instance.isDaytime)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = activeR * 0.72f;
            RenderSettings.fogEndDistance = activeR + 55f;
        }

        for (int i = 0; i < FarmAnimalAI.AllLivestock.Count; i++)
        {
            var a = FarmAnimalAI.AllLivestock[i];
            if (a != null) UpdateCreatureState(a.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < ChickenAI.AllChickens.Count; i++)
        {
            var c = ChickenAI.AllChickens[i];
            if (c != null) UpdateCreatureState(c.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            var p = WildPredatorAI.AllPredators[i];
            if (p != null) UpdateCreatureState(p.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < BiomeHazardCreatureAI.AllBiomeCreatures.Count; i++)
        {
            var bc = BiomeHazardCreatureAI.AllBiomeCreatures[i];
            if (bc != null) UpdateCreatureState(bc.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < BiomeBirdAI.AllBirds.Count; i++)
        {
            var b = BiomeBirdAI.AllBirds[i];
            if (b != null) UpdateCreatureState(b.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < MountAI.AllMounts.Count; i++)
        {
            var m = MountAI.AllMounts[i];
            if (m != null && !m.IsMounted) UpdateCreatureState(m.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        for (int i = 0; i < CaveMonsterAI.AllCaveMonsters.Count; i++)
        {
            var cm = CaveMonsterAI.AllCaveMonsters[i];
            if (cm != null) UpdateCreatureState(cm.gameObject, activeRSq, cullRSq, simpleDetail);
        }
        if (cachedFish != null)
        {
            for (int i = 0; i < cachedFish.Length; i++)
            {
                if (cachedFish[i] != null) UpdateCreatureState(cachedFish[i].gameObject, activeRSq, cullRSq, simpleDetail);
            }
        }
        if (cachedMonsters != null)
        {
            for (int i = 0; i < cachedMonsters.Length; i++)
            {
                if (cachedMonsters[i] != null) UpdateCreatureState(cachedMonsters[i].gameObject, activeRSq, cullRSq, simpleDetail);
            }
        }

        // Grass tufts outside active grass bubble are deactivated completely (stops InteractiveGrass.Update + rendering)
        float grassR = simpleDetail ? Mathf.Min(activeR * 0.65f, 42f) : Mathf.Min(activeR * 0.80f, 65f);
        float grassRSq = grassR * grassR;
        for (int i = 0; i < grassTufts.Count; i++)
        {
            Transform gt = grassTufts[i];
            if (gt == null) continue;
            float dx = gt.position.x - cachedPlayerPos.x;
            float dz = gt.position.z - cachedPlayerPos.z;
            bool inside = (dx * dx + dz * dz) <= grassRSq;
            if (gt.gameObject.activeSelf != inside)
            {
                gt.gameObject.SetActive(inside);
            }
        }
    }

    private void UpdateCreatureState(GameObject go, float activeRSq, float cullRSq, bool simpleDetail)
    {
        if (go == null) return;
        int id = go.GetInstanceID();
        if (!trackedCreatures.TryGetValue(id, out TrackedCreature tc))
        {
            tc = new TrackedCreature
            {
                root = go.transform,
                anim = go.GetComponentInChildren<Animator>(true),
                rig = go.GetComponent<ProceduralAnimationRig>(),
                nightMut = go.GetComponent<NightMutationController>(),
                renderers = go.GetComponentsInChildren<Renderer>(true),
                wasFrozen = false,
                wasCulled = false
            };
            trackedCreatures[id] = tc;
        }

        Vector3 p = tc.root.position;
        float dx = p.x - cachedPlayerPos.x;
        float dz = p.z - cachedPlayerPos.z;
        float dSq = dx * dx + dz * dz;

        bool shouldFreeze = dSq > activeRSq;
        bool shouldCull = dSq > cullRSq;

        if (shouldFreeze != tc.wasFrozen)
        {
            tc.wasFrozen = shouldFreeze;
            if (tc.anim != null) tc.anim.enabled = !shouldFreeze;
            if (tc.rig != null) tc.rig.enabled = !shouldFreeze;
            if (!shouldFreeze && tc.nightMut != null)
            {
                tc.nightMut.SyncWithCurrentCycle();
            }
        }

        if (shouldCull != tc.wasCulled || !shouldCull)
        {
            tc.wasCulled = shouldCull;
            ShadowCastingMode mode = (simpleDetail || shouldFreeze) ? ShadowCastingMode.Off : ShadowCastingMode.On;
            for (int i = 0; i < tc.renderers.Length; i++)
            {
                Renderer r = tc.renderers[i];
                if (r == null) continue;
                if (r.enabled == shouldCull) r.enabled = !shouldCull;
                if (!shouldCull && r.shadowCastingMode != mode) r.shadowCastingMode = mode;
            }
        }
    }
}
