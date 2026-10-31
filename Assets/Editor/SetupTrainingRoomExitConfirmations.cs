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
/// Checks the exit-confirmation prefab and its bindings in the ten saved training scenes.
/// </summary>
public static class SetupTrainingRoomExitConfirmations
{
    public const string PrefabPath = "Assets/Prefab/UI/TrainingRoomExitConfirmDialog.prefab";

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
