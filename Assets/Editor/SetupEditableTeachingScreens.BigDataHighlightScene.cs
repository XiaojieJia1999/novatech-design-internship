#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class SetupEditableTeachingScreens
{
    private const string BigDataRoomScenePath = "Assets/Scenes/RoomBigData.unity";

    public static void ApplyBigDataDialogueHighlightSceneStyle()
    {
        Scene roomScene = SceneManager.GetSceneByPath(BigDataRoomScenePath);
        bool openedForEdit = !roomScene.IsValid() || !roomScene.isLoaded;
        if (openedForEdit)
        {
            roomScene = EditorSceneManager.OpenScene(BigDataRoomScenePath, OpenSceneMode.Additive);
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
                    "RoomBigData: ConceptTeachingPlayer was not found; dialogue-highlight style was not applied.");
            }

            teachingPlayer.dialogueHighlightFilamentColor = new Color(1f, 0.78f, 0.10f, 0.92f);
            teachingPlayer.dialogueHighlightPulseSpeed = 4.2f;
            teachingPlayer.dialogueHighlightScaleAmount = 0.012f;
            teachingPlayer.dialogueHighlightOutlineDistance = 3f;
            EditorUtility.SetDirty(teachingPlayer);
            EditorSceneManager.MarkSceneDirty(roomScene);
            if (!EditorSceneManager.SaveScene(roomScene))
            {
                throw new InvalidOperationException("RoomBigData: failed to save dialogue-highlight scene style.");
            }
        }
        finally
        {
            if (openedForEdit && roomScene.IsValid() && roomScene.isLoaded)
            {
                EditorSceneManager.CloseScene(roomScene, true);
            }
        }

        Debug.Log("SetupEditableTeachingScreens: RoomBigData dialogue-highlight style now matches RoomMechantronics.");
    }
}
#endif
