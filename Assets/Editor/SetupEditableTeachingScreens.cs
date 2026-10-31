#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class SetupEditableTeachingScreens
{
    private const string RootPrefabFolder = "Assets/Resources/Training/TeachingScreens";
    private const string LegacyLevel2PrefabFolder = RootPrefabFolder + "/level2";
    private const string Level2MechatronicsFolder = RootPrefabFolder + "/level2/mechatronics";
    private const string Level3IotFolder = RootPrefabFolder + "/level3/iot";
    private const string PrefabFolder = Level2MechatronicsFolder;
    private static readonly Vector2 DesignSize = new Vector2(1360f, 884f);
    private static readonly string[] ConnectivityDecisionHeaders =
    {
        "Connection", "Typical\nrange", "Typical\ndata rate", "Power", "Cost", "Best fit"
    };
    private static readonly string[,] ConnectivityDecisionRows =
    {
        { "Wi-Fi /\nEthernet", "Wi-Fi 20–50\nEthernet 100\nm", "Both\n100–1000 Mb/s", "High draw;\nprefer plugged\nor recharged", "Low network\ncost if LAN\nalready exists", "Choose for\nbandwidth and\nlocal reliability" },
        { "Cellular\n4G / 5G", "Typical cell\n1–10 km", "4G 10–100\n5G 100–1000+\nMb/s", "Higher radio\npower; plan\nbattery use", "Module plus\nSIM/service\nfee", "Choose when\nremote/mobile\nneeds coverage" },
        { "LoRa /\nNB-IoT", "LoRa 2–15\nNB-IoT ≤40\nkm", "LoRa 0.3–50\nNB-IoT 21–150\nkb/s", "Very low;\nlong battery\noperation", "Low-mid;\nnetwork access\nvaries", "Choose when\nrange and\nbattery dominate" },
        { "Zigbee /\nBluetooth", "Zigbee / BLE\n10–100 m", "Zigbee 250\nBLE 125–2000\nkb/s", "Low;\nbattery nodes\nare practical", "Low modules;\ngateway may\nbe needed", "Choose for\nnearby devices\nor local mesh" }
    };
    private static readonly string[] MechatronicsFullScreenStepIds =
    {
        "sensor_signal",
        "sensor_choice",
        "sensor_temperature",
        "sensor_position",
        "sensor_proximity",
        "sensor_force_pressure",
        "sensor_light",
        "actuator_types",
        "actuator_choice",
        "control_open_loop",
        "control_closed_loop",
        "pid_controller",
        "signals_interface_flow",
        "signals_interface_key_ideas",
        "requirements_mechatronics",
        "requirements_mechatronics_example",
        "testing_mechatronics_overview",
        "testing_step_response",
        "testing_application"
    };

    [MenuItem("Tools/Training/Prepare Mechatronics Teaching Screens (Preserve Existing Prefabs)")]
    public static void Execute()
    {
        ExecuteInternal(false);
    }

    [MenuItem("Tools/Training/Rebuild Mechatronics Testing Screens (Overwrite)")]
    public static void ExecuteOverwrite()
    {
        ExecuteInternal(true);
    }

    [MenuItem("Tools/Training/Organize Teaching Screen Prefabs By Level")]
    public static void OrganizeTeachingScreenPrefabsByLevel()
    {
        EnsureFolder(RootPrefabFolder);
        MoveKnownTeachingScreenAssets();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: Teaching screen prefabs are organized by level and submodule.");
    }

    [MenuItem("Tools/Training/Compact Level3 IoT Teaching Headers")]
    public static void CompactLevel3IotTeachingHeaders()
    {
        EnsureFolder(Level3IotFolder);

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { Level3IotFolder });
        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (ApplyCompactLevel3IotLayout(root, path))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: Level3 IoT teaching headers compacted and body areas expanded.");
    }

    [MenuItem("Tools/Training/Normalize Teaching Screen Card Detail Fonts")]
    public static void NormalizeTeachingScreenCardDetailFonts()
    {
        EnsureFolder(RootPrefabFolder);

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { RootPrefabFolder });
        int changedCount = 0;
        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = ApplyTeachingCardDetailFontHierarchy(root.transform);
                changed |= ApplyCompactLevel3IotLayout(root, path);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    changedCount++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupEditableTeachingScreens: normalized card detail font hierarchy in {changedCount} teaching screen prefabs.");
    }

    public static string ValidateLevel3IotCompactHeaders()
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { Level3IotFolder });
        int total = 0;
        int compact = 0;
        int expanded = 0;

        for (int i = 0; i < prefabGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
            if (string.IsNullOrWhiteSpace(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                total++;
                RectTransform title = FindDirectChildRect(root.transform, "Title");
                RectTransform subtitle = FindDirectChildRect(root.transform, "Subtitle");
                if (title != null && subtitle != null && title.anchorMin.y >= 0.92f && subtitle.anchorMin.y >= 0.86f)
                {
                    compact++;
                }

                if (HasExpandedLevel3Body(root.transform))
                {
                    expanded++;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        return $"Level3 IoT compact headers: {compact}/{total}; expanded body prefabs: {expanded}/{total}.";
    }

    [MenuItem("Tools/Training/Rebuild Testing Overview Screen (Overwrite)")]
    public static void ExecuteTestingOverviewOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(PrefabFolder);
        CreateTestingOverview(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: Testing overview teaching screen prefab is ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Overview Screen (Overwrite)")]
    public static void ExecuteIotOverviewOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        CreateIotOverview(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT overview teaching screen prefab is ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Connectivity Screen (Overwrite)")]
    public static void ExecuteIotConnectivityOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        CreateIotConnectivity(true);
        CreateIotConnectivityOptions(true);
        CreateIotConnectivitySelection(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT connectivity teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Refresh IoT Connectivity Static Screens")]
    public static void ExecuteIotConnectivityStaticRefresh()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        RefreshIotConnectivityStaticScreens();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT connectivity static teaching screens are refreshed.");
    }

    [MenuItem("Tools/Training/Refresh IoT Connectivity Selection Metrics (Preserve Layout)")]
    public static void RefreshIotConnectivitySelectionMetrics()
    {
        string path = GetRootPrefabPath("iot_connectivity_selection");
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool changed = false;
        try
        {
            changed |= SetConnectivityDecisionTableText(root.transform, "Header_1", ConnectivityDecisionHeaders[1]);
            changed |= SetConnectivityDecisionTableText(root.transform, "Header_2", ConnectivityDecisionHeaders[2]);

            for (int row = 0; row < ConnectivityDecisionRows.GetLength(0); row++)
            {
                changed |= SetConnectivityDecisionTableText(root.transform, $"Row_{row}_Cell_1", ConnectivityDecisionRows[row, 1]);
                changed |= SetConnectivityDecisionTableText(root.transform, $"Row_{row}_Cell_2", ConnectivityDecisionRows[row, 2]);
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"SetupEditableTeachingScreens: IoT connectivity selection metrics {(changed ? "updated" : "already current")}; layout and unrelated cells were preserved.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Edge Cloud Screen (Overwrite)")]
    public static void ExecuteIotEdgeCloudOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        CreateIotEdgeIntro(true);
        CreateIotCloudIntro(true);
        CreateIotEdgeCloud(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT edge/cloud teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Protocols Screen (Overwrite)")]
    public static void ExecuteIotProtocolsOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_protocols_mqtt_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_protocols_rest_coap_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_protocols_data_security_image"));
        CreateIotProtocolsMqtt(true);
        CreateIotProtocolsRestCoap(true);
        CreateIotProtocolsMqttRestComparison(true);
        CreateIotProtocolsDataSecurity(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT protocols teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT MQTT REST Comparison Screen (Overwrite)")]
    public static void ExecuteIotProtocolsMqttRestComparisonOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        CreateIotProtocolsMqttRestComparison(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT MQTT/REST comparison teaching screen prefab is ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Cloud Dashboard Screen (Overwrite)")]
    public static void ExecuteIotCloudDashboardOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_cloud_pipeline_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_cloud_ingest_store_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_cloud_process_action_image"));
        CreateIotCloudPipeline(true);
        CreateIotCloudIngestStore(true);
        CreateIotCloudProcessAction(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT cloud dashboard teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Data Flow Architecture Screen (Overwrite)")]
    public static void ExecuteIotArchitectureOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_architecture_flow_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_architecture_summary_image"));
        CreateIotArchitectureFlow(true);
        CreateIotArchitectureSummary(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT data flow architecture teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Requirements Screen (Overwrite)")]
    public static void ExecuteIotRequirementsOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_requirements_overview_image"));
        CreateIotRequirementsOverview(true);
        CreateIotRequirementsChecklist(true);
        CreateIotRequirementsSpecification(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT requirements teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Testing Screen (Overwrite)")]
    public static void ExecuteIotTestingOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_testing_overview_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_testing_network_quality_image"));
        ConfigureTeachingImageSprite(GetTeachingImageAssetPath("iot_testing_resilience_security_image"));
        CreateIotTestingOverview(true);
        CreateIotTestingNetworkQuality(true);
        CreateIotTestingResilienceSecurity(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT testing teaching screen prefabs are ready.");
    }

    [MenuItem("Tools/Training/Rebuild IoT Final System Intro Screen (Overwrite)")]
    public static void ExecuteIotFinalSystemIntroOverwrite()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(RootPrefabFolder);
        CreateIotFinalSystemIntro(true);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: IoT final system intro teaching screen prefab is ready.");
    }

    public static string ValidateIotRequirementsTextLayout()
    {
        string[] stepIds =
        {
            "iot_requirements_overview",
            "iot_requirements_checklist",
            "iot_requirements_specification"
        };

        List<string> issues = new List<string>();
        for (int i = 0; i < stepIds.Length; i++)
        {
            string path = GetRootPrefabPath(stepIds[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add($"{stepIds[i]}: missing prefab");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    RectTransform rect = text.rectTransform;
                    Vector2 size = GetReferenceSize(rect);
                    if (size.x <= 1f || size.y <= 1f)
                    {
                        continue;
                    }

                    Vector2 preferred = text.GetPreferredValues(text.text, Mathf.Max(1f, size.x - 8f), 0f);
                    if (preferred.y > size.y + 6f)
                    {
                        issues.Add($"{stepIds[i]}/{text.name}: preferred height {preferred.y:0.0} > rect {size.y:0.0}");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (issues.Count == 0)
        {
            return "IoT requirements text layout: no obvious TMP height overflow in 3/3 prefabs.";
        }

        StringBuilder builder = new StringBuilder("IoT requirements text layout issues:");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine();
            builder.Append("- ");
            builder.Append(issues[i]);
        }

        return builder.ToString();
    }

    public static string ValidateIotTestingTextLayout()
    {
        string[] stepIds =
        {
            "iot_testing_overview",
            "iot_testing_network_quality",
            "iot_testing_resilience_security"
        };

        List<string> issues = new List<string>();
        for (int i = 0; i < stepIds.Length; i++)
        {
            string path = GetRootPrefabPath(stepIds[i]);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                issues.Add($"{stepIds[i]}: missing prefab");
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
                for (int textIndex = 0; textIndex < texts.Length; textIndex++)
                {
                    TMP_Text text = texts[textIndex];
                    RectTransform rect = text.rectTransform;
                    Vector2 size = GetReferenceSize(rect);
                    if (size.x <= 1f || size.y <= 1f)
                    {
                        continue;
                    }

                    Vector2 preferred = text.GetPreferredValues(text.text, Mathf.Max(1f, size.x - 8f), 0f);
                    if (preferred.y > size.y + 6f)
                    {
                        issues.Add($"{stepIds[i]}/{text.name}: preferred height {preferred.y:0.0} > rect {size.y:0.0}");
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        if (issues.Count == 0)
        {
            return "IoT testing text layout: no obvious TMP height overflow in 3/3 prefabs.";
        }

        StringBuilder builder = new StringBuilder("IoT testing text layout issues:");
        for (int i = 0; i < issues.Count; i++)
        {
            builder.AppendLine();
            builder.Append("- ");
            builder.Append(issues[i]);
        }

        return builder.ToString();
    }

    [MenuItem("Tools/Training/Fix Teaching Screen Prefab Root Layout")]
    public static void FixTeachingScreenPrefabRootLayout()
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(PrefabFolder);

        foreach (string stepId in MechatronicsFullScreenStepIds)
        {
            string path = GetPrefabPath(stepId);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                ApplyRootDesignCanvas(root, stepId);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: Teaching screen prefab root layouts are fixed.");
    }

    private static void ExecuteInternal(bool overwriteExisting)
    {
        EnsureFolder("Assets/Resources/Training");
        EnsureFolder(PrefabFolder);

        foreach (string stepId in MechatronicsFullScreenStepIds)
        {
            switch (stepId)
            {
                case "testing_mechatronics_overview":
                    CreateTestingOverview(overwriteExisting);
                    break;
                case "testing_step_response":
                    CreateTestingStepResponse(overwriteExisting);
                    break;
                case "testing_application":
                    CreateTestingApplication(overwriteExisting);
                    break;
                default:
                    ValidateExistingEditableScreen(stepId);
                    break;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SetupEditableTeachingScreens: Editable teaching screen prefabs are ready.");
    }

    private static void ValidateExistingEditableScreen(string stepId)
    {
        string path = GetPrefabPath(stepId);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: Missing user-authored teaching screen prefab at {path}.");
            return;
        }

        TeachingFullScreenPage page = prefab.GetComponent<TeachingFullScreenPage>();
        if (page == null)
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: {path} is missing TeachingFullScreenPage.");
            return;
        }

        if (!string.Equals(page.stepId, stepId, StringComparison.Ordinal))
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: {path} declares stepId '{page.stepId}' instead of '{stepId}'.");
            return;
        }

        Debug.Log($"SetupEditableTeachingScreens: Keeping user-authored prefab {path}.");
    }

    private static void CreateTestingOverview(bool overwriteExisting)
    {
        const string stepId = "testing_mechatronics_overview";
        string path = GetPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);

        RectTransform flow = CreatePanel(root.transform, "EvidenceFlow", new Vector2(0.04f, 0.67f), new Vector2(0.96f, 0.95f), new Color(0.11f, 0.15f, 0.20f, 1f));
        string[] labels = { "Requirement\nmeasurable target", "Test plan\ncondition + setup", "Run methods\nchoose evidence", "Metrics\nnumbers from data", "Pass / fail\ncompare to rule" };
        for (int i = 0; i < labels.Length; i++)
        {
            float left = 0.02f + i * 0.196f;
            RectTransform card = CreatePanel(flow, "Flow_" + (i + 1), new Vector2(left, 0.18f), new Vector2(left + 0.16f, 0.82f), FlowColor(i));
            CreateText(card, "Text", labels[i], Vector2.zero, Vector2.one, 22, TextAlignmentOptions.Center);
            if (i < labels.Length - 1)
            {
                CreateLine(flow, "Arrow_" + (i + 1), new Vector2(left + 0.155f, 0.50f), new Vector2(left + 0.198f, 0.50f), HighContrastCyan(), 8f);
            }
        }

        RectTransform methods = CreatePanel(root.transform, "MethodBranches", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.62f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(methods, "Note", "Each method feeds evidence into the same metric and pass/fail decision.", new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.96f), 24, TextAlignmentOptions.Center);

        Color branchLine = HighContrastCyan();
        CreateLine(methods, "MethodBranchBus", new Vector2(0.15f, 0.76f), new Vector2(0.87f, 0.76f), branchLine, 7f);
        CreateLine(methods, "Branch_Calibration", new Vector2(0.15f, 0.76f), new Vector2(0.15f, 0.66f), branchLine, 6f);
        CreateLine(methods, "Branch_AccuracyRepeatability", new Vector2(0.39f, 0.76f), new Vector2(0.39f, 0.66f), branchLine, 6f);
        CreateLine(methods, "Branch_StepResponseStability", new Vector2(0.63f, 0.76f), new Vector2(0.63f, 0.66f), branchLine, 6f);
        CreateLine(methods, "Branch_DisturbanceRecovery", new Vector2(0.87f, 0.76f), new Vector2(0.87f, 0.66f), branchLine, 6f);

        CreateMiniMethodCard(methods, "Calibration", "known reference\nsensor offset", new Vector2(0.04f, 0.10f), new Vector2(0.26f, 0.66f), new Color(0.04f, 0.49f, 0.62f, 1f));
        CreateMiniMethodCard(methods, "Accuracy &\nrepeatability", "error + spread", new Vector2(0.28f, 0.10f), new Vector2(0.50f, 0.66f), new Color(0.17f, 0.55f, 0.31f, 1f));
        CreateMiniMethodCard(methods, "Step-response\n+ stability", "rise / settle /\noscillation", new Vector2(0.52f, 0.10f), new Vector2(0.74f, 0.66f), new Color(0.78f, 0.45f, 0.13f, 1f));
        CreateMiniMethodCard(methods, "Disturbance /\nload recovery", "return to band", new Vector2(0.76f, 0.10f), new Vector2(0.98f, 0.66f), new Color(0.38f, 0.32f, 0.67f, 1f));

        SavePrefab(root, path);
    }

    private static void CreateTestingStepResponse(bool overwriteExisting)
    {
        const string stepId = "testing_step_response";
        string path = GetPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        RectTransform chart = CreatePanel(root.transform, "StepResponseChart", new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.94f), new Color(0.09f, 0.115f, 0.145f, 1f));

        Color axis = new Color(0.78f, 0.86f, 0.94f, 1f);
        Color green = new Color(0.28f, 0.95f, 0.62f, 1f);
        Color cyan = HighContrastCyan();
        Color yellow = new Color(1f, 0.82f, 0.22f, 1f);

        CreateText(chart, "YAxisLabel", "Output", new Vector2(0.02f, 0.75f), new Vector2(0.13f, 0.86f), 20, TextAlignmentOptions.Center);
        CreateText(chart, "XAxisLabel", "Time", new Vector2(0.84f, 0.03f), new Vector2(0.95f, 0.12f), 20, TextAlignmentOptions.Center);
        CreateLine(chart, "YAxis", new Vector2(0.12f, 0.14f), new Vector2(0.12f, 0.84f), axis, 5f);
        CreateLine(chart, "XAxis", new Vector2(0.12f, 0.14f), new Vector2(0.91f, 0.14f), axis, 5f);
        CreateBand(chart, "ToleranceBand", new Vector2(0.17f, 0.60f), new Vector2(0.88f, 0.72f), new Color(0.28f, 0.95f, 0.62f, 0.16f));
        CreateLine(chart, "SetPoint", new Vector2(0.17f, 0.66f), new Vector2(0.88f, 0.66f), green, 5f);
        CreateText(chart, "SetPointLabel", "set-point band", new Vector2(0.74f, 0.73f), new Vector2(0.93f, 0.84f), 22, TextAlignmentOptions.Center);

        Vector2[] points =
        {
            new Vector2(0.17f, 0.22f),
            new Vector2(0.25f, 0.34f),
            new Vector2(0.35f, 0.61f),
            new Vector2(0.44f, 0.81f),
            new Vector2(0.54f, 0.55f),
            new Vector2(0.66f, 0.69f),
            new Vector2(0.78f, 0.65f),
            new Vector2(0.88f, 0.66f)
        };
        for (int i = 0; i < points.Length - 1; i++)
            CreateLine(chart, "ResponseCurve_" + i, points[i], points[i + 1], cyan, 7f);

        CreateMetricLabel(chart, "RiseTime", "rise time", new Vector2(0.21f, 0.40f), yellow);
        CreateMetricLabel(chart, "Overshoot", "overshoot", new Vector2(0.43f, 0.84f), yellow);
        CreateMetricLabel(chart, "SettlingTime", "settling time", new Vector2(0.60f, 0.38f), yellow);
        CreateMetricLabel(chart, "FinalError", "steady-state error", new Vector2(0.77f, 0.45f), yellow);
        CreateText(chart, "PassRule", "Pass only if the logged curve meets the response-time, tolerance, and stability rules.", new Vector2(0.12f, 0.02f), new Vector2(0.88f, 0.10f), 22, TextAlignmentOptions.Center);

        SavePrefab(root, path);
    }

    private static void CreateTestingApplication(bool overwriteExisting)
    {
        const string stepId = "testing_application";
        string path = GetPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);

        RectTransform calibration = CreatePanel(root.transform, "CalibrationPanel", new Vector2(0.04f, 0.55f), new Vector2(0.48f, 0.94f), new Color(0.04f, 0.49f, 0.62f, 1f));
        RectTransform repeatability = CreatePanel(root.transform, "RepeatabilityPanel", new Vector2(0.52f, 0.55f), new Vector2(0.96f, 0.94f), new Color(0.17f, 0.55f, 0.31f, 1f));
        RectTransform step = CreatePanel(root.transform, "StepResponsePanel", new Vector2(0.04f, 0.08f), new Vector2(0.48f, 0.47f), new Color(0.78f, 0.45f, 0.13f, 1f));
        RectTransform disturbance = CreatePanel(root.transform, "DisturbancePanel", new Vector2(0.52f, 0.08f), new Vector2(0.96f, 0.47f), new Color(0.38f, 0.32f, 0.67f, 1f));

        BuildCalibrationPanel(calibration);
        BuildRepeatabilityPanel(repeatability);
        BuildStepPanel(step);
        BuildDisturbancePanel(disturbance);

        SavePrefab(root, path);
    }

    private static void CreateIotOverview(bool overwriteExisting)
    {
        const string stepId = "iot_overview";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Broad overview of IoT", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 48, TextAlignmentOptions.Left);
        CreateText(root.transform, "Subtitle", "Physical devices with sensors + connectivity send data to the cloud and receive commands back.", new Vector2(0.04f, 0.83f), new Vector2(0.96f, 0.895f), 32, TextAlignmentOptions.Left);

        RectTransform flow = CreatePanel(root.transform, "IoTWorkflow", new Vector2(0.035f, 0.33f), new Vector2(0.965f, 0.82f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(flow, "FlowTitle", "SENSE  ->  CONNECT  ->  CLOUD  ->  INSIGHT / ACT", new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.97f), 38, TextAlignmentOptions.Center);

        Color sensorColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color connectColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color cloudColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color actionColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color dataLine = HighContrastCyan();
        Color commandLine = new Color(1f, 0.68f, 0.18f, 1f);

        CreateMiniMethodCard(flow, "Sensing\ndevice", "Fryer + temperature sensor\ncaptures machine data.", new Vector2(0.025f, 0.43f), new Vector2(0.255f, 0.76f), sensorColor, 29, 23);
        CreateMiniMethodCard(flow, "Connectivity", "Network module\nmoves small data reliably.", new Vector2(0.315f, 0.43f), new Vector2(0.475f, 0.76f), connectColor, 29, 23);
        CreateMiniMethodCard(flow, "Cloud", "IoT hub stores history\nand runs rules.", new Vector2(0.535f, 0.43f), new Vector2(0.695f, 0.76f), cloudColor, 29, 23);
        CreateMiniMethodCard(flow, "Dashboard\ninsight", "Remote team watches\nmany fryers anywhere.", new Vector2(0.755f, 0.43f), new Vector2(0.975f, 0.76f), sensorColor, 29, 23);
        CreateMiniMethodCard(flow, "History", "The cloud keeps a\nmachine-by-machine record.", new Vector2(0.535f, 0.11f), new Vector2(0.695f, 0.34f), cloudColor, 28, 22);
        CreateMiniMethodCard(flow, "Command\nback", "Alert, set-point,\nor control instruction.", new Vector2(0.315f, 0.11f), new Vector2(0.475f, 0.34f), actionColor, 28, 22);
        CreateMiniMethodCard(flow, "Action", "The machine adjusts,\nor the team responds.", new Vector2(0.025f, 0.11f), new Vector2(0.255f, 0.34f), actionColor, 28, 22);

        CreateLine(flow, "DataLine_1", new Vector2(0.255f, 0.595f), new Vector2(0.315f, 0.595f), dataLine, 8f);
        CreateLine(flow, "DataLine_2", new Vector2(0.475f, 0.595f), new Vector2(0.535f, 0.595f), dataLine, 8f);
        CreateLine(flow, "DataLine_3", new Vector2(0.695f, 0.595f), new Vector2(0.755f, 0.595f), dataLine, 8f);
        CreateLine(flow, "HistoryLine", new Vector2(0.615f, 0.43f), new Vector2(0.615f, 0.34f), dataLine, 6f);

        CreateLine(flow, "CommandLine_1", new Vector2(0.755f, 0.43f), new Vector2(0.475f, 0.34f), commandLine, 7f);
        CreateLine(flow, "CommandLine_2", new Vector2(0.315f, 0.225f), new Vector2(0.255f, 0.225f), commandLine, 7f);

        CreateMetricLabel(flow, "DataUpLabel", "data up", new Vector2(0.50f, 0.80f), dataLine, 23);
        CreateMetricLabel(flow, "CommandDownLabel", "command back", new Vector2(0.50f, 0.08f), commandLine, 23);

        RectTransform dataPacket = CreatePacket(flow, "DataPacket", new Vector2(0.14f, 0.595f), dataLine, "data", 22);
        RectTransform commandPacket = CreatePacket(flow, "CommandPacket", new Vector2(0.865f, 0.43f), commandLine, "cmd", 22);
        RectTransform[] dataPath =
        {
            CreateAnchorPoint(flow, "DataPath_SensingDevice", new Vector2(0.14f, 0.595f)),
            CreateAnchorPoint(flow, "DataPath_Connectivity", new Vector2(0.395f, 0.595f)),
            CreateAnchorPoint(flow, "DataPath_Cloud", new Vector2(0.615f, 0.595f)),
            CreateAnchorPoint(flow, "DataPath_Dashboard", new Vector2(0.865f, 0.595f))
        };
        RectTransform[] commandPath =
        {
            CreateAnchorPoint(flow, "CommandPath_Dashboard", new Vector2(0.865f, 0.43f)),
            CreateAnchorPoint(flow, "CommandPath_CommandEntry", new Vector2(0.475f, 0.34f)),
            CreateAnchorPoint(flow, "CommandPath_Command", new Vector2(0.395f, 0.225f)),
            CreateAnchorPoint(flow, "CommandPath_Action", new Vector2(0.14f, 0.225f))
        };

        AddIotOverviewAnimator(root, dataPacket, commandPacket, dataPath, commandPath);

        CreateMiniMethodCard(root.transform, "Connected\nsystem", "Sensing device, network, cloud, dashboard, and command path work together.", new Vector2(0.035f, 0.055f), new Vector2(0.315f, 0.28f), connectColor, 31, 25);
        CreateMiniMethodCard(root.transform, "Operations\nvalue", "Remote monitoring, remote control, many-machine visibility, and historical records support decisions.", new Vector2(0.36f, 0.055f), new Vector2(0.64f, 0.28f), sensorColor, 31, 25);
        CreateMiniMethodCard(root.transform, "Fryer\nexample", "Temperature data follows SENSE -> CONNECT -> CLOUD -> INSIGHT; alert or set-point returns as action.", new Vector2(0.685f, 0.055f), new Vector2(0.965f, 0.28f), actionColor, 31, 25);

        SavePrefab(root, path);
    }

    private static void CreateIotConnectivity(bool overwriteExisting)
    {
        const string stepId = "iot_connectivity";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "IoT device architecture", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 48, TextAlignmentOptions.Left).fontSizeMin = 30f;
        CreateText(root.transform, "Subtitle", "An IoT device combines one or more sensors, a small processor, and a network module.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        Color sensorColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color processorColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color networkColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color cyan = HighContrastCyan();

        RectTransform architecture = CreatePanel(root.transform, "DeviceArchitecture", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(architecture, "PanelTitle", "A device turns physical signals into network messages", new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.97f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(architecture, "Sensor(s)", "Capture real-world\nsignals.", new Vector2(0.055f, 0.31f), new Vector2(0.295f, 0.79f), sensorColor, 38, 30, 30f);
        CreateMiniMethodCard(architecture, "Small\nprocessor", "Reads, filters,\nand formats data.", new Vector2(0.38f, 0.31f), new Vector2(0.62f, 0.79f), processorColor, 38, 30, 30f);
        CreateMiniMethodCard(architecture, "Network\nmodule", "Sends data out\nand receives messages.", new Vector2(0.705f, 0.31f), new Vector2(0.945f, 0.79f), networkColor, 38, 30, 30f);
        CreateLine(architecture, "DeviceLine_1", new Vector2(0.295f, 0.54f), new Vector2(0.38f, 0.54f), cyan, 8f);
        CreateLine(architecture, "DeviceLine_2", new Vector2(0.62f, 0.54f), new Vector2(0.705f, 0.54f), cyan, 8f);
        CreateText(architecture, "ArchitectureNote", "Sensors create readings. The processor prepares them. The network module makes the device reachable.", new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.23f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotConnectivityOptions(bool overwriteExisting)
    {
        const string stepId = "iot_connectivity_options";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Connectivity choices", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 48, TextAlignmentOptions.Left).fontSizeMin = 30f;
        CreateText(root.transform, "Subtitle", "Different links trade off range, data rate, power, and cost.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        Color sensorColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color processorColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color networkColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color optionColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color cyan = HighContrastCyan();

        RectTransform connectivity = CreatePanel(root.transform, "ConnectivityAnimation", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(connectivity, "PanelTitle", "Connectivity choices", new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.97f), 34, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(connectivity, "Network\nmodule", "The device link\nselects a network.", new Vector2(0.035f, 0.38f), new Vector2(0.255f, 0.72f), networkColor, 34, 30, 30f);
        TMP_Text guideText = CreateText(connectivity, "SelectionGuideText", "Match the link to range, data rate, power budget, and cost.", new Vector2(0.035f, 0.10f), new Vector2(0.255f, 0.32f), 30, TextAlignmentOptions.Center);
        guideText.fontSizeMin = 30f;
        guideText.color = new Color(0.86f, 0.96f, 1f, 1f);

        CreateMiniMethodCard(connectivity, "Wi-Fi /\nEthernet", "high data\nshort/local range", new Vector2(0.34f, 0.55f), new Vector2(0.62f, 0.82f), optionColor, 34, 30, 30f);
        CreateMiniMethodCard(connectivity, "Cellular\n4G / 5G", "wide area\nmedium-high data", new Vector2(0.68f, 0.55f), new Vector2(0.96f, 0.82f), sensorColor, 34, 30, 30f);
        CreateMiniMethodCard(connectivity, "LoRa /\nNB-IoT", "long range\nlow power", new Vector2(0.34f, 0.12f), new Vector2(0.62f, 0.39f), processorColor, 34, 30, 30f);
        CreateMiniMethodCard(connectivity, "Zigbee /\nBluetooth", "short range\nlow-medium data", new Vector2(0.68f, 0.12f), new Vector2(0.96f, 0.39f), networkColor, 34, 30, 30f);

        CreateLine(connectivity, "OptionLine_Wifi", new Vector2(0.255f, 0.53f), new Vector2(0.34f, 0.685f), cyan, 5f);
        CreateLine(connectivity, "OptionLine_Cellular", new Vector2(0.255f, 0.53f), new Vector2(0.68f, 0.685f), cyan, 5f);
        CreateLine(connectivity, "OptionLine_Lora", new Vector2(0.255f, 0.53f), new Vector2(0.34f, 0.255f), cyan, 5f);
        CreateLine(connectivity, "OptionLine_Short", new Vector2(0.255f, 0.53f), new Vector2(0.68f, 0.255f), cyan, 5f);

        SavePrefab(root, path);
    }

    private static void RefreshIotConnectivityStaticScreens()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(GetRootPrefabPath("iot_connectivity")) == null)
        {
            CreateIotConnectivity(false);
        }

        StripMotionObjectsFromPrefab(
            "iot_connectivity",
            "IoTOverviewScreenAnimator",
            new[] { "DeviceDataPacket", "DevicePath_Sensors", "DevicePath_Processor", "DevicePath_NetworkModule" });

        if (AssetDatabase.LoadAssetAtPath<GameObject>(GetRootPrefabPath("iot_connectivity_options")) == null)
        {
            CreateIotConnectivityOptions(false);
        }

        StripMotionObjectsFromPrefab(
            "iot_connectivity_options",
            "IoTConnectivityScreenAnimator",
            new[] { "LinkPacket", "LinkSource", "Target_WifiEthernet", "Target_Cellular", "Target_LoraNbIot", "Target_ZigbeeBluetooth" });
        NormalizeConnectivityOptionsGuideText();

        CreateIotConnectivitySelection(true);
    }

    private static void StripMotionObjectsFromPrefab(string stepId, string animatorClassName, string[] objectNames)
    {
        string path = GetRootPrefabPath(stepId);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: {path} does not exist; cannot remove motion objects.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool changed = false;
        try
        {
            for (int i = 0; i < objectNames.Length; i++)
            {
                RectTransform motionObject = FindChildRect(root.transform, objectNames[i]);
                if (motionObject == null)
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(motionObject.gameObject);
                changed = true;
            }

            Type animatorType = Type.GetType(animatorClassName + ", Assembly-CSharp");
            if (animatorType != null)
            {
                Component[] animators = root.GetComponents(animatorType);
                for (int i = 0; i < animators.Length; i++)
                {
                    UnityEngine.Object.DestroyImmediate(animators[i]);
                    changed = true;
                }
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"SetupEditableTeachingScreens: Removed motion objects from {path}.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void NormalizeConnectivityOptionsGuideText()
    {
        string path = GetRootPrefabPath("iot_connectivity_options");
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        bool changed = false;
        try
        {
            RectTransform connectivity = FindChildRect(root.transform, "ConnectivityAnimation");
            if (connectivity == null)
            {
                return;
            }

            TMP_Text guideText = FindChildComponent<TMP_Text>(connectivity, "SelectionGuideText")
                ?? FindChildComponent<TMP_Text>(connectivity, "ActiveChoiceText");
            if (guideText == null)
            {
                guideText = CreateText(connectivity, "SelectionGuideText", string.Empty, new Vector2(0.035f, 0.10f), new Vector2(0.255f, 0.32f), 30, TextAlignmentOptions.Center);
            }

            guideText.name = "SelectionGuideText";
            guideText.text = "Match the link to range, data rate, power budget, and cost.";
            guideText.fontSize = 30f;
            guideText.fontSizeMin = 30f;
            guideText.color = new Color(0.86f, 0.96f, 1f, 1f);
            changed = true;

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void CreateIotConnectivitySelection(bool overwriteExisting)
    {
        const string stepId = "iot_connectivity_selection";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Choosing connectivity", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 48, TextAlignmentOptions.Left).fontSizeMin = 30f;
        CreateText(root.transform, "Subtitle", "Select the smallest link that satisfies range, data rate, power budget, and cost.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform criteria = CreatePanel(root.transform, "SelectionCriteria", new Vector2(0.035f, 0.735f), new Vector2(0.965f, 0.805f), new Color(0.085f, 0.105f, 0.13f, 1f));
        CreateText(criteria, "Range", "RANGE: required link distance", new Vector2(0.02f, 0.08f), new Vector2(0.255f, 0.92f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateText(criteria, "Rate", "DATA RATE: required message volume", new Vector2(0.265f, 0.08f), new Vector2(0.50f, 0.92f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateText(criteria, "Power", "POWER: battery or plugged operation", new Vector2(0.51f, 0.08f), new Vector2(0.745f, 0.92f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateText(criteria, "Cost", "COST: module, service, and operation", new Vector2(0.755f, 0.08f), new Vector2(0.98f, 0.92f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        CreateConnectivityDecisionTable(root.transform, new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.725f));
        CreateText(root.transform, "SelectionRule", "The best connection fits all constraints with the least waste.", new Vector2(0.07f, 0.01f), new Vector2(0.93f, 0.045f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotEdgeIntro(bool overwriteExisting)
    {
        const string stepId = "iot_edge_intro";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Edge computing", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Computing near the device for fast local decisions.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;
        Color edgeColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color warmColor = new Color(0.78f, 0.45f, 0.13f, 1f);

        CreateImagePanel(root.transform, "EdgeImage", GetTeachingImageResourcePath("iot_edge_intro_image"), new Vector2(0.04f, 0.36f), new Vector2(0.58f, 0.80f));
        RectTransform edgeImageLabel = CreatePanel(root.transform, "EdgeImageLabel", new Vector2(0.065f, 0.695f), new Vector2(0.405f, 0.775f), new Color(0.06f, 0.09f, 0.11f, 0.88f));
        CreateText(edgeImageLabel, "Text", "Edge controller near machine", Vector2.zero, Vector2.one, 30, TextAlignmentOptions.Center).fontSizeMin = 30f;
        RectTransform edgeWorkflow = CreatePanel(root.transform, "EdgeWorkflow", new Vector2(0.04f, 0.09f), new Vector2(0.58f, 0.34f), new Color(0.09f, 0.115f, 0.145f, 0.98f));
        CreateText(edgeWorkflow, "Title", "Edge mode: local loop", new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.96f), 31, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(edgeWorkflow, "Reading", "sensor value", new Vector2(0.03f, 0.21f), new Vector2(0.27f, 0.70f), edgeColor, 30, 30, 30f);
        CreateMiniMethodCard(edgeWorkflow, "Decision", "edge rule/model", new Vector2(0.38f, 0.21f), new Vector2(0.62f, 0.70f), warmColor, 30, 30, 30f);
        CreateMiniMethodCard(edgeWorkflow, "Action", "local command", new Vector2(0.73f, 0.21f), new Vector2(0.97f, 0.70f), edgeColor, 30, 30, 30f);
        CreateLine(edgeWorkflow, "EdgeFlowLine_1", new Vector2(0.27f, 0.45f), new Vector2(0.38f, 0.45f), HighContrastCyan(), 6f);
        CreateLine(edgeWorkflow, "EdgeFlowLine_2", new Vector2(0.62f, 0.45f), new Vector2(0.73f, 0.45f), HighContrastCyan(), 6f);
        CreateText(edgeWorkflow, "Caption", "Raw timing stays local; summaries travel out.", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.18f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        RectTransform notes = CreatePanel(root.transform, "EdgeNotes", new Vector2(0.61f, 0.09f), new Vector2(0.96f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Near the machine", new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "Local\ncompute", "Runs on the device,\ncontroller, or gateway.", new Vector2(0.07f, 0.59f), new Vector2(0.93f, 0.82f), edgeColor, 34, 30, 30f);
        CreateMiniMethodCard(notes, "Fast local\nvalue", "Low latency,\nquick reaction,\noffline behavior.", new Vector2(0.07f, 0.33f), new Vector2(0.93f, 0.56f), warmColor, 34, 30, 30f);
        CreateMiniMethodCard(notes, "Best jobs", "Real-time control,\ncritical reactions,\nlocal filtering.", new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.30f), edgeColor, 34, 30, 30f);

        SavePrefab(root, path);
    }

    private static void CreateIotCloudIntro(bool overwriteExisting)
    {
        const string stepId = "iot_cloud_intro";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Cloud computing", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Remote servers for storage, analytics, dashboards, and shared visibility.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform notes = CreatePanel(root.transform, "CloudNotes", new Vector2(0.04f, 0.09f), new Vector2(0.39f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Remote services", new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        Color cloudColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color purpleColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        CreateMiniMethodCard(notes, "Shared\ncompute", "Runs in remote\nservers and services.", new Vector2(0.07f, 0.59f), new Vector2(0.93f, 0.82f), cloudColor, 34, 30, 30f);
        CreateMiniMethodCard(notes, "Scale\nvalue", "Large storage,\nheavy analytics,\nmany-device view.", new Vector2(0.07f, 0.33f), new Vector2(0.93f, 0.56f), purpleColor, 34, 30, 30f);
        CreateMiniMethodCard(notes, "Best jobs", "History,\ncompany dashboards,\nfleet reporting.", new Vector2(0.07f, 0.07f), new Vector2(0.93f, 0.30f), cloudColor, 34, 30, 30f);

        CreateImagePanel(root.transform, "CloudImage", GetTeachingImageResourcePath("iot_cloud_intro_image"), new Vector2(0.42f, 0.36f), new Vector2(0.96f, 0.80f));
        RectTransform cloudImageLabel = CreatePanel(root.transform, "CloudImageLabel", new Vector2(0.61f, 0.695f), new Vector2(0.935f, 0.775f), new Color(0.06f, 0.09f, 0.11f, 0.88f));
        CreateText(cloudImageLabel, "Text", "Cloud servers + dashboards", Vector2.zero, Vector2.one, 30, TextAlignmentOptions.Center).fontSizeMin = 30f;
        RectTransform cloudWorkflow = CreatePanel(root.transform, "CloudWorkflow", new Vector2(0.42f, 0.09f), new Vector2(0.96f, 0.34f), new Color(0.09f, 0.115f, 0.145f, 0.98f));
        CreateText(cloudWorkflow, "Title", "Cloud mode: shared data platform", new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.96f), 31, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(cloudWorkflow, "Devices", "send data", new Vector2(0.03f, 0.21f), new Vector2(0.27f, 0.70f), cloudColor, 30, 30, 30f);
        CreateMiniMethodCard(cloudWorkflow, "Cloud", "store + process", new Vector2(0.38f, 0.21f), new Vector2(0.62f, 0.70f), purpleColor, 30, 30, 30f);
        CreateMiniMethodCard(cloudWorkflow, "Insight", "reports + alerts", new Vector2(0.73f, 0.21f), new Vector2(0.97f, 0.70f), cloudColor, 30, 30, 30f);
        CreateLine(cloudWorkflow, "CloudFlowLine_1", new Vector2(0.27f, 0.45f), new Vector2(0.38f, 0.45f), HighContrastCyan(), 6f);
        CreateLine(cloudWorkflow, "CloudFlowLine_2", new Vector2(0.62f, 0.45f), new Vector2(0.73f, 0.45f), HighContrastCyan(), 6f);
        CreateText(cloudWorkflow, "Caption", "Commands or settings can return after analysis.", new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.18f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotEdgeCloud(bool overwriteExisting)
    {
        const string stepId = "iot_edge_cloud";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Edge vs Cloud", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Place computing where the job needs speed, offline behavior, storage, analytics, or dashboards.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform comparison = CreatePanel(root.transform, "EdgeCloudComparisonTable", new Vector2(0.035f, 0.07f), new Vector2(0.965f, 0.805f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(comparison, "PanelTitle", "Choose the layer by timing and scale", new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.98f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateEdgeCloudComparisonTable(comparison, new Vector2(0.03f, 0.22f), new Vector2(0.97f, 0.85f));

        RectTransform rule = CreatePanel(comparison, "PlacementRule", new Vector2(0.06f, 0.055f), new Vector2(0.94f, 0.17f), new Color(0.78f, 0.45f, 0.13f, 0.94f));
        CreateText(rule, "Text", "Keep real-time or critical reactions near the device. Send history, heavy analytics, and dashboards to the cloud.", Vector2.zero, Vector2.one, 31, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotProtocolsMqtt(bool overwriteExisting)
    {
        const string stepId = "iot_protocols_mqtt";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color mqttColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color subscriberColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color qosColor = new Color(0.78f, 0.45f, 0.13f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "MQTT: publish / subscribe", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "A lightweight IoT protocol: devices publish messages to topics, and subscribers receive matching topics.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "MqttFlowImage", GetTeachingImageResourcePath("iot_protocols_mqtt_image"), new Vector2(0.035f, 0.30f), new Vector2(0.675f, 0.80f));
        CreateProtocolLabel(imagePanel, "PublisherLabel", "publishers", new Vector2(0.08f, 0.76f), new Vector2(0.28f, 0.88f), mqttColor);
        CreateProtocolLabel(imagePanel, "BrokerLabel", "broker", new Vector2(0.42f, 0.72f), new Vector2(0.58f, 0.84f), qosColor);
        CreateProtocolLabel(imagePanel, "SubscriberLabel", "subscribers", new Vector2(0.70f, 0.76f), new Vector2(0.94f, 0.88f), subscriberColor);

        RectTransform notes = CreatePanel(root.transform, "MqttNotes", new Vector2(0.70f, 0.30f), new Vector2(0.965f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "When MQTT fits", new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.97f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "Lightweight", "Small headers\nfor IoT links", new Vector2(0.06f, 0.61f), new Vector2(0.94f, 0.82f), mqttColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Broker", "Devices do not\ncall every app", new Vector2(0.06f, 0.37f), new Vector2(0.94f, 0.58f), qosColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "QoS levels", "Choose delivery\nguarantee", new Vector2(0.06f, 0.13f), new Vector2(0.94f, 0.34f), subscriberColor, 32, 30, 30f);

        RectTransform pattern = CreatePanel(root.transform, "MqttPattern", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.265f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(pattern, "PanelTitle", "Protocol flow", new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.95f), 34, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(pattern, "Publish", "device sends\ntopic message", new Vector2(0.035f, 0.12f), new Vector2(0.285f, 0.67f), mqttColor, 32, 30, 30f);
        CreateMiniMethodCard(pattern, "Route", "broker matches\ntopic", new Vector2(0.375f, 0.12f), new Vector2(0.625f, 0.67f), qosColor, 32, 30, 30f);
        CreateMiniMethodCard(pattern, "Deliver", "subscribers\nreceive copy", new Vector2(0.715f, 0.12f), new Vector2(0.965f, 0.67f), subscriberColor, 32, 30, 30f);
        CreateLine(pattern, "MqttPatternLine_1", new Vector2(0.285f, 0.395f), new Vector2(0.375f, 0.395f), HighContrastCyan(), 7f);
        CreateLine(pattern, "MqttPatternLine_2", new Vector2(0.625f, 0.395f), new Vector2(0.715f, 0.395f), HighContrastCyan(), 7f);

        AttachProtocolAnimator(
            imagePanel,
            4.8f,
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0f, new Vector2(0.16f, 0.55f), new Vector2(0.48f, 0.52f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.33f, new Vector2(0.52f, 0.52f), new Vector2(0.82f, 0.64f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.58f, new Vector2(0.52f, 0.50f), new Vector2(0.82f, 0.34f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.76f, new Vector2(0.42f, 0.31f), new Vector2(0.50f, 0.25f), new Vector2(0.58f, 0.31f)));

        SavePrefab(root, path);
    }

    private static void CreateIotProtocolsRestCoap(bool overwriteExisting)
    {
        const string stepId = "iot_protocols_rest_coap";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color restColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color coapColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color responseColor = new Color(0.17f, 0.55f, 0.31f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "HTTP/REST and CoAP", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "These protocols commonly use request -> response instead of MQTT's publish -> subscribe pattern.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "RequestResponseImage", GetTeachingImageResourcePath("iot_protocols_rest_coap_image"), new Vector2(0.035f, 0.24f), new Vector2(0.67f, 0.80f));
        CreateProtocolLabel(imagePanel, "RestLaneLabel", "HTTP/REST", new Vector2(0.06f, 0.83f), new Vector2(0.31f, 0.94f), restColor);
        CreateProtocolLabel(imagePanel, "CoapLaneLabel", "CoAP", new Vector2(0.06f, 0.36f), new Vector2(0.25f, 0.47f), coapColor);
        CreateProtocolLabel(imagePanel, "RequestLabel", "request", new Vector2(0.38f, 0.66f), new Vector2(0.56f, 0.76f), restColor);
        CreateProtocolLabel(imagePanel, "ResponseLabel", "response", new Vector2(0.39f, 0.53f), new Vector2(0.58f, 0.63f), responseColor);

        RectTransform notes = CreatePanel(root.transform, "ProtocolNotes", new Vector2(0.70f, 0.24f), new Vector2(0.965f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Request / response", new Vector2(0.06f, 0.875f), new Vector2(0.94f, 0.97f), 35, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "HTTP /\nREST", "Common web API\nfor IoT services", new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.84f), restColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "CoAP", "Compact style\nfor constrained nodes", new Vector2(0.06f, 0.37f), new Vector2(0.94f, 0.59f), coapColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Use case", "Ask for resource,\nget a result", new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.34f), responseColor, 32, 30, 30f);

        RectTransform comparison = CreatePanel(root.transform, "ProtocolComparison", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.205f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateMiniMethodCard(comparison, "MQTT", "publish / subscribe\nmany receivers", new Vector2(0.025f, 0.16f), new Vector2(0.31f, 0.86f), new Color(0.38f, 0.32f, 0.67f, 1f), 32, 30, 30f);
        CreateMiniMethodCard(comparison, "HTTP/REST", "request / response\nweb services", new Vector2(0.357f, 0.16f), new Vector2(0.642f, 0.86f), restColor, 32, 30, 30f);
        CreateMiniMethodCard(comparison, "CoAP", "request / response\nsmall devices", new Vector2(0.69f, 0.16f), new Vector2(0.975f, 0.86f), coapColor, 32, 30, 30f);

        AttachProtocolAnimator(
            imagePanel,
            4.6f,
            new ProtocolTrackSpec(new Color(0.18f, 0.48f, 1f, 1f), 0f, new Vector2(0.26f, 0.72f), new Vector2(0.74f, 0.72f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.45f, new Vector2(0.74f, 0.61f), new Vector2(0.26f, 0.61f)),
            new ProtocolTrackSpec(new Color(0.18f, 0.48f, 1f, 1f), 0.18f, new Vector2(0.29f, 0.28f), new Vector2(0.73f, 0.28f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.63f, new Vector2(0.73f, 0.18f), new Vector2(0.29f, 0.18f)));

        SavePrefab(root, path);
    }

    private static void CreateIotProtocolsMqttRestComparison(bool overwriteExisting)
    {
        const string stepId = "iot_protocols_mqtt_rest_comparison";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "MQTT vs HTTP/REST", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Choose the message pattern by how devices and services need to exchange data.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        CreateIotMqttRestComparisonTable(root.transform, new Vector2(0.035f, 0.155f), new Vector2(0.965f, 0.805f));

        RectTransform rule = CreatePanel(root.transform, "ProtocolSelectionRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.13f), new Color(0.78f, 0.45f, 0.13f, 0.96f));
        CreateText(rule, "Rule", "MQTT: ongoing telemetry or many subscribers. HTTP/REST: direct queries, configuration, and web/cloud APIs.", new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 30, TextAlignmentOptions.Center).fontSizeMin = 28f;

        SavePrefab(root, path);
    }

    private static void CreateIotProtocolsDataSecurity(bool overwriteExisting)
    {
        const string stepId = "iot_protocols_data_security";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color dataColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color securityColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color updateColor = new Color(0.78f, 0.45f, 0.13f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Data format and security", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "IoT messages need a readable payload and a trusted, encrypted path.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "DataSecurityImage", GetTeachingImageResourcePath("iot_protocols_data_security_image"), new Vector2(0.035f, 0.27f), new Vector2(0.66f, 0.80f));
        CreateProtocolLabel(imagePanel, "PayloadLabel", "JSON payload", new Vector2(0.34f, 0.66f), new Vector2(0.56f, 0.78f), dataColor);
        CreateProtocolLabel(imagePanel, "TlsLabel", "TLS tunnel", new Vector2(0.58f, 0.49f), new Vector2(0.80f, 0.61f), securityColor);
        CreateProtocolLabel(imagePanel, "IdentityLabel", "device identity", new Vector2(0.08f, 0.15f), new Vector2(0.34f, 0.27f), securityColor);
        CreateProtocolLabel(imagePanel, "UpdateLabel", "firmware updates", new Vector2(0.58f, 0.14f), new Vector2(0.88f, 0.26f), updateColor);

        RectTransform notes = CreatePanel(root.transform, "DataSecurityNotes", new Vector2(0.69f, 0.27f), new Vector2(0.965f, 0.80f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Message trust", new Vector2(0.06f, 0.875f), new Vector2(0.94f, 0.97f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "JSON", "Structured fields\nin the payload", new Vector2(0.06f, 0.65f), new Vector2(0.94f, 0.84f), dataColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "TLS", "Encrypts data\nin transit", new Vector2(0.06f, 0.43f), new Vector2(0.94f, 0.62f), securityColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Auth", "Proves the device\nis allowed", new Vector2(0.06f, 0.21f), new Vector2(0.94f, 0.40f), securityColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Updates", "Patch firmware\nwhen risks change", new Vector2(0.06f, 0.01f), new Vector2(0.94f, 0.18f), updateColor, 32, 30, 30f);

        RectTransform rule = CreatePanel(root.transform, "SecurityRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.235f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateMiniMethodCard(rule, "Readable", "JSON keeps data\nself-describing", new Vector2(0.025f, 0.16f), new Vector2(0.31f, 0.86f), dataColor, 32, 30, 30f);
        CreateMiniMethodCard(rule, "Private", "TLS protects\nmessage contents", new Vector2(0.357f, 0.16f), new Vector2(0.642f, 0.86f), securityColor, 32, 30, 30f);
        CreateMiniMethodCard(rule, "Trusted", "Unique credentials\nand updates matter", new Vector2(0.69f, 0.16f), new Vector2(0.975f, 0.86f), updateColor, 32, 30, 30f);

        AttachProtocolAnimator(
            imagePanel,
            4.8f,
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0f, new Vector2(0.16f, 0.53f), new Vector2(0.38f, 0.53f), new Vector2(0.57f, 0.53f), new Vector2(0.83f, 0.53f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.42f, new Vector2(0.18f, 0.20f), new Vector2(0.40f, 0.20f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.68f, new Vector2(0.70f, 0.21f), new Vector2(0.58f, 0.43f), new Vector2(0.40f, 0.50f)));

        SavePrefab(root, path);
    }

    private static void CreateIotCloudPipeline(bool overwriteExisting)
    {
        const string stepId = "iot_cloud_pipeline";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color dataColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color storeColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color processColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color commandColor = new Color(0.78f, 0.45f, 0.13f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Cloud services & dashboards", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "The cloud ingests, stores, processes, displays, alerts, and can send commands back.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "CloudPipelineImage", GetTeachingImageResourcePath("iot_cloud_pipeline_image"), new Vector2(0.035f, 0.30f), new Vector2(0.70f, 0.805f));
        CreateProtocolLabel(imagePanel, "DevicesLabel", "devices", new Vector2(0.055f, 0.72f), new Vector2(0.205f, 0.84f), dataColor);
        CreateProtocolLabel(imagePanel, "IngestLabel", "ingest", new Vector2(0.305f, 0.48f), new Vector2(0.43f, 0.60f), dataColor);
        CreateProtocolLabel(imagePanel, "StoreLabel", "store", new Vector2(0.44f, 0.48f), new Vector2(0.56f, 0.60f), storeColor);
        CreateProtocolLabel(imagePanel, "ProcessLabel", "process", new Vector2(0.57f, 0.48f), new Vector2(0.70f, 0.60f), processColor);
        CreateProtocolLabel(imagePanel, "DashboardAlertLabel", "dashboards + alerts", new Vector2(0.71f, 0.66f), new Vector2(0.965f, 0.78f), storeColor);
        CreateProtocolLabel(imagePanel, "CommandBackLabel", "command back", new Vector2(0.31f, 0.075f), new Vector2(0.56f, 0.19f), commandColor);

        RectTransform notes = CreatePanel(root.transform, "CloudPipelineNotes", new Vector2(0.725f, 0.30f), new Vector2(0.965f, 0.805f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Cloud-side jobs", new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.98f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "Ingest", "IoT hub receives\nlive device data", new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.85f), dataColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Store", "Database or\nhistory lake", new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.64f), storeColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Process", "Rules, analytics,\nand ML", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.43f), processColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Act", "Dashboards,\nalerts, commands", new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.22f), commandColor, 32, 30, 30f);

        RectTransform flow = CreatePanel(root.transform, "CloudPipelineFlow", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.265f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(flow, "PanelTitle", "Cloud path", new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.95f), 34, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(flow, "Devices", "send data", new Vector2(0.025f, 0.12f), new Vector2(0.18f, 0.67f), dataColor, 30, 30, 30f);
        CreateMiniMethodCard(flow, "IoT hub", "ingest", new Vector2(0.22f, 0.12f), new Vector2(0.375f, 0.67f), dataColor, 30, 30, 30f);
        CreateMiniMethodCard(flow, "Storage", "database /\ndata lake", new Vector2(0.415f, 0.12f), new Vector2(0.57f, 0.67f), storeColor, 30, 30, 30f);
        CreateMiniMethodCard(flow, "Processing", "rules /\nanalytics / ML", new Vector2(0.61f, 0.12f), new Vector2(0.765f, 0.67f), processColor, 30, 30, 30f);
        CreateMiniMethodCard(flow, "Dashboard\n+ alerts", "show and\nnotify", new Vector2(0.805f, 0.12f), new Vector2(0.975f, 0.67f), storeColor, 30, 30, 30f);
        CreateLine(flow, "FlowLine_1", new Vector2(0.18f, 0.395f), new Vector2(0.22f, 0.395f), HighContrastCyan(), 7f);
        CreateLine(flow, "FlowLine_2", new Vector2(0.375f, 0.395f), new Vector2(0.415f, 0.395f), HighContrastCyan(), 7f);
        CreateLine(flow, "FlowLine_3", new Vector2(0.57f, 0.395f), new Vector2(0.61f, 0.395f), HighContrastCyan(), 7f);
        CreateLine(flow, "FlowLine_4", new Vector2(0.765f, 0.395f), new Vector2(0.805f, 0.395f), HighContrastCyan(), 7f);

        AttachProtocolAnimator(
            imagePanel,
            5.4f,
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0f, new Vector2(0.12f, 0.60f), new Vector2(0.33f, 0.52f), new Vector2(0.49f, 0.52f), new Vector2(0.61f, 0.52f), new Vector2(0.86f, 0.62f)),
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0.26f, new Vector2(0.10f, 0.36f), new Vector2(0.33f, 0.50f), new Vector2(0.49f, 0.50f), new Vector2(0.61f, 0.50f), new Vector2(0.88f, 0.36f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.62f, new Vector2(0.74f, 0.18f), new Vector2(0.48f, 0.12f), new Vector2(0.21f, 0.13f)));

        SavePrefab(root, path);
    }

    private static void CreateIotCloudIngestStore(bool overwriteExisting)
    {
        const string stepId = "iot_cloud_ingest_store";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color ingestColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color databaseColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color lakeColor = new Color(0.78f, 0.45f, 0.13f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Ingest and store", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Cloud ingest receives device messages, then storage keeps current records and long history.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "IngestStoreImage", GetTeachingImageResourcePath("iot_cloud_ingest_store_image"), new Vector2(0.035f, 0.31f), new Vector2(0.695f, 0.805f));
        CreateProtocolLabel(imagePanel, "DeviceDataLabel", "device data", new Vector2(0.06f, 0.72f), new Vector2(0.25f, 0.84f), ingestColor);
        CreateProtocolLabel(imagePanel, "IngestHubLabel", "IoT hub / ingest", new Vector2(0.35f, 0.46f), new Vector2(0.58f, 0.58f), ingestColor);
        CreateProtocolLabel(imagePanel, "DatabaseLabel", "database", new Vector2(0.67f, 0.64f), new Vector2(0.87f, 0.76f), databaseColor);
        CreateProtocolLabel(imagePanel, "DataLakeLabel", "data lake", new Vector2(0.68f, 0.27f), new Vector2(0.88f, 0.39f), lakeColor);

        RectTransform notes = CreatePanel(root.transform, "IngestStoreNotes", new Vector2(0.72f, 0.31f), new Vector2(0.965f, 0.805f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "Why cloud storage", new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.98f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "IoT hub", "Accepts many\ndevice messages", new Vector2(0.06f, 0.64f), new Vector2(0.94f, 0.84f), ingestColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Database", "Current status\nand queries", new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.60f), databaseColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Data lake", "Raw history\nfor later use", new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.36f), lakeColor, 32, 30, 30f);

        RectTransform comparison = CreatePanel(root.transform, "StorageComparison", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.275f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(comparison, "PanelTitle", "Storage roles", new Vector2(0.04f, 0.73f), new Vector2(0.96f, 0.95f), 34, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(comparison, "Ingest", "receives live\ntelemetry", new Vector2(0.025f, 0.12f), new Vector2(0.30f, 0.68f), ingestColor, 32, 30, 30f);
        CreateMiniMethodCard(comparison, "Database", "structured records\nand fast lookup", new Vector2(0.36f, 0.12f), new Vector2(0.635f, 0.68f), databaseColor, 32, 30, 30f);
        CreateMiniMethodCard(comparison, "Data lake", "large raw history\nand future analysis", new Vector2(0.695f, 0.12f), new Vector2(0.975f, 0.68f), lakeColor, 32, 30, 30f);

        AttachProtocolAnimator(
            imagePanel,
            5.0f,
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0f, new Vector2(0.10f, 0.63f), new Vector2(0.42f, 0.52f)),
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0.24f, new Vector2(0.10f, 0.35f), new Vector2(0.42f, 0.50f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.46f, new Vector2(0.53f, 0.53f), new Vector2(0.76f, 0.66f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.70f, new Vector2(0.53f, 0.48f), new Vector2(0.76f, 0.32f)));

        SavePrefab(root, path);
    }

    private static void CreateIotCloudProcessAction(bool overwriteExisting)
    {
        const string stepId = "iot_cloud_process_action";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color rulesColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color analyticsColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color mlColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color actionColor = new Color(0.17f, 0.55f, 0.31f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Process, dashboard, and action", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Rules, analytics, and ML turn stored data into dashboards, alerts, and commands.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform imagePanel = CreateImagePanel(root.transform, "ProcessActionImage", GetTeachingImageResourcePath("iot_cloud_process_action_image"), new Vector2(0.035f, 0.30f), new Vector2(0.70f, 0.805f));
        CreateProtocolLabel(imagePanel, "StoredDataLabel", "stored data", new Vector2(0.22f, 0.50f), new Vector2(0.42f, 0.62f), analyticsColor);
        CreateProtocolLabel(imagePanel, "RulesLabel", "rules", new Vector2(0.43f, 0.53f), new Vector2(0.56f, 0.65f), rulesColor);
        CreateProtocolLabel(imagePanel, "AnalyticsLabel", "analytics", new Vector2(0.55f, 0.53f), new Vector2(0.72f, 0.65f), analyticsColor);
        CreateProtocolLabel(imagePanel, "MlLabel", "ML", new Vector2(0.72f, 0.53f), new Vector2(0.84f, 0.65f), mlColor);
        CreateProtocolLabel(imagePanel, "DashAlertLabel", "dashboards + alerts", new Vector2(0.77f, 0.72f), new Vector2(0.98f, 0.84f), actionColor);
        CreateProtocolLabel(imagePanel, "CommandLabel", "command back", new Vector2(0.42f, 0.08f), new Vector2(0.68f, 0.20f), rulesColor);

        RectTransform notes = CreatePanel(root.transform, "ProcessActionNotes", new Vector2(0.725f, 0.30f), new Vector2(0.965f, 0.805f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(notes, "PanelTitle", "From data to action", new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.98f), 35, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(notes, "Rules", "Thresholds and\nif-this actions", new Vector2(0.06f, 0.66f), new Vector2(0.94f, 0.85f), rulesColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Analytics", "Trends and\nfleet patterns", new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.64f), analyticsColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "ML", "Anomaly or\nprediction models", new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.43f), mlColor, 32, 30, 30f);
        CreateMiniMethodCard(notes, "Outputs", "Dashboard,\nalert, command", new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.22f), actionColor, 32, 30, 30f);

        RectTransform actionFlow = CreatePanel(root.transform, "ActionFlow", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.265f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(actionFlow, "PanelTitle", "Decision path", new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.95f), 34, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateMiniMethodCard(actionFlow, "Stored data", "history and\nlive status", new Vector2(0.025f, 0.12f), new Vector2(0.22f, 0.68f), analyticsColor, 32, 30, 30f);
        CreateMiniMethodCard(actionFlow, "Rules /\nanalytics / ML", "detect condition\nor insight", new Vector2(0.285f, 0.12f), new Vector2(0.50f, 0.68f), mlColor, 32, 30, 30f);
        CreateMiniMethodCard(actionFlow, "Dashboard\n+ alerts", "people and\nservices see it", new Vector2(0.565f, 0.12f), new Vector2(0.755f, 0.68f), actionColor, 32, 30, 30f);
        CreateMiniMethodCard(actionFlow, "Command\nback", "settings or\ncontrol returns", new Vector2(0.82f, 0.12f), new Vector2(0.975f, 0.68f), rulesColor, 32, 30, 30f);
        CreateLine(actionFlow, "DecisionLine_1", new Vector2(0.22f, 0.40f), new Vector2(0.285f, 0.40f), HighContrastCyan(), 7f);
        CreateLine(actionFlow, "DecisionLine_2", new Vector2(0.50f, 0.40f), new Vector2(0.565f, 0.40f), HighContrastCyan(), 7f);
        CreateLine(actionFlow, "DecisionLine_3", new Vector2(0.755f, 0.40f), new Vector2(0.82f, 0.40f), new Color(1f, 0.66f, 0.20f, 1f), 7f);

        AttachProtocolAnimator(
            imagePanel,
            5.2f,
            new ProtocolTrackSpec(new Color(0.18f, 0.86f, 1f, 1f), 0f, new Vector2(0.25f, 0.50f), new Vector2(0.44f, 0.50f), new Vector2(0.58f, 0.50f), new Vector2(0.73f, 0.50f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.34f, new Vector2(0.76f, 0.50f), new Vector2(0.92f, 0.66f)),
            new ProtocolTrackSpec(new Color(0.48f, 0.95f, 0.36f, 1f), 0.48f, new Vector2(0.76f, 0.49f), new Vector2(0.92f, 0.38f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.70f, new Vector2(0.48f, 0.29f), new Vector2(0.60f, 0.13f), new Vector2(0.28f, 0.13f)));

        SavePrefab(root, path);
    }

    private static void CreateIotArchitectureFlow(bool overwriteExisting)
    {
        const string stepId = "iot_architecture_flow";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color sensorColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color deviceColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color edgeColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color cloudColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color commandColor = new Color(0.92f, 0.50f, 0.14f, 1f);
        Color dataLine = HighContrastCyan();

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Data flow / architecture", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Follow device data up to the cloud, then the command path back to the actuator.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform pathPanel = CreateImagePanel(root.transform, "ArchitectureFlowImage", GetTeachingImageResourcePath("iot_architecture_flow_image"), new Vector2(0.035f, 0.205f), new Vector2(0.965f, 0.805f));
        CreateProtocolLabel(pathPanel, "DataUpLabel", "data up", new Vector2(0.075f, 0.78f), new Vector2(0.19f, 0.875f), dataLine);
        CreateProtocolLabel(pathPanel, "SensorLabel", "sensor reads", new Vector2(0.045f, 0.585f), new Vector2(0.205f, 0.685f), sensorColor);
        CreateProtocolLabel(pathPanel, "DeviceLabel", "device", new Vector2(0.245f, 0.47f), new Vector2(0.36f, 0.57f), deviceColor);
        CreateProtocolLabel(pathPanel, "EdgeLabel", "edge processing", new Vector2(0.345f, 0.66f), new Vector2(0.525f, 0.76f), edgeColor);
        CreateProtocolLabel(pathPanel, "NetworkLabel", "network + protocol", new Vector2(0.50f, 0.42f), new Vector2(0.70f, 0.52f), deviceColor);
        CreateProtocolLabel(pathPanel, "CloudIngestLabel", "cloud ingestion", new Vector2(0.715f, 0.43f), new Vector2(0.88f, 0.53f), cloudColor);
        CreateProtocolLabel(pathPanel, "StorageAnalyticsLabel", "storage + analytics/dashboard", new Vector2(0.695f, 0.665f), new Vector2(0.975f, 0.765f), cloudColor);
        CreateProtocolLabel(pathPanel, "CommandBackLabel", "command back to actuator", new Vector2(0.30f, 0.19f), new Vector2(0.63f, 0.30f), commandColor);

        RectTransform rule = CreatePanel(root.transform, "ArchitectureRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.175f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(rule, "Rule", "Read the architecture in order: data moves up through sensing, edge, protocol, and cloud services; useful commands return to the physical system.", new Vector2(0.04f, 0.10f), new Vector2(0.96f, 0.90f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        AttachProtocolAnimator(
            pathPanel,
            5.6f,
            new ProtocolTrackSpec(dataLine, 0f, new Vector2(0.06f, 0.56f), new Vector2(0.25f, 0.56f), new Vector2(0.42f, 0.56f), new Vector2(0.56f, 0.56f), new Vector2(0.70f, 0.56f), new Vector2(0.84f, 0.60f), new Vector2(0.93f, 0.62f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.58f, new Vector2(0.85f, 0.32f), new Vector2(0.60f, 0.29f), new Vector2(0.40f, 0.29f), new Vector2(0.20f, 0.31f), new Vector2(0.10f, 0.36f)));

        SavePrefab(root, path);
    }

    private static void CreateIotArchitectureSummary(bool overwriteExisting)
    {
        const string stepId = "iot_architecture_summary";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color rawColor = new Color(0.78f, 0.45f, 0.13f, 1f);
        Color edgeColor = new Color(0.17f, 0.55f, 0.31f, 1f);
        Color summaryColor = new Color(0.04f, 0.49f, 0.62f, 1f);
        Color cloudColor = new Color(0.38f, 0.32f, 0.67f, 1f);
        Color commandColor = new Color(0.92f, 0.50f, 0.14f, 1f);
        Color dataLine = HighContrastCyan();

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Summarised data keeps the system practical", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Edge processing can send smaller features instead of every raw reading, saving bandwidth and cost.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform summary = CreateImagePanel(root.transform, "ArchitectureSummaryImage", GetTeachingImageResourcePath("iot_architecture_summary_image"), new Vector2(0.035f, 0.245f), new Vector2(0.965f, 0.805f));
        CreateProtocolLabel(summary, "RawLabel", "raw readings", new Vector2(0.105f, 0.665f), new Vector2(0.305f, 0.765f), rawColor);
        CreateProtocolLabel(summary, "EdgeLabel", "edge processing", new Vector2(0.36f, 0.64f), new Vector2(0.56f, 0.745f), edgeColor);
        CreateProtocolLabel(summary, "FeatureLabel", "summary features", new Vector2(0.53f, 0.49f), new Vector2(0.75f, 0.59f), summaryColor);
        CreateProtocolLabel(summary, "CloudLabel", "cloud services", new Vector2(0.78f, 0.64f), new Vector2(0.96f, 0.745f), cloudColor);
        CreateProtocolLabel(summary, "ActuatorLabel", "local action / actuator", new Vector2(0.04f, 0.18f), new Vector2(0.27f, 0.285f), edgeColor);
        CreateProtocolLabel(summary, "CommandLabel", "command back", new Vector2(0.50f, 0.14f), new Vector2(0.72f, 0.245f), commandColor);

        RectTransform comparison = CreatePanel(root.transform, "BandwidthCostComparison", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.215f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateMiniMethodCard(comparison, "Raw upload", "high bandwidth\nhigh cost", new Vector2(0.025f, 0.16f), new Vector2(0.31f, 0.86f), rawColor, 32, 30, 30f);
        CreateMiniMethodCard(comparison, "Edge summary", "less traffic\nsame meaning", new Vector2(0.357f, 0.16f), new Vector2(0.642f, 0.86f), edgeColor, 32, 30, 30f);
        CreateMiniMethodCard(comparison, "Cloud action", "history,\ndashboard,\ncommand", new Vector2(0.69f, 0.16f), new Vector2(0.975f, 0.86f), cloudColor, 32, 30, 30f);

        AttachProtocolAnimator(
            summary,
            5.2f,
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0f, new Vector2(0.11f, 0.61f), new Vector2(0.19f, 0.58f), new Vector2(0.27f, 0.61f), new Vector2(0.39f, 0.60f)),
            new ProtocolTrackSpec(dataLine, 0.34f, new Vector2(0.41f, 0.60f), new Vector2(0.56f, 0.55f), new Vector2(0.70f, 0.55f), new Vector2(0.84f, 0.56f)),
            new ProtocolTrackSpec(new Color(1f, 0.66f, 0.20f, 1f), 0.68f, new Vector2(0.78f, 0.22f), new Vector2(0.56f, 0.20f), new Vector2(0.34f, 0.20f), new Vector2(0.14f, 0.24f)));

        SavePrefab(root, path);
    }

    private static void CreateIotRequirementsOverview(bool overwriteExisting)
    {
        const string stepId = "iot_requirements_overview";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Deriving requirements (IoT)", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "A useful IoT need becomes measurable targets that shape design choices.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform overviewImage = CreateImagePanel(root.transform, "RequirementsOverviewImage", GetTeachingImageResourcePath("iot_requirements_overview_image"), new Vector2(0.035f, 0.205f), new Vector2(0.965f, 0.805f));
        CreateIotRequirementsOverviewLabels(overviewImage);

        RectTransform rule = CreatePanel(root.transform, "RequirementRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.185f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(rule, "Rule", "A useful requirement has a number, a limit, and an operating condition.", new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.86f), 34, TextAlignmentOptions.Center).fontSizeMin = 28f;

        SavePrefab(root, path);
    }

    private static void CreateIotRequirementsChecklist(bool overwriteExisting)
    {
        const string stepId = "iot_requirements_checklist";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "IoT requirement checklist", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Set each promise before choosing device, link, power, and cloud.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        CreateIotRequirementChecklistTable(root.transform, new Vector2(0.035f, 0.155f), new Vector2(0.965f, 0.805f));

        RectTransform rule = CreatePanel(root.transform, "ChecklistRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.13f), new Color(0.78f, 0.45f, 0.13f, 0.96f));
        CreateText(rule, "Rule", "If a promise cannot be stated as a measurable target, it is still only a wish.", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotRequirementsSpecification(bool overwriteExisting)
    {
        const string stepId = "iot_requirements_specification";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color needColor = new Color(0.38f, 0.32f, 0.67f, 1f);

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Need -> measurable IoT requirement", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Rewrite vague needs as numeric targets and operating limits.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform spec = CreatePanel(root.transform, "NeedToRequirementExamples", new Vector2(0.035f, 0.16f), new Vector2(0.965f, 0.805f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(spec, "PanelTitle", "Example conversions", new Vector2(0.04f, 0.88f), new Vector2(0.96f, 0.98f), 36, TextAlignmentOptions.Center).fontSizeMin = 30f;
        CreateIotRequirementSpecificationTable(spec, new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.84f));

        RectTransform rule = CreatePanel(root.transform, "WritingRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.13f), needColor);
        CreateText(rule, "Rule", "Pattern: need -> interval, latency, reliability, security, power, and offline limits.", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), 30, TextAlignmentOptions.Center).fontSizeMin = 30f;

        SavePrefab(root, path);
    }

    private static void CreateIotRequirementChecklistTable(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        string[] headers = { "Indicator", "Meaning", "Why it matters" };
        string[,] rows =
        {
            { "Reporting interval", "How often data is reported.", "Sets freshness and network load." },
            { "Data rate", "Data size and message volume.", "Drives bandwidth and cost." },
            { "Latency", "Maximum delay to data or command.", "Controls timely reaction." },
            { "Reliability / uptime", "Availability target and failures.", "Shows how dependable it must be." },
            { "Security", "Encryption and device identity.", "Protects data and trusted access." },
            { "Power / battery", "Energy budget and battery life.", "Limits hardware and maintenance." },
            { "Offline behaviour", "Buffer, retry, and resync rules.", "Prevents data loss during drops." }
        };
        Color[] rowColors =
        {
            new Color(0.04f, 0.49f, 0.62f, 0.92f),
            new Color(0.04f, 0.49f, 0.62f, 0.82f),
            new Color(0.04f, 0.49f, 0.62f, 0.72f),
            new Color(0.17f, 0.55f, 0.31f, 0.88f),
            new Color(0.38f, 0.32f, 0.67f, 0.88f),
            new Color(0.78f, 0.45f, 0.13f, 0.88f),
            new Color(0.78f, 0.45f, 0.13f, 0.78f)
        };
        CreateIotRequirementTable(parent, "RequirementChecklistTable", headers, rows, rowColors, new[] { 1.25f, 1.58f, 1.92f }, anchorMin, anchorMax);
    }

    private static void CreateIotRequirementSpecificationTable(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        string[] headers = { "Need", "Measurable IoT requirement" };
        string[,] rows =
        {
            { "Keep operators updated.", "Report status every 10 s; dashboard data age <= 15 s." },
            { "React quickly to commands.", "Deliver commands to device within 2 s on normal network." },
            { "Be dependable.", "Maintain 99.9% monthly uptime for data reporting." },
            { "Protect device data.", "Use encrypted transport and unique device credentials." },
            { "Run on battery.", "Operate for 6 months at the required reporting interval." },
            { "Survive network drops.", "Buffer at least 1 hour of readings and resync when connected." }
        };
        Color[] rowColors =
        {
            new Color(0.04f, 0.49f, 0.62f, 0.90f),
            new Color(0.04f, 0.49f, 0.62f, 0.80f),
            new Color(0.17f, 0.55f, 0.31f, 0.88f),
            new Color(0.38f, 0.32f, 0.67f, 0.88f),
            new Color(0.78f, 0.45f, 0.13f, 0.88f),
            new Color(0.78f, 0.45f, 0.13f, 0.78f)
        };
        CreateIotRequirementTable(parent, "NeedToRequirementTable", headers, rows, rowColors, new[] { 1.05f, 2.55f }, anchorMin, anchorMax);
    }

    private static void CreateIotRequirementTable(Transform parent, string name, string[] headers, string[,] rows, Color[] rowColors, float[] columnWeights, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform table = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.085f, 0.105f, 0.13f, 0.98f));
        int columnCount = headers.Length;
        int rowCount = rows.GetLength(0);
        const float gap = 0.005f;
        const float headerHeight = 0.105f;

        float totalWeight = 0f;
        for (int i = 0; i < columnWeights.Length; i++)
        {
            totalWeight += Mathf.Max(0.1f, columnWeights[i]);
        }

        float availableWidth = 1f - gap * (columnCount + 1);
        float x = gap;
        for (int column = 0; column < columnCount; column++)
        {
            float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / Mathf.Max(0.1f, totalWeight);
            RectTransform cell = CreatePanel(table, "Header_" + column, new Vector2(x, 1f - headerHeight - gap), new Vector2(x + width, 1f - gap), ProductDesignMiniGameUi.HeaderRegionColor);
            TMP_Text text = CreateText(cell, "Text", headers[column], new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 30, TextAlignmentOptions.Center);
            text.fontSizeMin = 30f;
            x += width + gap;
        }

        float bodyTop = 1f - headerHeight - gap * 2f;
        float rowHeight = (bodyTop - gap * (rowCount + 1)) / Mathf.Max(1, rowCount);
        for (int row = 0; row < rowCount; row++)
        {
            float top = bodyTop - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            Color baseColor = rowColors != null && row < rowColors.Length
                ? rowColors[row]
                : new Color(0.04f, 0.49f, 0.62f, 0.85f);

            x = gap;
            for (int column = 0; column < columnCount; column++)
            {
                float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / Mathf.Max(0.1f, totalWeight);
                Color cellColor = column == 0
                    ? baseColor
                    : new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Max(0.56f, baseColor.a - 0.18f));
                RectTransform cell = CreatePanel(table, "Row_" + row + "_Cell_" + column, new Vector2(x, bottom), new Vector2(x + width, top), cellColor);
                TMP_Text text = CreateText(cell, "Text", rows[row, column], new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), 30, column == 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
                text.fontSizeMin = 30f;
                x += width + gap;
            }
        }
    }

    private static void CreateIotTestingOverview(bool overwriteExisting)
    {
        const string stepId = "iot_testing_overview";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Testing the system (IoT)", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Prove arrival, delay, integrity, offline behavior, scale, and security.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform overviewImage = CreateImagePanel(root.transform, "TestingOverviewImage", GetTeachingImageResourcePath("iot_testing_overview_image"), new Vector2(0.035f, 0.205f), new Vector2(0.965f, 0.805f));
        CreateIotTestingOverviewLabels(overviewImage);

        RectTransform rule = CreatePanel(root.transform, "TestingRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.19f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(rule, "Rule", "Good IoT tests identify the result: connected, delayed, lost, buffered, overloaded, or authenticated.", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), 32, TextAlignmentOptions.Center).fontSizeMin = 27f;

        SavePrefab(root, path);
    }

    private static void CreateIotTestingNetworkQuality(bool overwriteExisting)
    {
        const string stepId = "iot_testing_network_quality";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Network and data-quality tests", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Check that messages arrive, arrive quickly enough, and arrive unchanged.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform networkQualityImage = CreateImagePanel(root.transform, "NetworkQualityImage", GetTeachingImageResourcePath("iot_testing_network_quality_image"), new Vector2(0.035f, 0.195f), new Vector2(0.965f, 0.805f));
        CreateIotTestingNetworkQualityLabels(networkQualityImage);

        RectTransform rule = CreatePanel(root.transform, "NetworkQualityRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.165f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(rule, "Rule", "Connectivity is receipt; latency is timestamp difference; integrity is same sequence and same payload.", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), 31, TextAlignmentOptions.Center).fontSizeMin = 26f;

        SavePrefab(root, path);
    }

    private static void CreateIotTestingResilienceSecurity(bool overwriteExisting)
    {
        const string stepId = "iot_testing_resilience_security";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Resilience, scale, and security tests", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Pull the network, add many devices, and confirm links are encrypted and authenticated.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 30f;

        RectTransform resilienceSecurityImage = CreateImagePanel(root.transform, "ResilienceSecurityImage", GetTeachingImageResourcePath("iot_testing_resilience_security_image"), new Vector2(0.035f, 0.195f), new Vector2(0.965f, 0.805f));
        CreateIotTestingResilienceSecurityLabels(resilienceSecurityImage);

        RectTransform rule = CreatePanel(root.transform, "ResilienceSecurityRule", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.165f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateText(rule, "Rule", "Resilience tests prove behavior during failure; security tests prove trusted encrypted access.", new Vector2(0.04f, 0.12f), new Vector2(0.96f, 0.88f), 31, TextAlignmentOptions.Center).fontSizeMin = 26f;

        SavePrefab(root, path);
    }

    private static void CreateIotFinalSystemIntro(bool overwriteExisting)
    {
        const string stepId = "iot_system_final_intro";
        string path = GetRootPrefabPath(stepId);
        if (!overwriteExisting && AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
        {
            Debug.Log($"SetupEditableTeachingScreens: {path} already exists; keeping user-editable prefab.");
            return;
        }

        Color physicalColor = new Color(0.19f, 0.72f, 0.48f, 1f);
        Color edgeColor = new Color(0.95f, 0.59f, 0.18f, 1f);
        Color networkColor = new Color(0.12f, 0.73f, 0.86f, 1f);
        Color cloudColor = new Color(0.54f, 0.42f, 0.90f, 1f);
        Color dashboardColor = new Color(0.21f, 0.61f, 0.91f, 1f);
        Color commandColor = new Color(0.92f, 0.50f, 0.14f, 1f);
        Color dataLine = HighContrastCyan();

        GameObject root = CreatePageRoot(stepId);
        CreatePanel(root.transform, "Background", Vector2.zero, Vector2.one, new Color(0.065f, 0.085f, 0.11f, 1f));
        CreateText(root.transform, "Title", "Final IoT system assembly", new Vector2(0.04f, 0.895f), new Vector2(0.96f, 0.975f), 50, TextAlignmentOptions.Left).fontSizeMin = 32f;
        CreateText(root.transform, "Subtitle", "Build the complete loop from editable Unity modules: sensor data travels up, then a useful command returns to the actuator.", new Vector2(0.04f, 0.825f), new Vector2(0.96f, 0.895f), 31, TextAlignmentOptions.Left).fontSizeMin = 29f;

        RectTransform chain = CreatePanel(root.transform, "UnitySystemDiagram", new Vector2(0.035f, 0.15f), new Vector2(0.965f, 0.805f), new Color(0.045f, 0.07f, 0.095f, 1f));
        CreateBand(chain, "HeaderGlow", new Vector2(0.02f, 0.895f), new Vector2(0.98f, 0.985f), new Color(0.08f, 0.16f, 0.21f, 0.72f));
        TMP_Text dataTitle = CreateText(chain, "DataPathTitle", "SENSOR DATA  >  EDGE  >  NETWORK  >  CLOUD  >  INSIGHT", new Vector2(0.12f, 0.905f), new Vector2(0.88f, 0.98f), 26, TextAlignmentOptions.Center);
        dataTitle.fontSizeMin = 22f;
        dataTitle.color = dataLine;

        float[] centers = { 0.105f, 0.305f, 0.50f, 0.695f, 0.895f };
        float[] leftEdges = { 0.02f, 0.225f, 0.42f, 0.615f, 0.81f };
        float[] rightEdges = { 0.19f, 0.385f, 0.58f, 0.775f, 0.98f };
        for (int i = 0; i < centers.Length - 1; i++)
        {
            CreateCpsFlowLine(
                chain,
                "DataFlow_" + (i + 1),
                new Vector2(rightEdges[i], 0.565f),
                new Vector2(leftEdges[i + 1], 0.565f),
                dataLine,
                8f);
        }

        for (int i = centers.Length - 1; i > 0; i--)
        {
            CreateCpsFlowLine(
                chain,
                "CommandReturn_" + (centers.Length - i),
                new Vector2(centers[i], 0.165f),
                new Vector2(centers[i - 1], 0.165f),
                commandColor,
                7f);
        }

        for (int i = 0; i < centers.Length; i++)
        {
            CreateLine(chain, "CommandBranch_" + (i + 1), new Vector2(centers[i], 0.165f), new Vector2(centers[i], 0.305f), commandColor, 7f);
        }

        TMP_Text commandTitle = CreateText(chain, "CommandPathTitle", "CONTROL COMMAND RETURNS TO THE ACTUATOR", new Vector2(0.29f, 0.025f), new Vector2(0.71f, 0.105f), 24, TextAlignmentOptions.Center);
        commandTitle.fontSizeMin = 21f;
        commandTitle.color = commandColor;

        RectTransform physical = CreateIotFinalModule(chain, "PhysicalSystemModule", "01", "PHYSICAL SYSTEM", "sense + act", new Vector2(0.02f, 0.305f), new Vector2(0.19f, 0.86f), physicalColor);
        RectTransform edge = CreateIotFinalModule(chain, "EdgeGatewayModule", "02", "EDGE GATEWAY", "filter + decide", new Vector2(0.225f, 0.305f), new Vector2(0.385f, 0.86f), edgeColor);
        RectTransform network = CreateIotFinalModule(chain, "NetworkModule", "03", "NETWORK", "transport", new Vector2(0.42f, 0.305f), new Vector2(0.58f, 0.86f), networkColor);
        RectTransform cloud = CreateIotFinalModule(chain, "CloudModule", "04", "CLOUD", "store + process", new Vector2(0.615f, 0.305f), new Vector2(0.775f, 0.86f), cloudColor);
        RectTransform dashboard = CreateIotFinalModule(chain, "DashboardModule", "05", "DASHBOARD", "see + command", new Vector2(0.81f, 0.305f), new Vector2(0.98f, 0.86f), dashboardColor);

        BuildIotFinalPhysicalModule(physical, physicalColor, dataLine, commandColor);
        BuildIotFinalEdgeModule(edge, edgeColor, dataLine);
        BuildIotFinalNetworkModule(network, networkColor, dataLine);
        BuildIotFinalCloudModule(cloud, cloudColor, dataLine);
        BuildIotFinalDashboardModule(dashboard, dashboardColor, dataLine, commandColor);

        RectTransform rulePanel = CreatePanel(root.transform, "AssemblyRulePanel", new Vector2(0.035f, 0.055f), new Vector2(0.965f, 0.13f), new Color(0.09f, 0.115f, 0.145f, 1f));
        CreateBand(rulePanel, "RuleAccent", new Vector2(0f, 0f), new Vector2(0.012f, 1f), physicalColor);
        TMP_Text assemblyRule = CreateText(
            rulePanel,
            "AssemblyRule",
            "ASSEMBLY RULE: use every required module once, match outputs to inputs, and leave office tools out.",
            new Vector2(0.025f, 0.08f),
            new Vector2(0.975f, 0.92f),
            29,
            TextAlignmentOptions.Center);
        assemblyRule.fontSizeMin = 26f;
        assemblyRule.color = new Color(0.88f, 0.95f, 1f, 1f);

        AttachProtocolAnimator(
            chain,
            5.8f,
            new ProtocolTrackSpec(dataLine, 0f, new Vector2(centers[0], 0.565f), new Vector2(centers[1], 0.565f), new Vector2(centers[2], 0.565f), new Vector2(centers[3], 0.565f), new Vector2(centers[4], 0.565f)),
            new ProtocolTrackSpec(commandColor, 0.56f, new Vector2(centers[4], 0.165f), new Vector2(centers[3], 0.165f), new Vector2(centers[2], 0.165f), new Vector2(centers[1], 0.165f), new Vector2(centers[0], 0.165f)));

        SavePrefab(root, path);
    }

    private static RectTransform CreateSolidBlockFlowArrow(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, bool pointsRight)
    {
        Vector2 glowMin = new Vector2(anchorMin.x - 0.006f, anchorMin.y - 0.014f);
        Vector2 glowMax = new Vector2(anchorMax.x + 0.006f, anchorMax.y + 0.014f);
        CreateSolidBlockArrowLayer(parent, name + "_Glow", glowMin, glowMax, new Color(color.r, color.g, color.b, 0.32f), pointsRight, false);
        return CreateSolidBlockArrowLayer(parent, name, anchorMin, anchorMax, color, pointsRight, true);
    }

    private static RectTransform CreateSolidBlockArrowLayer(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color, bool pointsRight, bool addOutline)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Vector2 size = GetReferenceSize(rect);
        float headHeight = Mathf.Max(30f, Mathf.Min(size.y * 0.84f, size.x * 0.92f));
        float headWidth = headHeight * 0.5f;
        float headCenterX = pointsRight
            ? size.x * 0.5f - headWidth * 0.5f
            : -size.x * 0.5f + headWidth * 0.5f;
        float headBaseX = pointsRight
            ? size.x * 0.5f - headWidth
            : -size.x * 0.5f + headWidth;
        float shaftThickness = Mathf.Max(20f, headHeight * 0.44f);
        float shaftStartX = pointsRight ? -size.x * 0.5f : size.x * 0.5f;
        float shaftEndX = pointsRight ? headBaseX + 3f : headBaseX - 3f;
        float shaftCenterX = (shaftStartX + shaftEndX) * 0.5f;
        float shaftWidth = Mathf.Abs(shaftEndX - shaftStartX);

        CreateArrowRectPart(rect, "Shaft", new Vector2(shaftCenterX, 0f), new Vector2(shaftWidth, shaftThickness), 0f, color, addOutline);
        CreateClippedTriangleHead(rect, "Arrowhead", new Vector2(headCenterX, 0f), new Vector2(headWidth, headHeight), pointsRight, color, addOutline);

        return rect;
    }

    private static void CreateClippedTriangleHead(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, bool pointsRight, Color color, bool addOutline)
    {
        GameObject maskObject = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
        RectTransform maskRect = maskObject.GetComponent<RectTransform>();
        maskRect.SetParent(parent, false);
        maskRect.anchorMin = new Vector2(0.5f, 0.5f);
        maskRect.anchorMax = new Vector2(0.5f, 0.5f);
        maskRect.pivot = new Vector2(0.5f, 0.5f);
        maskRect.anchoredPosition = anchoredPosition;
        maskRect.sizeDelta = size;

        float diamondSize = size.y * 0.7071068f;
        GameObject diamondObject = new GameObject("TriangleFill", typeof(RectTransform), typeof(Image));
        RectTransform diamondRect = diamondObject.GetComponent<RectTransform>();
        diamondRect.SetParent(maskRect, false);
        Vector2 edgeAnchor = pointsRight ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        diamondRect.anchorMin = edgeAnchor;
        diamondRect.anchorMax = edgeAnchor;
        diamondRect.pivot = new Vector2(0.5f, 0.5f);
        diamondRect.anchoredPosition = Vector2.zero;
        diamondRect.sizeDelta = new Vector2(diamondSize, diamondSize);
        diamondRect.localEulerAngles = new Vector3(0f, 0f, 45f);

        Image image = diamondObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (addOutline)
        {
            Outline outline = diamondObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.82f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
        }
    }

    private static void CreateArrowRectPart(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, float rotation, Color color, bool addOutline)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
        rect.localEulerAngles = new Vector3(0f, 0f, rotation);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        if (addOutline)
        {
            Outline outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.82f);
            outline.effectDistance = new Vector2(2.5f, -2.5f);
        }
    }

    private static RectTransform CreateIotFinalModule(Transform parent, string name, string stage, string title, string role, Vector2 anchorMin, Vector2 anchorMax, Color accentColor)
    {
        RectTransform module = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.075f, 0.105f, 0.135f, 1f));
        CreateBand(module, "AccentBar", new Vector2(0f, 0.965f), new Vector2(1f, 1f), accentColor);

        RectTransform badge = CreatePanel(module, "StageBadge", new Vector2(0.055f, 0.79f), new Vector2(0.24f, 0.94f), accentColor);
        TMP_Text badgeText = CreateText(badge, "Text", stage, Vector2.zero, Vector2.one, 24, TextAlignmentOptions.Center);
        badgeText.fontSizeMin = 20f;
        badgeText.color = Color.white;

        TMP_Text titleText = CreateText(module, "Title", title, new Vector2(0.27f, 0.78f), new Vector2(0.95f, 0.95f), 27, TextAlignmentOptions.Center);
        titleText.fontSizeMin = 21f;
        titleText.color = Color.white;

        RectTransform iconSurface = CreatePanel(module, "IconSurface", new Vector2(0.07f, 0.24f), new Vector2(0.93f, 0.75f), new Color(0.035f, 0.065f, 0.09f, 1f));
        CreateBand(iconSurface, "InnerGlow", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.055f), new Color(accentColor.r, accentColor.g, accentColor.b, 0.58f));

        TMP_Text roleText = CreateText(module, "Role", role, new Vector2(0.06f, 0.055f), new Vector2(0.94f, 0.20f), 24, TextAlignmentOptions.Center);
        roleText.fontSizeMin = 20f;
        roleText.color = new Color(0.78f, 0.89f, 0.96f, 1f);
        return module;
    }

    private static void BuildIotFinalPhysicalModule(RectTransform module, Color accentColor, Color dataColor, Color commandColor)
    {
        Transform icon = module.Find("IconSurface");
        RectTransform tank = CreatePanel(icon, "ProcessTank", new Vector2(0.16f, 0.18f), new Vector2(0.63f, 0.69f), new Color(0.19f, 0.27f, 0.34f, 1f));
        CreateBand(tank, "LiquidLevel", new Vector2(0.12f, 0.10f), new Vector2(0.88f, 0.42f), new Color(dataColor.r, dataColor.g, dataColor.b, 0.34f));
        CreateBand(tank, "TankRim", new Vector2(0.04f, 0.82f), new Vector2(0.96f, 0.94f), new Color(0.55f, 0.66f, 0.73f, 1f));

        RectTransform sensor = CreatePanel(icon, "Sensor", new Vector2(0.30f, 0.70f), new Vector2(0.52f, 0.91f), accentColor);
        CreateMarker(sensor, "ReadingLight", new Vector2(0.5f, 0.5f), 12f, dataColor);
        CreateLine(icon, "SensorStem", new Vector2(0.41f, 0.70f), new Vector2(0.41f, 0.61f), dataColor, 5f);

        RectTransform actuator = CreatePanel(icon, "ValveActuator", new Vector2(0.65f, 0.20f), new Vector2(0.90f, 0.42f), new Color(0.29f, 0.23f, 0.16f, 1f));
        CreateBand(actuator, "CommandLamp", new Vector2(0.72f, 0.18f), new Vector2(0.90f, 0.82f), commandColor);
        CreateLine(icon, "ValveStem", new Vector2(0.65f, 0.31f), new Vector2(0.55f, 0.31f), commandColor, 5f);

        TMP_Text sense = CreateText(icon, "SenseLabel", "SENSE", new Vector2(0.015f, 0.72f), new Vector2(0.285f, 0.91f), 15, TextAlignmentOptions.Center);
        sense.fontSizeMin = 11f;
        sense.color = dataColor;
        TMP_Text act = CreateText(icon, "ActLabel", "ACT", new Vector2(0.65f, 0.01f), new Vector2(0.92f, 0.18f), 18, TextAlignmentOptions.Center);
        act.fontSizeMin = 15f;
        act.color = commandColor;
    }

    private static void BuildIotFinalEdgeModule(RectTransform module, Color accentColor, Color dataColor)
    {
        Transform icon = module.Find("IconSurface");
        RectTransform controller = CreatePanel(icon, "EdgeController", new Vector2(0.12f, 0.16f), new Vector2(0.88f, 0.82f), new Color(0.16f, 0.21f, 0.27f, 1f));
        RectTransform processor = CreatePanel(controller, "Processor", new Vector2(0.27f, 0.30f), new Vector2(0.73f, 0.72f), new Color(0.29f, 0.22f, 0.14f, 1f));
        CreateBand(processor, "Core", new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), accentColor);

        for (int i = 0; i < 4; i++)
        {
            float x = 0.18f + i * 0.21f;
            CreateMarker(controller, "Input_" + (i + 1), new Vector2(x, 0.16f), 10f, dataColor);
            CreateMarker(controller, "Status_" + (i + 1), new Vector2(x, 0.86f), 9f, i < 3 ? new Color(0.36f, 0.94f, 0.52f, 1f) : accentColor);
        }

        TMP_Text local = CreateText(icon, "LocalLogic", "LOCAL RULE", new Vector2(0.18f, 0.01f), new Vector2(0.82f, 0.16f), 18, TextAlignmentOptions.Center);
        local.fontSizeMin = 15f;
        local.color = accentColor;
    }

    private static void BuildIotFinalNetworkModule(RectTransform module, Color accentColor, Color dataColor)
    {
        Transform icon = module.Find("IconSurface");
        RectTransform switchBody = CreatePanel(icon, "NetworkSwitch", new Vector2(0.10f, 0.27f), new Vector2(0.90f, 0.70f), new Color(0.13f, 0.22f, 0.28f, 1f));
        for (int i = 0; i < 5; i++)
        {
            float left = 0.09f + i * 0.18f;
            CreatePanel(switchBody, "Port_" + (i + 1), new Vector2(left, 0.28f), new Vector2(left + 0.12f, 0.64f), new Color(0.025f, 0.055f, 0.075f, 1f));
            CreateMarker(switchBody, "PortLight_" + (i + 1), new Vector2(left + 0.06f, 0.82f), 8f, i == 4 ? accentColor : dataColor);
        }

        CreateLine(icon, "AntennaLeft", new Vector2(0.22f, 0.70f), new Vector2(0.12f, 0.93f), accentColor, 5f);
        CreateLine(icon, "AntennaRight", new Vector2(0.78f, 0.70f), new Vector2(0.88f, 0.93f), accentColor, 5f);
        TMP_Text transport = CreateText(icon, "TransportLabel", "LAN / WAN", new Vector2(0.20f, 0.04f), new Vector2(0.80f, 0.22f), 18, TextAlignmentOptions.Center);
        transport.fontSizeMin = 15f;
        transport.color = accentColor;
    }

    private static void BuildIotFinalCloudModule(RectTransform module, Color accentColor, Color dataColor)
    {
        Transform icon = module.Find("IconSurface");
        RectTransform service = CreatePanel(icon, "CloudService", new Vector2(0.10f, 0.15f), new Vector2(0.90f, 0.84f), new Color(0.16f, 0.14f, 0.28f, 1f));
        CreateBand(service, "ServiceHeader", new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.92f), accentColor);

        for (int i = 0; i < 3; i++)
        {
            float bottom = 0.15f + i * 0.19f;
            RectTransform server = CreatePanel(service, "Server_" + (i + 1), new Vector2(0.12f, bottom), new Vector2(0.88f, bottom + 0.14f), new Color(0.09f, 0.12f, 0.21f, 1f));
            CreateMarker(server, "Status", new Vector2(0.12f, 0.5f), 8f, i == 1 ? dataColor : new Color(0.39f, 0.94f, 0.58f, 1f));
            CreateBand(server, "Capacity", new Vector2(0.24f, 0.34f), new Vector2(0.82f - i * 0.10f, 0.66f), new Color(accentColor.r, accentColor.g, accentColor.b, 0.72f));
        }
    }

    private static void BuildIotFinalDashboardModule(RectTransform module, Color accentColor, Color dataColor, Color commandColor)
    {
        Transform icon = module.Find("IconSurface");
        RectTransform monitor = CreatePanel(icon, "Monitor", new Vector2(0.08f, 0.17f), new Vector2(0.92f, 0.86f), new Color(0.08f, 0.12f, 0.18f, 1f));
        RectTransform chart = CreatePanel(monitor, "TrendChart", new Vector2(0.08f, 0.48f), new Vector2(0.92f, 0.88f), new Color(0.025f, 0.065f, 0.095f, 1f));
        CreateLine(chart, "Trend_1", new Vector2(0.08f, 0.30f), new Vector2(0.30f, 0.55f), dataColor, 5f);
        CreateLine(chart, "Trend_2", new Vector2(0.30f, 0.55f), new Vector2(0.53f, 0.42f), dataColor, 5f);
        CreateLine(chart, "Trend_3", new Vector2(0.53f, 0.42f), new Vector2(0.76f, 0.72f), dataColor, 5f);
        CreateLine(chart, "Trend_4", new Vector2(0.76f, 0.72f), new Vector2(0.93f, 0.63f), dataColor, 5f);

        for (int i = 0; i < 3; i++)
        {
            float left = 0.10f + i * 0.29f;
            Color tileColor = i == 2 ? commandColor : accentColor;
            RectTransform tile = CreatePanel(monitor, "StatusTile_" + (i + 1), new Vector2(left, 0.10f), new Vector2(left + 0.22f, 0.38f), new Color(tileColor.r, tileColor.g, tileColor.b, 0.38f));
            CreateMarker(tile, "Indicator", new Vector2(0.5f, 0.5f), 10f, tileColor);
        }
    }

    private static void CreateIotRequirementsOverviewLabels(Transform parent)
    {
        CreateImageCaptionLabel(parent, "NeedDescription", "NEED", "A goal before it has numbers.", new Vector2(0.055f, 0.60f), new Vector2(0.285f, 0.73f), new Color(0.50f, 0.40f, 1f, 1f));
        CreateImageCaptionLabel(parent, "DeviceDescription", "SENSOR / DEVICE", "Physical source of readings.", new Vector2(0.055f, 0.22f), new Vector2(0.285f, 0.35f), new Color(0.20f, 0.85f, 1f, 1f));
        CreateImageCaptionLabel(parent, "TargetDescription", "MEASURABLE TARGETS", "Interval, data rate, latency, uptime, security, power, offline.", new Vector2(0.355f, 0.61f), new Vector2(0.695f, 0.78f), new Color(0.20f, 0.85f, 1f, 1f));
        CreateImageCaptionLabel(parent, "DesignDescription", "DESIGN CHOICES", "Targets guide hardware, network, edge, and cloud.", new Vector2(0.745f, 0.60f), new Vector2(0.965f, 0.75f), new Color(0.42f, 0.84f, 0.48f, 1f));
    }

    private static void CreateIotTestingOverviewLabels(Transform parent)
    {
        CreateImageCaptionLabel(parent, "ConnectivityDescription", "CONNECTIVITY", "Message received or timeout.", new Vector2(0.045f, 0.70f), new Vector2(0.30f, 0.84f), new Color(0.18f, 0.78f, 0.92f, 1f));
        CreateImageCaptionLabel(parent, "LatencyDescription", "LATENCY", "Timestamp delta meets spec.", new Vector2(0.375f, 0.72f), new Vector2(0.625f, 0.86f), new Color(0.90f, 0.60f, 0.24f, 1f));
        CreateImageCaptionLabel(parent, "IntegrityDescription", "DATA INTEGRITY", "Sequence and payload match.", new Vector2(0.715f, 0.70f), new Vector2(0.965f, 0.84f), new Color(0.70f, 0.52f, 1f, 1f));
        CreateImageCaptionLabel(parent, "FailoverDescription", "FAILOVER", "Edge keeps working offline.", new Vector2(0.045f, 0.08f), new Vector2(0.30f, 0.23f), new Color(0.58f, 0.42f, 1f, 1f));
        CreateImageCaptionLabel(parent, "LoadDescription", "LOAD", "Many devices reveal backlog.", new Vector2(0.375f, 0.07f), new Vector2(0.625f, 0.22f), new Color(0.32f, 0.65f, 0.92f, 1f));
        CreateImageCaptionLabel(parent, "SecurityDescription", "SECURITY", "Encrypted and authenticated.", new Vector2(0.715f, 0.08f), new Vector2(0.965f, 0.23f), new Color(0.36f, 0.86f, 0.53f, 1f));
    }

    private static void CreateIotTestingNetworkQualityLabels(Transform parent)
    {
        CreateImageCaptionLabel(parent, "ReceiptDescription", "CONNECTIVITY", "A sent message appears at the cloud.", new Vector2(0.045f, 0.66f), new Vector2(0.305f, 0.82f), new Color(0.18f, 0.78f, 0.92f, 1f));
        CreateImageCaptionLabel(parent, "LatencyDescription", "LATENCY", "Compare source and actuator timestamps.", new Vector2(0.315f, 0.075f), new Vector2(0.61f, 0.235f), new Color(0.90f, 0.60f, 0.24f, 1f));
        CreateImageCaptionLabel(parent, "IntegrityDescription", "DATA INTEGRITY", "Same sequence and same payload.", new Vector2(0.655f, 0.075f), new Vector2(0.965f, 0.235f), new Color(0.70f, 0.52f, 1f, 1f));
    }

    private static void CreateIotTestingResilienceSecurityLabels(Transform parent)
    {
        CreateImageCaptionLabel(parent, "FailoverDescription", "FAILOVER", "Pull the network; edge still runs.", new Vector2(0.045f, 0.70f), new Vector2(0.335f, 0.86f), new Color(0.90f, 0.60f, 0.24f, 1f));
        CreateImageCaptionLabel(parent, "BufferDescription", "BUFFER / RE-SYNC", "Readings wait locally, then upload.", new Vector2(0.565f, 0.42f), new Vector2(0.765f, 0.58f), new Color(0.58f, 0.42f, 1f, 1f));
        CreateImageCaptionLabel(parent, "LoadDescription", "LOAD", "Queue, CPU, and drops show limits.", new Vector2(0.365f, 0.075f), new Vector2(0.635f, 0.23f), new Color(0.32f, 0.65f, 0.92f, 1f));
        CreateImageCaptionLabel(parent, "SecurityDescription", "SECURITY", "TLS plus trusted device identity.", new Vector2(0.700f, 0.075f), new Vector2(0.965f, 0.23f), new Color(0.36f, 0.86f, 0.53f, 1f));
    }

    private static void CreateEdgeCloudComparisonTable(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform table = CreatePanel(parent, "EdgeCloudTable", anchorMin, anchorMax, new Color(0.085f, 0.105f, 0.13f, 0.98f));
        string[] headers = { "Layer", "Where it runs", "Strengths", "Use it for" };
        string[,] rows =
        {
            { "EDGE", "Near the device\nor local controller", "Fast reaction\nLow latency\nWorks offline", "Real-time or\ncritical reactions\nLocal filtering" },
            { "CLOUD", "Remote servers\nand cloud services", "Huge storage\nHeavy analytics\nDashboards", "Long history\nBig analytics\nFleet reporting" }
        };

        float[] columnWeights = { 0.78f, 1.35f, 1.45f, 1.65f };
        float totalWeight = 0f;
        for (int i = 0; i < columnWeights.Length; i++)
        {
            totalWeight += Mathf.Max(0.1f, columnWeights[i]);
        }

        const float gap = 0.006f;
        const float headerHeight = 0.20f;
        Color[] rowColors =
        {
            new Color(0.17f, 0.55f, 0.31f, 0.92f),
            new Color(0.04f, 0.49f, 0.62f, 0.92f)
        };

        float availableWidth = 1f - gap * (headers.Length + 1);
        float x = gap;
        for (int column = 0; column < headers.Length; column++)
        {
            float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
            RectTransform cell = CreatePanel(table, "Header_" + column, new Vector2(x, 1f - headerHeight - gap), new Vector2(x + width, 1f - gap), ProductDesignMiniGameUi.HeaderRegionColor);
            TMP_Text text = CreateText(cell, "Text", headers[column], new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 32, TextAlignmentOptions.Center);
            text.fontSizeMin = 30f;
            x += width + gap;
        }

        float bodyTop = 1f - headerHeight - gap * 2f;
        float rowHeight = (bodyTop - gap * (rows.GetLength(0) + 1)) / rows.GetLength(0);
        for (int row = 0; row < rows.GetLength(0); row++)
        {
            float top = bodyTop - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;
            for (int column = 0; column < headers.Length; column++)
            {
                float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
                Color baseColor = rowColors[Mathf.Clamp(row, 0, rowColors.Length - 1)];
                Color cellColor = column == 0
                    ? baseColor
                    : new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Lerp(0.72f, 0.54f, column / Mathf.Max(1f, headers.Length - 1f)));
                RectTransform cell = CreatePanel(table, "Row_" + row + "_Cell_" + column, new Vector2(x, bottom), new Vector2(x + width, top), cellColor);
                TMP_Text text = CreateText(cell, "Text", rows[row, column], new Vector2(0.035f, 0.07f), new Vector2(0.965f, 0.93f), column == 0 ? 34 : 30, TextAlignmentOptions.Center);
                text.fontSizeMin = 30f;
                x += width + gap;
            }
        }
    }

    private static void CreateIotMqttRestComparisonTable(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform table = CreatePanel(parent, "MqttRestComparisonTable", anchorMin, anchorMax, new Color(0.085f, 0.105f, 0.13f, 0.98f));
        string[] headers = { "Aspect", "MQTT", "HTTP/REST" };
        string[,] rows =
        {
            { "Message pattern", "Publish / subscribe by topic", "Request / response by endpoint" },
            { "Communication path", "Device -> broker -> subscribers", "Client <-> service endpoint" },
            { "Relationship", "Publishers/subscribers decoupled", "Client targets one service" },
            { "Best fit", "Telemetry, events, and fan-out", "Queries, settings, and web APIs" },
            { "Overhead", "Lightweight; persistent link", "Larger messages; broad support" },
            { "Delivery / result", "QoS 0 / 1 / 2 delivery levels", "Status code plus response" },
            { "Choose it when", "Frequent data or many receivers", "Direct resource or result needed" }
        };

        float[] columnWeights = { 1.05f, 1.65f, 1.65f };
        float totalWeight = 0f;
        for (int i = 0; i < columnWeights.Length; i++)
        {
            totalWeight += Mathf.Max(0.1f, columnWeights[i]);
        }

        const float gap = 0.006f;
        const float headerHeight = 0.14f;
        Color mqttColor = new Color(0.38f, 0.32f, 0.67f, 0.92f);
        Color restColor = new Color(0.04f, 0.49f, 0.62f, 0.92f);
        Color aspectColor = new Color(0.14f, 0.17f, 0.21f, 0.98f);

        float availableWidth = 1f - gap * (headers.Length + 1);
        float x = gap;
        for (int column = 0; column < headers.Length; column++)
        {
            float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
            Color headerColor = column == 1 ? mqttColor : column == 2 ? restColor : ProductDesignMiniGameUi.HeaderRegionColor;
            RectTransform cell = CreatePanel(table, "Header_" + column, new Vector2(x, 1f - headerHeight - gap), new Vector2(x + width, 1f - gap), headerColor);
            TMP_Text text = CreateText(cell, "Text", headers[column], new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 32, TextAlignmentOptions.Center);
            text.fontSizeMin = 30f;
            x += width + gap;
        }

        float bodyTop = 1f - headerHeight - gap * 2f;
        float rowHeight = (bodyTop - gap * (rows.GetLength(0) + 1)) / rows.GetLength(0);
        for (int row = 0; row < rows.GetLength(0); row++)
        {
            float top = bodyTop - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;
            for (int column = 0; column < headers.Length; column++)
            {
                float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
                Color baseColor = column == 1 ? mqttColor : column == 2 ? restColor : aspectColor;
                float alternatingAlpha = row % 2 == 0 ? 0.78f : 0.66f;
                Color cellColor = new Color(baseColor.r, baseColor.g, baseColor.b, column == 0 ? 0.94f : alternatingAlpha);
                RectTransform cell = CreatePanel(table, "Row_" + row + "_Cell_" + column, new Vector2(x, bottom), new Vector2(x + width, top), cellColor);
                TMP_Text text = CreateText(cell, "Text", rows[row, column], new Vector2(0.04f, 0.07f), new Vector2(0.96f, 0.93f), column == 0 ? 31 : 30, TextAlignmentOptions.Center);
                text.fontSizeMin = 28f;
                x += width + gap;
            }
        }
    }

    private readonly struct ProtocolTrackSpec
    {
        public readonly Color color;
        public readonly float delay;
        public readonly Vector2[] points;

        public ProtocolTrackSpec(Color color, float delay, params Vector2[] points)
        {
            this.color = color;
            this.delay = delay;
            this.points = points;
        }
    }

    private static void CreateProtocolLabel(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        RectTransform label = CreatePanel(parent, name, anchorMin, anchorMax, new Color(color.r, color.g, color.b, 0.94f));
        TMP_Text labelText = CreateText(label, "Text", text, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), 30, TextAlignmentOptions.Center);
        labelText.fontSizeMin = 30f;
    }

    private static void AttachProtocolAnimator(RectTransform parent, float cycleSeconds, params ProtocolTrackSpec[] specs)
    {
        IoTProtocolFlowAnimator animator = parent.gameObject.AddComponent<IoTProtocolFlowAnimator>();
        animator.cycleSeconds = cycleSeconds;
        animator.tracks = new IoTProtocolFlowAnimator.PacketTrack[specs.Length];

        for (int i = 0; i < specs.Length; i++)
        {
            ProtocolTrackSpec spec = specs[i];
            IoTProtocolFlowAnimator.PacketTrack track = new IoTProtocolFlowAnimator.PacketTrack
            {
                delay = spec.delay,
                path = new RectTransform[spec.points != null ? spec.points.Length : 0]
            };

            for (int pointIndex = 0; pointIndex < track.path.Length; pointIndex++)
            {
                track.path[pointIndex] = CreateProtocolPoint(parent, $"ProtocolPath_{i}_{pointIndex}", spec.points[pointIndex]);
            }

            track.packet = CreateProtocolPacket(parent, $"ProtocolPacket_{i}", spec.color, track.path.Length > 0 ? track.path[0].anchoredPosition : Vector2.zero);
            animator.tracks[i] = track;
        }
    }

    private static RectTransform CreateProtocolPoint(Transform parent, string name, Vector2 normalizedPosition)
    {
        GameObject point = new GameObject(name, typeof(RectTransform));
        RectTransform rect = point.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = NormalizedToAnchored(parent, normalizedPosition);
        return rect;
    }

    private static RectTransform CreateProtocolPacket(Transform parent, string name, Color color, Vector2 anchoredPosition)
    {
        GameObject packet = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rect = packet.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(34f, 34f);
        rect.anchoredPosition = anchoredPosition;

        Image image = packet.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Outline outline = packet.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.42f);
        outline.effectDistance = new Vector2(2f, -2f);
        return rect;
    }

    private static GameObject CreatePageRoot(string stepId)
    {
        GameObject root = new GameObject(stepId, typeof(RectTransform), typeof(TeachingFullScreenPage));
        ApplyRootDesignCanvas(root, stepId);

        TeachingFullScreenPage page = root.GetComponent<TeachingFullScreenPage>();
        page.hideBuiltInSubtitle = true;
        return root;
    }

    private static void ApplyRootDesignCanvas(GameObject root, string stepId)
    {
        RectTransform rect = root.GetComponent<RectTransform>();
        if (rect == null)
        {
            rect = root.AddComponent<RectTransform>();
        }

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = DesignSize;
        rect.localScale = Vector3.one;

        TeachingFullScreenPage page = root.GetComponent<TeachingFullScreenPage>();
        if (page == null)
        {
            page = root.AddComponent<TeachingFullScreenPage>();
        }

        page.stepId = stepId;
        page.designSize = DesignSize;
        page.useUniformRuntimeScale = true;
    }

    private static void BuildCalibrationPanel(RectTransform panel)
    {
        Color cyan = HighContrastCyan();
        Color green = new Color(0.28f, 0.95f, 0.62f, 1f);
        Color yellow = new Color(1f, 0.82f, 0.22f, 1f);
        CreateText(panel, "Title", "1. Calibration", new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), 25, TextAlignmentOptions.Center);
        CreateText(panel, "ReferenceLabel", "known reference\n180 C", new Vector2(0.06f, 0.48f), new Vector2(0.38f, 0.74f), 21, TextAlignmentOptions.Center);
        CreateText(panel, "ReadingLabel", "sensor reading\n181 C", new Vector2(0.62f, 0.48f), new Vector2(0.94f, 0.74f), 21, TextAlignmentOptions.Center);
        CreateMarker(panel, "ReferenceMarker", new Vector2(0.26f, 0.43f), 18f, green);
        CreateMarker(panel, "ReadingMarker", new Vector2(0.74f, 0.43f), 18f, yellow);
        CreateLine(panel, "CompareLine", new Vector2(0.31f, 0.43f), new Vector2(0.69f, 0.43f), cyan, 5f);
        CreateText(panel, "Metric", "metric: offset = reading - reference", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.22f), 20, TextAlignmentOptions.Center);
    }

    private static void BuildRepeatabilityPanel(RectTransform panel)
    {
        Color axis = new Color(0.78f, 0.86f, 0.94f, 1f);
        Color yellow = new Color(1f, 0.82f, 0.22f, 1f);
        CreateText(panel, "Title", "2. Accuracy & repeatability", new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), 25, TextAlignmentOptions.Center);
        CreateLine(panel, "TargetH", new Vector2(0.20f, 0.52f), new Vector2(0.80f, 0.52f), axis, 4f);
        CreateLine(panel, "TargetV", new Vector2(0.50f, 0.28f), new Vector2(0.50f, 0.76f), axis, 4f);
        CreateText(panel, "TargetLabel", "target center", new Vector2(0.07f, 0.66f), new Vector2(0.34f, 0.78f), 17, TextAlignmentOptions.Left);
        CreateMarker(panel, "ReadingA", new Vector2(0.48f, 0.54f), 14f, yellow);
        CreateMarker(panel, "ReadingB", new Vector2(0.53f, 0.55f), 14f, yellow);
        CreateMarker(panel, "ReadingC", new Vector2(0.47f, 0.48f), 14f, yellow);
        CreateMarker(panel, "ReadingD", new Vector2(0.55f, 0.50f), 14f, yellow);
        CreateText(panel, "Metric", "metric: average error + spread", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.22f), 20, TextAlignmentOptions.Center);
    }

    private static void BuildStepPanel(RectTransform panel)
    {
        Color axis = new Color(0.78f, 0.86f, 0.94f, 1f);
        Color green = new Color(0.28f, 0.95f, 0.62f, 1f);
        Color cyan = HighContrastCyan();
        CreateText(panel, "Title", "3. Step-response + stability", new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), 25, TextAlignmentOptions.Center);
        CreateLine(panel, "YAxis", new Vector2(0.14f, 0.28f), new Vector2(0.14f, 0.76f), axis, 4f);
        CreateLine(panel, "XAxis", new Vector2(0.14f, 0.28f), new Vector2(0.88f, 0.28f), axis, 4f);
        CreateBand(panel, "ToleranceBand", new Vector2(0.20f, 0.54f), new Vector2(0.86f, 0.64f), new Color(0.28f, 0.95f, 0.62f, 0.18f));
        CreateLine(panel, "Setpoint", new Vector2(0.20f, 0.59f), new Vector2(0.86f, 0.59f), green, 4f);
        CreateLine(panel, "CurveA", new Vector2(0.20f, 0.32f), new Vector2(0.32f, 0.54f), cyan, 5f);
        CreateLine(panel, "CurveB", new Vector2(0.32f, 0.54f), new Vector2(0.43f, 0.72f), cyan, 5f);
        CreateLine(panel, "CurveC", new Vector2(0.43f, 0.72f), new Vector2(0.56f, 0.51f), cyan, 5f);
        CreateLine(panel, "CurveD", new Vector2(0.56f, 0.51f), new Vector2(0.70f, 0.61f), cyan, 5f);
        CreateLine(panel, "CurveE", new Vector2(0.70f, 0.61f), new Vector2(0.84f, 0.59f), cyan, 5f);
        CreateText(panel, "Metric", "metrics: rise, overshoot, settling, final error", new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.22f), 19, TextAlignmentOptions.Center);
    }

    private static void BuildDisturbancePanel(RectTransform panel)
    {
        Color axis = new Color(0.78f, 0.86f, 0.94f, 1f);
        Color green = new Color(0.28f, 0.95f, 0.62f, 1f);
        Color magenta = new Color(0.95f, 0.48f, 1f, 1f);
        Color red = new Color(1f, 0.35f, 0.32f, 1f);
        CreateText(panel, "Title", "4. Disturbance / load", new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), 25, TextAlignmentOptions.Center);
        CreateLine(panel, "YAxis", new Vector2(0.14f, 0.28f), new Vector2(0.14f, 0.76f), axis, 4f);
        CreateLine(panel, "XAxis", new Vector2(0.14f, 0.28f), new Vector2(0.88f, 0.28f), axis, 4f);
        CreateBand(panel, "ToleranceBand", new Vector2(0.20f, 0.54f), new Vector2(0.86f, 0.64f), new Color(0.28f, 0.95f, 0.62f, 0.18f));
        CreateLine(panel, "Setpoint", new Vector2(0.20f, 0.59f), new Vector2(0.86f, 0.59f), green, 4f);
        CreateLine(panel, "LoadEvent", new Vector2(0.43f, 0.30f), new Vector2(0.43f, 0.74f), red, 4f);
        CreateText(panel, "LoadLabel", "load", new Vector2(0.36f, 0.66f), new Vector2(0.50f, 0.78f), 19, TextAlignmentOptions.Center);
        CreateLine(panel, "CurveA", new Vector2(0.20f, 0.59f), new Vector2(0.40f, 0.59f), magenta, 5f);
        CreateLine(panel, "CurveB", new Vector2(0.40f, 0.59f), new Vector2(0.52f, 0.40f), magenta, 5f);
        CreateLine(panel, "CurveC", new Vector2(0.52f, 0.40f), new Vector2(0.68f, 0.56f), magenta, 5f);
        CreateLine(panel, "CurveD", new Vector2(0.68f, 0.56f), new Vector2(0.84f, 0.59f), magenta, 5f);
        CreateText(panel, "Metric", "metric: recovery time back into band", new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.22f), 20, TextAlignmentOptions.Center);
    }

    private static RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        ProductDesignMiniGameUi.ApplyRaisedSurface(go, color);
        return rect;
    }

    private static TMP_Text CreateText(Transform parent, string name, string value, Vector2 anchorMin, Vector2 anchorMax, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontSizeMin = Mathf.Min(16f, fontSize);
        text.fontSizeMax = fontSize;
        text.enableAutoSizing = true;
        text.color = ProductDesignMiniGameUi.PrimaryTextColor;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateImageCaptionLabel(Transform parent, string name, string title, string detail, Vector2 anchorMin, Vector2 anchorMax, Color accentColor)
    {
        RectTransform label = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.055f, 0.075f, 0.095f, 0.92f));
        CreatePanel(label, "Accent", new Vector2(0f, 0f), new Vector2(0.028f, 1f), new Color(accentColor.r, accentColor.g, accentColor.b, 0.96f));

        TMP_Text titleText = CreateText(label, "Title", title, new Vector2(0.07f, 0.56f), new Vector2(0.96f, 0.94f), 30, TextAlignmentOptions.Left);
        titleText.fontSizeMin = 24f;
        titleText.color = Color.white;

        TMP_Text detailText = CreateText(label, "Detail", detail, new Vector2(0.07f, 0.08f), new Vector2(0.96f, 0.56f), 25, TextAlignmentOptions.Left);
        detailText.fontSizeMin = 20f;
        detailText.color = new Color(0.82f, 0.91f, 0.98f, 1f);
        return label;
    }

    private static RectTransform CreateMiniMethodCard(Transform parent, string title, string detail, Vector2 anchorMin, Vector2 anchorMax, Color color, int titleFontSize = 22, int detailFontSize = 18, float minFontSize = 16f)
    {
        RectTransform card = CreatePanel(parent, title.Replace("\n", "") + "Card", anchorMin, anchorMax, color);
        TMP_Text titleText = CreateText(card, "Title", title, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f), titleFontSize, TextAlignmentOptions.Center);
        titleText.fontSizeMin = minFontSize;
        int effectiveDetailFontSize = Mathf.Min(detailFontSize, 26);
        TMP_Text detailText = CreateText(card, "Detail", detail, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f), effectiveDetailFontSize, TextAlignmentOptions.Center);
        detailText.fontSizeMin = Mathf.Min(minFontSize, 22f);
        return card;
    }

    private static void CreateConnectivityDecisionTable(Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform table = CreatePanel(parent, "ConnectivityDecisionTable", anchorMin, anchorMax, new Color(0.085f, 0.105f, 0.13f, 0.98f));
        string[] headers = ConnectivityDecisionHeaders;
        string[,] rows = ConnectivityDecisionRows;
        float[] columnWeights = { 1.12f, 1f, 1f, 1f, 1f, 1.35f };
        float totalWeight = 0f;
        for (int i = 0; i < columnWeights.Length; i++)
        {
            totalWeight += Mathf.Max(0.1f, columnWeights[i]);
        }

        const float gap = 0.004f;
        const float headerHeight = 0.18f;
        Color[] rowColors =
        {
            new Color(0.78f, 0.45f, 0.13f, 0.92f),
            new Color(0.17f, 0.55f, 0.31f, 0.92f),
            new Color(0.38f, 0.32f, 0.67f, 0.92f),
            new Color(0.04f, 0.49f, 0.62f, 0.92f)
        };

        float availableWidth = 1f - gap * (headers.Length + 1);
        float x = gap;
        for (int column = 0; column < headers.Length; column++)
        {
            float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
            RectTransform cell = CreatePanel(table, "Header_" + column, new Vector2(x, 1f - headerHeight - gap), new Vector2(x + width, 1f - gap), ProductDesignMiniGameUi.HeaderRegionColor);
            TMP_Text text = CreateText(cell, "Text", headers[column], new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.92f), 30, TextAlignmentOptions.Center);
            text.fontSizeMin = 28f;
            x += width + gap;
        }

        float bodyTop = 1f - headerHeight - gap * 2f;
        float rowHeight = (bodyTop - gap * (rows.GetLength(0) + 1)) / rows.GetLength(0);
        for (int row = 0; row < rows.GetLength(0); row++)
        {
            float top = bodyTop - row * (rowHeight + gap);
            float bottom = top - rowHeight;
            x = gap;
            for (int column = 0; column < headers.Length; column++)
            {
                float width = availableWidth * Mathf.Max(0.1f, columnWeights[column]) / totalWeight;
                Color baseColor = rowColors[Mathf.Clamp(row, 0, rowColors.Length - 1)];
                Color cellColor = column == 0
                    ? baseColor
                    : new Color(baseColor.r, baseColor.g, baseColor.b, Mathf.Lerp(0.74f, 0.52f, column / Mathf.Max(1f, headers.Length - 1f)));
                RectTransform cell = CreatePanel(table, "Row_" + row + "_Cell_" + column, new Vector2(x, bottom), new Vector2(x + width, top), cellColor);
                TMP_Text text = CreateText(cell, "Text", rows[row, column], new Vector2(0.035f, 0.06f), new Vector2(0.965f, 0.94f), 28, TextAlignmentOptions.Center);
                text.fontSizeMin = 28f;
                x += width + gap;
            }
        }
    }

    private static bool SetConnectivityDecisionTableText(Transform root, string cellName, string value)
    {
        Transform textTransform = root.Find($"ConnectivityDecisionTable/{cellName}/Text");
        TMP_Text text = textTransform != null ? textTransform.GetComponent<TMP_Text>() : null;
        if (text == null)
        {
            throw new InvalidOperationException($"Missing connectivity table text at '{cellName}'.");
        }

        if (text.text == value)
        {
            return false;
        }

        text.text = value;
        EditorUtility.SetDirty(text);
        return true;
    }

    private static void CreateMetricLabel(Transform parent, string name, string value, Vector2 center, Color color, int fontSize = 18)
    {
        RectTransform label = CreatePanel(parent, name, center - new Vector2(0.095f, 0.045f), center + new Vector2(0.095f, 0.045f), new Color(0.12f, 0.15f, 0.19f, 0.96f));
        CreateText(label, "Text", value, Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center).color = color;
    }

    private static RectTransform CreatePacket(Transform parent, string name, Vector2 normalizedPosition, Color color, string label, int fontSize = 18, float minFontSize = 16f)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(fontSize > 18 ? 88f : 74f, fontSize > 18 ? 44f : 36f);
        rect.anchoredPosition = NormalizedToAnchored(parent, normalizedPosition);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.75f);
        outline.effectDistance = new Vector2(1.8f, -1.8f);

        TMP_Text text = CreateText(rect, "Label", label, Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center);
        text.fontSizeMin = minFontSize;
        text.color = Color.white;
        return rect;
    }

    private static void AddIotOverviewAnimator(GameObject root, RectTransform dataPacket, RectTransform commandPacket, RectTransform[] dataPath, RectTransform[] commandPath)
    {
        Type animatorType = Type.GetType("IoTOverviewScreenAnimator, Assembly-CSharp");
        if (animatorType == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: IoTOverviewScreenAnimator is not compiled yet; prefab will be static until Unity imports the script.");
            return;
        }

        Component animator = root.AddComponent(animatorType);
        SetComponentField(animator, animatorType, "dataPacket", dataPacket);
        SetComponentField(animator, animatorType, "commandPacket", commandPacket);
        SetComponentField(animator, animatorType, "dataPath", dataPath);
        SetComponentField(animator, animatorType, "commandPath", commandPath);
    }

    private static void AddIotConnectivityAnimator(GameObject root, RectTransform signalPacket, RectTransform sourcePoint, RectTransform[] optionTargets, RectTransform[] optionCards, TMP_Text focusText, string[] focusMessages)
    {
        Type animatorType = Type.GetType("IoTConnectivityScreenAnimator, Assembly-CSharp");
        if (animatorType == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: IoTConnectivityScreenAnimator is not compiled yet; prefab will be static until Unity imports the script.");
            return;
        }

        Image[] optionImages = new Image[optionCards?.Length ?? 0];
        for (int i = 0; i < optionImages.Length; i++)
        {
            optionImages[i] = optionCards[i] != null ? optionCards[i].GetComponent<Image>() : null;
        }

        Component animator = root.AddComponent(animatorType);
        SetComponentField(animator, animatorType, "signalPacket", signalPacket);
        SetComponentField(animator, animatorType, "sourcePoint", sourcePoint);
        SetComponentField(animator, animatorType, "optionTargets", optionTargets);
        SetComponentField(animator, animatorType, "optionCardImages", optionImages);
        SetComponentField(animator, animatorType, "focusText", focusText);
        SetComponentField(animator, animatorType, "focusMessages", focusMessages);
    }

    private static void BindIotConnectivityAnimator(GameObject root, RectTransform signalPacket, RectTransform sourcePoint, RectTransform[] optionTargets, RectTransform[] optionCards, TMP_Text focusText, string[] focusMessages)
    {
        Type animatorType = Type.GetType("IoTConnectivityScreenAnimator, Assembly-CSharp");
        if (animatorType == null)
        {
            Debug.LogWarning("SetupEditableTeachingScreens: IoTConnectivityScreenAnimator is not compiled yet; prefab animation references were not rebound.");
            return;
        }

        Component[] animators = root.GetComponents(animatorType);
        Component animator = animators.Length > 0 ? animators[0] : root.AddComponent(animatorType);

        Image[] optionImages = new Image[optionCards?.Length ?? 0];
        for (int i = 0; i < optionImages.Length; i++)
        {
            optionImages[i] = optionCards[i] != null ? optionCards[i].GetComponent<Image>() : null;
        }

        SetComponentField(animator, animatorType, "signalPacket", signalPacket);
        SetComponentField(animator, animatorType, "sourcePoint", sourcePoint);
        SetComponentField(animator, animatorType, "optionTargets", optionTargets);
        SetComponentField(animator, animatorType, "optionCardImages", optionImages);
        SetComponentField(animator, animatorType, "focusText", focusText);
        SetComponentField(animator, animatorType, "focusMessages", focusMessages);
    }

    private static void SetComponentField(Component component, Type componentType, string fieldName, object value)
    {
        FieldInfo field = componentType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field != null)
        {
            field.SetValue(component, value);
        }
    }

    private static RectTransform CreateAnchorPoint(Transform parent, string name, Vector2 normalizedPosition)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = NormalizedToAnchored(parent, normalizedPosition);
        return rect;
    }

    private static RectTransform GetOrCreateAnchorPoint(Transform parent, string name)
    {
        RectTransform rect = FindChildRect(parent, name);
        if (rect != null)
        {
            return rect;
        }

        GameObject go = new GameObject(name, typeof(RectTransform));
        rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = Vector2.zero;
        return rect;
    }

    private static RectTransform FindChildRect(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        RectTransform[] rects = root.GetComponentsInChildren<RectTransform>(true);
        for (int i = 0; i < rects.Length; i++)
        {
            if (rects[i].name == name)
            {
                return rects[i];
            }
        }

        return null;
    }

    private static T FindChildComponent<T>(Transform root, string name) where T : Component
    {
        if (root == null)
        {
            return null;
        }

        T[] components = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i].name == name)
            {
                return components[i];
            }
        }

        return null;
    }

    private static Vector2 GetLocalRectCenter(RectTransform parent, RectTransform rect)
    {
        Bounds bounds = GetLocalRectBounds(parent, rect);
        return new Vector2(bounds.center.x, bounds.center.y);
    }

    private static Bounds GetLocalRectBounds(RectTransform parent, RectTransform rect)
    {
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);

        Vector3 first = parent.InverseTransformPoint(corners[0]);
        Bounds bounds = new Bounds(first, Vector3.zero);
        for (int i = 1; i < corners.Length; i++)
        {
            bounds.Encapsulate(parent.InverseTransformPoint(corners[i]));
        }

        return bounds;
    }

    private static Vector2 GetLocalRectEdgeToward(RectTransform parent, RectTransform rect, Vector2 target)
    {
        Bounds bounds = GetLocalRectBounds(parent, rect);
        Vector2 center = new Vector2(bounds.center.x, bounds.center.y);
        Vector2 direction = target - center;
        if (direction.sqrMagnitude <= 0.001f)
        {
            return center;
        }

        float xScale = Mathf.Abs(direction.x) > 0.001f ? bounds.extents.x / Mathf.Abs(direction.x) : float.PositiveInfinity;
        float yScale = Mathf.Abs(direction.y) > 0.001f ? bounds.extents.y / Mathf.Abs(direction.y) : float.PositiveInfinity;
        float scale = Mathf.Min(xScale, yScale);
        if (float.IsInfinity(scale) || float.IsNaN(scale))
        {
            return center;
        }

        return center + direction * Mathf.Clamp(scale, 0f, 1f);
    }

    private static void SetCenteredAnchoredPosition(RectTransform rect, Vector2 localPosition)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = localPosition;
        rect.localScale = Vector3.one;
    }

    private static void AlignLineToCards(RectTransform parent, string name, Vector2 sourcePoint, RectTransform targetCard, float thickness)
    {
        RectTransform line = GetOrCreateLine(parent, name, HighContrastCyan());
        Vector2 targetPoint = GetLocalRectEdgeToward(parent, targetCard, sourcePoint);
        SetLineBetweenLocalPoints(line, sourcePoint, targetPoint, thickness);
    }

    private static RectTransform GetOrCreateLine(Transform parent, string name, Color color)
    {
        RectTransform rect = FindChildRect(parent, name);
        if (rect == null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
        }

        Image image = rect.GetComponent<Image>();
        if (image == null)
        {
            image = rect.gameObject.AddComponent<Image>();
            image.color = color;
        }

        image.raycastTarget = false;

        Outline outline = rect.GetComponent<Outline>();
        if (outline == null)
        {
            outline = rect.gameObject.AddComponent<Outline>();
        }

        outline.effectColor = new Color(1f, 1f, 1f, 0.35f);
        outline.effectDistance = new Vector2(1f, -1f);
        return rect;
    }

    private static void SetLineBetweenLocalPoints(RectTransform line, Vector2 fromPoint, Vector2 toPoint, float thickness)
    {
        Vector2 delta = toPoint - fromPoint;
        line.anchorMin = new Vector2(0.5f, 0.5f);
        line.anchorMax = new Vector2(0.5f, 0.5f);
        line.pivot = new Vector2(0.5f, 0.5f);
        line.anchoredPosition = (fromPoint + toPoint) * 0.5f;
        line.sizeDelta = new Vector2(delta.magnitude, thickness);
        line.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        line.localScale = Vector3.one;
    }

    private static Vector2 NormalizedToAnchored(Transform parent, Vector2 normalizedPosition)
    {
        Vector2 parentSize = GetReferenceSize(parent);
        return new Vector2(
            (normalizedPosition.x - 0.5f) * parentSize.x,
            (normalizedPosition.y - 0.5f) * parentSize.y);
    }

    private static RectTransform CreateImagePanel(Transform parent, string name, string resourcePath, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform panel = CreatePanel(parent, name, anchorMin, anchorMax, new Color(0.09f, 0.115f, 0.145f, 1f));
        GameObject imageObject = new GameObject("Image", typeof(RectTransform), typeof(Image));
        RectTransform imageRect = imageObject.GetComponent<RectTransform>();
        imageRect.SetParent(panel, false);
        imageRect.anchorMin = new Vector2(0.025f, 0.055f);
        imageRect.anchorMax = new Vector2(0.975f, 0.945f);
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>(resourcePath);
        image.preserveAspect = true;
        image.color = Color.white;
        image.raycastTarget = false;
        return panel;
    }

    private static void CreateBand(Transform parent, string name, Vector2 min, Vector2 max, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static void CreateMarker(Transform parent, string name, Vector2 center, float size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = center;
        rect.anchorMax = center;
        rect.sizeDelta = new Vector2(size, size);
        rect.anchoredPosition = Vector2.zero;
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.82f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private static void CreateLine(Transform parent, string name, Vector2 from, Vector2 to, Color color, float thickness)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Vector2 parentSize = GetReferenceSize(parent);
        Vector2 fromPoint = new Vector2((from.x - 0.5f) * parentSize.x, (from.y - 0.5f) * parentSize.y);
        Vector2 toPoint = new Vector2((to.x - 0.5f) * parentSize.x, (to.y - 0.5f) * parentSize.y);
        Vector2 delta = toPoint - fromPoint;
        rect.anchoredPosition = (fromPoint + toPoint) * 0.5f;
        rect.sizeDelta = new Vector2(delta.magnitude, thickness);
        rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Outline outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.35f);
        outline.effectDistance = new Vector2(1f, -1f);
    }

    private static Vector2 GetReferenceSize(Transform parent)
    {
        RectTransform rect = parent as RectTransform;
        if (rect == null)
        {
            return DesignSize;
        }

        Vector2 parentSize = rect.parent is RectTransform parentRect
            ? GetReferenceSize(parentRect)
            : DesignSize;
        Vector2 anchorSpan = rect.anchorMax - rect.anchorMin;
        return new Vector2(
            Mathf.Max(1f, anchorSpan.x * parentSize.x + rect.sizeDelta.x),
            Mathf.Max(1f, anchorSpan.y * parentSize.y + rect.sizeDelta.y));
    }

    private static Color FlowColor(int index)
    {
        Color[] colors =
        {
            new Color(0.17f, 0.55f, 0.31f, 1f),
            new Color(0.04f, 0.49f, 0.62f, 1f),
            new Color(0.78f, 0.45f, 0.13f, 1f),
            new Color(0.04f, 0.49f, 0.62f, 1f),
            new Color(0.38f, 0.32f, 0.67f, 1f)
        };
        return colors[Mathf.Clamp(index, 0, colors.Length - 1)];
    }

    private static Color HighContrastCyan()
    {
        return new Color(0.18f, 0.86f, 1f, 1f);
    }

    private static string GetPrefabPath(string stepId)
    {
        return $"{GetTeachingScreenPrefabFolder(stepId)}/{stepId}.prefab";
    }

    private static string GetRootPrefabPath(string stepId)
    {
        return GetPrefabPath(stepId);
    }

    private static void SavePrefab(GameObject root, string path)
    {
        string folder = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        if (!string.IsNullOrWhiteSpace(folder))
        {
            EnsureFolder(folder);
        }

        string normalizedPath = path.Replace('\\', '/');
        BigDataDialogueHighlightSnapshot bigDataHighlightSnapshot = normalizedPath.StartsWith(
            Level5BigDataFolder + "/",
            System.StringComparison.Ordinal)
            ? CaptureBigDataDialogueHighlightSnapshot(normalizedPath)
            : null;
        CpsDialogueHighlightSnapshot cpsHighlightSnapshot = normalizedPath.StartsWith(
            Level4CpsFolder + "/",
            System.StringComparison.Ordinal)
            ? CaptureCpsDialogueHighlightSnapshot(normalizedPath)
            : null;
        IotDialogueHighlightSnapshot iotHighlightSnapshot = normalizedPath.StartsWith(
            Level3IotFolder + "/",
            System.StringComparison.Ordinal)
            ? CaptureIotDialogueHighlightSnapshot(normalizedPath)
            : null;

        ApplyCompactLevel3IotLayout(root, path);
        ApplyTeachingCardDetailFontHierarchy(root.transform);
        if (normalizedPath.StartsWith(Level5BigDataFolder + "/", System.StringComparison.Ordinal))
        {
            EnforceBigDataMinimumTypography(root);
            RestoreBigDataDialogueHighlightSnapshot(root, bigDataHighlightSnapshot);
        }
        if (normalizedPath.StartsWith(Level4CpsFolder + "/", System.StringComparison.Ordinal))
        {
            RestoreCpsDialogueHighlightSnapshot(root, cpsHighlightSnapshot);
        }
        if (normalizedPath.StartsWith(Level3IotFolder + "/", System.StringComparison.Ordinal))
        {
            RestoreIotDialogueHighlightSnapshot(root, iotHighlightSnapshot);
        }
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        Debug.Log($"SetupEditableTeachingScreens: Created editable teaching screen prefab {path}");
    }

    private static bool ApplyTeachingCardDetailFontHierarchy(Transform root)
    {
        if (root == null)
        {
            return false;
        }

        bool changed = false;
        TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text == null || text.name != "Detail" || text.transform.parent == null)
            {
                continue;
            }

            if (text.transform.parent.Find("Title") == null)
            {
                continue;
            }

            changed |= SetDetailTextSize(text, 26f, 22f);
        }

        return changed;
    }

    private static bool SetDetailTextSize(TMP_Text text, float targetMax, float targetMin)
    {
        if (text == null)
        {
            return false;
        }

        bool changed = !text.enableAutoSizing
            || !Mathf.Approximately(text.fontSize, targetMax)
            || !Mathf.Approximately(text.fontSizeMax, targetMax)
            || !Mathf.Approximately(text.fontSizeMin, targetMin);

        text.enableAutoSizing = true;
        text.fontSize = targetMax;
        text.fontSizeMax = targetMax;
        text.fontSizeMin = targetMin;
        return changed;
    }

    private static bool ApplyCompactLevel3IotLayout(GameObject root, string assetPath)
    {
        if (root == null || string.IsNullOrWhiteSpace(assetPath) || !assetPath.StartsWith(Level3IotFolder + "/", StringComparison.Ordinal))
        {
            return false;
        }

        bool changed = false;
        RectTransform title = FindDirectChildRect(root.transform, "Title");
        RectTransform subtitle = FindDirectChildRect(root.transform, "Subtitle");
        bool shouldExpandBody = title == null || title.anchorMin.y < 0.91f || subtitle == null || subtitle.anchorMin.y < 0.86f;

        if (title != null)
        {
            changed |= SetAnchorRect(title, new Vector2(0.04f, 0.922f), new Vector2(0.96f, 0.982f));
            TMP_Text titleText = title.GetComponent<TMP_Text>();
            changed |= SetCompactTextSize(titleText, 44f, 32f);
        }

        if (subtitle != null)
        {
            changed |= SetAnchorRect(subtitle, new Vector2(0.04f, 0.868f), new Vector2(0.96f, 0.916f));
            TMP_Text subtitleText = subtitle.GetComponent<TMP_Text>();
            changed |= SetCompactTextSize(subtitleText, 30f, 30f);
        }

        if (!shouldExpandBody)
        {
            return changed;
        }

        for (int i = 0; i < root.transform.childCount; i++)
        {
            RectTransform child = root.transform.GetChild(i) as RectTransform;
            if (child == null || IsHeaderOrBackground(child.name))
            {
                continue;
            }

            Vector2 anchorMin = child.anchorMin;
            Vector2 anchorMax = child.anchorMax;
            anchorMin.y = RemapLevel3BodyY(anchorMin.y);
            anchorMax.y = RemapLevel3BodyY(anchorMax.y);
            changed |= SetAnchorRect(child, anchorMin, anchorMax);
        }

        return changed;
    }

    private static bool HasExpandedLevel3Body(Transform root)
    {
        if (root == null)
        {
            return false;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child == null || IsHeaderOrBackground(child.name))
            {
                continue;
            }

            if (child.anchorMax.y >= 0.84f)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsHeaderOrBackground(string objectName)
    {
        return objectName == "Background"
            || objectName == "Title"
            || objectName == "Subtitle"
            || objectName == IotHighlightContainerName;
    }

    private static float RemapLevel3BodyY(float y)
    {
        const float oldBottom = 0.01f;
        const float oldTop = 0.82f;
        const float newTop = 0.862f;

        if (y <= oldBottom)
        {
            return y;
        }

        float normalized = Mathf.InverseLerp(oldBottom, oldTop, Mathf.Min(y, oldTop));
        return Mathf.Lerp(oldBottom, newTop, normalized);
    }

    private static bool SetAnchorRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        if (rect == null)
        {
            return false;
        }

        bool changed = !Approximately(rect.anchorMin, anchorMin)
            || !Approximately(rect.anchorMax, anchorMax)
            || rect.offsetMin.sqrMagnitude > 0.0001f
            || rect.offsetMax.sqrMagnitude > 0.0001f;

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return changed;
    }

    private static bool SetCompactTextSize(TMP_Text text, float targetMax, float targetMin)
    {
        if (text == null)
        {
            return false;
        }

        bool changed = !Mathf.Approximately(text.fontSize, targetMax)
            || !Mathf.Approximately(text.fontSizeMin, targetMin)
            || !Mathf.Approximately(text.fontSizeMax, targetMax)
            || !text.enableAutoSizing;

        text.enableAutoSizing = true;
        text.fontSize = targetMax;
        text.fontSizeMin = targetMin;
        text.fontSizeMax = targetMax;
        return changed;
    }

    private static bool Approximately(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) < 0.0005f && Mathf.Abs(a.y - b.y) < 0.0005f;
    }

    private static RectTransform FindDirectChildRect(Transform root, string name)
    {
        if (root == null)
        {
            return null;
        }

        for (int i = 0; i < root.childCount; i++)
        {
            RectTransform child = root.GetChild(i) as RectTransform;
            if (child != null && child.name == name)
            {
                return child;
            }
        }

        return null;
    }

    private static void MoveKnownTeachingScreenAssets()
    {
        for (int i = 0; i < MechatronicsFullScreenStepIds.Length; i++)
        {
            string stepId = MechatronicsFullScreenStepIds[i];
            MoveTeachingScreenAsset($"{LegacyLevel2PrefabFolder}/{stepId}.prefab", GetPrefabPath(stepId));
        }

        string[] iotStepIds =
        {
            "iot_overview",
            "iot_connectivity",
            "iot_connectivity_options",
            "iot_connectivity_selection",
            "iot_edge_intro",
            "iot_cloud_intro",
            "iot_edge_cloud",
            "iot_protocols_mqtt",
            "iot_protocols_rest_coap",
            "iot_protocols_mqtt_rest_comparison",
            "iot_protocols_data_security",
            "iot_cloud_pipeline",
            "iot_cloud_ingest_store",
            "iot_cloud_process_action",
            "iot_architecture_flow",
            "iot_architecture_summary",
            "iot_requirements_overview",
            "iot_requirements_checklist",
            "iot_requirements_specification",
            "iot_testing_overview",
            "iot_testing_network_quality",
            "iot_testing_resilience_security",
            "iot_system_final_intro"
        };

        for (int i = 0; i < iotStepIds.Length; i++)
        {
            string stepId = iotStepIds[i];
            MoveTeachingScreenAsset($"{RootPrefabFolder}/{stepId}.prefab", GetRootPrefabPath(stepId));
        }

        string[] iotImageNames =
        {
            "iot_edge_intro_image",
            "iot_cloud_intro_image",
            "iot_protocols_mqtt_image",
            "iot_protocols_rest_coap_image",
            "iot_protocols_data_security_image",
            "iot_cloud_pipeline_image",
            "iot_cloud_ingest_store_image",
            "iot_cloud_process_action_image",
            "iot_architecture_flow_image",
            "iot_architecture_summary_image",
            "iot_requirements_overview_image",
            "iot_testing_overview_image",
            "iot_testing_network_quality_image",
            "iot_testing_resilience_security_image"
        };

        for (int i = 0; i < iotImageNames.Length; i++)
        {
            string imageName = iotImageNames[i];
            MoveTeachingScreenAsset($"{RootPrefabFolder}/{imageName}.png", GetTeachingImageAssetPath(imageName));
        }
    }

    private static void MoveTeachingScreenAsset(string sourcePath, string targetPath)
    {
        if (sourcePath == targetPath)
        {
            return;
        }

        UnityEngine.Object targetAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(targetPath);
        if (targetAsset != null)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(sourcePath) != null)
            {
                Debug.LogWarning($"SetupEditableTeachingScreens: {targetPath} already exists; leaving {sourcePath} in place for manual review.");
            }

            return;
        }

        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(sourcePath) == null)
        {
            return;
        }

        string folder = System.IO.Path.GetDirectoryName(targetPath)?.Replace('\\', '/');
        if (!string.IsNullOrWhiteSpace(folder))
        {
            EnsureFolder(folder);
        }

        string error = AssetDatabase.MoveAsset(sourcePath, targetPath);
        if (!string.IsNullOrEmpty(error))
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: Could not move {sourcePath} to {targetPath}: {error}");
            return;
        }

        Debug.Log($"SetupEditableTeachingScreens: Moved {sourcePath} to {targetPath}.");
    }

    private static string GetTeachingScreenPrefabFolder(string stepId)
    {
        if (TryGetBigDataTeachingScreenPrefabFolder(stepId, out string bigDataFolder))
        {
            return bigDataFolder;
        }

        if (TryGetCpsTeachingScreenPrefabFolder(stepId, out string cpsFolder))
        {
            return cpsFolder;
        }

        switch (stepId)
        {
            case "sensor_signal":
            case "sensor_temperature":
            case "sensor_position":
            case "sensor_proximity":
            case "sensor_force_pressure":
            case "sensor_light":
            case "sensor_choice":
                return $"{Level2MechatronicsFolder}/sensors";

            case "actuator_types":
            case "actuator_choice":
                return $"{Level2MechatronicsFolder}/actuators";

            case "control_open_loop":
            case "control_closed_loop":
            case "pid_controller":
                return $"{Level2MechatronicsFolder}/control";

            case "signals_interface_flow":
            case "signals_interface_key_ideas":
                return $"{Level2MechatronicsFolder}/signals_interface";

            case "requirements_mechatronics":
            case "requirements_mechatronics_example":
                return $"{Level2MechatronicsFolder}/requirements";

            case "testing_mechatronics_overview":
            case "testing_step_response":
            case "testing_application":
                return $"{Level2MechatronicsFolder}/testing";

            case "iot_overview":
                return $"{Level3IotFolder}/broad_overview";

            case "iot_connectivity":
            case "iot_connectivity_options":
            case "iot_connectivity_selection":
                return $"{Level3IotFolder}/devices_connectivity";

            case "iot_edge_intro":
            case "iot_cloud_intro":
            case "iot_edge_cloud":
                return $"{Level3IotFolder}/edge_vs_cloud";

            case "iot_protocols_mqtt":
            case "iot_protocols_rest_coap":
            case "iot_protocols_mqtt_rest_comparison":
            case "iot_protocols_data_security":
                return $"{Level3IotFolder}/protocols_data_format";

            case "iot_cloud_pipeline":
            case "iot_cloud_ingest_store":
            case "iot_cloud_process_action":
                return $"{Level3IotFolder}/cloud_side";

            case "iot_architecture_flow":
            case "iot_architecture_summary":
                return $"{Level3IotFolder}/data_flow_architecture";

            case "iot_requirements_overview":
            case "iot_requirements_checklist":
            case "iot_requirements_specification":
                return $"{Level3IotFolder}/requirements";

            case "iot_testing_overview":
            case "iot_testing_network_quality":
            case "iot_testing_resilience_security":
                return $"{Level3IotFolder}/testing_system";

            case "iot_system_final_intro":
                return $"{Level3IotFolder}/final_system";

            default:
                if (!string.IsNullOrWhiteSpace(stepId) && stepId.StartsWith("iot_", StringComparison.Ordinal))
                {
                    return Level3IotFolder;
                }

                return Level2MechatronicsFolder;
        }
    }

    private static string GetTeachingImageAssetPath(string imageName)
    {
        return $"{GetTeachingImageFolder(imageName)}/{imageName}.png";
    }

    private static string GetTeachingImageResourcePath(string imageName)
    {
        string assetPath = GetTeachingImageAssetPath(imageName);
        const string resourcesPrefix = "Assets/Resources/";
        if (assetPath.StartsWith(resourcesPrefix, StringComparison.Ordinal))
        {
            assetPath = assetPath.Substring(resourcesPrefix.Length);
        }

        const string pngExtension = ".png";
        if (assetPath.EndsWith(pngExtension, StringComparison.OrdinalIgnoreCase))
        {
            assetPath = assetPath.Substring(0, assetPath.Length - pngExtension.Length);
        }

        return assetPath;
    }

    private static string GetTeachingImageFolder(string imageName)
    {
        switch (imageName)
        {
            case "iot_edge_intro_image":
            case "iot_cloud_intro_image":
                return $"{Level3IotFolder}/edge_vs_cloud";

            case "iot_protocols_mqtt_image":
            case "iot_protocols_rest_coap_image":
            case "iot_protocols_data_security_image":
                return $"{Level3IotFolder}/protocols_data_format";

            case "iot_cloud_pipeline_image":
            case "iot_cloud_ingest_store_image":
            case "iot_cloud_process_action_image":
                return $"{Level3IotFolder}/cloud_side";

            case "iot_architecture_flow_image":
            case "iot_architecture_summary_image":
                return $"{Level3IotFolder}/data_flow_architecture";

            case "iot_requirements_overview_image":
                return $"{Level3IotFolder}/requirements";

            case "iot_testing_overview_image":
            case "iot_testing_network_quality_image":
            case "iot_testing_resilience_security_image":
                return $"{Level3IotFolder}/testing_system";

            default:
                return RootPrefabFolder;
        }
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = System.IO.Path.GetFileName(folder);
        if (!string.IsNullOrWhiteSpace(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }

        AssetDatabase.CreateFolder(parent, name);
    }

    private static void ConfigureTeachingImageSprite(string assetPath)
    {
        if (string.IsNullOrWhiteSpace(assetPath))
        {
            return;
        }

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning($"SetupEditableTeachingScreens: Could not configure teaching image as sprite: {assetPath}");
            return;
        }

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }

        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            changed = true;
        }

        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }
}
#endif
