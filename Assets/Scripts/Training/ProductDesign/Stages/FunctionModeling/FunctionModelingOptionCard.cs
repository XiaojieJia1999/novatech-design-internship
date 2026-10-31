using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One scene-authored illustrated choice. Its parent row adopts the tallest natural card height.</summary>
public sealed class FunctionModelingOptionCard : MonoBehaviour, ILayoutElement
{
    public TMP_Text label;
    public TMP_Text descriptionText;
    public Image thumbnail;
    public Button enlargeButton;
    public RectTransform textRegion;
    [Min(24)] public float textSize = 32;
    [Min(0)] public float pictureWidth = 250;
    [Min(0)] public float minimumHeight = 192;
    [Min(0)] public float padding = 18;
    public bool centerChoiceIndicator;
    private float measuredHeight;
    private string resourcePath;
    private string imageTitle;
    private ProductDesignIllustrationView viewer;

    public void Bind(FunctionBlockOptionData data, ProductDesignIllustrationView illustration)
    {
        viewer = illustration;
        resourcePath = data?.imageResourcePath;
        imageTitle = data?.imageTitle ?? data?.label;
        if (descriptionText != null)
        {
            descriptionText.text = data?.description ?? string.Empty;
            descriptionText.gameObject.SetActive(!string.IsNullOrWhiteSpace(descriptionText.text));
        }
        Sprite sprite = string.IsNullOrWhiteSpace(resourcePath) ? null : Resources.Load<Sprite>(resourcePath);
        if (thumbnail != null)
        {
            thumbnail.sprite = sprite;
            thumbnail.preserveAspect = true;
            thumbnail.gameObject.SetActive(sprite != null);
        }
        if (enlargeButton != null)
        {
            enlargeButton.gameObject.SetActive(sprite != null);
            enlargeButton.onClick.RemoveListener(OpenImage);
            enlargeButton.onClick.AddListener(OpenImage);
        }
        ApplyNativeLayout();
    }

    private void OpenImage() { if (viewer != null) viewer.Open(resourcePath, imageTitle); }

    public void ApplyNativeLayout()
    {
        bool hasImage = thumbnail != null && thumbnail.gameObject.activeSelf;
        float start = hasImage ? pictureWidth + padding * 2 : 60;
        if (textRegion != null)
        {
            textRegion.anchorMin = Vector2.zero; textRegion.anchorMax = Vector2.one;
            textRegion.offsetMin = new Vector2(start, padding);
            textRegion.offsetMax = new Vector2(-padding, -padding);
        }
        if (label != null)
        {
            label.enableAutoSizing = false; label.fontSize = textSize;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            // Its VerticalLayoutGroup owns the label rect. Resetting offsets after the horizontal
            // layout pass would erase the width that Unity has just measured.
        }
        var indicator = transform.Find("ChoiceIndicator") as RectTransform;
        if (indicator != null)
        {
            indicator.anchorMin = indicator.anchorMax = new Vector2(0, centerChoiceIndicator ? .5f : 1);
            indicator.pivot = new Vector2(0, centerChoiceIndicator ? .5f : 1);
            indicator.anchoredPosition = new Vector2(10, centerChoiceIndicator ? 0 : -10);
            foreach (var text in indicator.GetComponentsInChildren<TMP_Text>(true)) text.color = new Color(.08f, .17f, .22f);
            foreach (var image in indicator.GetComponentsInChildren<Image>(true)) image.color = new Color(.08f, .17f, .22f);
        }
    }

    public void CalculateLayoutInputHorizontal() { ApplyNativeLayout(); }
    public void CalculateLayoutInputVertical()
    {
        float width = Mathf.Max(80, ((RectTransform)transform).rect.width - (thumbnail != null && thumbnail.gameObject.activeSelf ? pictureWidth + padding * 3 : 60 + padding));
        float content = label == null ? 0 : label.GetPreferredValues(label.text, width, 0).y;
        if (descriptionText != null && descriptionText.gameObject.activeSelf)
        {
            descriptionText.fontSize = textSize; descriptionText.enableAutoSizing = false;
            descriptionText.textWrappingMode = TextWrappingModes.Normal;
            content += 10 + descriptionText.GetPreferredValues(descriptionText.text, width, 0).y;
        }
        measuredHeight = Mathf.Max(minimumHeight, content + padding * 2);
    }
    public float minWidth => 0;
    public float preferredWidth => -1;
    public float flexibleWidth => 1;
    public float minHeight => preferredHeight;
    public float preferredHeight => Mathf.Max(minimumHeight, measuredHeight);
    public float flexibleHeight => 0;
    public int layoutPriority => 3;
}
