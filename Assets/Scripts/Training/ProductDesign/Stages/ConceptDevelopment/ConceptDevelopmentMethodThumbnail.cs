using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A scene-authored method tile, filled from the same data as Step 1.</summary>
public class ConceptDevelopmentMethodThumbnail : MonoBehaviour
{
    public Image thumbnail;
    public TMP_Text label;
    public Button enlargeButton;
    public GameObject missingImage;
    public string MethodId { get; private set; }
    private ConceptImplementationMethodData method;
    private Action<ConceptImplementationMethodData> inspect;

    public void Bind(ConceptImplementationMethodData value, Action<ConceptImplementationMethodData> onInspect)
    {
        method = value;
        inspect = onInspect;
        MethodId = value?.methodId;
        if (label != null) label.text = value?.name ?? string.Empty;
        string path = value?.visual?.imageResourcePath;
        Sprite sprite = string.IsNullOrWhiteSpace(path) ? null : Resources.Load<Sprite>(path.Trim());
        if (thumbnail != null)
        {
            thumbnail.sprite = sprite;
            thumbnail.preserveAspect = true;
            thumbnail.enabled = sprite != null;
        }
        if (missingImage != null) missingImage.SetActive(sprite == null);
        if (enlargeButton != null)
        {
            enlargeButton.onClick.RemoveListener(OpenDiagram);
            enlargeButton.onClick.AddListener(OpenDiagram);
            enlargeButton.interactable = sprite != null && inspect != null;
        }
    }

    public float PreferredHeight(float width)
    {
        var layout = GetComponent<HorizontalLayoutGroup>();
        float horizontalPadding = layout != null ? layout.padding.horizontal : 0f;
        float verticalPadding = layout != null ? layout.padding.vertical : 0f;
        float gap = layout != null ? layout.spacing : 0f;
        float imageWidth = thumbnail != null ? LayoutUtility.GetPreferredWidth(thumbnail.rectTransform) : 0f;
        float imageHeight = thumbnail != null ? LayoutUtility.GetPreferredHeight(thumbnail.rectTransform) : 0f;
        float textHeight = label != null
            ? label.GetPreferredValues(label.text, Mathf.Max(1f, width - horizontalPadding - gap - imageWidth), 0f).y : 0f;
        return Mathf.Max(imageHeight, textHeight) + verticalPadding;
    }

    private void OpenDiagram()
    {
        if (method != null && thumbnail != null && thumbnail.sprite != null) inspect?.Invoke(method);
    }
}
