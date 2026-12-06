using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the Rescue Ship arriving on Day 10:
/// - Long-distance sea voyage: visible on the horizon on Day 1, sailing closer each day,
///   arriving and anchoring at the island bay on Day 10.
/// - Ocean buoyancy: organic wave bobbing (heave, pitch, roll).
/// - Sail wind animation: automatically coordinates FLG 1 and FLG 2 sail billowing.
/// - Walkable deck platform & moving platform physics: eliminates boarding jitter, sliding, and falling through.
/// - Climax escape interaction: allows player to board with [E] and escape Ashbound upon completing Day 10 defense.
/// </summary>
public class RescueShip : MonoBehaviour, IInteractable
{
    public static RescueShip Instance { get; private set; }

    [Header("Legacy Mode (Replaced by Buildable Escape Ship)")]
    public bool enableLegacyAutoVoyage = false;

    [Header("Ship Identity")]
    public string shipName = "Rescue Ship";

    [Header("Voyage Coordinates (Day 1 to Day 10)")]
    [Tooltip("Starting position far out in the ocean on Day 1.")]
    public Vector3 startOceanPosition = new Vector3(560f, 0.4f, 560f);

    [Tooltip("Final destination anchored at the island beach on Day 10.")]
    public Vector3 arrivalBeachPosition = new Vector3(185f, 0.4f, 185f);

    [Tooltip("Rotation when anchored at the beach facing the bay.")]
    public Vector3 arrivalRotationEuler = new Vector3(0f, 225f, 0f);

    [Header("Floating Ocean Buoyancy")]
    public float waveHeaveAmount = 0.22f;
    public float wavePitchAmount = 1.6f;
    public float waveRollAmount = 2.4f;
    public float waveSpeed = 1.2f;

    [Header("Current Progress (Read Only)")]
    [Range(0f, 1f)] public float voyageProgress = 0f;
    public bool isDocked = false;

    // Components
    private ShipSailAnimation sailAnimation;
    private ShipPlatformController platformController;
    private Vector3 currentBasePosition;
    private Quaternion currentBaseRotation;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sailAnimation = GetComponentInChildren<ShipSailAnimation>(true);
        if (sailAnimation == null)
        {
            sailAnimation = gameObject.AddComponent<ShipSailAnimation>();
        }

        platformController = GetComponentInChildren<ShipPlatformController>(true);
    }

    void Start()
    {
        if (!enableLegacyAutoVoyage)
        {
            gameObject.SetActive(false);
            return;
        }

        // Align arrival position with Day10EscapeManager waypoint if available
        if (Day10EscapeManager.Instance != null && Day10EscapeManager.Instance.shipArrivalWaypoint != null)
        {
            arrivalBeachPosition = Day10EscapeManager.Instance.shipArrivalWaypoint.position;
            arrivalRotationEuler = Day10EscapeManager.Instance.shipArrivalWaypoint.eulerAngles;
        }

        CalculateVoyageProgress();
        UpdateShipTransform(true);
    }

    void Update()
    {
        CalculateVoyageProgress();
        UpdateShipTransform(false);
    }

    private void CalculateVoyageProgress()
    {
        // Check if Day 10 defense is already won
        if (Day10EscapeManager.Instance != null && Day10EscapeManager.Instance.CurrentState == EscapeEventState.ShipArrived)
        {
            voyageProgress = 1.0f;
            isDocked = true;
            return;
        }

        if (DayNightCycle.Instance != null)
        {
            int day = Mathf.Max(1, DayNightCycle.Instance.currentDay);
            float normalizedTimeInDay = DayNightCycle.Instance.NormalizedTime;

            // Across 10 days, progress goes 0.0 on Day 1 to 1.0 on Day 10
            float totalDayValue = (day - 1) + normalizedTimeInDay;
            voyageProgress = Mathf.Clamp01(totalDayValue / 9.0f);
        }
        else
        {
            voyageProgress = 0.1f;
        }

        isDocked = voyageProgress >= 0.999f;
    }

    private void UpdateShipTransform(bool instant)
    {
        // Smooth easing for voyage approach across the sea
        float smoothProgress = Mathf.SmoothStep(0f, 1f, voyageProgress);
        Vector3 targetBasePos = Vector3.Lerp(startOceanPosition, arrivalBeachPosition, smoothProgress);

        // Direction facing: while sailing, points along trajectory towards arrival point;
        // when arriving, smoothly aligns with arrivalRotationEuler
        Vector3 travelDir = (arrivalBeachPosition - startOceanPosition).normalized;
        travelDir.y = 0f;
        Quaternion sailingRot = travelDir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(travelDir, Vector3.up) : Quaternion.identity;
        Quaternion finalArrivalRot = Quaternion.Euler(arrivalRotationEuler);
        Quaternion targetBaseRot = Quaternion.Slerp(sailingRot, finalArrivalRot, Mathf.Clamp01((voyageProgress - 0.75f) / 0.25f));

        if (instant)
        {
            currentBasePosition = targetBasePos;
            currentBaseRotation = targetBaseRot;
        }
        else
        {
            currentBasePosition = Vector3.Lerp(currentBasePosition, targetBasePos, Time.deltaTime * 3f);
            currentBaseRotation = Quaternion.Slerp(currentBaseRotation, targetBaseRot, Time.deltaTime * 3f);
        }

        // Ocean wave bobbing
        float t = Time.time * waveSpeed;
        float heave = Mathf.Sin(t) * waveHeaveAmount;
        float pitch = Mathf.Sin(t * 0.85f) * wavePitchAmount;
        float roll = Mathf.Cos(t * 0.70f) * waveRollAmount;

        transform.position = currentBasePosition + Vector3.up * heave;
        transform.rotation = currentBaseRotation * Quaternion.Euler(pitch, 0f, roll);
    }

    // --- IInteractable Implementation ([E] Boarding & Escape) ---

    public string GetInteractionPrompt()
    {
        if (Day10EscapeManager.Instance != null)
        {
            if (Day10EscapeManager.Instance.CurrentState == EscapeEventState.ShipArrived)
            {
                return $"🚢 Press [E] to Board {shipName} & Escape Ashbound!";
            }
            else if (Day10EscapeManager.Instance.CurrentState == EscapeEventState.DefendCampfire)
            {
                return $"🚢 [DEFEND] Defend the Sacred Campfire! ({Mathf.CeilToInt(Day10EscapeManager.Instance.RemainingDefenseTime)}s remaining)";
            }
        }

        if (isDocked)
        {
            return $"🚢 [E] Board {shipName} & Escape Ashbound!";
        }

        int currentDay = DayNightCycle.Instance != null ? DayNightCycle.Instance.currentDay : 1;
        return $"🚢 [LOCKED] {shipName} is en route (Day {currentDay}/10). Arrives on Day 10!";
    }

    public void OnInteract(GameObject interactor)
    {
        if (Day10EscapeManager.Instance != null && Day10EscapeManager.Instance.CurrentState == EscapeEventState.ShipArrived)
        {
            Day10EscapeManager.Instance.CompleteEscape();
        }
        else if (isDocked)
        {
            if (Day10EscapeManager.Instance != null)
            {
                Day10EscapeManager.Instance.CompleteEscape();
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerVictory("You successfully boarded the rescue ship and escaped the island of Ashbound!");
            }
        }
        else
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("🚢 The Rescue Ship is still sailing towards the island! Survive until Day 10.", 2.5f);
            }
        }
    }

    // --- Developer Testing Context Menus ---
    [ContextMenu("Debug: Snap to Day 1 (Horizon)")]
    public void DebugSnapDay1()
    {
        voyageProgress = 0f;
        UpdateShipTransform(true);
    }

    [ContextMenu("Debug: Snap to Day 5 (Mid-Sea)")]
    public void DebugSnapDay5()
    {
        voyageProgress = 0.45f;
        UpdateShipTransform(true);
    }

    [ContextMenu("Debug: Snap to Day 10 (Arrived at Beach)")]
    public void DebugSnapDay10()
    {
        voyageProgress = 1.0f;
        isDocked = true;
        UpdateShipTransform(true);
    }
}
