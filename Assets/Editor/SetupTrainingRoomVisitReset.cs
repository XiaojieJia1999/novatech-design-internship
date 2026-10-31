#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Adds visit-reset controls to the existing shared HUD without regenerating any room or HUD content.</summary>
public static class SetupTrainingRoomVisitReset
{
    public const string PrefabPath = "Assets/Prefab/UI/ConceptRoomStatusHUD.prefab";
    private const string TimeCardPath = "SafeArea/CurtainContent/MetricsDock/TimeCard";
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/RoomMechantronics.unity", "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity", "Assets/Scenes/RoomBigData.unity",
        "Assets/Scenes/ProjectIntroductionRoom.unity", "Assets/Scenes/ConferenceRoom.unity",
        "Assets/Scenes/FunctionModelingRoom.unity", "Assets/Scenes/ConceptDevelopmentRoom.unity",
        "Assets/Scenes/ConceptTestRoom.unity"
    };

    [MenuItem("Tools/Game-based Learning/Level 2-10/Add Visit Reset (Preserve HUD Layout)")]
    public static void Execute()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before installing visit-reset controls.");

        PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
        bool isOpenStage = stage != null && string.Equals(stage.assetPath, PrefabPath, StringComparison.OrdinalIgnoreCase);
        GameObject root = isOpenStage ? stage.prefabContentsRoot : PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            bool changed = Install(root);
            ValidateController(root.GetComponentInChildren<TrainingRoomResetController>(true), PrefabPath);
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
            }
            Debug.Log(changed
                ? "SetupTrainingRoomVisitReset: added editable reset controls; existing HUD objects and all scenes were preserved."
                : "SetupTrainingRoomVisitReset: existing reset controls and their manual styling were preserved.");
        }
        finally
        {
            if (!isOpenStage) PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static bool Install(GameObject root)
    {
        TrainingRoomResetController existing = root.GetComponentInChildren<TrainingRoomResetController>(true);
        if (existing != null)
        {
            // An installed hierarchy belongs to the user. Validation reports broken references;
            // it does not silently replace customized controls or confirmation text.
            ValidateController(existing, PrefabPath);
            return false;
        }

        Transform timeCard = root.transform.Find(TimeCardPath);
        Button pauseButton = timeCard == null ? null : timeCard.Find("PauseButton")?.GetComponent<Button>();
        if (pauseButton == null)
            throw new InvalidOperationException("The existing shared HUD PauseButton is missing.");
        if (timeCard.Find("ResetButton") != null || root.transform.Find("VisitResetControls") != null
            || root.transform.Find("ResetOverlay") != null)
            throw new InvalidOperationException("Unbound reset objects already exist. Resolve their bindings before installing.");

        // Copy only the new button's style from the live prefab. The original pause control,
        // time caption, card, and all scene overrides keep their exact serialized values.
        GameObject resetObject = UnityEngine.Object.Instantiate(pauseButton.gameObject, timeCard, false);
        resetObject.name = "ResetButton";
        Button resetButton = resetObject.GetComponent<Button>();
        resetButton.onClick = new Button.ButtonClickedEvent();
        resetButton.navigation = new Navigation { mode = Navigation.Mode.None };
        RectTransform pauseRect = pauseButton.GetComponent<RectTransform>();
        RectTransform resetRect = resetObject.GetComponent<RectTransform>();
        resetRect.sizeDelta = new Vector2(42f, pauseRect.sizeDelta.y);
        resetRect.anchoredPosition = pauseRect.anchoredPosition
            + Vector2.left * (pauseRect.sizeDelta.x * 0.5f + resetRect.sizeDelta.x * 0.5f + 8f);
        TMP_Text resetLabel = resetObject.GetComponentInChildren<TMP_Text>(true);
        if (resetLabel == null) throw new InvalidOperationException("PauseButton has no editable TMP label to copy.");
        resetLabel.text = "RESET";
        resetLabel.fontSize = 10f;
        resetLabel.enableAutoSizing = true;
        resetLabel.fontSizeMin = 8f;
        resetLabel.fontSizeMax = 10f;
        resetLabel.alignment = TextAlignmentOptions.Center;
        resetLabel.enableWordWrapping = false;

        GameObject controls = new GameObject("VisitResetControls", typeof(RectTransform));
        controls.transform.SetParent(root.transform, false);
        TrainingRoomResetController controller = controls.AddComponent<TrainingRoomResetController>();
        ConceptRoomPauseController pause = controls.AddComponent<ConceptRoomPauseController>();

        GameObject overlay = Panel("ResetOverlay", root.transform, new Color(0.07f, 0.05f, 0.03f, 0.78f));
        Stretch(overlay.GetComponent<RectTransform>());
        Canvas canvas = overlay.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = short.MaxValue;
        overlay.AddComponent<GraphicRaycaster>();
        CanvasGroup group = overlay.AddComponent<CanvasGroup>();
        group.ignoreParentGroups = true;
        Button blocker = overlay.AddComponent<Button>();
        blocker.targetGraphic = overlay.GetComponent<Image>();
        blocker.transition = Selectable.Transition.None;
        blocker.navigation = new Navigation { mode = Navigation.Mode.None };

        Color paper = timeCard.GetComponent<Image>() != null
            ? timeCard.GetComponent<Image>().color : new Color(1f, 0.976f, 0.925f, 1f);
        paper.a = 1f;
        GameObject card = Panel("Dialog", overlay.transform, paper);
        Center(card.GetComponent<RectTransform>(), new Vector2(840f, 480f), Vector2.zero);
        Image sourceImage = pauseButton.GetComponent<Image>();
        if (sourceImage != null)
        {
            card.GetComponent<Image>().sprite = sourceImage.sprite;
            card.GetComponent<Image>().type = sourceImage.type;
        }
        Shadow shadow = card.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        shadow.effectDistance = new Vector2(0f, -7f);
        Color ink = new Color(0.25f, 0.19f, 0.13f, 1f);
        TMP_Text title = Text("Title", card.transform, "Reset this visit?", 34f, ink, resetLabel.font);
        title.fontStyle = FontStyles.Bold;
        Center(title.rectTransform, new Vector2(744f, 54f), new Vector2(0f, 181f));
        TMP_Text prompt = Text("Prompt", card.transform,
            "Discard all progress made during this visit, including newly saved results, and return to the state you entered with?\n\nProgress and badges from before this visit will be kept.",
            24f, ink, resetLabel.font);
        Center(prompt.rectTransform, new Vector2(736f, 210f), new Vector2(0f, 41f));
        TMP_Text error = Text("Error", card.transform, "", 18f, new Color(0.65f, 0.19f, 0.15f, 1f), resetLabel.font);
        Center(error.rectTransform, new Vector2(736f, 62f), new Vector2(0f, -105f));
        error.gameObject.SetActive(false);

        Button cancel = DialogButton("CancelButton", card.transform, "CANCEL", -142f,
            new Color(0.26f, 0.39f, 0.44f, 1f), resetLabel.font, sourceImage);
        Button confirm = DialogButton("ConfirmButton", card.transform, "RESET VISIT", 142f,
            new Color(0.62f, 0.25f, 0.20f, 1f), resetLabel.font, sourceImage);
        cancel.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = confirm };
        confirm.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = cancel };

        Assign(controller, "resetButton", resetButton);
        Assign(controller, "panelRoot", overlay);
        Assign(controller, "titleText", title);
        Assign(controller, "promptText", prompt);
        Assign(controller, "errorText", error);
        Assign(controller, "confirmButton", confirm);
        Assign(controller, "cancelButton", cancel);
        Assign(controller, "pauseController", pause);
        Assign(pause, "pauseButton", null);
        Assign(pause, "pauseOverlayRoot", overlay);
        Assign(pause, "pauseOverlayBlocker", blocker);
        Assign(pause, "resumeButton", cancel);
        overlay.SetActive(false);
        return true;
    }

    [MenuItem("Tools/Game-based Learning/Level 2-10/Validate Visit Reset")]
    public static void ValidateInstallation()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Validate scene bindings outside Play Mode.");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null) throw new InvalidOperationException($"Missing {PrefabPath}.");
        ValidateController(prefab.GetComponentInChildren<TrainingRoomResetController>(true), PrefabPath);
        foreach (string path in ScenePaths)
        {
            Scene scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                TrainingRoomResetController[] controllers = scene.GetRootGameObjects()
                    .SelectMany(item => item.GetComponentsInChildren<TrainingRoomResetController>(true)).ToArray();
                if (controllers.Length != 1)
                    throw new InvalidOperationException($"{path} contains {controllers.Length} reset controllers; expected one.");
                ValidateController(controllers[0], path);
                if (controllers[0].ResetButton.gameObject.scene != scene || controllers[0].PanelRoot.scene != scene)
                    throw new InvalidOperationException($"{path} references reset controls in another scene.");
                if (!scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Escape>(true)).Any())
                    throw new InvalidOperationException($"{path} has no Escape component to cancel the reset dialog.");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }
        Debug.Log("SetupTrainingRoomVisitReset: prefab and all nine Level 2-10 scene bindings passed; no scene was saved.");
    }

    /// <summary>Only opens and cancels the modal; never dispatches reset, writes a save, or loads a scene.</summary>
    public static void RunPlayModeSmoke()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Modal smoke requires Play Mode.");
        TrainingRoomResetController[] controllers = UnityEngine.Object.FindObjectsByType<TrainingRoomResetController>(
            FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        if (controllers.Length != 1) throw new InvalidOperationException("Expected one runtime reset controller.");
        TrainingRoomResetController controller = controllers[0];
        float timeScale = Time.timeScale;
        bool audioPaused = AudioListener.pause;
        if (timeScale <= 0f) throw new InvalidOperationException("Unpause the scene before running modal smoke.");
        try
        {
            if (!controller.TryShow()) throw new InvalidOperationException("Reset dialog could not open; wait until room entry is ready.");
            if (!controller.IsOpen || !controller.PanelRoot.activeInHierarchy || !controller.PauseController.IsPaused
                || !Mathf.Approximately(Time.timeScale, 0f) || !AudioListener.pause)
                throw new InvalidOperationException("Reset confirmation failed to acquire the gameplay/audio freeze.");
            SerializedObject serialized = new SerializedObject(controller);
            string expected = Required(serialized, TrainingRoomVisitReset.IsReviewVisit ? "reviewPrompt" : "fullRunPrompt").stringValue;
            if (controller.PromptText.text != expected)
                throw new InvalidOperationException("Reset confirmation did not use the correct full/review copy.");
            if (!TrainingRoomResetController.TryCancelOpenDialog())
                throw new InvalidOperationException("ESC reset-dialog cancellation was not handled.");
            if (controller.IsOpen || controller.PanelRoot.activeSelf || controller.PauseController.IsPaused
                || !Mathf.Approximately(Time.timeScale, timeScale) || AudioListener.pause != audioPaused)
                throw new InvalidOperationException("Reset cancellation did not restore runtime state.");
            if (!TrainingRoomResetController.TryCancelOpenDialog() || !ConceptRoomPauseController.IsGameplayInputBlocked)
                throw new InvalidOperationException("Reset cancellation did not protect the close frame.");
            Debug.Log($"SetupTrainingRoomVisitReset: non-destructive modal smoke passed in {SceneManager.GetActiveScene().name}.");
        }
        finally
        {
            if (controller != null && controller.IsOpen) controller.Cancel();
        }
    }

    private static void ValidateController(TrainingRoomResetController controller, string context)
    {
        if (controller == null || controller.ResetButton == null || controller.PanelRoot == null
            || controller.TitleText == null || controller.PromptText == null || controller.ErrorText == null
            || controller.ConfirmButton == null || controller.CancelButton == null || controller.PauseController == null)
            throw new InvalidOperationException($"Incomplete visit-reset bindings in {context}.");
        if (controller.PanelRoot.activeSelf)
            throw new InvalidOperationException($"Reset confirmation must start hidden in {context}.");
        Canvas canvas = controller.PanelRoot.GetComponent<Canvas>();
        if (canvas == null || canvas.sortingOrder != short.MaxValue || !canvas.overrideSorting
            || controller.PanelRoot.GetComponent<GraphicRaycaster>() == null
            || controller.PanelRoot.GetComponent<Image>() == null || !controller.PanelRoot.GetComponent<Image>().raycastTarget)
            throw new InvalidOperationException($"Reset modal must block the whole screen above room UI in {context}.");
        SerializedObject pause = new SerializedObject(controller.PauseController);
        if (Required(pause, "pauseOverlayRoot").objectReferenceValue != controller.PanelRoot
            || Required(pause, "resumeButton").objectReferenceValue != controller.CancelButton
            || Required(pause, "pauseButton").objectReferenceValue != null)
            throw new InvalidOperationException($"Incorrect independent reset-pause bindings in {context}.");
        SerializedObject serialized = new SerializedObject(controller);
        foreach (string property in new[] { "fullRunTitle", "fullRunPrompt", "reviewTitle", "reviewPrompt", "resetFailedMessage" })
            if (string.IsNullOrWhiteSpace(Required(serialized, property).stringValue))
                throw new InvalidOperationException($"Reset confirmation has no {property} in {context}.");
        if (controller.ResetButton.onClick.GetPersistentEventCount() != 0
            || controller.ConfirmButton.onClick.GetPersistentEventCount() != 0)
            throw new InvalidOperationException($"Reset buttons have extra persistent handlers in {context}.");
    }

    private static GameObject Panel(string name, Transform parent, Color color)
    {
        GameObject result = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        result.transform.SetParent(parent, false);
        result.GetComponent<Image>().color = color;
        result.GetComponent<Image>().raycastTarget = true;
        return result;
    }

    private static TMP_Text Text(string name, Transform parent, string value, float size, Color color, TMP_FontAsset font)
    {
        GameObject result = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        result.transform.SetParent(parent, false);
        TMP_Text text = result.GetComponent<TMP_Text>();
        text.font = font != null ? font : TMP_Settings.defaultFontAsset;
        text.text = value;
        text.fontSize = size;
        text.enableWordWrapping = true;
        text.alignment = TextAlignmentOptions.Center;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static Button DialogButton(string name, Transform parent, string label, float x, Color color, TMP_FontAsset font, Image source)
    {
        GameObject result = Panel(name, parent, Color.white);
        Center(result.GetComponent<RectTransform>(), new Vector2(240f, 64f), new Vector2(x, -185f));
        Image image = result.GetComponent<Image>();
        if (source != null) { image.sprite = source.sprite; image.type = source.type; }
        Button button = result.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = Color.Lerp(color, Color.black, 0.2f);
        button.colors = colors;
        TMP_Text text = Text("Label", result.transform, label, 24f, Color.white, font);
        text.fontStyle = FontStyles.Bold;
        Stretch(text.rectTransform);
        return button;
    }

    private static void Center(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static void Assign(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        Required(serialized, name).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty Required(SerializedObject serialized, string name)
    {
        return serialized.FindProperty(name) ?? throw new InvalidOperationException($"Missing serialized field {name}.");
    }
}
#endif
