#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Creates and incrementally installs the shared Level 2-5 concept-room HUD. The curtain accordion
/// upgrade edits the existing prefab contents in place so scene-level coordinator overrides survive.
/// </summary>
public static class SetupConceptRoomStatusHud
{
    public const string PrefabPath = "Assets/Prefab/UI/ConceptRoomStatusHUD.prefab";
    private const string RootName = "ConceptRoomStatusHUD";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/RoomMechantronics.unity",
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    private static readonly Color RoomCardColor = new Color(0.13f, 0.105f, 0.25f, 0.94f);
    private static readonly Color CardColor = new Color(0.055f, 0.085f, 0.145f, 0.93f);
    private static readonly Color ProgressCardColor = new Color(0.055f, 0.115f, 0.17f, 0.94f);
    private static readonly Color DropdownColor = new Color(0.10f, 0.12f, 0.235f, 0.98f);
    private static readonly Color ExpandedColor = new Color(0.045f, 0.055f, 0.11f, 0.985f);
    private static readonly Color PrimaryTextColor = new Color(0.95f, 0.975f, 1f, 1f);
    private static readonly Color MutedTextColor = new Color(0.72f, 0.78f, 0.87f, 1f);
    private static readonly Color AccentColor = new Color(0.22f, 0.82f, 0.92f, 1f);
    private static readonly Color VioletColor = new Color(0.61f, 0.48f, 0.94f, 1f);
    private static readonly Color WarningColor = new Color(1f, 0.72f, 0.28f, 1f);

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Create Status HUD Prefab")]
    public static void CreatePrefabOnly()
    {
        ConceptRoomStatusHudView existing = AssetDatabase.LoadAssetAtPath<ConceptRoomStatusHudView>(PrefabPath);
        if (existing != null)
        {
            Debug.Log($"SetupConceptRoomStatusHud: Preserved existing editable prefab at {PrefabPath}.");
            Selection.activeObject = existing.gameObject;
            return;
        }

        EnsureAssetFolder("Assets/Prefab/UI");
        GameObject root = BuildPrefabHierarchy();
        try
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            Debug.Log($"SetupConceptRoomStatusHud: Created shared HUD prefab at {PrefabPath}.");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Upgrade Status HUD to Curtain Accordion")]
    public static void UpgradeToCompactAccordion()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath} for the accordion upgrade.");
            return;
        }

        try
        {
            ConfigureRoot(root);
            ConceptRoomStatusHudView view = GetOrAdd<ConceptRoomStatusHudView>(root);
            ConceptRoomStatusHudController controller = GetOrAdd<ConceptRoomStatusHudController>(root);

            // Keep the root and its component local file IDs. Four scene instances carry their
            // coordinator binding as an override on this controller.
            DestroyVisualChildren(root.transform);
            BuildVisualHierarchy(root.transform, view, controller);
            EnsurePauseControls(root);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Debug.Log("SetupConceptRoomStatusHud: Upgraded the shared prefab with a manual curtain handle and vertical scrollbar.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Install Status HUD in Level 2-5 Scenes")]
    public static void InstallInConceptRoomScenes()
    {
        CreatePrefabOnly();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath}.");
            return;
        }

        int changedSceneCount = 0;
        foreach (string scenePath in ScenePaths)
        {
            Scene scene = SceneManager.GetSceneByPath(scenePath);
            bool openedByInstaller = !scene.IsValid() || !scene.isLoaded;
            if (openedByInstaller)
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);

            try
            {
                if (scene.isDirty)
                {
                    Debug.LogWarning($"SetupConceptRoomStatusHud: Skipped '{scenePath}' because it has unsaved changes.");
                    continue;
                }

                if (!EnsureSceneInstance(scene, prefab))
                {
                    Debug.Log($"SetupConceptRoomStatusHud: Preserved existing HUD in {scenePath}.");
                    continue;
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                changedSceneCount++;
                Debug.Log($"SetupConceptRoomStatusHud: Incrementally installed HUD in {scenePath}.");
            }
            finally
            {
                if (openedByInstaller && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        Debug.Log($"SetupConceptRoomStatusHud: Finished. Changed {changedSceneCount} scene(s).");
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Add Pause Controls (Preserve HUD Layout)")]
    public static void InstallPauseControls()
    {
        PrefabStage currentStage = PrefabStageUtility.GetCurrentPrefabStage();
        bool useOpenPrefabStage = currentStage != null
            && string.Equals(currentStage.assetPath, PrefabPath, System.StringComparison.OrdinalIgnoreCase);
        GameObject root = useOpenPrefabStage
            ? currentStage.prefabContentsRoot
            : PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath} for the pause-control addition.");
            return;
        }

        try
        {
            EnsurePauseControls(root);

            // When the user is already editing this Prefab, work on that exact in-memory root.
            // This preserves any current layout/color/font tweaks instead of loading stale contents.
            if (useOpenPrefabStage)
            {
                EditorUtility.SetDirty(root);
                EditorSceneManager.MarkSceneDirty(currentStage.scene);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = useOpenPrefabStage
                ? root
                : AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Debug.Log(
                "SetupConceptRoomStatusHud: Added pause controls incrementally; existing HUD layout and styling were preserved.");
        }
        finally
        {
            if (!useOpenPrefabStage)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Repair HUD Scene Preview (Preserve Layout)")]
    public static void RepairScenePreview()
    {
        PrefabStage currentStage = PrefabStageUtility.GetCurrentPrefabStage();
        bool useOpenPrefabStage = currentStage != null
            && string.Equals(currentStage.assetPath, PrefabPath, System.StringComparison.OrdinalIgnoreCase);
        GameObject root = useOpenPrefabStage
            ? currentStage.prefabContentsRoot
            : PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath} for the Scene preview repair.");
            return;
        }

        try
        {
            RectTransform rootRect = root.GetComponent<RectTransform>();
            if (rootRect == null)
                throw new MissingComponentException("Concept-room HUD root RectTransform is missing.");

            // A zero root scale makes a Screen Space Overlay Canvas collapse to a point only in
            // Prefab/Scene editing. Change this one root value and preserve every child layout/style.
            Undo.RecordObject(rootRect, "Repair concept-room HUD Scene preview");
            rootRect.localScale = Vector3.one;
            EditorUtility.SetDirty(rootRect);

            if (useOpenPrefabStage)
            {
                SceneVisibilityManager.instance.Show(root, true);
                EditorSceneManager.MarkSceneDirty(currentStage.scene);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();

            if (useOpenPrefabStage)
            {
                Transform previewTarget = root.transform.Find("SafeArea");
                Selection.activeGameObject = previewTarget != null
                    ? previewTarget.gameObject
                    : root;
                if (SceneView.lastActiveSceneView != null)
                {
                    SceneView.lastActiveSceneView.FrameSelected();
                    SceneView.lastActiveSceneView.Repaint();
                }
            }
            else
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            }

            Debug.Log(
                "SetupConceptRoomStatusHud: Repaired the HUD Scene preview root scale; child layout and styling were preserved.");
        }
        finally
        {
            if (!useOpenPrefabStage)
                PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Repair Status HUD Progress Fill")]
    public static void RepairProgressFillGeometry()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath} for progress-fill repair.");
            return;
        }

        try
        {
            Transform fill = root.transform.Find(
                "SafeArea/CurtainContent/MetricsDock/ProgressCard/ProgressTrack/ProgressFill");
            if (fill == null || !fill.TryGetComponent(out RectTransform rect))
            {
                Debug.LogError("SetupConceptRoomStatusHud: ProgressFill RectTransform was not found.");
                return;
            }

            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(0f, 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            if (fill.TryGetComponent(out Image image))
                image.fillAmount = 0f;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("SetupConceptRoomStatusHud: Repaired ProgressFill so 0% renders empty.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Game-based Learning/Concept Rooms/Repair Status HUD Interaction")]
    public static void RepairInteraction()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (root == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Could not load {PrefabPath} for interaction repair.");
            return;
        }

        try
        {
            GraphicRaycaster raycaster = GetOrAdd<GraphicRaycaster>(root);
            raycaster.ignoreReversedGraphics = true;
            raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            CanvasGroup group = GetOrAdd<CanvasGroup>(root);
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            group.ignoreParentGroups = true;

            Transform curtainHandle = root.transform.Find("SafeArea/CurtainHandle");
            Transform toggle = root.transform.Find(
                "SafeArea/CurtainContent/SubmoduleDock/CurrentSubmoduleToggle");
            Transform viewport = root.transform.Find(
                "SafeArea/CurtainContent/SubmoduleDock/ExpandedSubmodulePanel/ListViewport");
            Transform scrollbar = root.transform.Find(
                "SafeArea/CurtainContent/SubmoduleDock/ExpandedSubmodulePanel/VerticalScrollbar");
            if (curtainHandle == null
                || curtainHandle.GetComponent<Button>() == null
                || curtainHandle.GetComponent<Image>() == null)
            {
                throw new MissingComponentException("CurtainHandle Button/Image is missing.");
            }
            if (toggle == null || toggle.GetComponent<Button>() == null || toggle.GetComponent<Image>() == null)
                throw new MissingComponentException("CurrentSubmoduleToggle Button/Image is missing.");
            if (viewport == null || viewport.GetComponent<Image>() == null)
                throw new MissingComponentException("Submodule ListViewport Image is missing.");
            if (scrollbar == null || scrollbar.GetComponent<Scrollbar>() == null || scrollbar.GetComponent<Image>() == null)
                throw new MissingComponentException("Submodule VerticalScrollbar is missing.");

            curtainHandle.GetComponent<Image>().raycastTarget = true;
            toggle.GetComponent<Image>().raycastTarget = true;
            viewport.GetComponent<Image>().raycastTarget = true;
            scrollbar.GetComponent<Image>().raycastTarget = true;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("SetupConceptRoomStatusHud: Added the root GraphicRaycaster and repaired accordion input.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static GameObject BuildPrefabHierarchy()
    {
        GameObject root = CreateRectObject(RootName, null);
        ConfigureRoot(root);
        ConceptRoomStatusHudView view = root.AddComponent<ConceptRoomStatusHudView>();
        ConceptRoomStatusHudController controller = root.AddComponent<ConceptRoomStatusHudController>();
        BuildVisualHierarchy(root.transform, view, controller);
        EnsurePauseControls(root);
        return root;
    }

    private static void ConfigureRoot(GameObject root)
    {
        root.name = RootName;
        root.transform.localScale = Vector3.one;
        Stretch(root.GetComponent<RectTransform>());

        Canvas canvas = GetOrAdd<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = GetOrAdd<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        CanvasGroup group = GetOrAdd<CanvasGroup>(root);
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;
        group.ignoreParentGroups = true;

        GraphicRaycaster raycaster = GetOrAdd<GraphicRaycaster>(root);
        raycaster.ignoreReversedGraphics = true;
        raycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;
    }

    private static void BuildVisualHierarchy(
        Transform root,
        ConceptRoomStatusHudView view,
        ConceptRoomStatusHudController controller)
    {
        RectTransform safeArea = CreateRect("SafeArea", root);
        safeArea.anchorMin = new Vector2(0f, 1f);
        safeArea.anchorMax = new Vector2(1f, 1f);
        safeArea.pivot = new Vector2(0.5f, 1f);
        safeArea.offsetMin = new Vector2(20f, -470f);
        safeArea.offsetMax = new Vector2(-20f, -12f);

        RectTransform curtainContent = CreateRect("CurtainContent", safeArea);
        Stretch(curtainContent);
        CanvasGroup curtainContentGroup = curtainContent.gameObject.AddComponent<CanvasGroup>();
        curtainContentGroup.alpha = 1f;
        curtainContentGroup.interactable = true;
        curtainContentGroup.blocksRaycasts = true;
        curtainContentGroup.ignoreParentGroups = false;

        RectTransform metricsDock = CreateRect("MetricsDock", curtainContent);
        metricsDock.anchorMin = new Vector2(0f, 1f);
        metricsDock.anchorMax = new Vector2(1f, 1f);
        metricsDock.pivot = new Vector2(0.5f, 1f);
        metricsDock.offsetMin = new Vector2(0f, -66f);
        metricsDock.offsetMax = Vector2.zero;

        RectTransform roomCard = CreateCard(metricsDock, "RoomCard", 0f, 0.195f, RoomCardColor);
        AddShadow(roomCard.gameObject, new Color(0f, 0f, 0f, 0.35f), new Vector2(0f, -3f));
        CreateAccentStrip(roomCard, VioletColor);
        TMP_Text roomName = CreateText(roomCard, "RoomName", "Mechatronics", 22f, FontStyles.Bold,
            TextAlignmentOptions.Left, PrimaryTextColor, 0.075f, 0.42f, 0.95f, 0.92f);
        TMP_Text status = CreateText(roomCard, "Status", "In progress", 14f, FontStyles.Normal,
            TextAlignmentOptions.Left, MutedTextColor, 0.075f, 0.08f, 0.95f, 0.42f);

        RectTransform scoreCard = CreateCard(metricsDock, "ScoreCard", 0.202f, 0.365f, CardColor);
        AddShadow(scoreCard.gameObject, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -3f));
        TMP_Text score = CreateText(scoreCard, "Score", "Points  0 / 10", 20f, FontStyles.Bold,
            TextAlignmentOptions.Left, PrimaryTextColor, 0.065f, 0.43f, 0.95f, 0.93f);
        TMP_Text badge = CreateText(scoreCard, "BadgeRequirement", "Badge needs  ≥ 5", 13f, FontStyles.Normal,
            TextAlignmentOptions.Left, MutedTextColor, 0.065f, 0.07f, 0.95f, 0.43f);

        RectTransform progressCard = CreateCard(metricsDock, "ProgressCard", 0.372f, 0.64f, ProgressCardColor);
        AddShadow(progressCard.gameObject, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -3f));
        CreateText(progressCard, "ProgressLabel", "YARN PROGRESS", 12f, FontStyles.Bold,
            TextAlignmentOptions.Left, MutedTextColor, 0.055f, 0.56f, 0.30f, 0.92f);
        TMP_Text progressText = CreateText(progressCard, "ProgressValue", "0%", 19f, FontStyles.Bold,
            TextAlignmentOptions.Right, PrimaryTextColor, 0.75f, 0.50f, 0.945f, 0.94f);
        RectTransform progressTrack = CreateRoundedImage("ProgressTrack", progressCard,
            new Color(0.018f, 0.035f, 0.06f, 0.92f), new Vector2(0.055f, 0.15f),
            new Vector2(0.945f, 0.43f), Vector2.zero, Vector2.zero);
        Image progressFill = CreateRoundedImage("ProgressFill", progressTrack, AccentColor,
            Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero).GetComponent<Image>();
        progressFill.fillAmount = 0f;

        RectTransform timeCard = CreateCard(metricsDock, "TimeCard", 0.647f, 0.79f, CardColor);
        AddShadow(timeCard.gameObject, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -3f));
        CreateText(timeCard, "TimeCaption", "THIS VISIT", 12f, FontStyles.Bold,
            TextAlignmentOptions.Left, MutedTextColor, 0.07f, 0.58f, 0.93f, 0.91f);
        TMP_Text elapsed = CreateText(timeCard, "Elapsed", "Time  00:00", 20f, FontStyles.Bold,
            TextAlignmentOptions.Left, PrimaryTextColor, 0.07f, 0.10f, 0.93f, 0.61f);

        RectTransform accuracyCard = CreateCard(metricsDock, "AccuracyCard", 0.797f, 1f, CardColor);
        AddShadow(accuracyCard.gameObject, new Color(0f, 0f, 0f, 0.28f), new Vector2(0f, -3f));
        TMP_Text accuracy = CreateText(accuracyCard, "Accuracy", "Accuracy  —", 19f, FontStyles.Bold,
            TextAlignmentOptions.Left, PrimaryTextColor, 0.06f, 0.43f, 0.95f, 0.93f);
        TMP_Text submissions = CreateText(accuracyCard, "Submissions", "Correct / tries  0 / 0", 13f,
            FontStyles.Normal, TextAlignmentOptions.Left, MutedTextColor, 0.06f, 0.07f, 0.95f, 0.43f);

        RectTransform banner = CreateRoundedImage("BlockingBanner", curtainContent,
            new Color(0.31f, 0.18f, 0.045f, 0.98f), new Vector2(0.24f, 1f),
            new Vector2(0.76f, 1f), new Vector2(0f, -108f), new Vector2(0f, -74f));
        AddShadow(banner.gameObject, new Color(0f, 0f, 0f, 0.36f), new Vector2(0f, -3f));
        TMP_Text bannerText = CreateText(banner, "Message",
            "Daily review pending: return to Marry before continuing.", 15f, FontStyles.Bold,
            TextAlignmentOptions.Center, new Color(1f, 0.90f, 0.68f, 1f), 0.025f, 0.08f, 0.975f, 0.92f);
        banner.gameObject.SetActive(false);

        RectTransform submoduleDock = CreateRect("SubmoduleDock", curtainContent);
        submoduleDock.anchorMin = new Vector2(0.5f, 1f);
        submoduleDock.anchorMax = new Vector2(0.5f, 1f);
        submoduleDock.pivot = new Vector2(0.5f, 1f);
        submoduleDock.sizeDelta = new Vector2(620f, 336f);
        submoduleDock.anchoredPosition = new Vector2(0f, -80f);

        RectTransform toggleRect = CreateRoundedImage("CurrentSubmoduleToggle", submoduleDock, DropdownColor,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-310f, -50f), new Vector2(310f, 0f));
        Image toggleImage = toggleRect.GetComponent<Image>();
        toggleImage.raycastTarget = true;
        AddShadow(toggleRect.gameObject, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -4f));
        Button toggleButton = toggleRect.gameObject.AddComponent<Button>();
        toggleButton.targetGraphic = toggleImage;
        toggleButton.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock toggleColors = toggleButton.colors;
        toggleColors.normalColor = Color.white;
        toggleColors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        toggleColors.pressedColor = new Color(0.83f, 0.88f, 0.96f, 1f);
        toggleColors.disabledColor = new Color(0.72f, 0.72f, 0.78f, 0.62f);
        toggleColors.colorMultiplier = 1f;
        toggleButton.colors = toggleColors;

        RectTransform currentBadge = CreateRoundedImage("CurrentBadge", toggleRect,
            new Color(0.21f, 0.74f, 0.88f, 0.95f), new Vector2(0.022f, 0.18f),
            new Vector2(0.17f, 0.82f), Vector2.zero, Vector2.zero);
        CreateText(currentBadge, "Label", "CURRENT", 12f, FontStyles.Bold, TextAlignmentOptions.Center,
            new Color(0.025f, 0.09f, 0.13f, 1f), 0.05f, 0.06f, 0.95f, 0.94f);
        TMP_Text currentTopic = CreateText(toggleRect, "CurrentTopic", "Not started", 18f, FontStyles.Bold,
            TextAlignmentOptions.Left, PrimaryTextColor, 0.195f, 0.12f, 0.75f, 0.88f);
        RectTransform countBadge = CreateRoundedImage("CountBadge", toggleRect,
            new Color(0.35f, 0.28f, 0.58f, 0.95f), new Vector2(0.77f, 0.18f),
            new Vector2(0.89f, 0.82f), Vector2.zero, Vector2.zero);
        TMP_Text topicCount = CreateText(countBadge, "TopicCount", "0 / 7", 14f, FontStyles.Bold,
            TextAlignmentOptions.Center, PrimaryTextColor, 0.04f, 0.05f, 0.96f, 0.95f);
        TMP_Text toggleIcon = CreateText(toggleRect, "ToggleIcon", "+", 24f, FontStyles.Bold,
            TextAlignmentOptions.Center, AccentColor, 0.91f, 0.08f, 0.98f, 0.92f);

        RectTransform expandedPanel = CreateRoundedImage("ExpandedSubmodulePanel", submoduleDock, ExpandedColor,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-310f, -326f),
            new Vector2(310f, -58f));
        AddShadow(expandedPanel.gameObject, new Color(0f, 0f, 0f, 0.50f), new Vector2(0f, -5f));
        CreateText(expandedPanel, "PanelTitle", "SUBMODULE MAP", 15f, FontStyles.Bold,
            TextAlignmentOptions.Left, AccentColor, 0.035f, 0.84f, 0.35f, 0.96f);
        TMP_Text expandedSummary = CreateText(expandedPanel, "Summary", "0 complete  •  1 active  •  6 remaining",
            13f, FontStyles.Normal, TextAlignmentOptions.Right, MutedTextColor, 0.34f, 0.84f, 0.965f, 0.96f);

        RectTransform viewport = CreateRoundedImage("ListViewport", expandedPanel,
            new Color(0.02f, 0.025f, 0.06f, 0.34f), new Vector2(0.03f, 0.055f),
            new Vector2(0.925f, 0.80f), Vector2.zero, Vector2.zero);
        viewport.GetComponent<Image>().raycastTarget = true;
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform scrollbarRect = CreateRoundedImage("VerticalScrollbar", expandedPanel,
            new Color(0.025f, 0.035f, 0.075f, 0.92f), new Vector2(0.94f, 0.055f),
            new Vector2(0.975f, 0.80f), Vector2.zero, Vector2.zero);
        Image scrollbarTrack = scrollbarRect.GetComponent<Image>();
        scrollbarTrack.raycastTarget = true;

        RectTransform slidingArea = CreateRect("Sliding Area", scrollbarRect);
        Stretch(slidingArea);
        slidingArea.offsetMin = new Vector2(2f, 2f);
        slidingArea.offsetMax = new Vector2(-2f, -2f);

        RectTransform handleRect = CreateRoundedImage("Handle", slidingArea,
            new Color(0.30f, 0.78f, 0.91f, 0.98f), Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        Image handleImage = handleRect.GetComponent<Image>();
        handleImage.raycastTarget = true;

        Scrollbar scrollbar = scrollbarRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handleRect;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.value = 1f;
        scrollbar.size = 0.34f;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock scrollbarColors = scrollbar.colors;
        scrollbarColors.normalColor = Color.white;
        scrollbarColors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
        scrollbarColors.pressedColor = new Color(0.80f, 0.90f, 0.98f, 1f);
        scrollbarColors.disabledColor = new Color(0.58f, 0.62f, 0.72f, 0.56f);
        scrollbar.colors = scrollbarColors;

        RectTransform content = CreateRect("ListContent", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(3, 3, 3, 3);
        layout.spacing = 5f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        RectTransform rowRect = CreateRoundedImage("SubmoduleRowTemplate", content,
            new Color(0.10f, 0.12f, 0.20f, 0.86f), Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero);
        LayoutElement rowLayout = rowRect.gameObject.AddComponent<LayoutElement>();
        rowLayout.minHeight = 36f;
        rowLayout.preferredHeight = 36f;
        rowLayout.flexibleHeight = 0f;
        RectTransform statePill = CreateRoundedImage("StatePill", rowRect,
            new Color(0.37f, 0.41f, 0.53f, 1f), new Vector2(0.015f, 0.16f),
            new Vector2(0.135f, 0.84f), Vector2.zero, Vector2.zero);
        TMP_Text stateText = CreateText(statePill, "State", "NEXT", 10f, FontStyles.Bold,
            TextAlignmentOptions.Center, new Color(0.035f, 0.05f, 0.08f, 1f), 0.04f, 0.03f, 0.96f, 0.97f);
        TMP_Text rowTitle = CreateText(rowRect, "Title", "Submodule title", 15f, FontStyles.Normal,
            TextAlignmentOptions.Left, MutedTextColor, 0.16f, 0.08f, 0.975f, 0.92f);
        ConceptRoomSubmoduleHudRow row = rowRect.gameObject.AddComponent<ConceptRoomSubmoduleHudRow>();
        Assign(row, "background", rowRect.GetComponent<Image>());
        Assign(row, "statePill", statePill.GetComponent<Image>());
        Assign(row, "stateText", stateText);
        Assign(row, "titleText", rowTitle);
        rowRect.gameObject.SetActive(false);

        ScrollRect scrollRect = expandedPanel.gameObject.AddComponent<ScrollRect>();
        scrollRect.content = content;
        scrollRect.viewport = viewport;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        scrollRect.scrollSensitivity = 28f;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scrollRect.verticalScrollbarSpacing = 0f;
        expandedPanel.gameObject.SetActive(false);

        RectTransform curtainLip = CreateRoundedImage("CurtainLip", safeArea,
            new Color(0.22f, 0.82f, 0.92f, 0.92f), new Vector2(0f, 1f),
            new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
        curtainLip.GetComponent<Image>().raycastTarget = false;

        RectTransform curtainHandle = CreateRoundedImage("CurtainHandle", safeArea, DropdownColor,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
        curtainHandle.pivot = new Vector2(0.5f, 1f);
        curtainHandle.sizeDelta = new Vector2(168f, 30f);
        curtainHandle.anchoredPosition = new Vector2(0f, -2f);
        Image curtainHandleImage = curtainHandle.GetComponent<Image>();
        curtainHandleImage.raycastTarget = true;
        AddShadow(curtainHandle.gameObject, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -3f));
        CreateRoundedImage("Accent", curtainHandle, VioletColor, new Vector2(0.08f, 0.86f),
            new Vector2(0.92f, 1f), Vector2.zero, Vector2.zero);
        TMP_Text curtainToggleText = CreateText(curtainHandle, "Label", "HIDE HUD  ^", 13f,
            FontStyles.Bold, TextAlignmentOptions.Center, PrimaryTextColor, 0.06f, 0.08f, 0.94f, 0.82f);
        Button curtainToggleButton = curtainHandle.gameObject.AddComponent<Button>();
        curtainToggleButton.targetGraphic = curtainHandleImage;
        curtainToggleButton.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock curtainColors = curtainToggleButton.colors;
        curtainColors.normalColor = Color.white;
        curtainColors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        curtainColors.pressedColor = new Color(0.82f, 0.88f, 0.96f, 1f);
        curtainColors.disabledColor = new Color(0.72f, 0.72f, 0.78f, 0.62f);
        curtainToggleButton.colors = curtainColors;

        Assign(view, "roomNameText", roomName);
        Assign(view, "statusText", status);
        Assign(view, "scoreText", score);
        Assign(view, "badgeRequirementText", badge);
        Assign(view, "progressText", progressText);
        Assign(view, "progressFill", progressFill);
        Assign(view, "elapsedText", elapsed);
        Assign(view, "accuracyText", accuracy);
        Assign(view, "submissionsText", submissions);
        Assign(view, "submoduleDock", submoduleDock);
        Assign(view, "submoduleToggleButton", toggleButton);
        Assign(view, "topicCountText", topicCount);
        Assign(view, "currentTopicText", currentTopic);
        Assign(view, "submoduleToggleIconText", toggleIcon);
        Assign(view, "expandedSummaryText", expandedSummary);
        Assign(view, "submoduleExpandedRoot", expandedPanel.gameObject);
        Assign(view, "submoduleListContent", content);
        Assign(view, "submoduleRowTemplate", row);
        Assign(view, "submoduleScrollRect", scrollRect);
        Assign(view, "submoduleScrollbar", scrollbar);
        Assign(view, "blockingBannerRoot", banner.gameObject);
        Assign(view, "blockingBannerText", bannerText);
        Assign(view, "curtainContent", curtainContent);
        Assign(view, "curtainContentCanvasGroup", curtainContentGroup);
        Assign(view, "curtainToggleButton", curtainToggleButton);
        Assign(view, "curtainToggleText", curtainToggleText);
        AssignFloat(view, "normalDockY", -80f);
        AssignFloat(view, "blockedDockY", -122f);
        AssignFloat(view, "curtainTransitionDuration", 0.18f);
        AssignFloat(view, "curtainHiddenOffsetY", 196f);
        AssignColor(view, "normalAccent", AccentColor);
        AssignColor(view, "successAccent", new Color(0.39f, 0.88f, 0.57f, 1f));
        AssignColor(view, "warningAccent", WarningColor);
        AssignColor(view, "mutedText", MutedTextColor);
        AssignString(view, "emptyValue", "—");
        AssignString(view, "scoreLabel", "Points");
        AssignString(view, "badgeLabel", "Badge");
        AssignString(view, "timeLabel", "Time");
        AssignString(view, "accuracyLabel", "Accuracy");
        AssignString(view, "submissionsLabel", "Correct / tries");
        AssignString(view, "curtainHideLabel", "HIDE HUD  ^");
        AssignString(view, "curtainShowLabel", "SHOW HUD  v");
        Assign(controller, "view", view);
    }

    /// <summary>
    /// Adds only missing pause objects/components. It intentionally never changes any existing
    /// HUD RectTransform, color, text style, or curtain value.
    /// </summary>
    private static void EnsurePauseControls(GameObject root)
    {
        if (root == null)
            return;

        Transform timeCard = root.transform.Find(
            "SafeArea/CurtainContent/MetricsDock/TimeCard");
        if (timeCard == null)
            throw new MissingReferenceException("Concept-room HUD TimeCard was not found.");

        Transform existingPauseButton = timeCard.Find("PauseButton");
        RectTransform pauseButtonRect;
        if (existingPauseButton == null)
        {
            pauseButtonRect = CreateRoundedImage(
                "PauseButton",
                timeCard,
                new Color(0.35f, 0.28f, 0.58f, 0.98f),
                Vector2.one,
                Vector2.one,
                new Vector2(-40f, -38f),
                new Vector2(-6f, -4f));
            pauseButtonRect.GetComponent<Image>().raycastTarget = true;
            AddShadow(
                pauseButtonRect.gameObject,
                new Color(0f, 0f, 0f, 0.38f),
                new Vector2(0f, -2f));
            CreateText(
                pauseButtonRect,
                "Label",
                "II",
                15f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrimaryTextColor,
                0.08f,
                0.06f,
                0.92f,
                0.94f);
        }
        else
        {
            pauseButtonRect = existingPauseButton.GetComponent<RectTransform>();
            if (pauseButtonRect == null)
            {
                throw new MissingReferenceException(
                    "Concept-room HUD PauseButton exists but is not a UI RectTransform.");
            }
        }

        Image pauseButtonImage = GetOrAdd<Image>(pauseButtonRect.gameObject);
        pauseButtonImage.raycastTarget = true;
        Button pauseButton = GetOrAdd<Button>(pauseButtonRect.gameObject);
        pauseButton.targetGraphic = pauseButtonImage;
        pauseButton.navigation = new Navigation { mode = Navigation.Mode.None };
        if (existingPauseButton == null)
        {
            ColorBlock colors = pauseButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            colors.pressedColor = new Color(0.80f, 0.86f, 0.96f, 1f);
            colors.disabledColor = new Color(0.62f, 0.62f, 0.72f, 0.55f);
            pauseButton.colors = colors;
        }

        Transform existingOverlay = root.transform.Find("PauseOverlay");
        RectTransform overlayRect;
        if (existingOverlay == null)
        {
            overlayRect = CreateRect("PauseOverlay", root.transform);
            Stretch(overlayRect);

            Canvas overlayCanvas = overlayRect.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = short.MaxValue;

            GraphicRaycaster overlayRaycaster = overlayRect.gameObject.AddComponent<GraphicRaycaster>();
            overlayRaycaster.ignoreReversedGraphics = true;
            overlayRaycaster.blockingObjects = GraphicRaycaster.BlockingObjects.None;

            CanvasGroup overlayGroup = overlayRect.gameObject.AddComponent<CanvasGroup>();
            overlayGroup.alpha = 1f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;
            overlayGroup.ignoreParentGroups = true;

            Image overlayImage = overlayRect.gameObject.AddComponent<Image>();
            overlayImage.color = new Color(0.012f, 0.018f, 0.045f, 0.86f);
            overlayImage.raycastTarget = true;

            Button overlayButton = overlayRect.gameObject.AddComponent<Button>();
            overlayButton.targetGraphic = overlayImage;
            overlayButton.transition = Selectable.Transition.None;
            overlayButton.navigation = new Navigation { mode = Navigation.Mode.None };

        }
        else
        {
            overlayRect = existingOverlay.GetComponent<RectTransform>();
            if (overlayRect == null)
            {
                throw new MissingReferenceException(
                    "Concept-room HUD PauseOverlay exists but is not a UI RectTransform.");
            }
        }

        RectTransform resumeRect = EnsurePauseCardContents(overlayRect);
        overlayRect.SetAsLastSibling();
        Canvas existingCanvas = GetOrAdd<Canvas>(overlayRect.gameObject);
        existingCanvas.overrideSorting = true;
        existingCanvas.sortingOrder = short.MaxValue;
        GetOrAdd<GraphicRaycaster>(overlayRect.gameObject);
        CanvasGroup existingOverlayGroup = GetOrAdd<CanvasGroup>(overlayRect.gameObject);
        existingOverlayGroup.ignoreParentGroups = true;

        Image overlayBlockerImage = GetOrAdd<Image>(overlayRect.gameObject);
        overlayBlockerImage.raycastTarget = true;
        Button overlayBlocker = GetOrAdd<Button>(overlayRect.gameObject);
        overlayBlocker.targetGraphic = overlayBlockerImage;
        overlayBlocker.transition = Selectable.Transition.None;
        overlayBlocker.navigation = new Navigation { mode = Navigation.Mode.None };

        Image resumeTarget = GetOrAdd<Image>(resumeRect.gameObject);
        resumeTarget.raycastTarget = true;
        Button resume = GetOrAdd<Button>(resumeRect.gameObject);
        resume.targetGraphic = resumeTarget;
        resume.navigation = new Navigation { mode = Navigation.Mode.None };

        ConceptRoomPauseController pauseController = GetOrAdd<ConceptRoomPauseController>(root);
        Assign(pauseController, "pauseButton", pauseButton);
        Assign(pauseController, "pauseOverlayRoot", overlayRect.gameObject);
        Assign(pauseController, "pauseOverlayBlocker", overlayBlocker);
        Assign(pauseController, "resumeButton", resume);

        overlayRect.gameObject.SetActive(false);
    }

    /// <summary>
    /// Repairs only missing pause-card children. Existing RectTransforms, text, colors, and
    /// button styling are left untouched so this remains safe for a manually tuned prefab.
    /// </summary>
    private static RectTransform EnsurePauseCardContents(RectTransform overlayRect)
    {
        Transform existingPanel = overlayRect.Find("PauseCard");
        RectTransform panel;
        if (existingPanel == null)
        {
            panel = CreateRoundedImage(
                "PauseCard",
                overlayRect,
                new Color(0.075f, 0.085f, 0.17f, 0.99f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-220f, -118f),
                new Vector2(220f, 118f));
            AddShadow(panel.gameObject, new Color(0f, 0f, 0f, 0.62f), new Vector2(0f, -7f));
        }
        else
        {
            panel = existingPanel.GetComponent<RectTransform>();
            if (panel == null)
            {
                throw new MissingReferenceException(
                    "Concept-room HUD PauseCard exists but is not a UI RectTransform.");
            }
        }

        if (panel.Find("Accent") == null)
        {
            RectTransform accent = CreateRoundedImage(
                "Accent",
                panel,
                AccentColor,
                new Vector2(0.16f, 0.90f),
                new Vector2(0.84f, 0.94f),
                Vector2.zero,
                Vector2.zero);
            accent.GetComponent<Image>().raycastTarget = false;
        }

        if (panel.Find("Title") == null)
        {
            CreateText(
                panel,
                "Title",
                "PAUSED",
                32f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                PrimaryTextColor,
                0.08f,
                0.63f,
                0.92f,
                0.88f);
        }

        if (panel.Find("Message") == null)
        {
            CreateText(
                panel,
                "Message",
                "Timer stopped  ·  scene frozen",
                15f,
                FontStyles.Normal,
                TextAlignmentOptions.Center,
                MutedTextColor,
                0.08f,
                0.46f,
                0.92f,
                0.64f);
        }

        Transform existingResume = panel.Find("ResumeButton");
        RectTransform resumeRect;
        if (existingResume == null)
        {
            resumeRect = CreateRoundedImage(
                "ResumeButton",
                panel,
                new Color(0.22f, 0.82f, 0.92f, 1f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(-112f, 24f),
                new Vector2(112f, 76f));
            Image resumeImage = resumeRect.GetComponent<Image>();
            resumeImage.raycastTarget = true;
            Button resumeButton = resumeRect.gameObject.AddComponent<Button>();
            resumeButton.targetGraphic = resumeImage;
            resumeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock resumeColors = resumeButton.colors;
            resumeColors.normalColor = Color.white;
            resumeColors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            resumeColors.pressedColor = new Color(0.78f, 0.88f, 0.94f, 1f);
            resumeColors.disabledColor = new Color(0.60f, 0.70f, 0.75f, 0.55f);
            resumeButton.colors = resumeColors;
        }
        else
        {
            resumeRect = existingResume.GetComponent<RectTransform>();
            if (resumeRect == null)
            {
                throw new MissingReferenceException(
                    "Concept-room HUD ResumeButton exists but is not a UI RectTransform.");
            }
        }

        if (resumeRect.Find("Label") == null)
        {
            CreateText(
                resumeRect,
                "Label",
                "RESUME",
                19f,
                FontStyles.Bold,
                TextAlignmentOptions.Center,
                new Color(0.025f, 0.09f, 0.13f, 1f),
                0.08f,
                0.08f,
                0.92f,
                0.92f);
        }

        return resumeRect;
    }

    private static bool EnsureSceneInstance(Scene scene, GameObject prefab)
    {
        ConceptRoomStatusHudController existing = FindInScene<ConceptRoomStatusHudController>(scene);
        bool changed = false;

        if (existing == null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
                return false;

            instance.name = RootName;
            existing = instance.GetComponent<ConceptRoomStatusHudController>();
            changed = true;
        }

        RoomSessionCoordinator coordinator = FindInScene<RoomSessionCoordinator>(scene);
        if (existing != null && coordinator != null)
        {
            SerializedObject serialized = new SerializedObject(existing);
            SerializedProperty property = serialized.FindProperty("coordinator");
            if (property != null && property.objectReferenceValue != coordinator)
            {
                property.objectReferenceValue = coordinator;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
        }

        return changed;
    }

    private static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }
        return null;
    }

    private static RectTransform CreateCard(Transform parent, string name, float minX, float maxX, Color color)
    {
        return CreateRoundedImage(name, parent, color, new Vector2(minX, 0f),
            new Vector2(maxX, 1f), Vector2.zero, Vector2.zero);
    }

    private static void CreateAccentStrip(Transform parent, Color color)
    {
        CreateRoundedImage("AccentStrip", parent, color, new Vector2(0f, 0.12f),
            new Vector2(0.018f, 0.88f), new Vector2(5f, 0f), new Vector2(5f, 0f));
    }

    private static RectTransform CreateRoundedImage(
        string name,
        Transform parent,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (rounded != null)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
        }
        return rect;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string name,
        string value,
        float fontSize,
        FontStyles fontStyle,
        TextAlignmentOptions alignment,
        Color color,
        float minX,
        float minY,
        float maxX,
        float maxY)
    {
        RectTransform rect = CreateRect(name, parent);
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontSizeMin = Mathf.Max(9f, fontSize - 5f);
        text.fontSizeMax = fontSize;
        text.enableAutoSizing = true;
        text.fontStyle = fontStyle;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static GameObject CreateRectObject(string name, Transform parent)
    {
        var gameObject = new GameObject(name, typeof(RectTransform));
        if (parent != null)
            gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        return CreateRectObject(name, parent).GetComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void AddShadow(GameObject gameObject, Color color, Vector2 distance)
    {
        Shadow shadow = gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        shadow.useGraphicAlpha = true;
    }

    private static void DestroyVisualChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.GetChild(i).gameObject);
    }

    private static T GetOrAdd<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void Assign(Object target, string propertyName, Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Missing serialized property '{propertyName}' on {target.GetType().Name}.");
            return;
        }

        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignFloat(Object target, string propertyName, float value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Missing serialized property '{propertyName}' on {target.GetType().Name}.");
            return;
        }

        property.floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignColor(Object target, string propertyName, Color value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Missing serialized property '{propertyName}' on {target.GetType().Name}.");
            return;
        }

        property.colorValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignString(Object target, string propertyName, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null)
        {
            Debug.LogError($"SetupConceptRoomStatusHud: Missing serialized property '{propertyName}' on {target.GetType().Name}.");
            return;
        }

        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureAssetFolder(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}
#endif
