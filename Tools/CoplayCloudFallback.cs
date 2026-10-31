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
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/Audio/TtsModeControls.prefab");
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
