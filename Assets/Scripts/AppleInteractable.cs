using UnityEngine;

/// <summary>
/// Attached to hanging apples on tree branches.
/// Allows direct [E] pickup while hanging, or detaches and falls with Rigidbody
/// when the tree is struck with an axe.
/// </summary>
public class AppleInteractable : MonoBehaviour, IInteractable
{
    [Header("Item Data")]
    public ItemData appleItem;

    [Header("State")]
    public bool isDetached = false;

    private Rigidbody rb;
    private SphereCollider sphereCollider;

    void Awake()
    {
        sphereCollider = GetComponent<SphereCollider>();
        if (sphereCollider == null)
        {
            sphereCollider = gameObject.AddComponent<SphereCollider>();
            sphereCollider.radius = 0.35f;
            sphereCollider.isTrigger = true;
        }

        if (appleItem == null)
        {
            appleItem = AshboundAssetRegistry.GetItem("apple") ?? Resources.Load<ItemData>("Items/apple");
        }
    }

    public string GetInteractionPrompt()
    {
        // Apples hanging high on tree branches cannot be picked directly — player must hit/chop the tree!
        return isDetached ? "🍎 [E] Pick Ripe Apple" : "";
    }

    public void OnInteract(GameObject interactor)
    {
        if (!isDetached)
        {
            UIManager.Instance?.ShowTemporaryPrompt("🪓 Hit or chop the tree to shake apples down to the ground!", 2.0f);
            return;
        }

        if (Inventory.Instance != null && appleItem != null)
        {
            Inventory.Instance.AddItem(appleItem, 1);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryPrompt("🍎 Picked Ripe Apple! (+25 Hunger, +15 Health)", 2.2f);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Detaches the apple from the tree canopy so it drops to the ground with physics.
    /// Converts into a standard WorldPickup on impact.
    /// </summary>
    public void DetachAndDrop()
    {
        if (isDetached) return;
        isDetached = true;

        // Unparent from tree so it falls freely in world space
        transform.SetParent(null, true);

        // Add small random outward push
        Vector3 randomScatter = new Vector3(
            Random.Range(-0.8f, 0.8f),
            -0.5f,
            Random.Range(-0.8f, 0.8f)
        );

        rb = gameObject.GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = 0.3f;
        rb.linearDamping = 0.2f;
        rb.angularDamping = 0.5f;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.AddForce(randomScatter, ForceMode.Impulse);

        if (sphereCollider != null)
        {
            sphereCollider.isTrigger = false;
        }

        // Convert to WorldPickup cleanly on terrain landing (fallback 1.8s if steep slope)
        Invoke(nameof(ConvertToWorldPickup), 1.8f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!isDetached || collision == null || collision.collider == null) return;
        if (collision.collider.GetComponentInParent<TreeGathering>() != null) return;
        if (collision.collider.GetComponentInParent<AppleInteractable>() != null) return;
        if (collision.collider.GetComponentInParent<PlayerMovement>() != null) return;
        if (WorldDropHelper.IsWaterCollider(collision.collider)) return;

        CancelInvoke(nameof(ConvertToWorldPickup));
        ConvertToWorldPickup();
    }

    private void ConvertToWorldPickup()
    {
        if (GetComponent<WorldPickup>() != null) return;

        WorldPickup wp = gameObject.AddComponent<WorldPickup>();
        wp.itemData = appleItem;
        wp.amount = 1;
        wp.enableAutoPickup = false;

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (sphereCollider != null)
        {
            sphereCollider.isTrigger = true;
            sphereCollider.radius = 0.55f;
        }

        WorldDropHelper.SnapTransformToGround(transform, 0.14f);

        int interactLayer = LayerMask.NameToLayer("Interactable");
        if (interactLayer >= 0)
        {
            gameObject.layer = interactLayer;
        }

        // Remove this script once converted
        Destroy(this);
    }
}
