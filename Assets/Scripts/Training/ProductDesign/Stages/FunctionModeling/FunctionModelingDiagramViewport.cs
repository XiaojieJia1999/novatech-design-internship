using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Drag empty canvas to pan; mouse wheel zooms. Module drags are handled by their own components.</summary>
public class FunctionModelingDiagramViewport : MonoBehaviour, IInitializePotentialDragHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    public FunctionModelingDiagramRenderer renderer;
    private Vector2 startPointer, startPosition;
    private bool panning, draggedSincePointerDown;

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        panning = false;
        draggedSincePointerDown = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || renderer == null ||
            eventData.button != PointerEventData.InputButton.Left || panning || draggedSincePointerDown || eventData.dragging)
            return;
        GameObject hit = eventData.pointerCurrentRaycast.gameObject;
        // A background handler can receive bubbled events from child UI. Only the actual
        // canvas/boundary backgrounds are empty space; modules, ports and lines are not.
        bool background = hit == gameObject ||
            (renderer.diagramRoot != null && hit == renderer.diagramRoot.gameObject) ||
            (renderer.systemBoundary != null && hit == renderer.systemBoundary.gameObject);
        if (!background || !RectTransformUtility.RectangleContainsScreenPoint(
                transform as RectTransform, eventData.position, eventData.pressEventCamera ?? eventData.enterEventCamera))
            return;
        renderer.ClearConnectionSelection();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || renderer == null || renderer.diagramRoot == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(transform as RectTransform, eventData.position, eventData.pressEventCamera, out startPointer)) return;
        startPosition = renderer.diagramRoot.anchoredPosition;
        panning = true;
        draggedSincePointerDown = true;
    }
    public void OnDrag(PointerEventData eventData)
    {
        if (!panning || ConceptRoomPauseController.IsGameplayInputBlocked || renderer == null || renderer.diagramRoot == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(transform as RectTransform, eventData.position, eventData.pressEventCamera, out Vector2 point))
            renderer.PanDiagramTo(startPosition + point - startPointer);
    }
    public void OnEndDrag(PointerEventData eventData) { panning = false; }
    public void OnScroll(PointerEventData eventData)
    {
        if (ConceptRoomPauseController.IsGameplayInputBlocked || renderer == null) return;
        if (eventData.scrollDelta.y > 0) renderer.ZoomIn(); else if (eventData.scrollDelta.y < 0) renderer.ZoomOut();
    }
}
