using UnityEngine;

/// <summary>
/// Interactive 3D Parchment Note resting inside the open Shipwreck Supply Chest.
/// Readable from the front side only via camera zoom directly onto the written paper (no UI popup).
/// </summary>
public class ChestNoteInteractable : MonoBehaviour, IInteractable
{
    public WreckChestInteractable parentChest;

    public string GetInteractionPrompt()
    {
        if (parentChest == null || !parentChest.isOpened) return "";
        if (!DiegeticStoryBoardReader.IsInteractorInFront(transform, Vector3.back, null)) return "";
        string key = AshboundInput.GetKeyLabel(GameAction.Interact);
        return $"📜 [{key}] Read Survivor Note";
    }

    public void OnInteract(GameObject interactor)
    {
        if (parentChest == null || !parentChest.isOpened) return;
        if (!DiegeticStoryBoardReader.IsInteractorInFront(transform, Vector3.back, interactor)) return;
        parentChest.ZoomReadNote();
    }
}
