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

        // Offline Solo Mode -> smooth darkened sleep transition with fast-forward clock until morning!
        if (DayNightCycle.Instance.IsSleepingTransition) return;
        StartSoloSleepTransition();
    }

    private void StartSoloSleepTransition()
    {
        var canvasGo = new GameObject("Ashbound_SleepOverlay", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        Canvas c = canvasGo.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 950;
        var cs = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        cs.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);

        var bgGo = new GameObject("FadeBg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = new Color(0.02f, 0.03f, 0.06f, 0f);
        bgImg.raycastTarget = true;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var titleGo = new GameObject("SleepTitle", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        titleGo.transform.SetParent(canvasGo.transform, false);
        var tRt = titleGo.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 65f);
        tRt.sizeDelta = new Vector2(700f, 60f);
        var titleTxt = titleGo.GetComponent<UnityEngine.UI.Text>();
        titleTxt.font = font;
        titleTxt.fontSize = 32;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = new Color(0.96f, 0.85f, 0.48f, 0f);
        titleTxt.text = "RESTING UNTIL DAWN...";

        var clockGo = new GameObject("SleepClock", typeof(RectTransform), typeof(UnityEngine.UI.Text));
        clockGo.transform.SetParent(canvasGo.transform, false);
        var cRt = clockGo.GetComponent<RectTransform>();
        cRt.anchoredPosition = new Vector2(0f, 5f);
        cRt.sizeDelta = new Vector2(460f, 54f);
        var clockTxt = clockGo.GetComponent<UnityEngine.UI.Text>();
        clockTxt.font = font;
        clockTxt.fontSize = 40;
        clockTxt.fontStyle = FontStyle.Bold;
        clockTxt.alignment = TextAnchor.MiddleCenter;
        clockTxt.color = new Color(0.75f, 0.92f, 1f, 0f);
        clockTxt.text = "00:00";

        var barBg = new GameObject("BarBg", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        barBg.transform.SetParent(canvasGo.transform, false);
        var bbRt = barBg.GetComponent<RectTransform>();
        bbRt.anchoredPosition = new Vector2(0f, -52f);
        bbRt.sizeDelta = new Vector2(420f, 14f);
        var bbImg = barBg.GetComponent<UnityEngine.UI.Image>();
        bbImg.color = new Color(0.15f, 0.18f, 0.24f, 0f);

        var barFill = new GameObject("BarFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        barFill.transform.SetParent(barBg.transform, false);
        var bfRt = barFill.GetComponent<RectTransform>();
        bfRt.anchorMin = Vector2.zero; bfRt.anchorMax = new Vector2(0f, 1f);
        bfRt.pivot = new Vector2(0f, 0.5f);
        bfRt.offsetMin = Vector2.zero; bfRt.offsetMax = Vector2.zero;
        var bfImg = barFill.GetComponent<UnityEngine.UI.Image>();
        bfImg.color = new Color(0.95f, 0.72f, 0.24f, 0f);

        PlayerMovement pm = PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.GetComponent<PlayerMovement>() : null;
        if (pm != null) pm.enabled = false;

        DayNightCycle.Instance.BeginAnimatedSleepToMorning(4.5f,
            (progress, timeStr) =>
            {
                float fadeIn = Mathf.Clamp01(progress / 0.18f);
                float fadeOut = progress > 0.85f ? Mathf.Clamp01((1f - progress) / 0.15f) : 1f;
                float a = Mathf.Min(fadeIn, fadeOut);
                if (bgImg != null) bgImg.color = new Color(0.02f, 0.03f, 0.06f, 0.90f * a);
                if (titleTxt != null) titleTxt.color = new Color(0.96f, 0.85f, 0.48f, a);
                if (clockTxt != null)
                {
                    clockTxt.color = new Color(0.75f, 0.92f, 1f, a);
                    clockTxt.text = $"{timeStr}  ->  06:00";
                }
                if (bbImg != null) bbImg.color = new Color(0.15f, 0.18f, 0.24f, 0.85f * a);
                if (bfImg != null) bfImg.color = new Color(0.95f, 0.72f, 0.24f, a);
                if (bfRt != null) bfRt.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            },
            () =>
            {
                if (pm != null) pm.enabled = true;
                if (canvasGo != null) Destroy(canvasGo);
            });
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
            if (d <= dangerRadius && d < closestDist)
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
