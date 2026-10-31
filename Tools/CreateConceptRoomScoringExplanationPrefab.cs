using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CreateConceptRoomScoringExplanationPrefab
{
    private const string Folder = "Assets/Resources/Training/TeachingScreens/shared";
    private const string PrefabPath = Folder + "/concept_room_scoring.prefab";
    private const string PreviewCanvasName = "__ConceptRoomScoringGuidePreview__";

    private static readonly Color Background = new Color(0.045f, 0.065f, 0.09f, 1f);
    private static readonly Color Card = new Color(0.075f, 0.105f, 0.145f, 1f);
    private static readonly Color CardRaised = new Color(0.095f, 0.14f, 0.185f, 1f);
    private static readonly Color White = new Color(0.95f, 0.97f, 0.99f, 1f);
    private static readonly Color Muted = new Color(0.67f, 0.74f, 0.81f, 1f);
    private static readonly Color Cyan = new Color(0.27f, 0.8f, 0.96f, 1f);
    private static readonly Color Orange = new Color(1f, 0.64f, 0.25f, 1f);
    private static readonly Color Green = new Color(0.35f, 0.9f, 0.61f, 1f);
    private static readonly Color Yellow = new Color(0.98f, 0.82f, 0.31f, 1f);

    public static void Execute()
    {
        CleanupPreview();
        EnsureFolder(Folder);

        GameObject root = CreatePanel(
            "concept_room_scoring",
            null,
            Vector2.zero,
            Vector2.one,
            Background,
            new Color(0.34f, 0.7f, 0.9f, 0.3f));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(1360f, 884f);
        rootRect.anchoredPosition = Vector2.zero;

        TeachingFullScreenPage fullScreenPage = root.AddComponent<TeachingFullScreenPage>();
        fullScreenPage.stepId = "concept_room_scoring";
        fullScreenPage.designSize = new Vector2(1360f, 884f);
        fullScreenPage.useUniformRuntimeScale = true;
        fullScreenPage.hideBuiltInSubtitle = true;

        ConceptRoomScoringExplanationPage scoringPage = root.AddComponent<ConceptRoomScoringExplanationPage>();

        CreatePanel("TopAccent", root.transform, new Vector2(0f, 0.982f), Vector2.one, Cyan, Color.clear);
        CreateText(
            "GuideTitle",
            root.transform,
            "CONCEPT LAB SCORING",
            new Vector2(0.035f, 0.9f),
            new Vector2(0.55f, 0.97f),
            39f,
            White,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
        scoringPage.roomTitleText = CreateText(
            "RoomTitle",
            root.transform,
            "LEVEL 2  /  MECHATRONICS",
            new Vector2(0.58f, 0.905f),
            new Vector2(0.965f, 0.965f),
            29f,
            Cyan,
            TextAlignmentOptions.MidlineRight,
            FontStyles.Bold);

        GameObject scoreCard = CreatePanel(
            "ScoreStructure",
            root.transform,
            new Vector2(0.035f, 0.75f),
            new Vector2(0.965f, 0.89f),
            CardRaised,
            new Color(Cyan.r, Cyan.g, Cyan.b, 0.22f));
        scoringPage.scoreSplitText = CreateText(
            "ScoreSplitText",
            scoreCard.transform,
            "7 PTS  SUBMODULES     +     3 PTS  FINAL CHALLENGE     =     10 PTS TOTAL",
            new Vector2(0.025f, 0.44f),
            new Vector2(0.975f, 0.92f),
            27f,
            White,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        GameObject bar = CreatePanel(
            "ScoreBar",
            scoreCard.transform,
            new Vector2(0.035f, 0.13f),
            new Vector2(0.965f, 0.31f),
            new Color(0.03f, 0.05f, 0.07f, 1f),
            Color.clear);
        CreatePanel("SubmoduleShare", bar.transform, Vector2.zero, new Vector2(0.7f, 1f), Cyan, Color.clear);
        CreatePanel("FinalShare", bar.transform, new Vector2(0.7f, 0f), Vector2.one, Orange, Color.clear);

        scoringPage.submoduleSummaryText = CreateText(
            "SubmoduleSummary",
            root.transform,
            "7 ordinary submodules share 7 points equally. If a submodule has several checks, those checks split its share.",
            new Vector2(0.045f, 0.685f),
            new Vector2(0.955f, 0.745f),
            26f,
            Muted,
            TextAlignmentOptions.Center,
            FontStyles.Normal);

        GameObject attemptsCard = CreatePanel(
            "AttemptsCard",
            root.transform,
            new Vector2(0.035f, 0.245f),
            new Vector2(0.555f, 0.67f),
            Card,
            new Color(Cyan.r, Cyan.g, Cyan.b, 0.17f));
        CreateText(
            "AttemptsTitle",
            attemptsCard.transform,
            "HOW ATTEMPTS CHANGE POINTS",
            new Vector2(0.04f, 0.82f),
            new Vector2(0.96f, 0.96f),
            31f,
            White,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
        CreateRuleRow(
            attemptsCard.transform,
            "PanelChecks",
            "MATCHING  /  SEQUENCE  /  ASSEMBLY",
            "TRY 1-2   FULL POINTS\nTRY 3   HALF POINTS     /     3 MISSES   0 POINTS",
            new Vector2(0.04f, 0.47f),
            new Vector2(0.96f, 0.79f),
            Cyan);
        CreateRuleRow(
            attemptsCard.transform,
            "MultipleChoice",
            "MULTIPLE CHOICE",
            "TRY 1   FULL POINTS\nTRY 2   HALF POINTS     /     TRY 3   0 POINTS",
            new Vector2(0.04f, 0.1f),
            new Vector2(0.96f, 0.42f),
            Orange);

        GameObject passCard = CreatePanel(
            "PassCard",
            root.transform,
            new Vector2(0.58f, 0.475f),
            new Vector2(0.965f, 0.67f),
            Card,
            new Color(Green.r, Green.g, Green.b, 0.25f));
        CreateText(
            "PassTitle",
            passCard.transform,
            "LAB PASS",
            new Vector2(0.05f, 0.68f),
            new Vector2(0.95f, 0.93f),
            28f,
            Green,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        scoringPage.passThresholdText = CreateText(
            "PassThreshold",
            passCard.transform,
            "TOTAL SCORE  >=  5 / 10\nPASS - MARRY REVIEW",
            new Vector2(0.055f, 0.13f),
            new Vector2(0.945f, 0.68f),
            24f,
            White,
            TextAlignmentOptions.Center,
            FontStyles.Bold);

        GameObject masteryCard = CreatePanel(
            "MasteryCard",
            root.transform,
            new Vector2(0.58f, 0.245f),
            new Vector2(0.965f, 0.45f),
            Card,
            new Color(Yellow.r, Yellow.g, Yellow.b, 0.25f));
        CreateText(
            "MasteryTitle",
            masteryCard.transform,
            "SUBMODULE MASTERY",
            new Vector2(0.05f, 0.68f),
            new Vector2(0.95f, 0.93f),
            28f,
            Yellow,
            TextAlignmentOptions.Center,
            FontStyles.Bold);
        scoringPage.masteryThresholdText = CreateText(
            "MasteryThreshold",
            masteryCard.transform,
            "MORE THAN 50%  =  MASTERED\nEXACTLY 50% OR LESS  =  NEEDS REVIEW",
            new Vector2(0.055f, 0.13f),
            new Vector2(0.945f, 0.68f),
            25f,
            White,
            TextAlignmentOptions.Center,
            FontStyles.Bold);

        GameObject noteCard = CreatePanel(
            "ImportantNote",
            root.transform,
            new Vector2(0.035f, 0.055f),
            new Vector2(0.965f, 0.215f),
            new Color(0.105f, 0.11f, 0.13f, 1f),
            new Color(Orange.r, Orange.g, Orange.b, 0.28f));
        CreateText(
            "NoteTag",
            noteCard.transform,
            "IMPORTANT",
            new Vector2(0.025f, 0.58f),
            new Vector2(0.2f, 0.88f),
            25f,
            Orange,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
        CreateText(
            "NoteText",
            noteCard.transform,
            "NEEDS REVIEW IS FEEDBACK ONLY. IT DOES NOT CHANGE THE LAB'S TOTAL-SCORE PASS RESULT.\nTHE FINAL CHALLENGE COUNTS TOWARD 10 POINTS AND IS REPORTED SEPARATELY.",
            new Vector2(0.025f, 0.1f),
            new Vector2(0.975f, 0.62f),
            22f,
            White,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Normal);

        SetLayerRecursively(root, LayerMask.NameToLayer("UI"));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
        Object.DestroyImmediate(root);
        if (!success)
            throw new System.InvalidOperationException("Could not save " + PrefabPath);

        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.SaveAssets();
        Debug.Log("Created editable concept-room scoring guide: " + PrefabPath);
    }

    public static void ShowPreviewInActiveScene()
    {
        CleanupPreview();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            throw new FileNotFoundException("Scoring guide prefab not found.", PrefabPath);

        GameObject canvasObject = new GameObject(
            PreviewCanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        canvasObject.hideFlags = HideFlags.DontSave;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1360f, 884f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
        instance.hideFlags = HideFlags.DontSave;
        RectTransform rect = instance.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        Canvas.ForceUpdateCanvases();
        Selection.activeGameObject = canvasObject;
        SceneView.RepaintAll();
        Debug.Log("Opened temporary scoring-guide preview canvas. It is not saved with the scene.");
    }

    public static void CleanupPreview()
    {
        GameObject existing = GameObject.Find(PreviewCanvasName);
        if (existing != null)
            Object.DestroyImmediate(existing);
    }

    private static void CreateRuleRow(
        Transform parent,
        string name,
        string title,
        string detail,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color accent)
    {
        GameObject row = CreatePanel(
            name,
            parent,
            anchorMin,
            anchorMax,
            new Color(0.045f, 0.07f, 0.095f, 1f),
            new Color(accent.r, accent.g, accent.b, 0.18f));
        CreatePanel("Accent", row.transform, Vector2.zero, new Vector2(0.012f, 1f), accent, Color.clear);
        CreateText(
            "Title",
            row.transform,
            title,
            new Vector2(0.045f, 0.61f),
            new Vector2(0.96f, 0.96f),
            22f,
            accent,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
        CreateText(
            "Detail",
            row.transform,
            detail,
            new Vector2(0.045f, 0.05f),
            new Vector2(0.96f, 0.6f),
            18.5f,
            White,
            TextAlignmentOptions.MidlineLeft,
            FontStyles.Bold);
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color,
        Color outlineColor)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (outlineColor.a > 0f)
        {
            Outline outline = panel.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
        }

        return panel;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string value,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        FontStyles style)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        text.margin = new Vector4(6f, 3f, 6f, 3f);
        return text;
    }

    private static void EnsureFolder(string folder)
    {
        string[] parts = folder.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (layer < 0)
            layer = 5;
        root.layer = layer;
        foreach (Transform child in root.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
