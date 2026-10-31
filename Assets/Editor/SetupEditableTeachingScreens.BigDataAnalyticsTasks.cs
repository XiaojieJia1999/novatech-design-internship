#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class SetupEditableTeachingScreens
{
    private static readonly string[] BigDataAnalyticsTaskStepIds =
    {
        "bigdata_task_regression",
        "bigdata_task_classification",
        "bigdata_task_clustering",
        "bigdata_task_comparison",
    };

    private static readonly string[] BigDataAnalyticsTaskVisualAssetNames =
    {
        "bigdata_task_regression_visual",
        "bigdata_task_classification_visual",
        "bigdata_task_clustering_visual",
    };

    [MenuItem("Tools/Training/Rebuild Level5 Big Data Analytics Task Screens (Overwrite)")]
    public static void ExecuteBigDataAnalyticsTasksOverwriteMenu()
    {
        Debug.Log(ExecuteBigDataAnalyticsTasksOverwrite());
    }

    public static string ExecuteBigDataAnalyticsTasksOverwrite()
    {
        EnsureFolder(Level5BigDataFolder);
        ConfigureBigDataAnalyticsTaskVisuals();
        int rebuilt = 0;
        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (!IsBigDataAnalyticsTaskStep(definition.stepId))
            {
                continue;
            }

            EnsureFolder($"{Level5BigDataFolder}/{definition.folder}");
            CreateBigDataScreen(definition, true);
            rebuilt++;
        }

        DialogueHighlightYarnIndex.EnsureStableLineIds(BigDataAnalyticsTaskStepIds);
        DialogueHighlightYarnIndex.Invalidate();
        List<string> highlightIssues = new List<string>();
        int rebuiltRegions = RebuildBigDataAnalyticsTaskHighlightRegions(highlightIssues);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        string validation = ValidateBigDataTeachingScreens();
        string warnings = highlightIssues.Count == 0
            ? string.Empty
            : " Highlight warnings: " + string.Join(" | ", highlightIssues);
        return $"Rebuilt {rebuilt}/4 Big Data analytics-task screens and {rebuiltRegions} dialogue-highlight regions. "
            + validation + warnings;
    }

    private static void ConfigureBigDataAnalyticsTaskVisuals()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for (int i = 0; i < BigDataAnalyticsTaskVisualAssetNames.Length; i++)
        {
            ConfigureBigDataVisual(BigDataAnalyticsTaskVisualAssetNames[i]);
        }
    }

    private static int RebuildBigDataAnalyticsTaskHighlightRegions(List<string> issues)
    {
        Dictionary<string, BdHighlightPageSpec> specsByStep = BuildBigDataHighlightPageSpecs()
            .Where(spec => IsBigDataAnalyticsTaskStep(spec.stepId))
            .ToDictionary(spec => spec.stepId, StringComparer.Ordinal);
        int createdRegions = 0;

        for (int i = 0; i < BigDataScreens.Length; i++)
        {
            BdScreen definition = BigDataScreens[i];
            if (!IsBigDataAnalyticsTaskStep(definition.stepId)
                || !specsByStep.TryGetValue(definition.stepId, out BdHighlightPageSpec pageSpec))
            {
                continue;
            }

            string path = GetBigDataPrefabPath(definition);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                DialogueHighlightAuthoring authoring = root.GetComponent<DialogueHighlightAuthoring>();
                if (authoring == null)
                {
                    authoring = root.AddComponent<DialogueHighlightAuthoring>();
                }
                authoring.ClearBindings();

                DialogueHighlightRegion[] oldRegions = root.GetComponentsInChildren<DialogueHighlightRegion>(true);
                for (int regionIndex = 0; regionIndex < oldRegions.Length; regionIndex++)
                {
                    if (oldRegions[regionIndex] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(oldRegions[regionIndex].gameObject);
                    }
                }

                int pageCreatedRegions = 0;
                InstallBigDataHighlightPage(root, pageSpec, issues, ref pageCreatedRegions);
                createdRegions += pageCreatedRegions;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return createdRegions;
    }

    private static bool IsBigDataAnalyticsTaskStep(string stepId)
    {
        for (int i = 0; i < BigDataAnalyticsTaskStepIds.Length; i++)
        {
            if (string.Equals(BigDataAnalyticsTaskStepIds[i], stepId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static bool TryBuildBdAnalyticsTaskLayout(RectTransform content, BdScreen definition)
    {
        switch (definition.stepId)
        {
            case "bigdata_task_regression":
                if (!TryBuildBdAnalyticsTaskImageOverview(
                    content, definition, "REGRESSION", BdGreen, "INPUT\nFEATURES", "OUTPUT\nNUMBER"))
                {
                    BuildBdRegressionTaskOverview(content, definition);
                }
                return true;
            case "bigdata_task_classification":
                if (!TryBuildBdAnalyticsTaskImageOverview(
                    content, definition, "CLASSIFICATION", BdOrange, "INPUT\nFEATURES", "OUTPUT\nLABEL"))
                {
                    BuildBdClassificationTaskOverview(content, definition);
                }
                return true;
            case "bigdata_task_clustering":
                if (!TryBuildBdAnalyticsTaskImageOverview(
                    content, definition, "CLUSTERING", BdPurple, "INPUT\nNO LABELS", "OUTPUT\nGROUPS"))
                {
                    BuildBdClusteringTaskOverview(content, definition);
                }
                return true;
            case "bigdata_task_comparison":
                BuildBdAnalyticsTaskComparisonTable(content, definition);
                return true;
            default:
                return false;
        }
    }

    private static bool TryBuildBdAnalyticsTaskImageOverview(
        RectTransform content,
        BdScreen definition,
        string heading,
        Color headingColor,
        string inputLabel,
        string outputLabel)
    {
        string resourcePath = $"Training/TeachingScreens/level5/bigdata/visuals/{definition.stepId}_visual";
        if (Resources.Load<Sprite>(resourcePath) == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: analytics-task visual could not be loaded at Resources/" + resourcePath);
            return false;
        }

        RectTransform visual = CreateImagePanel(content, "ModelVisual", resourcePath,
            new Vector2(0.02f, 0.06f), new Vector2(0.60f, 0.96f));
        visual.GetComponent<Image>().color = new Color(0.018f, 0.03f, 0.055f, 1f);
        CreateBdAnalyticsTaskStageLabel(
            visual, "InputStage", inputLabel,
            new Vector2(0.015f, 0.835f), new Vector2(0.31f, 0.985f), BdCyan);
        CreateBdAnalyticsTaskStageLabel(
            visual, "ModelStage", "MODEL",
            new Vector2(0.355f, 0.835f), new Vector2(0.645f, 0.985f), BdPurple);
        CreateBdAnalyticsTaskStageLabel(
            visual, "OutputStage", outputLabel,
            new Vector2(0.69f, 0.835f), new Vector2(0.985f, 0.985f), headingColor);

        BuildBdTaskCharacteristicLegend(content, definition, heading, headingColor);
        return true;
    }

    private static void CreateBdAnalyticsTaskStageLabel(
        Transform parent,
        string name,
        string text,
        Vector2 minimum,
        Vector2 maximum,
        Color accent)
    {
        RectTransform panel = CreatePanel(parent, name, minimum, maximum,
            new Color(accent.r * 0.23f, accent.g * 0.23f, accent.b * 0.23f, 0.96f));
        CreatePanel(panel, "Accent", Vector2.zero, new Vector2(1f, 0.045f), accent);
        TMP_Text label = CreateText(panel, "Text", text,
            new Vector2(0.035f, 0.06f), new Vector2(0.965f, 0.94f), 30, TextAlignmentOptions.Center);
        label.fontSizeMin = 30f;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
    }

    private static void BuildBdRegressionTaskOverview(RectTransform content, BdScreen definition)
    {
        RectTransform plot = CreatePanel(content, "Plot",
            new Vector2(0.02f, 0.06f), new Vector2(0.59f, 0.96f),
            new Color(0.025f, 0.038f, 0.058f, 1f));
        CreateBdTaskBadge(plot, "TaskBadge", "SUPERVISED", BdGreen);
        CreateLine(plot, "XAxis", new Vector2(0.13f, 0.16f), new Vector2(0.92f, 0.16f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);
        CreateLine(plot, "YAxis", new Vector2(0.13f, 0.16f), new Vector2(0.13f, 0.88f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);

        Vector2[] points =
        {
            new Vector2(0.20f, 0.27f), new Vector2(0.29f, 0.33f), new Vector2(0.37f, 0.40f),
            new Vector2(0.46f, 0.47f), new Vector2(0.55f, 0.56f), new Vector2(0.64f, 0.62f),
            new Vector2(0.73f, 0.70f), new Vector2(0.82f, 0.76f), new Vector2(0.88f, 0.82f),
        };
        for (int i = 0; i < points.Length; i++)
        {
            CreateMarker(plot, "TrainingRow_" + i, points[i], 15f, BdCyan);
        }
        CreateLine(plot, "LearnedNumericRelationship", new Vector2(0.18f, 0.24f), new Vector2(0.89f, 0.83f), BdGreen, 7f);
        AddBdAnalyticsTaskAxisMeaning(plot, "Filling time (ms)", "Packet weight (g)", "100", "500", "490", "510");

        RectTransform prediction = CreatePanel(plot, "NumericPrediction",
            new Vector2(0.50f, 0.70f), new Vector2(0.91f, 0.85f),
            new Color(0.05f, 0.24f, 0.17f, 0.97f));
        TMP_Text predictionText = CreateText(prediction, "Text", "PREDICTION\n502.4 grams",
            new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f), 30, TextAlignmentOptions.Center);
        predictionText.fontSizeMin = 30f;
        predictionText.fontStyle = FontStyles.Bold;
        predictionText.color = new Color(0.70f, 1f, 0.82f, 1f);

        BuildBdTaskCharacteristicLegend(content, definition, "REGRESSION", BdGreen);
    }

    private static void BuildBdClusteringTaskOverview(RectTransform content, BdScreen definition)
    {
        RectTransform plot = CreatePanel(content, "Plot",
            new Vector2(0.02f, 0.06f), new Vector2(0.59f, 0.96f),
            new Color(0.025f, 0.038f, 0.058f, 1f));
        CreateBdTaskBadge(plot, "TaskBadge", "UNSUPERVISED", BdPurple);
        CreateLine(plot, "XAxis", new Vector2(0.13f, 0.16f), new Vector2(0.92f, 0.16f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);
        CreateLine(plot, "YAxis", new Vector2(0.13f, 0.16f), new Vector2(0.13f, 0.88f), new Color(0.74f, 0.84f, 0.92f, 1f), 4f);

        Vector2[] points =
        {
            new Vector2(0.22f, 0.28f), new Vector2(0.28f, 0.36f), new Vector2(0.35f, 0.26f),
            new Vector2(0.50f, 0.58f), new Vector2(0.57f, 0.69f), new Vector2(0.64f, 0.58f),
            new Vector2(0.76f, 0.68f), new Vector2(0.84f, 0.79f), new Vector2(0.73f, 0.76f),
        };
        Color[] colors =
        {
            BdCyan, BdCyan, BdCyan,
            BdGreen, BdGreen, BdGreen,
            BdOrange, BdOrange, BdOrange,
        };
        for (int i = 0; i < points.Length; i++)
        {
            CreateMarker(plot, "UnlabeledRecord_" + i, points[i], 16f, colors[i]);
        }
        AddBdAnalyticsTaskAxisMeaning(plot,
            "Vibration RMS (mm/s)",
            "Temperature (C)",
            "0", "12", "30", "100");
        CreateBdClusterLabel(plot, "GroupA", "GROUP A", new Vector2(0.16f, 0.39f), BdCyan);
        CreateBdClusterLabel(plot, "GroupB", "GROUP B", new Vector2(0.42f, 0.69f), BdGreen);
        CreateBdClusterLabel(plot, "GroupC", "GROUP C", new Vector2(0.67f, 0.80f), BdOrange);

        BuildBdTaskCharacteristicLegend(content, definition, "CLUSTERING", BdPurple);
    }

    private static void BuildBdTaskCharacteristicLegend(
        RectTransform content,
        BdScreen definition,
        string heading,
        Color headingColor)
    {
        RectTransform legend = CreatePanel(content, "Legend",
            new Vector2(0.615f, 0.06f), new Vector2(0.98f, 0.96f), BdPanel);
        RectTransform headingPanel = CreatePanel(legend, "Heading",
            new Vector2(0.025f, 0.855f), new Vector2(0.975f, 0.98f),
            new Color(headingColor.r * 0.30f, headingColor.g * 0.30f, headingColor.b * 0.30f, 0.98f));
        TMP_Text headingText = CreateText(headingPanel, "Text", heading,
            new Vector2(0.035f, 0.07f), new Vector2(0.965f, 0.93f), 30, TextAlignmentOptions.Center);
        headingText.fontSizeMin = 30f;
        headingText.fontStyle = FontStyles.Bold;
        headingText.color = Color.white;

        int count = definition.items == null ? 0 : definition.items.Length;
        const float gap = 0.012f;
        float availableHeight = 0.83f - gap * (count + 1);
        float rowHeight = availableHeight / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float top = 0.84f - gap - i * (rowHeight + gap);
            float bottom = top - rowHeight;
            BdItem item = definition.items[i];
            RectTransform row = CreatePanel(legend, "Characteristic_" + i,
                new Vector2(0.025f, bottom), new Vector2(0.975f, top),
                i % 2 == 0 ? BdPanelLight : new Color(0.045f, 0.065f, 0.09f, 0.98f));
            CreatePanel(row, "Accent", Vector2.zero, new Vector2(0.018f, 1f), item.accent);
            TMP_Text label = CreateText(row, "Label", item.title,
                new Vector2(0.055f, 0.08f), new Vector2(0.41f, 0.92f), 28, TextAlignmentOptions.Left);
            label.fontSizeMin = 28f;
            label.fontStyle = FontStyles.Bold;
            label.color = item.accent;
            TMP_Text value = CreateText(row, "Value", item.detail,
                new Vector2(0.43f, 0.08f), new Vector2(0.97f, 0.92f), 30, TextAlignmentOptions.Left);
            value.fontSizeMin = 30f;
            value.color = new Color(0.86f, 0.94f, 0.98f, 1f);
        }
    }

    private static void BuildBdClassificationTaskOverview(RectTransform content, BdScreen definition)
    {
        RectTransform rule = CreatePanel(content, "ClassificationRule",
            new Vector2(0.02f, 0.855f), new Vector2(0.98f, 0.98f),
            new Color(0.06f, 0.20f, 0.25f, 0.98f));
        TMP_Text ruleText = CreateText(rule, "Text",
            "SUPERVISED: FEATURES + CORRECT LABELS -> KNOWN CATEGORY",
            new Vector2(0.025f, 0.08f), new Vector2(0.975f, 0.92f), 30, TextAlignmentOptions.Center);
        ruleText.fontSizeMin = 30f;
        ruleText.fontStyle = FontStyles.Bold;
        ruleText.color = new Color(0.72f, 0.95f, 1f, 1f);

        CreateBdCard(content, "FeatureInput", definition.items[0],
            new Vector2(0.02f, 0.48f), new Vector2(0.32f, 0.82f),
            32, 30, 30f, 30f, 0.66f, 0.64f);
        CreateBdCard(content, "KnownLabels", definition.items[1],
            new Vector2(0.02f, 0.08f), new Vector2(0.32f, 0.42f),
            32, 30, 30f, 30f, 0.66f, 0.64f);

        RectTransform classifier = CreatePanel(content, "Classifier",
            new Vector2(0.40f, 0.30f), new Vector2(0.66f, 0.70f), BdPanelLight);
        CreatePanel(classifier, "Accent", Vector2.zero, new Vector2(0.025f, 1f), BdPurple);
        TMP_Text classifierTitle = CreateText(classifier, "Title", definition.items[2].title,
            new Vector2(0.08f, 0.62f), new Vector2(0.94f, 0.92f), 32, TextAlignmentOptions.Left);
        classifierTitle.fontSizeMin = 30f;
        classifierTitle.fontStyle = FontStyles.Bold;
        classifierTitle.color = BdPurple;
        TMP_Text classifierDetail = CreateText(classifier, "Detail", definition.items[2].detail,
            new Vector2(0.08f, 0.10f), new Vector2(0.94f, 0.60f), 30, TextAlignmentOptions.Left);
        classifierDetail.fontSizeMin = 30f;
        classifierDetail.color = Color.white;

        CreateBdCard(content, "PredictedOutput", definition.items[3],
            new Vector2(0.73f, 0.25f), new Vector2(0.98f, 0.75f),
            32, 30, 30f, 30f, 0.68f, 0.66f);

        CreateLine(content, "FeaturesToModel", new Vector2(0.32f, 0.65f), new Vector2(0.40f, 0.58f), BdCyan, 7f);
        CreateBdArrowHead(content, "FeaturesToModelHead", new Vector2(0.32f, 0.65f), new Vector2(0.40f, 0.58f), BdCyan, 24f);
        CreateLine(content, "LabelsToModel", new Vector2(0.32f, 0.25f), new Vector2(0.40f, 0.42f), BdOrange, 7f);
        CreateBdArrowHead(content, "LabelsToModelHead", new Vector2(0.32f, 0.25f), new Vector2(0.40f, 0.42f), BdOrange, 24f);
        CreateLine(content, "ModelToOutput", new Vector2(0.66f, 0.50f), new Vector2(0.73f, 0.50f), BdGreen, 7f);
        CreateBdArrowHead(content, "ModelToOutputHead", new Vector2(0.66f, 0.50f), new Vector2(0.73f, 0.50f), BdGreen, 24f);

        RectTransform trainingMeaning = CreatePanel(content, "TrainingMeaning",
            new Vector2(0.34f, 0.08f), new Vector2(0.68f, 0.25f),
            new Color(0.14f, 0.09f, 0.025f, 0.98f));
        TMP_Text trainingText = CreateText(trainingMeaning, "Text",
            "TRAINING\nfeatures + correct labels",
            new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 30, TextAlignmentOptions.Center);
        trainingText.fontSizeMin = 30f;
        trainingText.fontStyle = FontStyles.Bold;
        trainingText.color = new Color(1f, 0.72f, 0.38f, 1f);

        RectTransform inferenceMeaning = CreatePanel(content, "InferenceMeaning",
            new Vector2(0.70f, 0.08f), new Vector2(0.98f, 0.22f),
            new Color(0.035f, 0.18f, 0.12f, 0.98f));
        TMP_Text inferenceText = CreateText(inferenceMeaning, "Text",
            "INFERENCE\nKNOWN LABEL",
            new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 30, TextAlignmentOptions.Center);
        inferenceText.fontSizeMin = 30f;
        inferenceText.fontStyle = FontStyles.Bold;
        inferenceText.color = new Color(0.68f, 1f, 0.80f, 1f);
    }

    private static void BuildBdAnalyticsTaskComparisonTable(RectTransform content, BdScreen definition)
    {
        string[] headers = definition.headers;
        float[] weights = { 0.82f, 1.18f, 1.18f, 1.18f };
        Color[] columnAccents = { BdBlue, BdGreen, BdOrange, BdPurple };
        float totalWeight = weights.Sum();
        const float gap = 0.006f;
        float availableWidth = 1f - gap * 5f;
        const float headerBottom = 0.82f;
        float x = gap;

        for (int column = 0; column < 4; column++)
        {
            float width = availableWidth * weights[column] / totalWeight;
            Color accent = columnAccents[column];
            RectTransform header = CreatePanel(content, "Header_" + column,
                new Vector2(x, headerBottom), new Vector2(x + width, 0.99f),
                new Color(accent.r * 0.34f, accent.g * 0.34f, accent.b * 0.34f, 0.99f));
            CreatePanel(header, "Accent", new Vector2(0f, 0f), new Vector2(1f, 0.035f), accent);
            TMP_Text headerText = CreateText(header, "Text", headers[column],
                new Vector2(0.035f, 0.07f), new Vector2(0.965f, 0.93f), 32, TextAlignmentOptions.Center);
            headerText.fontSizeMin = 30f;
            headerText.fontStyle = FontStyles.Bold;
            headerText.color = Color.white;
            x += width + gap;
        }

        int rowCount = definition.items.Length;
        float rowHeight = (headerBottom - gap * (rowCount + 1)) / rowCount;
        for (int row = 0; row < rowCount; row++)
        {
            string[] values = definition.items[row].detail.Split(new[] { "||" }, StringSplitOptions.None);
            float top = headerBottom - gap - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;
            for (int column = 0; column < 4; column++)
            {
                float width = availableWidth * weights[column] / totalWeight;
                Color accent = columnAccents[column];
                Color cellColor = column == 0
                    ? new Color(0.055f, 0.18f, 0.23f, 0.99f)
                    : new Color(accent.r * 0.13f, accent.g * 0.13f, accent.b * 0.13f, 0.99f);
                RectTransform cell = CreatePanel(content, $"Row_{row}_Cell_{column}",
                    new Vector2(x, bottom), new Vector2(x + width, top), cellColor);
                if (column > 0)
                {
                    CreatePanel(cell, "ColumnMarker", Vector2.zero, new Vector2(0.014f, 1f), accent);
                }
                string value = column == 0 ? definition.items[row].title : values[column - 1];
                TMP_Text cellText = CreateText(cell, "Text", value,
                    new Vector2(column == 0 ? 0.04f : 0.055f, 0.06f),
                    new Vector2(0.96f, 0.94f),
                    30,
                    column == 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                cellText.fontSizeMin = 30f;
                if (column == 0 || row == 1)
                {
                    cellText.fontStyle = FontStyles.Bold;
                }
                cellText.color = column == 0 ? Color.white : new Color(0.86f, 0.94f, 0.98f, 1f);
                x += width + gap;
            }
        }
    }

    private static void CreateBdTaskBadge(Transform parent, string name, string text, Color accent)
    {
        RectTransform badge = CreatePanel(parent, name,
            new Vector2(0.54f, 0.89f), new Vector2(0.94f, 0.985f),
            new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.98f));
        TMP_Text badgeText = CreateText(badge, "Text", text,
            new Vector2(0.025f, 0.06f), new Vector2(0.975f, 0.94f), 30, TextAlignmentOptions.Center);
        badgeText.fontSizeMin = 30f;
        badgeText.fontStyle = FontStyles.Bold;
        badgeText.color = Color.white;
    }

    private static void CreateBdClusterLabel(Transform parent, string name, string text, Vector2 minimum, Color accent)
    {
        TMP_Text label = CreateText(parent, name, text,
            minimum, minimum + new Vector2(0.24f, 0.08f), 30, TextAlignmentOptions.Center);
        label.fontSizeMin = 30f;
        label.fontStyle = FontStyles.Bold;
        label.color = accent;
    }

    private static void AddBdAnalyticsTaskAxisMeaning(
        RectTransform chart,
        string xLabel,
        string yLabel,
        string xMin,
        string xMax,
        string yMin,
        string yMax)
    {
        Color labelColor = new Color(0.72f, 0.88f, 0.96f, 1f);
        TMP_Text xTitle = CreateText(chart, "XAxisMeaning", xLabel,
            new Vector2(0.18f, 0.002f), new Vector2(0.90f, 0.135f), 24, TextAlignmentOptions.Center);
        xTitle.fontSizeMin = 24f;
        xTitle.color = labelColor;
        TMP_Text yTitle = CreateText(chart, "YAxisMeaning", yLabel,
            new Vector2(0.12f, 0.84f), new Vector2(0.52f, 0.985f), 24, TextAlignmentOptions.Left);
        yTitle.fontSizeMin = 24f;
        yTitle.color = labelColor;

        CreateText(chart, "XMin", xMin, new Vector2(0.065f, 0.055f), new Vector2(0.21f, 0.15f), 16, TextAlignmentOptions.Center);
        CreateText(chart, "XMax", xMax, new Vector2(0.84f, 0.055f), new Vector2(0.985f, 0.15f), 16, TextAlignmentOptions.Center);
        CreateText(chart, "YMin", yMin, new Vector2(0.005f, 0.10f), new Vector2(0.11f, 0.21f), 16, TextAlignmentOptions.Right);
        CreateText(chart, "YMax", yMax, new Vector2(0.005f, 0.83f), new Vector2(0.11f, 0.95f), 16, TextAlignmentOptions.Right);
    }
}
#endif
