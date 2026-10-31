using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Additive upgrade: retains every existing HUD object, layout value and scene binding.</summary>
public static class SetupTrainingReview
{
    // All nine scenes inherit their editable review UI from this single shared HUD asset.
    private static readonly string[] Prefabs = { "Assets/Prefab/UI/ConceptRoomStatusHUD.prefab" };
    private static readonly string[] Scenes = { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData", "ProjectIntroductionRoom", "ConferenceRoom", "FunctionModelingRoom", "ConceptDevelopmentRoom", "ConceptTestRoom" };
    private static readonly Color Ink = new Color(0.95f, 0.98f, 1f);
    private static readonly Color Muted = new Color(0.75f, 0.81f, 0.88f);

    [MenuItem("Tools/Game-based Learning/Review/Install Editable Review Controls")]
    public static void Execute()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Install review controls outside Play mode.");
        foreach (string path in Prefabs)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == path)
                throw new InvalidOperationException("Close the HUD Prefab stage before applying this additive upgrade.");
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ConceptRoomStatusHudView hud = root.GetComponent<ConceptRoomStatusHudView>();
                if (hud == null) throw new InvalidOperationException("HUD view missing: " + path);
                foreach (ConceptRoomSubmoduleHudRow row in root.GetComponentsInChildren<ConceptRoomSubmoduleHudRow>(true))
                {
                    Button button = row.GetComponent<Button>();
                    if (button == null) button = row.gameObject.AddComponent<Button>();
                    button.targetGraphic = row.GetComponent<Image>();
                    button.interactable = false;
                    if (button.targetGraphic != null) button.targetGraphic.raycastTarget = true;
                    Bind(row, "selectionButton", button);
                }
                TrainingReviewFlow flow = root.GetComponent<TrainingReviewFlow>();
                if (flow == null) flow = root.AddComponent<TrainingReviewFlow>();
                Bind(flow, "hud", hud);
                TMP_FontAsset font = root.GetComponentInChildren<TMP_Text>(true)?.font;
                BuildMode(root.transform, flow, font);
                BuildResult(root.transform, flow, font);
                BuildContext(root.transform, flow, font);
                EnsureScrollableResult(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        AssetDatabase.SaveAssets();
        Validate();
        Debug.Log("Training review: added editable mode/context/result panels and row buttons; existing HUD layout preserved.");
    }

    private static void BuildMode(Transform parent, TrainingReviewFlow flow, TMP_FontAsset font)
    {
        if (parent.Find("ReviewModeOverlay") != null) return;
        RectTransform panel = Overlay(parent, "ReviewModeOverlay", out GameObject overlay);
        TMP_Text title = Text(panel, "Title", "Revisit this level", font, 28, new Vector2(0, 125), new Vector2(570, 55), Ink);
        TMP_Text description = Text(panel, "Description", "Learn the whole level in order, or revisit selected content.\nTargeted review does not change your official total.", font, 18, new Vector2(0, 25), new Vector2(570, 125), Muted);
        Button full = Button(panel, "FullAssessmentButton", "FULL LEARNING", font, new Vector2(-145, -110), new Color(0.17f, 0.24f, 0.34f));
        Button practice = Button(panel, "TargetedReviewButton", "TARGETED REVIEW", font, new Vector2(145, -110), new Color(0.06f, 0.42f, 0.49f));
        Bind(flow, "modePanel", overlay); Bind(flow, "modeTitle", title); Bind(flow, "modeDescription", description);
        Bind(flow, "fullRunButton", full); Bind(flow, "practiceButton", practice);
        overlay.SetActive(false);
    }

    private static void BuildResult(Transform parent, TrainingReviewFlow flow, TMP_FontAsset font)
    {
        if (parent.Find("ReviewResultOverlay") != null) return;
        RectTransform panel = Overlay(parent, "ReviewResultOverlay", out GameObject overlay);
        TMP_Text title = Text(panel, "Title", "Practice complete", font, 25, new Vector2(0, 128), new Vector2(570, 65), Ink);
        TMP_Text description = Text(panel, "Description", "Practice result\nOfficial score unchanged.", font, 18, new Vector2(0, 14), new Vector2(570, 154), Muted);
        Button back = Button(panel, "ReturnToMapButton", "BACK TO REVIEW MAP", font, new Vector2(-145, -120), new Color(0.17f, 0.24f, 0.34f));
        Button next = Button(panel, "NextWeakUnitButton", "CONTINUE REVIEW", font, new Vector2(145, -120), new Color(0.06f, 0.42f, 0.49f));
        Bind(flow, "resultPanel", overlay); Bind(flow, "resultTitle", title); Bind(flow, "resultDescription", description);
        Bind(flow, "returnButton", back); Bind(flow, "nextButton", next);
        overlay.SetActive(false);
    }

    private static void BuildContext(Transform parent, TrainingReviewFlow flow, TMP_FontAsset font)
    {
        if (parent.Find("ReviewContextOverlay") != null) return;
        RectTransform panel = Overlay(parent, "ReviewContextOverlay", out GameObject overlay);
        Text(panel, "Title", "Practice starting materials", font, 26, new Vector2(0, 125), new Vector2(570, 55), Ink);
        TMP_Text description = Text(panel, "Description", "This step uses supplied starting materials.", font, 18, new Vector2(0, 22), new Vector2(570, 130), Muted);
        Button back = Button(panel, "CancelUnitButton", "BACK TO REVIEW MAP", font, new Vector2(-145, -110), new Color(0.17f, 0.24f, 0.34f));
        Button begin = Button(panel, "StartUnitButton", "START PRACTICE", font, new Vector2(145, -110), new Color(0.06f, 0.42f, 0.49f));
        Bind(flow, "contextPanel", overlay); Bind(flow, "contextDescription", description);
        Bind(flow, "startUnitButton", begin); Bind(flow, "cancelUnitButton", back);
        overlay.SetActive(false);
    }

    private static RectTransform Overlay(Transform parent, string name, out GameObject overlay)
    {
        var rect = Rect(parent, name, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var scrim = rect.gameObject.AddComponent<Image>(); scrim.color = new Color(0.015f, 0.025f, 0.05f, 0.88f);
        overlay = rect.gameObject;
        RectTransform card = Rect(rect, "Card", Vector2.zero, new Vector2(650, 390));
        var image = card.gameObject.AddComponent<Image>(); image.color = new Color(0.045f, 0.075f, 0.13f);
        var outline = card.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0.2f, 0.6f, 0.68f, 0.8f); outline.effectDistance = new Vector2(1, -1);
        return card;
    }

    private static void EnsureScrollableResult(Transform root)
    {
        Transform card = root.Find("ReviewResultOverlay/Card");
        if (card == null) return;
        Transform existing = card.Find("ResultScrollView");
        if (existing != null)
        {
            RectMask2D rectMask = existing.GetComponent<RectMask2D>();
            if (rectMask != null) UnityEngine.Object.DestroyImmediate(rectMask);
            Mask stencilMask = existing.GetComponent<Mask>();
            if (stencilMask == null) stencilMask = existing.gameObject.AddComponent<Mask>();
            stencilMask.showMaskGraphic = false;
            return;
        }
        TMP_Text description = card.Find("Description").GetComponent<TMP_Text>();
        RectTransform viewport = Rect(card, "ResultScrollView", new Vector2(0, 14), new Vector2(570, 154));
        var background = viewport.gameObject.AddComponent<Image>(); background.color = new Color(0, 0, 0, 0.01f);
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        RectTransform content = description.rectTransform;
        content.SetParent(viewport, false); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        description.enableAutoSizing = false; description.fontSize = 18; description.alignment = TextAlignmentOptions.Top;
        description.overflowMode = TextOverflowModes.Overflow;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 24;
    }

    private static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    private static TMP_Text Text(Transform parent, string name, string content, TMP_FontAsset font, float size, Vector2 position, Vector2 dimensions, Color color)
    {
        var text = Rect(parent, name, position, dimensions).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font; text.fontSize = size; text.text = content; text.color = color;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        text.enableAutoSizing = true; text.fontSizeMin = 14; text.fontSizeMax = size;
        return text;
    }

    private static Button Button(Transform parent, string name, string label, TMP_FontAsset font, Vector2 position, Color color)
    {
        RectTransform rect = Rect(parent, name, position, new Vector2(270, 58));
        var image = rect.gameObject.AddComponent<Image>(); image.color = color;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f); colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.7f); button.colors = colors;
        Text(rect, "Label", label, font, 17, Vector2.zero, new Vector2(252, 52), Ink);
        return button;
    }

    private static void Bind(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        var property = serialized.FindProperty(field);
        if (property == null) throw new MissingFieldException(target.GetType().Name, field);
        property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Validate()
    {
        foreach (string name in Scenes)
        {
            string path = "Assets/Scenes/" + name + ".unity";
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                TrainingReviewFlow found = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (found == null) found = root.GetComponentInChildren<TrainingReviewFlow>(true);
                if (found == null) throw new MissingReferenceException("Review HUD missing in " + name);
                var serialized = new SerializedObject(found);
                foreach (string field in new[]{"hud", "modePanel", "modeTitle", "modeDescription", "fullRunButton", "practiceButton", "resultPanel", "resultTitle", "resultDescription", "returnButton", "nextButton", "contextPanel", "contextDescription", "startUnitButton", "cancelUnitButton"})
                    if (serialized.FindProperty(field).objectReferenceValue == null) throw new MissingReferenceException(name + ": " + field);
                foreach (var row in found.GetComponentsInChildren<ConceptRoomSubmoduleHudRow>(true))
                {
                    if (row.GetComponent<Button>() == null) throw new MissingComponentException(name + ": row Button");
                    ValidatePassOriginColors(row, name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log("Training review: all nine scene HUD bindings validated.");
    }

    // Palette edits stay in the prefab Inspector. Detect a theme change that loses the
    // FULL PASS / REVIEW PASS distinction, without overwriting editable colors or layout.
    private static void ValidatePassOriginColors(ConceptRoomSubmoduleHudRow row, string context)
    {
        var serialized = new SerializedObject(row);
        Color full = serialized.FindProperty("completedPill").colorValue;
        Color review = serialized.FindProperty("reviewPassedPill").colorValue;
        Color.RGBToHSV(full, out float fullHue, out float fullSaturation, out _);
        Color.RGBToHSV(review, out float reviewHue, out float reviewSaturation, out _);
        float hueDifference = Mathf.Abs(Mathf.DeltaAngle(fullHue * 360f, reviewHue * 360f));
        if (fullSaturation < 0.12f || reviewSaturation < 0.12f || hueDifference < 30f)
        {
            Debug.LogWarning(context + ": FULL PASS and REVIEW PASS need distinct colors. "
                + "Keep the original full-learning pass green and the review pass purple "
                + "in ConceptRoomSubmoduleHudRow; restyling must preserve this distinction.", row);
        }
    }
}
