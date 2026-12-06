using System;
using UnityEngine;

public enum TideState
{
    LowTide,
    RisingTide,
    HighTide,
    FallingTide
}

public class TideSystem : MonoBehaviour
{
    public static TideSystem Instance { get; private set; }

    [Header("Tide State")]
    [SerializeField] private TideState currentState = TideState.LowTide;

    [Header("Tide Durations (Seconds)")]
    public float lowTideDuration = 180f;    // 3 mins: low tide, entrances accessible
    public float risingTideDuration = 60f;  // 1 min: warning, water rising
    public float highTideDuration = 180f;   // 3 mins: high tide, passages submerged
    public float fallingTideDuration = 60f; // 1 min: water receding

    [Header("Water Height Simulation (Optional)")]
    public Transform tidalWaterTransform;
    public float lowTideY = 0f;
    public float highTideY = 4f;

    [Header("Runtime Timers")]
    [SerializeField] private float stateTimer;

    // Decoupled C# Events
    public static event Action<TideState> OnTideStateChanged;
    public static event Action<float> OnTideWaterHeightUpdated;

    public TideState CurrentState => currentState;
    public bool IsPassageBlocked => currentState == TideState.HighTide || currentState == TideState.RisingTide;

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
        stateTimer = lowTideDuration;
        OnTideStateChanged?.Invoke(currentState);
    }

    void Update()
    {
        AdvanceTide();
        UpdateWaterVisual();
    }

    void AdvanceTide()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0f)
        {
            switch (currentState)
            {
                case TideState.LowTide:
                    TransitionTo(TideState.RisingTide, risingTideDuration);
                    Debug.LogWarning("[TideSystem] WARNING: Rising Tide! Coastal caves are flooding!");
                    break;

                case TideState.RisingTide:
                    TransitionTo(TideState.HighTide, highTideDuration);
                    Debug.Log("[TideSystem] High Tide! Coastal caves are now completely submerged.");
                    break;

                case TideState.HighTide:
                    TransitionTo(TideState.FallingTide, fallingTideDuration);
                    Debug.Log("[TideSystem] Falling Tide. Water is receding.");
                    break;

                case TideState.FallingTide:
                    TransitionTo(TideState.LowTide, lowTideDuration);
                    Debug.Log("[TideSystem] Low Tide! Coastal cave entrances are exposed and accessible.");
                    break;
            }
        }
    }

    void TransitionTo(TideState newState, float duration)
    {
        currentState = newState;
        stateTimer = duration;
        OnTideStateChanged?.Invoke(currentState);
    }

    void UpdateWaterVisual()
    {
        if (tidalWaterTransform == null) return;

        float targetY = lowTideY;

        switch (currentState)
        {
            case TideState.LowTide:
                targetY = lowTideY;
                break;
            case TideState.RisingTide:
                float riseT = 1f - (stateTimer / risingTideDuration);
                targetY = Mathf.Lerp(lowTideY, highTideY, riseT);
                break;
            case TideState.HighTide:
                targetY = highTideY;
                break;
            case TideState.FallingTide:
                float fallT = 1f - (stateTimer / fallingTideDuration);
                targetY = Mathf.Lerp(highTideY, lowTideY, fallT);
                break;
        }

        Vector3 pos = tidalWaterTransform.position;
        pos.y = targetY;
        tidalWaterTransform.position = pos;

        OnTideWaterHeightUpdated?.Invoke(targetY);
    }

    // --- Developer Context Menu Debug Shortcuts ---
    [ContextMenu("Debug: Force Low Tide")]
    public void DebugForceLowTide() => TransitionTo(TideState.LowTide, lowTideDuration);

    [ContextMenu("Debug: Force Rising Tide")]
    public void DebugForceRisingTide() => TransitionTo(TideState.RisingTide, risingTideDuration);

    [ContextMenu("Debug: Force High Tide")]
    public void DebugForceHighTide() => TransitionTo(TideState.HighTide, highTideDuration);
}
