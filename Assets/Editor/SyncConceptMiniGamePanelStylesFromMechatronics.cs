#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SyncConceptMiniGamePanelStylesFromMechatronics
{
    private const string SourceScenePath = "Assets/Scenes/RoomMechantronics.unity";

    private static readonly string[] TargetScenePaths =
    {
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    [MenuItem("Tools/Training/Sync Concept Panel Styles From Mechatronics")]
    public static void Execute()
    {
        SyncConceptMiniGamePanelsFromMechatronics.Execute();
    }

    private static Dictionary<string, PanelTemplate> CaptureSourceTemplates()
    {
        EditorSceneManager.OpenScene(SourceScenePath);
        var templates = new Dictionary<string, PanelTemplate>();

        foreach (HotspotMinigameController controller in Object.FindObjectsByType<HotspotMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            CapturePanelTemplate("Hotspot", ResolvePanel(controller.instructionText, controller.transform), templates);

        foreach (SequenceMinigameController controller in Object.FindObjectsByType<SequenceMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            CapturePanelTemplate("Sequence", ResolvePanel(controller.instructionText, controller.transform), templates);

        foreach (AssemblyMinigameController controller in Object.FindObjectsByType<AssemblyMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            CapturePanelTemplate("Assembly", ResolvePanel(controller.instructionText, controller.transform), templates);

        return templates;
    }

    private static void CapturePanelTemplate(string key, RectTransform panel, Dictionary<string, PanelTemplate> templates)
    {
        if (panel == null)
            return;

        ProductDesignMiniGamePanelTheme theme = panel.GetComponent<ProductDesignMiniGamePanelTheme>();
        templates[key] = new PanelTemplate
        {
            ThemeJson = theme != null ? EditorJsonUtility.ToJson(theme) : string.Empty,
            Objects = CaptureHierarchy(panel)
        };
    }

    private static List<ObjectSnapshot> CaptureHierarchy(RectTransform root)
    {
        var snapshots = new List<ObjectSnapshot>();
        CaptureHierarchyRecursive(root, root, snapshots);
        return snapshots;
    }

    private static void CaptureHierarchyRecursive(RectTransform root, RectTransform current, List<ObjectSnapshot> snapshots)
    {
        snapshots.Add(ObjectSnapshot.Capture(root, current));

        foreach (Transform child in current)
        {
            if (child is RectTransform childRect)
                CaptureHierarchyRecursive(root, childRect, snapshots);
        }
    }

    private static void HideFeedbackRegionsInScene(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath);
        HideAllFeedbackRegions();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ApplyTemplatesToScene(string scenePath, Dictionary<string, PanelTemplate> templates)
    {
        var scene = EditorSceneManager.OpenScene(scenePath);

        foreach (HotspotMinigameController controller in Object.FindObjectsByType<HotspotMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyTemplate("Hotspot", ResolvePanel(controller.instructionText, controller.transform), templates);

        foreach (SequenceMinigameController controller in Object.FindObjectsByType<SequenceMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyTemplate("Sequence", ResolvePanel(controller.instructionText, controller.transform), templates);

        foreach (AssemblyMinigameController controller in Object.FindObjectsByType<AssemblyMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ApplyTemplate("Assembly", ResolvePanel(controller.instructionText, controller.transform), templates);

        HideAllFeedbackRegions();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"SyncConceptMiniGamePanelStylesFromMechatronics: applied styles to {scenePath}.");
    }

    private static void ApplyTemplate(string key, RectTransform panel, Dictionary<string, PanelTemplate> templates)
    {
        if (panel == null || !templates.TryGetValue(key, out PanelTemplate template))
            return;

        ProductDesignMiniGamePanelTheme targetTheme = panel.GetComponent<ProductDesignMiniGamePanelTheme>();
        if (targetTheme == null)
            targetTheme = panel.gameObject.AddComponent<ProductDesignMiniGamePanelTheme>();

        if (!string.IsNullOrEmpty(template.ThemeJson))
            EditorJsonUtility.FromJsonOverwrite(template.ThemeJson, targetTheme);

        foreach (ObjectSnapshot snapshot in template.Objects)
        {
            RectTransform target = ResolveSnapshotTarget(panel, snapshot);
            if (target == null)
                continue;

            snapshot.ApplyTo(target);
            EditorUtility.SetDirty(target.gameObject);
        }

        EditorUtility.SetDirty(targetTheme);
        EditorUtility.SetDirty(panel.gameObject);
    }

    private static RectTransform ResolveSnapshotTarget(RectTransform panel, ObjectSnapshot snapshot)
    {
        if (string.IsNullOrEmpty(snapshot.Path))
            return panel;

        Transform existing = panel.Find(snapshot.Path);
        if (existing != null && existing is RectTransform existingRect)
            return existingRect;

        if (!ShouldCreateMissingSnapshot(snapshot))
            return null;

        return CreateSnapshotPath(panel, snapshot.Path);
    }

    private static bool ShouldCreateMissingSnapshot(ObjectSnapshot snapshot)
    {
        string path = snapshot.Path ?? string.Empty;
        return path.Contains("Backplate")
            || path.Contains("Accent")
            || path.Contains("Style")
            || path.Contains("Decoration");
    }

    private static RectTransform CreateSnapshotPath(RectTransform panel, string path)
    {
        string[] parts = path.Split('/');
        Transform parent = panel;

        foreach (string part in parts)
        {
            Transform existing = parent.Find(part);
            if (existing != null)
            {
                parent = existing;
                continue;
            }

            GameObject child = new GameObject(part, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            parent = child.transform;
        }

        return parent as RectTransform;
    }

    private static void HideAllFeedbackRegions()
    {
        foreach (HotspotMinigameController controller in Object.FindObjectsByType<HotspotMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (SequenceMinigameController controller in Object.FindObjectsByType<SequenceMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (AssemblyMinigameController controller in Object.FindObjectsByType<AssemblyMinigameController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (RectTransform rect in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rect != null && rect.name == "FeedbackRegionBackplate")
                rect.gameObject.SetActive(false);
        }
    }

    private static RectTransform ResolvePanel(TMP_Text instructionText, Transform fallback)
    {
        if (instructionText != null && instructionText.transform.parent is RectTransform textParent)
            return textParent;

        return fallback as RectTransform;
    }

    private sealed class PanelTemplate
    {
        public string ThemeJson;
        public List<ObjectSnapshot> Objects;
    }

    private sealed class ObjectSnapshot
    {
        public string Path;
        public bool ActiveSelf;
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
        public Vector2 Pivot;
        public Vector2 AnchoredPosition;
        public Vector2 SizeDelta;
        public Vector2 OffsetMin;
        public Vector2 OffsetMax;
        public Vector3 LocalScale;
        public Quaternion LocalRotation;
        public int SiblingIndex;

        public bool HasImage;
        public Color ImageColor;
        public bool ImageRaycastTarget;
        public bool ImagePreserveAspect;

        public bool HasOutline;
        public Color OutlineColor;
        public Vector2 OutlineDistance;
        public bool OutlineUseGraphicAlpha;

        public bool HasShadow;
        public Color ShadowColor;
        public Vector2 ShadowDistance;
        public bool ShadowUseGraphicAlpha;

        public bool HasLayoutElement;
        public bool LayoutIgnore;

        public bool HasButton;
        public ColorBlock ButtonColors;

        public bool HasText;
        public Color TextColor;
        public float TextFontSize;
        public bool TextAutoSizing;
        public float TextFontSizeMin;
        public float TextFontSizeMax;
        public FontStyles TextFontStyle;
        public TextAlignmentOptions TextAlignment;
        public TextWrappingModes TextWrappingMode;
        public Vector4 TextMargin;
        public bool TextRaycastTarget;

        public static ObjectSnapshot Capture(RectTransform root, RectTransform current)
        {
            var snapshot = new ObjectSnapshot
            {
                Path = GetRelativePath(root, current),
                ActiveSelf = current.gameObject.activeSelf,
                AnchorMin = current.anchorMin,
                AnchorMax = current.anchorMax,
                Pivot = current.pivot,
                AnchoredPosition = current.anchoredPosition,
                SizeDelta = current.sizeDelta,
                OffsetMin = current.offsetMin,
                OffsetMax = current.offsetMax,
                LocalScale = current.localScale,
                LocalRotation = current.localRotation,
                SiblingIndex = current.GetSiblingIndex()
            };

            if (current.TryGetComponent(out Image image))
            {
                snapshot.HasImage = true;
                snapshot.ImageColor = image.color;
                snapshot.ImageRaycastTarget = image.raycastTarget;
                snapshot.ImagePreserveAspect = image.preserveAspect;
            }

            if (current.TryGetComponent(out Outline outline))
            {
                snapshot.HasOutline = true;
                snapshot.OutlineColor = outline.effectColor;
                snapshot.OutlineDistance = outline.effectDistance;
                snapshot.OutlineUseGraphicAlpha = outline.useGraphicAlpha;
            }

            Shadow shadow = GetPlainShadow(current.gameObject);
            if (shadow != null)
            {
                snapshot.HasShadow = true;
                snapshot.ShadowColor = shadow.effectColor;
                snapshot.ShadowDistance = shadow.effectDistance;
                snapshot.ShadowUseGraphicAlpha = shadow.useGraphicAlpha;
            }

            if (current.TryGetComponent(out LayoutElement layout))
            {
                snapshot.HasLayoutElement = true;
                snapshot.LayoutIgnore = layout.ignoreLayout;
            }

            if (current.TryGetComponent(out Button button))
            {
                snapshot.HasButton = true;
                snapshot.ButtonColors = button.colors;
            }

            if (current.TryGetComponent(out TMP_Text text))
            {
                snapshot.HasText = true;
                snapshot.TextColor = text.color;
                snapshot.TextFontSize = text.fontSize;
                snapshot.TextAutoSizing = text.enableAutoSizing;
                snapshot.TextFontSizeMin = text.fontSizeMin;
                snapshot.TextFontSizeMax = text.fontSizeMax;
                snapshot.TextFontStyle = text.fontStyle;
                snapshot.TextAlignment = text.alignment;
                snapshot.TextWrappingMode = text.textWrappingMode;
                snapshot.TextMargin = text.margin;
                snapshot.TextRaycastTarget = text.raycastTarget;
            }

            return snapshot;
        }

        public void ApplyTo(RectTransform target)
        {
            target.anchorMin = AnchorMin;
            target.anchorMax = AnchorMax;
            target.pivot = Pivot;
            target.anchoredPosition = AnchoredPosition;
            target.sizeDelta = SizeDelta;
            target.offsetMin = OffsetMin;
            target.offsetMax = OffsetMax;
            target.localScale = LocalScale;
            target.localRotation = LocalRotation;
            target.SetSiblingIndex(Mathf.Clamp(SiblingIndex, 0, target.parent != null ? target.parent.childCount - 1 : SiblingIndex));

            if (!string.IsNullOrEmpty(Path))
                target.gameObject.SetActive(ActiveSelf);

            ApplyImage(target);
            ApplyOutline(target);
            ApplyShadow(target);
            ApplyLayout(target);
            ApplyButton(target);
            ApplyText(target);
        }

        private void ApplyImage(RectTransform target)
        {
            if (!HasImage)
                return;

            Image image = target.GetComponent<Image>();
            if (image == null)
                image = target.gameObject.AddComponent<Image>();

            image.color = ImageColor;
            image.raycastTarget = ImageRaycastTarget;
            image.preserveAspect = ImagePreserveAspect;
        }

        private void ApplyOutline(RectTransform target)
        {
            if (!HasOutline)
                return;

            Outline outline = target.GetComponent<Outline>();
            if (outline == null)
                outline = target.gameObject.AddComponent<Outline>();

            outline.effectColor = OutlineColor;
            outline.effectDistance = OutlineDistance;
            outline.useGraphicAlpha = OutlineUseGraphicAlpha;
        }

        private void ApplyShadow(RectTransform target)
        {
            if (!HasShadow)
                return;

            Shadow shadow = GetOrAddPlainShadow(target.gameObject);
            shadow.effectColor = ShadowColor;
            shadow.effectDistance = ShadowDistance;
            shadow.useGraphicAlpha = ShadowUseGraphicAlpha;
        }

        private void ApplyLayout(RectTransform target)
        {
            if (!HasLayoutElement)
                return;

            LayoutElement layout = target.GetComponent<LayoutElement>();
            if (layout == null)
                layout = target.gameObject.AddComponent<LayoutElement>();

            layout.ignoreLayout = LayoutIgnore;
        }

        private void ApplyButton(RectTransform target)
        {
            if (!HasButton || !target.TryGetComponent(out Button button))
                return;

            button.colors = ButtonColors;
        }

        private void ApplyText(RectTransform target)
        {
            if (!HasText || !target.TryGetComponent(out TMP_Text text))
                return;

            text.color = TextColor;
            text.fontSize = TextFontSize;
            text.enableAutoSizing = TextAutoSizing;
            text.fontSizeMin = TextFontSizeMin;
            text.fontSizeMax = TextFontSizeMax;
            text.fontStyle = TextFontStyle;
            text.alignment = TextAlignment;
            text.textWrappingMode = TextWrappingMode;
            text.margin = TextMargin;
            text.raycastTarget = TextRaycastTarget;
        }

        private static string GetRelativePath(Transform root, Transform target)
        {
            if (target == root)
                return string.Empty;

            var parts = new Stack<string>();
            Transform current = target;
            while (current != null && current != root)
            {
                parts.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", parts);
        }

        private static Shadow GetPlainShadow(GameObject target)
        {
            Shadow[] shadows = target.GetComponents<Shadow>();
            foreach (Shadow shadow in shadows)
            {
                if (shadow != null && shadow.GetType() == typeof(Shadow))
                    return shadow;
            }

            return null;
        }

        private static Shadow GetOrAddPlainShadow(GameObject target)
        {
            Shadow existing = GetPlainShadow(target);
            return existing != null ? existing : target.AddComponent<Shadow>();
        }
    }
}
#endif
