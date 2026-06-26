using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIPuzzlePiece : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Target")]
    public RectTransform targetPoint;

    [Header("Snap")]
    public float snapDistance = 80f;

    private RectTransform rectTransform;
    private Canvas canvas;
    private CanvasGroup canvasGroup;
    private bool isPlaced;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isPlaced) return;

        transform.SetAsLastSibling();
        canvasGroup.alpha = 0.85f;
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isPlaced) return;

        rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isPlaced) return;

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        if (targetPoint == null)
        {
            Debug.LogWarning(gameObject.name + " target missing");
            return;
        }

        float distance = Vector2.Distance(rectTransform.anchoredPosition, targetPoint.anchoredPosition);

        if (distance <= snapDistance)
        {
            SnapToTarget();
        }
    }

    private void SnapToTarget()
    {
        rectTransform.anchoredPosition = targetPoint.anchoredPosition;
        rectTransform.rotation = targetPoint.rotation;
        rectTransform.localScale = targetPoint.localScale;

        isPlaced = true;

        Image image = GetComponent<Image>();
        if (image != null)
            image.raycastTarget = false;

        canvasGroup.blocksRaycasts = false;

        UIPuzzleManager.Instance.CheckPuzzleComplete();
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }
}