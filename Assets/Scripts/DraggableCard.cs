using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
[RequireComponent(typeof(EmployeeStats))]
public class DraggableCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Canvas canvas;
    private Transform homeParent;
    private Vector2 homeAnchoredPosition;
    private Vector2 homeAnchorMin;
    private Vector2 homeAnchorMax;
    private Vector2 homePivot;
    private Vector2 homeSizeDelta;
    private Vector3 homeLocalScale;
    private Quaternion homeLocalRotation;
    private int homeSiblingIndex;
    private Transform originalParent;
    private Vector2 originalAnchoredPosition;
    private Vector3 originalLocalScale;
    private Quaternion originalLocalRotation;
    private int originalSiblingIndex;

    public bool IsBeingDragged { get; private set; }

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        canvas = GetComponentInParent<Canvas>();
        CacheHomeState();
    }

    private void CacheHomeState()
    {
        homeParent = rectTransform.parent;
        homeAnchoredPosition = rectTransform.anchoredPosition;
        homeAnchorMin = rectTransform.anchorMin;
        homeAnchorMax = rectTransform.anchorMax;
        homePivot = rectTransform.pivot;
        homeSizeDelta = rectTransform.sizeDelta;
        homeLocalScale = rectTransform.localScale;
        homeLocalRotation = rectTransform.localRotation;
        homeSiblingIndex = rectTransform.GetSiblingIndex();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("Draggable employee card requires a parent Canvas.", this);
            return;
        }

        IsBeingDragged = true;
        AudioManager.Play(SoundEffect.CardPickup);
        originalParent = transform.parent;
        originalAnchoredPosition = rectTransform.anchoredPosition;
        originalLocalScale = rectTransform.localScale;
        originalLocalRotation = rectTransform.localRotation;
        originalSiblingIndex = rectTransform.GetSiblingIndex();
        rectTransform.SetParent(canvas.transform, true);
        if (originalParent != null && originalParent.GetComponent<EmployeeSlot>() != null)
        {
            rectTransform.sizeDelta = homeSizeDelta;
            rectTransform.localScale = GetHomeScaleOnCanvas();
            rectTransform.localRotation = homeLocalRotation;
        }

        rectTransform.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.8f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void ReturnToHome()
    {
        if (homeParent == null)
        {
            Debug.LogError("Cannot return the employee card because its home parent is missing.", this);
            return;
        }

        rectTransform.SetParent(homeParent, false);
        rectTransform.anchorMin = homeAnchorMin;
        rectTransform.anchorMax = homeAnchorMax;
        rectTransform.pivot = homePivot;
        rectTransform.sizeDelta = homeSizeDelta;
        rectTransform.localScale = homeLocalScale;
        rectTransform.localRotation = homeLocalRotation;
        GenerateEmployee employeeGenerator = FindAnyObjectByType<GenerateEmployee>();
        rectTransform.anchoredPosition = employeeGenerator != null
            ? employeeGenerator.GetRandomEmployeePosition(rectTransform)
            : homeAnchoredPosition;
        rectTransform.SetSiblingIndex(homeSiblingIndex);
        canvas = GetComponentInParent<Canvas>();
        IsBeingDragged = false;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;
    }

    public void SetHomeAnchoredPosition(Vector2 anchoredPosition)
    {
        rectTransform.anchoredPosition = anchoredPosition;
        canvas = GetComponentInParent<Canvas>();
        CacheHomeState();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;

        if (transform.parent == canvas.transform)
        {
            if (originalParent != null &&
                originalParent.GetComponent<EmployeeSlot>() != null &&
                homeParent != null)
            {
                ReturnToHome();
            }
            else if (originalParent == homeParent && homeParent != null)
            {
                PlaceAtReleasedPositionWithinHome();
            }
            else
            {
                rectTransform.SetParent(originalParent, false);
                rectTransform.anchoredPosition = originalAnchoredPosition;
                rectTransform.localScale = originalLocalScale;
                rectTransform.localRotation = originalLocalRotation;
                rectTransform.SetSiblingIndex(originalSiblingIndex);
            }
        }

        IsBeingDragged = false;
    }

    private void PlaceAtReleasedPositionWithinHome()
    {
        Vector3 releasedWorldPosition = rectTransform.position;
        rectTransform.SetParent(homeParent, false);
        rectTransform.anchorMin = homeAnchorMin;
        rectTransform.anchorMax = homeAnchorMax;
        rectTransform.pivot = homePivot;
        rectTransform.sizeDelta = homeSizeDelta;
        rectTransform.localScale = homeLocalScale;
        rectTransform.localRotation = homeLocalRotation;
        rectTransform.position = releasedWorldPosition;

        RectTransform homeRect = homeParent as RectTransform;
        if (homeRect == null)
        {
            rectTransform.anchoredPosition = homeAnchoredPosition;
            return;
        }

        Vector3 localPosition = homeRect.InverseTransformPoint(rectTransform.position);
        float halfWidth = rectTransform.rect.width * Mathf.Abs(rectTransform.localScale.x) * 0.5f;
        float halfHeight = rectTransform.rect.height * Mathf.Abs(rectTransform.localScale.y) * 0.5f;
        localPosition.x = Mathf.Clamp(
            localPosition.x,
            homeRect.rect.xMin + halfWidth,
            homeRect.rect.xMax - halfWidth);
        localPosition.y = Mathf.Clamp(
            localPosition.y,
            homeRect.rect.yMin + halfHeight,
            homeRect.rect.yMax - halfHeight);
        rectTransform.position = homeRect.TransformPoint(localPosition);
    }

    private Vector3 GetHomeScaleOnCanvas()
    {
        Vector3 homeWorldScale = Vector3.Scale(homeLocalScale, homeParent.lossyScale);
        Vector3 canvasWorldScale = canvas.transform.lossyScale;
        return new Vector3(
            homeWorldScale.x / canvasWorldScale.x,
            homeWorldScale.y / canvasWorldScale.y,
            homeWorldScale.z / canvasWorldScale.z);
    }
}
