using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

public class SetupScrollbar
{
    public static void Execute()
    {
        var scrollView = GameObject.Find("Canvas/HotspotUI/ItemScrollView");
        if (scrollView == null) { Debug.LogError("ScrollView not found"); return; }
        var scrollRect = scrollView.GetComponent<ScrollRect>();

        // Create Scrollbar GO
        var scrollbarGO = new GameObject("ScrollbarVertical", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
        scrollbarGO.transform.SetParent(scrollView.transform, false);
        scrollbarGO.layer = scrollView.layer;

        var sbRT = scrollbarGO.GetComponent<RectTransform>();
        sbRT.anchorMin = new Vector2(1, 0);
        sbRT.anchorMax = new Vector2(1, 1);
        sbRT.pivot = new Vector2(1, 0.5f);
        sbRT.sizeDelta = new Vector2(20, 0);
        sbRT.anchoredPosition = Vector2.zero;

        var sbImage = scrollbarGO.GetComponent<Image>();
        sbImage.color = new Color(0.78f, 0.78f, 0.78f, 1f);

        // Sliding area
        var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
        slidingArea.transform.SetParent(scrollbarGO.transform, false);
        var saRT = slidingArea.GetComponent<RectTransform>();
        saRT.anchorMin = Vector2.zero;
        saRT.anchorMax = Vector2.one;
        saRT.offsetMin = new Vector2(10, 10);
        saRT.offsetMax = new Vector2(-10, -10);

        // Handle
        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
        handle.transform.SetParent(slidingArea.transform, false);
        var hRT = handle.GetComponent<RectTransform>();
        hRT.anchorMin = Vector2.zero;
        hRT.anchorMax = Vector2.one;
        hRT.offsetMin = new Vector2(-10, -10);
        hRT.offsetMax = new Vector2(10, 10);
        var handleImage = handle.GetComponent<Image>();
        handleImage.color = new Color(0.45f, 0.45f, 0.45f, 1f);

        // Configure Scrollbar
        var scrollbar = scrollbarGO.GetComponent<Scrollbar>();
        scrollbar.handleRect = hRT;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.targetGraphic = handleImage;

        // Wire to ScrollRect
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        scrollRect.verticalScrollbarSpacing = -3;

        // Shrink viewport to make room
        var viewport = scrollView.transform.Find("Viewport").GetComponent<RectTransform>();
        viewport.offsetMax = new Vector2(-22, 0);

        EditorUtility.SetDirty(scrollView);
        EditorUtility.SetDirty(scrollbarGO);
        Debug.Log("Scrollbar created and wired successfully.");
    }
}
