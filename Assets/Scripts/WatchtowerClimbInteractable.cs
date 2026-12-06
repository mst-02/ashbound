using UnityEngine;

/// <summary>
/// Climbable ladder trigger for the Watchtower: smoothly hoists the player up onto the upper lookout deck.
/// </summary>
public class WatchtowerClimbInteractable : MonoBehaviour, IInteractable
{
    public string GetInteractionPrompt() => "🪜 [E] Climb Watchtower Deck";

    public void OnInteract(GameObject interactor)
    {
        Transform playerTr = interactor != null ? interactor.transform : (PlayerStats.LocalPlayer != null ? PlayerStats.LocalPlayer.transform : null);
        if (playerTr == null) return;
        PlayerMovement pm = playerTr.GetComponentInParent<PlayerMovement>();
        Vector3 topDeck = transform.TransformPoint(new Vector3(0f, 4.55f, 0f));
        if (pm != null) pm.Teleport(topDeck);
        else playerTr.position = topDeck;
        UIManager.Instance?.ShowTemporaryPrompt("🗼 Climbed Watchtower lookout!", 1.6f);
    }
}
