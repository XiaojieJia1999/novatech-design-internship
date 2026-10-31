#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class SetupEditableTeachingScreens
{
    private const string IotRoomScenePath = "Assets/Scenes/RoomIoT.unity";

    [MenuItem("Tools/Training/Apply IoT Dialogue Highlight Scene Style")]
    public static void ApplyIotDialogueHighlightSceneStyle()
    {
        Scene roomScene = SceneManager.GetSceneByPath(IotRoomScenePath);
        bool openedForEdit = !roomScene.IsValid() || !roomScene.isLoaded;
        if (openedForEdit)
        {
            roomScene = EditorSceneManager.OpenScene(IotRoomScenePath, OpenSceneMode.Additive);
        }

        try
        {
            ConceptTeachingPlayer teachingPlayer = null;
            GameObject[] roots = roomScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length && teachingPlayer == null; i++)
            {
                teachingPlayer = roots[i].GetComponentInChildren<ConceptTeachingPlayer>(true);
            }

            if (teachingPlayer == null)
            {
                throw new InvalidOperationException(
                    "RoomIoT: ConceptTeachingPlayer was not found; dialogue-highlight style was not applied.");
            }

            Color targetColor = new Color(1f, 0.78f, 0.10f, 0.92f);
            bool changed = teachingPlayer.dialogueHighlightFilamentColor != targetColor
                || !Mathf.Approximately(teachingPlayer.dialogueHighlightPulseSpeed, 4.2f)
                || !Mathf.Approximately(teachingPlayer.dialogueHighlightScaleAmount, 0.012f)
                || !Mathf.Approximately(teachingPlayer.dialogueHighlightOutlineDistance, 3f);
            if (changed)
            {
                teachingPlayer.dialogueHighlightFilamentColor = targetColor;
                teachingPlayer.dialogueHighlightPulseSpeed = 4.2f;
                teachingPlayer.dialogueHighlightScaleAmount = 0.012f;
                teachingPlayer.dialogueHighlightOutlineDistance = 3f;
                EditorUtility.SetDirty(teachingPlayer);
                EditorSceneManager.MarkSceneDirty(roomScene);
                if (!EditorSceneManager.SaveScene(roomScene))
                {
                    throw new InvalidOperationException("RoomIoT: failed to save dialogue-highlight scene style.");
                }
            }
        }
        finally
        {
            if (openedForEdit && roomScene.IsValid() && roomScene.isLoaded)
            {
                EditorSceneManager.CloseScene(roomScene, true);
            }
        }

        Debug.Log("SetupEditableTeachingScreens: RoomIoT dialogue-highlight style matches the other training rooms.");
    }
}
#endif
