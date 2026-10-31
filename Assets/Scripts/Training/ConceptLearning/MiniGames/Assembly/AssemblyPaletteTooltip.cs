using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Shows a palette module's description using the shared editable tooltip prefab.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class AssemblyPaletteTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerMoveHandler, IPointerDownHandler
{
    private const string TooltipResourcePath = "UI/ConceptLearning/HotspotDescriptionTooltip";
    private static HotspotDescriptionTooltip tooltipPrefab;
    private static bool warnedMissingTooltip;

    public string Description { get; private set; }

    private Canvas rootCanvas;
    private HotspotDescriptionTooltip descriptionTooltip;
    private PointerEventData hoverPointerData;
    private bool hoverPending;
    private float hoverReadyAt;
    private bool hasWindowFocus = true;

    public void Init(string description)
    {
        HideDescription();
        Description = description;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        HideDescription();
        if (!isActiveAndEnabled || eventData == null || eventData.dragging || eventData.pointerPress != null
            || !hasWindowFocus || ConceptRoomPauseController.IsGameplayInputBlocked
            || string.IsNullOrWhiteSpace(Description))
            return;

        if (tooltipPrefab == null) tooltipPrefab = Resources.Load<HotspotDescriptionTooltip>(TooltipResourcePath);
        if (tooltipPrefab == null)
        {
            if (!warnedMissingTooltip)
                Debug.LogWarning("Assembly description tooltip prefab is missing from Resources/" + TooltipResourcePath);
            warnedMissingTooltip = true;
            return;
        }

        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (rootCanvas == null) return;
        hoverPointerData = eventData;
        hoverReadyAt = Time.unscaledTime + Mathf.Max(0f, tooltipPrefab.hoverDelay);
        hoverPending = true;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (hoverPending || descriptionTooltip != null) hoverPointerData = eventData;
    }

    public void OnPointerExit(PointerEventData eventData) => HideDescription();
    public void OnPointerDown(PointerEventData eventData) => HideDescription();

    private void Update()
    {
        if (!hoverPending && descriptionTooltip == null) return;
        if (!hasWindowFocus || ConceptRoomPauseController.IsGameplayInputBlocked || !IsPointerVisible())
        {
            HideDescription();
            return;
        }

        Camera camera = GetHoverCamera();
        if (hoverPending && Time.unscaledTime >= hoverReadyAt)
        {
            hoverPending = false;
            descriptionTooltip = Instantiate(tooltipPrefab, rootCanvas.transform, false);
            if (!descriptionTooltip.Show(rootCanvas, Description, hoverPointerData.position, camera))
            {
                HideDescription();
                return;
            }
        }
        if (descriptionTooltip != null)
            descriptionTooltip.FollowPointer(hoverPointerData.position, camera);
    }

    private bool IsPointerVisible()
    {
        if (rootCanvas == null || !rootCanvas.isActiveAndEnabled || hoverPointerData == null
            || hoverPointerData.dragging || hoverPointerData.pointerPress != null)
            return false;
        Vector2 position = hoverPointerData.position;
        Camera camera = GetHoverCamera();
        if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, position, camera)) return false;

        // ScrollRect clipping can hide a stationary option without sending PointerExit.
        foreach (RectMask2D mask in GetComponentsInParent<RectMask2D>())
        {
            if (!mask.isActiveAndEnabled) continue;
            RectTransform rect = (RectTransform)mask.transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, position, camera, out Vector2 local)) return false;
            Rect visible = rect.rect;
            visible.xMin += mask.padding.x;
            visible.yMin += mask.padding.y;
            visible.xMax -= mask.padding.z;
            visible.yMax -= mask.padding.w;
            if (!visible.Contains(local)) return false;
        }
        foreach (Mask mask in GetComponentsInParent<Mask>())
            if (mask.isActiveAndEnabled
                && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)mask.transform, position, camera))
                return false;
        return true;
    }

    private Camera GetHoverCamera() => rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? hoverPointerData?.enterEventCamera ?? rootCanvas.worldCamera : null;

    private void HideDescription()
    {
        hoverPending = false;
        hoverPointerData = null;
        if (descriptionTooltip == null) return;
        GameObject ownedObject = descriptionTooltip.gameObject;
        descriptionTooltip = null;
        ownedObject.SetActive(false);
        if (Application.isPlaying) Destroy(ownedObject);
        else DestroyImmediate(ownedObject);
    }

    private void OnDisable() => HideDescription();
    private void OnDestroy() => HideDescription();

    private void OnApplicationFocus(bool focused)
    {
        hasWindowFocus = focused;
        if (!focused) HideDescription();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) HideDescription();
    }
}
