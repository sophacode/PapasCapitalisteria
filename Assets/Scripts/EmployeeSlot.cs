using UnityEngine;
using UnityEngine.EventSystems;

public class EmployeeSlot : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        GameObject droppedObj = eventData.pointerDrag;
        if (droppedObj == null) return;

        DraggableCard card = droppedObj.GetComponent<DraggableCard>();
        
        if (card != null && IsValidSlot(card))
        {
            RectTransform slotRect = GetComponent<RectTransform>();
            RectTransform cardRect = card.GetComponent<RectTransform>();
            if (slotRect == null || cardRect == null)
            {
                Debug.LogError("EmployeeSlot and dropped card must have RectTransforms.", this);
                return;
            }

            Vector2 slotSize = slotRect.rect.size;
            Vector2 cardSize = cardRect.rect.size;
            if (slotSize.x <= 0f || slotSize.y <= 0f || cardSize.x <= 0f || cardSize.y <= 0f)
            {
                Debug.LogError("EmployeeSlot and dropped card must have non-zero RectTransform sizes.", this);
                return;
            }

            cardRect.SetParent(slotRect, false);
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.localRotation = Quaternion.identity;
            cardRect.localScale = new Vector3(slotSize.x / cardSize.x, slotSize.y / cardSize.y, 1f);
        }
    }

    private bool IsValidSlot(DraggableCard card)
    {
        if (transform.childCount > 0) return false;
        return true;
    }
}
