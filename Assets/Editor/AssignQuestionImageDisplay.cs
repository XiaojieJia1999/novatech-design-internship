using UnityEngine;
using UnityEditor;

public class AssignQuestionImageDisplay
{
    public static void Execute()
    {
        // Find ChangeDialoguePosition in the scene
        var cdp = Object.FindFirstObjectByType<ChangeDialoguePosition>();
        if (cdp == null)
        {
            Debug.LogError("AssignQuestionImageDisplay: ChangeDialoguePosition not found in scene.");
            return;
        }

        // Find QuestionImageDisplay in the scene
        var qid = Object.FindFirstObjectByType<QuestionImageDisplay>();
        if (qid == null)
        {
            Debug.LogError("AssignQuestionImageDisplay: QuestionImageDisplay not found in scene.");
            return;
        }

        Undo.RecordObject(cdp, "Assign QuestionImageDisplay");
        cdp.questionImageDisplay = qid;
        EditorUtility.SetDirty(cdp);

        // Save the scene
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();

        Debug.Log($"AssignQuestionImageDisplay: Assigned '{qid.gameObject.name}' to ChangeDialoguePosition on '{cdp.gameObject.name}'.");
    }
}
