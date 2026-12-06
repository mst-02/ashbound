using UnityEngine;

/// <summary>
/// Flag Post Sanctuary Beacon: sets camp marker and boosts survivor stamina.
/// </summary>
public class FlagPostBeacon : MonoBehaviour, IInteractable
{
    public bool isActiveHomeBeacon = false;

    public string GetInteractionPrompt() => isActiveHomeBeacon ? "🚩 Home Camp Beacon Active" : "🚩 [E] Raise Camp Banner (Set Beacon)";

    public void OnInteract(GameObject interactor)
    {
        isActiveHomeBeacon = true;
        PlayerStats ps = PlayerStats.LocalPlayer;
        if (ps != null) ps.currentStamina = Mathf.Min(ps.maxStamina, ps.currentStamina + 35f);
        UIManager.Instance?.ShowTemporaryPrompt("🚩 Camp Banner Raised! Stamina & shelter morale boosted nearby.", 2.2f);
    }
}
