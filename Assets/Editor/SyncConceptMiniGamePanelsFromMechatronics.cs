#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class SyncConceptMiniGamePanelsFromMechatronics
{
    private const string SourceScenePath = "Assets/Scenes/RoomMechantronics.unity";

    private static readonly string[] TargetScenePaths =
    {
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    private static readonly string[] AllConceptScenePaths =
    {
        SourceScenePath,
        "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity",
        "Assets/Scenes/RoomBigData.unity"
    };

    private static readonly string[] PanelNames =
    {
        "HotSpot",
        "SequenceUI",
        "AssemblyUI",
        "MultipleChoiceUI",
        "TransitionPanel"
    };

    [MenuItem("Tools/Training/Sync Concept Mini Game Panels From Mechatronics")]
    public static void Execute()
    {
        Scene sourceScene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);
        HideFeedbackRegions(sourceScene);
        EditorSceneManager.MarkSceneDirty(sourceScene);
        EditorSceneManager.SaveScene(sourceScene);

        foreach (string targetScenePath in TargetScenePaths)
            SyncTargetScene(sourceScene, targetScenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SyncConceptMiniGamePanelsFromMechatronics: cloned Mechatronics mini-game panels into IoT, CPS and BigData.");
    }

    [MenuItem("Tools/Training/Rebind Concept Mini Game References")]
    public static void RebindExistingReferencesOnly()
    {
        foreach (string scenePath in AllConceptScenePaths)
            RebindExistingScene(scenePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SyncConceptMiniGamePanelsFromMechatronics: rebound existing mini-game references for all concept rooms.");
    }

    private static void RebindExistingScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        RoomSessionCoordinator coordinator = FindComponentInScene<RoomSessionCoordinator>(scene);
        if (coordinator == null)
        {
            Debug.LogError($"SyncConceptMiniGamePanelsFromMechatronics: RoomSessionCoordinator not found in {scenePath}.");
            return;
        }

        RebindCoordinator(scene, coordinator);
        HideFeedbackRegions(scene);

        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"SyncConceptMiniGamePanelsFromMechatronics: rebound existing references in {scenePath}.");
    }

    private static void SyncTargetScene(Scene sourceScene, string targetScenePath)
    {
        Scene targetScene = EditorSceneManager.OpenScene(targetScenePath, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(targetScene);

        Canvas targetCanvas = ResolveCanvas(targetScene);
        RoomSessionCoordinator coordinator = FindComponentInScene<RoomSessionCoordinator>(targetScene);

        if (targetCanvas == null)
        {
            Debug.LogError($"SyncConceptMiniGamePanelsFromMechatronics: Canvas not found in {targetScenePath}.");
            EditorSceneManager.CloseScene(targetScene, true);
            return;
        }

        if (coordinator == null)
        {
            Debug.LogError($"SyncConceptMiniGamePanelsFromMechatronics: RoomSessionCoordinator not found in {targetScenePath}.");
            EditorSceneManager.CloseScene(targetScene, true);
            return;
        }

        RemoveExistingTargetPanels(targetScene);

        foreach (string panelName in PanelNames)
            ClonePanel(sourceScene, targetCanvas.transform, panelName);

        RebindCoordinator(targetScene, coordinator);
        HideFeedbackRegions(targetScene);

        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(targetScene);
        EditorSceneManager.SaveScene(targetScene);
        EditorSceneManager.CloseScene(targetScene, true);
        Debug.Log($"SyncConceptMiniGamePanelsFromMechatronics: synced {targetScenePath}.");
    }

    private static void ClonePanel(Scene sourceScene, Transform targetCanvas, string panelName)
    {
        Transform sourcePanel = FindTransformByName(sourceScene, panelName);
        if (sourcePanel == null)
        {
            Debug.LogError($"SyncConceptMiniGamePanelsFromMechatronics: source panel '{panelName}' not found.");
            return;
        }

        GameObject clone = Object.Instantiate(sourcePanel.gameObject, targetCanvas);
        clone.name = panelName;
        clone.transform.SetSiblingIndex(Mathf.Clamp(sourcePanel.GetSiblingIndex(), 0, targetCanvas.childCount - 1));
        clone.SetActive(sourcePanel.gameObject.activeSelf);
        EditorUtility.SetDirty(clone);
    }

    private static void RemoveExistingTargetPanels(Scene targetScene)
    {
        var panels = new List<GameObject>();
        foreach (string panelName in PanelNames)
        {
            foreach (Transform transform in FindTransformsByName(targetScene, panelName))
            {
                if (transform != null)
                    panels.Add(transform.gameObject);
            }
        }

        foreach (GameObject panel in panels)
        {
            if (panel != null)
                Object.DestroyImmediate(panel);
        }
    }

    private static void RebindCoordinator(Scene scene, RoomSessionCoordinator coordinator)
    {
        Transform hotspotPanel = FindTransformByName(scene, "HotSpot") ?? FindTransformByName(scene, "HotspotUI");
        Transform sequencePanel = FindTransformByName(scene, "SequenceUI");
        Transform assemblyPanel = FindTransformByName(scene, "AssemblyUI");
        Transform choicePanel = FindTransformByName(scene, "MultipleChoiceUI");
        RectTransform transition = FindTransformByName(scene, "TransitionPanel") as RectTransform;

        HotspotMinigameController hotspot = FindComponentInPanel<HotspotMinigameController>(scene, "HotSpot")
            ?? FindComponentInPanel<HotspotMinigameController>(scene, "HotspotUI")
            ?? FindComponentByObjectName<HotspotMinigameController>(scene, "HotspotController")
            ?? FindComponentInScene<HotspotMinigameController>(scene);
        SequenceMinigameController sequence = FindComponentInPanel<SequenceMinigameController>(scene, "SequenceUI")
            ?? FindComponentByObjectName<SequenceMinigameController>(scene, "SequenceController")
            ?? FindComponentInScene<SequenceMinigameController>(scene);
        AssemblyMinigameController assembly = FindComponentInPanel<AssemblyMinigameController>(scene, "AssemblyUI")
            ?? FindComponentByObjectName<AssemblyMinigameController>(scene, "AssemblyController")
            ?? FindComponentInScene<AssemblyMinigameController>(scene);
        MultipleChoiceMinigameController choice = FindComponentInPanel<MultipleChoiceMinigameController>(scene, "MultipleChoiceUI")
            ?? FindComponentByObjectName<MultipleChoiceMinigameController>(scene, "MultipleChoiceController")
            ?? FindComponentInScene<MultipleChoiceMinigameController>(scene);

        coordinator.hotspotController = hotspot;
        coordinator.sequenceController = sequence;
        coordinator.assemblyController = assembly;
        coordinator.choiceController = choice;

        coordinator.hotspotPanel = hotspotPanel != null ? hotspotPanel.gameObject : (hotspot != null ? hotspot.gameObject : null);
        coordinator.sequencePanel = sequencePanel != null ? sequencePanel.gameObject : (sequence != null ? sequence.gameObject : null);
        coordinator.assemblyPanel = assemblyPanel != null ? assemblyPanel.gameObject : (assembly != null ? assembly.gameObject : null);
        coordinator.choicePanel = choicePanel != null ? choicePanel.gameObject : (choice != null ? choice.gameObject : null);
        coordinator.transitionPanel = transition != null ? transition.gameObject : null;

        coordinator.transitionText = FindNamedChildComponent<TMP_Text>(transition, "TransitionText")
            ?? (transition != null ? transition.GetComponentInChildren<TMP_Text>(true) : null);
        coordinator.continueButton = FindNamedChildComponent<Button>(transition, "ContinueButton")
            ?? (transition != null ? transition.GetComponentInChildren<Button>(true) : null);

        BindHotspotController(hotspot, hotspotPanel);
        BindSequenceController(sequence, sequencePanel);
        BindAssemblyController(assembly, assemblyPanel);
        BindMultipleChoiceController(choice, choicePanel);

        EnsureAttemptsDisplay(hotspot != null ? hotspot.attemptsText : null);
        EnsureAttemptsDisplay(sequence != null ? sequence.attemptsText : null);
        EnsureAttemptsDisplay(assembly != null ? assembly.attemptsText : null);
        EnsureAttemptsDisplay(choice != null ? choice.attemptsText : null);
    }

    private static void BindHotspotController(HotspotMinigameController controller, Transform panel)
    {
        if (controller == null)
            return;

        Transform root = panel != null ? panel : controller.transform;
        Transform itemScrollView = FindDescendant(root, "ItemScrollView");
        Transform systemScrollView = FindDescendant(root, "SystemFunctionScrollView");

        controller.scrollContent = FindViewportContent(itemScrollView) ?? controller.scrollContent;
        controller.systemFunctionScrollView = systemScrollView != null
            ? systemScrollView.gameObject
            : controller.systemFunctionScrollView;
        controller.systemFunctionContainer = FindViewportContent(systemScrollView) ?? controller.systemFunctionContainer;
        controller.instructionText = FindNamedChildComponent<TMP_Text>(root, "InstructionText") ?? controller.instructionText;
        controller.feedbackText = FindNamedChildComponent<TMP_Text>(root, "FeedbackText") ?? controller.feedbackText;
        controller.submitButton = FindNamedChildComponent<Button>(root, "SubmitButton") ?? controller.submitButton;
        controller.attemptsText = FindNamedChildComponent<TMP_Text>(root, "AttemptsText") ?? controller.attemptsText;

        EditorUtility.SetDirty(controller);
    }

    private static void BindSequenceController(SequenceMinigameController controller, Transform panel)
    {
        if (controller == null)
            return;

        Transform root = panel != null ? panel : controller.transform;
        Transform cardScrollView = FindDescendant(root, "CardScrollView");

        controller.cardContainer = FindViewportContent(cardScrollView) ?? controller.cardContainer;
        controller.instructionText = FindNamedChildComponent<TMP_Text>(root, "InstructionText") ?? controller.instructionText;
        controller.feedbackText = FindNamedChildComponent<TMP_Text>(root, "FeedbackText") ?? controller.feedbackText;
        controller.submitButton = FindNamedChildComponent<Button>(root, "SubmitButton") ?? controller.submitButton;
        controller.attemptsText = FindNamedChildComponent<TMP_Text>(root, "AttemptsText") ?? controller.attemptsText;

        EditorUtility.SetDirty(controller);
    }

    private static void BindAssemblyController(AssemblyMinigameController controller, Transform panel)
    {
        if (controller == null)
            return;

        Transform root = panel != null ? panel : controller.transform;
        Transform modulePaletteScrollView = FindDescendant(root, "ModulePaletteScrollView");

        controller.modulePalette = FindViewportContent(modulePaletteScrollView) ?? controller.modulePalette;
        controller.workspace = FindNamedChildComponent<RectTransform>(root, "Workspace") ?? controller.workspace;
        controller.edgeLayer = FindNamedChildComponent<RectTransform>(root, "EdgeLayer") ?? controller.edgeLayer;
        controller.instructionText = FindNamedChildComponent<TMP_Text>(root, "InstructionText") ?? controller.instructionText;
        controller.feedbackText = FindNamedChildComponent<TMP_Text>(root, "FeedbackText") ?? controller.feedbackText;
        controller.submitButton = FindNamedChildComponent<Button>(root, "SubmitButton") ?? controller.submitButton;
        controller.clearConnectionsButton = FindNamedChildComponent<Button>(root, "ClearConnectionsButton") ?? controller.clearConnectionsButton;
        controller.attemptsText = FindNamedChildComponent<TMP_Text>(root, "AttemptsText") ?? controller.attemptsText;

        if (controller.edgeLayer == null && controller.workspace != null)
            controller.edgeLayer = controller.workspace;

        EditorUtility.SetDirty(controller);
    }

    private static void BindMultipleChoiceController(MultipleChoiceMinigameController controller, Transform panel)
    {
        if (controller == null)
            return;

        Transform root = panel != null ? panel : controller.transform;

        controller.rootPanel = root as RectTransform ?? controller.rootPanel;
        controller.optionContainer = FindNamedChildComponent<RectTransform>(root, "OptionContainer") ?? controller.optionContainer;
        controller.instructionText = FindNamedChildComponent<TMP_Text>(root, "InstructionText") ?? controller.instructionText;
        controller.questionText = FindNamedChildComponent<TMP_Text>(root, "QuestionText") ?? controller.questionText;
        controller.feedbackText = FindNamedChildComponent<TMP_Text>(root, "FeedbackText") ?? controller.feedbackText;
        controller.submitButton = FindNamedChildComponent<Button>(root, "SubmitButton") ?? controller.submitButton;
        controller.attemptsText = FindNamedChildComponent<TMP_Text>(root, "AttemptsText") ?? controller.attemptsText;

        EditorUtility.SetDirty(controller);
    }

    private static RectTransform FindViewportContent(Transform scrollView)
    {
        if (scrollView == null)
            return null;

        Transform viewport = scrollView.Find("Viewport");
        Transform content = viewport != null ? viewport.Find("Content") : null;

        if (content == null)
        {
            foreach (Transform transform in scrollView.GetComponentsInChildren<Transform>(true))
            {
                if (transform != null
                    && transform.name == "Content"
                    && transform.parent != null
                    && transform.parent.name == "Viewport")
                {
                    content = transform;
                    break;
                }
            }
        }

        return content as RectTransform;
    }

    private static Transform FindDescendant(Transform root, string childName)
    {
        if (root == null)
            return null;

        foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
        {
            if (transform != null && transform.name == childName)
                return transform;
        }

        return null;
    }

    private static T FindComponentByObjectName<T>(Scene scene, string objectName) where T : Component
    {
        Transform transform = FindTransformByName(scene, objectName);
        return transform != null ? transform.GetComponentInChildren<T>(true) : null;
    }

    private static void EnsureAttemptsDisplay(TMP_Text attemptsText)
    {
        if (attemptsText == null)
            return;

        if (attemptsText.GetComponent<AttemptsHeartDisplay>() == null)
            attemptsText.gameObject.AddComponent<AttemptsHeartDisplay>();

        EditorUtility.SetDirty(attemptsText.gameObject);
    }

    private static Canvas ResolveCanvas(Scene scene)
    {
        foreach (Canvas canvas in FindComponentsInScene<Canvas>(scene))
        {
            if (canvas != null && canvas.name == "Canvas")
                return canvas;
        }

        foreach (Canvas canvas in FindComponentsInScene<Canvas>(scene))
        {
            if (canvas == null)
                continue;

            foreach (string panelName in PanelNames)
            {
                if (canvas.transform.Find(panelName) != null)
                    return canvas;
            }
        }

        Canvas[] canvases = FindComponentsInScene<Canvas>(scene);
        return canvases.Length > 0 ? canvases[0] : null;
    }

    private static T FindComponentInPanel<T>(Scene scene, string panelName) where T : Component
    {
        Transform panel = FindTransformByName(scene, panelName);
        return panel != null ? panel.GetComponentInChildren<T>(true) : null;
    }

    private static T FindNamedChildComponent<T>(Transform root, string childName) where T : Component
    {
        if (root == null)
            return null;

        foreach (T component in root.GetComponentsInChildren<T>(true))
        {
            if (component != null && component.name == childName)
                return component;
        }

        return null;
    }

    private static Transform FindTransformByName(Scene scene, string name)
    {
        foreach (Transform transform in FindTransformsByName(scene, name))
            return transform;

        return null;
    }

    private static List<Transform> FindTransformsByName(Scene scene, string name)
    {
        var matches = new List<Transform>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform != null && transform.name == name)
                    matches.Add(transform);
            }
        }

        return matches;
    }

    private static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }

        return null;
    }

    private static T[] FindComponentsInScene<T>(Scene scene) where T : Component
    {
        var components = new List<T>();
        foreach (GameObject root in scene.GetRootGameObjects())
            components.AddRange(root.GetComponentsInChildren<T>(true));

        return components.ToArray();
    }

    private static void HideFeedbackRegions(Scene scene)
    {
        foreach (HotspotMinigameController controller in FindComponentsInScene<HotspotMinigameController>(scene))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (SequenceMinigameController controller in FindComponentsInScene<SequenceMinigameController>(scene))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (AssemblyMinigameController controller in FindComponentsInScene<AssemblyMinigameController>(scene))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (MultipleChoiceMinigameController controller in FindComponentsInScene<MultipleChoiceMinigameController>(scene))
            ProductDesignMiniGameUi.SetFeedbackRegionVisible(controller.feedbackText, false);

        foreach (Transform transform in FindTransformsByName(scene, "FeedbackRegionBackplate"))
            transform.gameObject.SetActive(false);
    }
}
#endif
