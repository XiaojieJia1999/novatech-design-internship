using System.Collections;
using System.Collections.Generic;
using GameBasedLearning.Avatar;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

public partial class ConceptTeachingPlayer : MonoBehaviour
{
    [Header("Room")]
    public string activeRoomId = "mechatronics";

    [Header("Runtime UI")]
    [Tooltip("Optional explicit Canvas for the teaching dock. Leave empty to let the player create or find one.")]
    public Canvas overlayCanvas;
    [Tooltip("Create a dedicated root Canvas for the teaching dock so it is not hidden by unrelated scene UI.")]
    public bool useDedicatedOverlayCanvas = true;
    [Tooltip("Sorting order for the dedicated teaching Canvas. Increase if the dock is hidden; decrease if it visually covers dialogue UI.")]
    public int overlayCanvasSortingOrder = 40;
    [Tooltip("Used only when no dedicated Canvas is used and no explicit Canvas is assigned.")]
    public bool createCanvasIfMissing = true;
    public bool hideOnStart = true;

    [Header("Layering")]
    [Tooltip("When the teaching dock shares a Canvas with dialogue UI, keep detected Yarn/dialogue objects above the dock.")]
    public bool keepDialogueUiAboveDock = true;
    [Tooltip("Comma-separated name/type hints used to detect dialogue UI objects in the same Canvas.")]
    public string dialogueUiHints = "dialogue,yarn,line view,options";
    [Tooltip("Resources folder used for editable full-screen teaching page prefabs. Prefab names should match TeachFullScreenStep ids. Subfolders are searched for level/submodule organization.")]
    public string editableFullScreenPrefabResourceFolder = "Training/TeachingScreens";
    [Tooltip("Optional scene-authored shell for large full-screen teaching pages. When assigned, this replaces the runtime-created large-screen panel.")]
    public ConceptTeachingFullScreenPanel sceneFullScreenPanel;
    [Tooltip("Legacy fallback only. Generate the large-screen shell in code when no scene-authored panel is available.")]
    public bool createRuntimeFullScreenPanelIfMissing = false;

    [Header("Timing")]
    public float tokenLoopSeconds = 3.2f;
    public float pulseSpeed = 3.2f;
    public float fadeSeconds = 0.2f;

    private const string RuntimeObjectName = "ConceptTeachingSystem";
    private const string DedicatedCanvasObjectName = "ConceptTeachingCanvas";
    private const string OverlayObjectName = "ConceptTeachingOverlay";
    private const string ControlsObjectName = "ConceptTeachingControls";
    private const string FullScreenTableObjectName = "ConceptTeachingFullScreenTable";
    private const string FullScreenControlsObjectName = "ConceptTeachingFullScreenControls";
    private const float FullScreenSpeakerNameFontMax = 38f;
    private const float FullScreenSpeakerNameFontMin = 24f;
    private const float FullScreenDialogueFontMax = 38f;
    private const float FullScreenDialogueFontMin = 20f;
    private static readonly Vector2 FullScreenControlsAnchorMin = new Vector2(0.8975623f, 0.8972995f);
    private static readonly Vector2 FullScreenControlsAnchorMax = new Vector2(0.965f, 0.955f);
    private static readonly Vector2 FullScreenControlsAnchoredPosition = new Vector2(-1550f, -909f);
    private static readonly Vector2 FullScreenControlsSizeDelta = new Vector2(53f, -3f);
    private static readonly Vector2 FullScreenNextButtonAnchoredPosition = new Vector2(-719f, -379f);
    private static readonly Vector2 FullScreenNextButtonSizeDelta = new Vector2(-1641.7708f, -934.14545f);
    private const string MechatronicsAutoDoorResourcePath = "Training/Teaching/mechatronics_auto_door";
    private const string MentorImageResourcePath = "Training/Teaching/mike_mentor";
    private static readonly Vector2 DockAnchorMin = new Vector2(0.04f, 0.03f);
    private static readonly Vector2 DockAnchorMax = new Vector2(0.96f, 0.46f);

    private readonly Dictionary<string, TeachingNode> nodes = new Dictionary<string, TeachingNode>();
    private readonly Dictionary<string, TeachingLine> lines = new Dictionary<string, TeachingLine>();
    private readonly List<TMP_Text> calloutTexts = new List<TMP_Text>();
    private static readonly string[] CalloutRoleLabels = { "Focus", "Terms", "Rule", "Point" };
    private readonly List<string> pulsingNodeIds = new List<string>();
    private readonly List<string> activeLineIds = new List<string>();
    private readonly List<Vector2> tokenPath = new List<Vector2>();
    private readonly List<VisualCard> visualCards = new List<VisualCard>();
    private readonly List<TeachingLine> visualLines = new List<TeachingLine>();
    private readonly List<int> pulsingCardIndices = new List<int>();
    private readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
    private readonly Dictionary<string, GameObject> editableFullScreenPrefabCache = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, GameObject> editableFullScreenPrefabStepCache = new Dictionary<string, GameObject>();
    private static readonly string[] EditableFullScreenPrefabFallbackFolders =
    {
        "Training/TeachingScreens/level2/mechatronics/sensors",
        "Training/TeachingScreens/level2/mechatronics/actuators",
        "Training/TeachingScreens/level2/mechatronics/control",
        "Training/TeachingScreens/level2/mechatronics/signals_interface",
        "Training/TeachingScreens/level2/mechatronics/requirements",
        "Training/TeachingScreens/level2/mechatronics/testing",
        "Training/TeachingScreens/level2",
        "Training/TeachingScreens/level3/iot/broad_overview",
        "Training/TeachingScreens/level3/iot/devices_connectivity",
        "Training/TeachingScreens/level3/iot/edge_vs_cloud",
        "Training/TeachingScreens/level3/iot/protocols_data_format",
        "Training/TeachingScreens/level3/iot/cloud_side",
        "Training/TeachingScreens/level3/iot/data_flow_architecture",
        "Training/TeachingScreens/level3/iot/requirements",
        "Training/TeachingScreens/level3/iot/testing_system",
        "Training/TeachingScreens/level3/iot/final_system",
        "Training/TeachingScreens/level4/cps/broad_overview",
        "Training/TeachingScreens/level4/cps/five_c_pyramid",
        "Training/TeachingScreens/level4/cps/continuous_discrete",
        "Training/TeachingScreens/level4/cps/finite_state_machines",
        "Training/TeachingScreens/level4/cps/hybrid_automata",
        "Training/TeachingScreens/level4/cps/von_neumann",
        "Training/TeachingScreens/level4/cps/numbers_overflow",
        "Training/TeachingScreens/level4/cps/interfaces",
        "Training/TeachingScreens/level4/cps/timing_timers",
        "Training/TeachingScreens/level4/cps/interrupts",
        "Training/TeachingScreens/level4/cps/reliability_safety",
        "Training/TeachingScreens/level4/cps/requirements",
        "Training/TeachingScreens/level4/cps/testing_system",
        "Training/TeachingScreens/level4/cps/final_system",
        "Training/TeachingScreens/level5/bigdata/overview",
        "Training/TeachingScreens/level5/bigdata/distributed_processing",
        "Training/TeachingScreens/level5/bigdata/databases",
        "Training/TeachingScreens/level5/bigdata/graph_databases",
        "Training/TeachingScreens/level5/bigdata/analytics_pipeline",
        "Training/TeachingScreens/level5/bigdata/analytics_tasks",
        "Training/TeachingScreens/level5/bigdata/regression_models",
        "Training/TeachingScreens/level5/bigdata/classification_models",
        "Training/TeachingScreens/level5/bigdata/kmeans",
        "Training/TeachingScreens/level5/bigdata/evaluation",
        "Training/TeachingScreens/level5/bigdata/requirements",
        "Training/TeachingScreens/level5/bigdata/final_synthesis",
        "Training/TeachingScreens/level5/bigdata",
        "Training/TeachingScreens"
    };

    private RectTransform rootRect;
    private RectTransform controlsRect;
    private RectTransform graphRect;
    private RectTransform detailLayerRect;
    private RectTransform fullScreenRootRect;
    private RectTransform fullScreenPanelRect;
    private RectTransform fullScreenVisualFrame;
    private RectTransform fullScreenTableRoot;
    private RectTransform fullScreenControlsRect;
    private CanvasGroup canvasGroup;
    private CanvasGroup controlsCanvasGroup;
    private CanvasGroup fullScreenCanvasGroup;
    private CanvasGroup fullScreenControlsCanvasGroup;
    private TMP_Text titleText;
    private TMP_Text stageText;
    private TMP_Text statusText;
    private TMP_Text calloutPanelTitleText;
    private RectTransform calloutRoot;
    private TMP_Text fullScreenTitleText;
    private TMP_Text fullScreenSubtitleText;
    private TMP_Text fullScreenSpeakerNameText;
    private TMP_Text fullScreenMentorText;
    private TMP_Text visibilityButtonText;
    private TMP_Text fullScreenToggleButtonText;
    private Button fullScreenToggleButton;
    private TMP_Text fullScreenNextButtonText;
    private Button fullScreenNextButton;
    private Image tokenImage;
    private Image visualImage;
    private Image fullScreenVisualImage;
    private Image fullScreenMentorImage;
    private TeachingFullScreenPage activeEditableFullScreenPage;
    private DialogueHighlightAuthoring activeDialogueHighlightAuthoring;
    private RectTransform activeEditableFullScreenRect;
    private Vector2 activeEditableFullScreenDesignSize;
    private Vector2 activeEditableFullScreenViewportSize;
    private bool usingSceneFullScreenPanel;
    private bool preserveSceneFullScreenPanelLayout;
    private Coroutine fadeRoutine;
    private float tokenTimer;
    private float stepTimer;
    private bool isVisible;
    private bool isBuilt;
    private bool isManuallyHidden;
    private bool isFullScreenDiagramVisible;
    private string latestFullScreenSpeaker = "Mike";
    private string latestFullScreenLine = string.Empty;
    private string latestFullScreenLineId = string.Empty;
    private string currentTeachingStepId = string.Empty;
    private int mechatronicsOverviewWhatRevealPhase;

    private readonly Color nodeDim = new Color(0.13f, 0.16f, 0.19f, 0.95f);
    private readonly Color nodeActive = new Color(0.04f, 0.49f, 0.62f, 0.98f);
    private readonly Color nodeWarm = new Color(0.78f, 0.45f, 0.13f, 0.98f);
    private readonly Color nodeGreen = new Color(0.17f, 0.55f, 0.31f, 0.98f);
    private readonly Color nodePurple = new Color(0.38f, 0.32f, 0.67f, 0.98f);
    private readonly Color lineDim = new Color(0.35f, 0.4f, 0.44f, 0.45f);
    private readonly Color lineActive = new Color(0.28f, 0.83f, 0.9f, 0.95f);

    private class TeachingNode
    {
        public string id;
        public RectTransform rect;
        public Image background;
        public TMP_Text label;
        public Vector2 position;
    }

    private class TeachingLine
    {
        public string id;
        public RectTransform rect;
        public Image image;
    }

    private class VisualCard
    {
        public RectTransform rect;
        public Image background;
        public TMP_Text label;
        public Vector2 basePosition;
        public bool floating;
    }

    private void Awake()
    {
        EnsureBuilt();

        if (hideOnStart)
        {
            HideImmediate();
        }
    }

    private void Update()
    {
        if (!isBuilt || (!isVisible && !isFullScreenDiagramVisible))
        {
            return;
        }

        float delta = Time.deltaTime;
        tokenTimer += delta;
        stepTimer += delta;

        if (isVisible)
        {
            AnimateToken();
            AnimatePulses();
        }

        AnimateDialogueHighlights();
        ApplyEditableFullScreenPrefabFit(false);
    }

    public static ConceptTeachingPlayer FindOrCreate()
    {
        ConceptTeachingPlayer player = FindExisting();
        if (player != null)
        {
            player.EnsureBuilt();
            return player;
        }

        GameObject host = new GameObject(RuntimeObjectName);
        player = host.AddComponent<ConceptTeachingPlayer>();
        player.EnsureBuilt();
        return player;
    }

    public static ConceptTeachingPlayer FindExisting()
    {
        ConceptTeachingPlayer[] players = Object.FindObjectsByType<ConceptTeachingPlayer>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        return players.Length > 0 ? players[0] : null;
    }

    public static void BeginTeachingForRoom(string roomId)
    {
        ConceptTeachingPlayer player = FindOrCreate();
        player.Begin(roomId);
    }

    public static void EndTeaching()
    {
        ConceptTeachingPlayer player = FindExisting();
        if (player != null)
        {
            player.Hide();
        }
    }

    [YarnCommand("ShowConceptTeaching")]
    public static void ShowConceptTeaching(string roomId)
    {
        BeginTeachingForRoom(roomId);
    }

    [YarnCommand("HideConceptTeaching")]
    public static void HideConceptTeaching()
    {
        EndTeaching();
    }

    [YarnCommand("TeachStep")]
    public static void TeachStep(string stepId)
    {
        ConceptTeachingPlayer player = FindOrCreate();
        player.ApplyStep(stepId);
    }

    [YarnCommand("TeachFullScreenStep")]
    public static IEnumerator TeachFullScreenStep(string stepId)
    {
        ConceptTeachingPlayer player = FindOrCreate();
        yield return player.ShowFullScreenStepRoutine(stepId);
    }

    [YarnCommand("TeachDialogueLine")]
    public static void TeachDialogueLine(string speaker, string text)
    {
        ConceptTeachingPlayer player = FindOrCreate();
        player.SetLatestFullScreenDialogueLine(string.Empty, speaker, text);
    }

    public static void SyncLatestYarnDialogueLine(string lineId, string speaker, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        ConceptTeachingPlayer player = FindExisting();
        if (player == null)
        {
            return;
        }

        player.SetLatestFullScreenDialogueLine(lineId, speaker, text);
    }

    public void Begin(string roomId)
    {
        activeRoomId = string.IsNullOrWhiteSpace(roomId) ? activeRoomId : roomId;
        EnsureBuilt();
        if (!isBuilt)
        {
            return;
        }

        isManuallyHidden = false;
        Show();
        ApplyStep(GetDefaultStepForRoom(activeRoomId));
    }

    public void PrepareHidden(string roomId)
    {
        activeRoomId = string.IsNullOrWhiteSpace(roomId) ? activeRoomId : roomId;
        EnsureBuilt();
        if (isBuilt)
        {
            HideImmediate();
        }
    }

    public void CompleteTeaching()
    {
        Hide();
    }

    public void ApplyStep(string stepId)
    {
        EnsureBuilt();
        if (!isBuilt)
        {
            return;
        }

        HideFullScreenTable();
        isManuallyHidden = false;
        Show();

        if (string.IsNullOrWhiteSpace(stepId))
        {
            stepId = "overview";
        }

        stepTimer = 0f;
        tokenTimer = 0f;
        pulsingNodeIds.Clear();
        pulsingCardIndices.Clear();
        activeLineIds.Clear();
        tokenPath.Clear();
        ResetVisuals();

        string normalizedStepId = stepId.Trim().ToLowerInvariant();
        currentTeachingStepId = normalizedStepId;
        if (IsMechatronicsOverviewWhatStep(normalizedStepId))
        {
            mechatronicsOverviewWhatRevealPhase = 0;
        }

        switch (normalizedStepId)
        {
            case "sensor_signal":
                ApplySensorSignalStep();
                break;
            case "sensor_temperature":
                ApplySensorTemperatureStep();
                break;
            case "sensor_position":
                ApplySensorPositionStep();
                break;
            case "sensor_proximity":
                ApplySensorProximityStep();
                break;
            case "sensor_force_pressure":
                ApplySensorForcePressureStep();
                break;
            case "sensor_light":
                ApplySensorLightStep();
                break;
            case "sensor_choice":
                ApplySensorChoiceStep();
                break;
            case "actuator_choice":
                ApplyActuatorChoiceStep();
                break;
            case "control_open_loop":
                ApplyOpenLoopStep();
                break;
            case "control_closed_loop":
                ApplyClosedLoopStep();
                break;
            case "pid_controller":
                ApplyPidStep();
                break;
            case "fryer_loop":
                ApplyFryerLoopStep();
                break;
            case "signals_interfacing":
                ApplySignalsInterfacingStep();
                break;
            case "requirements_mechatronics":
                ApplyRequirementsStep();
                break;
            case "testing_mechatronics":
                ApplyTestingStep();
                break;
            case "iot_overview":
                ApplyIotOverviewStep();
                break;
            case "iot_connectivity":
                ApplyIotConnectivityStep();
                break;
            case "iot_edge":
                ApplyIotEdgeStep();
                break;
            case "iot_protocols_security":
                ApplyIotProtocolsSecurityStep();
                break;
            case "iot_cloud_dashboard":
                ApplyIotCloudDashboardStep();
                break;
            case "iot_architecture":
                ApplyIotArchitectureStep();
                break;
            case "iot_requirements":
                ApplyIotRequirementsStep();
                break;
            case "iot_network_tests":
                ApplyIotNetworkTestsStep();
                break;
            case "iot_testing":
                ApplyIotTestingStep();
                break;
            case "iot_two_way_chain":
            case "iot_system_final":
                ApplyIotTwoWayChainStep();
                break;
            case "cps_overview":
                ApplyCpsOverviewStep();
                break;
            case "cps_5c":
                ApplyCps5CStep();
                break;
            case "cps_continuous_discrete":
                ApplyCpsContinuousDiscreteStep();
                break;
            case "cps_fsm":
                ApplyCpsFsmStep();
                break;
            case "cps_hybrid_hysteresis":
                ApplyCpsHybridHysteresisStep();
                break;
            case "cps_computer":
                ApplyCpsComputerStep();
                break;
            case "cps_numbers":
                ApplyCpsNumbersStep();
                break;
            case "cps_interfaces":
                ApplyCpsInterfacesStep();
                break;
            case "cps_timing_loop":
                ApplyCpsTimingLoopStep();
                break;
            case "cps_interrupts":
                ApplyCpsInterruptsStep();
                break;
            case "cps_reliability":
                ApplyCpsReliabilityStep();
                break;
            case "cps_requirements":
                ApplyCpsRequirementsStep();
                break;
            case "cps_testing":
                ApplyCpsTestingStep();
                break;
            case "cps_system_final":
                ApplyCpsSystemFinalStep();
                break;
            case "bigdata_overview":
                ApplyBigDataOverviewStep();
                break;
            case "bigdata_hadoop_spark":
                ApplyBigDataHadoopSparkStep();
                break;
            case "bigdata_databases":
                ApplyBigDataDatabasesStep();
                break;
            case "bigdata_graph":
                ApplyBigDataGraphStep();
                break;
            case "bigdata_task_types":
                ApplyBigDataTaskTypesStep();
                break;
            case "bigdata_models":
                ApplyBigDataModelsStep();
                break;
            case "bigdata_classification":
                ApplyBigDataClassificationStep();
                break;
            case "bigdata_clustering":
                ApplyBigDataClusteringStep();
                break;
            case "bigdata_pipeline":
                ApplyBigDataPipelineStep();
                break;
            case "bigdata_evaluation":
                ApplyBigDataEvaluationStep();
                break;
            case "bigdata_requirements":
                ApplyBigDataRequirementsStep();
                break;
            case "bigdata_platform":
            case "bigdata_system_final":
                ApplyBigDataPlatformStep();
                break;
            case "mechatronics_overview":
            case "mechatronics_overview_what":
            case "overview":
                ApplyMechatronicsOverviewWhatStep();
                break;
            case "mechatronics_overview_why":
                ApplyMechatronicsOverviewWhyStep();
                break;
            case "mechatronics_overview_how":
                ApplyMechatronicsOverviewHowStep();
                break;
            default:
                ApplyOverviewStep();
                break;
        }

        ApplyLineColors();
        UpdateTokenVisibility();
        AnimateToken();
    }

    private IEnumerator ShowFullScreenStepRoutine(string stepId)
    {
        EnsureBuilt();
        if (!isBuilt)
        {
            yield break;
        }

        string normalizedStepId = string.IsNullOrWhiteSpace(stepId)
            ? string.Empty
            : stepId.Trim().ToLowerInvariant();
        currentTeachingStepId = normalizedStepId;
        ClearDialogueHighlights();

        if (LoadEditableFullScreenPrefab(normalizedStepId) == null)
        {
            Debug.LogWarning($"ConceptTeachingPlayer: Missing full-screen teaching prefab for step '{normalizedStepId}'.");
            yield break;
        }

        HideTeachingDockOnlyImmediate();
        ShowFullScreenTable(normalizedStepId);
        yield break;
    }

    private void EnsureBuilt()
    {
        if (isBuilt)
        {
            return;
        }

        Canvas canvas = ResolveCanvas();
        if (canvas == null)
        {
            Debug.LogWarning("ConceptTeachingPlayer: No Canvas found for teaching overlay.");
            return;
        }

        overlayCanvas = canvas;
        rootRect = CreateRoot(canvas.transform);
        canvasGroup = rootRect.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = false;

        BuildHeader();
        BuildGraph();
        BuildFooter();
        BuildControls(canvas.transform);
        BuildFullScreenTable(canvas.transform);

        isBuilt = true;
        ResetVisuals();
    }

    private Canvas ResolveCanvas()
    {
        if (overlayCanvas != null)
        {
            ApplyOverlayCanvasSorting(overlayCanvas);
            return overlayCanvas;
        }

        if (useDedicatedOverlayCanvas)
        {
            return ResolveDedicatedOverlayCanvas();
        }

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].isRootCanvas)
            {
                return canvases[i];
            }
        }

        if (!createCanvasIfMissing)
        {
            return null;
        }

        GameObject canvasObject = new GameObject(DedicatedCanvasObjectName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        ConfigureDedicatedOverlayCanvas(canvas);

        return canvas;
    }

    private Canvas ResolveDedicatedOverlayCanvas()
    {
        Transform existing = transform.Find(DedicatedCanvasObjectName);
        GameObject canvasObject;
        if (existing != null)
        {
            canvasObject = existing.gameObject;
        }
        else
        {
            canvasObject = new GameObject(DedicatedCanvasObjectName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
        }

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        if (canvas == null)
        {
            canvas = canvasObject.AddComponent<Canvas>();
        }

        if (canvasObject.GetComponent<CanvasScaler>() == null)
        {
            canvasObject.AddComponent<CanvasScaler>();
        }

        if (canvasObject.GetComponent<GraphicRaycaster>() == null)
        {
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        ConfigureDedicatedOverlayCanvas(canvas);
        overlayCanvas = canvas;
        return canvas;
    }

    private void ConfigureDedicatedOverlayCanvas(Canvas canvas)
    {
        if (canvas == null)
        {
            return;
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = overlayCanvasSortingOrder;

        ApplyCanvasScaler(canvas);
    }

    private void ApplyOverlayCanvasSorting(Canvas canvas)
    {
        if (canvas == null || !useDedicatedOverlayCanvas)
        {
            return;
        }

        canvas.overrideSorting = true;
        canvas.sortingOrder = overlayCanvasSortingOrder;
        ApplyCanvasScaler(canvas);
    }

    private static void ApplyCanvasScaler(Canvas canvas)
    {
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null)
        {
            return;
        }

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private RectTransform CreateRoot(Transform parent)
    {
        Transform existing = parent.Find(OverlayObjectName);
        if (existing != null)
        {
            Object.Destroy(existing.gameObject);
        }

        Transform existingControls = parent.Find(ControlsObjectName);
        if (existingControls != null)
        {
            Object.Destroy(existingControls.gameObject);
        }

        GameObject root = new GameObject(OverlayObjectName, typeof(RectTransform), typeof(Image));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = DockAnchorMin;
        rect.anchorMax = DockAnchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = root.GetComponent<Image>();
        image.color = new Color(0.045f, 0.055f, 0.065f, 0.94f);
        image.raycastTarget = false;

        Outline outline = root.AddComponent<Outline>();
        outline.effectColor = new Color(0.25f, 0.78f, 0.86f, 0.45f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        return rect;
    }

    private void BuildHeader()
    {
        titleText = CreateText("Title", rootRect, new Vector2(0.03f, 0.87f), new Vector2(0.52f, 0.98f), 34, TextAlignmentOptions.Left);
        titleText.text = "Mechatronics briefing";
        titleText.color = Color.white;

        stageText = CreateText("Stage", rootRect, new Vector2(0.52f, 0.88f), new Vector2(0.84f, 0.97f), 30, TextAlignmentOptions.Right);
        stageText.text = "Measurement -> decision -> action";
        stageText.color = new Color(0.73f, 0.9f, 0.92f, 1f);
    }

    private void BuildControls(Transform parent)
    {
        controlsRect = CreateRect(ControlsObjectName, parent, new Vector2(0.865f, 0.405f), new Vector2(0.955f, 0.452f));
        PlaceTeachingLayer();

        controlsCanvasGroup = controlsRect.gameObject.AddComponent<CanvasGroup>();
        controlsCanvasGroup.interactable = true;
        controlsCanvasGroup.blocksRaycasts = true;

        Button visibilityButton = CreateButton("TeachingVisibilityButton", controlsRect, Vector2.zero, Vector2.one, "Hide", 30);
        visibilityButtonText = visibilityButton.GetComponentInChildren<TMP_Text>(true);
        visibilityButton.onClick.AddListener(ToggleManualVisibility);
    }

    private void BuildFullScreenTable(Transform parent)
    {
        if (TryBindSceneFullScreenPanel(parent))
        {
            return;
        }

        if (!createRuntimeFullScreenPanelIfMissing)
        {
            Debug.LogWarning(
                $"ConceptTeachingPlayer: No authored full-screen panel was found. " +
                "Assign ConceptTeachingFullScreenPanel in the scene or enable the legacy runtime fallback.");
            return;
        }

        Transform existing = parent.Find(FullScreenTableObjectName);
        if (existing != null)
        {
            Object.Destroy(existing.gameObject);
        }

        Transform existingControls = parent.Find(FullScreenControlsObjectName);
        if (existingControls != null)
        {
            Object.Destroy(existingControls.gameObject);
        }

        GameObject root = new GameObject(FullScreenTableObjectName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        ConceptTeachingFullScreenPanel generatedPanel = root.AddComponent<ConceptTeachingFullScreenPanel>();
        generatedPanel.preserveSceneLayout = false;
        fullScreenRootRect = root.GetComponent<RectTransform>();
        fullScreenRootRect.SetParent(parent, false);
        fullScreenRootRect.anchorMin = Vector2.zero;
        fullScreenRootRect.anchorMax = Vector2.one;
        fullScreenRootRect.offsetMin = Vector2.zero;
        fullScreenRootRect.offsetMax = Vector2.zero;
        fullScreenRootRect.SetAsLastSibling();

        Image backdrop = root.GetComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.72f);
        backdrop.raycastTarget = true;

        fullScreenCanvasGroup = root.GetComponent<CanvasGroup>();
        fullScreenCanvasGroup.interactable = false;
        fullScreenCanvasGroup.blocksRaycasts = false;

        fullScreenPanelRect = CreateRect("TablePanel", fullScreenRootRect, new Vector2(0.025f, 0.045f), new Vector2(0.975f, 0.965f));
        fullScreenPanelRect.gameObject.AddComponent<Image>();
        ProductDesignMiniGameUi.ApplyPanelStyle(fullScreenPanelRect);

        RectTransform mentorPanel = CreateRect("DialoguePanel", fullScreenPanelRect, new Vector2(0.02f, 0.04f), new Vector2(0.205f, 0.96f));
        mentorPanel.gameObject.AddComponent<Image>();
        ProductDesignMiniGameUi.ApplyRaisedSurface(mentorPanel.gameObject, ProductDesignMiniGameUi.SurfaceColor);

        fullScreenSpeakerNameText = CreateFullScreenText("SpeakerName", mentorPanel, new Vector2(0.07f, 0.925f), new Vector2(0.93f, 0.985f), 38, TextAlignmentOptions.Left);
        ConfigureFullScreenBoundedText(fullScreenSpeakerNameText, FullScreenSpeakerNameFontMax, FullScreenSpeakerNameFontMin);
        fullScreenSpeakerNameText.text = "<i>Mike</i>";

        fullScreenMentorText = CreateFullScreenText("DialogueText", mentorPanel, new Vector2(0.07f, 0.49f), new Vector2(0.93f, 0.895f), 38, TextAlignmentOptions.Left);
        ConfigureFullScreenBoundedText(fullScreenMentorText, FullScreenDialogueFontMax, FullScreenDialogueFontMin);

        fullScreenMentorImage = CreateImage("SpeakerImage", mentorPanel, new Vector2(0.06f, 0.075f), new Vector2(0.94f, 0.43f), true);
        ((RectTransform)fullScreenMentorImage.transform).anchoredPosition = new Vector2(0f, 43f);
        SetImageSprite(fullScreenMentorImage, GetMentorSpeakerSprite("Mike"));

        fullScreenTitleText = null;
        fullScreenSubtitleText = CreateFullScreenText("Subtitle", fullScreenPanelRect, new Vector2(0.23f, 0.748f), new Vector2(0.965f, 0.785f), 24, TextAlignmentOptions.Left);
        fullScreenSubtitleText.color = ProductDesignMiniGameUi.MutedTextColor;

        fullScreenVisualFrame = CreateRect("SensorExampleImageFrame", fullScreenPanelRect, new Vector2(0.23f, 0.795f), new Vector2(0.965f, 0.96f));
        fullScreenVisualFrame.gameObject.AddComponent<Image>();
        ProductDesignMiniGameUi.ApplyContentRegionStyle(fullScreenVisualFrame.gameObject);
        fullScreenVisualImage = CreateImage("SensorExampleImage", fullScreenVisualFrame, Vector2.zero, Vector2.one, true);

        fullScreenTableRoot = CreateRect("TableContent", fullScreenPanelRect, new Vector2(0.22f, 0.045f), new Vector2(0.965f, 0.935f));
        fullScreenTableRoot.gameObject.AddComponent<Image>();
        ProductDesignMiniGameUi.ApplyContentRegionStyle(fullScreenTableRoot.gameObject);

        fullScreenControlsRect = CreateRect(FullScreenControlsObjectName, parent, FullScreenControlsAnchorMin, FullScreenControlsAnchorMax);
        fullScreenControlsRect.anchoredPosition = FullScreenControlsAnchoredPosition;
        fullScreenControlsRect.sizeDelta = FullScreenControlsSizeDelta;
        fullScreenControlsRect.SetAsLastSibling();
        fullScreenControlsCanvasGroup = fullScreenControlsRect.gameObject.AddComponent<CanvasGroup>();
        fullScreenControlsCanvasGroup.interactable = false;
        fullScreenControlsCanvasGroup.blocksRaycasts = false;

        fullScreenToggleButton = CreateButton("FullScreenDiagramToggleButton", fullScreenControlsRect, Vector2.zero, Vector2.one, "Hide", 26);
        fullScreenToggleButtonText = fullScreenToggleButton.GetComponentInChildren<TMP_Text>(true);
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(fullScreenToggleButton);
        fullScreenToggleButton.onClick.AddListener(ToggleFullScreenDiagramVisibility);

        fullScreenNextButton = CreateButton(
            "NextButton",
            fullScreenPanelRect,
            Vector2.zero,
            Vector2.one,
            "Next",
            26);
        RectTransform nextButtonRect = fullScreenNextButton.GetComponent<RectTransform>();
        nextButtonRect.anchoredPosition = FullScreenNextButtonAnchoredPosition;
        nextButtonRect.sizeDelta = FullScreenNextButtonSizeDelta;
        ProductDesignMiniGameUi.ApplyCommandButtonStyle(fullScreenNextButton);
        fullScreenNextButtonText = fullScreenNextButton.GetComponentInChildren<TMP_Text>(true);
        if (fullScreenNextButtonText != null)
        {
            fullScreenNextButtonText.text = "Next";
            fullScreenNextButtonText.fontSize = 26f;
            fullScreenNextButtonText.fontSizeMax = 26f;
            fullScreenNextButtonText.fontSizeMin = 24f;
            fullScreenNextButtonText.enableAutoSizing = true;
            fullScreenNextButtonText.alignment = TextAlignmentOptions.Center;
            fullScreenNextButtonText.textWrappingMode = TextWrappingModes.NoWrap;
        }
        fullScreenNextButton.onClick.AddListener(
            EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately);
        fullScreenNextButton.transform.SetAsLastSibling();

        generatedPanel.rootRect = fullScreenRootRect;
        generatedPanel.rootCanvasGroup = fullScreenCanvasGroup;
        generatedPanel.panelRect = fullScreenPanelRect;
        generatedPanel.controlsRect = fullScreenControlsRect;
        generatedPanel.controlsCanvasGroup = fullScreenControlsCanvasGroup;
        generatedPanel.speakerNameText = fullScreenSpeakerNameText;
        generatedPanel.dialogueText = fullScreenMentorText;
        generatedPanel.speakerImage = fullScreenMentorImage;
        generatedPanel.titleText = fullScreenTitleText;
        generatedPanel.subtitleText = fullScreenSubtitleText;
        generatedPanel.visualFrame = fullScreenVisualFrame;
        generatedPanel.visualImage = fullScreenVisualImage;
        generatedPanel.tableRoot = fullScreenTableRoot;
        generatedPanel.toggleButton = fullScreenToggleButton;
        generatedPanel.toggleButtonText = fullScreenToggleButtonText;
        generatedPanel.nextButton = fullScreenNextButton;
        generatedPanel.nextButtonText = fullScreenNextButtonText;
        sceneFullScreenPanel = generatedPanel;
        usingSceneFullScreenPanel = false;
        preserveSceneFullScreenPanelLayout = false;

        root.SetActive(false);
        fullScreenControlsRect.gameObject.SetActive(false);
    }

    private bool TryBindSceneFullScreenPanel(Transform parent)
    {
        ConceptTeachingFullScreenPanel panel = sceneFullScreenPanel;
        if (panel == null && parent != null)
        {
            panel = parent.GetComponentInChildren<ConceptTeachingFullScreenPanel>(true);
        }

        if (panel == null)
        {
            panel = Object.FindFirstObjectByType<ConceptTeachingFullScreenPanel>(FindObjectsInactive.Include);
        }

        if (panel == null)
        {
            return false;
        }

        if (!panel.HasRequiredBindings(out string missing))
        {
            Debug.LogWarning($"ConceptTeachingPlayer: Authored full-screen panel '{panel.name}' is missing binding '{missing}'. Another fallback will be used if allowed.");
            return false;
        }

        sceneFullScreenPanel = panel;
        usingSceneFullScreenPanel = true;
        preserveSceneFullScreenPanelLayout = panel.preserveSceneLayout;

        fullScreenRootRect = panel.rootRect;
        fullScreenCanvasGroup = panel.rootCanvasGroup;
        fullScreenPanelRect = panel.panelRect;
        fullScreenControlsRect = panel.controlsRect;
        fullScreenControlsCanvasGroup = panel.controlsCanvasGroup;
        fullScreenSpeakerNameText = panel.speakerNameText;
        fullScreenMentorText = panel.dialogueText;
        fullScreenMentorImage = panel.speakerImage;
        fullScreenTitleText = panel.titleText;
        fullScreenSubtitleText = panel.subtitleText;
        fullScreenVisualFrame = panel.visualFrame;
        fullScreenVisualImage = panel.visualImage;
        fullScreenTableRoot = panel.tableRoot;
        fullScreenToggleButton = panel.toggleButton;
        fullScreenToggleButtonText = panel.toggleButtonText;
        fullScreenNextButton = panel.nextButton;
        fullScreenNextButtonText = panel.nextButtonText;

        if (fullScreenToggleButton != null)
        {
            fullScreenToggleButton.onClick.RemoveListener(ToggleFullScreenDiagramVisibility);
            fullScreenToggleButton.onClick.AddListener(ToggleFullScreenDiagramVisibility);
        }

        if (fullScreenNextButton != null)
        {
            fullScreenNextButton.onClick.RemoveListener(EnterToAdvanceDialogue.AdvanceCurrentDialogue);
            fullScreenNextButton.onClick.RemoveListener(EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately);
            fullScreenNextButton.onClick.AddListener(EnterToAdvanceDialogue.AdvanceCurrentDialogueImmediately);
        }

        if (fullScreenCanvasGroup != null)
        {
            fullScreenCanvasGroup.interactable = false;
            fullScreenCanvasGroup.blocksRaycasts = false;
        }

        if (fullScreenControlsCanvasGroup != null)
        {
            fullScreenControlsCanvasGroup.interactable = false;
            fullScreenControlsCanvasGroup.blocksRaycasts = false;
        }

        if (fullScreenRootRect != null)
        {
            fullScreenRootRect.gameObject.SetActive(false);
        }

        if (fullScreenControlsRect != null)
        {
            fullScreenControlsRect.gameObject.SetActive(false);
        }

        SetFullScreenToggleButtonLabel("Hide");
        return true;
    }

    private void BuildGraph()
    {
        graphRect = CreateRect("Graph", rootRect, new Vector2(0.03f, 0.18f), new Vector2(0.64f, 0.84f));

        CreateNode("property", "Physical\nproperty", new Vector2(-430f, 8f), nodeDim);
        CreateNode("sensor", "Sensor", new Vector2(-265f, 8f), nodeDim);
        CreateNode("signal", "Electrical\nsignal", new Vector2(-100f, 8f), nodeDim);
        CreateNode("controller", "Controller", new Vector2(75f, 8f), nodeDim);
        CreateNode("actuator", "Actuator", new Vector2(260f, 8f), nodeDim);
        CreateNode("output", "Output", new Vector2(430f, 8f), nodeDim);
        CreateNode("feedback", "Feedback", new Vector2(150f, -105f), nodeDim);
        CreateNode("setpoint", "Set-point", new Vector2(10f, 126f), nodeDim);

        CreateLine("property_sensor", "property", "sensor");
        CreateLine("sensor_signal", "sensor", "signal");
        CreateLine("signal_controller", "signal", "controller");
        CreateLine("setpoint_controller", "setpoint", "controller");
        CreateLine("controller_actuator", "controller", "actuator");
        CreateLine("actuator_output", "actuator", "output");
        CreateLine("output_feedback", "output", "feedback");
        CreateLine("feedback_controller", "feedback", "controller");

        GameObject token = new GameObject("SignalToken", typeof(RectTransform), typeof(Image));
        RectTransform tokenRect = token.GetComponent<RectTransform>();
        tokenRect.SetParent(graphRect, false);
        tokenRect.sizeDelta = new Vector2(34f, 34f);
        tokenImage = token.GetComponent<Image>();
        tokenImage.color = new Color(1f, 0.82f, 0.28f, 1f);
        tokenImage.raycastTarget = false;

        BuildDetailVisualLayer();
    }

    private void BuildDetailVisualLayer()
    {
        detailLayerRect = CreateRect("DetailVisualLayer", graphRect, Vector2.zero, Vector2.one);
        CreateVisualImage();

        for (int i = 0; i < 8; i++)
        {
            CreateVisualLine("DetailLine_" + (i + 1));
        }

        for (int i = 0; i < 24; i++)
        {
            CreateVisualCard("DetailCard_" + (i + 1));
        }

        detailLayerRect.gameObject.SetActive(false);
    }

    private void BuildFooter()
    {
        statusText = CreateText("Status", rootRect, new Vector2(0.03f, 0.04f), new Vector2(0.64f, 0.16f), 30, TextAlignmentOptions.Left);
        statusText.text = string.Empty;
        statusText.color = new Color(0.94f, 0.96f, 0.98f, 1f);

        calloutPanelTitleText = CreateText("LearningGuideTitle", rootRect, new Vector2(0.66f, 0.84f), new Vector2(0.97f, 0.885f), 30, TextAlignmentOptions.Left);
        calloutPanelTitleText.text = "Learning guide";
        calloutPanelTitleText.color = new Color(0.72f, 0.9f, 0.92f, 1f);

        calloutRoot = CreateRect("Callouts", rootRect, new Vector2(0.66f, 0.16f), new Vector2(0.97f, 0.84f));

        for (int i = 0; i < 4; i++)
        {
            float top = 1f - i * 0.24f;
            RectTransform box = CreateRect("Callout_" + (i + 1), calloutRoot, new Vector2(0f, top - 0.2f), new Vector2(1f, top - 0.02f));
            Image image = box.gameObject.AddComponent<Image>();
            image.color = new Color(0.09f, 0.105f, 0.12f, 0.98f);
            image.raycastTarget = false;
            Outline outline = box.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.08f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text text = CreateText("Text", box, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.88f), 30, TextAlignmentOptions.Left);
            text.color = new Color(0.88f, 0.93f, 0.94f, 1f);
            calloutTexts.Add(text);
        }
    }

    private RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private TMP_Text CreateText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, int size, TextAlignmentOptions alignment)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        int effectiveSize = Mathf.Max(30, size);
        text.fontSize = effectiveSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = 30;
        text.fontSizeMax = effectiveSize;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private TMP_Text CreateFullScreenText(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, int size, TextAlignmentOptions alignment)
    {
        TMP_Text text = CreateText(name, parent, anchorMin, anchorMax, size, alignment);
        text.fontSize = size;
        text.fontSizeMax = size;
        text.fontSizeMin = Mathf.Min(24, size);
        text.color = ProductDesignMiniGameUi.PrimaryTextColor;
        return text;
    }

    private static void ConfigureFullScreenBoundedText(TMP_Text text, float maxFontSize, float minFontSize)
    {
        if (text == null)
        {
            return;
        }

        text.enableAutoSizing = true;
        text.fontSize = maxFontSize;
        text.fontSizeMax = maxFontSize;
        text.fontSizeMin = minFontSize;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.margin = new Vector4(2f, 2f, 2f, 2f);
    }

    private static float GetFullScreenDialogueFontMax(string line)
    {
        int length = string.IsNullOrEmpty(line) ? 0 : line.Length;
        if (length >= 230)
        {
            return 27f;
        }

        if (length >= 180)
        {
            return 30f;
        }

        if (length >= 130)
        {
            return 33f;
        }

        if (length >= 90)
        {
            return 35f;
        }

        return FullScreenDialogueFontMax;
    }

    private Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, bool preserveAspect)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        image.color = Color.white;
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return image;
    }

    private void SetImageSprite(Image image, Sprite sprite)
    {
        if (image == null)
        {
            return;
        }

        if (sprite == null)
        {
            image.gameObject.SetActive(false);
            image.sprite = null;
            return;
        }

        image.sprite = sprite;
        image.color = Color.white;
        image.gameObject.SetActive(true);
    }

    private Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, string label, int fontSize = 30)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        image.color = new Color(0.16f, 0.22f, 0.25f, 0.98f);
        image.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = image.color;
        colors.highlightedColor = new Color(0.22f, 0.36f, 0.4f, 1f);
        colors.pressedColor = new Color(0.1f, 0.18f, 0.21f, 1f);
        button.colors = colors;

        TMP_Text text = CreateText("Label", rect, Vector2.zero, Vector2.one, fontSize, TextAlignmentOptions.Center);
        text.text = label;
        text.color = Color.white;

        return button;
    }

    private void CreateNode(string id, string label, Vector2 position, Color color)
    {
        GameObject go = new GameObject(id, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(graphRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(152f, 86f);
        rect.anchoredPosition = position;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.15f);
        outline.effectDistance = new Vector2(1f, -1f);

        TMP_Text text = CreateText("Label", rect, Vector2.zero, Vector2.one, 30, TextAlignmentOptions.Center);
        text.text = label;
        text.color = Color.white;

        nodes[id] = new TeachingNode
        {
            id = id,
            rect = rect,
            background = image,
            label = text,
            position = position
        };
    }

    private void CreateLine(string id, string fromNodeId, string toNodeId)
    {
        if (!nodes.TryGetValue(fromNodeId, out TeachingNode from) || !nodes.TryGetValue(toNodeId, out TeachingNode to))
        {
            return;
        }

        GameObject go = new GameObject(id, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(graphRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.SetAsFirstSibling();

        Image image = go.GetComponent<Image>();
        image.color = lineDim;
        image.raycastTarget = false;

        PositionLine(rect, from.position, to.position);
        lines[id] = new TeachingLine { id = id, rect = rect, image = image };
    }

    private void CreateVisualLine(string id)
    {
        GameObject go = new GameObject(id, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(detailLayerRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.SetAsFirstSibling();

        Image image = go.GetComponent<Image>();
        image.color = lineActive;
        image.raycastTarget = false;
        go.SetActive(false);

        visualLines.Add(new TeachingLine { id = id, rect = rect, image = image });
    }

    private void CreateVisualImage()
    {
        GameObject go = new GameObject("DetailImage", typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(detailLayerRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(420f, 236f);
        rect.anchoredPosition = Vector2.zero;
        rect.SetAsFirstSibling();

        Image image = go.GetComponent<Image>();
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.16f);
        outline.effectDistance = new Vector2(2f, -2f);

        go.SetActive(false);
        visualImage = image;
    }

    private void CreateVisualCard(string id)
    {
        GameObject go = new GameObject(id, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(detailLayerRect, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(176f, 84f);

        Image image = go.GetComponent<Image>();
        image.color = nodeActive;
        image.raycastTarget = false;

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.16f);
        outline.effectDistance = new Vector2(1f, -1f);

        TMP_Text text = CreateText("Label", rect, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f), 30, TextAlignmentOptions.Center);
        text.text = id;
        text.color = Color.white;
        text.fontSizeMin = 20;
        text.fontSizeMax = 30;
        go.SetActive(false);

        visualCards.Add(new VisualCard
        {
            rect = rect,
            background = image,
            label = text,
            basePosition = Vector2.zero
        });
    }

    private void PositionLine(RectTransform rect, Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        rect.anchoredPosition = (from + to) * 0.5f;
        rect.sizeDelta = new Vector2(delta.magnitude, 5f);
        rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    private void PlaceTeachingLayer()
    {
        if (rootRect == null || rootRect.parent == null)
        {
            return;
        }

        Transform parent = rootRect.parent;
        rootRect.SetAsLastSibling();

        if (controlsRect != null && controlsRect.parent == parent)
        {
            controlsRect.SetAsLastSibling();
        }

        if (keepDialogueUiAboveDock)
        {
            KeepDialogueUiAboveTeachingLayer(parent);
        }
    }

    private void KeepDialogueUiAboveTeachingLayer(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child == rootRect || child == controlsRect)
            {
                continue;
            }

            if (LooksLikeDialogueUi(child))
            {
                child.SetAsLastSibling();
            }
        }
    }

    private bool LooksLikeDialogueUi(Transform root)
    {
        if (root == null)
        {
            return false;
        }

        string[] hints = GetDialogueUiHints();
        if (MatchesAnyHint(root.name, hints))
        {
            return true;
        }

        MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour behaviour = behaviours[i];
            if (behaviour == null)
            {
                continue;
            }

            if (MatchesAnyHint(behaviour.GetType().Name, hints))
            {
                return true;
            }
        }

        return false;
    }

    private string[] GetDialogueUiHints()
    {
        if (string.IsNullOrWhiteSpace(dialogueUiHints))
        {
            return new[] { "dialogue", "yarn", "line view", "lineview", "options" };
        }

        string[] rawHints = dialogueUiHints.Split(',');
        List<string> normalized = new List<string>();
        for (int i = 0; i < rawHints.Length; i++)
        {
            string hint = rawHints[i].Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(hint))
            {
                normalized.Add(hint);
            }
        }

        return normalized.Count > 0 ? normalized.ToArray() : new[] { "dialogue", "yarn", "line view", "lineview", "options" };
    }

    private static bool MatchesAnyHint(string value, string[] hints)
    {
        if (string.IsNullOrEmpty(value) || hints == null)
        {
            return false;
        }

        string normalizedValue = value.ToLowerInvariant();
        for (int i = 0; i < hints.Length; i++)
        {
            if (!string.IsNullOrEmpty(hints[i]) && normalizedValue.Contains(hints[i]))
            {
                return true;
            }
        }

        return false;
    }

    private void Show()
    {
        EnsureBuilt();
        if (rootRect == null || canvasGroup == null)
        {
            return;
        }

        isVisible = true;
        rootRect.gameObject.SetActive(true);
        PlaceTeachingLayer();
        ShowControlsOnly();
        SetVisibilityButtonLabel("Hide");

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeCanvas(1f));
    }

    private void Hide()
    {
        if (rootRect == null || canvasGroup == null)
        {
            return;
        }

        HideFullScreenTable();

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
        }

        fadeRoutine = StartCoroutine(FadeCanvas(0f));
    }

    private void ToggleManualVisibility()
    {
        if (isManuallyHidden)
        {
            isManuallyHidden = false;
            Show();
        }
        else
        {
            isManuallyHidden = true;
            HideVisualOnly();
        }
    }

    private void HideVisualOnly()
    {
        HideFullScreenTable();
        isVisible = false;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (rootRect != null)
        {
            rootRect.gameObject.SetActive(false);
        }

        ShowControlsOnly();
        SetVisibilityButtonLabel("Show");
    }

    private void ShowControlsOnly()
    {
        if (controlsRect != null)
        {
            controlsRect.gameObject.SetActive(true);
            PlaceTeachingLayer();
        }

        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = 1f;
        }
    }

    private void HideTeachingDockOnlyImmediate()
    {
        isVisible = false;
        isManuallyHidden = false;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = 0f;
        }

        if (rootRect != null)
        {
            rootRect.gameObject.SetActive(false);
        }

        if (controlsRect != null)
        {
            controlsRect.gameObject.SetActive(false);
        }

        SetVisibilityButtonLabel("Hide");
    }

    private void ToggleFullScreenDiagramVisibility()
    {
        if (isFullScreenDiagramVisible)
        {
            SetFullScreenDiagramVisible(false);
        }
        else
        {
            SetFullScreenDiagramVisible(true);
        }
    }

    private void SetVisibilityButtonLabel(string label)
    {
        if (visibilityButtonText != null)
        {
            visibilityButtonText.text = label;
        }
    }

    private void HideImmediate()
    {
        HideFullScreenTable();
        isVisible = false;
        isManuallyHidden = false;

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = 0f;
        }

        if (rootRect != null)
        {
            rootRect.gameObject.SetActive(false);
        }

        if (controlsRect != null)
        {
            controlsRect.gameObject.SetActive(false);
        }

        SetVisibilityButtonLabel("Hide");
    }

    private void ShowFullScreenTable(string stepId)
    {
        if (fullScreenRootRect == null || fullScreenCanvasGroup == null)
        {
            return;
        }

        PopulateFullScreenPage(stepId);
        SetFullScreenControlsVisible(true);
        SetFullScreenDiagramVisible(true);
    }

    private void HideFullScreenTable()
    {
        ClearDialogueHighlights();
        isFullScreenDiagramVisible = false;
        activeEditableFullScreenPage = null;
        activeDialogueHighlightAuthoring = null;
        activeEditableFullScreenRect = null;
        activeEditableFullScreenDesignSize = Vector2.zero;
        activeEditableFullScreenViewportSize = Vector2.zero;

        if (fullScreenCanvasGroup != null)
        {
            fullScreenCanvasGroup.interactable = false;
            fullScreenCanvasGroup.blocksRaycasts = false;
        }

        if (fullScreenRootRect != null)
        {
            fullScreenRootRect.gameObject.SetActive(false);
        }

        SetFullScreenControlsVisible(false);
    }

    private void SetFullScreenDiagramVisible(bool visible)
    {
        if (!visible)
        {
            ClearDialogueHighlights();
        }

        isFullScreenDiagramVisible = visible;

        if (fullScreenCanvasGroup != null)
        {
            fullScreenCanvasGroup.interactable = visible;
            fullScreenCanvasGroup.blocksRaycasts = visible;
        }

        if (fullScreenRootRect != null)
        {
            fullScreenRootRect.gameObject.SetActive(visible);
            if (visible)
            {
                fullScreenRootRect.SetAsLastSibling();
                ApplyEditableFullScreenPrefabFit(true);
            }
        }

        if (fullScreenControlsRect != null)
        {
            fullScreenControlsRect.SetAsLastSibling();
        }

        SetFullScreenToggleButtonLabel(visible ? "Hide" : "Show");
    }

    private void SetFullScreenControlsVisible(bool visible)
    {
        if (fullScreenControlsRect != null)
        {
            fullScreenControlsRect.gameObject.SetActive(visible);
            if (visible)
            {
                fullScreenControlsRect.SetAsLastSibling();
            }
        }

        if (fullScreenControlsCanvasGroup != null)
        {
            fullScreenControlsCanvasGroup.interactable = visible;
            fullScreenControlsCanvasGroup.blocksRaycasts = visible;
        }
    }

    private void SetFullScreenToggleButtonLabel(string label)
    {
        if (fullScreenToggleButtonText != null)
        {
            fullScreenToggleButtonText.text = label;
        }
    }

    private void SetLatestFullScreenDialogueLine(string lineId, string speaker, string text)
    {
        latestFullScreenLineId = string.IsNullOrWhiteSpace(lineId) ? string.Empty : lineId.Trim();
        latestFullScreenSpeaker = string.IsNullOrWhiteSpace(speaker) ? "Mike" : speaker.Trim();
        latestFullScreenLine = string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();

        if (isBuilt)
        {
            RefreshFullScreenDialoguePanel();
            UpdateDialogueDrivenDockVisual(latestFullScreenLine);
            UpdateDialogueHighlights(latestFullScreenLineId, latestFullScreenSpeaker);
        }
    }

    private void UpdateDialogueDrivenDockVisual(string line)
    {
        if (!isBuilt || !IsMechatronicsOverviewWhatStep(currentTeachingStepId))
        {
            return;
        }

        int nextPhase = GetMechatronicsOverviewWhatRevealPhase(line);
        if (nextPhase <= mechatronicsOverviewWhatRevealPhase)
        {
            return;
        }

        mechatronicsOverviewWhatRevealPhase = nextPhase;
        ShowMechatronicsOverviewVisual(mechatronicsOverviewWhatRevealPhase);
    }

    private int GetMechatronicsOverviewWhatRevealPhase(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return mechatronicsOverviewWhatRevealPhase;
        }

        string normalized = line.Trim().ToLowerInvariant();
        if (normalized.Contains("actuators act")
            || normalized.Contains("sensor, controller, and actuator"))
        {
            return 3;
        }

        if (normalized.Contains("controller decides"))
        {
            return 2;
        }

        if (normalized.Contains("sensors measure"))
        {
            return 1;
        }

        return mechatronicsOverviewWhatRevealPhase;
    }

    private static bool IsMechatronicsOverviewWhatStep(string stepId)
    {
        switch ((stepId ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "overview":
            case "mechatronics_overview":
            case "mechatronics_overview_what":
                return true;
            default:
                return false;
        }
    }

    private void RefreshFullScreenDialoguePanel()
    {
        bool playerSpeaker = IsPlayerSpeaker(latestFullScreenSpeaker);
        string speakerName = playerSpeaker
            ? PlayerAvatarProfile.PlayerDisplayName
            : (string.IsNullOrWhiteSpace(latestFullScreenSpeaker) ? "Mike" : latestFullScreenSpeaker.Trim());

        if (fullScreenSpeakerNameText != null)
        {
            ConfigureFullScreenBoundedText(fullScreenSpeakerNameText, FullScreenSpeakerNameFontMax, FullScreenSpeakerNameFontMin);
            fullScreenSpeakerNameText.text = "<i>" + speakerName + "</i>";
        }

        Sprite speakerSprite = playerSpeaker ? GetSelectedPlayerBigAvatarSprite() : GetMentorSpeakerSprite(speakerName);

        if (fullScreenMentorText != null)
        {
            string line = string.IsNullOrWhiteSpace(latestFullScreenLine)
                ? string.Empty
                : latestFullScreenLine;
            ConfigureFullScreenBoundedText(fullScreenMentorText, GetFullScreenDialogueFontMax(line), FullScreenDialogueFontMin);
            fullScreenMentorText.text = line;

            if (activeEditableFullScreenPage != null)
            {
                activeEditableFullScreenPage.ApplyDialogueContext(speakerName, line, speakerSprite);
            }
        }

        if (playerSpeaker)
        {
            SetImageSprite(fullScreenMentorImage, speakerSprite);
        }
        else
        {
            SetImageSprite(fullScreenMentorImage, speakerSprite);
        }
    }

    private bool IsPlayerSpeaker(string speaker)
    {
        if (string.IsNullOrWhiteSpace(speaker))
        {
            return false;
        }

        string normalized = speaker.Trim().ToLowerInvariant();
        return normalized == "you"
            || normalized == "player"
            || normalized == "intern"
            || normalized == "internengineer";
    }

    private Sprite GetSelectedPlayerBigAvatarSprite()
    {
        return PlayerBigAvatarApplier.LoadSprite("Big_" + PlayerAvatarProfile.SelectedAvatarId);
    }

    private Sprite GetMentorSpeakerSprite(string speakerName)
    {
        Sprite sceneSprite = FindSpeakerSpriteInScene(speakerName);
        if (sceneSprite != null)
        {
            return sceneSprite;
        }

        string normalized = NormalizeSpeakerResourceName(speakerName);
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            string[] resourceCandidates =
            {
                "Training/Teaching/" + normalized + "_mentor",
                "Training/Teaching/" + normalized,
                "Avatars/NPCs/Npc_" + speakerName,
                "Avatars/NPCs/Npc_" + normalized
            };

            for (int i = 0; i < resourceCandidates.Length; i++)
            {
                Sprite sprite = GetOrCreateSprite(resourceCandidates[i]);
                if (sprite != null)
                {
                    return sprite;
                }
            }
        }

        return GetOrCreateSprite(MentorImageResourcePath);
    }

    private static Sprite FindSpeakerSpriteInScene(string speakerName)
    {
        string normalizedSpeaker = NormalizeSpeakerResourceName(speakerName);
        if (string.IsNullOrWhiteSpace(normalizedSpeaker))
        {
            return null;
        }

        SpriteRenderer[] spriteRenderers = Object.FindObjectsByType<SpriteRenderer>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            SpriteRenderer renderer = spriteRenderers[i];
            if (renderer != null
                && renderer.sprite != null
                && NormalizeSpeakerResourceName(renderer.gameObject.name) == normalizedSpeaker)
            {
                return renderer.sprite;
            }
        }

        Image[] images = Object.FindObjectsByType<Image>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image != null
                && image.sprite != null
                && NormalizeSpeakerResourceName(image.gameObject.name) == normalizedSpeaker)
            {
                return image.sprite;
            }
        }

        return null;
    }

    private static string NormalizeSpeakerResourceName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
    }

    private void PopulateFullScreenPage(string stepId)
    {
        ClearDialogueHighlights();
        PrepareFullScreenPrefabLayout();
        activeEditableFullScreenPage = null;
        activeDialogueHighlightAuthoring = null;
        activeEditableFullScreenRect = null;
        activeEditableFullScreenDesignSize = Vector2.zero;
        activeEditableFullScreenViewportSize = Vector2.zero;
        ClearChildren(fullScreenTableRoot);

        if (!TryPopulateEditableFullScreenPage(stepId))
        {
            Debug.LogWarning($"ConceptTeachingPlayer: Missing editable full-screen teaching prefab for step '{stepId}'. Create a Resources prefab with the same name before using this teaching screen.");
        }
    }

    private bool TryPopulateEditableFullScreenPage(string stepId)
    {
        if (fullScreenTableRoot == null || string.IsNullOrWhiteSpace(stepId))
        {
            return false;
        }

        GameObject prefab = LoadEditableFullScreenPrefab(stepId);
        if (prefab == null)
        {
            return false;
        }

        GameObject instance = Instantiate(prefab, fullScreenTableRoot);
        instance.name = prefab.name;

        if (fullScreenVisualFrame != null)
        {
            fullScreenVisualFrame.gameObject.SetActive(false);
        }

        fullScreenTableRoot.gameObject.SetActive(true);

        RectTransform rect = instance.GetComponent<RectTransform>();
        if (rect == null)
        {
            rect = instance.AddComponent<RectTransform>();
        }

        activeEditableFullScreenPage = instance.GetComponent<TeachingFullScreenPage>();
        if (activeEditableFullScreenPage == null)
        {
            activeEditableFullScreenPage = instance.GetComponentInChildren<TeachingFullScreenPage>(true);
        }
        activeDialogueHighlightAuthoring = instance.GetComponent<DialogueHighlightAuthoring>();
        if (activeDialogueHighlightAuthoring == null)
        {
            activeDialogueHighlightAuthoring = instance.GetComponentInChildren<DialogueHighlightAuthoring>(true);
        }
        activeEditableFullScreenRect = rect;

        if (activeEditableFullScreenPage == null || activeEditableFullScreenPage.hideBuiltInSubtitle)
        {
            if (fullScreenSubtitleText != null)
            {
                fullScreenSubtitleText.gameObject.SetActive(false);
            }

            if (CanApplyRuntimeFullScreenLayout())
            {
                SetRectAnchors(fullScreenTableRoot, new Vector2(0.22f, 0.045f), new Vector2(0.965f, 0.935f));
            }
        }

        Canvas.ForceUpdateCanvases();
        ApplyEditableFullScreenPrefabFit(true);
        RefreshFullScreenDialoguePanel();
        return true;
    }

    private void ApplyEditableFullScreenPrefabFit(bool force)
    {
        if (activeEditableFullScreenRect == null || fullScreenTableRoot == null)
        {
            return;
        }

        bool useUniformScale = activeEditableFullScreenPage == null || activeEditableFullScreenPage.useUniformRuntimeScale;
        if (!useUniformScale)
        {
            activeEditableFullScreenRect.anchorMin = Vector2.zero;
            activeEditableFullScreenRect.anchorMax = Vector2.one;
            activeEditableFullScreenRect.offsetMin = Vector2.zero;
            activeEditableFullScreenRect.offsetMax = Vector2.zero;
            activeEditableFullScreenRect.localScale = Vector3.one;
            return;
        }

        Vector2 viewportSize = fullScreenTableRoot.rect.size;
        if (viewportSize.x <= 1f || viewportSize.y <= 1f)
        {
            return;
        }

        Vector2 designSize = GetEditableFullScreenDesignSize(activeEditableFullScreenRect, activeEditableFullScreenPage);
        if (!force
            && Approximately(viewportSize, activeEditableFullScreenViewportSize)
            && Approximately(designSize, activeEditableFullScreenDesignSize))
        {
            return;
        }

        activeEditableFullScreenViewportSize = viewportSize;
        activeEditableFullScreenDesignSize = designSize;

        float scale = Mathf.Min(viewportSize.x / designSize.x, viewportSize.y / designSize.y);
        activeEditableFullScreenRect.anchorMin = new Vector2(0.5f, 0.5f);
        activeEditableFullScreenRect.anchorMax = new Vector2(0.5f, 0.5f);
        activeEditableFullScreenRect.pivot = new Vector2(0.5f, 0.5f);
        activeEditableFullScreenRect.sizeDelta = designSize;
        activeEditableFullScreenRect.anchoredPosition = Vector2.zero;
        activeEditableFullScreenRect.localScale = new Vector3(scale, scale, 1f);
    }

    private static Vector2 GetEditableFullScreenDesignSize(RectTransform rect, TeachingFullScreenPage page)
    {
        Vector2 designSize = page != null ? page.designSize : Vector2.zero;
        if (designSize.x <= 1f || designSize.y <= 1f)
        {
            designSize = rect.sizeDelta;
        }

        if (designSize.x <= 1f || designSize.y <= 1f)
        {
            designSize = new Vector2(1360f, 884f);
        }

        return designSize;
    }

    private static bool Approximately(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) < 0.5f && Mathf.Abs(a.y - b.y) < 0.5f;
    }

    private GameObject LoadEditableFullScreenPrefab(string stepId)
    {
        string folder = string.IsNullOrWhiteSpace(editableFullScreenPrefabResourceFolder)
            ? "Training/TeachingScreens"
            : editableFullScreenPrefabResourceFolder.Trim().Trim('/');
        string trimmedStepId = stepId.Trim();

        foreach (string candidateFolder in GetEditableFullScreenPrefabFolders(folder))
        {
            string resourcePath = candidateFolder + "/" + trimmedStepId;
            if (editableFullScreenPrefabCache.TryGetValue(resourcePath, out GameObject cachedPrefab))
            {
                return cachedPrefab;
            }

            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab != null)
            {
                editableFullScreenPrefabCache[resourcePath] = prefab;
                return prefab;
            }
        }

        foreach (string candidateFolder in GetEditableFullScreenPrefabFolders(folder))
        {
            GameObject nestedPrefab = LoadEditableFullScreenPrefabFromSubfolders(candidateFolder, trimmedStepId);
            if (nestedPrefab != null)
            {
                return nestedPrefab;
            }
        }

        return null;
    }

    private static IEnumerable<string> GetEditableFullScreenPrefabFolders(string configuredFolder)
    {
        const string defaultFolder = "Training/TeachingScreens";
        List<string> folders = new List<string>();

        AddUniqueFolder(folders, configuredFolder);
        for (int i = 0; i < EditableFullScreenPrefabFallbackFolders.Length; i++)
        {
            AddUniqueFolder(folders, EditableFullScreenPrefabFallbackFolders[i]);
        }

        AddUniqueFolder(folders, defaultFolder);
        return folders;
    }

    private GameObject LoadEditableFullScreenPrefabFromSubfolders(string folder, string stepId)
    {
        string cacheKey = folder + "::" + stepId;
        if (editableFullScreenPrefabStepCache.TryGetValue(cacheKey, out GameObject cachedPrefab))
        {
            return cachedPrefab;
        }

        GameObject[] prefabs = Resources.LoadAll<GameObject>(folder);
        for (int i = 0; i < prefabs.Length; i++)
        {
            GameObject prefab = prefabs[i];
            if (prefab == null)
            {
                continue;
            }

            TeachingFullScreenPage page = prefab.GetComponent<TeachingFullScreenPage>();
            bool stepMatchesPage = page != null && page.stepId == stepId;
            if (prefab.name == stepId || stepMatchesPage)
            {
                editableFullScreenPrefabStepCache[cacheKey] = prefab;
                return prefab;
            }
        }

        editableFullScreenPrefabStepCache[cacheKey] = null;
        return null;
    }

    private static void AddUniqueFolder(List<string> folders, string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        string trimmedFolder = folder.Trim().Trim('/');
        if (!folders.Contains(trimmedFolder))
        {
            folders.Add(trimmedFolder);
        }
    }

    private void PrepareFullScreenPrefabLayout()
    {
        activeEditableFullScreenPage = null;
        activeDialogueHighlightAuthoring = null;
        activeEditableFullScreenRect = null;
        activeEditableFullScreenDesignSize = Vector2.zero;
        activeEditableFullScreenViewportSize = Vector2.zero;

        if (fullScreenTitleText != null)
        {
            fullScreenTitleText.text = string.Empty;
            fullScreenTitleText.gameObject.SetActive(false);
        }

        if (fullScreenVisualFrame != null)
        {
            fullScreenVisualFrame.gameObject.SetActive(false);
        }

        if (fullScreenVisualImage != null)
        {
            fullScreenVisualImage.sprite = null;
        }

        if (fullScreenSubtitleText != null)
        {
            fullScreenSubtitleText.text = string.Empty;
            fullScreenSubtitleText.gameObject.SetActive(false);
        }

        if (fullScreenTableRoot != null)
        {
            fullScreenTableRoot.gameObject.SetActive(true);
            if (CanApplyRuntimeFullScreenLayout())
            {
                SetRectAnchors(
                    fullScreenTableRoot,
                    new Vector2(0.22f, 0.045f),
                    new Vector2(0.965f, 0.935f));
            }
        }
    }

    private bool CanApplyRuntimeFullScreenLayout()
    {
        return !usingSceneFullScreenPanel || !preserveSceneFullScreenPanelLayout;
    }

    private void SetRectAnchors(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void ClearChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (Application.isPlaying)
            {
                Object.Destroy(child.gameObject);
            }
            else
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }

    private IEnumerator FadeCanvas(float targetAlpha)
    {
        float startAlpha = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < fadeSeconds)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / Mathf.Max(0.01f, fadeSeconds));
            canvasGroup.alpha = alpha;
            if (controlsCanvasGroup != null)
            {
                controlsCanvasGroup.alpha = alpha;
            }
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
        if (controlsCanvasGroup != null)
        {
            controlsCanvasGroup.alpha = targetAlpha;
        }

        if (targetAlpha <= 0.01f)
        {
            isVisible = false;
            rootRect.gameObject.SetActive(false);
            if (controlsRect != null)
            {
                controlsRect.gameObject.SetActive(false);
            }
        }
        else
        {
            isVisible = true;
        }
    }

    private void ResetVisuals()
    {
        ResetMechatronicsLabels();
        SetGuideVisible(true);
        SetPipelineVisible(true);
        HideDetailVisuals();

        foreach (TeachingNode node in nodes.Values)
        {
            node.background.color = nodeDim;
            node.rect.localScale = Vector3.one;
        }

        foreach (TeachingLine line in lines.Values)
        {
            line.image.color = lineDim;
            Vector2 size = line.rect.sizeDelta;
            line.rect.sizeDelta = new Vector2(size.x, 5f);
        }

        for (int i = 0; i < calloutTexts.Count; i++)
        {
            calloutTexts[i].text = string.Empty;
        }
    }

    private void SetGuideVisible(bool visible)
    {
        if (calloutRoot != null)
        {
            calloutRoot.gameObject.SetActive(visible);
        }

        if (calloutPanelTitleText != null)
        {
            calloutPanelTitleText.gameObject.SetActive(visible);
        }

        if (graphRect != null)
        {
            graphRect.anchorMin = new Vector2(0.03f, 0.18f);
            graphRect.anchorMax = new Vector2(visible ? 0.64f : 0.97f, 0.84f);
            graphRect.offsetMin = Vector2.zero;
            graphRect.offsetMax = Vector2.zero;
        }

        if (statusText != null)
        {
            RectTransform statusRect = (RectTransform)statusText.transform;
            statusRect.anchorMin = new Vector2(0.03f, 0.04f);
            statusRect.anchorMax = new Vector2(visible ? 0.64f : 0.97f, 0.16f);
            statusRect.offsetMin = Vector2.zero;
            statusRect.offsetMax = Vector2.zero;
        }
    }

    private void SetPipelineVisible(bool visible)
    {
        foreach (TeachingNode node in nodes.Values)
        {
            if (node?.rect != null)
            {
                node.rect.gameObject.SetActive(visible);
            }
        }

        foreach (TeachingLine line in lines.Values)
        {
            if (line?.rect != null)
            {
                line.rect.gameObject.SetActive(visible);
            }
        }

        if (tokenImage != null)
        {
            tokenImage.gameObject.SetActive(visible);
        }
    }

    private void HideDetailVisuals()
    {
        if (detailLayerRect != null)
        {
            detailLayerRect.gameObject.SetActive(false);
        }

        if (visualImage != null)
        {
            visualImage.gameObject.SetActive(false);
            visualImage.sprite = null;
            visualImage.color = Color.white;
        }

        for (int i = 0; i < visualCards.Count; i++)
        {
            VisualCard card = visualCards[i];
            if (card?.rect == null)
            {
                continue;
            }

            card.rect.gameObject.SetActive(false);
            card.rect.localScale = Vector3.one;
            card.rect.anchoredPosition = card.basePosition;
            card.floating = false;
        }

        for (int i = 0; i < visualLines.Count; i++)
        {
            if (visualLines[i]?.rect != null)
            {
                visualLines[i].rect.gameObject.SetActive(false);
            }
        }

        pulsingCardIndices.Clear();
    }

    private void ShowDetailVisuals()
    {
        SetPipelineVisible(false);
        tokenPath.Clear();

        if (detailLayerRect != null)
        {
            detailLayerRect.gameObject.SetActive(true);
        }

        if (tokenImage != null)
        {
            tokenImage.enabled = false;
        }
    }

    private void ResetMechatronicsLabels()
    {
        SetNodeLabel("property", "Physical\nproperty");
        SetNodeLabel("sensor", "Sensor");
        SetNodeLabel("signal", "Electrical\nsignal");
        SetNodeLabel("controller", "Controller");
        SetNodeLabel("actuator", "Actuator");
        SetNodeLabel("output", "Output");
        SetNodeLabel("feedback", "Feedback");
        SetNodeLabel("setpoint", "Set-point");
    }

    private string GetDefaultStepForRoom(string roomId)
    {
        switch ((roomId ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "iot":
                return "iot_overview";
            case "cps":
                return "cps_overview";
            case "big_data":
            case "bigdata":
                return "bigdata_overview";
            case "mechatronics":
            default:
                return "mechatronics_overview";
        }
    }

    private void SetPipelineLabels(
        string property,
        string sensor,
        string signal,
        string controller,
        string actuator,
        string output,
        string feedback,
        string setpoint)
    {
        SetNodeLabel("property", property);
        SetNodeLabel("sensor", sensor);
        SetNodeLabel("signal", signal);
        SetNodeLabel("controller", controller);
        SetNodeLabel("actuator", actuator);
        SetNodeLabel("output", output);
        SetNodeLabel("feedback", feedback);
        SetNodeLabel("setpoint", setpoint);
    }

    private void ShowSensorSignalVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Property", "What changes", "Sensor role", "Signal example");
        SetSensorTableRow(0, 72f, "Temperature", "Heat level", "Thermocouple\nRTD\nThermistor", "Voltage /\nresistance", nodeWarm, true);
        SetSensorTableRow(1, 0f, "Position", "Angle or\nlinear travel", "Encoder\nPotentiometer\nLVDT", "Pulses /\nanalog value", nodeActive, true);
        SetSensorTableRow(2, -72f, "Force / light /\ndistance / speed", "Physical effect", "Choose sensor\nfor property", "Electrical\nreading", nodeGreen);
    }

    private void ShowSensorChoiceVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Criterion", "Question", "Why it matters", "Tradeoff");
        SetSensorTableRow(0, 96f, "Range", "What minimum\nand maximum\nmust it survive?", "Avoid saturation\nor damage", "Wide range can\nlose sensitivity", nodeActive, true);
        SetSensorTableRow(1, 42f, "Accuracy", "How close to\ntruth?", "Trust the\nmeasurement", "Costs calibration\nand money", nodeGreen, true);
        SetSensorTableRow(2, -12f, "Resolution", "Smallest change\nto detect?", "See tiny\nchanges", "Noise may hide\nsmall steps", nodePurple);
        SetSensorTableRow(3, -66f, "Response time", "How fast must\nit react?", "Moving systems\nneed speed", "Fast readings can\nbe noisy", nodeWarm);
        SetSensorTableRow(4, -120f, "Cost", "Budget and\nmaintenance?", "Design must be\npractical", "Cheapest can fail\nthe requirement", nodeGreen);
    }

    private void ShowTemperatureSensorTableVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Type", "How it works", "Strength", "Watch out");
        SetSensorTableRow(0, 72f, "Thermocouple", "Two metals create\nsmall voltage", "Very wide range;\nrugged", "Less accurate;\nneeds reference", nodeWarm, true);
        SetSensorTableRow(1, 0f, "Resistance\ntemperature\ndetector", "Metal resistance\nchanges with\ntemperature", "Accurate;\nstable", "Slower;\nhigher cost", nodeGreen, true);
        SetSensorTableRow(2, -72f, "Thermistor", "Semiconductor\nresistance changes", "Cheap;\nsensitive", "Narrower range;\nnonlinear", nodeActive);
    }

    private void ShowPositionSensorTableVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Type", "Measures", "Strength", "Good fit");
        SetSensorTableRow(0, 72f, "Encoder", "Rotation or\nlinear pulses", "Digital;\ngood for motion", "Motor angle,\nspeed, robot joints", nodeActive, true);
        SetSensorTableRow(1, 0f, "Potentiometer", "Position as\nvariable resistance", "Simple;\nlow cost", "Knobs, pedals,\nshort travel", nodeWarm);
        SetSensorTableRow(2, -72f, "Linear variable\ndifferential\ntransformer", "Linear displacement\nby induction", "Non-contact;\nprecise", "Industrial stroke,\nprecision motion", nodeGreen, true);
    }

    private void ShowProximitySensorTableVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Type", "Detects", "Strength", "Limit");
        SetSensorTableRow(0, 96f, "Inductive", "Metal objects", "Rugged;\nfactory friendly", "Short range;\nmetal only", nodeActive, true);
        SetSensorTableRow(1, 42f, "Capacitive", "Objects, liquid,\nnon-metal", "Can sense through\nsome materials", "Moisture and setup\ncan affect it", nodeGreen);
        SetSensorTableRow(2, -12f, "Ultrasonic", "Distance by\necho time", "Works on many\nsurfaces", "Slower;\nsoft/angled targets", nodePurple, true);
        SetSensorTableRow(3, -66f, "Infrared", "Reflected or\nbroken light", "Fast;\nlow cost", "Dirt and ambient\nlight matter", nodeWarm);
    }

    private void ShowForcePressureSensorTableVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Type", "Measures", "Strength", "Good fit");
        SetSensorTableRow(0, 72f, "Load cell", "Force or weight\nas strain", "Calibrated;\nreliable", "Scales, presses,\nforce tests", nodeGreen, true);
        SetSensorTableRow(1, 0f, "Strain gauge", "Tiny deformation\nof a surface", "Small;\nflexible mounting", "Beams, frames,\nstress sensing", nodeActive);
        SetSensorTableRow(2, -72f, "Pressure\ntransducer", "Fluid or gas\npressure", "Direct pressure\nsignal", "Hydraulics,\npneumatics, tanks", nodeWarm, true);
    }

    private void ShowLightSensorTableVisual()
    {
        ShowDetailVisuals();
        SetSensorTableHeader("Type", "Measures", "Strength", "Limit / use");
        SetSensorTableRow(0, 72f, "Photodiode", "Light intensity\nas current", "Fast;\nprecise", "Needs circuit;\noptical counting", nodeActive, true);
        SetSensorTableRow(1, 0f, "Light dependent\nresistor", "Brightness by\nresistance", "Cheap;\nsimple", "Slow;\nnot precise", nodeWarm);
        SetSensorTableRow(2, -72f, "Phototransistor", "Light with\namplified output", "More sensitive\nthan photodiode", "Slower;\npresence sensing", nodeGreen, true);
    }

    private void SetSensorTableHeader(string first, string second, string third, string fourth)
    {
        SetVisualCard(0, $"<b>{first}</b>", new Vector2(-525f, 140f), new Vector2(220f, 52f), nodeDim);
        SetVisualCard(1, $"<b>{second}</b>", new Vector2(-230f, 140f), new Vector2(300f, 52f), nodeDim);
        SetVisualCard(2, $"<b>{third}</b>", new Vector2(95f, 140f), new Vector2(300f, 52f), nodeDim);
        SetVisualCard(3, $"<b>{fourth}</b>", new Vector2(425f, 140f), new Vector2(320f, 52f), nodeDim);
    }

    private void SetSensorTableRow(int rowIndex, float y, string first, string second, string third, string fourth, Color color, bool pulse = false)
    {
        int startIndex = 4 + rowIndex * 4;
        SetVisualCard(startIndex, first, new Vector2(-525f, y), new Vector2(220f, 50f), color, pulse);
        SetVisualCard(startIndex + 1, second, new Vector2(-230f, y), new Vector2(300f, 50f), WithAlpha(color, 0.86f));
        SetVisualCard(startIndex + 2, third, new Vector2(95f, y), new Vector2(300f, 50f), WithAlpha(color, 0.76f));
        SetVisualCard(startIndex + 3, fourth, new Vector2(425f, y), new Vector2(320f, 50f), WithAlpha(color, 0.68f));
    }

    private void ShowActuatorChoiceVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Control\nsignal", new Vector2(-380f, 35f), new Vector2(170f, 84f), nodeGreen, true);
        SetVisualCard(1, "Electric\nmotor", new Vector2(-120f, 120f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Pneumatic\ncylinder", new Vector2(-120f, 20f), new Vector2(210f, 72f), nodeWarm, true);
        SetVisualCard(3, "Hydraulic\ncylinder", new Vector2(-120f, -80f), new Vector2(210f, 72f), nodePurple, true);
        SetVisualCard(4, "Force /\ntorque", new Vector2(155f, 90f), new Vector2(170f, 72f), nodeGreen);
        SetVisualCard(5, "Speed /\nprecision", new Vector2(155f, -10f), new Vector2(190f, 72f), nodeActive);
        SetVisualCard(6, "Best\naction", new Vector2(380f, 35f), new Vector2(180f, 88f), nodeWarm, true, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 1, 4, WithAlpha(lineActive, 0.75f), 5f);
        SetVisualLine(4, 2, 5, WithAlpha(lineActive, 0.75f), 5f);
        SetVisualLine(5, 3, 6, lineActive, 8f);
    }

    private void ShowSignalInterfaceVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Analog\nsensor", new Vector2(-380f, 75f), new Vector2(180f, 78f), nodeGreen, true);
        SetVisualCard(1, "Signal\nconditioning", new Vector2(-135f, 75f), new Vector2(220f, 78f), nodeWarm, true);
        SetVisualCard(2, "ADC", new Vector2(115f, 75f), new Vector2(140f, 78f), nodeActive, true, true);
        SetVisualCard(3, "Digital\ncontroller", new Vector2(350f, 75f), new Vector2(210f, 78f), nodePurple, true);
        SetVisualCard(4, "Sampling\nrate", new Vector2(-250f, -85f), new Vector2(190f, 72f), nodeActive);
        SetVisualCard(5, "Resolution", new Vector2(0f, -85f), new Vector2(190f, 72f), nodeGreen);
        SetVisualCard(6, "Power\ndriver", new Vector2(250f, -85f), new Vector2(190f, 72f), nodeWarm);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);
        SetVisualLine(3, 2, 4, WithAlpha(lineActive, 0.6f), 5f);
        SetVisualLine(4, 2, 5, WithAlpha(lineActive, 0.6f), 5f);
        SetVisualLine(5, 3, 6, WithAlpha(lineActive, 0.75f), 5f);
    }

    private void ShowRequirementVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Vague\nneed", new Vector2(-380f, 35f), new Vector2(170f, 86f), nodeWarm, true);
        SetVisualCard(1, "Quantity", new Vector2(-140f, 105f), new Vector2(170f, 70f), nodeGreen, true);
        SetVisualCard(2, "Range", new Vector2(-140f, 15f), new Vector2(170f, 70f), nodeActive, true);
        SetVisualCard(3, "Tolerance", new Vector2(-140f, -75f), new Vector2(170f, 70f), nodePurple, true);
        SetVisualCard(4, "Response\ntime", new Vector2(115f, 60f), new Vector2(190f, 76f), nodeActive);
        SetVisualCard(5, "Operating\ncondition", new Vector2(115f, -45f), new Vector2(210f, 76f), nodeGreen);
        SetVisualCard(6, "Testable\nrequirement", new Vector2(380f, 35f), new Vector2(220f, 92f), nodePurple, true, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 2, 4, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(4, 3, 5, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(5, 4, 6, lineActive, 8f);
        SetVisualLine(6, 5, 6, lineActive, 8f);
    }

    private void ShowTestingVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Requirement", new Vector2(-390f, 75f), new Vector2(190f, 78f), nodeGreen, true);
        SetVisualCard(1, "Test\nmethod", new Vector2(-155f, 75f), new Vector2(170f, 78f), nodeActive, true);
        SetVisualCard(2, "Metric", new Vector2(70f, 75f), new Vector2(150f, 78f), nodeWarm, true);
        SetVisualCard(3, "Pass /\nfail", new Vector2(295f, 75f), new Vector2(170f, 78f), nodePurple, true, true);
        SetVisualCard(4, "Calibrate", new Vector2(-275f, -85f), new Vector2(170f, 72f), nodeActive);
        SetVisualCard(5, "Repeat", new Vector2(-55f, -85f), new Vector2(170f, 72f), nodeGreen);
        SetVisualCard(6, "Step\nresponse", new Vector2(165f, -85f), new Vector2(190f, 72f), nodeWarm);
        SetVisualCard(7, "Disturbance", new Vector2(385f, -85f), new Vector2(190f, 72f), nodePurple);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);
        SetVisualLine(3, 1, 4, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(4, 1, 5, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(5, 1, 6, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(6, 1, 7, WithAlpha(lineActive, 0.55f), 5f);
    }

    private void ShowControlLoopVisual(bool closedLoop)
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Target", new Vector2(-330f, 45f), new Vector2(168f, 82f), nodeGreen, true);
        SetVisualCard(1, "Controller", new Vector2(-95f, 45f), new Vector2(184f, 88f), nodePurple, true);
        SetVisualCard(2, "Actuator", new Vector2(145f, 45f), new Vector2(168f, 82f), nodeWarm, true);
        SetVisualCard(3, "Output", new Vector2(350f, 45f), new Vector2(168f, 82f), nodeActive);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);

        if (closedLoop)
        {
            SetVisualCard(4, "Sensor\nfeedback", new Vector2(130f, -105f), new Vector2(210f, 84f), nodeGreen, true, true);
            SetVisualCard(5, "Compare\nerror", new Vector2(-115f, -105f), new Vector2(210f, 84f), nodePurple, true);
            SetVisualLine(3, 3, 4, WithAlpha(lineActive, 0.8f), 6f);
            SetVisualLine(4, 4, 5, WithAlpha(lineActive, 0.8f), 6f);
            SetVisualLine(5, 5, 1, WithAlpha(lineActive, 0.8f), 6f);
        }
        else
        {
            SetVisualCard(4, "No output\ncheck", new Vector2(125f, -105f), new Vector2(210f, 84f), WithAlpha(nodeDim, 0.95f));
            SetVisualCard(5, "Disturbance\ncan drift", new Vector2(350f, -105f), new Vector2(210f, 84f), WithAlpha(nodeWarm, 0.85f), true);
            SetVisualLine(3, 3, 5, WithAlpha(nodeWarm, 0.65f), 5f);
        }
    }

    private void ShowPidVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Error", new Vector2(-360f, 25f), new Vector2(150f, 82f), nodeGreen, true);
        SetVisualCard(1, "P\nnow", new Vector2(-145f, 95f), new Vector2(150f, 74f), nodeActive, true);
        SetVisualCard(2, "I\nhistory", new Vector2(-145f, -15f), new Vector2(150f, 74f), nodePurple, true);
        SetVisualCard(3, "D\ntrend", new Vector2(-145f, -125f), new Vector2(150f, 74f), nodeWarm, true);
        SetVisualCard(4, "Control\ncommand", new Vector2(135f, 25f), new Vector2(200f, 92f), nodePurple, true, true);
        SetVisualCard(5, "Actuator", new Vector2(365f, 25f), new Vector2(170f, 82f), nodeWarm, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 1, 4, lineActive, 6f);
        SetVisualLine(4, 2, 4, lineActive, 6f);
        SetVisualLine(5, 3, 4, lineActive, 6f);
        SetVisualLine(6, 4, 5, lineActive, 8f);
    }

    private void ShowIotChainVisual(bool twoWay)
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Sensor", new Vector2(-395f, 75f), new Vector2(150f, 78f), nodeGreen, true);
        SetVisualCard(1, "Device", new Vector2(-220f, 75f), new Vector2(150f, 78f), nodeActive, true);
        SetVisualCard(2, "Edge", new Vector2(-40f, 75f), new Vector2(150f, 78f), nodeWarm, true, true);
        SetVisualCard(3, "Network", new Vector2(145f, 75f), new Vector2(164f, 78f), nodePurple, true);
        SetVisualCard(4, "Cloud", new Vector2(330f, 75f), new Vector2(150f, 78f), nodeActive, true, true);
        SetVisualCard(5, "Dashboard", new Vector2(330f, -75f), new Vector2(190f, 78f), nodeGreen);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 2, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, lineActive, 6f);
        SetVisualLine(4, 4, 5, WithAlpha(lineActive, 0.7f), 5f);

        if (twoWay)
        {
            SetVisualCard(6, "Command", new Vector2(45f, -75f), new Vector2(180f, 78f), nodeWarm, true);
            SetVisualCard(7, "Actuator", new Vector2(-220f, -75f), new Vector2(180f, 78f), nodePurple, true);
            SetVisualLine(5, 5, 6, WithAlpha(nodeWarm, 0.85f), 7f);
            SetVisualLine(6, 6, 7, WithAlpha(nodeWarm, 0.85f), 7f);
            SetVisualLine(7, 7, 0, WithAlpha(nodeWarm, 0.65f), 5f);
        }
    }

    private void ShowEdgeVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Raw\ndata", new Vector2(-360f, 25f), new Vector2(150f, 82f), nodeGreen, true);
        SetVisualCard(1, "Edge\nfilter", new Vector2(-120f, 25f), new Vector2(190f, 96f), nodeWarm, true, true);
        SetVisualCard(2, "Summary", new Vector2(120f, 80f), new Vector2(170f, 78f), nodeActive);
        SetVisualCard(3, "Privacy", new Vector2(120f, -30f), new Vector2(170f, 78f), nodePurple);
        SetVisualCard(4, "Offline\ncontrol", new Vector2(345f, 25f), new Vector2(190f, 96f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 8f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 1, 3, lineActive, 6f);
        SetVisualLine(3, 1, 4, lineActive, 7f);
    }

    private void ShowNetworkTestVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "IoT\nlink", new Vector2(0f, 15f), new Vector2(170f, 92f), nodePurple, true, true);
        SetVisualCard(1, "Connect", new Vector2(-330f, 110f), new Vector2(158f, 72f), nodeActive, true);
        SetVisualCard(2, "Latency", new Vector2(-330f, -75f), new Vector2(158f, 72f), nodeWarm, true);
        SetVisualCard(3, "Integrity", new Vector2(0f, 130f), new Vector2(170f, 72f), nodeGreen, true);
        SetVisualCard(4, "Failover", new Vector2(0f, -115f), new Vector2(170f, 72f), nodeActive, true);
        SetVisualCard(5, "Load", new Vector2(330f, 110f), new Vector2(158f, 72f), nodeWarm, true);
        SetVisualCard(6, "Security", new Vector2(330f, -75f), new Vector2(158f, 72f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 0, 5, lineActive, 5f);
        SetVisualLine(5, 0, 6, lineActive, 5f);
    }

    private void ShowCpsPyramidVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "V\nConfigure", new Vector2(0f, 132f), new Vector2(250f, 58f), nodeWarm, true);
        SetVisualCard(1, "IV\nCognition", new Vector2(0f, 70f), new Vector2(340f, 58f), nodePurple, true);
        SetVisualCard(2, "III\nCyber twin", new Vector2(0f, 8f), new Vector2(430f, 58f), nodeActive, true);
        SetVisualCard(3, "II\nData to info", new Vector2(0f, -54f), new Vector2(520f, 58f), nodeGreen, true);
        SetVisualCard(4, "I\nSmart connection", new Vector2(0f, -116f), new Vector2(610f, 58f), nodeDim);
        SetVisualLine(0, 4, 3, WithAlpha(lineActive, 0.5f), 5f);
        SetVisualLine(1, 3, 2, WithAlpha(lineActive, 0.5f), 5f);
        SetVisualLine(2, 2, 1, WithAlpha(lineActive, 0.5f), 5f);
        SetVisualLine(3, 1, 0, WithAlpha(lineActive, 0.5f), 5f);
    }

    private void ShowFsmVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "State A\nRed", new Vector2(-270f, 90f), new Vector2(180f, 82f), nodeGreen, true);
        SetVisualCard(1, "State B\nRed+Y", new Vector2(235f, 90f), new Vector2(190f, 82f), nodeActive, true);
        SetVisualCard(2, "State C\nGreen", new Vector2(235f, -95f), new Vector2(190f, 82f), nodeWarm, true);
        SetVisualCard(3, "State D\nYellow", new Vector2(-270f, -95f), new Vector2(190f, 82f), nodePurple, true);
        SetVisualCard(4, "Input\ntransition", new Vector2(-20f, 0f), new Vector2(220f, 84f), nodeActive, true, true);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);
        SetVisualLine(3, 3, 0, lineActive, 7f);
        SetVisualLine(4, 4, 0, WithAlpha(lineActive, 0.45f), 4f);
        SetVisualLine(5, 4, 1, WithAlpha(lineActive, 0.45f), 4f);
        SetVisualLine(6, 4, 2, WithAlpha(lineActive, 0.45f), 4f);
        SetVisualLine(7, 4, 3, WithAlpha(lineActive, 0.45f), 4f);
    }

    private void ShowTimingVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Timer\nclock", new Vector2(-360f, 60f), new Vector2(170f, 82f), nodeWarm, true, true);
        SetVisualCard(1, "Sample", new Vector2(-130f, 60f), new Vector2(150f, 76f), nodeActive, true);
        SetVisualCard(2, "Controller", new Vector2(90f, 60f), new Vector2(190f, 82f), nodePurple, true);
        SetVisualCard(3, "Output\ncompare", new Vector2(330f, 60f), new Vector2(190f, 82f), nodeGreen, true);
        SetVisualCard(4, "PWM\nactuation", new Vector2(190f, -105f), new Vector2(220f, 82f), nodeWarm, true);
        SetVisualCard(5, "Physical\nresponse", new Vector2(-105f, -105f), new Vector2(220f, 82f), nodeActive);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);
        SetVisualLine(3, 3, 4, lineActive, 7f);
        SetVisualLine(4, 4, 5, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(5, 5, 1, WithAlpha(lineActive, 0.75f), 6f);
    }

    private void ShowAnalyticsTaskVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Question", new Vector2(-380f, 20f), new Vector2(160f, 82f), nodeGreen, true);
        SetVisualCard(1, "Regression\nnumber", new Vector2(-120f, 100f), new Vector2(210f, 76f), nodeActive, true);
        SetVisualCard(2, "Classify\nlabel", new Vector2(-120f, 0f), new Vector2(210f, 76f), nodeWarm, true);
        SetVisualCard(3, "Cluster\ngroups", new Vector2(-120f, -100f), new Vector2(210f, 76f), nodePurple, true);
        SetVisualCard(4, "Model\nchoice", new Vector2(185f, 20f), new Vector2(210f, 88f), nodeActive, true, true);
        SetVisualCard(5, "Evidence", new Vector2(405f, 20f), new Vector2(160f, 82f), nodeGreen);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 1, 4, lineActive, 6f);
        SetVisualLine(4, 2, 4, lineActive, 6f);
        SetVisualLine(5, 3, 4, lineActive, 6f);
        SetVisualLine(6, 4, 5, lineActive, 8f);
    }

    private void ShowAnalyticsPipelineVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Collect", new Vector2(-390f, 80f), new Vector2(140f, 72f), nodeGreen, true);
        SetVisualCard(1, "Clean", new Vector2(-230f, 80f), new Vector2(140f, 72f), nodeWarm, true);
        SetVisualCard(2, "Store", new Vector2(-70f, 80f), new Vector2(140f, 72f), nodeActive);
        SetVisualCard(3, "Features", new Vector2(90f, 80f), new Vector2(150f, 72f), nodePurple);
        SetVisualCard(4, "Train", new Vector2(260f, 80f), new Vector2(140f, 72f), nodeActive, true);
        SetVisualCard(5, "Evaluate", new Vector2(260f, -75f), new Vector2(170f, 72f), nodeGreen, true);
        SetVisualCard(6, "Deploy", new Vector2(40f, -75f), new Vector2(150f, 72f), nodeWarm);
        SetVisualCard(7, "Monitor", new Vector2(-190f, -75f), new Vector2(170f, 72f), nodePurple, true, true);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 2, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, lineActive, 6f);
        SetVisualLine(4, 4, 5, lineActive, 6f);
        SetVisualLine(5, 5, 6, lineActive, 6f);
        SetVisualLine(6, 6, 7, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(7, 7, 1, WithAlpha(lineActive, 0.75f), 5f);
    }

    private void ShowBigDataPlatformVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Sources", new Vector2(-390f, 50f), new Vector2(150f, 78f), nodeGreen, true);
        SetVisualCard(1, "HDFS\nblocks", new Vector2(-185f, 105f), new Vector2(170f, 74f), nodeActive, true);
        SetVisualCard(2, "Replica", new Vector2(-185f, -55f), new Vector2(170f, 74f), nodeActive);
        SetVisualCard(3, "Spark\nworker", new Vector2(60f, 105f), new Vector2(180f, 74f), nodeWarm, true, true);
        SetVisualCard(4, "MapReduce\nworker", new Vector2(60f, -55f), new Vector2(220f, 74f), nodePurple, true);
        SetVisualCard(5, "Model", new Vector2(300f, 50f), new Vector2(150f, 78f), nodeActive, true);
        SetVisualCard(6, "Dashboard", new Vector2(430f, -90f), new Vector2(170f, 74f), nodeGreen);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 0, 2, lineActive, 6f);
        SetVisualLine(2, 1, 3, lineActive, 6f);
        SetVisualLine(3, 2, 4, lineActive, 6f);
        SetVisualLine(4, 3, 5, lineActive, 7f);
        SetVisualLine(5, 4, 5, lineActive, 7f);
        SetVisualLine(6, 5, 6, WithAlpha(lineActive, 0.75f), 6f);
    }

    private void ShowMechatronicsOverviewVisual(int revealPhase)
    {
        ShowDetailVisuals();
        int clampedPhase = Mathf.Clamp(revealPhase, 0, 3);

        SetVisualCard(0, "<b>Flow</b>", new Vector2(-430f, 124f), new Vector2(230f, 54f), nodeDim);
        SetVisualCard(1, "SENSE", new Vector2(-430f, 42f), new Vector2(230f, 76f), nodeActive, true);
        SetVisualCard(2, "DECIDE", new Vector2(-430f, -44f), new Vector2(230f, 76f), nodePurple, true, true);
        SetVisualCard(3, "ACT", new Vector2(-430f, -130f), new Vector2(230f, 76f), nodeWarm, true);
        SetVisualLine(0, 1, 2, WithAlpha(lineActive, 0.72f), 6f);
        SetVisualLine(1, 2, 3, WithAlpha(lineActive, 0.72f), 6f);

        if (clampedPhase >= 1)
        {
            SetVisualCard(4, "<b>System part + working</b>", new Vector2(150f, 124f), new Vector2(790f, 54f), nodeDim);
            SetVisualCard(
                5,
                "<b>Sensor + electronics</b>\nMeasures temperature, pressure, position, or light and converts it into an electrical signal.",
                new Vector2(150f, 42f),
                new Vector2(790f, 76f),
                nodeGreen,
                true);
            SetVisualLine(2, 1, 5, WithAlpha(lineActive, 0.68f), 5f);
        }

        if (clampedPhase >= 2)
        {
            SetVisualCard(
                6,
                "<b>Controller + control logic</b>\nProcesses sensor signals, compares them with desired values, and chooses the required action.",
                new Vector2(150f, -44f),
                new Vector2(790f, 76f),
                nodeActive,
                true);
            SetVisualLine(3, 2, 6, WithAlpha(lineActive, 0.68f), 5f);
        }

        if (clampedPhase >= 3)
        {
            SetVisualCard(
                7,
                "<b>Actuator + mechanical parts</b>\nConverts the controller command into motion, force, position, heat, opening, or switching.",
                new Vector2(150f, -130f),
                new Vector2(790f, 76f),
                nodeWarm,
                true);
            SetVisualLine(4, 3, 7, WithAlpha(lineActive, 0.68f), 5f);
        }

        if (statusText != null)
        {
            statusText.text = clampedPhase switch
            {
                1 => "Sense: sensors and electronics turn physical conditions into electrical signals.",
                2 => "Decide: the controller compares signals with goals and chooses the next action.",
                3 => "Act: actuators turn controller commands into physical action.",
                _ => "First, identify the flow: sense, decide, then act."
            };
        }
    }

    private void ShowMechatronicsIndustryWhyVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "<b>Without integration</b>", new Vector2(-470f, 115f), new Vector2(310f, 58f), nodeDim);
        SetVisualCard(1, "<b>Mechatronic system</b>", new Vector2(-70f, 115f), new Vector2(330f, 58f), nodeActive, true);
        SetVisualCard(2, "<b>Industry 4.0 value</b>", new Vector2(360f, 115f), new Vector2(350f, 58f), nodeWarm, true);
        SetVisualCard(3, "Separate parts", new Vector2(-470f, 28f), new Vector2(310f, 78f), WithAlpha(nodeDim, 0.95f));
        SetVisualCard(4, "Sensor + controller + actuator work as one loop", new Vector2(-70f, 28f), new Vector2(330f, 78f), nodeGreen, true);
        SetVisualCard(5, "Automation reacts without waiting for manual checks", new Vector2(360f, 28f), new Vector2(350f, 78f), nodeGreen);
        SetVisualCard(6, "Little live data", new Vector2(-470f, -70f), new Vector2(310f, 78f), WithAlpha(nodeDim, 0.95f));
        SetVisualCard(7, "Measurements become decisions and records", new Vector2(-70f, -70f), new Vector2(330f, 78f), nodePurple, true);
        SetVisualCard(8, "Monitoring, improvement, and smart production", new Vector2(360f, -70f), new Vector2(350f, 78f), nodeActive, true, true);
        SetVisualLine(0, 3, 4, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(1, 4, 5, WithAlpha(lineActive, 0.8f), 6f);
        SetVisualLine(2, 6, 7, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(3, 7, 8, WithAlpha(lineActive, 0.8f), 6f);
    }

    private void ShowMechatronicsAutoDoorVisual()
    {
        ShowDetailVisuals();
        SetVisualImage(MechatronicsAutoDoorResourcePath, new Vector2(310f, -8f), new Vector2(500f, 282f), Color.white);
        SetVisualCard(0, "<b>Flow</b>", new Vector2(-520f, 120f), new Vector2(185f, 54f), nodeDim);
        SetVisualCard(1, "<b>Door example</b>", new Vector2(-250f, 120f), new Vector2(300f, 54f), nodeDim);
        SetVisualCard(2, "SENSE", new Vector2(-520f, 45f), new Vector2(185f, 66f), nodeActive, true);
        SetVisualCard(3, "Sensor detects a person.", new Vector2(-250f, 45f), new Vector2(300f, 66f), nodeGreen);
        SetVisualCard(4, "DECIDE", new Vector2(-520f, -30f), new Vector2(185f, 66f), nodePurple, true, true);
        SetVisualCard(5, "Controller sends open command.", new Vector2(-250f, -30f), new Vector2(300f, 66f), nodeActive);
        SetVisualCard(6, "ACT", new Vector2(-520f, -105f), new Vector2(185f, 66f), nodeWarm, true);
        SetVisualCard(7, "Motor opens the door.", new Vector2(-250f, -105f), new Vector2(300f, 66f), nodeWarm);
        SetVisualLine(0, 2, 4, WithAlpha(lineActive, 0.9f), 7f);
        SetVisualLine(1, 4, 6, WithAlpha(lineActive, 0.9f), 7f);
    }

    private void ShowIotConnectivityVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "IoT device\nsensor + CPU\n+ network", new Vector2(-390f, 35f), new Vector2(190f, 92f), nodeGreen, true);
        SetVisualCard(1, "Wi-Fi /\nEthernet\nhigh data", new Vector2(-145f, 115f), new Vector2(190f, 76f), nodeActive, true);
        SetVisualCard(2, "Cellular\n4G/5G\nfarther", new Vector2(-145f, 20f), new Vector2(190f, 76f), nodePurple, true);
        SetVisualCard(3, "LoRa /\nNB-IoT\nlow power", new Vector2(-145f, -75f), new Vector2(190f, 76f), nodeWarm, true);
        SetVisualCard(4, "Zigbee /\nBluetooth\nshort range", new Vector2(95f, -75f), new Vector2(200f, 76f), nodeActive);
        SetVisualCard(5, "Choose by\nrange", new Vector2(330f, 115f), new Vector2(180f, 72f), nodeGreen);
        SetVisualCard(6, "data rate\npower", new Vector2(330f, 20f), new Vector2(180f, 72f), nodeWarm, true, true);
        SetVisualCard(7, "cost", new Vector2(330f, -75f), new Vector2(180f, 72f), nodePurple);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 3, 6, WithAlpha(lineActive, 0.75f), 6f);
    }

    private void ShowIotProtocolSecurityVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Device\nmessage", new Vector2(-390f, 65f), new Vector2(170f, 82f), nodeGreen, true);
        SetVisualCard(1, "MQTT\npublish /\nsubscribe", new Vector2(-150f, 100f), new Vector2(210f, 86f), nodeActive, true, true);
        SetVisualCard(2, "HTTP / REST\nCoAP", new Vector2(-150f, -35f), new Vector2(210f, 78f), nodePurple);
        SetVisualCard(3, "JSON\npayload", new Vector2(95f, 65f), new Vector2(160f, 78f), nodeWarm, true);
        SetVisualCard(4, "QoS\ndelivery", new Vector2(295f, 125f), new Vector2(160f, 72f), nodeActive);
        SetVisualCard(5, "TLS\nencryption", new Vector2(295f, 25f), new Vector2(170f, 72f), nodeGreen, true);
        SetVisualCard(6, "Device\nauth", new Vector2(295f, -75f), new Vector2(170f, 72f), nodePurple, true);
        SetVisualCard(7, "Firmware\nupdates", new Vector2(485f, -25f), new Vector2(170f, 72f), nodeWarm);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 3, lineActive, 7f);
        SetVisualLine(2, 3, 4, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(3, 3, 5, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(4, 3, 6, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(5, 6, 7, WithAlpha(lineActive, 0.55f), 5f);
    }

    private void ShowIotCloudServiceVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Device data", new Vector2(-390f, 65f), new Vector2(170f, 78f), nodeGreen, true);
        SetVisualCard(1, "IoT hub\ningests", new Vector2(-160f, 65f), new Vector2(180f, 78f), nodeActive, true);
        SetVisualCard(2, "Database /\ndata lake", new Vector2(70f, 105f), new Vector2(190f, 78f), nodePurple);
        SetVisualCard(3, "Rules /\nanalytics /\nML", new Vector2(70f, -25f), new Vector2(190f, 84f), nodeWarm, true);
        SetVisualCard(4, "Dashboard", new Vector2(330f, 105f), new Vector2(170f, 78f), nodeGreen, true);
        SetVisualCard(5, "Alerts", new Vector2(330f, -25f), new Vector2(170f, 78f), nodeActive);
        SetVisualCard(6, "Command\nback", new Vector2(85f, -135f), new Vector2(190f, 72f), nodeWarm, true, true);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 1, 3, lineActive, 6f);
        SetVisualLine(3, 2, 4, lineActive, 6f);
        SetVisualLine(4, 3, 5, lineActive, 6f);
        SetVisualLine(5, 5, 6, WithAlpha(nodeWarm, 0.85f), 7f);
        SetVisualLine(6, 6, 0, WithAlpha(nodeWarm, 0.55f), 5f);
    }

    private void ShowIotRequirementVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Need:\nsend data", new Vector2(-390f, 35f), new Vector2(170f, 82f), nodeWarm, true);
        SetVisualCard(1, "Report every\n10 s", new Vector2(-135f, 115f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Deliver within\n2 s", new Vector2(-135f, 20f), new Vector2(190f, 72f), nodeGreen, true);
        SetVisualCard(3, "99.9%\nuptime", new Vector2(-135f, -75f), new Vector2(190f, 72f), nodePurple);
        SetVisualCard(4, "Encrypted", new Vector2(120f, 115f), new Vector2(170f, 72f), nodeGreen);
        SetVisualCard(5, "Battery\nlife", new Vector2(120f, 20f), new Vector2(170f, 72f), nodeWarm);
        SetVisualCard(6, "Offline\nbuffer", new Vector2(120f, -75f), new Vector2(170f, 72f), nodeActive, true);
        SetVisualCard(7, "Verifiable\nIoT promise", new Vector2(385f, 20f), new Vector2(210f, 88f), nodePurple, true, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 2, 7, WithAlpha(lineActive, 0.8f), 7f);
        SetVisualLine(4, 4, 7, WithAlpha(lineActive, 0.65f), 6f);
        SetVisualLine(5, 6, 7, WithAlpha(lineActive, 0.65f), 6f);
    }

    private void ShowCpsSamplingVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Continuous\nanalog world", new Vector2(-390f, 65f), new Vector2(190f, 86f), nodeGreen, true);
        SetVisualCard(1, "Regular\nsampling", new Vector2(-145f, 65f), new Vector2(180f, 78f), nodeActive, true, true);
        SetVisualCard(2, "ADC", new Vector2(65f, 65f), new Vector2(130f, 78f), nodeWarm, true);
        SetVisualCard(3, "Quantized\nnumbers", new Vector2(275f, 65f), new Vector2(190f, 78f), nodePurple, true);
        SetVisualCard(4, "Clock ticks", new Vector2(-145f, -95f), new Vector2(180f, 72f), nodeActive);
        SetVisualCard(5, "Nyquist\n>= 2x fastest", new Vector2(95f, -95f), new Vector2(220f, 76f), nodeGreen, true);
        SetVisualCard(6, "Aliasing\nif too slow", new Vector2(360f, -95f), new Vector2(190f, 76f), nodeWarm);
        SetVisualLine(0, 0, 1, lineActive, 8f);
        SetVisualLine(1, 1, 2, lineActive, 8f);
        SetVisualLine(2, 2, 3, lineActive, 8f);
        SetVisualLine(3, 1, 4, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(4, 1, 5, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(5, 5, 6, WithAlpha(nodeWarm, 0.75f), 6f);
    }

    private void ShowHybridHysteresisVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Wait mode\nT rises", new Vector2(-310f, 95f), new Vector2(190f, 78f), nodeActive, true);
        SetVisualCard(1, "Cool mode\nT falls", new Vector2(235f, 95f), new Vector2(190f, 78f), nodeGreen, true);
        SetVisualCard(2, "Switch to\nCool > 25 C", new Vector2(-40f, 140f), new Vector2(220f, 72f), nodeWarm, true);
        SetVisualCard(3, "Switch to\nWait < 20 C", new Vector2(-40f, 35f), new Vector2(220f, 72f), nodePurple, true);
        SetVisualCard(4, "Hysteresis\ngap", new Vector2(-40f, -70f), new Vector2(200f, 78f), nodeWarm, true, true);
        SetVisualCard(5, "No fast\nchatter", new Vector2(260f, -90f), new Vector2(190f, 78f), nodeGreen);
        SetVisualCard(6, "Reset map\non mode entry", new Vector2(-330f, -90f), new Vector2(220f, 78f), nodePurple);
        SetVisualLine(0, 0, 2, lineActive, 6f);
        SetVisualLine(1, 2, 1, lineActive, 7f);
        SetVisualLine(2, 1, 3, lineActive, 6f);
        SetVisualLine(3, 3, 0, lineActive, 7f);
        SetVisualLine(4, 2, 4, WithAlpha(nodeWarm, 0.8f), 6f);
        SetVisualLine(5, 3, 4, WithAlpha(nodeWarm, 0.8f), 6f);
        SetVisualLine(6, 4, 5, WithAlpha(lineActive, 0.7f), 5f);
    }

    private void ShowVonNeumannVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "CPU\nCU + ALU", new Vector2(-300f, 95f), new Vector2(190f, 82f), nodePurple, true, true);
        SetVisualCard(1, "Memory\nprogram + data", new Vector2(0f, 95f), new Vector2(220f, 82f), nodeActive, true);
        SetVisualCard(2, "Input /\nOutput", new Vector2(300f, 95f), new Vector2(190f, 82f), nodeGreen, true);
        SetVisualCard(3, "Bus", new Vector2(0f, -15f), new Vector2(150f, 58f), nodeWarm, true);
        SetVisualCard(4, "Fetch", new Vector2(-185f, -115f), new Vector2(150f, 70f), nodeActive);
        SetVisualCard(5, "Execute", new Vector2(0f, -115f), new Vector2(160f, 70f), nodeGreen);
        SetVisualCard(6, "SISD", new Vector2(185f, -115f), new Vector2(140f, 70f), nodePurple);
        SetVisualCard(7, "Bottleneck", new Vector2(405f, -15f), new Vector2(170f, 70f), nodeWarm, true);
        SetVisualLine(0, 0, 3, lineActive, 6f);
        SetVisualLine(1, 1, 3, lineActive, 6f);
        SetVisualLine(2, 2, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(4, 4, 5, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(5, 3, 7, WithAlpha(nodeWarm, 0.8f), 7f);
    }

    private void ShowNumbersOverflowVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Binary\nbits", new Vector2(-385f, 75f), new Vector2(150f, 78f), nodeActive, true);
        SetVisualCard(1, "UINT8\n0..255", new Vector2(-165f, 120f), new Vector2(170f, 72f), nodeGreen, true);
        SetVisualCard(2, "Two's\ncomplement", new Vector2(-165f, 20f), new Vector2(190f, 72f), nodePurple, true);
        SetVisualCard(3, "Float\nsign exp mant", new Vector2(-165f, -80f), new Vector2(210f, 72f), nodeActive);
        SetVisualCard(4, "255 + 1\nwraps to 0", new Vector2(110f, 85f), new Vector2(190f, 78f), nodeWarm, true);
        SetVisualCard(5, "100 + 80\nwraps to -76", new Vector2(110f, -45f), new Vector2(210f, 78f), nodeWarm, true, true);
        SetVisualCard(6, "Unsafe\naction", new Vector2(365f, 20f), new Vector2(190f, 84f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 1, 4, WithAlpha(nodeWarm, 0.8f), 6f);
        SetVisualLine(4, 2, 5, WithAlpha(nodeWarm, 0.8f), 6f);
        SetVisualLine(5, 5, 6, WithAlpha(lineActive, 0.8f), 7f);
    }

    private void ShowInterfacesVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Peripheral\nbridge", new Vector2(-390f, 40f), new Vector2(180f, 82f), nodeGreen, true);
        SetVisualCard(1, "Parallel\nmany wires", new Vector2(-145f, 115f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Serial\nfew wires", new Vector2(-145f, 20f), new Vector2(190f, 72f), nodeWarm, true, true);
        SetVisualCard(3, "Async\nstart parity\nstop", new Vector2(-145f, -85f), new Vector2(205f, 78f), nodePurple);
        SetVisualCard(4, "Baud rate", new Vector2(100f, -85f), new Vector2(150f, 72f), nodeActive);
        SetVisualCard(5, "SPI\nmaster/slave", new Vector2(305f, 75f), new Vector2(190f, 78f), nodeGreen, true);
        SetVisualCard(6, "SCLK\nMOSI\nMISO", new Vector2(305f, -35f), new Vector2(190f, 78f), nodeWarm);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 2, 3, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(3, 3, 4, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(4, 2, 5, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(5, 5, 6, WithAlpha(lineActive, 0.65f), 5f);
    }

    private void ShowInterruptVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Main\nprogram", new Vector2(-380f, 70f), new Vector2(180f, 78f), nodeActive, true);
        SetVisualCard(1, "Polling\nkeeps checking", new Vector2(-380f, -75f), new Vector2(210f, 78f), nodeDim);
        SetVisualCard(2, "IRQ\nevent alarm", new Vector2(-130f, 70f), new Vector2(180f, 78f), nodeWarm, true, true);
        SetVisualCard(3, "Vectored\ncontroller", new Vector2(105f, 70f), new Vector2(200f, 78f), nodePurple, true);
        SetVisualCard(4, "ISR\nroutine", new Vector2(340f, 70f), new Vector2(170f, 78f), nodeGreen, true);
        SetVisualCard(5, "Resume", new Vector2(105f, -75f), new Vector2(160f, 72f), nodeActive);
        SetVisualCard(6, "Timer IRQ\ninteractive", new Vector2(340f, -75f), new Vector2(210f, 72f), nodePurple);
        SetVisualLine(0, 0, 2, lineActive, 7f);
        SetVisualLine(1, 2, 3, lineActive, 7f);
        SetVisualLine(2, 3, 4, lineActive, 7f);
        SetVisualLine(3, 4, 5, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(4, 5, 0, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(5, 6, 2, WithAlpha(lineActive, 0.55f), 5f);
    }

    private void ShowReliabilityVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Fault acts\non world", new Vector2(-390f, 45f), new Vector2(190f, 82f), nodeWarm, true);
        SetVisualCard(1, "Unused\nstate code", new Vector2(-135f, 120f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Parity /\nerror code", new Vector2(-135f, 20f), new Vector2(190f, 72f), nodeGreen, true);
        SetVisualCard(3, "TMR\n3 copies", new Vector2(-135f, -80f), new Vector2(190f, 72f), nodePurple, true);
        SetVisualCard(4, "2-of-3\nvote", new Vector2(110f, -80f), new Vector2(160f, 72f), nodePurple, true, true);
        SetVisualCard(5, "Defined\nerror state", new Vector2(150f, 120f), new Vector2(210f, 72f), nodeActive);
        SetVisualCard(6, "Fail-safe\nstop", new Vector2(385f, 20f), new Vector2(190f, 86f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 3, 4, WithAlpha(lineActive, 0.7f), 6f);
        SetVisualLine(4, 1, 5, WithAlpha(lineActive, 0.7f), 6f);
        SetVisualLine(5, 5, 6, WithAlpha(lineActive, 0.8f), 7f);
        SetVisualLine(6, 4, 6, WithAlpha(lineActive, 0.8f), 7f);
    }

    private void ShowCpsTestingVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Requirement", new Vector2(-390f, 95f), new Vector2(170f, 72f), nodeGreen, true);
        SetVisualCard(1, "FSM logic\nall states", new Vector2(-160f, 125f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Simulation /\nHIL", new Vector2(85f, 125f), new Vector2(190f, 72f), nodePurple, true, true);
        SetVisualCard(3, "Timing\nunder load", new Vector2(330f, 125f), new Vector2(190f, 72f), nodeWarm);
        SetVisualCard(4, "Range /\noverflow", new Vector2(-160f, -75f), new Vector2(190f, 72f), nodeWarm);
        SetVisualCard(5, "Fault\ninjection", new Vector2(85f, -75f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(6, "Metric +\npass/fail", new Vector2(330f, -75f), new Vector2(190f, 72f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 0, 5, lineActive, 5f);
        SetVisualLine(5, 2, 6, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(6, 5, 6, WithAlpha(lineActive, 0.75f), 6f);
    }

    private void ShowBigData5VsVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Big data\npressure", new Vector2(-385f, 20f), new Vector2(180f, 84f), nodeActive, true);
        SetVisualCard(1, "Volume\nsize", new Vector2(-150f, 125f), new Vector2(150f, 68f), nodeGreen, true);
        SetVisualCard(2, "Velocity\nspeed", new Vector2(45f, 125f), new Vector2(150f, 68f), nodeWarm, true);
        SetVisualCard(3, "Variety\nformats", new Vector2(240f, 125f), new Vector2(160f, 68f), nodePurple);
        SetVisualCard(4, "Veracity\nquality", new Vector2(-45f, -85f), new Vector2(170f, 68f), nodeActive);
        SetVisualCard(5, "Value\ninsight", new Vector2(180f, -85f), new Vector2(160f, 68f), nodeGreen, true, true);
        SetVisualCard(6, "Analytics /\nML", new Vector2(405f, 20f), new Vector2(170f, 78f), nodePurple, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 0, 5, lineActive, 5f);
        SetVisualLine(5, 5, 6, WithAlpha(lineActive, 0.8f), 7f);
    }

    private void ShowDatabaseChoiceVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Question +\ndata shape", new Vector2(-390f, 40f), new Vector2(190f, 82f), nodeGreen, true);
        SetVisualCard(1, "SQL\ntables\nfixed schema", new Vector2(-145f, 115f), new Vector2(195f, 82f), nodeActive, true);
        SetVisualCard(2, "Key-value\nfast lookup", new Vector2(105f, 115f), new Vector2(190f, 72f), nodeWarm);
        SetVisualCard(3, "Document\nJSON-like", new Vector2(330f, 115f), new Vector2(190f, 72f), nodePurple);
        SetVisualCard(4, "Column\nfamily", new Vector2(105f, -75f), new Vector2(190f, 72f), nodeActive);
        SetVisualCard(5, "Graph\nrelationships", new Vector2(330f, -75f), new Vector2(190f, 72f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 0, 5, lineActive, 5f);
    }

    private void ShowGraphDatabaseVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Node\nmachine", new Vector2(-300f, 95f), new Vector2(160f, 78f), nodeActive, true);
        SetVisualCard(1, "Relationship\nfeeds", new Vector2(0f, 95f), new Vector2(210f, 72f), nodeWarm, true, true);
        SetVisualCard(2, "Node\nstation", new Vector2(300f, 95f), new Vector2(160f, 78f), nodeActive, true);
        SetVisualCard(3, "Properties", new Vector2(-300f, -80f), new Vector2(160f, 72f), nodeGreen);
        SetVisualCard(4, "Neo4j", new Vector2(0f, -80f), new Vector2(150f, 72f), nodePurple);
        SetVisualCard(5, "Cypher", new Vector2(205f, -80f), new Vector2(150f, 72f), nodePurple);
        SetVisualCard(6, "Connected\nimpact\nanalysis", new Vector2(420f, -80f), new Vector2(205f, 76f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 8f);
        SetVisualLine(1, 1, 2, lineActive, 8f);
        SetVisualLine(2, 0, 3, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(3, 1, 4, WithAlpha(lineActive, 0.55f), 5f);
        SetVisualLine(4, 4, 5, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(5, 2, 6, WithAlpha(lineActive, 0.7f), 6f);
    }

    private void ShowRegressionModelVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Predict a\nnumber", new Vector2(-390f, 35f), new Vector2(180f, 84f), nodeGreen, true);
        SetVisualCard(1, "Linear\nRegression", new Vector2(-145f, 120f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Random\nForest", new Vector2(-145f, 20f), new Vector2(190f, 72f), nodePurple, true);
        SetVisualCard(3, "XGBoost", new Vector2(-145f, -80f), new Vector2(190f, 72f), nodeWarm, true, true);
        SetVisualCard(4, "Simple +\nexplainable", new Vector2(120f, 120f), new Vector2(205f, 72f), nodeActive);
        SetVisualCard(5, "Many trees\naveraged", new Vector2(120f, 20f), new Vector2(205f, 72f), nodePurple);
        SetVisualCard(6, "Sequential\nboosting", new Vector2(120f, -80f), new Vector2(205f, 72f), nodeWarm);
        SetVisualCard(7, "RMSE\nMAE\nR2", new Vector2(390f, 20f), new Vector2(150f, 88f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 1, 4, lineActive, 5f);
        SetVisualLine(2, 2, 5, lineActive, 5f);
        SetVisualLine(3, 3, 6, lineActive, 5f);
        SetVisualLine(4, 6, 7, WithAlpha(lineActive, 0.75f), 6f);
    }

    private void ShowClassificationModelVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Predict a\nlabel", new Vector2(-390f, 35f), new Vector2(180f, 84f), nodeGreen, true);
        SetVisualCard(1, "Logistic\nRegression", new Vector2(-145f, 110f), new Vector2(205f, 72f), nodeActive, true);
        SetVisualCard(2, "Random\nForest vote", new Vector2(-145f, 10f), new Vector2(205f, 72f), nodePurple);
        SetVisualCard(3, "XGBoost", new Vector2(-145f, -90f), new Vector2(205f, 72f), nodeWarm, true);
        SetVisualCard(4, "Probability", new Vector2(115f, 110f), new Vector2(170f, 72f), nodeActive);
        SetVisualCard(5, "Fault /\nno fault", new Vector2(115f, 10f), new Vector2(170f, 72f), nodeGreen, true, true);
        SetVisualCard(6, "Imbalance", new Vector2(115f, -90f), new Vector2(170f, 72f), nodeWarm);
        SetVisualCard(7, "Precision\nRecall\nF1", new Vector2(380f, 10f), new Vector2(170f, 92f), nodePurple, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 1, 4, lineActive, 5f);
        SetVisualLine(2, 4, 5, lineActive, 6f);
        SetVisualLine(3, 5, 7, WithAlpha(lineActive, 0.75f), 6f);
        SetVisualLine(4, 6, 7, WithAlpha(nodeWarm, 0.75f), 6f);
    }

    private void ShowKMeansVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Unlabelled\ndata", new Vector2(-390f, 50f), new Vector2(180f, 78f), nodeGreen, true);
        SetVisualCard(1, "Choose K", new Vector2(-150f, 115f), new Vector2(160f, 70f), nodeActive, true);
        SetVisualCard(2, "Place\ncentres", new Vector2(60f, 115f), new Vector2(160f, 70f), nodePurple);
        SetVisualCard(3, "Assign\nnearest", new Vector2(270f, 115f), new Vector2(170f, 70f), nodeWarm, true);
        SetVisualCard(4, "Move to\nmean", new Vector2(60f, -70f), new Vector2(170f, 70f), nodeActive, true, true);
        SetVisualCard(5, "Repeat until\nstable", new Vector2(270f, -70f), new Vector2(190f, 70f), nodeGreen);
        SetVisualCard(6, "Scale\nfeatures", new Vector2(-150f, -70f), new Vector2(170f, 70f), nodeWarm, true);
        SetVisualCard(7, "Elbow\nmethod", new Vector2(460f, 20f), new Vector2(160f, 70f), nodePurple);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 2, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, lineActive, 6f);
        SetVisualLine(4, 4, 5, lineActive, 6f);
        SetVisualLine(5, 6, 3, WithAlpha(nodeWarm, 0.75f), 5f);
    }

    private void ShowModelEvaluationVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Data", new Vector2(-390f, 75f), new Vector2(150f, 72f), nodeGreen, true);
        SetVisualCard(1, "Train\nsplit", new Vector2(-180f, 115f), new Vector2(150f, 72f), nodeActive);
        SetVisualCard(2, "Test\nunseen", new Vector2(-180f, -30f), new Vector2(150f, 72f), nodePurple, true);
        SetVisualCard(3, "Model", new Vector2(40f, 115f), new Vector2(150f, 72f), nodeWarm, true);
        SetVisualCard(4, "Overfit:\ntrain high\ntest poor", new Vector2(70f, -55f), new Vector2(220f, 82f), nodeWarm, true, true);
        SetVisualCard(5, "RMSE /\nMAE", new Vector2(330f, 115f), new Vector2(160f, 72f), nodeActive);
        SetVisualCard(6, "Precision /\nrecall", new Vector2(330f, 10f), new Vector2(170f, 72f), nodeGreen);
        SetVisualCard(7, "Silhouette +\nbusiness sense", new Vector2(330f, -95f), new Vector2(220f, 72f), nodePurple);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 1, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, WithAlpha(nodeWarm, 0.8f), 6f);
        SetVisualLine(4, 2, 5, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(5, 2, 6, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(6, 2, 7, WithAlpha(lineActive, 0.65f), 5f);
    }

    private void ShowAnalyticsRequirementVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Need:\nwarn before\nfailure", new Vector2(-390f, 45f), new Vector2(190f, 86f), nodeWarm, true);
        SetVisualCard(1, "Target:\nfailure >=\n24 h ahead", new Vector2(-135f, 120f), new Vector2(210f, 78f), nodeActive, true);
        SetVisualCard(2, "Inputs", new Vector2(-135f, 20f), new Vector2(160f, 72f), nodeGreen);
        SetVisualCard(3, "Metric:\nrecall >= 90%", new Vector2(-135f, -80f), new Vector2(210f, 72f), nodePurple, true);
        SetVisualCard(4, "<= 5%\nfalse alarms", new Vector2(120f, -80f), new Vector2(190f, 72f), nodeWarm, true);
        SetVisualCard(5, "Held-out\ndata", new Vector2(120f, 20f), new Vector2(170f, 72f), nodeActive, true, true);
        SetVisualCard(6, "Action:\nmaintenance\nwarning", new Vector2(365f, 45f), new Vector2(210f, 86f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 3, 4, WithAlpha(lineActive, 0.7f), 5f);
        SetVisualLine(4, 5, 6, WithAlpha(lineActive, 0.8f), 7f);
        SetVisualLine(5, 1, 6, WithAlpha(lineActive, 0.6f), 5f);
    }

    private void ShowFryerLoopVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Set-point\n180 C target", new Vector2(-390f, 85f), new Vector2(190f, 78f), nodeGreen, true);
        SetVisualCard(1, "Oil temp\nphysical value", new Vector2(-390f, -85f), new Vector2(205f, 78f), nodeWarm, true);
        SetVisualCard(2, "Temperature\nsensor", new Vector2(-135f, -85f), new Vector2(190f, 78f), nodeActive, true);
        SetVisualCard(3, "Feedback\nmeasurement", new Vector2(105f, -85f), new Vector2(205f, 78f), nodeGreen, true, true);
        SetVisualCard(4, "Controller\ncompares error", new Vector2(105f, 85f), new Vector2(220f, 82f), nodePurple, true);
        SetVisualCard(5, "Power driver", new Vector2(345f, 85f), new Vector2(170f, 72f), nodeActive);
        SetVisualCard(6, "Heater\nactuator", new Vector2(345f, -85f), new Vector2(190f, 78f), nodeWarm, true);
        SetVisualCard(7, "Hot oil\nresponse", new Vector2(500f, -85f), new Vector2(160f, 78f), nodeGreen);
        SetVisualLine(0, 0, 4, lineActive, 6f);
        SetVisualLine(1, 1, 2, lineActive, 6f);
        SetVisualLine(2, 2, 3, lineActive, 6f);
        SetVisualLine(3, 3, 4, lineActive, 7f);
        SetVisualLine(4, 4, 5, lineActive, 7f);
        SetVisualLine(5, 5, 6, lineActive, 6f);
        SetVisualLine(6, 6, 7, lineActive, 6f);
        SetVisualLine(7, 7, 1, WithAlpha(lineActive, 0.65f), 5f);
    }

    private void ShowCpsOverviewVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Physical\nprocess", new Vector2(-410f, 70f), new Vector2(180f, 82f), nodeGreen, true);
        SetVisualCard(1, "Sensor", new Vector2(-180f, 70f), new Vector2(145f, 76f), nodeActive, true);
        SetVisualCard(2, "Sample /\nADC", new Vector2(20f, 70f), new Vector2(160f, 76f), nodeWarm, true);
        SetVisualCard(3, "Algorithm\ncomputes", new Vector2(240f, 70f), new Vector2(190f, 82f), nodePurple, true, true);
        SetVisualCard(4, "Actuator", new Vector2(470f, 70f), new Vector2(165f, 76f), nodeWarm, true);
        SetVisualCard(5, "Physical\nresponse", new Vector2(470f, -85f), new Vector2(190f, 78f), nodeGreen);
        SetVisualCard(6, "Feedback\nloop", new Vector2(20f, -85f), new Vector2(175f, 78f), nodeActive);
        SetVisualCard(7, "Real-time\nresponsibility", new Vector2(-255f, -85f), new Vector2(230f, 78f), nodePurple);
        SetVisualLine(0, 0, 1, lineActive, 7f);
        SetVisualLine(1, 1, 2, lineActive, 7f);
        SetVisualLine(2, 2, 3, lineActive, 7f);
        SetVisualLine(3, 3, 4, lineActive, 7f);
        SetVisualLine(4, 4, 5, lineActive, 6f);
        SetVisualLine(5, 5, 6, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(6, 6, 3, WithAlpha(lineActive, 0.65f), 5f);
        SetVisualLine(7, 7, 3, WithAlpha(nodePurple, 0.75f), 5f);
    }

    private void ShowCpsRequirementVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "CPS need", new Vector2(-405f, 35f), new Vector2(160f, 82f), nodeWarm, true);
        SetVisualCard(1, "Sample\n>= 2 kHz", new Vector2(-170f, 125f), new Vector2(190f, 72f), nodeActive, true);
        SetVisualCard(2, "Decision\n<= 5 ms", new Vector2(-170f, 25f), new Vector2(190f, 72f), nodePurple, true, true);
        SetVisualCard(3, "Accuracy\n<= 0.1 mm", new Vector2(-170f, -75f), new Vector2(200f, 72f), nodeGreen, true);
        SetVisualCard(4, "Value range\nno overflow", new Vector2(100f, 125f), new Vector2(210f, 72f), nodeWarm);
        SetVisualCard(5, "Autonomy\nlevel", new Vector2(100f, 25f), new Vector2(180f, 72f), nodeActive);
        SetVisualCard(6, "Fail-safe\nif sensor lost", new Vector2(100f, -75f), new Vector2(220f, 72f), nodeGreen, true);
        SetVisualCard(7, "Testable\nrequirement", new Vector2(390f, 25f), new Vector2(220f, 86f), nodePurple, true);
        SetVisualLine(0, 0, 1, lineActive, 5f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 0, 3, lineActive, 5f);
        SetVisualLine(3, 0, 4, lineActive, 5f);
        SetVisualLine(4, 0, 5, lineActive, 5f);
        SetVisualLine(5, 0, 6, lineActive, 5f);
        SetVisualLine(6, 2, 7, WithAlpha(lineActive, 0.8f), 7f);
        SetVisualLine(7, 6, 7, WithAlpha(nodeGreen, 0.8f), 7f);
    }

    private void ShowCpsSystemFinalVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Physical\nprocess", new Vector2(-410f, 45f), new Vector2(180f, 82f), nodeGreen, true);
        SetVisualCard(1, "Sensor\n+ ADC", new Vector2(-175f, 105f), new Vector2(180f, 78f), nodeActive, true);
        SetVisualCard(2, "Timer /\nclock", new Vector2(-175f, -70f), new Vector2(180f, 78f), nodeWarm, true, true);
        SetVisualCard(3, "Micro-\ncontroller", new Vector2(80f, 45f), new Vector2(190f, 82f), nodePurple, true);
        SetVisualCard(4, "Driver", new Vector2(320f, 105f), new Vector2(150f, 72f), nodeActive);
        SetVisualCard(5, "Actuator", new Vector2(320f, -70f), new Vector2(170f, 76f), nodeWarm, true);
        SetVisualCard(6, "Feedback", new Vector2(75f, -125f), new Vector2(170f, 72f), nodeGreen);
        SetVisualCard(7, "Loop closes\non process", new Vector2(485f, 10f), new Vector2(195f, 82f), nodeGreen, true);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 1, 3, lineActive, 7f);
        SetVisualLine(2, 2, 3, WithAlpha(nodeWarm, 0.85f), 6f);
        SetVisualLine(3, 3, 4, lineActive, 7f);
        SetVisualLine(4, 4, 5, lineActive, 6f);
        SetVisualLine(5, 5, 7, lineActive, 6f);
        SetVisualLine(6, 7, 0, WithAlpha(lineActive, 0.6f), 5f);
        SetVisualLine(7, 6, 3, WithAlpha(nodeGreen, 0.65f), 5f);
    }

    private void ShowBigDataSystemFinalVisual()
    {
        ShowDetailVisuals();
        SetVisualCard(0, "Data\nsources", new Vector2(-410f, 45f), new Vector2(160f, 78f), nodeGreen, true);
        SetVisualCard(1, "Distributed\nstorage", new Vector2(-185f, 100f), new Vector2(205f, 78f), nodeActive, true);
        SetVisualCard(2, "Database\nchoice", new Vector2(-185f, -65f), new Vector2(190f, 78f), nodePurple, true);
        SetVisualCard(3, "Processing\nengine", new Vector2(70f, 100f), new Vector2(205f, 78f), nodeWarm, true);
        SetVisualCard(4, "Analytics /\nML model", new Vector2(70f, -65f), new Vector2(205f, 78f), nodeActive, true, true);
        SetVisualCard(5, "Dashboard", new Vector2(335f, 100f), new Vector2(170f, 76f), nodeGreen);
        SetVisualCard(6, "Action /\ndecision", new Vector2(335f, -65f), new Vector2(190f, 78f), nodeWarm, true);
        SetVisualCard(7, "Leave out\ndistractors", new Vector2(500f, 20f), new Vector2(160f, 78f), nodeDim);
        SetVisualLine(0, 0, 1, lineActive, 6f);
        SetVisualLine(1, 0, 2, lineActive, 5f);
        SetVisualLine(2, 1, 3, lineActive, 7f);
        SetVisualLine(3, 2, 4, lineActive, 6f);
        SetVisualLine(4, 3, 4, WithAlpha(lineActive, 0.75f), 5f);
        SetVisualLine(5, 4, 5, lineActive, 6f);
        SetVisualLine(6, 4, 6, lineActive, 7f);
        SetVisualLine(7, 7, 6, WithAlpha(nodeDim, 0.55f), 4f);
    }

    private void ApplyOverviewStep()
    {
        ApplyMechatronicsOverviewWhatStep();
    }

    private void ApplyMechatronicsOverviewWhatStep()
    {
        SetGuideVisible(false);
        titleText.text = "Mechatronics briefing";
        stageText.text = "Parts working as one";
        statusText.text = "Each part has a job in the loop: sense, decide, or act.";

        HighlightNode("property", nodeActive, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("feedback", nodeGreen, true);

        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "One integrated machine",
            "Mechanical, electronics, sensors, control",
            "Each part earns a system role",
            "Look for the whole behavior");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowMechatronicsOverviewVisual(mechatronicsOverviewWhatRevealPhase);
    }

    private void ApplyMechatronicsOverviewWhyStep()
    {
        SetGuideVisible(false);
        titleText.text = "Mechatronics briefing";
        stageText.text = "From hardware to smart machine";
        statusText.text = "Connected machines can notice change, respond, and produce useful data.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Why it matters",
            "Automation, data, responsiveness",
            "Separate parts cannot act intelligently",
            "Connect design to Industry 4.0");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowMechatronicsIndustryWhyVisual();
    }

    private void ApplyMechatronicsOverviewHowStep()
    {
        SetGuideVisible(false);
        titleText.text = "Mechatronics briefing";
        stageText.text = "Automatic door loop";
        statusText.text = "Follow the door: detect the person, choose open, move the panels.";

        SetPipelineLabels(
            "Person /\ncondition",
            "Sensor",
            "Signal",
            "Controller",
            "Actuator",
            "Door\nopens",
            "Result",
            "Goal");

        HighlightNode("sensor", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Sense -> decide -> act",
            "Sensor, controller, actuator",
            "Measure before deciding",
            "Order the automatic door chain");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowMechatronicsAutoDoorVisual();
    }

    private void ApplySensorSignalStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor signal";
        stageText.text = "Physical world to signal";
        statusText.text = "A sensor is a translator: physical quantity in, electrical reading out.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetCallouts(
            "Property becomes signal",
            "Temp, force, light, speed",
            "Sensor matches property",
            "Match sensor to measure");
        SetTokenPath("property", "sensor", "signal");
        ShowSensorSignalVisual();
    }

    private void ApplySensorTemperatureStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor families";
        stageText.text = "Temperature can be measured several ways";
        statusText.text = "Same property, different sensors: wide range, accuracy, and cost lead to different choices.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeWarm, true);
        HighlightNode("signal", nodeActive, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetTokenPath("property", "sensor", "signal");
        ShowTemperatureSensorTableVisual();
    }

    private void ApplySensorPositionStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor families";
        stageText.text = "Position is not one sensor";
        statusText.text = "Rotation, travel, and precision needs decide whether encoder, potentiometer, or LVDT fits.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetTokenPath("property", "sensor", "signal");
        ShowPositionSensorTableVisual();
    }

    private void ApplySensorProximityStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor families";
        stageText.text = "Detecting presence and distance";
        statusText.text = "Proximity sensors differ by target material, distance, speed, and environment.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetTokenPath("property", "sensor", "signal");
        ShowProximitySensorTableVisual();
    }

    private void ApplySensorForcePressureStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor families";
        stageText.text = "Force and pressure";
        statusText.text = "Force sensors often read strain; pressure sensors package that idea for fluids and gases.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeWarm, true);
        HighlightNode("signal", nodeActive, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetTokenPath("property", "sensor", "signal");
        ShowForcePressureSensorTableVisual();
    }

    private void ApplySensorLightStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor families";
        stageText.text = "Light as an electrical reading";
        statusText.text = "Light sensors trade speed, sensitivity, simplicity, and precision.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal");
        SetTokenPath("property", "sensor", "signal");
        ShowLightSensorTableVisual();
    }

    private void ApplySensorChoiceStep()
    {
        SetGuideVisible(false);
        titleText.text = "Sensor choice";
        stageText.text = "Choose for the job";
        statusText.text = "The best sensor is the one that fits the requirement, not the one with the fanciest name.";

        HighlightNode("sensor", nodeWarm, true);
        HighlightNode("property", nodeGreen, false);
        ActivateLines("property_sensor", "sensor_signal");
        SetCallouts(
            "Requirement filters options",
            "Range, accuracy, resolution",
            "Response time and cost matter",
            "Choose best sensor");
        SetTokenPath("property", "sensor", "signal");
        ShowSensorChoiceVisual();
    }

    private void ApplyActuatorChoiceStep()
    {
        titleText.text = "Actuator choice";
        stageText.text = "Control signal -> physical action";
        statusText.text = "Choose the actuator by force, speed, precision, and energy source.";

        SetPipelineLabels(
            "Need",
            "Controller",
            "Drive\nsignal",
            "Power\ndriver",
            "Actuator",
            "Motion /\nforce",
            "Feedback",
            "Energy\nsource");

        HighlightNode("controller", nodePurple, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeGreen, true);
        ActivateLines("signal_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Signal becomes action",
            "Motor, pneumatic, hydraulic",
            "Force, speed, precision decide",
            "Pick actuator for load");
        SetTokenPath("controller", "signal", "actuator", "output");
        ShowActuatorChoiceVisual();
    }

    private void ApplyOpenLoopStep()
    {
        titleText.text = "Open-loop control";
        stageText.text = "Acts without checking";
        statusText.text = "Open-loop: act without checking output.";

        HighlightNode("setpoint", nodeGreen, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeDim, false);
        ActivateLines("setpoint_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Act without checking",
            "Timer, command, output",
            "No feedback correction",
            "Spot missing feedback");
        SetTokenPath("setpoint", "controller", "actuator", "output");
        ShowControlLoopVisual(false);
    }

    private void ApplyClosedLoopStep()
    {
        titleText.text = "Closed-loop control";
        stageText.text = "Measure, compare, correct";
        statusText.text = "Closed-loop: compare and correct error.";

        HighlightNode("setpoint", nodeGreen, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        ActivateLines("setpoint_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "Measure, compare, correct",
            "Set-point, output, error",
            "Feedback closes the loop",
            "Identify correction path");
        SetTokenPath("setpoint", "controller", "actuator", "output", "feedback", "controller");
        ShowControlLoopVisual(true);
    }

    private void ApplyPidStep()
    {
        titleText.text = "PID controller";
        stageText.text = "Three ways to react to error";
        statusText.text = "PID reacts to error in three ways.";

        HighlightNode("controller", nodePurple, true);
        HighlightNode("setpoint", nodeGreen, false);
        HighlightNode("feedback", nodeGreen, false);
        ActivateLines("setpoint_controller", "feedback_controller", "controller_actuator");
        SetCallouts(
            "React to error",
            "P, I, D",
            "Current, history, trend",
            "Connect PID to actuator");
        SetTokenPath("feedback", "controller", "actuator");
        ShowPidVisual();
    }

    private void ApplyFryerLoopStep()
    {
        SetGuideVisible(false);
        titleText.text = "Fryer temperature loop";
        stageText.text = "Room challenge preview";
        statusText.text = "Fryer loop: measure, decide, heat, feedback.";

        SetNodeLabel("property", "Oil\ntemperature");
        SetNodeLabel("sensor", "Thermocouple");
        SetNodeLabel("signal", "Temp\nsignal");
        SetNodeLabel("controller", "Controller");
        SetNodeLabel("actuator", "Heater");
        SetNodeLabel("output", "Hot oil");
        SetNodeLabel("feedback", "Measured\ntemp");
        SetNodeLabel("setpoint", "Target\ntemp");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "setpoint_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "Fryer feedback loop",
            "Set-point, sensor, heater",
            "Measured temp corrects action",
            "Assemble fryer loop");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowFryerLoopVisual();
    }

    private void ApplySignalsInterfacingStep()
    {
        titleText.text = "Signals and interfacing";
        stageText.text = "Analog, digital, ADC, drivers";
        statusText.text = "Interfaces make sensor readings usable and actuator commands safe.";

        SetPipelineLabels(
            "Physical\nquantity",
            "Sensor",
            "Analog /\ndigital",
            "Controller",
            "Power\ndriver",
            "Actuator",
            "Feedback",
            "Sampling");

        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeGreen, true);
        HighlightNode("setpoint", nodeActive, false);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator");
        SetCallouts(
            "Translate signals safely",
            "Analog, digital, ADC",
            "Condition, sample, drive",
            "Choose interface role");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator");
        ShowSignalInterfaceVisual();
    }

    private void ApplyRequirementsStep()
    {
        titleText.text = "Mechatronic requirements";
        stageText.text = "Vague need -> measurable rule";
        statusText.text = "A good requirement names quantity, tolerance, timing, and test conditions.";

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, false);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("output", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Vague need -> testable rule",
            "Quantity, tolerance, time",
            "Requirement must be measurable",
            "Choose testable requirement");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowRequirementVisual();
    }

    private void ApplyTestingStep()
    {
        titleText.text = "Testing the system";
        stageText.text = "Method, metric, pass rule";
        statusText.text = "Every verification test must map back to a requirement.";

        HighlightNode("setpoint", nodeGreen, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        ActivateLines("setpoint_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "Prove the requirement",
            "Calibration, repeatability",
            "Metric and pass line first",
            "Match test to promise");
        SetTokenPath("setpoint", "controller", "actuator", "output", "feedback", "controller");
        ShowTestingVisual();
    }

    private void ApplyIotOverviewStep()
    {
        titleText.text = "IoT briefing";
        stageText.text = "Data up, command down";
        statusText.text = "Trace: sense -> edge -> cloud -> action.";

        SetPipelineLabels(
            "Physical\nreading",
            "Device",
            "Edge",
            "Network",
            "Cloud",
            "Dashboard",
            "Command",
            "Actuator");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "Sense-connect-cloud-action",
            "Device, edge, cloud",
            "Data up, command down",
            "Hold the full path");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowIotChainVisual(true);
    }

    private void ApplyIotEdgeStep()
    {
        titleText.text = "Edge processing";
        stageText.text = "Local work before cloud";
        statusText.text = "Edge filters, packages, and keeps local control.";

        SetPipelineLabels(
            "Raw\nreading",
            "Device",
            "Edge\nfilter",
            "Protocol",
            "Cloud",
            "Dashboard",
            "Command",
            "Actuator");

        HighlightNode("property", nodeGreen, false);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        HighlightNode("controller", nodePurple, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator");
        SetCallouts(
            "Compute near device",
            "Edge and cloud",
            "Fast/offline stays local",
            "Choose edge job");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator");
        ShowEdgeVisual();
    }

    private void ApplyIotNetworkTestsStep()
    {
        titleText.text = "IoT test targets";
        stageText.text = "Prove the link";
        statusText.text = "Each test checks a different network risk.";

        SetPipelineLabels(
            "Device",
            "Message",
            "Protocol",
            "Network",
            "Cloud",
            "Dashboard",
            "Failover",
            "Security");

        HighlightNode("signal", nodeWarm, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeActive, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeGreen, true);
        ActivateLines("sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Prove network promises",
            "Latency, integrity, failover",
            "One test per risk",
            "Match test to requirement");
        SetTokenPath("sensor", "signal", "controller", "actuator", "output");
        ShowNetworkTestVisual();
    }

    private void ApplyIotTwoWayChainStep()
    {
        titleText.text = "Two-way IoT chain";
        stageText.text = "Monitor, decide, command";
        statusText.text = "The command path must be as clear as data.";

        SetPipelineLabels(
            "Sensor",
            "Device",
            "Edge",
            "Network",
            "Cloud",
            "Decision",
            "Command",
            "Actuator");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Monitor and command",
            "Sensor, cloud, command",
            "Return path matters",
            "Assemble full chain");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller", "setpoint");
        ShowIotChainVisual(true);
    }

    private void ApplyCpsOverviewStep()
    {
        titleText.text = "CPS briefing";
        stageText.text = "Cyber affects physical";
        statusText.text = "Model computation and the real process together.";

        SetPipelineLabels(
            "Physical\nprocess",
            "Sensor",
            "Sample",
            "Cyber\nmodel",
            "Actuator",
            "Response",
            "Feedback",
            "Timing");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeGreen, true);
        HighlightNode("feedback", nodeActive, true);
        HighlightNode("setpoint", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Physical-computing loop",
            "Process, sensor, algorithm",
            "Real-time action has consequence",
            "Track closed loop");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowCpsOverviewVisual();
    }

    private void ApplyCps5CStep()
    {
        titleText.text = "5C pyramid";
        stageText.text = "From data to self-configuration";
        statusText.text = "Each CPS level builds on the one below.";

        SetPipelineLabels(
            "Smart\nconnection",
            "Data to\ninfo",
            "Cyber",
            "Cognition",
            "Config",
            "Optimized\nsystem",
            "Diagnosis",
            "Machine\ndata");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output");
        SetCallouts(
            "Capability levels build upward",
            "Connection, info, twin",
            "Cognition before configuration",
            "Match activity to level");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowCpsPyramidVisual();
    }

    private void ApplyCpsFsmStep()
    {
        titleText.text = "Finite state machine";
        stageText.text = "States, inputs, outputs";
        statusText.text = "Inputs move the system between finite states.";

        SetPipelineLabels(
            "Input",
            "Event",
            "Transition",
            "State\nlogic",
            "Output",
            "Action",
            "Next\nstate",
            "Clock");

        HighlightNode("property", nodeGreen, false);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeWarm, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "Finite states and transitions",
            "Input, state, output",
            "Moore vs Mealy output",
            "Order FSM design");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowFsmVisual();
    }

    private void ApplyCpsTimingLoopStep()
    {
        titleText.text = "Timing loop";
        stageText.text = "Right value, right time";
        statusText.text = "Sampling rhythm keeps cyber and physical aligned.";

        SetPipelineLabels(
            "Process",
            "Sensor",
            "Timed\nsample",
            "Controller",
            "Actuator",
            "Physical\nresponse",
            "Feedback",
            "Timer");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeGreen, true);
        HighlightNode("feedback", nodeActive, true);
        HighlightNode("setpoint", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Right value at right time",
            "Timer, capture, compare",
            "Clock drives sampling/PWM",
            "Choose timer role");
        SetTokenPath("setpoint", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowTimingVisual();
    }

    private void ApplyBigDataOverviewStep()
    {
        titleText.text = "Big Data briefing";
        stageText.text = "Records become decisions";
        statusText.text = "Trace data through the analytics pipeline.";

        SetPipelineLabels(
            "Sources",
            "Ingest",
            "Storage",
            "Clean /\nfeatures",
            "Model",
            "Insight",
            "Monitor",
            "Goal");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller");
        SetCallouts(
            "5Vs turn pressure into value",
            "Volume, velocity, variety",
            "Veracity before value",
            "Classify data pressure");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowBigData5VsVisual();
    }

    private void ApplyBigDataTaskTypesStep()
    {
        titleText.text = "Analytics task types";
        stageText.text = "Number, label, group";
        statusText.text = "Choose the task type before the model.";

        SetPipelineLabels(
            "Question",
            "Records",
            "Features",
            "Algorithm",
            "Prediction",
            "Decision",
            "Evaluate",
            "Labels");

        HighlightNode("property", nodeGreen, false);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeGreen, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Name task before model",
            "Number, label, group",
            "Supervised needs labels",
            "Match task type");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowAnalyticsTaskVisual();
    }

    private void ApplyBigDataPipelineStep()
    {
        titleText.text = "Analytics pipeline";
        stageText.text = "Clean before modeling";
        statusText.text = "Bad records quietly ruin good algorithms.";

        SetPipelineLabels(
            "Collect",
            "Clean",
            "Store",
            "Explore",
            "Features",
            "Train /\nevaluate",
            "Monitor",
            "Deploy");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Clean before modeling",
            "Missing, outliers, units",
            "Garbage in, garbage out",
            "Order ML project steps");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller");
        ShowAnalyticsPipelineVisual();
    }

    private void ApplyBigDataPlatformStep()
    {
        titleText.text = "Big Data platform";
        stageText.text = "Parallel processing";
        statusText.text = "Bring computation to distributed data.";

        SetPipelineLabels(
            "Sources",
            "Ingest",
            "HDFS",
            "Spark /\nMapReduce",
            "Model",
            "Dashboard",
            "Monitor",
            "Action");

        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        HighlightNode("feedback", nodeGreen, true);
        HighlightNode("setpoint", nodeWarm, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output", "output_feedback", "feedback_controller", "setpoint_controller");
        SetCallouts(
            "Source to action platform",
            "Storage, processing, model",
            "Dashboard/action uses result",
            "Assemble platform");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback", "controller", "setpoint");
        ShowBigDataSystemFinalVisual();
    }

    private void ApplyIotConnectivityStep()
    {
        titleText.text = "IoT device & link";
        stageText.text = "Range, data rate, power";
        statusText.text = "Choose connectivity by the job, not by the newest protocol.";
        SetCallouts("Choose link by context", "Wi-Fi, cellular, LoRa", "Range, rate, power, cost", "Pick the fitting network");
        ShowIotConnectivityVisual();
    }

    private void ApplyIotProtocolsSecurityStep()
    {
        titleText.text = "Protocols & security";
        stageText.text = "Message safely";
        statusText.text = "MQTT topics, JSON payloads, TLS, and device identity keep IoT messages usable.";
        SetCallouts("Message safely", "MQTT, JSON, QoS", "TLS and auth protect trust", "Recognize publish/subscribe");
        ShowIotProtocolSecurityVisual();
    }

    private void ApplyIotCloudDashboardStep()
    {
        titleText.text = "Cloud dashboard";
        stageText.text = "Ingest, store, alert";
        statusText.text = "Cloud services turn device messages into dashboards, alerts, and commands.";
        SetCallouts("Cloud turns data into action", "Hub, storage, rules, dashboard", "Alerts can send commands", "Name cloud service role");
        ShowIotCloudServiceVisual();
    }

    private void ApplyIotArchitectureStep()
    {
        ApplyIotTwoWayChainStep();
        titleText.text = "IoT architecture";
        stageText.text = "Data up, command down";
        statusText.text = "The path is sensor, edge, protocol, cloud, dashboard, and command back.";
        SetCallouts("Order both directions", "Sensor, edge, cloud, actuator", "Summaries save bandwidth", "Build data and command path");
    }

    private void ApplyIotRequirementsStep()
    {
        titleText.text = "IoT requirements";
        stageText.text = "Make the link measurable";
        statusText.text = "State reporting interval, latency, uptime, security, power, and offline behavior.";
        SetCallouts("Make link measurable", "Interval, latency, uptime", "Security and offline behavior count", "Choose verifiable requirement");
        ShowIotRequirementVisual();
    }

    private void ApplyIotTestingStep()
    {
        ApplyIotNetworkTestsStep();
        titleText.text = "IoT verification";
        stageText.text = "Prove each risk";
        statusText.text = "Connectivity, latency, integrity, failover, load, and security each test a different promise.";
        SetCallouts("Verify each promise", "Connectivity, latency, integrity", "Failover, load, security complete it", "Match test to risk");
    }

    private void ApplyCpsContinuousDiscreteStep()
    {
        titleText.text = "Continuous vs discrete";
        stageText.text = "Sample the real world";
        statusText.text = "CPS turns continuous physical signals into clocked, quantized digital values.";
        SetCallouts("Continuous world, discrete computer", "Sampling, ADC, quantization", "Nyquist avoids aliasing", "Spot sampling logic");
        ShowCpsSamplingVisual();
    }

    private void ApplyCpsHybridHysteresisStep()
    {
        titleText.text = "Hybrid behavior";
        stageText.text = "Modes plus equations";
        statusText.text = "Hybrid CPS combines discrete modes with continuous change; hysteresis prevents rapid switching.";
        SetCallouts("Modes plus continuous change", "Cool, Wait, thresholds", "Hysteresis prevents chatter", "Find switching gap");
        ShowHybridHysteresisVisual();
    }

    private void ApplyCpsComputerStep()
    {
        titleText.text = "Von Neumann computer";
        stageText.text = "CPU, memory, I/O";
        statusText.text = "The cyber brain fetches and executes instructions while input and output bridge to the process.";
        SetCallouts("Cyber part is architecture", "CPU, memory, I/O, bus", "Fetch/execute can bottleneck", "Identify computer parts");
        ShowVonNeumannVisual();
    }

    private void ApplyCpsNumbersStep()
    {
        titleText.text = "Numbers & overflow";
        stageText.text = "Bits can mislead";
        statusText.text = "Binary range, two's complement, and overflow matter because wrong numbers can become wrong actions.";
        SetCallouts("Bits set safe range", "UINT, two's complement, float", "Overflow can cause wrong action", "Choose representation");
        ShowNumbersOverflowVisual();
    }

    private void ApplyCpsInterfacesStep()
    {
        titleText.text = "Cyber-physical interfaces";
        stageText.text = "Serial, parallel, SPI";
        statusText.text = "Interfaces bridge different speeds, wiring limits, and signal levels between computer and device.";
        SetCallouts("Bridge computer/peripherals", "Parallel, serial, SPI", "Timing and signal levels matter", "Classify interface");
        ShowInterfacesVisual();
    }

    private void ApplyCpsInterruptsStep()
    {
        titleText.text = "Interrupt reaction";
        stageText.text = "Event, ISR, resume";
        statusText.text = "Interrupts let urgent events pause the main program, run the ISR, and return.";
        SetCallouts("React without polling", "IRQ, vector, ISR", "Resume main program after service", "Order interrupt flow");
        ShowInterruptVisual();
    }

    private void ApplyCpsReliabilityStep()
    {
        titleText.text = "Reliability & safety";
        stageText.text = "Defined fault behavior";
        statusText.text = "Safety CPS must catch illegal states, detect errors, use redundancy, and fail safe.";
        SetCallouts("Faults can move machines", "Parity, TMR, fail-safe", "Detect/tolerate/stop safely", "Choose fault response");
        ShowReliabilityVisual();
    }

    private void ApplyCpsRequirementsStep()
    {
        ApplyCpsOverviewStep();
        titleText.text = "CPS requirements";
        stageText.text = "Timing, range, safety";
        statusText.text = "Make deadlines, sampling rate, control accuracy, value range, and fail-safe behavior measurable.";
        SetPipelineLabels(
            "CPS\nneed",
            "Deadline",
            "Sampling\nrate",
            "Accuracy",
            "Value\nrange",
            "Autonomy",
            "Fail-safe",
            "Test");
        SetCallouts("Hard real-time requirement", "2 kHz, 5 ms, 0.1 mm", "Late can be wrong", "Choose measurable CPS rule");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output", "feedback");
        ShowCpsRequirementVisual();
    }

    private void ApplyCpsTestingStep()
    {
        titleText.text = "CPS verification";
        stageText.text = "Test before the real machine";
        statusText.text = "Simulation, HIL, timing, overflow, and fault injection prove the controller safely.";
        SetCallouts("Test before real process", "Simulation, HIL, fault injection", "Timing/overflow/fail-safe must pass", "Choose test method");
        ShowCpsTestingVisual();
    }

    private void ApplyCpsSystemFinalStep()
    {
        ApplyCpsOverviewStep();
        titleText.text = "Closed CPS loop";
        stageText.text = "Process, compute, act";
        statusText.text = "The final loop needs process, sensor + ADC, timed compute, actuator + driver, and feedback.";
        SetCallouts("Assemble closed loop", "Process, ADC, MCU, driver", "Timer drives sampling", "Build CPS system");
        ShowCpsSystemFinalVisual();
    }

    private void ApplyBigDataHadoopSparkStep()
    {
        titleText.text = "Hadoop & Spark";
        stageText.text = "Distributed work";
        statusText.text = "HDFS stores blocks with replication; Spark and MapReduce process data across the cluster.";
        SetPipelineLabels(
            "Huge\nfiles",
            "HDFS\nblocks",
            "Replicas",
            "Map",
            "Reduce",
            "Spark",
            "Cluster",
            "Result");
        HighlightNode("property", nodeGreen, true);
        HighlightNode("sensor", nodeActive, true);
        HighlightNode("signal", nodeActive, true);
        HighlightNode("controller", nodePurple, true);
        HighlightNode("actuator", nodeWarm, true);
        HighlightNode("output", nodeActive, true);
        ActivateLines("property_sensor", "sensor_signal", "signal_controller", "controller_actuator", "actuator_output");
        SetCallouts("Distributed work", "HDFS, blocks, replicas", "Bring compute to data", "Identify Hadoop/Spark role");
        SetTokenPath("property", "sensor", "signal", "controller", "actuator", "output");
        ShowBigDataPlatformVisual();
    }

    private void ApplyBigDataDatabasesStep()
    {
        titleText.text = "SQL vs NoSQL";
        stageText.text = "Choose by data shape";
        statusText.text = "Tables, documents, key-value stores, column families, and graphs answer different questions.";
        SetCallouts("Choose by data shape", "SQL, document, key-value", "Graph for relationships", "Pick storage model");
        ShowDatabaseChoiceVisual();
    }

    private void ApplyBigDataGraphStep()
    {
        titleText.text = "Graph database";
        stageText.text = "Relationships matter";
        statusText.text = "Graph databases model nodes, relationships, and properties for connected questions.";
        SetCallouts("Relationships first", "Nodes, edges, properties", "Cypher queries graph", "Choose graph use case");
        ShowGraphDatabaseVisual();
    }

    private void ApplyBigDataModelsStep()
    {
        titleText.text = "Regression models";
        stageText.text = "Linear, forest, boosting";
        statusText.text = "Model choice balances explainability, non-linearity, tuning effort, and accuracy.";
        SetCallouts("Predict a number", "Linear, forest, XGBoost", "Boosting corrects errors", "Compare model behavior");
        ShowRegressionModelVisual();
    }

    private void ApplyBigDataClassificationStep()
    {
        titleText.text = "Classification models";
        stageText.text = "Predict labels";
        statusText.text = "Classification predicts categories and needs metrics that respect class balance.";
        SetCallouts("Predict a label", "Logistic, forest, XGBoost", "Precision/recall handle imbalance", "Separate label from number");
        ShowClassificationModelVisual();
    }

    private void ApplyBigDataClusteringStep()
    {
        titleText.text = "K-Means clustering";
        stageText.text = "Group without labels";
        statusText.text = "K-Means uses distance, so feature scale and the choice of K change the result.";
        SetCallouts("Group without labels", "K, centres, distance", "Scale features before distance", "Order K-Means steps");
        ShowKMeansVisual();
    }

    private void ApplyBigDataEvaluationStep()
    {
        titleText.text = "Model evaluation";
        stageText.text = "Unseen test data";
        statusText.text = "Use the right metric and never judge a model only on training data.";
        SetCallouts("Judge on unseen data", "Train/test, overfit, metrics", "Metric must match task", "Pick metric/model family");
        ShowModelEvaluationVisual();
    }

    private void ApplyBigDataRequirementsStep()
    {
        titleText.text = "Analytics requirements";
        stageText.text = "Target, metric, action";
        statusText.text = "A measurable analytics requirement states the target, inputs, metric threshold, data, and action.";
        SetCallouts("Make analytics useful", "Target, inputs, metric", "Held-out data proves it", "Write testable requirement");
        ShowAnalyticsRequirementVisual();
    }

    private void HighlightNode(string id, Color color, bool pulse)
    {
        if (!nodes.TryGetValue(id, out TeachingNode node))
        {
            return;
        }

        node.background.color = color;
        if (pulse && !pulsingNodeIds.Contains(id))
        {
            pulsingNodeIds.Add(id);
        }
    }

    private void ActivateLines(params string[] ids)
    {
        for (int i = 0; i < ids.Length; i++)
        {
            if (!activeLineIds.Contains(ids[i]))
            {
                activeLineIds.Add(ids[i]);
            }
        }
    }

    private void ApplyLineColors()
    {
        foreach (TeachingLine line in lines.Values)
        {
            bool active = activeLineIds.Contains(line.id);
            line.image.color = active ? lineActive : lineDim;
            Vector2 size = line.rect.sizeDelta;
            line.rect.sizeDelta = new Vector2(size.x, active ? 7f : 5f);
        }
    }

    private void SetCallouts(params string[] values)
    {
        for (int i = 0; i < calloutTexts.Count; i++)
        {
            string value = i < values.Length ? values[i] : string.Empty;
            if (string.IsNullOrWhiteSpace(value))
            {
                calloutTexts[i].text = string.Empty;
                continue;
            }

            string role = i < CalloutRoleLabels.Length ? CalloutRoleLabels[i] : "Cue";
            calloutTexts[i].text = $"<color=#83D7E1><b>{role}</b></color>: {value}";
        }
    }

    private void SetVisualCard(int index, string label, Vector2 position, Vector2 size, Color color, bool pulse = false, bool floating = false)
    {
        if (index < 0 || index >= visualCards.Count)
        {
            return;
        }

        VisualCard card = visualCards[index];
        if (card?.rect == null)
        {
            return;
        }

        card.rect.gameObject.SetActive(true);
        card.basePosition = position;
        card.rect.anchoredPosition = position;
        card.rect.sizeDelta = size;
        card.rect.localScale = Vector3.one;
        card.background.color = color;
        card.label.text = label;
        card.floating = floating;

        if (pulse && !pulsingCardIndices.Contains(index))
        {
            pulsingCardIndices.Add(index);
        }
    }

    private void SetVisualLine(int index, int fromCardIndex, int toCardIndex, Color color, float thickness = 6f)
    {
        if (index < 0 || index >= visualLines.Count
            || fromCardIndex < 0 || fromCardIndex >= visualCards.Count
            || toCardIndex < 0 || toCardIndex >= visualCards.Count)
        {
            return;
        }

        TeachingLine line = visualLines[index];
        VisualCard from = visualCards[fromCardIndex];
        VisualCard to = visualCards[toCardIndex];
        if (line?.rect == null || from?.rect == null || to?.rect == null)
        {
            return;
        }

        line.rect.gameObject.SetActive(true);
        line.image.color = color;
        PositionLine(line.rect, from.basePosition, to.basePosition);
        Vector2 size = line.rect.sizeDelta;
        line.rect.sizeDelta = new Vector2(size.x, thickness);
    }

    private void SetVisualImage(string resourcePath, Vector2 position, Vector2 size, Color tint)
    {
        if (visualImage == null)
        {
            return;
        }

        Sprite sprite = GetOrCreateSprite(resourcePath);
        if (sprite == null)
        {
            visualImage.gameObject.SetActive(false);
            return;
        }

        RectTransform rect = (RectTransform)visualImage.transform;
        rect.gameObject.SetActive(true);
        rect.SetAsFirstSibling();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        visualImage.sprite = sprite;
        visualImage.color = tint;
        visualImage.preserveAspect = true;
    }

    private Sprite GetOrCreateSprite(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath))
        {
            return null;
        }

        if (spriteCache.TryGetValue(resourcePath, out Sprite cachedSprite))
        {
            return cachedSprite;
        }

        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite == null)
        {
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture != null)
            {
                sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
        }

        if (sprite != null)
        {
            spriteCache[resourcePath] = sprite;
        }

        return sprite;
    }

    private Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, alpha);
    }

    private void SetNodeLabel(string id, string label)
    {
        if (nodes.TryGetValue(id, out TeachingNode node))
        {
            node.label.text = label;
        }
    }

    private void SetTokenPath(params string[] nodeIds)
    {
        tokenPath.Clear();

        for (int i = 0; i < nodeIds.Length; i++)
        {
            if (nodes.TryGetValue(nodeIds[i], out TeachingNode node))
            {
                tokenPath.Add(node.position);
            }
        }
    }

    private void UpdateTokenVisibility()
    {
        if (tokenImage != null)
        {
            tokenImage.enabled = tokenPath.Count >= 2;
        }
    }

    private void AnimateToken()
    {
        if (tokenImage == null || tokenPath.Count < 2)
        {
            return;
        }

        float loopSeconds = Mathf.Max(0.4f, tokenLoopSeconds);
        float normalized = (tokenTimer % loopSeconds) / loopSeconds;
        float scaled = normalized * (tokenPath.Count - 1);
        int index = Mathf.Min(Mathf.FloorToInt(scaled), tokenPath.Count - 2);
        float t = scaled - index;
        Vector2 position = Vector2.Lerp(tokenPath[index], tokenPath[index + 1], Smooth(t));
        ((RectTransform)tokenImage.transform).anchoredPosition = position;
    }

    private void AnimatePulses()
    {
        float pulse = 1f + Mathf.Sin(stepTimer * pulseSpeed) * 0.035f;

        foreach (TeachingNode node in nodes.Values)
        {
            node.rect.localScale = Vector3.one;
        }

        for (int i = 0; i < pulsingNodeIds.Count; i++)
        {
            if (nodes.TryGetValue(pulsingNodeIds[i], out TeachingNode node))
            {
                node.rect.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        for (int i = 0; i < visualCards.Count; i++)
        {
            VisualCard card = visualCards[i];
            if (card?.rect == null || !card.rect.gameObject.activeSelf)
            {
                continue;
            }

            float scale = pulsingCardIndices.Contains(i) ? pulse : 1f;
            float floatOffset = card.floating ? Mathf.Sin(stepTimer * pulseSpeed * 0.65f + i * 0.7f) * 5f : 0f;
            card.rect.localScale = new Vector3(scale, scale, 1f);
            card.rect.anchoredPosition = card.basePosition + new Vector2(0f, floatOffset);
        }

    }

    private float Smooth(float value)
    {
        return value * value * (3f - 2f * value);
    }
}
