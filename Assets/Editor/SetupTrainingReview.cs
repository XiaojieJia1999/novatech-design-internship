using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Checks review controls and mastery colors on the existing training HUDs.</summary>
public static class SetupTrainingReview
{
    private static readonly string[] Scenes = { "RoomMechantronics", "RoomIoT", "RoomCPS", "RoomBigData", "ProjectIntroductionRoom", "ConferenceRoom", "FunctionModelingRoom", "ConceptDevelopmentRoom", "ConceptTestRoom" };

    public static void Validate()
    {
        foreach (string name in Scenes)
        {
            string path = "Assets/Scenes/" + name + ".unity";
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                TrainingReviewFlow found = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (found == null) found = root.GetComponentInChildren<TrainingReviewFlow>(true);
                if (found == null) throw new MissingReferenceException("Review HUD missing in " + name);
                var serialized = new SerializedObject(found);
                foreach (string field in new[]{"hud", "modePanel", "modeTitle", "modeDescription", "fullRunButton", "practiceButton", "resultPanel", "resultTitle", "resultDescription", "returnButton", "nextButton", "contextPanel", "contextDescription", "startUnitButton", "cancelUnitButton"})
                    if (serialized.FindProperty(field).objectReferenceValue == null) throw new MissingReferenceException(name + ": " + field);
                foreach (var row in found.GetComponentsInChildren<ConceptRoomSubmoduleHudRow>(true))
                {
                    if (row.GetComponent<Button>() == null) throw new MissingComponentException(name + ": row Button");
                    ValidatePassOriginColors(row, name);
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        Debug.Log("Training review: all nine scene HUD bindings validated.");
    }

    // Palette edits stay in the prefab Inspector. Detect a theme change that loses the
    // FULL PASS / REVIEW PASS distinction, without overwriting editable colors or layout.
    private static void ValidatePassOriginColors(ConceptRoomSubmoduleHudRow row, string context)
    {
        var serialized = new SerializedObject(row);
        Color full = serialized.FindProperty("completedPill").colorValue;
        Color review = serialized.FindProperty("reviewPassedPill").colorValue;
        Color.RGBToHSV(full, out float fullHue, out float fullSaturation, out _);
        Color.RGBToHSV(review, out float reviewHue, out float reviewSaturation, out _);
        float hueDifference = Mathf.Abs(Mathf.DeltaAngle(fullHue * 360f, reviewHue * 360f));
        if (fullSaturation < 0.12f || reviewSaturation < 0.12f || hueDifference < 30f)
        {
            Debug.LogWarning(context + ": FULL PASS and REVIEW PASS need distinct colors. "
                + "Keep the original full-learning pass green and the review pass purple "
                + "in ConceptRoomSubmoduleHudRow; restyling must preserve this distinction.", row);
        }
    }
}
