using UnityEngine;
using UnityEngine.EventSystems;

public enum DragSourceType
{
    InventorySlot,
    HotbarSlot,
    CraftingRecipe,
    EquipmentSlot
}

public class UIDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    public DragSourceType sourceType;
    public int slotIndex;
    public CraftingRecipe recipe;
    public EquipmentSlotType equipmentSlotType = EquipmentSlotType.None;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OnSlotRightClicked(this);
            }
        }
        else if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OnSlotLeftClicked(this);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnSlotPointerEnter(this);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnSlotPointerExit(this);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        // Only allow drag if this slot actually has an item (or valid recipe)
        if (Inventory.Instance != null)
        {
            if (sourceType == DragSourceType.InventorySlot)
            {
                var slots = Inventory.Instance.GetAllSlots();
                if (slotIndex < 0 || slotIndex >= slots.Count || slots[slotIndex] == null || slots[slotIndex].item == null || slots[slotIndex].quantity <= 0)
                {
                    return;
                }
            }
            else if (sourceType == DragSourceType.HotbarSlot)
            {
                if (slotIndex < 0 || slotIndex >= 6 || Inventory.Instance.hotbarSlots[slotIndex] == null || Inventory.Instance.hotbarSlots[slotIndex].item == null || Inventory.Instance.hotbarSlots[slotIndex].quantity <= 0)
                {
                    return;
                }
            }
            else if (sourceType == DragSourceType.EquipmentSlot)
            {
                if (Inventory.Instance.GetEquippedItem(equipmentSlotType) == null)
                {
                    return;
                }
            }
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnBeginUIDrag(this, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnUpdateUIDrag(eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnEndUIDrag(this, eventData);
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OnDropOnTarget(this, eventData);
        }
    }
}
