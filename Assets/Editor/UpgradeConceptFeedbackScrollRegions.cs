#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>One-time, incremental upgrade of the three existing feedback cards in each concept room.</summary>
public static class UpgradeConceptFeedbackScrollRegions
{
    public static readonly string[] ScenePaths = {
        "Assets/Scenes/RoomMechantronics.unity", "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity", "Assets/Scenes/RoomBigData.unity"
    };

    [MenuItem("Tools/Training/Add Scrollable Feedback (Preserve Panel Layout)")]
    public static void Execute() => Debug.Log(Upgrade());

    public static string Upgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run in Edit Mode.");
        foreach (string path in ScenePaths)
        {
            var loaded = SceneManager.GetSceneByPath(path);
            if (loaded.IsValid() && loaded.isLoaded && loaded.isDirty)
                throw new InvalidOperationException("Save the manually edited scene before upgrading: " + path);
        }
        Scene original = SceneManager.GetActiveScene();
        int count = 0;
        string backup = "Temp/FeedbackScroll/SceneBackup";
        Directory.CreateDirectory(backup);
        try
        {
            foreach (string path in ScenePaths)
            {
                var scene = SceneManager.GetSceneByPath(path);
                bool opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    var texts = FeedbackTexts(scene).ToArray();
                    if (texts.Length != 3) throw new InvalidOperationException("Expected three feedback areas: " + path);
                    int changed = 0;
                    foreach (TMP_Text text in texts) changed += Configure(text) ? 1 : 0;
                    if (changed == 0) continue;
                    string backupPath = backup + "/" + Path.GetFileName(path);
                    if (!File.Exists(backupPath)) File.Copy(path, backupPath);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save " + path);
                    count += changed;
                }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
        }
        finally { if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original); }
        return "Installed " + count + " scrollable feedback cards. Existing card bounds, other panel objects and controller references retained.";
    }

    public static IEnumerable<TMP_Text> FeedbackTexts(Scene scene)
    {
        foreach (var c in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
        {
            if (c is HotspotMinigameController h) yield return h.feedbackText;
            else if (c is SequenceMinigameController s) yield return s.feedbackText;
            else if (c is AssemblyMinigameController a) yield return a.feedbackText;
        }
    }

    public static bool Configure(TMP_Text text)
    {
        if (text == null) throw new InvalidOperationException("Missing feedback binding.");
        if (text.GetComponentInParent<ScrollableMiniGameFeedback>(true) != null) return false;
        var theme = text.GetComponentInParent<ProductDesignMiniGamePanelTheme>(true);
        if (theme == null) throw new InvalidOperationException("Missing existing panel theme.");
        var card = (text.transform.parent.name == "FeedbackRegionBackplate"
            ? text.transform.parent : text.transform.parent.Find("FeedbackRegionBackplate")) as RectTransform;
        if (card == null) throw new InvalidOperationException("Inspect the existing feedback bounds before upgrading " + text.name);

        // Reuse the original card rectangle, including all hand-authored anchors and offsets.
        var fill = Get<Image>(card);
        fill.color = new Color(0.095f, 0.135f, 0.18f, 1f);
        fill.raycastTarget = true;
        fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        fill.type = Image.Type.Sliced;
        var outline = Get<Outline>(card);
        outline.effectColor = new Color(0.36f, 0.53f, 0.70f, 0.60f);
        outline.effectDistance = new Vector2(1f, -1f);
        foreach (var shadow in card.GetComponents<Shadow>().Where(s => s.GetType() == typeof(Shadow)))
        {
            shadow.effectColor = new Color(0, 0, 0, 0.20f);
            shadow.effectDistance = new Vector2(0, -2);
        }
        theme.feedbackRegionColor = fill.color;
        theme.feedbackBorderColor = outline.effectColor;

        RectTransform rail = Create(card, "AccentRail");
        Stretch(rail, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 10), new Vector2(3, -10));
        Get<Image>(rail).color = new Color(0.38f, 0.66f, 0.90f, 0.95f);
        rail.GetComponent<Image>().raycastTarget = false;

        RectTransform labelRect = Create(card, "FeedbackLabel");
        bool compact = theme.name == "SequenceUI" || theme.name == "AssemblyUI";
        if (compact)
            Stretch(labelRect, new Vector2(0, 0), new Vector2(0, 1), new Vector2(18, 14), new Vector2(144, -14));
        else
            Stretch(labelRect, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -38), new Vector2(-42, -10));
        var label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = text.font;
        label.fontSharedMaterial = text.fontSharedMaterial;
        label.text = "Feedback";
        label.fontSize = 23;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color(0.66f, 0.82f, 0.97f, 1);
        label.alignment = compact ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;

        RectTransform viewport = Create(card, "Viewport");
        Stretch(viewport, Vector2.zero, Vector2.one, new Vector2(compact ? 158 : 20, 14), new Vector2(-44, compact ? -14 : -48));
        var hit = Get<Image>(viewport);
        hit.color = Color.clear;
        hit.raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();
        text.transform.SetParent(viewport, false);
        text.gameObject.SetActive(true);
        var content = text.rectTransform;
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        content.localScale = Vector3.one;
        content.localRotation = Quaternion.identity;
        text.enableAutoSizing = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Overflow;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.margin = new Vector4(0, 0, 0, 4);
        text.color = theme.primaryTextColor;
        text.raycastTarget = false;
        text.maxVisibleCharacters = int.MaxValue;
        text.maxVisibleLines = int.MaxValue;
        text.paragraphSpacing = 10;

        RectTransform barRect = Create(card, "Scrollbar");
        Stretch(barRect, new Vector2(1, 0), Vector2.one, new Vector2(-30, 14), new Vector2(-12, compact ? -14 : -48));
        var track = Get<Image>(barRect);
        track.color = new Color(0.065f, 0.095f, 0.13f, 1);
        track.raycastTarget = true;
        track.sprite = fill.sprite;
        track.type = Image.Type.Sliced;
        RectTransform area = Create(barRect, "SlidingArea");
        Stretch(area, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
        RectTransform handle = Create(area, "Handle");
        Stretch(handle, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var grip = Get<Image>(handle);
        grip.sprite = fill.sprite;
        grip.type = Image.Type.Sliced;
        grip.color = Color.white;
        var bar = barRect.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = grip;
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = bar.colors;
        colors.normalColor = new Color(0.36f, 0.58f, 0.79f, 1);
        colors.highlightedColor = new Color(0.53f, 0.75f, 0.95f, 1);
        colors.pressedColor = new Color(0.26f, 0.47f, 0.68f, 1);
        colors.selectedColor = colors.highlightedColor;
        bar.colors = colors;

        var scroll = Get<ScrollRect>(card);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 38;
        scroll.inertia = true;
        scroll.decelerationRate = 0.10f;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        var visibility = Get<CanvasGroup>(card);
        var component = card.gameObject.AddComponent<ScrollableMiniGameFeedback>();
        component.feedbackText = text;
        component.scrollRect = scroll;
        component.visibilityGroup = visibility;
        component.minScrollbarHandleHeight = 24;
        card.gameObject.SetActive(true);
        component.SetMessage(text.text);
        EditorUtility.SetDirty(theme);
        foreach (var c in card.GetComponentsInChildren<Component>(true)) if (c != null) EditorUtility.SetDirty(c);
        return true;
    }
    static T Get<T>(RectTransform rect) where T : Component
    {
        T component = rect.GetComponent<T>();
        return component != null ? component : rect.gameObject.AddComponent<T>();
    }
    static RectTransform Create(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
    static void Stretch(RectTransform r, Vector2 min, Vector2 max, Vector2 leftBottom, Vector2 rightTop)
    {
        r.anchorMin = min; r.anchorMax = max; r.offsetMin = leftBottom; r.offsetMax = rightTop;
    }
}
#endif
