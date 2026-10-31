using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class SetupMechantronicsDialogueBinding
{
    public static void Execute()
    {
        const string scenePath = "Assets/Scenes/RoomMechantronics.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding: Could not find 'Dialogue System'.");
            return;
        }

        var engineer = GameObject.Find("Engineer");
        var mike = GameObject.Find("Mike");
        if (engineer == null || mike == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding: Could not find 'Engineer' or 'Mike'.");
            return;
        }

        var linePresenter = GameObject.Find("Dialogue System/Canvas/Line Presenter");
        var optionsPresenter = GameObject.Find("Dialogue System/Canvas/Options Presenter");
        var canvasGo = GameObject.Find("Dialogue System/Canvas");

        if (linePresenter == null || optionsPresenter == null || canvasGo == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding: Missing Line Presenter, Options Presenter, or Canvas under Dialogue System.");
            return;
        }

        var component = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (component == null)
            component = dialogueSystem.AddComponent<ChangeDialoguePosition>();

        component.linePresenterRect = linePresenter.GetComponent<RectTransform>();
        component.optionsPresenterRect = optionsPresenter.GetComponent<RectTransform>();
        component.dialogueCanvas = canvasGo.GetComponent<Canvas>();
        component.dialogueRunner = dialogueSystem.GetComponent<Yarn.Unity.DialogueRunner>();

        component.speakers = new List<SpeakerEntry>
        {
            new SpeakerEntry
            {
                speakerName = "engineer",
                speakerTransform = engineer.transform
            },
            new SpeakerEntry
            {
                speakerName = "mike",
                speakerTransform = mike.transform
            }
        };

        EditorUtility.SetDirty(component);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("SetupMechantronicsDialogueBinding: Binding complete.");
    }

    public static void Validate()
    {
        var dialogueSystem = GameObject.Find("Dialogue System");
        if (dialogueSystem == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding.Validate: Could not find 'Dialogue System'.");
            return;
        }

        var component = dialogueSystem.GetComponent<ChangeDialoguePosition>();
        if (component == null)
        {
            Debug.LogError("SetupMechantronicsDialogueBinding.Validate: ChangeDialoguePosition is missing.");
            return;
        }

        int count = component.speakers == null ? 0 : component.speakers.Count;
        Debug.Log($"SetupMechantronicsDialogueBinding.Validate: speakers count = {count}");

        if (component.speakers != null)
        {
            for (int i = 0; i < component.speakers.Count; i++)
            {
                var entry = component.speakers[i];
                string name = entry == null ? "<null-entry>" : entry.speakerName;
                string target = entry == null || entry.speakerTransform == null
                    ? "<null-transform>"
                    : entry.speakerTransform.name;
                Debug.Log($"SetupMechantronicsDialogueBinding.Validate: [{i}] speakerName='{name}', transform='{target}'");
            }
        }
    }
}
