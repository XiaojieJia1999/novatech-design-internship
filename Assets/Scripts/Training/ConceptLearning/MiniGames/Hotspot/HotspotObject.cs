using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// UI-based draggable item for the hotspot mini-game.
/// Created dynamically inside a ScrollView content area by HotspotMinigameController.
/// Each instance is a RectTransform with Image + Button + TMP label.
/// </summary>
[RequireComponent(typeof(Image))]
public class HotspotObject : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerDownHandler
{
    private const string TooltipResourcePath = "UI/ConceptLearning/HotspotDescriptionTooltip";
    private static HotspotDescriptionTooltip tooltipPrefab;
    private static bool warnedMissingTooltip;
    // ── Runtime data (injected by controller) ────────────────────────────────
    public string FunctionId { get; private set; }
    public string Label { get; private set; }
    public string Description { get; private set; }
    public bool IsSelected { get; private set; }

    // ── Visual config ─────────────────────────────────────────────────────────
    [Header("Highlight colours")]
    public Color selectedColour   = ProductDesignMiniGameUi.AccentGoldColor;
    public Color deselectedColour = Color.white;

    // Uniform placeholder colour for all items (no hint about correctness)
    private static readonly Color PlaceholderColor = new Color(0.62f, 0.68f, 0.76f, 1f);

    // ── Internal refs ─────────────────────────────────────────────────────────
    private Image bgImage;       // row background (used for highlight / flash)
    private Image iconImage;     // small icon on the left
    private TMP_Text label;      // large text on the right
    private System.Action<HotspotObject, HotspotSystemFunctionRowView> onDropped;
    private RectTransform dragPreview;
    private Canvas rootCanvas;
    private HotspotDescriptionTooltip descriptionTooltip;
    private PointerEventData hoverPointerData;
    private bool hoverPending;
    private float hoverReadyAt;
    private bool isDragging;
    private bool hasWindowFocus = true;

    // ── Initialisation ────────────────────────────────────────────────────────

    public void Init(
        HotspotDataFunction data,
        System.Action<HotspotObject, HotspotSystemFunctionRowView> dropCallback)
    {
        HideDescription();
        FunctionId = data.functionId;
        Label = string.IsNullOrEmpty(data.label) ? data.functionId : data.label;
        Description = data.description;
        onDropped = dropCallback;
        selectedColour = ProductDesignMiniGameUi.GetAccentGoldColor(transform);

        // Root image is used as the row background for highlight
        bgImage = GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(gameObject);

        BuildLayout(data);

    }

    /// <summary>Creates left-icon + right-label child layout.</summary>
    private void BuildLayout(HotspotDataFunction data)
    {
        // ── Icon (left 25%) ──
        ProductDesignMiniGameUi.ApplyAccentRail(transform);

        var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(transform, false);
        var iconRT = iconGO.GetComponent<RectTransform>();
        iconRT.anchorMin = new Vector2(0.02f, 0.1f);
        iconRT.anchorMax = new Vector2(0.25f, 0.9f);
        iconRT.offsetMin = Vector2.zero;
        iconRT.offsetMax = Vector2.zero;

        iconImage = iconGO.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget  = false;

        Sprite sprite = TryLoadSprite(data.spritePath);
        if (sprite != null)
        {
            iconImage.sprite = sprite;
            iconImage.color  = Color.white;
        }
        else
        {
            iconImage.sprite = null;
            iconImage.color  = PlaceholderColor;
        }

        // ── Label (right 72%) ──
        var labelGO = new GameObject("Label", typeof(RectTransform));
        labelGO.transform.SetParent(transform, false);
        var labelRT = labelGO.GetComponent<RectTransform>();
        labelRT.anchorMin = new Vector2(0.28f, 0f);
        labelRT.anchorMax = new Vector2(0.98f, 1f);
        labelRT.offsetMin = Vector2.zero;
        labelRT.offsetMax = Vector2.zero;

        label = labelGO.AddComponent<TextMeshProUGUI>();
        label.text           = Label;
        label.fontSize       = 26;
        label.alignment      = TextAlignmentOptions.MidlineLeft;
        label.color          = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
        label.raycastTarget  = false;
    }

    // ── Interaction ───────────────────────────────────────────────────────────

    public float GetRequiredHeight(float minimumHeight)
    {
        if (label == null || label.rectTransform.rect.width <= 0f)
            return minimumHeight;

        float preferredHeight = label.GetPreferredValues(
            label.text, label.rectTransform.rect.width, Mathf.Infinity).y;
        return Mathf.Max(minimumHeight, Mathf.Ceil(preferredHeight + 4f));
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging || eventData == null || eventData.dragging || eventData.pointerPress != null || !hasWindowFocus
            || ConceptRoomPauseController.IsGameplayInputBlocked || string.IsNullOrWhiteSpace(Description))
            return;
        if (tooltipPrefab == null) tooltipPrefab = Resources.Load<HotspotDescriptionTooltip>(TooltipResourcePath);
        if (tooltipPrefab == null)
        {
            if (!warnedMissingTooltip)
                Debug.LogWarning("Hotspot description tooltip prefab is missing from Resources/" + TooltipResourcePath);
            warnedMissingTooltip = true;
            return;
        }
        HideDescription();
        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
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
        if (isDragging || !hasWindowFocus || ConceptRoomPauseController.IsGameplayInputBlocked
            || !IsPointerVisible())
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
        if (rootCanvas == null || hoverPointerData == null || hoverPointerData.dragging) return false;
        Vector2 position = hoverPointerData.position;
        Camera camera = GetHoverCamera();
        if (!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, position, camera)) return false;
        // Scrolling may clip a stationary card without disabling it or sending PointerExit.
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
        DestroyOwnedUi(descriptionTooltip.gameObject);
        descriptionTooltip = null;
    }

    private void OnDisable()
    {
        HideDescription();
        ClearDragPreview();
        isDragging = false;
    }

    private void OnDestroy() => HideDescription();

    private void OnApplicationFocus(bool focused)
    {
        hasWindowFocus = focused;
        if (!focused) HideDescription();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
        HideDescription();
        IsSelected = false;
        ApplyHighlight();
        CreateDragPreview(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateDragPreviewPosition(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        HotspotSystemFunctionRowView targetRow = FindDropTarget(eventData);
        if (targetRow != null)
            onDropped?.Invoke(this, targetRow);

        ClearDragPreview();
        isDragging = false;
    }

    private void ClearDragPreview()
    {
        if (dragPreview == null) return;
        DestroyOwnedUi(dragPreview.gameObject);
        dragPreview = null;
    }

    private static void DestroyOwnedUi(GameObject ownedObject)
    {
        if (ownedObject == null) return;
        ownedObject.SetActive(false);
        if (Application.isPlaying) Destroy(ownedObject);
        else DestroyImmediate(ownedObject);
    }

    public void ForceDeselect()
    {
        IsSelected = false;
        ApplyHighlight();
    }

    // ── Visual helpers ────────────────────────────────────────────────────────

    private void ApplyHighlight()
    {
        if (bgImage == null) return;
        bgImage.color = IsSelected ? selectedColour : ProductDesignMiniGameUi.GetSurfaceRaisedColor(transform);
    }

    private void CreateDragPreview(PointerEventData eventData)
    {
        rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (rootCanvas == null) return;

        var previewObject = new GameObject("HotspotDragPreview", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        previewObject.transform.SetParent(rootCanvas.transform, false);

        dragPreview = previewObject.GetComponent<RectTransform>();
        RectTransform sourceRect = transform as RectTransform;
        if (sourceRect != null)
            dragPreview.sizeDelta = sourceRect.rect.size;

        var group = previewObject.GetComponent<CanvasGroup>();
        group.alpha = 0.82f;
        group.blocksRaycasts = false;

        var image = previewObject.GetComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(previewObject, ProductDesignMiniGameUi.GetSurfaceActiveColor(transform));
        image.raycastTarget = false;

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(previewObject.transform, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 0f);
        labelRect.offsetMax = new Vector2(-12f, 0f);

        var previewLabel = labelObject.AddComponent<TextMeshProUGUI>();
        previewLabel.text = Label;
        previewLabel.fontSize = label != null ? label.fontSize : 26f;
        previewLabel.alignment = TextAlignmentOptions.MidlineLeft;
        previewLabel.color = ProductDesignMiniGameUi.GetPrimaryTextColor(transform);
        previewLabel.raycastTarget = false;

        UpdateDragPreviewPosition(eventData);
    }

    private void UpdateDragPreviewPosition(PointerEventData eventData)
    {
        if (dragPreview == null || rootCanvas == null) return;

        RectTransform canvasRect = rootCanvas.transform as RectTransform;
        if (canvasRect == null) return;

        Camera eventCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : eventData.pressEventCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, eventData.position, eventCamera, out Vector2 localPoint))
        {
            dragPreview.anchoredPosition = localPoint;
        }
    }

    private static HotspotSystemFunctionRowView FindDropTarget(PointerEventData eventData)
    {
        if (EventSystem.current == null) return null;

        var raycastResults = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, raycastResults);

        foreach (var result in raycastResults)
        {
            if (result.gameObject == null) continue;

            HotspotSystemFunctionRowView row = result.gameObject.GetComponentInParent<HotspotSystemFunctionRowView>();
            if (row != null)
                return row;
        }

        return null;
    }

    public void FlashError()
    {
        StartCoroutine(FlashCoroutine(ProductDesignMiniGameUi.GetDangerColor(transform)));
    }

    public void FlashCorrect()
    {
        StartCoroutine(FlashCoroutine(ProductDesignMiniGameUi.GetAccentGoldColor(transform)));
    }

    private System.Collections.IEnumerator FlashCoroutine(Color flashColour)
    {
        if (bgImage == null) yield break;
        Color original = bgImage.color;
        bgImage.color = flashColour;
        yield return new WaitForSeconds(0.35f);
        bgImage.color = original;
    }

    // ── Sprite loading ────────────────────────────────────────────────────────

    private static Sprite TryLoadSprite(string spritePath)
    {
        if (string.IsNullOrEmpty(spritePath)) return null;

        string persistentFile = Path.Combine(
            Application.persistentDataPath, "images", spritePath + ".png");

        if (File.Exists(persistentFile))
        {
            byte[] bytes = File.ReadAllBytes(persistentFile);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (tex.LoadImage(bytes))
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        return Resources.Load<Sprite>(spritePath);
    }

}
