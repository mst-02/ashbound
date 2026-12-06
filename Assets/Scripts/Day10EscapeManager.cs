using System;
using System.Collections.Generic;
using UnityEngine;

public enum EscapeEventState
{
    WaitingForDay10,
    DefendCampfire,
    ShipArrived,
    Escaped,
    Failed
}

public class Day10EscapeManager : MonoBehaviour
{
    public static Day10EscapeManager Instance { get; private set; }

    [Header("Legacy Toggle (Replaced by 3-Island Buildable Escape Ship)")]
    public bool enableLegacyAutoArrival = false;

    [Header("Event State")]
    [SerializeField] private EscapeEventState currentState = EscapeEventState.WaitingForDay10;

    [Header("Day 10 Climax Defense Settings")]
    [Tooltip("How long the player must defend the campfire on Day 10 before ship docks (seconds).")]
    public float defenseDuration = 120f; // 2 minutes
    [SerializeField] private float currentDefenseTimer;

    [Header("Rescue Ship References")]
    public GameObject rescueShipObject;
    public Transform shipArrivalWaypoint;

    [Header("Wave Defense Spawning")]
    public GameObject monsterPrefab;
    public List<Transform> defenseSpawnPoints = new List<Transform>();
    public float waveSpawnInterval = 12f;
    public int monstersPerWave = 2;
    private float waveTimer;

    // Decoupled C# Events
    public static event Action OnDay10ClimaxStarted;
    public static event Action<float> OnDefenseTimerUpdated;
    public static event Action OnRescueShipArrived;
    public static event Action OnEscapeSuccessful;

    public EscapeEventState CurrentState => currentState;
    public float RemainingDefenseTime => currentDefenseTimer;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        // Ensure rescue ship is only visible when legacy auto-arrival mode is enabled
        if (rescueShipObject != null)
        {
            rescueShipObject.SetActive(enableLegacyAutoArrival);
        }
    }

    void OnEnable()
    {
        if (!enableLegacyAutoArrival) return;
        DayNightCycle.OnDayChanged += HandleDayChanged;
        Campfire.OnFireAlertChanged += HandleFireAlert;
    }

    void OnDisable()
    {
        DayNightCycle.OnDayChanged -= HandleDayChanged;
        Campfire.OnFireAlertChanged -= HandleFireAlert;
    }

    void Update()
    {
        if (!enableLegacyAutoArrival) return;
        if (currentState == EscapeEventState.DefendCampfire)
        {
            HandleDefenseClimax();
        }
    }

    private void HandleDayChanged(int day)
    {
        if (day >= 10 && currentState == EscapeEventState.WaitingForDay10)
        {
            TriggerDay10Defense();
        }
    }

    private void HandleFireAlert(FireAlertState alert)
    {
        if (alert == FireAlertState.Extinguished && (currentState == EscapeEventState.DefendCampfire || currentState == EscapeEventState.ShipArrived))
        {
            currentState = EscapeEventState.Failed;
            Debug.Log("[Day10EscapeManager] The fire died on Day 10! Escape aborted!");
        }
    }

    public void TriggerDay10Defense()
    {
        currentState = EscapeEventState.DefendCampfire;
        currentDefenseTimer = defenseDuration;
        waveTimer = 2f; // First wave spawns quickly

        Debug.LogWarning("[Day10EscapeManager] DAY 10 REACHED! The Rescue Ship is en route. DEFEND THE CAMPFIRE!");
        OnDay10ClimaxStarted?.Invoke();
    }

    void HandleDefenseClimax()
    {
        currentDefenseTimer -= Time.deltaTime;
        OnDefenseTimerUpdated?.Invoke(currentDefenseTimer);

        // Spawn attack waves towards campfire
        waveTimer -= Time.deltaTime;
        if (waveTimer <= 0f)
        {
            SpawnDefenseWave();
            waveTimer = waveSpawnInterval;
        }

        if (currentDefenseTimer <= 0f)
        {
            ArriveRescueShip();
        }
    }

    void SpawnDefenseWave()
    {
        if (monsterPrefab == null || defenseSpawnPoints == null || defenseSpawnPoints.Count == 0) return;

        for (int i = 0; i < monstersPerWave; i++)
        {
            int randIndex = UnityEngine.Random.Range(0, defenseSpawnPoints.Count);
            Transform spawnSpot = defenseSpawnPoints[randIndex];

            if (spawnSpot != null)
            {
                GameObject beast = Instantiate(monsterPrefab, spawnSpot.position, spawnSpot.rotation);
                MonsterAI ai = beast.GetComponent<MonsterAI>();
                if (ai != null)
                {
                    ai.SetMutationState(true);
                }
            }
        }

        Debug.Log($"[Day10EscapeManager] Dispatched Day 10 attack wave of {monstersPerWave} monsters!");
    }

    void ArriveRescueShip()
    {
        currentState = EscapeEventState.ShipArrived;

        if (rescueShipObject != null)
        {
            rescueShipObject.SetActive(true);
            if (shipArrivalWaypoint != null)
            {
                rescueShipObject.transform.position = shipArrivalWaypoint.position;
                rescueShipObject.transform.rotation = shipArrivalWaypoint.rotation;
            }
        }

        Debug.Log("[Day10EscapeManager] THE RESCUE SHIP HAS ARRIVED AT THE BEACH! RUN TO THE SHIP TO ESCAPE!");
        OnRescueShipArrived?.Invoke();
    }

    public void CompleteEscape()
    {
        if (currentState != EscapeEventState.ShipArrived) return;

        currentState = EscapeEventState.Escaped;
        Debug.Log("[Day10EscapeManager] ESCAPE COMPLETE! The player has boarded the rescue ship!");

        OnEscapeSuccessful?.Invoke();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerVictory("You defended the supernatural fire for 10 days and successfully escaped the island of Ashbound!");
        }
    }

    // --- Developer Testing Shortcuts ---
    [ContextMenu("Debug: Trigger Day 10 Climax Event")]
    public void DebugTriggerDay10() => TriggerDay10Defense();

    [ContextMenu("Debug: Fast-Forward Ship Arrival")]
    public void DebugFastForwardShip() => ArriveRescueShip();

    [ContextMenu("Debug: Complete Escape Instantly")]
    public void DebugInstantEscape() => CompleteEscape();
}
