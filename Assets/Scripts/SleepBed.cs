using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Interactive Bed / Shelter resting point for Ashbound:
/// - Offline Solo: Instantly rests until morning (06:00 ClearDay).
/// - Online Co-op: Casts/toggles a unanimous sleep vote via NetworkWorldState (X/Y ready).
/// - Safety Guard: Blocks sleep with a warning if any hostile or night-mutated creature is within dangerRadius.
/// </summary>
public class SleepBed : MonoBehaviour, IInteractable
{
    [Header("Safety Check")]
    public float dangerRadius = 24f;

    private static bool listenerRegistered = false;
    private static bool localVotedSleep = false;

    private BuildableStructure buildable;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterMorningListener()
    {
        if (listenerRegistered) return;
        listenerRegistered = true;
        localVotedSleep = false;

        DayNightCycle.OnSleptUntilMorning += HandleMorningSlept;
        DayNightCycle.OnPhaseChanged += HandlePhaseChanged;
    }

    private static void HandlePhaseChanged(TimePhase phase)
    {
        if (phase == TimePhase.ClearDay)
        {
            localVotedSleep = false;
        }
    }

    private static void HandleMorningSlept()
    {
        localVotedSleep = false;

        PlayerStats ps = PlayerStats.LocalPlayer;
        if (ps != null && ps.lifeState != PlayerLifeState.Dead)
        {
            ps.currentStamina = ps.maxStamina;
            ps.currentHealth = Mathf.Min(ps.maxHealth, ps.currentHealth + 35f);
            ps.currentHunger = Mathf.Max(8f, ps.currentHunger - 6f);
        }

        int dayNum = DayNightCycle.Instance != null ? DayNightCycle.Instance.currentDay : 1;
        UIManager.Instance?.ShowTemporaryPrompt($"☀️ Slept until morning! Day {dayNum} begins (+35 HP, Full Stamina).", 3.0f);
    }

    private void Awake()
    {
        buildable = GetComponent<BuildableStructure>();
        RegisterMorningListener();
    }

    public string GetInteractionPrompt()
    {
        if (buildable != null && !buildable.isCompleted) return "";

        if (DayNightCycle.Instance != null && !DayNightCycle.Instance.CanSleepNow)
        {
            return "🛏️ Bed (Can sleep at Dusk / Night)";
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkWorldState.Instance != null)
        {
            int ready = NetworkWorldState.Instance.SyncedSleepingPlayers.Value;
            int total = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsList.Count);
            return localVotedSleep
                ? $"🛏️ [E] Cancel Sleep Vote ({ready}/{total} Ready)"
                : $"🛏️ [E] Vote to Sleep Until Morning ({ready}/{total} Ready)";
        }

        return "🛏️ [E] Sleep Until Morning";
    }

    public void OnInteract(GameObject interactor)
    {
        if (buildable != null && !buildable.isCompleted) return;

        if (DayNightCycle.Instance == null || !DayNightCycle.Instance.CanSleepNow)
        {
            UIManager.Instance?.ShowTemporaryPrompt("☀️ You can only sleep at Sunset or Night!", 2.2f);
            return;
        }

        if (HasNearbyThreat(interactor != null ? interactor.transform.position : transform.position, out string threatName, out float dist))
        {
            // Cancel vote if a threat walks in
            if (localVotedSleep && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkWorldState.Instance != null)
            {
                localVotedSleep = false;
                NetworkWorldState.Instance.ToggleSleepVoteServerRpc(NetworkManager.Singleton.LocalClientId, false);
            }

            UIManager.Instance?.ShowTemporaryPrompt($"⚠️ You cannot sleep — {threatName} is nearby ({dist:F0}m)!", 2.8f);
            return;
        }

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening && NetworkWorldState.Instance != null)
        {
            localVotedSleep = !localVotedSleep;
            NetworkWorldState.Instance.ToggleSleepVoteServerRpc(NetworkManager.Singleton.LocalClientId, localVotedSleep);

            int ready = NetworkWorldState.Instance.SyncedSleepingPlayers.Value;
            int total = Mathf.Max(1, NetworkManager.Singleton.ConnectedClientsList.Count);
            if (localVotedSleep)
            {
                UIManager.Instance?.ShowTemporaryPrompt($"🛏️ Ready to sleep ({Mathf.Min(total, ready + 1)}/{total} players)...", 2.4f);
            }
            else
            {
                UIManager.Instance?.ShowTemporaryPrompt("🛏️ Cancelled sleep vote.", 1.6f);
            }
            return;
        }

        // Offline Solo Mode -> immediate sleep to morning
        DayNightCycle.Instance.AdvanceToMorning();
    }

    private bool HasNearbyThreat(Vector3 origin, out string threatName, out float closestDist)
    {
        threatName = "Creature";
        closestDist = float.MaxValue;
        bool found = false;

        MonsterAI[] monsters = FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude);
        for (int i = 0; i < monsters.Length; i++)
        {
            MonsterAI m = monsters[i];
            if (m == null || m.CurrentState == CreatureBehaviorState.Dead) continue;
            float d = Vector3.Distance(origin, m.transform.position);
            if (d <= dangerRadius && d < closestDist)
            {
                closestDist = d;
                threatName = m.isMutated ? "Mutated Monster" : m.gameObject.name;
                found = true;
            }
        }

        for (int i = 0; i < WildPredatorAI.AllPredators.Count; i++)
        {
            WildPredatorAI p = WildPredatorAI.AllPredators[i];
            if (p == null || p.isDead) continue;
            float d = Vector3.Distance(origin, p.transform.position);
            if (d <= dangerRadius && d < closestDist && p.IsAggressive)
            {
                closestDist = d;
                threatName = p.species.ToString();
                found = true;
            }
        }

        for (int i = 0; i < BiomeHazardCreatureAI.AllBiomeCreatures.Count; i++)
        {
            BiomeHazardCreatureAI bc = BiomeHazardCreatureAI.AllBiomeCreatures[i];
            if (bc == null || bc.isDead) continue;
            float d = Vector3.Distance(origin, bc.transform.position);
            if (d <= dangerRadius && d < closestDist && bc.IsAggressive)
            {
                closestDist = d;
                threatName = bc.kind.ToString();
                found = true;
            }
        }

        for (int i = 0; i < CaveMonsterAI.AllCaveMonsters.Count; i++)
        {
            CaveMonsterAI cm = CaveMonsterAI.AllCaveMonsters[i];
            if (cm == null || cm.isDead) continue;
            float d = Vector3.Distance(origin, cm.transform.position);
            if (d <= dangerRadius && d < closestDist)
            {
                closestDist = d;
                threatName = cm.monsterTitle;
                found = true;
            }
        }

        NightMutationController[] mutatedList = FindObjectsByType<NightMutationController>(FindObjectsInactive.Exclude);
        for (int i = 0; i < mutatedList.Length; i++)
        {
            NightMutationController nm = mutatedList[i];
            if (nm == null || !nm.isNightMutated) continue;
            float d = Vector3.Distance(origin, nm.transform.position);
            if (d <= dangerRadius && d < closestDist)
            {
                closestDist = d;
                threatName = "Night-Mutated Creature";
                found = true;
            }
        }

        return found;
    }
}
