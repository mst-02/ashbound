using UnityEngine;

/// <summary>
/// Interactive Lighter #1 sitting inside the open Shipwreck Supply Chest.
/// Only interactive when the chest lid is open.
/// </summary>
public class ChestLighterPickup : MonoBehaviour, IInteractable
{
    public WreckChestInteractable parentChest;

    public string GetInteractionPrompt()
    {
        if (parentChest == null || !parentChest.isOpened) return "";
        string key = AshboundInput.GetKeyLabel(GameAction.Interact);
        return $"🔥 [{key}] Take Lighter #1";
    }

    public void OnInteract(GameObject interactor)
    {
        if (parentChest == null || !parentChest.isOpened) return;
        parentChest.TryTakeLighter(interactor);
    }
}
