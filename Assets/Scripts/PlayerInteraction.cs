using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    public float interactionDistance = 3.5f;
    public LayerMask interactableMask;
    public Camera playerCamera;

    void Start()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null && Camera.main != null)
            {
                playerCamera = Camera.main;
            }
        }

        // Realistic close pickup distance as requested (requires player to walk near the item)
        interactionDistance = 2.2f;

        // Always check all layers, excluding only the player's own body
        interactableMask = ~0;
        if (transform.root != null)
        {
            interactableMask &= ~(1 << transform.root.gameObject.layer);
        }
    }

    void Update()
    {
        if (!NetworkGameBridge.IsLocalOwner(gameObject)) return;

        if (UIManager.Instance != null && UIManager.Instance.IsAnyModalOpen)
        {
            UIManager.Instance.HideInteractionPrompt();
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideInteractionPrompt();
            }
            return;
        }

        CheckInteraction();
    }

    void CheckInteraction()
    {
        if (playerCamera == null) return;

        if (PlayerMovement.ActiveMount != null)
        {
            string actKey = AshboundInput.GetKeyLabel(GameAction.Interact);
            string upgKey = AshboundInput.GetKeyLabel(GameAction.Upgrade);
            UIManager.Instance?.ShowInteractionPrompt($"[{actKey} / {upgKey}] Dismount {PlayerMovement.ActiveMount.species}");
            if (AshboundInput.GetActionDown(GameAction.Interact) || AshboundInput.GetActionDown(GameAction.Upgrade))
            {
                PlayerMovement.ActiveMount.DismountPlayer(false);
            }
            return;
        }

        Vector3 camFwd = playerCamera.transform.forward;
        Vector3 bodyChest = transform.position + Vector3.up * 1.15f;
        Ray ray = new Ray(playerCamera.transform.position, camFwd);

        // Compensate 3rd-person camera offset so crosshair only interacts with objects cleanly IN FRONT of player!
        float camOffsetDist = PlayerMovement.IsThirdPersonActive
            ? Vector3.Distance(playerCamera.transform.position, bodyChest)
            : 0f;
        float minValidCamDist = Mathf.Max(0f, camOffsetDist + 0.05f);
        float maxBodyReach = interactionDistance + 0.85f;
        float camCastRange = interactionDistance + camOffsetDist + 0.45f;

        bool IsAhead(Vector3 pt) => Vector3.Dot(pt - bodyChest, camFwd) > 0.05f;

        IInteractable interactable = null;
        IUpgradable upgradable = null;
        float bestDist = float.MaxValue;

        // 1. RaycastAll - gets ALL colliders along the crosshair ray strictly ahead of player
        RaycastHit[] hits = Physics.RaycastAll(ray, camCastRange, ~0, QueryTriggerInteraction.Collide);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.transform.root == transform.root) continue;
            if (h.distance < minValidCamDist) continue;
            if (!IsAhead(h.point)) continue;
            if (Vector3.Distance(transform.position, h.collider.ClosestPoint(transform.position)) > maxBodyReach) continue;
            ResolveInteractables(h.collider, out var inter, out var upg);
            if (inter != null || upg != null)
            {
                if (h.distance < bestDist)
                {
                    bestDist = h.distance;
                    interactable = inter;
                    upgradable = upg;
                }
            }
        }

        // 2. Focused SphereCastAll starting ahead of player chest
        if (interactable == null && upgradable == null)
        {
            Ray bodyRay = new Ray(bodyChest + camFwd * 0.10f, camFwd);
            RaycastHit[] sphereHits = Physics.SphereCastAll(bodyRay, 0.30f, maxBodyReach, ~0, QueryTriggerInteraction.Collide);
            foreach (var sh in sphereHits)
            {
                if (sh.collider == null || sh.collider.transform.root == transform.root) continue;
                Vector3 closestPt = sh.collider.ClosestPoint(bodyChest);
                if (!IsAhead(closestPt) && !IsAhead(sh.collider.bounds.center)) continue;
                if (Vector3.Distance(transform.position, closestPt) > maxBodyReach) continue;
                ResolveInteractables(sh.collider, out var inter, out var upg);
                if (inter != null || upg != null)
                {
                    if (sh.distance < bestDist)
                    {
                        bestDist = sh.distance;
                        interactable = inter;
                        upgradable = upg;
                    }
                }
            }
        }

        // 3. Proximity sweep for ground items right in front of the player's feet (close range ~1.2m)
        if (interactable == null && upgradable == null)
        {
            Collider[] nearby = Physics.OverlapSphere(transform.position + Vector3.up * 0.3f, 1.2f, ~0, QueryTriggerInteraction.Collide);
            foreach (var c in nearby)
            {
                if (c == null || c.transform.root == transform.root) continue;
                ResolveInteractables(c, out var inter, out _);
                if (inter != null)
                {
                    Vector3 toTarget = c.transform.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.sqrMagnitude > 0.01f && Vector3.Dot(transform.forward, toTarget.normalized) > 0.45f)
                    {
                        interactable = inter;
                        break;
                    }
                }
            }
        }

        if (interactable != null || upgradable != null)
        {
            string prompt = "";

            if (interactable != null)
            {
                prompt = interactable.GetInteractionPrompt();

                if (AshboundInput.GetActionDown(GameAction.Interact) || (upgradable == null && AshboundInput.GetActionDown(GameAction.Upgrade)))
                {
                    interactable.OnInteract(gameObject);
                }
            }

            if (upgradable != null)
            {
                string upgradePrompt = upgradable.GetUpgradePrompt();
                if (!string.IsNullOrEmpty(upgradePrompt))
                {
                    prompt = string.IsNullOrEmpty(prompt) ? upgradePrompt : $"{prompt} | {upgradePrompt}";
                }

                if (AshboundInput.GetActionDown(GameAction.Upgrade))
                {
                    upgradable.TryUpgrade();
                }
            }

            if (UIManager.Instance != null && !string.IsNullOrEmpty(prompt))
            {
                UIManager.Instance.ShowInteractionPrompt(prompt);
            }
        }
        else
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.HideInteractionPrompt();
            }
        }
    }

    private static void ResolveInteractables(Collider col, out IInteractable interactable, out IUpgradable upgradable)
    {
        // Priority guard: an uncompleted white building blueprint MUST receive resources first
        // and block any underlying station/bed/pot/gate/storage interaction until completed.
        BuildableStructure bs = col.GetComponentInParent<BuildableStructure>();
        if (bs != null && !bs.isCompleted)
        {
            interactable = bs;
            upgradable = null;
            return;
        }

        interactable = col.GetComponentInParent<IInteractable>();
        upgradable = col.GetComponentInParent<IUpgradable>();
    }
}
