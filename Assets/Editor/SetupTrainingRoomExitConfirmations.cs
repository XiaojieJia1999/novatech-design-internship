#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Creates one editable exit-confirmation prefab and installs it incrementally in Level 1-10.
/// Existing room hierarchies and scene-authored layout values are preserved.
/// </summary>
public static class SetupTrainingRoomExitConfirmations
{
    public const string PrefabPath = "Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab";
    private const string RootName = "TrainingRoomExitConfirmDialog";
    private const string CanvasName = "ExitConfirmCanvas";

    private sealed class RoomConfig
    {
        public readonly int Level;
        public readonly string ScenePath;
        public readonly string DestinationScene;
        public readonly string PreferredEscapeOwner;

        public RoomConfig(int level, string scenePath, string destinationScene, string preferredEscapeOwner)
        {
            Level = level;
            ScenePath = scenePath;
            DestinationScene = destinationScene;
            PreferredEscapeOwner = preferredEscapeOwner;
        }
    }

    private static readonly RoomConfig[] Rooms =
    {
        new RoomConfig(1, "Assets/Scenes/Dialogue/dialogue1.unity", "Room1", "DialogueControl"),
        new RoomConfig(2, "Assets/Scenes/RoomMechantronics.unity", "GameScene2", "RoomCoordinator"),
        new RoomConfig(3, "Assets/Scenes/RoomIoT.unity", "GameScene2", "RoomCoordinator"),
        new RoomConfig(4, "Assets/Scenes/RoomCPS.unity", "GameScene2", "RoomCoordinator"),
        new RoomConfig(5, "Assets/Scenes/RoomBigData.unity", "GameScene2", "RoomCoordinator"),
        new RoomConfig(6, "Assets/Scenes/ProjectIntroductionRoom.unity", "GameSceneProject", "Main Camera"),
        new RoomConfig(7, "Assets/Scenes/ConferenceRoom.unity", "GameSceneProject", "RequirementGenerationRoot"),
        new RoomConfig(8, "Assets/Scenes/FunctionModelingRoom.unity", "GameSceneProject", "FunctionModelingRoot"),
        new RoomConfig(9, "Assets/Scenes/ConceptDevelopmentRoom.unity", "GameSceneProject", "Engineer"),
        new RoomConfig(10, "Assets/Scenes/ConceptTestRoom.unity", "GameSceneProject", "Engineer")
    };

    [MenuItem("Tools/Game-based Learning/Level 1-10/Install Exit Confirmations")]
    public static void Execute()
    {
        EnsureSafeEditorState();
        EnsurePrefab();

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            throw new InvalidOperationException($"Could not load {PrefabPath}.");

        int changedSceneCount = 0;
        foreach (RoomConfig room in Rooms)
        {
            Scene scene = SceneManager.GetSceneByPath(room.ScenePath);
            bool openedByInstaller = !scene.IsValid() || !scene.isLoaded;
            if (openedByInstaller)
                scene = EditorSceneManager.OpenScene(room.ScenePath, OpenSceneMode.Additive);

            try
            {
                if (scene.isDirty)
                    throw new InvalidOperationException($"{room.ScenePath} has unsaved changes. No changes were made to that scene.");

                if (InstallInScene(room, scene, prefab))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changedSceneCount++;
                }
            }
            finally
            {
                if (openedByInstaller && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ValidateInstallation();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Debug.Log(
            $"SetupTrainingRoomExitConfirmations: installed or repaired Level 1-10 exit confirmations. " +
            $"Changed {changedSceneCount} scene(s) without rebuilding room hierarchies.");
    }

    [MenuItem("Tools/Game-based Learning/Level 1-10/Validate Exit Confirmations")]
    public static void ValidateInstallation()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            throw new InvalidOperationException($"Missing {PrefabPath}.");

        ValidateDialog(prefab.GetComponent<TrainingRoomExitConfirmDialog>(), PrefabPath);

        foreach (RoomConfig room in Rooms)
        {
            Scene scene = SceneManager.GetSceneByPath(room.ScenePath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(room.ScenePath, OpenSceneMode.Additive);

            try
            {
                ValidateScene(room, scene);
            }
            finally
            {
                if (openedForValidation && scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        Debug.Log("SetupTrainingRoomExitConfirmations: validation passed for the prefab and all Level 1-10 scenes.");
    }

    /// <summary>
    /// Runs a non-destructive modal-state smoke check in the currently playing training scene.
    /// It never invokes Escape.ConfirmExit, changes scenes, or writes player progress.
    /// </summary>
    public static void RunPlayModeSmoke()
    {
        if (!EditorApplication.isPlaying)
            throw new InvalidOperationException("RunPlayModeSmoke requires Play Mode.");

        TrainingRoomExitConfirmDialog[] dialogs = UnityEngine.Object.FindObjectsByType<TrainingRoomExitConfirmDialog>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);
        if (dialogs.Length != 1)
            throw new InvalidOperationException($"Expected one runtime exit dialog; found {dialogs.Length}.");

        TrainingRoomExitConfirmDialog dialog = dialogs[0];
        float originalTimeScale = Time.timeScale;
        bool originalAudioPause = AudioListener.pause;
        int confirmCount = 0;

        if (originalTimeScale <= 0f)
            throw new InvalidOperationException("The scene was already paused before the exit-dialog smoke check.");

        if (!dialog.Show(() => confirmCount++))
            throw new InvalidOperationException("The exit dialog could not open in Play Mode.");
        if (!dialog.IsOpen
            || !dialog.PanelRoot.activeInHierarchy
            || !dialog.PauseController.IsPaused
            || !Mathf.Approximately(Time.timeScale, 0f)
            || !AudioListener.pause)
        {
            throw new InvalidOperationException("Opening the exit dialog did not freeze the expected runtime state.");
        }

        dialog.Cancel();
        if (dialog.IsOpen
            || dialog.PanelRoot.activeSelf
            || dialog.PauseController.IsPaused
            || !Mathf.Approximately(Time.timeScale, originalTimeScale)
            || AudioListener.pause != originalAudioPause
            || confirmCount != 0)
        {
            throw new InvalidOperationException("Cancelling the exit dialog did not restore the original runtime state.");
        }

        if (!dialog.Show(() => confirmCount++))
            throw new InvalidOperationException("The exit dialog could not reopen in Play Mode.");
        dialog.Confirm();
        dialog.Confirm();
        if (dialog.IsOpen
            || dialog.PanelRoot.activeSelf
            || dialog.PauseController.IsPaused
            || !Mathf.Approximately(Time.timeScale, originalTimeScale)
            || AudioListener.pause != originalAudioPause
            || confirmCount != 1)
        {
            throw new InvalidOperationException("Confirming the exit dialog was not restored and dispatched exactly once.");
        }

        Debug.Log(
            $"SetupTrainingRoomExitConfirmations: Play Mode smoke passed in '{SceneManager.GetActiveScene().name}'.");
    }

    private static void EnsureSafeEditorState()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before installing Level 1-10 exit confirmations.");

        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            Scene loadedScene = SceneManager.GetSceneAt(index);
            if (loadedScene.IsValid() && loadedScene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Save the currently open scene '{loadedScene.path}' before installing exit confirmations. " +
                    "No scene was changed.");
            }
        }
    }

    private static void EnsurePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            bool changed = EnsurePrefabStartsHidden();
            existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            ValidateDialog(existing.GetComponent<TrainingRoomExitConfirmDialog>(), PrefabPath);
            Debug.Log(changed
                ? $"SetupTrainingRoomExitConfirmations: set the existing editable prefab hidden by default at {PrefabPath}."
                : $"SetupTrainingRoomExitConfirmations: preserved existing editable prefab at {PrefabPath}.");
            return;
        }

        Scene previewScene = EditorSceneManager.NewPreviewScene();
        GameObject root = null;
        try
        {
            root = BuildPrefabHierarchy();
            SceneManager.MoveGameObjectToScene(root, previewScene);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
            EditorSceneManager.ClosePreviewScene(previewScene);
        }

        GameObject created = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        ValidateDialog(created == null ? null : created.GetComponent<TrainingRoomExitConfirmDialog>(), PrefabPath);
        Debug.Log($"SetupTrainingRoomExitConfirmations: created editable prefab at {PrefabPath}.");
    }

    private static bool EnsurePrefabStartsHidden()
    {
        GameObject prefabContents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            TrainingRoomExitConfirmDialog dialog =
                prefabContents.GetComponent<TrainingRoomExitConfirmDialog>();
            if (dialog == null || dialog.PanelRoot == null)
                throw new InvalidOperationException($"Exit-confirmation panel binding is missing in {PrefabPath}.");

            if (!dialog.PanelRoot.activeSelf)
                return false;

            dialog.PanelRoot.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(prefabContents, PrefabPath);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.SaveAssets();
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabContents);
        }
    }

    private static GameObject BuildPrefabHierarchy()
    {
        GameObject root = new GameObject(
            RootName,
            typeof(TrainingRoomExitConfirmDialog),
            typeof(ConceptRoomPauseController));

        GameObject canvasRoot = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));
        canvasRoot.transform.SetParent(root.transform, false);

        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = short.MaxValue;

        CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform canvasRect = canvasRoot.GetComponent<RectTransform>();
        SetFullStretch(canvasRect);

        Image blockerImage = canvasRoot.GetComponent<Image>();
        blockerImage.color = new Color(0.01f, 0.018f, 0.035f, 0.82f);
        blockerImage.raycastTarget = true;

        Button blockerButton = canvasRoot.GetComponent<Button>();
        blockerButton.targetGraphic = blockerImage;
        blockerButton.transition = Selectable.Transition.None;
        Navigation blockerNavigation = blockerButton.navigation;
        blockerNavigation.mode = Navigation.Mode.None;
        blockerButton.navigation = blockerNavigation;

        GameObject dialogCard = CreatePanel(
            "Dialog",
            canvasRoot.transform,
            new Color(0.055f, 0.085f, 0.145f, 0.985f));
        SetCenteredRect(dialogCard.GetComponent<RectTransform>(), new Vector2(840f, 380f), Vector2.zero);
        Outline dialogOutline = dialogCard.AddComponent<Outline>();
        dialogOutline.effectColor = new Color(0.22f, 0.82f, 0.92f, 0.9f);
        dialogOutline.effectDistance = new Vector2(3f, -3f);
        dialogOutline.useGraphicAlpha = false;

        TMP_Text prompt = CreateText(
            "PromptText",
            dialogCard.transform,
            "Leave this level?\n\nThe current step in progress will be lost.",
            42f,
            FontStyles.Bold);
        prompt.color = new Color(0.95f, 0.975f, 1f, 1f);
        prompt.alignment = TextAlignmentOptions.Center;
        prompt.enableWordWrapping = true;
        SetCenteredRect(prompt.rectTransform, new Vector2(720f, 180f), new Vector2(0f, 62f));

        Button confirmButton = CreateButton(
            "ConfirmButton",
            dialogCard.transform,
            "LEAVE",
            new Vector2(-150f, -112f),
            new Color(0.78f, 0.30f, 0.24f, 1f));
        Button cancelButton = CreateButton(
            "CancelButton",
            dialogCard.transform,
            "STAY",
            new Vector2(150f, -112f),
            new Color(0.12f, 0.48f, 0.68f, 1f));

        Navigation confirmNavigation = confirmButton.navigation;
        confirmNavigation.mode = Navigation.Mode.Explicit;
        confirmNavigation.selectOnRight = cancelButton;
        confirmButton.navigation = confirmNavigation;

        Navigation cancelNavigation = cancelButton.navigation;
        cancelNavigation.mode = Navigation.Mode.Explicit;
        cancelNavigation.selectOnLeft = confirmButton;
        cancelButton.navigation = cancelNavigation;

        TrainingRoomExitConfirmDialog dialog = root.GetComponent<TrainingRoomExitConfirmDialog>();
        ConceptRoomPauseController pauseController = root.GetComponent<ConceptRoomPauseController>();
        AssignObject(dialog, "panelRoot", canvasRoot);
        AssignObject(dialog, "confirmButton", confirmButton);
        AssignObject(dialog, "cancelButton", cancelButton);
        AssignObject(dialog, "pauseController", pauseController);

        AssignObject(pauseController, "pauseButton", null);
        AssignObject(pauseController, "pauseOverlayRoot", canvasRoot);
        AssignObject(pauseController, "pauseOverlayBlocker", blockerButton);
        AssignObject(pauseController, "resumeButton", cancelButton);
        AssignBool(pauseController, "pauseAudio", true);

        canvasRoot.SetActive(false);
        return root;
    }

    private static bool InstallInScene(RoomConfig room, Scene scene, GameObject prefab)
    {
        bool changed = false;
        List<Escape> escapes = FindSceneComponents<Escape>(scene).ToList();
        if (escapes.Count == 0)
            throw new InvalidOperationException($"{room.ScenePath} has no Escape component.");

        Escape primary = escapes.FirstOrDefault(item => item.gameObject.name == room.PreferredEscapeOwner)
            ?? escapes[0];

        if (escapes.Count > 1)
        {
            if (room.Level != 7)
                throw new InvalidOperationException($"{room.ScenePath} unexpectedly has {escapes.Count} Escape components.");

            foreach (Escape duplicate in escapes)
            {
                if (duplicate == primary)
                    continue;
                UnityEngine.Object.DestroyImmediate(duplicate);
                changed = true;
            }
        }

        List<TrainingRoomExitConfirmDialog> dialogs =
            FindSceneComponents<TrainingRoomExitConfirmDialog>(scene).ToList();
        if (dialogs.Count > 1)
            throw new InvalidOperationException($"{room.ScenePath} has multiple exit-confirmation dialogs.");

        TrainingRoomExitConfirmDialog dialog = dialogs.FirstOrDefault();
        if (dialog == null)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
                throw new InvalidOperationException($"Could not instantiate {PrefabPath} in {room.ScenePath}.");
            instance.name = RootName;
            dialog = instance.GetComponent<TrainingRoomExitConfirmDialog>();
            changed = true;
        }

        SerializedObject serializedEscape = new SerializedObject(primary);
        SerializedProperty requireProperty = RequireProperty(serializedEscape, "requireExitConfirmation");
        SerializedProperty dialogProperty = RequireProperty(serializedEscape, "exitConfirmDialog");
        if (!requireProperty.boolValue)
        {
            requireProperty.boolValue = true;
            changed = true;
        }
        if (dialogProperty.objectReferenceValue != dialog)
        {
            dialogProperty.objectReferenceValue = dialog;
            changed = true;
        }
        serializedEscape.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(primary);
        EditorUtility.SetDirty(dialog);
        ValidateScene(room, scene);
        return changed;
    }

    private static void ValidateScene(RoomConfig room, Scene scene)
    {
        Escape[] escapes = FindSceneComponents<Escape>(scene).ToArray();
        if (escapes.Length != 1)
            throw new InvalidOperationException($"{room.ScenePath} must contain exactly one Escape component; found {escapes.Length}.");

        Escape escape = escapes[0];
        if (!string.Equals(escape.sceneName, room.DestinationScene, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{room.ScenePath} Escape destination is '{escape.sceneName}', expected '{room.DestinationScene}'.");
        }

        SerializedObject serializedEscape = new SerializedObject(escape);
        if (!RequireProperty(serializedEscape, "requireExitConfirmation").boolValue)
            throw new InvalidOperationException($"{room.ScenePath} does not require exit confirmation.");

        TrainingRoomExitConfirmDialog assignedDialog =
            RequireProperty(serializedEscape, "exitConfirmDialog").objectReferenceValue
                as TrainingRoomExitConfirmDialog;
        TrainingRoomExitConfirmDialog[] dialogs =
            FindSceneComponents<TrainingRoomExitConfirmDialog>(scene).ToArray();
        if (dialogs.Length != 1 || assignedDialog == null || assignedDialog != dialogs[0])
            throw new InvalidOperationException($"{room.ScenePath} does not have one correctly assigned exit-confirmation dialog.");

        if (assignedDialog.gameObject.scene != scene)
            throw new InvalidOperationException($"{room.ScenePath} references an exit dialog from another scene.");

        string prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(assignedDialog.gameObject);
        if (!string.Equals(prefabPath, PrefabPath, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"{room.ScenePath} exit dialog is not an instance of {PrefabPath}.");

        ValidateDialog(assignedDialog, room.ScenePath);
    }

    private static void ValidateDialog(TrainingRoomExitConfirmDialog dialog, string context)
    {
        if (dialog == null
            || dialog.PanelRoot == null
            || dialog.ConfirmButton == null
            || dialog.CancelButton == null
            || dialog.PauseController == null)
        {
            throw new InvalidOperationException($"Exit-confirmation bindings are incomplete in {context}.");
        }

        if (dialog.PanelRoot.activeSelf)
            throw new InvalidOperationException($"Exit-confirmation panel must be hidden by default in {context}.");

        Canvas canvas = dialog.PanelRoot.GetComponent<Canvas>();
        GraphicRaycaster raycaster = dialog.PanelRoot.GetComponent<GraphicRaycaster>();
        TMP_Text prompt = dialog.PanelRoot.transform.Find("Dialog/PromptText")?.GetComponent<TMP_Text>();
        if (canvas == null
            || raycaster == null
            || canvas.sortingOrder != short.MaxValue
            || prompt == null
            || string.IsNullOrWhiteSpace(prompt.text))
        {
            throw new InvalidOperationException($"Exit-confirmation visual hierarchy is incomplete in {context}.");
        }

        SerializedObject serializedPause = new SerializedObject(dialog.PauseController);
        if (RequireProperty(serializedPause, "pauseOverlayRoot").objectReferenceValue != dialog.PanelRoot
            || RequireProperty(serializedPause, "resumeButton").objectReferenceValue != dialog.CancelButton)
        {
            throw new InvalidOperationException($"Exit-confirmation pause bindings are incomplete in {context}.");
        }
    }

    private static IEnumerable<T> FindSceneComponents<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true));
    }

    private static GameObject CreatePanel(string name, Transform parent, Color color)
    {
        GameObject panel = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        panel.transform.SetParent(parent, false);
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        return panel;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string value,
        float fontSize,
        FontStyles fontStyle)
    {
        GameObject textObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Vector2 anchoredPosition,
        Color normalColor)
    {
        GameObject buttonObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        SetCenteredRect(buttonObject.GetComponent<RectTransform>(), new Vector2(240f, 76f), anchoredPosition);

        Image image = buttonObject.GetComponent<Image>();
        image.color = Color.white;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = normalColor;
        colors.highlightedColor = Color.Lerp(normalColor, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(normalColor, Color.black, 0.2f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(normalColor.r, normalColor.g, normalColor.b, 0.35f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        Outline outline = buttonObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.9f, 1f, 0.65f);
        outline.effectDistance = new Vector2(2f, -2f);

        TMP_Text text = CreateText("Text", buttonObject.transform, label, 30f, FontStyles.Bold);
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        SetFullStretch(text.rectTransform);
        return button;
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 size, Vector2 anchoredPosition)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
    }

    private static void SetFullStretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void AssignObject(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = RequireProperty(serializedObject, propertyName);
        property.objectReferenceValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignBool(UnityEngine.Object target, string propertyName, bool value)
    {
        SerializedObject serializedObject = new SerializedObject(target);
        SerializedProperty property = RequireProperty(serializedObject, propertyName);
        property.boolValue = value;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty RequireProperty(SerializedObject serializedObject, string propertyName)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            throw new InvalidOperationException(
                $"{serializedObject.targetObject.GetType().Name} is missing serialized property '{propertyName}'.");
        }
        return property;
    }
}
#endif
