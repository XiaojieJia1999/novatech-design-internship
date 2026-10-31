using UnityEngine;
using UnityEngine.UI;

public class HeaderScrollSync : MonoBehaviour
{
    public ScrollRect tableScrollRect;          // 下面表格的 ScrollRect
    public RectTransform headerContent;         // 上方表头内容容器
    public RectTransform tableContent;          // 下面表格的 Content

    private void Start()
    {
        tableScrollRect.onValueChanged.AddListener(OnTableScrolled);
        SyncHeader();
    }

    private void OnDestroy()
    {
        tableScrollRect.onValueChanged.RemoveListener(OnTableScrolled);
    }

    private void OnTableScrolled(Vector2 pos)
    {
        SyncHeader();
    }

    private void SyncHeader()
    {
        // 直接同步横向归一化滚动值
        float normalizedX = tableScrollRect.horizontalNormalizedPosition;

        float hiddenWidth = tableContent.rect.width - tableScrollRect.viewport.rect.width;
        float headerHiddenWidth = headerContent.rect.width - tableScrollRect.viewport.rect.width;

        if (hiddenWidth <= 0f || headerHiddenWidth <= 0f)
        {
            headerContent.anchoredPosition = new Vector2(0f, headerContent.anchoredPosition.y);
            return;
        }

        float x = normalizedX * headerHiddenWidth;
        headerContent.anchoredPosition = new Vector2(-x, headerContent.anchoredPosition.y);
    }
}