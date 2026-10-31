#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class CoplayRenderCpsTeachingScreens
{
    private static readonly string[] StepIds =
    {
        "cps_overview_loop",
        "cps_overview_embedded",
        "cps_overview_iot",
        "cps_overview_comparison",
        "cps_sampling_quantization_aliasing",
        "cps_fsm_elements",
        "cps_fsm_traffic_light_example",
        "cps_fsm_moore",
        "cps_fsm_mealy",
        "cps_fsm_moore_mealy_comparison",
        "cps_hybrid_automaton",
        "cps_hybrid_hysteresis_summary",
        "cps_von_neumann_architecture",
        "cps_von_neumann_cycle_bottleneck",
        "cps_numbers_unsigned",
        "cps_numbers_twos_complement",
        "cps_numbers_overflow_safety",
        "cps_interfaces_serial_parallel_comparison",
        "cps_interfaces_async_spi",
        "cps_timers_capture_compare_pwm",
        "cps_interrupts_irq",
        "cps_interrupts_architectures",
        "cps_reliability_unused_state_codes",
        "cps_reliability_parity_error_codes",
        "cps_reliability_tmr",
        "cps_reliability_fail_safe",
        "cps_requirements_autonomy_safety",
        "cps_testing_simulation",
        "cps_testing_hil",
        "cps_system_final_intro"
    };

    private static readonly string[] HybridLabelStepIds =
    {
        "cps_hybrid_automaton",
        "cps_hybrid_hysteresis_summary"
    };

    private static readonly string[] FsmMooreMealyStepIds =
    {
        "cps_fsm_moore",
        "cps_fsm_mealy"
    };

    private static readonly string[] ParityStepIds =
    {
        "cps_reliability_parity_error_codes"
    };

    private static readonly string[] TimerCaptureCompareStepIds =
    {
        "cps_timers_capture_compare_pwm"
    };

    private static readonly string[] FlowArrowHeadStepIds =
    {
        "cps_system_final_intro",
        "cps_hybrid_automaton",
        "cps_hybrid_hysteresis_summary",
        "cps_interfaces_async_spi",
        "cps_interrupts_polling",
        "cps_interrupts_irq",
        "cps_testing_evidence_methods"
    };

    public static string Execute()
    {
        return ExecuteSubset(StepIds);
    }

    public static string ExecuteHybridLabelFix()
    {
        return ExecuteSubset(HybridLabelStepIds);
    }

    public static string ExecuteFsmMooreMealy()
    {
        return ExecuteSubset(FsmMooreMealyStepIds);
    }

    public static string ExecuteParityImageFix()
    {
        return ExecuteSubset(ParityStepIds);
    }

    public static string ExecuteTimerCaptureCompareLabels()
    {
        return ExecuteSubset(TimerCaptureCompareStepIds);
    }

    public static string ExecuteFlowArrowHeadUpgrade()
    {
        return ExecuteSubset(FlowArrowHeadStepIds);
    }

    private static string ExecuteSubset(string[] stepIds)
    {
        const int width = 1360;
        const int height = 884;
        string outputFolder = Path.GetFullPath("Temp/CpsTeachingPreviews");
        Directory.CreateDirectory(outputFolder);

        GameObject cameraObject = new GameObject("CpsPreviewCamera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.02f, 0.025f, 0.035f, 1f);
        camera.orthographic = true;
        camera.cullingMask = 1 << 31;
        camera.transform.position = new Vector3(0f, 0f, -10f);

        GameObject canvasObject = new GameObject("CpsPreviewCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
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

        try
        {
            foreach (string stepId in stepIds)
            {
                string[] guids = AssetDatabase.FindAssets(stepId + " t:Prefab", new[] { "Assets/Resources/Training/TeachingScreens/level4/cps" });
                string assetPath = null;
                int exactMatches = 0;
                for (int i = 0; i < guids.Length; i++)
                {
                    string candidatePath = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.Equals(Path.GetFileNameWithoutExtension(candidatePath), stepId, System.StringComparison.Ordinal))
                    {
                        assetPath = candidatePath;
                        exactMatches++;
                    }
                }
                if (exactMatches != 1)
                {
                    Debug.LogWarning($"CPS preview: expected one exact prefab for {stepId}, found {exactMatches}.");
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                GameObject instance = Object.Instantiate(prefab, canvasObject.transform, false);
                instance.name = stepId;
                SetLayerRecursively(instance.transform, 31);
                RectTransform rect = instance.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(width, height);
                rect.localScale = Vector3.one;

                // AspectRatioFitter and nested layout groups can require more than one editor-mode
                // layout pass immediately after prefab instantiation. Force a stable layout before
                // capturing so the preview matches the settled runtime frame.
                for (int layoutPass = 0; layoutPass < 3; layoutPass++)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                    Canvas.ForceUpdateCanvases();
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

        return $"Rendered {rendered}/{stepIds.Length} CPS previews to {outputFolder}.";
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
