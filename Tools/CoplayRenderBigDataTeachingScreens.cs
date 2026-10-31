#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CoplayRenderBigDataTeachingScreens
{
    private static readonly string[] StepIds =
    {
        "bigdata_overview_definition",
        "bigdata_overview_5vs",
        "bigdata_cluster_distribution",
        "bigdata_hdfs_blocks",
        "bigdata_mapreduce_flow",
        "bigdata_spark_iteration",
        "bigdata_mapreduce_spark_comparison",
        "bigdata_sql_tables",
        "bigdata_nosql_families",
        "bigdata_sql_nosql_comparison",
        "bigdata_graph_model",
        "bigdata_graph_use_cases",
        "bigdata_pipeline_quality",
        "bigdata_pipeline_modeling",
        "bigdata_pipeline_deploy_monitor",
        "bigdata_task_regression",
        "bigdata_task_classification",
        "bigdata_task_clustering",
        "bigdata_task_comparison",
        "bigdata_regression_linear",
        "bigdata_regression_forest",
        "bigdata_regression_xgboost",
        "bigdata_regression_metrics",
        "bigdata_classification_logistic",
        "bigdata_classification_trees",
        "bigdata_classification_metrics",
        "bigdata_classification_imbalance",
        "bigdata_kmeans_steps",
        "bigdata_kmeans_scaling",
        "bigdata_kmeans_elbow",
        "bigdata_kmeans_interpretation",
        "bigdata_evaluation_honest",
        "bigdata_evaluation_overfitting",
        "bigdata_evaluation_metric_selection",
        "bigdata_requirements_measurable",
        "bigdata_requirements_tool_selection",
        "bigdata_system_final_intro"
    };

    public static string Execute()
    {
        return ExecuteSubset(StepIds);
    }

    public static string ExecuteClassificationFlow()
    {
        return ExecuteSubset(new[] { "bigdata_task_classification" });
    }

    public static string ExecuteAnalyticsTasks()
    {
        return ExecuteSubset(new[]
        {
            "bigdata_task_regression",
            "bigdata_task_classification",
            "bigdata_task_clustering",
            "bigdata_task_comparison",
        });
    }

    public static string ExecuteNoSqlFamilies()
    {
        return ExecuteSubset(new[] { "bigdata_nosql_families" });
    }

    public static string ExecuteNoSqlAndGraphModel()
    {
        return ExecuteSubset(new[] { "bigdata_nosql_families", "bigdata_graph_model" });
    }

    public static string ExecuteConceptExplanations()
    {
        return ExecuteSubset(new[]
        {
            "bigdata_mapreduce_flow",
            "bigdata_spark_iteration",
            "bigdata_nosql_families",
            "bigdata_pipeline_quality",
            "bigdata_pipeline_modeling",
            "bigdata_pipeline_deploy_monitor",
            "bigdata_task_classification",
            "bigdata_regression_forest",
            "bigdata_regression_xgboost",
            "bigdata_regression_metrics",
            "bigdata_kmeans_steps",
            "bigdata_evaluation_honest",
            "bigdata_system_final_intro",
        });
    }

    public static string ExecuteRegressionMetrics()
    {
        return ExecuteSubset(new[] { "bigdata_regression_metrics" });
    }

    public static string ExecuteGraphTopic()
    {
        return ExecuteSubset(new[] { "bigdata_graph_model", "bigdata_graph_use_cases" });
    }

    public static string ExecuteGraphModel()
    {
        return ExecuteSubset(new[] { "bigdata_graph_model" });
    }

    public static string ExecutePipelineTopic()
    {
        return ExecuteSubset(new[]
        {
            "bigdata_pipeline_quality",
            "bigdata_pipeline_modeling",
            "bigdata_pipeline_deploy_monitor",
        });
    }

    public static string ExecuteRequirementsMeasurable()
    {
        return ExecuteSubset(new[] { "bigdata_requirements_measurable" });
    }

    public static string ExecuteBatch1() => ExecuteSubset(SliceStepIds(0, 5));
    public static string ExecuteBatch2() => ExecuteSubset(SliceStepIds(5, 5));
    public static string ExecuteBatch3() => ExecuteSubset(SliceStepIds(10, 5));
    public static string ExecuteBatch4() => ExecuteSubset(SliceStepIds(15, 5));
    public static string ExecuteBatch5() => ExecuteSubset(SliceStepIds(20, 5));
    public static string ExecuteBatch6() => ExecuteSubset(SliceStepIds(25, 5));
    public static string ExecuteBatch7() => ExecuteSubset(SliceStepIds(30, 5));
    public static string ExecuteBatch8() => ExecuteSubset(SliceStepIds(35, 5));

    private static string[] SliceStepIds(int startIndex, int count)
    {
        int start = Mathf.Clamp(startIndex, 0, StepIds.Length);
        int end = Mathf.Clamp(start + Mathf.Max(0, count), start, StepIds.Length);
        string[] result = new string[end - start];
        System.Array.Copy(StepIds, start, result, 0, result.Length);
        return result;
    }

    public static string ExecuteExpandedExplanations()
    {
        return ExecuteSubset(new[]
        {
            "bigdata_mapreduce_flow",
            "bigdata_pipeline_modeling",
            "bigdata_regression_forest",
            "bigdata_kmeans_steps",
            "bigdata_evaluation_honest",
        });
    }

    private static string ExecuteSubset(string[] stepIds)
    {
        const int width = 1360;
        const int height = 884;
        string outputFolder = Path.GetFullPath("Temp/BigDataTeachingPreviews");
        Directory.CreateDirectory(outputFolder);

        GameObject cameraObject = new GameObject("BigDataPreviewCamera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.025f, 0.035f, 1f);
        camera.orthographic = true;
        camera.cullingMask = 1 << 31;
        camera.transform.position = new Vector3(0f, 0f, -10f);

        GameObject canvasObject = new GameObject("BigDataPreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.layer = 31;
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(width, height);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RenderTexture renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = renderTexture;
        int rendered = 0;
        List<string> typographyIssues = new List<string>();

        try
        {
            foreach (string stepId in stepIds)
            {
                string[] guids = AssetDatabase.FindAssets(stepId + " t:Prefab", new[] { "Assets/Resources/Training/TeachingScreens/level5/bigdata" });
                string assetPath = null;
                int exactMatches = 0;
                foreach (string guid in guids)
                {
                    string candidate = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.Equals(Path.GetFileNameWithoutExtension(candidate), stepId, System.StringComparison.Ordinal))
                    {
                        assetPath = candidate;
                        exactMatches++;
                    }
                }

                if (exactMatches != 1)
                {
                    Debug.LogWarning($"Big Data preview: expected one exact prefab for {stepId}, found {exactMatches}.");
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                GameObject instance = Object.Instantiate(prefab, canvasObject.transform, false);
                instance.name = stepId;
                SetLayerRecursively(instance.transform, 31);
                RectTransform rect = instance.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height);
                rect.localScale = Vector3.one;

                Canvas.ForceUpdateCanvases();
                TMP_Text[] texts = instance.GetComponentsInChildren<TMP_Text>(true);
                foreach (TMP_Text text in texts)
                {
                    text.ForceMeshUpdate(true, true);
                    string objectPath = GetObjectPath(text.transform, instance.transform);
                    if (text.fontSize + 0.01f < 30f || text.fontSizeMin + 0.01f < 30f)
                    {
                        typographyIssues.Add($"{stepId}/{objectPath}: rendered font {text.fontSize:0.##}, minimum {text.fontSizeMin:0.##}");
                    }
                    if (text.isTextOverflowing)
                    {
                        typographyIssues.Add($"{stepId}/{objectPath}: text overflowing");
                    }
                }
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = renderTexture;
                Texture2D image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(outputFolder, stepId + ".png"), image.EncodeToPNG());
                Object.DestroyImmediate(image);
                RenderTexture.active = previous;
                Object.DestroyImmediate(instance);
                rendered++;
            }
        }
        finally
        {
            camera.targetTexture = null;
            renderTexture.Release();
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(canvasObject);
            Object.DestroyImmediate(cameraObject);
        }

        string auditPath = Path.Combine(outputFolder, "typography_audit.txt");
        if (typographyIssues.Count == 0)
        {
            File.WriteAllText(auditPath, "No typography issues detected at 1360x884.\n");
        }
        else
        {
            File.WriteAllLines(auditPath, typographyIssues);
        }
        return $"Rendered {rendered}/{stepIds.Length} Big Data previews to {outputFolder}. Typography issues: {typographyIssues.Count}. Audit: {auditPath}";
    }

    private static string GetObjectPath(Transform target, Transform root)
    {
        List<string> names = new List<string>();
        Transform current = target;
        while (current != null && current != root)
        {
            names.Add(current.name);
            current = current.parent;
        }
        names.Reverse();
        return string.Join("/", names);
    }

    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
        {
            SetLayerRecursively(root.GetChild(i), layer);
        }
    }
}
#endif
