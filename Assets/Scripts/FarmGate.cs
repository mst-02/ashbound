using UnityEngine;

/// <summary>
/// Interactive swinging wooden gate for Farm Enclosures.
/// Allows herding animals inside a fenced pen and closing the gate to seal the FarmEnclosure.
/// </summary>
public class FarmGate : MonoBehaviour, IInteractable
{
    [Header("Gate State")]
    public bool isOpen = false;
    public Transform doorPivot;
    public float openAngle = 92f;
    public float swingSpeed = 7f;

    private BuildableStructure buildable;
    private Collider gateCollider;
    private float currentAngle = 0f;

    private void Awake()
    {
        buildable = GetComponent<BuildableStructure>();
        if (doorPivot == null)
        {
            Transform found = transform.Find("GatePivot") ?? transform.Find("Visuals");
            doorPivot = found;
        }
        gateCollider = GetComponent<Collider>();
    }

    private void Update()
    {
        if (doorPivot == null) return;
        float target = isOpen ? openAngle : 0f;
        if (!Mathf.Approximately(currentAngle, target))
        {
            currentAngle = Mathf.MoveTowards(currentAngle, target, swingSpeed * 90f * Time.deltaTime);
            doorPivot.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
        }
    }

    private bool IsStructureBuilt
    {
        get
        {
            if (buildable == null) buildable = GetComponentInParent<BuildableStructure>();
            return buildable == null || buildable.isCompleted;
        }
    }

    public string GetInteractionPrompt()
    {
        if (!IsStructureBuilt) return "";
        return isOpen ? "🚪 [E] Close Farm Gate (Seal Pen)" : "🚪 [E] Open Farm Gate";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!IsStructureBuilt) return;

        isOpen = !isOpen;
        if (gateCollider != null)
        {
            gateCollider.isTrigger = isOpen;
        }

        FarmEnclosure.NotifyStructureChanged();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryPrompt(
                isOpen ? "🚪 Gate opened — animals can enter or leave." : "🔒 Gate closed — fence perimeter sealed.",
                1.6f);
        }
    }
}
