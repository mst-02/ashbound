using System.Collections.Generic;
using UnityEngine;

public class WorldPickup : MonoBehaviour, IInteractable
{
    public static readonly List<WorldPickup> AllPickups = new List<WorldPickup>();

    public ItemData itemData;
    public int amount = 1;

    [Header("Persistent World ID (Pre-placed Story Pickups)")]
    public string persistentPickupId = "";
    [HideInInspector] public bool isRuntimeDrop = false;

    [Header("Manual Pickup [E] Only")]
    public bool enableAutoPickup = false; // Strictly manual pickup via [E] as requested

    private bool isCollected = false;
    private Rigidbody rb;

    void Awake()
    {
        // Enforce strictly manual [E] pickup regardless of inspector/prefab defaults
        enableAutoPickup = false;
        isCollected = false;
        rb = GetComponent<Rigidbody>();
    }

    void OnEnable()
    {
        isCollected = false;
        if (!AllPickups.Contains(this)) AllPickups.Add(this);
    }

    void OnDisable()
    {
        AllPickups.Remove(this);
    }

    void Start()
    {
        if (!isRuntimeDrop && string.IsNullOrEmpty(persistentPickupId) && itemData != null)
        {
            Vector3 p = transform.position;
            persistentPickupId = $"ScenePickup_{itemData.itemId}_{Mathf.RoundToInt(p.x * 10f)}_{Mathf.RoundToInt(p.y * 10f)}_{Mathf.RoundToInt(p.z * 10f)}";
        }
        if (!string.IsNullOrEmpty(persistentPickupId) && AshboundSaveSystem.IsPersistentPickupCollected(persistentPickupId))
        {
            Destroy(gameObject);
            return;
        }
        // Ensure drop has a collider for interaction (clamped to realistic close range)
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sc = gameObject.AddComponent<SphereCollider>();
            sc.radius = 0.5f;
            sc.isTrigger = true;
        }
        else if (col is SphereCollider sc && sc.radius > 0.6f)
        {
            sc.radius = 0.5f;
        }

        SnapToGround();
    }

    void Update()
    {
        // NO auto-magnet pull. Items rest quietly on the ground.
    }

    void OnTriggerEnter(Collider other)
    {
        // NO trigger walkover auto-pickup. Player must aim and press [E]!
    }

    public string GetInteractionPrompt()
    {
        if (itemData != null)
        {
            return $"[E / F] Pick up {itemData.itemName}";
        }
        return "[E / F] Pick up Item";
    }

    public void OnInteract(GameObject interactor)
    {
        if (isCollected) return;
        Collect(interactor);
    }

    private void Collect(GameObject collector)
    {
        if (isCollected || itemData == null) return;
        isCollected = true;

        Inventory inv = collector != null ? (collector.GetComponent<Inventory>() ?? Inventory.Instance) : Inventory.Instance;
        if (inv != null)
        {
            int added = inv.AddItemReturningAdded(itemData, amount);
            if (added <= 0)
            {
                isCollected = false;
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowTemporaryPrompt("Inventory Full!", 1.5f);
                }
                return;
            }

            Debug.Log($"[WorldPickup] Collected {added}x {itemData.itemName}");
            AshboundAudioManager.PlayPickupSound();
            amount -= added;

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt($"Picked up +{added} {itemData.itemName}", 1.5f);
            }

            if (amount <= 0)
            {
                if (!string.IsNullOrEmpty(persistentPickupId))
                {
                    AshboundSaveSystem.MarkPersistentPickupCollected(persistentPickupId);
                }
                Destroy(gameObject);
            }
            else
            {
                isCollected = false;
            }
        }
        else
        {
            isCollected = false; // Retry next frame if inventory wasn't ready
        }
    }

    public void SnapToGround()
    {
        WorldDropHelper.SnapTransformToGround(transform, 0.04f);
    }
}

