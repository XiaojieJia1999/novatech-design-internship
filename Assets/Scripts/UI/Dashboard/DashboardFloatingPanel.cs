using UnityEngine;
using UnityEngine.EventSystems;

public class DashboardFloatingPanel : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    public bool bringToFrontOnOpen = true;
    public bool dragEnabled = true;

    private RectTransform rectTransform;
    private Canvas parentCanvas;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    private void OnEnable()
    {
        if (bringToFrontOnOpen)
            transform.SetAsLastSibling();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (dragEnabled && bringToFrontOnOpen)
            transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragEnabled || rectTransform == null)
            return;

        float scaleFactor = parentCanvas != null && parentCanvas.scaleFactor > 0f
            ? parentCanvas.scaleFactor
            : 1f;

        rectTransform.anchoredPosition += eventData.delta / scaleFactor;
    }
}
