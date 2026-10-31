using System;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CoplayCloudFallback
{
    public static string AlignOfflineControls()
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) throw new InvalidOperationException("Editor is busy.");
        const string path = "Assets/Scenes/GameScene.unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        bool wasDirty = scene.isDirty;
        try
        {
            GameAudioSettingsPanel panel = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var candidate in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                    if (candidate.panelRoot != null) panel = candidate;
            if (panel == null) throw new InvalidOperationException("Audio panel missing.");
            var reference = panel.ttsEnabledToggle;
            if (reference == null) reference = panel.panelRoot.transform.Find("Panel/TtsEnabledToggle").GetComponent<Toggle>();
            var controls = panel.panelRoot.GetComponentInChildren<TtsModeControls>(true);
            var prefabRoot = PrefabUtility.LoadPrefabContents(SetupOfflineTts.PrefabPath);
            try
            {
                AlignRow(prefabRoot.GetComponent<TtsModeControls>(), reference, false);
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, SetupOfflineTts.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefabRoot); }
            AlignRow(controls, reference, true);
            ValidateRow(controls, reference);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasDirty) EditorSceneManager.SaveScene(scene);
            return "OFFLINE_ALIGNMENT_PASS: offline row matches Human Voice checkbox/checkmark/font/label alignment. "
                + (wasDirty ? "GameScene already had unsaved changes; left open and not saved." : "Saved targeted GameScene and prefab edits.");
        }
        finally { if (opened && !wasDirty) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void AlignRow(TtsModeControls controls, Toggle reference, bool sceneInstance)
    {
        var target = controls.offlineToggle;
        var root = (RectTransform)controls.transform;
        var label = controls.transform.Find("Offline mode").GetComponent<TMP_Text>();
        var sourceLabel = reference.GetComponentInChildren<TMP_Text>(true);
        var targetRect = (RectTransform)target.transform;
        var sourceRect = (RectTransform)reference.transform;
        var changed = new UnityEngine.Object[] { targetRect, target.targetGraphic.rectTransform, target.graphic.rectTransform, label, label.rectTransform };
        if (sceneInstance) Undo.RecordObjects(changed, "Align offline voice control");
        float rowY = label.rectTransform.anchoredPosition.y;
        CopyRect(targetRect, sourceRect);
        Vector3 referencePosition = sceneInstance ? root.InverseTransformPoint(sourceRect.position)
            : sourceRect.localPosition - root.localPosition;
        targetRect.anchoredPosition = new Vector2(referencePosition.x, rowY);
        CopyRect(target.targetGraphic.rectTransform, reference.targetGraphic.rectTransform);
        CopyRect(target.graphic.rectTransform, reference.graphic.rectTransform);
        var textRect = label.rectTransform;
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.pivot = sourceLabel.rectTransform.pivot;
        textRect.sizeDelta = sourceLabel.rectTransform.rect.size;
        textRect.localScale = sourceLabel.rectTransform.localScale;
        textRect.anchoredPosition = targetRect.anchoredPosition + (Vector2)sourceLabel.rectTransform.localPosition;
        label.font = sourceLabel.font;
        label.fontSize = sourceLabel.fontSize;
        label.fontStyle = sourceLabel.fontStyle;
        label.alignment = sourceLabel.alignment;
        label.enableAutoSizing = sourceLabel.enableAutoSizing;
        label.textWrappingMode = sourceLabel.textWrappingMode;
        label.characterSpacing = sourceLabel.characterSpacing;
        foreach (var item in changed)
        {
            EditorUtility.SetDirty(item);
            if (sceneInstance && PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
    }

    private static void CopyRect(RectTransform target, RectTransform source)
    {
        target.anchorMin = source.anchorMin;
        target.anchorMax = source.anchorMax;
        target.pivot = source.pivot;
        target.sizeDelta = source.sizeDelta;
        target.anchoredPosition = source.anchoredPosition;
        target.localScale = source.localScale;
        target.localRotation = source.localRotation;
    }

    private static void ValidateRow(TtsModeControls controls, Toggle reference)
    {
        var label = controls.transform.Find("Offline mode").GetComponent<TMP_Text>();
        var sourceLabel = reference.GetComponentInChildren<TMP_Text>(true);
        var parent = (RectTransform)reference.transform.parent;
        var targetBox = controls.offlineToggle.targetGraphic.rectTransform;
        var sourceBox = reference.targetGraphic.rectTransform;
        if (Mathf.Abs(parent.InverseTransformPoint(targetBox.position).x - parent.InverseTransformPoint(sourceBox.position).x) > 0.1f
            || Vector2.Distance(targetBox.rect.size, sourceBox.rect.size) > 0.1f
            || Vector2.Distance(controls.offlineToggle.graphic.rectTransform.rect.size, reference.graphic.rectTransform.rect.size) > 0.1f
            || Mathf.Abs(label.fontSize - sourceLabel.fontSize) > 0.1f
            || Mathf.Abs(parent.InverseTransformPoint(label.rectTransform.position).x - parent.InverseTransformPoint(sourceLabel.rectTransform.position).x) > 0.1f)
            throw new InvalidOperationException("Offline row does not match Human Voice alignment or dimensions.");
    }

    public static string InspectAlignment()
    {
        var result = new StringBuilder();
        var scene = SceneManager.GetSceneByPath("Assets/Scenes/GameScene.unity");
        bool preview = !scene.isLoaded;
        if (preview) scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/GameScene.unity");
        try
        {
            result.AppendLine("GameScene dirty=" + scene.isDirty + " preview=" + preview);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var settings in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                {
                    foreach (var rect in settings.panelRoot.GetComponentsInChildren<RectTransform>(true))
                    {
                        if (rect.GetComponent<Slider>() != null) continue;
                        var text = rect.GetComponent<TMP_Text>();
                        var toggle = rect.GetComponent<Toggle>();
                        if (text == null && toggle == null && rect.name != "Background" && rect.name != "Checkmark" && rect.name != "TtsModeControls") continue;
                        result.AppendLine(rect.parent.name + "/" + rect.name + " pos=" + rect.anchoredPosition + " size=" + rect.sizeDelta
                            + " rect=" + rect.rect + " anchor=" + rect.anchorMin + ":" + rect.anchorMax + " scale=" + rect.localScale
                            + (text != null ? " text=" + text.text + " font=" + text.fontSize + " align=" + text.alignment : ""));
                    }
                }
        }
        finally { if (preview) EditorSceneManager.ClosePreviewScene(scene); }
        return result.ToString();
    }

    public static string Inspect()
    {
        var result = new StringBuilder();
        result.AppendLine("Playing=" + EditorApplication.isPlaying + " Compiling=" + EditorApplication.isCompiling);
        for (int i = 0; i < SceneManager.sceneCount; i++)
            result.AppendLine(SceneManager.GetSceneAt(i).path + " dirty=" + SceneManager.GetSceneAt(i).isDirty);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SetupOfflineTts.PrefabPath);
        foreach (RectTransform rect in prefab.GetComponentsInChildren<RectTransform>(true))
            if (rect.parent == prefab.transform || rect == prefab.transform)
                result.AppendLine(rect.name + " position=" + rect.anchoredPosition + " size=" + rect.sizeDelta);
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/GameScene.unity");
        try
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var panel in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                    foreach (var rect in panel.panelRoot.GetComponentsInChildren<RectTransform>(true))
                        if (rect.name == "Panel" || rect.name == "TtsModeControls")
                            result.AppendLine("Scene " + rect.name + " position=" + rect.anchoredPosition + " size=" + rect.sizeDelta);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        return result.ToString();
    }

    public static string AddRetryControl()
    {
        var root = PrefabUtility.LoadPrefabContents(SetupOfflineTts.PrefabPath);
        try
        {
            var view = root.GetComponent<TtsModeControls>();
            if (view.retryCloudButton == null)
            {
                var rect = new GameObject("RetryCloud", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<RectTransform>();
                rect.SetParent(root.transform, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(110, 28);
                rect.anchoredPosition = new Vector2(156, -57);
                var image = rect.GetComponent<Image>();
                image.color = new Color(0.23f, 0.27f, 0.29f);
                var button = rect.GetComponent<Button>();
                button.targetGraphic = image;
                var textRect = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
                textRect.SetParent(rect, false);
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(6, 2);
                textRect.offsetMax = new Vector2(-6, -2);
                var label = textRect.GetComponent<TextMeshProUGUI>();
                label.text = "Retry cloud";
                label.font = view.statusLabel.font;
                label.fontSize = 14;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                view.retryCloudButton = button;
                view.statusLabel.rectTransform.anchoredPosition = new Vector2(-62, -57);
                view.statusLabel.rectTransform.sizeDelta = new Vector2(300, 24);
                view.statusLabel.fontSize = 14;
                view.statusLabel.alignment = TextAlignmentOptions.MidlineLeft;
                rect.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, SetupOfflineTts.PrefabPath);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return "Retry cloud added to existing prefab; scene layouts and existing controls preserved.";
    }

    public static string CreateNotice()
    {
        const string path = "Assets/Resources/UI/Audio/TtsAvailabilityNotice.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return "Notice already exists; preserved.";
        var root = new GameObject("TtsAvailabilityNotice", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        try
        {
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 210;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(root.transform, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1);
            panel.pivot = new Vector2(0.5f, 1);
            panel.anchoredPosition = new Vector2(0, -84);
            panel.sizeDelta = new Vector2(460, 52);
            panel.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.1f, 0.88f);
            panel.GetComponent<Image>().raycastTarget = false;
            var textRect = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<RectTransform>();
            textRect.SetParent(panel, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(16, 8);
            textRect.offsetMax = new Vector2(-16, -8);
            var label = textRect.GetComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = 19;
            label.alignment = TextAlignmentOptions.Center;
            label.text = "Cloud unavailable. Using offline voice.";
            label.raycastTarget = false;
            var notice = root.AddComponent<TtsAvailabilityNotice>();
            notice.canvasGroup = root.GetComponent<CanvasGroup>();
            notice.canvasGroup.alpha = 0;
            notice.canvasGroup.blocksRaycasts = false;
            notice.canvasGroup.interactable = false;
            notice.label = label;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        return "Created editable, nonblocking English fallback notice prefab.";
    }

    public static string ValidateUi()
    {
        var source = SceneManager.GetSceneByPath("Assets/Scenes/GameScene.unity");
        bool sourcePreview = !source.isLoaded;
        if (sourcePreview) source = EditorSceneManager.OpenPreviewScene("Assets/Scenes/GameScene.unity");
        var preview = EditorSceneManager.NewPreviewScene();
        try
        {
            GameObject panel = null;
            foreach (var root in source.GetRootGameObjects())
                foreach (var settings in root.GetComponentsInChildren<GameAudioSettingsPanel>(true))
                    if (settings.panelRoot != null) panel = settings.panelRoot;
            if (panel == null) throw new InvalidOperationException("Settings panel missing.");
            var canvasRoot = new GameObject("Fallback preview", typeof(RectTransform), typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvasRoot, preview);
            var instance = UnityEngine.Object.Instantiate(panel, canvasRoot.transform);
            instance.SetActive(true);
            var view = instance.GetComponentInChildren<TtsModeControls>(true);
            if (view == null || view.retryCloudButton == null) throw new InvalidOperationException("Retry control missing from scene prefab instance.");
            ValidateRow(view, instance.transform.Find("Panel/TtsEnabledToggle").GetComponent<Toggle>());
            view.backendDropdown.SetValueWithoutNotify(0);
            view.backendDropdown.interactable = false;
            view.offlineToggle.SetIsOnWithoutNotify(false);
            view.retryCloudButton.gameObject.SetActive(true);
            var noticePrefab = Resources.Load<TtsAvailabilityNotice>(TtsAvailabilityNotice.ResourcePath);
            if (noticePrefab == null || noticePrefab.canvasGroup.blocksRaycasts) throw new InvalidOperationException("Notice missing or blocking input.");
            var noticePanel = UnityEngine.Object.Instantiate(noticePrefab.transform.Find("Panel").gameObject, canvasRoot.transform);
            var noticeText = noticePanel.GetComponentInChildren<TMP_Text>();
            var render = typeof(ValidateOfflineTtsUi).GetMethod("Render", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            foreach (string state in new[] { "service", "timeout", "no-network", "checking" })
            {
                string message = state == "checking" ? "Checking cloud connection..."
                    : state == "service" ? "Cloud unavailable. Using offline voice."
                    : state == "timeout" ? "Cloud timed out. Using offline voice." : "No connection. Using offline voice.";
                view.statusLabel.text = noticeText.text = message;
                view.offlineToggle.SetIsOnWithoutNotify(state == "no-network");
                view.offlineToggle.interactable = state != "no-network";
                noticePanel.SetActive(state != "checking");
                view.retryCloudButton.interactable = state != "no-network" && state != "checking";
                foreach (var resolution in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                {
                    render.Invoke(null, new object[] { canvasRoot.GetComponent<Canvas>(), preview, resolution.x, resolution.y });
                    if (view.statusLabel.isTextOverflowing) throw new InvalidOperationException("Settings status overflow.");
                    if (noticeText.isTextOverflowing) throw new InvalidOperationException("Fallback notice overflow.");
                    string directory = "Temp/OfflineTtsPreviews/";
                    System.IO.File.Copy(directory + "settings-" + resolution.x + "x" + resolution.y + ".png",
                        directory + "fallback-" + state + "-" + resolution.x + "x" + resolution.y + ".png", true);
                }
            }
            return "CLOUD_FALLBACK_UI_PASS: aligned offline checkbox/label; forced offline checked and disabled; four English states at 1920x1080, 1280x720, 1024x768; no text overflow.";
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
            if (sourcePreview) EditorSceneManager.ClosePreviewScene(source);
        }
    }
}
