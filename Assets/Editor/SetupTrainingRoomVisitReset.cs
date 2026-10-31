#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Checks the saved HUD's visit-reset controls and starts the corresponding Play Mode smoke test.</summary>
public static class SetupTrainingRoomVisitReset
{
    public const string PrefabPath = "Assets/Prefab/UI/ConceptRoomStatusHUD.prefab";
    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/RoomMechantronics.unity", "Assets/Scenes/RoomIoT.unity",
        "Assets/Scenes/RoomCPS.unity", "Assets/Scenes/RoomBigData.unity",
        "Assets/Scenes/ProjectIntroductionRoom.unity", "Assets/Scenes/ConferenceRoom.unity",
        "Assets/Scenes/FunctionModelingRoom.unity", "Assets/Scenes/ConceptDevelopmentRoom.unity",
        "Assets/Scenes/ConceptTestRoom.unity"
    };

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

    private static SerializedProperty Required(SerializedObject serialized, string name)
    {
        return serialized.FindProperty(name) ?? throw new InvalidOperationException($"Missing serialized field {name}.");
    }
}
#endif
