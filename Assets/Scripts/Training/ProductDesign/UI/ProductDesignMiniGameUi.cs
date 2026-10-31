using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum ProductDesignChoiceIndicatorKind
{
    None,
    Radio,
    Checkbox
}

public static class ProductDesignMiniGameUi
{
    public const float OptionFontSize = 32f;
    public const float ButtonFontSize = 32f;
    public const float ContentFontSize = 32f;
    public const float IndicatorFontSize = 34f;
    public const float MinimumOptionHeight = 104f;
    public const float OptionVerticalPadding = 32f;

    public static readonly Color PanelBackgroundColor = new Color(0.12f, 0.15f, 0.18f, 1f);
    public static readonly Color SurfaceColor = new Color(0.11f, 0.13f, 0.16f, 1f);
    public static readonly Color SurfaceRaisedColor = new Color(0.145f, 0.17f, 0.205f, 1f);
    public static readonly Color SurfaceActiveColor = new Color(0.18f, 0.24f, 0.31f, 1f);
    public static readonly Color DropTargetColor = new Color(0.13f, 0.19f, 0.26f, 1f);
    public static readonly Color HeaderRegionColor = new Color(0.16f, 0.20f, 0.25f, 0.98f);
    public static readonly Color InstructionRegionColor = new Color(0.10f, 0.15f, 0.21f, 0.98f);
    public static readonly Color FeedbackRegionColor = new Color(0.18f, 0.16f, 0.12f, 0.98f);
    public static readonly Color ContentRegionColor = new Color(0.085f, 0.105f, 0.13f, 0.98f);
    public static readonly Color AccentColor = new Color(0.32f, 0.58f, 0.88f, 1f);
    public static readonly Color AccentGoldColor = new Color(0.95f, 0.72f, 0.22f, 1f);
    public static readonly Color SuccessColor = new Color(0.12f, 0.34f, 0.20f, 1f);
    public static readonly Color WarningColor = new Color(0.36f, 0.27f, 0.13f, 1f);
    public static readonly Color DangerColor = new Color(0.42f, 0.13f, 0.13f, 1f);
    public static readonly Color ModuleRequiredColor = new Color(0.12f, 0.21f, 0.29f, 1f);
    public static readonly Color ModuleOptionalColor = new Color(0.13f, 0.14f, 0.17f, 1f);
    public static readonly Color PrimaryTextColor = new Color(0.96f, 0.98f, 1f, 1f);
    public static readonly Color MutedTextColor = new Color(0.70f, 0.77f, 0.84f, 1f);
    private static readonly Color PanelBorderColor = new Color(0.38f, 0.53f, 0.68f, 0.38f);
    private static readonly Color StrongBorderColor = new Color(0.46f, 0.68f, 0.88f, 0.56f);
    private static readonly Color SurfaceBorderColor = new Color(0.74f, 0.86f, 0.96f, 0.18f);
    private static readonly Color InstructionBorderColor = new Color(0.40f, 0.64f, 0.88f, 0.36f);
    private static readonly Color FeedbackBorderColor = new Color(0.96f, 0.72f, 0.28f, 0.34f);
    private static readonly Color ContentBorderColor = new Color(0.42f, 0.52f, 0.62f, 0.28f);
    private static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.36f);
    private static readonly Color ButtonNormalColor = new Color(0.28f, 0.48f, 0.72f, 1f);
    private static readonly Color ButtonHighlightedColor = new Color(0.36f, 0.58f, 0.82f, 1f);
    private static readonly Color ButtonPressedColor = new Color(0.20f, 0.38f, 0.60f, 1f);
    private static readonly Color ButtonDisabledColor = new Color(0.42f, 0.42f, 0.42f, 1f);
    private static readonly Color IndicatorNormalColor = new Color(0.90f, 0.94f, 0.98f, 1f);
    private static readonly Color IndicatorSelectedColor = new Color(1f, 0.86f, 0.35f, 1f);
    private static readonly Color IndicatorDisabledColor = new Color(0.62f, 0.66f, 0.70f, 0.85f);
    private static readonly Regex RichTextSizeTagRegex = new Regex(@"<size=(\d+)(px)?>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static ProductDesignMiniGamePanelTheme FindTheme(Transform source)
    {
        return source != null
            ? source.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true)
            : null;
    }

    public static Color GetSurfaceColor(Transform source) => FindTheme(source)?.surfaceColor ?? SurfaceColor;
    public static Color GetSurfaceRaisedColor(Transform source) => FindTheme(source)?.surfaceRaisedColor ?? SurfaceRaisedColor;
    public static Color GetSurfaceActiveColor(Transform source) => FindTheme(source)?.surfaceActiveColor ?? SurfaceActiveColor;
    public static Color GetDropTargetColor(Transform source) => FindTheme(source)?.dropTargetColor ?? DropTargetColor;
    public static Color GetAccentColor(Transform source) => FindTheme(source)?.accentColor ?? AccentColor;
    public static Color GetAccentGoldColor(Transform source) => FindTheme(source)?.accentGoldColor ?? AccentGoldColor;
    public static Color GetSuccessColor(Transform source) => FindTheme(source)?.successColor ?? SuccessColor;
    public static Color GetWarningColor(Transform source) => FindTheme(source)?.warningColor ?? WarningColor;
    public static Color GetDangerColor(Transform source) => FindTheme(source)?.dangerColor ?? DangerColor;
    public static Color GetModuleRequiredColor(Transform source) => FindTheme(source)?.moduleRequiredColor ?? ModuleRequiredColor;
    public static Color GetModuleOptionalColor(Transform source) => FindTheme(source)?.moduleOptionalColor ?? ModuleOptionalColor;
    public static Color GetPrimaryTextColor(Transform source) => FindTheme(source)?.primaryTextColor ?? PrimaryTextColor;
    public static Color GetMutedTextColor(Transform source) => FindTheme(source)?.mutedTextColor ?? MutedTextColor;

    public static void ApplyPanelStyle(RectTransform panel)
    {
        if (panel == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(panel);
        Image image = panel.GetComponent<Image>();
        if (image != null)
            image.color = theme != null ? theme.panelBackgroundColor : PanelBackgroundColor;

        ApplyOutline(
            panel.gameObject,
            theme != null ? theme.panelBorderColor : PanelBorderColor,
            theme != null ? theme.panelBorderDistance : new Vector2(2f, -2f));
        ApplyShadow(
            panel.gameObject,
            theme != null ? theme.panelShadowColor : ShadowColor,
            theme != null ? theme.panelShadowDistance : new Vector2(0f, -4f));
    }

    public static void ApplyRaisedSurface(GameObject root)
    {
        ApplyRaisedSurface(root, GetSurfaceRaisedColor(root != null ? root.transform : null));
    }

    public static void ApplyRaisedSurface(GameObject root, Color fillColor)
    {
        if (root == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(root.transform);
        Image image = root.GetComponent<Image>();
        if (image != null)
        {
            image.color = fillColor;
            image.raycastTarget = true;
        }

        ApplyOutline(
            root,
            theme != null ? theme.surfaceBorderColor : SurfaceBorderColor,
            theme != null ? theme.surfaceBorderDistance : new Vector2(1.5f, -1.5f));
        ApplyShadow(
            root,
            theme != null ? theme.panelShadowColor : ShadowColor,
            theme != null ? theme.surfaceShadowDistance : new Vector2(0f, -2.5f));
    }

    public static void ApplyInsetSurface(GameObject root)
    {
        if (root == null)
            return;

        Image image = root.GetComponent<Image>();
        if (image != null)
        {
            image.color = GetDropTargetColor(root.transform);
            image.raycastTarget = true;
        }

        ProductDesignMiniGamePanelTheme theme = FindTheme(root.transform);
        ApplyOutline(root, theme != null ? theme.headerBorderColor : StrongBorderColor, new Vector2(1f, -1f));
    }

    public static void ApplyCompactButtonStyle(Button button)
    {
        if (button == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(button.transform);
        Color normalColor = theme != null ? theme.compactButtonNormalColor : SurfaceActiveColor;
        Color highlightedColor = theme != null ? theme.compactButtonHighlightedColor : new Color(0.23f, 0.33f, 0.43f, 1f);
        Color pressedColor = theme != null ? theme.compactButtonPressedColor : new Color(0.10f, 0.17f, 0.24f, 1f);

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = normalColor;

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = pressedColor;
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.24f, 0.26f, 0.28f, 0.85f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        ApplyOutline(button.gameObject, theme != null ? theme.surfaceBorderColor : SurfaceBorderColor, new Vector2(1f, -1f));
        ApplyShadow(button.gameObject, new Color(0f, 0f, 0f, 0.24f), new Vector2(0f, -1.5f));

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.color = GetPrimaryTextColor(button.transform);
            label.fontSize = Mathf.Max(label.fontSize, ButtonFontSize);
        }
    }

    public static void ApplyDangerButtonStyle(Button button)
    {
        if (button == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(button.transform);
        Color dangerColor = theme != null ? theme.dangerButtonColor : DangerColor;
        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = dangerColor;

        ColorBlock colors = button.colors;
        colors.normalColor = dangerColor;
        colors.highlightedColor = new Color(0.64f, 0.20f, 0.18f, 1f);
        colors.pressedColor = new Color(0.28f, 0.08f, 0.08f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.28f, 0.18f, 0.18f, 0.85f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        ApplyOutline(button.gameObject, new Color(1f, 0.82f, 0.72f, 0.22f), new Vector2(1f, -1f));

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.color = Color.white;
            label.fontSize = Mathf.Max(label.fontSize, ButtonFontSize);
        }
    }

    public static void ApplyPortButtonStyle(Button button, bool isOutput)
    {
        if (button == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(button.transform);
        Color normal = isOutput
            ? (theme != null ? theme.outputPortColor : new Color(0.88f, 0.55f, 0.20f, 1f))
            : (theme != null ? theme.inputPortColor : new Color(0.12f, 0.58f, 0.52f, 1f));
        Color highlighted = isOutput
            ? (theme != null ? theme.outputPortHighlightedColor : new Color(1f, 0.70f, 0.28f, 1f))
            : (theme != null ? theme.inputPortHighlightedColor : new Color(0.18f, 0.72f, 0.65f, 1f));
        Color pressed = isOutput
            ? (theme != null ? theme.outputPortPressedColor : new Color(0.68f, 0.38f, 0.10f, 1f))
            : (theme != null ? theme.inputPortPressedColor : new Color(0.08f, 0.42f, 0.38f, 1f));

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = normal;

        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = highlighted;
        colors.pressedColor = pressed;
        colors.selectedColor = highlighted;
        colors.disabledColor = new Color(0.34f, 0.34f, 0.34f, 0.9f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        ApplyOutline(button.gameObject, new Color(1f, 1f, 1f, 0.22f), new Vector2(1f, -1f));
    }

    public static void ApplyAccentRail(Transform parent)
    {
        if (parent == null || parent.Find("AccentRail") != null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(parent);
        GameObject rail = new GameObject("AccentRail", typeof(RectTransform), typeof(Image));
        rail.transform.SetParent(parent, false);

        RectTransform rect = rail.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.16f);
        rect.anchorMax = new Vector2(0f, 0.84f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 0f);
        rect.sizeDelta = new Vector2(theme != null ? theme.accentRailWidth : 5f, 0f);

        Image image = rail.GetComponent<Image>();
        image.color = theme != null ? theme.accentRailColor : new Color(0.38f, 0.66f, 0.94f, 0.78f);
        image.raycastTarget = false;
    }

    public static void ApplyFeedbackTextStyle(TMP_Text text)
    {
        if (text == null || FindScrollableFeedback(text) != null)
            return;

        ApplyContentTextStyle(text);
        text.color = GetPrimaryTextColor(text.transform);
    }

    public static void ApplyInstructionRegionStyle(TMP_Text text)
    {
        ProductDesignMiniGamePanelTheme theme = FindTheme(text != null ? text.transform : null);
        ApplyTextRegionStyle(
            text,
            "InstructionRegionBackplate",
            theme != null ? theme.instructionRegionColor : InstructionRegionColor,
            theme != null ? theme.instructionBorderColor : InstructionBorderColor,
            theme != null ? theme.textRegionPadding : new Vector2(18f, 12f),
            false);
    }

    public static void ApplyFeedbackRegionStyle(TMP_Text text)
    {
        ScrollableMiniGameFeedback scrollable = FindScrollableFeedback(text);
        if (scrollable != null)
        {
            scrollable.SetVisible(HasFeedbackText(text));
            return;
        }

        ProductDesignMiniGamePanelTheme theme = FindTheme(text != null ? text.transform : null);
        ApplyTextRegionStyle(
            text,
            "FeedbackRegionBackplate",
            theme != null ? theme.feedbackRegionColor : FeedbackRegionColor,
            theme != null ? theme.feedbackBorderColor : FeedbackBorderColor,
            theme != null ? theme.textRegionPadding : new Vector2(18f, 12f),
            false);
        SetFeedbackRegionVisible(text, HasFeedbackText(text));
    }

    public static void SetFeedbackMessage(TMP_Text text, string message)
    {
        if (text == null)
            return;

        ScrollableMiniGameFeedback scrollable = FindScrollableFeedback(text);
        if (scrollable != null)
        {
            scrollable.SetMessage(message);
            return;
        }

        text.text = message ?? string.Empty;
        SetFeedbackRegionVisible(text, HasFeedbackText(text));
    }

    public static void SetFeedbackRegionVisible(TMP_Text text, bool visible)
    {
        if (text == null)
            return;

        ScrollableMiniGameFeedback scrollable = FindScrollableFeedback(text);
        if (scrollable != null)
        {
            scrollable.SetVisible(visible);
            return;
        }

        EnsureSiblingBackplateStructure(text, "FeedbackRegionBackplate");
        SetBackplateVisible(text, "FeedbackRegionBackplate", visible);
        if (!text.gameObject.activeSelf)
            text.gameObject.SetActive(true);
    }

    public static void ApplyContentRegionStyle(GameObject root)
    {
        ProductDesignMiniGamePanelTheme theme = FindTheme(root != null ? root.transform : null);
        ApplyRegionSurface(
            root,
            theme != null ? theme.contentRegionColor : ContentRegionColor,
            theme != null ? theme.contentBorderColor : ContentBorderColor,
            false);
    }

    public static void ApplyScrollRegionStyle(RectTransform content)
    {
        if (content == null)
            return;

        Transform current = content;
        for (int i = 0; i < 5 && current != null; i++)
        {
            if (current.GetComponent<ScrollRect>() != null)
            {
                ApplyContentRegionStyle(current.gameObject);
                return;
            }

            current = current.parent;
        }
    }

    public static void ApplyHeaderRegionStyles(RectTransform panel, params TMP_Text[] excludedTexts)
    {
        if (panel == null)
            return;

        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true);
        ProductDesignMiniGamePanelTheme theme = FindTheme(panel);
        foreach (TMP_Text text in texts)
        {
            if (!IsHeaderCandidate(text) || IsExcludedText(text, excludedTexts)
                || text.GetComponentInParent<ScrollableMiniGameFeedback>(true) != null)
                continue;

            ApplyTextRegionStyle(
                text,
                text.name + "_HeaderBackplate",
                theme != null ? theme.headerRegionColor : HeaderRegionColor,
                theme != null ? theme.headerBorderColor : StrongBorderColor,
                theme != null ? theme.headerPadding : new Vector2(16f, 10f),
                true);
        }
    }

    public static void ApplyReadableTextFloor(RectTransform root, Transform excludedRoot = null)
    {
        if (root == null)
            return;

        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        foreach (TMP_Text text in texts)
        {
            if (text == null || (excludedRoot != null && text.transform.IsChildOf(excludedRoot))
                || text.GetComponentInParent<ScrollableMiniGameFeedback>(true) != null)
                continue;

            text.fontSize = Mathf.Max(text.fontSize, ContentFontSize);
            text.text = EnsureRichTextSizeFloor(text.text);
            if (text.enableAutoSizing)
            {
                text.fontSizeMin = Mathf.Max(text.fontSizeMin, ContentFontSize);
                text.fontSizeMax = Mathf.Max(text.fontSizeMax, ContentFontSize);
            }
        }
    }

    public static void ApplyCommandButtonStyle(Button button)
    {
        if (button == null)
            return;

        ProductDesignMiniGamePanelTheme theme = FindTheme(button.transform);
        Color normalColor = theme != null ? theme.commandButtonNormalColor : ButtonNormalColor;
        Color highlightedColor = theme != null ? theme.commandButtonHighlightedColor : ButtonHighlightedColor;
        Color pressedColor = theme != null ? theme.commandButtonPressedColor : ButtonPressedColor;
        Color disabledColor = theme != null ? theme.commandButtonDisabledColor : ButtonDisabledColor;

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = normalColor;

        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = highlightedColor;
        colors.pressedColor = pressedColor;
        colors.selectedColor = highlightedColor;
        colors.disabledColor = disabledColor;
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.color = Color.white;
            label.fontSize = Mathf.Max(label.fontSize, ButtonFontSize);
        }

        ApplyOutline(button.gameObject, theme != null ? theme.headerBorderColor : StrongBorderColor, new Vector2(1f, -1f));
        ApplyShadow(button.gameObject, new Color(0f, 0f, 0f, 0.26f), new Vector2(0f, -2f));
    }

    public static void ApplyCommandButtonStyle(params Button[] buttons)
    {
        if (buttons == null)
            return;

        foreach (Button button in buttons)
            ApplyCommandButtonStyle(button);
    }

    public static void SetChoiceIndicator(GameObject root, TMP_Text label, ProductDesignChoiceIndicatorKind kind, bool isOn, bool disabled = false)
    {
        if (root == null || kind == ProductDesignChoiceIndicatorKind.None)
            return;

        RectTransform indicator = GetOrCreateIndicator(root.transform);
        ApplyIndicatorVisual(indicator, kind, isOn, disabled);

        if (label != null)
        {
            ApplyOptionLabelStyle(label);
            ReserveIndicatorSpace(label.rectTransform);
        }
    }

    public static void ApplyOptionLabelStyle(TMP_Text label)
    {
        if (label == null)
            return;

        label.fontSize = Mathf.Max(label.fontSize, OptionFontSize);
        label.textWrappingMode = TextWrappingModes.Normal;
    }

    public static void ApplyContentTextStyle(TMP_Text text)
    {
        if (text == null)
            return;

        text.fontSize = Mathf.Max(text.fontSize, ContentFontSize);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.text = EnsureRichTextSizeFloor(text.text);
    }

    public static string EnsureRichTextSizeFloor(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return RichTextSizeTagRegex.Replace(value, match =>
        {
            if (!int.TryParse(match.Groups[1].Value, out int size) || size >= ContentFontSize)
                return match.Value;

            return $"<size={(int)ContentFontSize}{match.Groups[2].Value}>";
        });
    }

    public static void ResizeOptionToFitText(GameObject root, TMP_Text label, float minimumHeight = MinimumOptionHeight)
    {
        if (root == null || label == null)
            return;

        RectTransform rootRect = root.GetComponent<RectTransform>();
        if (rootRect == null)
            return;

        ApplyOptionLabelStyle(label);
        label.ForceMeshUpdate();

        float textWidth = Mathf.Max(120f, label.rectTransform.rect.width);
        if (textWidth <= 120f)
            textWidth = Mathf.Max(120f, rootRect.rect.width - 72f);

        Vector2 preferred = label.GetPreferredValues(label.text, textWidth, 0f);
        float targetHeight = Mathf.Max(minimumHeight, preferred.y + OptionVerticalPadding);

        rootRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetHeight);

        LayoutElement layout = root.GetComponent<LayoutElement>();
        if (layout != null)
        {
            layout.minHeight = targetHeight;
            layout.preferredHeight = targetHeight;
        }
    }

    private static RectTransform GetOrCreateIndicator(Transform root)
    {
        Transform existing = root.Find("ChoiceIndicator");
        if (existing != null && existing.TryGetComponent(out RectTransform existingRect))
        {
            EnsureIndicatorChildren(existingRect);
            return existingRect;
        }

        GameObject marker = new GameObject("ChoiceIndicator", typeof(RectTransform));
        marker.transform.SetParent(root, false);

        RectTransform rect = marker.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(24f, 0f);
        rect.sizeDelta = new Vector2(46f, 46f);

        EnsureIndicatorChildren(rect);
        return rect;
    }

    private static void EnsureIndicatorChildren(RectTransform indicator)
    {
        TMP_Text legacyText = indicator.GetComponent<TMP_Text>();
        if (legacyText != null)
            legacyText.enabled = false;

        if (indicator.Find("RadioText") == null)
        {
            GameObject radio = new GameObject("RadioText", typeof(RectTransform), typeof(TextMeshProUGUI));
            radio.transform.SetParent(indicator, false);
            Stretch(radio.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text text = radio.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = IndicatorFontSize;
            text.raycastTarget = false;
        }

        RectTransform box = indicator.Find("CheckboxGraphic") as RectTransform;
        if (box == null)
        {
            GameObject boxObject = new GameObject("CheckboxGraphic", typeof(RectTransform));
            boxObject.transform.SetParent(indicator, false);
            box = boxObject.GetComponent<RectTransform>();
            Stretch(box, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        if (box.Find("BoxFill") == null)
            CreateFill(box, "BoxFill");

        if (box.Find("BoxTop") == null)
            CreateLine(box, "BoxTop", new Vector2(0.5f, 0.84f), new Vector2(34f, 4f), 0f);
        if (box.Find("BoxBottom") == null)
            CreateLine(box, "BoxBottom", new Vector2(0.5f, 0.16f), new Vector2(34f, 4f), 0f);
        if (box.Find("BoxLeft") == null)
            CreateLine(box, "BoxLeft", new Vector2(0.16f, 0.5f), new Vector2(4f, 34f), 0f);
        if (box.Find("BoxRight") == null)
            CreateLine(box, "BoxRight", new Vector2(0.84f, 0.5f), new Vector2(4f, 34f), 0f);
    }

    private static void ApplyIndicatorVisual(RectTransform indicator, ProductDesignChoiceIndicatorKind kind, bool isOn, bool disabled)
    {
        Transform radio = indicator.Find("RadioText");
        Transform checkbox = indicator.Find("CheckboxGraphic");
        Color normalColor = disabled ? IndicatorDisabledColor : IndicatorNormalColor;
        Color selectedColor = disabled ? IndicatorDisabledColor : IndicatorSelectedColor;

        if (radio != null)
        {
            bool showRadio = kind == ProductDesignChoiceIndicatorKind.Radio;
            radio.gameObject.SetActive(showRadio);
            if (showRadio && radio.TryGetComponent(out TMP_Text text))
            {
                text.text = ((char)(isOn ? 0x25CF : 0x25CB)).ToString();
                text.color = isOn ? selectedColor : normalColor;
            }
        }

        if (checkbox == null)
            return;

        bool showCheckbox = kind == ProductDesignChoiceIndicatorKind.Checkbox;
        checkbox.gameObject.SetActive(showCheckbox);
        if (!showCheckbox)
            return;

        SetLineColor(checkbox, "BoxTop", normalColor);
        SetLineColor(checkbox, "BoxBottom", normalColor);
        SetLineColor(checkbox, "BoxLeft", normalColor);
        SetLineColor(checkbox, "BoxRight", normalColor);

        SetLineVisible(checkbox, "BoxFill", isOn);
        SetLineColor(checkbox, "BoxFill", selectedColor);
        SetLineVisible(checkbox, "CheckShort", false);
        SetLineVisible(checkbox, "CheckLong", false);
    }

    private static void CreateFill(RectTransform parent, string name)
    {
        GameObject fill = new GameObject(name, typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(parent, false);

        RectTransform rect = fill.GetComponent<RectTransform>();
        Stretch(rect, new Vector2(0.28f, 0.28f), new Vector2(0.72f, 0.72f), Vector2.zero, Vector2.zero);

        Image image = fill.GetComponent<Image>();
        image.raycastTarget = false;
        fill.SetActive(false);
    }

    private static void CreateLine(RectTransform parent, string name, Vector2 anchor, Vector2 size, float rotation)
    {
        GameObject line = new GameObject(name, typeof(RectTransform), typeof(Image));
        line.transform.SetParent(parent, false);

        RectTransform rect = line.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
        rect.localEulerAngles = new Vector3(0f, 0f, rotation);

        Image image = line.GetComponent<Image>();
        image.raycastTarget = false;
    }

    private static void SetLineVisible(Transform parent, string name, bool visible)
    {
        Transform line = parent.Find(name);
        if (line != null)
            line.gameObject.SetActive(visible);
    }

    private static void SetLineColor(Transform parent, string name, Color color)
    {
        Transform line = parent.Find(name);
        if (line != null && line.TryGetComponent(out Image image))
            image.color = color;
    }

    private static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void ReserveIndicatorSpace(RectTransform labelRect)
    {
        if (labelRect == null)
            return;

        Vector2 offsetMin = labelRect.offsetMin;
        if (offsetMin.x < 54f)
            labelRect.offsetMin = new Vector2(54f, offsetMin.y);
    }

    private static void ApplyTextRegionStyle(
        TMP_Text text,
        string backplateName,
        Color fillColor,
        Color borderColor,
        Vector2 padding,
        bool titleStyle)
    {
        if (text == null || text.rectTransform == null || text.transform.parent == null)
            return;

        if (titleStyle)
            text.fontStyle |= FontStyles.Bold;
        else
            ApplyFeedbackTextStyle(text);

        ProductDesignMiniGamePanelTheme theme = FindTheme(text.transform);
        text.color = theme != null ? theme.primaryTextColor : PrimaryTextColor;
        EnsureSiblingBackplateStructure(text, backplateName);

        Transform parent = text.transform.parent;
        RectTransform textRect = text.rectTransform;
        RectTransform backplate = GetOrCreateBackplate(parent, backplateName);

        backplate.anchorMin = textRect.anchorMin;
        backplate.anchorMax = textRect.anchorMax;
        backplate.pivot = textRect.pivot;
        backplate.anchoredPosition = textRect.anchoredPosition;
        backplate.sizeDelta = textRect.sizeDelta;
        backplate.offsetMin = textRect.offsetMin - padding;
        backplate.offsetMax = textRect.offsetMax + padding;
        backplate.localScale = Vector3.one;
        backplate.localRotation = Quaternion.identity;
        ApplyBackplateVisual(backplate, fillColor, borderColor);

        int textIndex = text.transform.GetSiblingIndex();
        int backplateIndex = backplate.transform.GetSiblingIndex();
        int targetBackplateIndex = backplateIndex < textIndex ? textIndex - 1 : textIndex;
        backplate.SetSiblingIndex(Mathf.Max(0, targetBackplateIndex));
        text.transform.SetSiblingIndex(Mathf.Min(backplate.GetSiblingIndex() + 1, parent.childCount - 1));
    }

    private static RectTransform GetOrCreateBackplate(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null && existing.TryGetComponent(out RectTransform existingRect))
            return existingRect;

        GameObject backplate = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        backplate.transform.SetParent(parent, false);
        LayoutElement layout = backplate.GetComponent<LayoutElement>();
        layout.ignoreLayout = true;
        return backplate.GetComponent<RectTransform>();
    }

    private static void EnsureSiblingBackplateStructure(TMP_Text text, string backplateName)
    {
        if (text == null || text.transform.parent == null)
            return;

        Transform wrappingBackplate = text.transform.parent;
        if (!string.Equals(wrappingBackplate.name, backplateName, System.StringComparison.Ordinal)
            || wrappingBackplate.parent == null
            || wrappingBackplate.GetComponent<RectTransform>() == null)
        {
            return;
        }

        RectTransform backplateRect = (RectTransform)wrappingBackplate;
        RectTransform textRect = text.rectTransform;
        Transform targetParent = wrappingBackplate.parent;
        int siblingIndex = wrappingBackplate.GetSiblingIndex();

        Vector2 anchorMin = backplateRect.anchorMin;
        Vector2 anchorMax = backplateRect.anchorMax;
        Vector2 pivot = backplateRect.pivot;
        Vector2 anchoredPosition = backplateRect.anchoredPosition;
        Vector2 sizeDelta = backplateRect.sizeDelta;
        Vector2 offsetMin = backplateRect.offsetMin;
        Vector2 offsetMax = backplateRect.offsetMax;

        text.transform.SetParent(targetParent, false);
        text.transform.SetSiblingIndex(Mathf.Min(siblingIndex + 1, targetParent.childCount - 1));
        text.gameObject.SetActive(true);

        textRect.anchorMin = anchorMin;
        textRect.anchorMax = anchorMax;
        textRect.pivot = pivot;
        textRect.anchoredPosition = anchoredPosition;
        textRect.sizeDelta = sizeDelta;
        textRect.offsetMin = offsetMin;
        textRect.offsetMax = offsetMax;
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;
    }

    private static void ApplyBackplateVisual(RectTransform backplate, Color fillColor, Color borderColor)
    {
        if (backplate == null)
            return;

        Image image = backplate.GetComponent<Image>();
        if (image == null)
            image = backplate.gameObject.AddComponent<Image>();

        image.color = fillColor;
        image.raycastTarget = false;

        ApplyOutline(backplate.gameObject, borderColor, new Vector2(1.5f, -1.5f));
        ApplyShadow(backplate.gameObject, new Color(0f, 0f, 0f, 0.18f), new Vector2(0f, -1.5f));
    }

    private static void ApplyRegionSurface(GameObject root, Color fillColor, Color borderColor, bool raised)
    {
        if (root == null || root.GetComponent<RectTransform>() == null)
            return;

        Image image = root.GetComponent<Image>();
        bool addedImage = false;
        if (image == null)
        {
            image = root.AddComponent<Image>();
            addedImage = true;
        }

        image.color = fillColor;
        if (addedImage)
            image.raycastTarget = false;

        ApplyOutline(root, borderColor, new Vector2(1.5f, -1.5f));
        if (raised)
            ApplyShadow(root, ShadowColor, new Vector2(0f, -2f));
    }

    private static bool IsExcludedText(TMP_Text candidate, TMP_Text[] excludedTexts)
    {
        if (candidate == null || excludedTexts == null)
            return false;

        foreach (TMP_Text excluded in excludedTexts)
            if (candidate == excluded)
                return true;

        return false;
    }

    private static bool IsHeaderCandidate(TMP_Text text)
    {
        if (text == null)
            return false;

        string name = text.name.ToLowerInvariant();
        if (name.Contains("title") || name.Contains("header"))
            return true;

        string value = text.text != null ? text.text.Trim().ToLowerInvariant() : string.Empty;
        return value == "hotspot"
            || value.Contains("matching")
            || value.Contains("sequence")
            || value.Contains("assembly");
    }

    private static bool HasFeedbackText(TMP_Text text)
    {
        return text != null && !string.IsNullOrWhiteSpace(text.text);
    }

    private static ScrollableMiniGameFeedback FindScrollableFeedback(TMP_Text text)
    {
        if (text == null)
            return null;

        ScrollableMiniGameFeedback feedback = text.GetComponentInParent<ScrollableMiniGameFeedback>(true);
        return feedback != null && feedback.feedbackText == text ? feedback : null;
    }

    private static void SetBackplateVisible(TMP_Text text, string backplateName, bool visible)
    {
        if (text == null || text.transform.parent == null)
            return;

        Transform backplate = text.transform.parent.Find(backplateName);
        if (backplate != null && backplate.gameObject.activeSelf != visible)
            backplate.gameObject.SetActive(visible);
    }

    private static void ApplyOutline(GameObject root, Color color, Vector2 distance)
    {
        if (root == null || root.GetComponent<Graphic>() == null)
            return;

        Outline outline = root.GetComponent<Outline>();
        if (outline == null)
            outline = root.AddComponent<Outline>();

        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static void ApplyShadow(GameObject root, Color color, Vector2 distance)
    {
        if (root == null || root.GetComponent<Graphic>() == null)
            return;

        Shadow shadow = GetOrAddPlainShadow(root);
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    private static Shadow GetOrAddPlainShadow(GameObject root)
    {
        Shadow[] effects = root.GetComponents<Shadow>();
        foreach (Shadow effect in effects)
        {
            if (effect != null && effect.GetType() == typeof(Shadow))
                return effect;
        }

        return root.AddComponent<Shadow>();
    }
}
